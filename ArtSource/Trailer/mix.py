"""mix.py <film folder> <sound folder> <out.wav>   The trailer's sound: the game itself under the pictures, its music, and a few of its noises."""
import sys,os,wave
import numpy as np
sys.path.insert(0,os.path.dirname(__file__))
from trailer import SHOTS,LENGTH
F,D,O=sys.argv[1:4]; R=48000; N=int((LENGTH)*R); mix=np.zeros((N,2)); music=np.zeros((N,2)); game=np.zeros((N,2))
db=lambda x:10**(x/20)
def put(bus,x,at,gain=0.,fade=(.01,.05),long=None,frm=0.):
    x=x[int(frm*R):]; x=x if long is None else x[:int(long*R)]; x=x.astype(float).copy(); n=len(x); a,b=int(fade[0]*R),int(fade[1]*R)
    if a: x[:a]*=np.linspace(0,1,a)[:,None][:n]
    if b: x[-b:]*=np.linspace(1,0,min(b,n))[:,None]
    i=int(at*R); k=min(n,N-i)
    if k>0: bus[i:i+k]+=x[:k]*db(gain)
snd=lambda n:np.load(f'{D}/{n}.npy')
def line(points):
    t=np.arange(N)/R; return db(np.interp(t,[p[0] for p in points],[p[1] for p in points]))[:,None]
def stem(name,points,frm=0.):
    x=snd(name)[int(frm*R):]; x=np.tile(x,(int(np.ceil(N/len(x))),1))[:N]; music[:]+=x*line(points)
O_=-70
stem('Piano',[(0,O_),(.4,-9),(12.6,-9),(13.6,-22),(15,O_),(26.9,O_),(27,-10),(44.95,-10),(45,O_),(53.5,O_),(54,-8),(66,-8),(71.5,-10),(73,-30)])
stem('Bass',[(0,O_),(8.9,O_),(9,-13),(13,-13),(14,O_),(26.98,O_),(27,-6),(44.95,-6),(45,O_),(56.9,O_),(57,-9),(65.95,-9),(66,O_)])
stem('Drums',[(0,O_),(26.98,O_),(27,-4),(44.95,-4),(45,O_),(59.98,O_),(60,-8),(65.95,-6),(66,O_)])
stem('Lead',[(0,O_),(32.98,O_),(33,-8),(44.95,-7),(45,O_),(59.98,O_),(60,-13),(65.95,-10),(66,O_)])
stem('Guitar',[(0,O_),(26.98,O_),(27,-9),(44.95,-9),(45,O_)])
stem('Echoes',[(0,O_),(13.5,O_),(15,-13),(24,-13),(25.4,-24),(25.5,O_),(66,O_),(67,-16),(72,-20),(73,O_)])
LEVEL=dict(a1_lake=2,a2_walks_in=-3,a3b_records_near=5,a3_records=-1,b1_crossing=-2,b2_he_comes=0,b3_he_is_near=1,b4_the_lure=-1,e3_dogs=0,e1_wire=-2,e2_scream=-3,c1_main_street=-7,c2_stag=0,d1_hill_rises=0,d2_giant_walks=-1,h1_drowned=-1,d3_giant_smashes=2,f1_tenant=3,f2_echo=4,f3_echo_turns=3,g1_moon=6,g2_lamp=2,g3_key=6,g4_as_played=-2)
for s in SHOTS:
    p=f"{F}/{s['take']}/sound.raw"
    if not os.path.exists(p) or s['at']>=66: continue
    x=np.fromfile(p,dtype='<f4').reshape(-1,2); put(game,x,s['at'],LEVEL.get(s['take'],0),(.02,.12),s['long']+.12+s.get('over',0),s.get('from',0))
put(game,snd('TapeKeyDown'),.15,2); put(game,snd('TapeHiss'),.15,-10,(.05,1.5)); put(game,snd('TapeKeyDown'),9.02,2); put(game,snd('Crossing'),13.4,-4,(.05,1.)); put(game,snd('Rush'),12.4,-10,(.8,1.),2.4)
put(game,snd('Underneath'),25.5,-8,(.1,.3),1.5); put(game,snd('Notice'),25.45,-7,(.01,.5),1.5)
put(game,snd('GiantSmash'),44.3,2,(.01,1.2)); put(game,snd('Whispers'),45.6,-12,(1.2,1.2),8.4); put(game,snd('Underneath'),45.4,-12,(1.,1.5),8.); put(game,snd('Stroke'),54,-4)
for k,t in enumerate((66.55,67.1)): put(game,snd('Pencil%d'%(k+1)),t,0)
put(game,snd('GiantSmash'),66.0,-7,(.01,1.5)); put(game,snd('Air'),66,-18,(1.,2.),7.); put(game,snd('TapeKeyUp'),72.45,3)
# the music steps back where the game is loud
h=2400; e=np.sqrt((game[:N//h*h].reshape(-1,h,2)**2).mean((1,2))); e=np.interp(np.arange(N),np.arange(len(e))*h+h/2,np.convolve(e,np.ones(7)/7,'same')); duck=1/(1+(e/.16)**2*.6)
mix=music*duck[:,None]*db(-2)+game
def loud(x):
    e=(x[:N//19200*19200].reshape(-1,19200,2)**2).mean((1,2)); e=e[e>1e-4]; return 10*np.log10(e.mean())
mix*=db(-17.5-loud(mix)); mix=np.where(np.abs(mix)>.7,np.sign(mix)*(.7+.27*np.tanh((np.abs(mix)-.7)/.27)),mix)
mix[-int(.25*R):]*=np.linspace(1,0,int(.25*R))[:,None]
with wave.open(O,'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((np.clip(mix,-1,1)*32767).astype('<i2').tobytes())
k=R//2; v=[np.sqrt((mix[i:i+k]**2).mean()) for i in range(0,N-k,k)]; print('loudness %.1f peak %.2f'%(loud(mix),np.abs(mix).max())); print(''.join(' .:-=+*#%@'[min(9,int(9*(a/max(v))**.6))] for a in v)); print('0         5         10        15        20'[:0]+''.join(str(i//10%10) if i%10==0 else ' ' for i in range(0,len(v))))
