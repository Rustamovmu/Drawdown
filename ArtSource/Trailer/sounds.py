import sys,aud,numpy as np,os
out=sys.argv[sys.argv.index("--")+1]
for p in sys.argv[sys.argv.index("--")+2:]:
    s=aud.Sound(p).resample(48000,aud.RESAMPLE_QUALITY_HIGH if hasattr(aud,'RESAMPLE_QUALITY_HIGH') else 2) ; x=s.data().astype('<f4')
    if x.shape[1]==1: x=np.repeat(x,2,axis=1)
    np.save(os.path.join(out,os.path.basename(p).rsplit('.',1)[0]+'.npy'),x[:,:2]); print(os.path.basename(p),x.shape[0]/48000)
