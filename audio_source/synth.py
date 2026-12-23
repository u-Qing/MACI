"""《怪物討伐：賽博入侵》原創音樂與音效：全部由數學波形合成，沒有使用任何取樣素材。"""
import numpy as np, os, subprocess
from scipy.signal import butter, sosfilt, fftconvolve
from functools import lru_cache
SR=44100; rng=np.random.default_rng(14)
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../Assets/_Project/Audio')
os.makedirs(A+'/Music',exist_ok=True); os.makedirs(A+'/SFX',exist_ok=True)
hz=lambda m:440*2**((m-69)/12)
T=lambda d:np.arange(int(d*SR))/SR
def filt(x,kind,f,o=2): return sosfilt(butter(o,np.clip(np.asarray(f,float)/(SR/2),1e-4,.99),kind,output='sos'),x)
def blep(p,dt):
    y=np.zeros_like(p);a=p<dt;t=p[a]/dt;y[a]=t+t-t*t-1;b=p>1-dt;t=(p[b]-1)/dt;y[b]=t*t+t+t+1;return y
def saw(f,n,ph=0.): dt=f/SR;p=(np.arange(n)*dt+ph)%1;return 2*p-1-blep(p,dt)
def pulse(f,n,w=.5,ph=0.): return .5*(saw(f,n,ph)-saw(f,n,ph+w))
def env(n,a,d,s,r,hold):
    t=np.arange(n)/SR;e=np.where(t<a,t/max(a,1e-4),s+(1-s)*np.exp(-(t-a)/max(d,1e-4)))
    return e*np.clip(1-(t-hold)/max(r,1e-4),0,1)
@lru_cache(None)
def bass(m,d):
    n=int((d+.05)*SR);f=hz(m);x=saw(f,n)+.7*saw(f*1.006,n,.3)+.8*np.sin(2*np.pi*f*np.arange(n)/SR)
    hi=filt(x,'low',min(f*14,5200));lo=filt(x,'low',f*3);k=np.exp(-np.arange(n)/SR/.07)
    return np.tanh((hi*k+lo*(1-k))*1.1)*env(n,.003,.2,.7,.04,d)
@lru_cache(None)
def arp(m,d):
    n=int((d+.18)*SR);x=pulse(hz(m),n,.32)+.5*saw(hz(m)*1.004,n);k=np.exp(-np.arange(n)/SR/.06)
    return (filt(x,'low',6500)*k+filt(x,'low',1800)*(1-k))*env(n,.002,.12,.12,.16,d)
@lru_cache(None)
def pad(m,d,br):
    n=int((d+.6)*SR);L=np.zeros(n);R=np.zeros(n)
    for i,c in enumerate((-11,-6,-2,3,7,12)):
        s=saw(hz(m)*2**(c/1200),n,(i*.37)%1);L+=s*(.4+.1*(i%2));R+=s*(.4+.1*((i+1)%2))
    e=env(n,.12,1,.85,.55,d);return np.stack([filt(L,'low',br)*e,filt(R,'low',br)*e])*.4
@lru_cache(None)
def lead(m,d):
    n=int((d+.2)*SR);t=np.arange(n)/SR;vib=1+.006*np.sin(2*np.pi*5.4*t)*np.clip((t-.18)/.2,0,1);f=hz(m)*vib
    p=np.cumsum(f)/SR;x=0
    for c,g in((1,1),(1.005,.8),(.5,.35)):
        q=(p*c)%1;x=x+g*(2*q-1-blep(q,hz(m)*c/SR))
    return filt(x,'low',4600)*env(n,.012,.3,.7,.18,d)
def kick():
    t=T(.34);return np.tanh(1.6*np.sin(2*np.pi*(48*t+(150/28)*(1-np.exp(-28*t))))*np.exp(-t*9.5))+.25*filt(rng.standard_normal(len(t)),'high',3000)*np.exp(-t*220)
def snare(g=.17):
    t=T(.32);n=filt(rng.standard_normal(len(t)),'band',[900,7800]);gate=np.clip((g-t)/.02,0,1)
    return .75*n*(.55*gate+.6*np.exp(-t*26))+.7*np.sin(2*np.pi*(185*t+4*(1-np.exp(-40*t))))*np.exp(-t*20)
def hat(d=.035): t=T(d*6);return filt(rng.standard_normal(len(t)),'high',7800)*np.exp(-t/d)*.5
def tom(f): t=T(.35);return np.sin(2*np.pi*(f*t+f*.02*(1-np.exp(-20*t))))*np.exp(-t*9)
def crash(): t=T(1.8);return filt(rng.standard_normal(len(t)),'high',4200)*np.exp(-t*2.6)*.5
KIT=dict(k=kick(),s=snare(),h=hat(),o=hat(.11),c=crash(),t1=tom(150),t2=tom(112),t3=tom(84))
class Song:
    def __init__(s,bpm,bars):
        s.st=60/bpm/4;s.bars=bars;s.N=int(round(bars*16*s.st*SR));s.M=s.N+SR*5
        s.b={k:np.zeros((2,s.M)) for k in('drum','bass','pad','arp','lead')};s.kicks=[]
    def at(s,bar,step): return int(round((bar*16+step)*s.st*SR))
    def add(s,bus,bar,step,x,g=1.,pan=0.):
        i=s.at(bar,step);x=x if x.ndim==2 else np.stack([x*np.sqrt((1-pan)/2),x*np.sqrt((1+pan)/2)])*1.414;s.b[bus][:,i:i+x.shape[1]]+=x*g
    def drums(s,bar,pat):
        for k,(p,g) in pat.items():
            for i,c in enumerate(p):
                if c!='.':
                    s.add('drum',bar,i,KIT[k],g*(1 if c=='x' else .55),{'h':.25,'o':-.25,'t1':-.4,'t3':.4}.get(k,0))
                    if k=='k':s.kicks.append(s.at(bar,i))
    def mel(s,bar,notes,g,tr=0,bus='lead',pan=0.):
        p=0
        for m,d in notes:
            if m:s.add(bus,bar,p,lead(m+tr,d*s.st*.95),g,pan)
            p+=d
    def out(s,name,lufs,mix,wet=.2,duck=.55):
        d=np.ones(s.M)
        L=int(.26*SR);c=1-duck*np.exp(-np.arange(L)/SR/.085)
        for k in s.kicks:
            e=min(k+L,s.M);d[k:e]=np.minimum(d[k:e],c[:e-k])
        dl=int(3*s.st*SR);tot=s.b['drum']*mix['drum']
        for k in('bass','pad','arp','lead'):
            x=s.b[k]*mix[k]*(d if k!='lead' else .5+.5*d)
            if k in('arp','lead'):
                e=np.zeros_like(x);g=.36
                for r in range(1,5):
                    if dl*r<s.M:e[:,dl*r:]+=(x if r%2==0 else x[::-1])[:,:s.M-dl*r]*g**r
                x=x+e
            tot=tot+x
        ir=np.stack([filt(rng.standard_normal(int(2.2*SR)),'band',[250,6500]) for _ in'LR'])*np.exp(-np.arange(int(2.2*SR))/SR*2.7);ir/=np.sqrt((ir**2).sum(1,keepdims=True))
        send=s.b['pad']*mix['pad']*.8+s.b['arp']*mix['arp']+s.b['lead']*mix['lead']+filt(s.b['drum'],'high',500)*mix['drum']*.35
        tot=tot+wet*np.stack([fftconvolve(send[i],ir[i])[:s.M] for i in(0,1)])
        tot=filt(tot,'high',28);y=tot[:,:s.N].copy();tail=tot[:,s.N:];y[:,:tail.shape[1]]+=tail[:,:s.N]  # 尾音接回開頭，循環無縫
        y/=np.sqrt((y**2).mean())*5.2;y=np.tanh(y*1.25)/np.tanh(1.25)
        w='/tmp/'+name+'.wav';wav(w,y*.9);m=loud(w);g=10**((lufs-m)/20);g=min(g,.97/np.abs(y*.9).max());wav(w,y*.9*g)
        subprocess.run(['ffmpeg','-y','-loglevel','error','-i',w,'-c:a','libvorbis','-q:a','5',f'{A}/Music/{name}.ogg'],check=True)
def wav(p,y):
    import wave
    y=np.atleast_2d(y);d=(np.clip(y,-1,1)*32767).astype('<i2').T.tobytes()
    with wave.open(p,'wb') as w:w.setnchannels(y.shape[0]);w.setsampwidth(2);w.setframerate(SR);w.writeframes(d)
def loud(p):
    e=subprocess.run(['ffmpeg','-i',p,'-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr
    return float(e[e.rindex('I:')+2:].split('LUFS')[0])
def chord(s,bar,ns,g,br): 
    for n in ns:s.add('pad',bar,0,pad(n,16*s.st,br),g)
def arps(s,bar,ns,g,order,oct=12):
    al=sorted(ns)+[n+oct for n in sorted(ns)]
    for i,o in enumerate(order*(16//len(order))):
        if o is not None:s.add('arp',bar,i,arp(al[o%len(al)]+12,s.st*.8),g,.5*np.sin(i*.8))
# ---- 選單：90 BPM，A 小調，舒緩 ----
def menu():
    s=Song(90,16);C={'Am':(57,60,64),'F':(53,57,60),'C':(55,60,64),'G':(55,59,62),'Dm':(53,57,62),'E':(56,59,64)};R=dict(Am=33,F=29,C=36,G=31,Dm=38,E=28)
    pr='Am F C G Am F C G Am F Dm E Am F Dm E'.split()
    for b,c in enumerate(pr):
        chord(s,b,C[c],.5,1500 if b<8 else 2300);arps(s,b,C[c],.42,[0,2,4,1,3,5,4,2])
        for i in((0,6,8,14) if b<8 else range(0,16,2)):s.add('bass',b,i,bass(R[c]+(12 if b>=8 and i%4==2 else 0),s.st*(3 if b<8 else 1.6)),.75)
        if b>=4:s.drums(b,dict(k=('x.......x.......' if b<8 else 'x.....o.x.......',.8),s=('....x.......x...',.42),h=('..o...o...o...o.' if b<8 else 'o.x.o.x.o.x.o.x.',.28)))
    s.drums(8,dict(c=('x...............',.3)))
    for b,m in {8:[(76,8),(72,4),(74,4)],9:[(72,12),(69,4)],10:[(74,6),(77,2),(76,4),(74,4)],11:[(71,12),(None,4)],12:[(76,6),(79,2),(76,4),(72,4)],13:[(81,8),(79,4),(77,4)],14:[(77,4),(76,4),(74,8)],15:[(76,8),(80,8)]}.items():s.mel(b,m,.34)
    s.out('bgm_menu',-18,dict(drum=.8,bass=.5,pad=.55,arp=.42,lead=.55),.34,.35)
# ---- 戰鬥：118 BPM，E 小調 ----
LEAD=[[(71,6),(74,2),(76,8)],[(74,4),(71,4),(67,8)],[(76,6),(79,2),(76,4),(74,4)],[(74,4),(78,4),(81,8)],[(83,6),(81,2),(79,8)],[(74,4),(79,4),(83,8)],[(84,6),(83,2),(79,4),(76,4)],[(81,4),(78,4),(74,8)]]
def battle():
    s=Song(118,24);C={'Em':(52,55,59),'C':(52,55,60),'D':(54,57,62),'G':(55,59,62)};R=dict(Em=28,C=36,D=38,G=31);pr='Em Em C D Em G C D'.split()
    for b in range(24):
        c=pr[b%8];sec=b//8;chord(s,b,C[c],.42,[1500,2400,3000][sec]);arps(s,b,C[c],.4,[0,3,1,4,2,5,1,4] if sec else [0,None,1,None,2,None,3,1])
        for i in range(16):
            if i%4 or sec==2 or i==0:s.add('bass',b,i,bass(R[c]+(12 if i%8 in(3,6) else 0),s.st*.85),.8 if i%4==0 else .62)
        fill=b%8==7
        s.drums(b,dict(k=('x...x...x...x...',1.),s=('....x.......x...' if not fill else '....x.......x.xx',.62),h=('o.x.o.x.o.x.o.x.' if sec==0 else 'oox.oox.oox.oox.',.3),o=('..x...x...x...x.' if sec else '................',.2),t1=('................' if not fill else '........x.......',.6),t2=('................' if not fill else '..........x.....',.6),t3=('................' if not fill else '............x...',.6)))
        if b%8==0:s.drums(b,dict(c=('x...............',.35)))
        if sec:s.mel(b,LEAD[b%8],.36)
        if sec==2:s.mel(b,LEAD[b%8],.16,-12,pan=-.4)
    s.out('bgm_battle',-16,dict(drum=.95,bass=.55,pad=.42,arp=.4,lead=.6),.22)
# ---- Boss：D 和聲小調 ----
BL=[[(74,4),(81,4),(80,4),(81,4)],[(77,4),(76,4),(74,8)],[(74,4),(77,4),(82,8)],[(81,4),(79,4),(76,4),(73,4)],[(74,4),(81,4),(80,4),(81,4)],[(86,8),(84,4),(81,4)],[(82,6),(79,2),(75,8)],[(76,4),(79,4),(81,4),(85,4)]]
def boss(name,bpm,tr,hard,lufs):
    s=Song(bpm,24);C={'Dm':(50,53,57),'Bb':(50,53,58),'A':(49,52,57),'Eb':(51,55,58)};R=dict(Dm=26,Bb=34,A=33,Eb=27);pr='Dm Dm Bb A Dm Dm Eb A'.split();riff=[0,0,12,0,0,1,0,12,0,0,12,0,3,0,1,0]
    for b in range(24):
        c=pr[b%8];sec=b//8;chord(s,b,[n+tr for n in C[c]],.4,2600 if hard else 1900);arps(s,b,[n+tr for n in C[c]],.4,[5,4,3,4,2,3,1,0] if hard or sec else [0,None,None,2,None,None,1,None])
        for i in range(16):
            o=riff[i] if c=='Dm' else (12 if i%4==2 else 0);s.add('bass',b,i,bass(R[c]+tr+o,s.st*.8),.9 if i%4==0 else .68)
        fill=b%4==3
        s.drums(b,dict(k=(('x..xx...x..xx...' if not hard else 'x.x.x.x.x.x.x.xx'),1.),s=('....x.......x...' if not fill else '....x..o....xoxx',.68),h=('xoxoxoxoxoxoxoxo' if hard else 'x.o.x.o.x.o.x.o.',.28),o=('..x...x...x...x.',.2 if sec or hard else .0),t1=('................' if not fill else '........xx......',.65),t2=('................' if not fill else '..........xx....',.65),t3=('......o.......o.',.45)))
        if b%8==0 or(hard and b%4==0):s.drums(b,dict(c=('x...............',.4)))
        if sec or hard:
            s.mel(b,BL[b%8],.36,tr)
            if sec==2 or hard:s.mel(b,BL[b%8],.18,tr-12,pan=.4)
        else:
            for i in(0,3,6):
                for n in C[c]:s.add('arp',b,i,arp(n+tr+12,s.st*1.5),.34)
    s.out(name,lufs,dict(drum=1.,bass=.6,pad=.4,arp=.36,lead=.6),.2)
# ---- 音效 ----
def sweep(f0,f1,d,k=6.): t=T(d);return 2*np.pi*(f1*t+(f0-f1)/k*(1-np.exp(-k*t)))
def save(n,x,peak):
    x=np.asarray(x,float);f=int(.004*SR);x[-f:]*=np.linspace(1,0,f);x[:24]*=np.linspace(0,1,24);wav(f'{A}/SFX/{n}.wav',x/np.abs(x).max()*peak)
noise=lambda d:rng.standard_normal(int(d*SR))
def verb(x,d=.8,w=.25):
    n=int(d*SR);ir=filt(rng.standard_normal(n),'band',[300,7000])*np.exp(-np.arange(n)/SR*5/d);ir/=np.sqrt((ir**2).sum());y=np.concatenate([x,np.zeros(n-1)]);return y+w*fftconvolve(x,ir)[:len(y)]
def seq(ns,step,fn,tail=.5):
    o=np.zeros(int((len(ns)*step+tail+1.5)*SR))
    for i,n in enumerate(ns):
        for m in(n if isinstance(n,tuple) else(n,)):x=fn(m);j=int(i*step*SR);o[j:j+len(x)]+=x
    return o
def sfx():
    t=T(.13);save('sfx_shoot',(np.sign(np.sin(sweep(1900,320,.13,26)))*.35+np.sin(sweep(2100,300,.13,26)))*np.exp(-t*26)+.25*filt(noise(.13),'high',4000)*np.exp(-t*70),.5)
    t=T(.12);save('sfx_hit',filt(noise(.12),'band',[700,5200])*np.exp(-t*48)+.8*np.sin(sweep(520,160,.12,30))*np.exp(-t*34),.5)
    t=T(.38);save('sfx_hurt',np.tanh(2.2*(np.sin(sweep(300,70,.38,12))+.5*saw(92,len(t))))*np.exp(-t*9)+.4*filt(noise(.38),'band',[300,2600])*np.exp(-t*18),.75)
    t=T(.3);n=noise(.3);m=np.sin(np.pi*np.clip(t/.3,0,1))**1.5;a=filt(n,'band',[500,1800]);b=filt(n,'band',[2200,8000]);k=t/.3;save('sfx_dodge',(a*(1-k)+b*k)*m+.25*np.sin(sweep(260,900,.3,-3))*m,.5)
    t=T(.42);save('sfx_enemy_die',(np.sign(np.sin(sweep(900,60,.42,9)))*.5*(np.sin(2*np.pi*34*t)>-.2)+filt(noise(.42),'low',3200)*.8)*np.exp(-t*9),.55)
    t=T(.95);x=np.tanh(2*(np.sin(sweep(190,36,.95,9))*np.exp(-t*5)+.8*filt(noise(.95),'low',2600)*np.exp(-t*7)))
    for f in(2093,2794,3520,4699):x=x+.16*np.sin(2*np.pi*f*t)*np.exp(-t*8)
    save('sfx_part_break',verb(x,.7,.3),.85)
    t=T(2.4);x=np.tanh(2.4*(np.sin(sweep(150,26,2.4,3))*np.exp(-t*1.7)+filt(noise(2.4),'low',1700)*np.exp(-t*2.1)))
    for d,g in((.28,.7),(.55,.8),(.95,.6)):
        i=int(d*SR);y=filt(noise(.5),'low',3500)*np.exp(-T(.5)*11);x[i:i+len(y)]+=g*y
    save('sfx_boss_die',verb(x,1.2,.35),.9)
    bell=lambda m,d=.35,k=9.:(np.sin(2*np.pi*hz(m)*T(d))+.35*np.sin(2*np.pi*hz(m)*2*T(d))+.12*np.sin(2*np.pi*hz(m)*3*T(d)))*np.exp(-T(d)*k)
    cut=lambda x,d:x[:int(d*SR)]
    save('sfx_pickup',cut(seq([88,95],.055,lambda m:bell(m,.22,16)),.3),.4)
    t=T(.75);save('sfx_shockwave',verb(np.tanh(1.8*np.sin(sweep(240,40,.75,7))*np.exp(-t*5))+.7*filt(noise(.75),'band',[300,3800])*np.exp(-t*6)*np.clip(t/.02,0,1),.6,.25),.8)
    t=T(.7);x=sum(np.sin(2*np.pi*f*t*(1+.12*np.clip(t/.25,0,1)))*g for f,g in((220,1),(331,.6),(442,.5),(663,.3)))*(1+.35*np.sin(2*np.pi*14*t));save('sfx_shield',verb(x*np.clip(t/.05,0,1)*np.exp(-t*4.2),.6,.3),.6)
    t=T(.7);x=np.tanh(1.5*(saw(110,len(t))*.0+np.sign(np.sin(2*np.pi*np.cumsum(110*2**(2.2*np.clip(t/.45,0,1)))/SR))*.5+np.sin(2*np.pi*np.cumsum(220*2**(2.2*np.clip(t/.45,0,1)))/SR)));save('sfx_overload',verb(filt(x,'low',5200)*np.clip(t/.03,0,1)*np.exp(-np.clip(t-.42,0,9)*13),.5,.25),.55)
    save('sfx_unlock',cut(verb(seq([69,73,76,81,(85,88)],.075,lambda m:bell(m,.7,5.5)),.8,.3),1.5),.6)
    t=T(.07);save('sfx_click',np.sin(sweep(1500,880,.07,40))*np.exp(-t*55)+.15*filt(noise(.07),'high',5000)*np.exp(-t*160),.45)
    t=T(.045);save('sfx_hover',np.sin(2*np.pi*1320*t)*np.exp(-t*90),.2)
    t=T(.55);save('sfx_gate',verb(np.tanh(1.8*np.sin(sweep(120,46,.55,10))*np.exp(-t*8))+.4*sum(np.sin(2*np.pi*f*t)*np.exp(-t*12) for f in(311,467,742))+.5*filt(noise(.55),'band',[200,2200])*np.exp(-t*16),.6,.3),.65)
    save('sfx_victory',cut(verb(mix_at([(0,lead(64,.14)),(.13,lead(68,.14)),(.26,lead(71,.14)),(.39,lead(76,.14))]+[(.54,lead(m,1.5)*.6) for m in(64,68,71,76,80)]),1.2,.35),3.2),.75)
    save('sfx_defeat',cut(verb(mix_at([(0,lead(69,.3)),(.32,lead(65,.3)),(.64,lead(62,.3))]+[(.98,lead(m,1.3)*.7) for m in(50,57,61)]),1.2,.4),3.2),.7)
    # FR-9：Boss 警告（三聲下滑警報）、修復包（上行兩音）、成就（四音琶音）
    t=T(.34);down=lambda a,b:2*np.pi*np.cumsum(np.interp(t,[0,.34],[a,b]))/SR
    w=filt(np.tanh(1.7*(np.sign(np.sin(down(620,410)))*.6+np.sin(down(310,205))))*np.clip(t/.01,0,1)*np.clip((.34-t)/.05,0,1),'low',3600)
    save('sfx_warning',cut(verb(mix_at([(0,w),(.44,w),(.88,w)]),.7,.25),1.7),.62)
    save('sfx_heal',cut(verb(seq([72,79,(84,88)],.07,lambda m:bell(m,.5,7)),.7,.3),1.1),.5)
    save('sfx_achievement',cut(verb(seq([76,83,88,(92,95)],.085,lambda m:bell(m,.8,5)),.9,.35),1.7),.55)
    # FR-9.12：低血量心跳（兩下低音，加一點中頻讓筆電喇叭也聽得到）
    t=T(.2);thump=lambda f,g:g*(np.tanh(1.9*np.sin(sweep(f*2.1,f,.2,16)))*np.exp(-t*17)+.22*np.sin(sweep(f*5,f*3,.2,20))*np.exp(-t*30))
    save('sfx_low_hp',cut(verb(filt(mix_at([(0,thump(58,1.)),(.21,thump(50,.8))]),'low',1500),.35,.12),.62),.55)
def mix_at(L):
    o=np.zeros(int(max(t for t,_ in L)*SR)+max(len(x) for _,x in L)+10)
    for t,x in L:i=int(t*SR);o[i:i+len(x)]+=x
    return o
if __name__=='__main__':
    sfx();menu();battle();boss('bgm_boss',136,0,False,-15.5);boss('bgm_boss_phase2',150,2,True,-15)
