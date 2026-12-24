import numpy as np, sys
from PIL import Image
def load(path):
    V,T,F=[],[],[]; mat=None
    for l in open(path):
        p=l.split()
        if not p: continue
        if p[0]=="v": x,y,z=map(float,p[1:4]); V.append((z,x,y))
        elif p[0]=="vt": T.append(tuple(map(float,p[1:3])))
        elif p[0]=="usemtl": mat=p[1]
        elif p[0]=="f": F.append(([int(q.split("/")[0])-1 for q in p[1:]],[int(q.split("/")[1])-1 for q in p[1:]],mat))
    return np.array(V),np.array(T),F
def render(path,texdir,W,H,az,el,bg=None):
    tex={}
    V,T,F=load(path)
    for _,_,mt in F:
        if mt not in tex: tex[mt]=np.asarray(Image.open(f"{texdir}/{mt}_color.png").convert("RGB")).astype(float)/255
    a,e=np.radians(az),np.radians(el)
    Rz=np.array([[np.cos(a),-np.sin(a),0],[np.sin(a),np.cos(a),0],[0,0,1]])
    c=(V.max(0)+V.min(0))/2; P=(V-c)@Rz.T
    P=P@np.array([[1,0,0],[0,np.cos(e),np.sin(e)],[0,-np.sin(e),np.cos(e)]]).T
    s=0.92*min(W,H)/max(np.ptp(P[:,0]),np.ptp(P[:,2]))
    sx=W/2+P[:,0]*s; sy=H/2-P[:,2]*s; dz=P[:,1]
    img=np.zeros((H,W,4)); zb=np.full((H,W),1e9)
    if bg is not None: img[...,:3]=bg; img[...,3]=1
    L=np.array([0.4,-0.6,0.7]);L/=np.linalg.norm(L)
    for vi,ti,mat in F:
        p=V[vi]; n=np.cross(p[1]-p[0],p[2]-p[0]); l=np.linalg.norm(n)
        if l==0: continue
        n/=l; sh=0.35+0.8*abs(n@L)
        xs,ys,zs=sx[vi],sy[vi],dz[vi]
        x0,x1=int(max(0,np.floor(xs.min()))),int(min(W-1,np.ceil(xs.max())))
        y0,y1=int(max(0,np.floor(ys.min()))),int(min(H-1,np.ceil(ys.max())))
        if x1<x0 or y1<y0: continue
        gx,gy=np.meshgrid(np.arange(x0,x1+1)+0.5,np.arange(y0,y1+1)+0.5)
        d=(ys[1]-ys[2])*(xs[0]-xs[2])+(xs[2]-xs[1])*(ys[0]-ys[2])
        if abs(d)<1e-9: continue
        w0=((ys[1]-ys[2])*(gx-xs[2])+(xs[2]-xs[1])*(gy-ys[2]))/d
        w1=((ys[2]-ys[0])*(gx-xs[2])+(xs[0]-xs[2])*(gy-ys[2]))/d
        w2=1-w0-w1
        mk=(w0>=-1e-4)&(w1>=-1e-4)&(w2>=-1e-4)
        if not mk.any(): continue
        z=w0*zs[0]+w1*zs[1]+w2*zs[2]
        sub=zb[y0:y1+1,x0:x1+1]; mk&=z<sub
        if not mk.any(): continue
        uv=T[ti]; u=(w0*uv[0,0]+w1*uv[1,0]+w2*uv[2,0])%1; v=(w0*uv[0,1]+w1*uv[1,1]+w2*uv[2,1])%1
        t=tex[mat]; col=t[((1-v)*511).astype(int),(u*511).astype(int)]*sh
        sub[mk]=z[mk]; c4=np.concatenate([np.clip(col[mk],0,1),np.ones((mk.sum(),1))],1); img[y0:y1+1,x0:x1+1][mk]=c4
    return (np.clip(img,0,1)*255).astype(np.uint8)
if __name__=="__main__":
    obj,texdir,out,az,el,size=sys.argv[1],sys.argv[2],sys.argv[3],float(sys.argv[4]),float(sys.argv[5]),int(sys.argv[6])
    bg=None if len(sys.argv)<8 else np.array([0.55,0.6,0.62])
    im=render(obj,texdir,size*4 if size<256 else size,size*4 if size<256 else size,az,el,bg)
    Image.fromarray(im).resize((size,size),Image.LANCZOS).save(out)
