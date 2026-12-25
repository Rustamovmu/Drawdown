"""cut.py <film folder> <out folder> <lane> <lanes> [step]   Puts the trailer's pictures together: takes, words, black. 30 a second."""
import sys,os
import numpy as np
from PIL import Image
sys.path.insert(0,os.path.dirname(__file__))
from trailer import SHOTS,WORDS,LENGTH
F,O,lane,lanes=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); step=int(sys.argv[5]) if len(sys.argv)>5 else 1
W,H=1920,1080; os.makedirs(O,exist_ok=True); keep={}
def pic(p):
    if p not in keep:
        if len(keep)>40: keep.clear()
        im=Image.open(p).convert('RGB'); keep[p]=np.asarray(im if im.size==(W,H) else im.resize((W,H)),dtype=np.float32)/255
    return keep[p]
def take(name,at):
    n=len([x for x in os.listdir(f'{F}/{name}') if x.endswith('.jpg')]); at=min(max(at,0),n-1.001); i=int(at); s=at-i
    a=pic(f'{F}/{name}/{i:04d}.jpg'); return a if s<.02 else a*(1-s)+pic(f'{F}/{name}/{i+1:04d}.jpg')*s
photo=None
def night(t,d):
    global photo
    if photo is None: photo=Image.open(f'{F}/photo/night.png').convert('RGB')
    z=1.02+.10*t/d; w=photo.size[0]/z; h=w*H/W*1.0; top=(photo.size[1]-h)*(.30+.62*(t/d)**1.4)
    x=(photo.size[0]-w)/2; return np.asarray(photo.resize((W,H),Image.BICUBIC,box=(x,top,x+w,top+h)),dtype=np.float32)/255
smooth=lambda a:(lambda c:c*c*(3-2*c))(min(max(a,0),1))
for f in range(0,int(LENGTH*30),step):
    if f//step%lanes!=lane: continue
    t=f/30; out=np.zeros((H,W,3),np.float32)
    for s in SHOTS:
        a,b=s['at'],s['at']+s['long']
        if not a-1e-6<=t<b-1e-6+s.get('over',0): continue
        u=t-a; im=night(u,s['long']) if s['take']=='night' else take(s['take'],(s.get('from',0)+u*s.get('speed',1))*30)
        share=1.
        if s.get('in'): share*=smooth((u+1/30)/s['in'])
        if s.get('out'): share*=smooth((s['long']-u)/s['out'])
        dim=s.get('dim',1.)
        out=out*(1-share)+im*share*dim if s.get('mix') else im*share*dim
    for w in WORDS:
        if not w['at']<=t<w['at']+w['long']: continue
        u=t-w['at']; i=int(u*30); i=i if i<20 else 20+(i//4*2)%6
        im=pic(f"{F}/words/{w['words']}_{i:02d}.png"); dy=int(w.get('down',0)*H)
        im=np.roll(im,dy,axis=0) if dy else im
        cover=im.max(axis=2,keepdims=True)*min(1,(w['long']-u)/.25)
        soft=w.get('shade',.35)
        if soft: # a soft dark place under the letters
            import scipy.ndimage as nd
            small=nd.gaussian_filter(im.max(axis=2)[::12,::12],9)
            big=np.asarray(Image.fromarray(small/max(small.max(),1e-3)).resize((W,H),Image.BICUBIC))[...,None]; out*=1-np.clip(big,0,1)*soft*min(1,u*3,(w['long']-u)/.25)
        col=im/np.maximum(im.max(axis=2,keepdims=True),1e-3); out=out*(1-cover)+col*np.array([1,1,1],np.float32)*cover*.93
    Image.fromarray((np.clip(out,0,1)*255+.5).astype(np.uint8)).save(f'{O}/{f:05d}.jpg',quality=97,subsampling=0)
