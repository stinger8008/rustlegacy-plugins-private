# Bakes the barber fits into the models: takes the numbers saved in game with /barber tune ("Fits" in the server's
# plugins/config/Barber.json), applies them to the base models in _araclar/barber_base and writes the result to
# Assets/models/barber (the in-game models and the menu previews). Then Recompile + Publish in the editor.
# Usage (in the addon folder, with this file in _araclar/): python _araclar/barber_uygula.py <path to Barber.json>
import json, os, sys, numpy as np
K=os.path.dirname(os.path.abspath(__file__)); A=os.path.dirname(K)
B=os.path.join(A,'Assets','models','barber'); BASE=os.path.join(K,'barber_base')
q=np.array([-0.43603,0.43603,0.55667,-0.55667]); q/=np.linalg.norm(q); x,y,z,w=q
R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
P=np.array([-1.175,0.00005,61.6217]); C=np.array([0.8,0,63.5])
def rewrite(src,dst,newv,skip=0):
    L=open(src).read().split('\n'); i=0; out=[]
    for l in L:
        if l.startswith('v '):
            if i>=skip:
                a=l.split(); nv=newv[i-skip]
                l=f"v {nv[0]:.5f} {nv[1]:.5f} {nv[2]:.5f}"+(' '+' '.join(a[4:]) if len(a)>4 else '')
            i+=1
        out.append(l)
    open(dst,'w').write('\n'.join(out))
def touch(f):
    t=open(f).read()
    with open(f,'w') as h: h.write(t)
CFG=sys.argv[1]
fits=json.load(open(CFG,encoding='utf-8-sig')).get('Fits',{})
ayar={'sac':{},'sakal':{}}
for kind in ('hair','beard'):
    for fn in os.listdir(os.path.join(BASE,kind)):
        if fn.endswith('.obj'):
            f=fits.get(f'{kind}/{fn[:-4]}',{})
            ayar['sac' if kind=='hair' else 'sakal'][fn[:-4]]={'ileri_cm':f.get('ForwardCm',0),'sol_cm':f.get('LeftCm',0),'yukari_cm':f.get('UpCm',0),'olcek':f.get('Scale',1)}
for grup,kind in (('sac','hair'),('sakal','beard')):
    for id,a in ayar[grup].items():
        t=np.array([a.get('ileri_cm',0),a.get('sol_cm',0),a.get('yukari_cm',0)],float)/2.54
        s=float(a.get('olcek',1.0))
        src=os.path.join(BASE,kind,id+'.obj')
        wv=np.array([l.split()[1:4] for l in open(src) if l.startswith('v ')],float)
        body=(R@wv[:,[2,0,1]].T).T+P
        body=(body-P)*s+P+t   # scaled around the head bone, like the in-game setting
        loc=(R.T@(body-P).T).T
        rewrite(src,os.path.join(B,kind,id+'.obj'),loc[:,[1,2,0]])
        pv=body-C
        rewrite(os.path.join(BASE,'preview',f'{kind}_{id}.obj'),os.path.join(B,'preview',f'{kind}_{id}.obj'),pv[:,[1,2,0]],skip=1407)
        touch(os.path.join(B,kind,id+'.vmdl'))
        for f in os.listdir(os.path.join(B,'preview')):
            if f.startswith(f'{kind}_{id}_') and f.endswith('.vmdl'): touch(os.path.join(B,'preview',f))
        print(grup,id,'done')
