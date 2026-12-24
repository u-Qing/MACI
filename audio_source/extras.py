"""n7 的 13 個音效，全部用程式合成，沒有取樣素材。用法：python3 extras.py <Resources/Sfx 資料夾>（需要 numpy、scipy）。"""
import os,sys,wave
import numpy as np
from scipy.signal import butter,sosfilt
R=44100;rng=np.random.default_rng(1223)
def T(d):return np.arange(int(d*R))/R
def osc(f,d,kind='sin'):
    f=np.broadcast_to(f,T(d).shape);p=np.cumsum(f)/R
    if kind=='sin':return np.sin(2*np.pi*p)
    n=np.arange(1,14 if kind=='saw' else 15,1 if kind=='saw' else 2)
    return sum(np.where(f*k<16000,np.sin(2*np.pi*k*p)/k,0) for k in n)*(.6 if kind=='saw' else .8)
def env(d,a=.005,k=6.):t=T(d);return np.minimum(1,t/a)*np.exp(-k*t/d)
def sweep(a,b,d,c=1.):return a*(b/a)**((T(d)/d)**c)
def noise(d):return rng.standard_normal(len(T(d)))
def filt(x,f,kind='low'):return sosfilt(butter(2,f,kind,fs=R,output='sos'),x)
def mix(d,*parts):
    o=np.zeros(int(d*R))
    for at,x,g in parts:
        i=int(at*R);n=min(len(x),len(o)-i);o[i:i+n]+=x[:n]*g
    return o
def echo(x,dt=.09,g=.3,n=3):
    o=np.concatenate([x,np.zeros(int(dt*n*R))]);base=o.copy()
    for k in range(1,n+1):i=int(k*dt*R);o[i:]+=base[:-i]*g**k
    return o
N=lambda s:440*2**((s-69)/12)
def bell(m,d=.5,k=6):f=N(m);return (osc(f,d)+.35*osc(f*2.01,d)*env(d,k=9)+.18*osc(f*3.02,d)*env(d,k=14))*env(d,k=k)
S={}
# 停電：斷路器跳開，電流聲往下滑，最後一聲悶響
d=1.5;hum=osc(sweep(120,26,1.2,.7),1.2,'saw')*np.linspace(1,0,int(1.2*R))**1.4
S['blackout']=mix(d,(0,filt(noise(.05),2500,'high')*env(.05,.001,5),.9),(0,osc(sweep(190,50,.16),.16)*env(.16,.001),1),(.05,filt(hum,900),.75),(.55,osc(sweep(70,34,.8),.8)*env(.8,.01,5),.9))
# 復電：電流聲往上，加一個亮音
S['power_on']=mix(1.15,(0,filt(osc(sweep(40,150,.6,.8),.6,'saw')*np.linspace(0,1,int(.6*R))**1.5,1400),.55),(.55,filt(noise(.04),3000,'high')*env(.04,.001),.4),(.56,bell(72,.55),.55),(.56,bell(79,.55),.4))
# 購買：兩聲金屬加上往上的琶音
S['buy']=echo(mix(.75,(0,bell(88,.25,8),.5),(.07,bell(93,.35,7),.55),(.16,bell(81,.4),.35),(.23,bell(85,.4),.35),(.30,bell(88,.45),.45)),.08,.25,2)
S['equip']=mix(.32,(0,filt(noise(.12),[1200,6000],'band')*env(.12,.03,4),.5),(.09,osc(sweep(420,900,.06),.06,'sq')*env(.06,.002),.35),(.12,bell(83,.2,7),.5))
# 精準閃避：風聲掃過，慢動作的下滑音，加上清楚的高音
S['perfect_dodge']=echo(mix(.75,(0,filt(noise(.22),[900,7000],'band')*np.sin(np.pi*np.linspace(0,1,int(.22*R)))**2,.6),(.03,osc(sweep(1500,380,.5,.6),.5)*env(.5,.01,5),.35),(.04,bell(86,.6),.55),(.06,bell(93,.6),.35)),.1,.28,2)
S['perk_open']=echo(mix(.7,*[(i*.055,bell(m,.45),.4) for i,m in enumerate((69,74,76,81))],(0,filt(osc(sweep(200,500,.4),.4,'saw')*env(.4,.12,3),1800),.2)),.11,.25,2)
S['perk_pick']=mix(.7,(0,osc(sweep(110,55,.2),.2)*env(.2,.002),.7),(0,filt(osc(sweep(300,1200,.18),.18,'saw')*env(.18,.02,3),4000),.35),(.13,bell(76,.5),.45),(.13,bell(81,.5),.4),(.13,bell(88,.5),.3))
# 守關者：低沉的雙音警報
horn=lambda f,d:filt((osc(f,d,'saw')+osc(f*1.007,d,'saw')+.7*osc(f/2,d,'sq'))*np.minimum(1,np.minimum(T(d)/.04,(d-T(d))/.12)),1100)
S['guardian']=mix(1.55,(0,horn(98,.5),.5),(.58,horn(92.5,.85),.55),(0,osc(sweep(80,36,.5),.5)*env(.5,.003),.8),(.58,osc(sweep(80,32,.7),.7)*env(.7,.003),.9))
S['route_open']=mix(.95,(0,filt(noise(.45),[300,1800],'band')*env(.45,.15,3),.5),(0,filt(osc(sweep(70,130,.45),.45,'saw'),700)*env(.45,.1,2),.4),(.42,osc(sweep(140,60,.2),.2)*env(.2,.001),.8),(.44,bell(74,.45),.35),(.52,bell(81,.42),.35))
t=T(.9);S['portal']=echo(mix(.9,(0,osc(300+1100*(t/.9)**2+60*np.sin(2*np.pi*(6+18*t)*t),.9)*np.sin(np.pi*t/.9)**1.5,.45),(0,filt(noise(.9),[600,5000],'band')*np.sin(np.pi*t/.9)**2,.35),(.6,bell(84,.3),.4)),.09,.3,2)
S['streak']=mix(.4,(0,bell(84,.16,6),.45),(.06,bell(88,.18,6),.45),(.12,bell(91,.26,6),.55))
S['mission']=echo(mix(.95,(0,bell(76,.3),.45),(.12,bell(81,.3),.45),(.24,bell(85,.3),.45),(.36,bell(88,.55),.55),(.36,bell(81,.55),.3)),.1,.25,2)
S['record']=echo(mix(1.45,*[(i*.09,bell(m,.35),.4) for i,m in enumerate((69,73,76,81))],*[(.42,bell(m,.95,4),.36) for m in (81,85,88,93)],(.42,filt(noise(.9),5000,'high')*env(.9,.01,5),.12),(.42,osc(sweep(120,55,.25),.25)*env(.25,.002),.6)),.12,.25,2)
out=sys.argv[1];os.makedirs(out,exist_ok=True)
for n,x in S.items():
    x=filt(x,30,'high');f=int(.012*R);x[-f:]*=np.linspace(1,0,f)
    a=np.lib.stride_tricks.sliding_window_view(np.pad(x**2,(0,int(.05*R))),int(.05*R))[::200].mean(1);loud=np.sqrt(a.max())
    x=np.tanh(x*(.26/loud));x*=min(1,.89/abs(x).max())
    with wave.open(f'{out}/sfx_{n}.wav','wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((x*32767).astype('<i2').tobytes())
    print(f'{n:14s} {len(x)/R:.2f}s peak {abs(x).max():.2f} rms50ms {np.sqrt(np.convolve(x**2,np.ones(2205)/2205).max()):.2f} end {abs(x[-1]):.3f}')
