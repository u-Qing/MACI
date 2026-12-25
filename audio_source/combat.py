"""怪物、Boss、場景音效 32 個與五關環境音（v1.0，12/24）。全部用程式合成，沒有取樣素材。
用法：python3 combat.py <Assets/_Project/Resources 資料夾>（需要 numpy、scipy、ffmpeg）。"""
import os,sys,wave,subprocess
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'extras.py')).read().split("S={}")[0];exec(src)
rng=np.random.default_rng(2412)
S={}  # 名稱: (波形, 50 ms 最大響度)
U=lambda d,p=1:np.linspace(0,1,int(d*R))**p
hump=lambda d,p=1.5:np.sin(np.pi*np.linspace(0,1,int(d*R)))**p
bp=lambda x,a,b:filt(x,[a,b],'band')
zap=lambda a,b,d,k=5,c=.5,kind='saw':osc(sweep(a,b,d,c),d,kind)*env(d,.002,k)
hit=lambda a,b,d,k=6:osc(sweep(a,b,d,.4),d)*env(d,.001,k)
def put(n,x,l):S[n]=(x,l)
# ---- 小怪 ----
put('enemy_shoot',mix(.17,(0,filt(zap(720,190,.15,5),2600),.8),(0,bp(noise(.05),900,4000)*env(.05,.001,5),.35)),.10)
put('sniper_shoot',echo(mix(.3,(0,filt(zap(1700,150,.22,7,.35),5200),.7),(0,filt(noise(.05),2500,'high')*env(.05,.001,5),.6),(0,hit(180,60,.16),.7)),.07,.22,2),.15)
put('enemy_charge',mix(.38,(0,filt(osc(sweep(170,520,.36,1.6),.36,'saw')*U(.36,1.2)*np.minimum(1,(.36-T(.36))/.03),2200),.6),(0,osc(sweep(340,1040,.36,1.6),.36)*U(.36,2)*np.minimum(1,(.36-T(.36))/.03),.3)),.09)
put('enemy_dash',mix(.3,(0,bp(noise(.28),500,3600)*hump(.28,1.2),.8),(0,filt(zap(420,90,.25,4),1500),.5)),.13)
put('beam_charge',mix(.75,(0,osc(sweep(420,1500,.72,1.4),.72)*U(.72,1.3)*(.7+.3*np.sin(2*np.pi*22*T(.72))),.5),(0,filt(osc(sweep(105,375,.72,1.4),.72,'saw')*U(.72,1.6),1800),.4)),.09)
put('beam_fire',mix(.5,(0,filt(osc(190+18*np.sin(2*np.pi*43*T(.42)),.42,'saw')*env(.42,.004,3.5),4200),.7),(0,osc(sweep(2400,900,.3),.3)*env(.3,.002,5),.3),(0,bp(noise(.4),1500,7000)*env(.4,.003,5),.3),(0,hit(160,50,.2),.8)),.17)
t=T(.5);put('bind_hit',echo(mix(.5,(0,bp(noise(.06),1800,7000)*env(.06,.001,5),.6),*[(i*.07,mix(.2,(0,osc(1250+i*90,.2)*env(.2,.001,7),.5),(0,osc((1250+i*90)*1.51,.2)*env(.2,.001,9),.35)),.6) for i in range(4)],(.24,hit(140,60,.2),.7)),.06,.2,2),.15)
put('trap_place',mix(.3,(0,bell(79,.14,7),.5),(.09,bell(74,.18,7),.5),(0,bp(noise(.03),1500,6000)*env(.03,.001,4),.3)),.07)
put('trap_hit',mix(.55,(0,filt(osc(230,.16,'sq')*env(.16,.002,2),2400),.5),(.19,filt(osc(172,.3,'sq')*env(.3,.002,3),2200),.55),(0,bp(noise(.12),800,5000)*env(.12,.001,5),.4)),.15)
put('field_place',mix(.42,(0,filt(osc(sweep(300,70,.4,.8),.4,'saw')*hump(.4,.8),900),.6),(0,bp(noise(.4),300,1600)*hump(.4,2)*(.6+.4*np.sign(np.sin(2*np.pi*31*T(.4)))),.4)),.06)
t=T(.42);put('stealth',mix(.45,(0,bp(noise(.42),2000,9000)*U(.42,2.2),.5),(0,osc(900+500*np.sin(2*np.pi*13*t),.42)*U(.42,1.6),.3),(.38,hit(300,120,.07,4),.5)),.10)
put('decoy',echo(mix(.38,*[(i*.045,osc(f,.2)*env(.2,.004,6),.4) for i,f in enumerate((620,930,780,1170))],(0,bp(noise(.2),2500,8000)*hump(.2),.2)),.07,.35,3),.09)
put('split',mix(.42,(0,filt(osc(sweep(140,420,.16),.16,'saw')*hump(.16,.7),1500),.7),(.14,filt(osc(sweep(420,130,.2),.2,'saw')*env(.2,.002,4),1700),.7),(.15,bp(noise(.12),400,2400)*env(.12,.002,5),.5)),.10)
put('blink',echo(mix(.32,(0,osc(sweep(2400,300,.13),.13)*env(.13,.002,3),.5),(.12,osc(sweep(300,2000,.14,1.5),.14)*hump(.14,.6),.45),(0,filt(noise(.26),4000,'high')*hump(.26,2),.2)),.06,.25,2),.10)
put('escalate',mix(1.0,(0,filt(osc(sweep(60,240,.7,1.3),.7,'saw')*U(.7,.8),1600),.7),(0,filt(osc(sweep(90,361,.7,1.3),.7,'saw')*U(.7,1.2),2400),.4),(.68,hit(200,45,.32,4),1),(.68,bp(noise(.3),600,5000)*env(.3,.001,5),.5)),.18)
put('fuse',mix(.62,*[(x,osc(1480,.045,'sq')*env(.045,.001,2),.35) for x in(0,.17,.31,.42,.5,.56)],(0,filt(noise(.6),5000,'high')*U(.6),.12)),.09)
put('explode',mix(1.0,(0,np.tanh(2.2*hit(170,32,.7,5)),1),(0,filt(noise(.9),2400)*env(.9,.002,7),1.1),(0,filt(noise(.05),3000,'high')*env(.05,.001,4),.6),(.12,filt(noise(.6),900)*env(.6,.03,5),.5)),.23)
put('shield_hit',mix(.14,(0,osc(1700,.13)*env(.13,.001,7),.5),(0,osc(2610,.13)*env(.13,.001,9),.3),(0,bp(noise(.02),2000,8000)*env(.02,.001,4),.3)),.07)
put('shield_up',echo(mix(.7,(0,sum(osc(f*(1+.25*U(.6)),.6)*g for f,g in((196,1),(294,.6),(392,.5),(588,.3)))*hump(.6,.8),.4),(0,bp(noise(.5),1500,6000)*hump(.5,2),.2),(.45,bell(79,.25),.35)),.08,.25,2),.14)
put('shield_break',echo(mix(.75,*[(rng.random()*.16,osc(f,.35)*env(.35,.001,8),.28) for f in(1900,2430,3110,3720,4380,2790)],(0,filt(noise(.3),2200,'high')*env(.3,.001,6),.7),(0,hit(260,70,.25),.8)),.07,.25,2),.20)
put('jam',mix(.55,(0,filt(osc(sweep(880,110,.5,.9),.5,'sq')*(np.sin(2*np.pi*26*T(.5))>-.2)*env(.5,.003,2.5),2800),.6),(0,bp(noise(.5),1500,6000)*(np.sin(2*np.pi*19*T(.5))>.1)*env(.5,.003,4),.35)),.12)
# ---- Boss ----
put('boss_charge',mix(.6,(0,filt(osc(sweep(48,130,.55,1.5),.55,'saw')*U(.55,.9)*np.minimum(1,(.55-T(.55))/.04),900),.9),(0,osc(sweep(260,820,.55,1.8),.55)*U(.55,2)*np.minimum(1,(.55-T(.55))/.04),.25)),.13)
put('boss_shoot',mix(.24,(0,filt(zap(430,85,.2,5),1900),.9),(0,hit(150,55,.18),.8),(0,bp(noise(.06),700,3500)*env(.06,.001,5),.4)),.14)
put('boss_burst',mix(.42,(0,np.tanh(1.8*hit(210,48,.35,5)),1),(0,filt(zap(620,120,.32,5),2600),.6),(0,bp(noise(.3),500,4500)*hump(.3,.5)*env(.3,.002,4),.4)),.16)
horn2=lambda f,d:filt((osc(f,d,'saw')+osc(f*1.008,d,'saw')+osc(f*.5,d,'sq'))*np.minimum(1,np.minimum(T(d)/.05,(d-T(d))/.25)),1500)
put('boss_phase',echo(mix(1.7,(0,np.tanh(2*hit(140,30,.9,4)),1),(0,filt(noise(.9),1800)*env(.9,.002,6),.8),(.12,horn2(73.4,1.4),.45),(.12,horn2(77.8,1.4),.35),(.3,osc(sweep(300,1200,1.0,1.6),1.0,'saw')*hump(1.0,1.4),.12)),.13,.3,2),.24)
put('summon',echo(mix(1.0,*[(i*.13,filt(osc(f,.3,'saw')*env(.3,.01,4),1500),.5) for i,f in enumerate((110,103.8,116.5,155.6))],(0,bp(noise(.9),300,2500)*hump(.9,1.5),.35),(.5,hit(130,40,.4,4),.8)),.1,.3,2),.18)
put('guardian',mix(1.7,(0,horn(98,.55),.5),(.62,horn(92.5,.95),.55),(0,hit(90,36,.5),.8),(.62,hit(85,32,.8,5),.9)) if 'horn' in globals() else mix(1.7,(0,horn2(98,.6),.5),(.62,horn2(92.5,1.0),.55),(0,hit(90,36,.5),.8),(.62,hit(85,32,.8,5),.9)),.21)
# ---- 場景與介面 ----
put('car',mix(.6,(0,filt((osc(311,.16,'sq')+osc(392,.16,'sq'))*np.minimum(1,np.minimum(T(.16)/.01,(.16-T(.16))/.03)),2200),.35),(.21,filt((osc(311,.26,'sq')+osc(392,.26,'sq'))*np.minimum(1,np.minimum(T(.26)/.01,(.26-T(.26))/.08)),2200),.35),(0,filt(osc(sweep(70,105,.6),.6,'saw')*hump(.6,.6),700),.5)),.08)
put('denied',mix(.27,(0,filt(osc(196,.1,'sq')*env(.1,.002,2),1500),.5),(.12,filt(osc(155.6,.14,'sq')*env(.14,.002,3),1400),.55)),.10)
put('step',mix(.5,(0,bell(76,.25,6),.45),(.09,bell(83,.38,6),.5)),.10)
put('gate_close',mix(.6,(0,filt(osc(sweep(150,60,.28),.28,'saw')*hump(.28,.5),900),.5),(.26,np.tanh(1.8*hit(130,42,.32,5)),1),(.26,bp(noise(.2),300,2600)*env(.2,.001,6),.5),(.27,osc(620,.25)*env(.25,.001,8),.15)),.18)
put('gate_open',mix(.6,(0,bp(noise(.4),500,3500)*hump(.4),.4),(0,filt(osc(sweep(60,170,.42),.42,'saw')*hump(.42,.6),1100),.5),(.36,bell(74,.24),.35),(.42,bell(81,.18,6),.35)),.13)
out=sys.argv[1]
def write(p,x):
    with wave.open(p,'wb') as w:
        x=np.atleast_2d(x);w.setnchannels(len(x));w.setsampwidth(2);w.setframerate(R);w.writeframes((np.clip(x,-1,1)*32767).astype('<i2').T.tobytes())
os.makedirs(out+'/Sfx',exist_ok=True)
for n,(x,l) in S.items():
    x=filt(x,30,'high');f=int(.012*R);x[-f:]*=np.linspace(1,0,f)
    w=int(.05*R);rms=np.sqrt(np.convolve(x**2,np.ones(w)/w).max());x=np.tanh(x*(l/rms));x*=min(1,.89/abs(x).max());write(f'{out}/Sfx/sfx_{n}.wav',x)
    print(f'{n:13s}{len(x)/R:.2f}s peak {abs(x).max():.2f} rms {np.sqrt(np.convolve(x**2,np.ones(w)/w).max()):.2f}')
# ---- 環境音：24 秒循環，左右不同步 ----
D=24;N0=D*R;tt=np.arange(N0)/R
def loopnoise(a,b):  # 頻域造噪音，天生首尾相接
    f=np.fft.rfftfreq(N0,1/R);m=1/(1+(a/np.maximum(f,.01))**4)/(1+(f/b)**4)/np.sqrt(np.maximum(f,20));return norm(np.fft.irfft(m*np.exp(2j*np.pi*rng.random(len(f))),N0))
norm=lambda x:x/np.sqrt((x**2).mean())
lfo=lambda c,p=0:.5+.5*np.sin(2*np.pi*(c/D)*tt+p)      # c = 每循環幾次，整數才接得起來
tone=lambda f,p=0:np.sin(2*np.pi*round(f*D)/D*tt+p)
def events(k,fn,lo=.3,hi=1.):
    y=np.zeros((2,N0))
    for _ in range(k):
        x=fn();i=rng.integers(N0);p=rng.random();g=rng.uniform(lo,hi);j=(i+np.arange(len(x)))%N0
        y[0,j]+=x*g*np.sqrt(1-p);y[1,j]+=x*g*np.sqrt(p)
    return y
st=lambda f:np.stack([f(0),f(1.7)])
def wind(p):return loopnoise(90,700)*(.35+.65*lfo(3,p)*lfo(5,p*2))
def passing():
    d=rng.uniform(2.5,4);n=len(T(d));f=rng.uniform(85,130);x=filt(osc(np.interp(np.linspace(0,1,n),[0,.45,.6,1],[f*1.12,f*1.08,f*.9,f*.86]),d,'saw'),500)+.6*bp(rng.standard_normal(n),200,1200);return x*np.sin(np.pi*np.linspace(0,1,n))**3
drip=lambda:echo(osc(sweep(rng.uniform(900,1500),rng.uniform(1700,2400),.05),.05)*env(.05,.002,4),.16,.4,4)
blips=lambda:mix(.5,*[(k*.07,osc(rng.choice((1318,1568,1760,2093)),.04)*env(.04,.002,3),.5) for k in range(rng.integers(2,6))])
clank=lambda:echo(mix(.5,*[(0,osc(f*rng.uniform(.9,1.1),.4)*env(.4,.001,7),.3) for f in(410,655,930)]),.21,.4,4)
glass=lambda:echo(bell(rng.choice((76,79,83,88)),1.6,5)*np.minimum(1,T(1.6)/.15),.27,.45,4)
boom=lambda:filt(noise(1.8),220)*env(1.8,.25,4)+.6*osc(sweep(52,34,1.8),1.8)*env(1.8,.2,4)
crackle=lambda:bp(noise(.02),900,5000)*env(.02,.001,4)
A={1:st(lambda p:.9*wind(p)+.16*loopnoise(40,160))+.5*events(7,passing),
   2:st(lambda p:.5*loopnoise(300,2600)+.35*(tone(120,p)+.5*tone(240,p)+.25*tone(360))*(.8+.2*lfo(4,p)))+.22*events(26,blips)+.25*events(9,drip),
   3:st(lambda p:.8*loopnoise(80,900)*(.65+.35*np.sin(2*np.pi*3*tt+p))+.3*(tone(55,p)+.5*tone(110)))+.35*events(9,clank),
   4:st(lambda p:.45*loopnoise(60,320)+.4*(tone(65.4,p)*lfo(2,p)+.6*tone(98,p)*lfo(3,p)+.3*tone(196.5,p)*lfo(5,p)))+.32*events(12,glass),
   5:st(lambda p:.8*loopnoise(35,260)*(.5+.5*lfo(3,p))+.3*tone(41.2,p))+.9*events(7,boom)+1.1*events(150,crackle,.1)}
from scipy.signal import lfilter
def cut(x,f,q,db):  # 峰值等化器：在 f Hz 壓低 db 分貝；接成三圈只取中間，首尾仍相接
    g=10**(-db/40);w=2*np.pi*f/R;a=np.sin(w)/2/q;c=-2*np.cos(w);n=x.shape[-1]
    return lfilter([1+a*g,c,1-a*g],[1+a/g,c,1-a/g],np.tile(x,3))[...,n:2*n]
def lufs(p):
    e=subprocess.run(['ffmpeg','-hide_banner','-nostats','-i',p,'-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr
    return float(e[e.rindex('Integrated loudness'):].split('I:')[1].split('LUFS')[0])
os.makedirs(out+'/Ambience',exist_ok=True)
for k,x in A.items():
    x=x/np.sqrt((x**2).mean())*.09;x=np.tanh(x*1.0)
    if k==2:  # 12/25：壓低 120 Hz 電流聲（和 E 小調的戰鬥音樂差四分之一音），調到 -21.5 LUFS，直接輸出 wav
        for f,db in((120,18),(240,15),(360,12)):x=cut(x,f,8,db)
        p=f'{out}/Ambience/amb_level2.wav';write(p,x);x=x*10**((-21.5-lufs(p))/20);write(p,x)
        print('amb 2',f'{len(x[0])/R:.3f}s {lufs(p):.1f} LUFS peak {abs(x).max():.2f}');continue
    write(f'/tmp/amb{k}.wav',x)
    subprocess.run(['ffmpeg','-y','-loglevel','error','-i',f'/tmp/amb{k}.wav','-c:a','libvorbis','-q:a','3',f'{out}/Ambience/amb_level{k}.ogg'],check=True)
    print('amb',k,f'peak {abs(x).max():.2f} seam {abs(x[:,0]-x[:,-1]).max():.4f}',os.path.getsize(f'{out}/Ambience/amb_level{k}.ogg')//1024,'KB')
