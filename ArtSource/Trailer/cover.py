"""cover.py <film folder> <out folder>   Cover, banner and pictures for the page."""
import sys,os
import numpy as np
from PIL import Image,ImageFilter
F,O=sys.argv[1:3]; os.makedirs(O+'/screenshots',exist_ok=True)
def word(name,w):
    im=Image.open(f'{F}/words/{name}_25.png').convert('RGB'); a=np.asarray(im).max(2); y,x=np.where(a>40); im=im.crop((x.min()-6,y.min()-6,x.max()+7,y.max()+7)); return im.resize((w,round(im.size[1]*w/im.size[0])),Image.LANCZOS)
def write(base,im,x,y,dark=.55,wide=26):
    b=np.asarray(base,dtype=np.float32)/255; t=np.asarray(im,dtype=np.float32)/255; layer=np.zeros_like(b); h,w=t.shape[:2]; layer[y:y+h,x:x+w]=t[:layer.shape[0]-y,:layer.shape[1]-x]
    a=layer.max(2,keepdims=True); s=np.asarray(Image.fromarray((a[...,0]*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(wide)),dtype=np.float32)[...,None]/255; b=b*(1-np.clip(s*1.6,0,1)*dark); c=layer/np.maximum(a,1e-3)
    return Image.fromarray((np.clip(b*(1-a)+c*a,0,1)*255).astype(np.uint8))
def title(): # only the big word
    im=Image.open(f'{F}/words/12_title_25.png').convert('RGB'); a=np.asarray(im).max(2); rows=np.where(a.max(1)>40)[0]; gap=np.where(np.diff(rows)>12)[0]; bottom=rows[gap[0]] if len(gap) else rows[-1]; im=im.crop((0,rows[0]-4,1920,bottom+5)); x=np.where(np.asarray(im).max(2).max(0)>40)[0]; return im.crop((x[0]-4,0,x[-1]+5,im.size[1]))
T=title(); fit=lambda w:T.resize((w,round(T.size[1]*w/T.size[0])),Image.LANCZOS)
pic=Image.open(f'{F}/a2_walks_in/0066.jpg'); c=pic.crop((250,0,250+1361,1080)).resize((1260,1000),Image.LANCZOS)
c=write(c,fit(1080),90,52,.34,60); c.save(O+'/cover.png')
b=Image.open(f'{F}/a1_lake/0030.jpg').crop((0,240,1920,840)).resize((960,300),Image.LANCZOS); b=write(b,fit(430),44,44,.5,16); b.save(O+'/banner.png')
for i,(t,n) in enumerate([('b1_crossing',42),('a3_records',60),('c2_stag',45),('d2_giant_walks',20),('g4_as_played',60)]):
    p=f'{F}/{t}/{n:04d}.jpg'
    if os.path.exists(p): Image.open(p).save(f'{O}/screenshots/{i+1}_{t[3:]}.jpg',quality=93,subsampling=0)
