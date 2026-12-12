import struct,zlib,sys,json,glob
from pathlib import Path
import numpy as np

def parse(p):
 d=Path(p).read_bytes();ver=struct.unpack_from('<I',d,23)[0]; assert ver==7400
 def node(i):
  end,n,plen,nlen=struct.unpack_from('<IIIB',d,i);i+=13
  if not end:return None,i
  name=d[i:i+nlen].decode();i+=nlen;props=[]
  for _ in range(n):
   t=chr(d[i]);i+=1
   if t in 'YCBIFDL':
    fmt={'Y':'h','C':'?','B':'b','I':'i','F':'f','D':'d','L':'q'}[t];props.append(struct.unpack_from('<'+fmt,d,i)[0]);i+=struct.calcsize(fmt)
   elif t in 'SR':
    l=struct.unpack_from('<I',d,i)[0];i+=4;v=d[i:i+l];i+=l;props.append(v.decode(errors='replace') if t=='S' else v)
   elif t in 'fdlibc':
    count,enc,l=struct.unpack_from('<III',d,i);i+=12;raw=d[i:i+l];i+=l;raw=zlib.decompress(raw) if enc else raw;props.append(np.frombuffer(raw,dtype={'f':'<f4','d':'<f8','l':'<i8','i':'<i4','b':'u1','c':'u1'}[t]))
   else:raise ValueError(t)
  children=[]
  while i<end-13:
   c,i=node(i)
   if c is None:break
   children.append(c)
  return (name,props,children),end
 roots=[];i=27
 while i<len(d)-13:
  n,i=node(i)
  if n is None:break
  roots.append(n)
 return {x[0]:x for x in roots}
def name(n):return n[1][1].split('\x00')[0]
def child(n,k):return next((c for c in n[2] if c[0]==k),None)
def audit(p):
 r=parse(p);ob=r['Objects'][2]; ge=[]
 for n in ob:
  if n[0]=='Geometry' and n[1][2]=='Mesh':
   v=child(n,'Vertices')[1][0].reshape(-1,3);idx=child(n,'PolygonVertexIndex')[1][0]; ends=np.where(idx<0)[0];counts=np.diff(np.r_[-1,ends]);ge.append(dict(name=name(n),vertices=len(v),triangles=int((counts-2).sum()),extent=np.round(np.ptp(v,axis=0),3).tolist()))
 return dict(file=Path(p).name,meshes=ge,triangles=sum(x['triangles'] for x in ge),vertices=sum(x['vertices'] for x in ge),materials=[name(n) for n in ob if n[0]=='Material'],models=[(name(n),n[1][2]) for n in ob if n[0]=='Model'],animations=[name(n) for n in ob if n[0]=='AnimationStack'],skin_count=sum(n[0]=='Deformer' and n[1][2]=='Skin' for n in ob))
if __name__=='__main__':
 out=[audit(p) for p in sorted(glob.glob('/mnt/data/work04/*/*.fbx'))];Path('/mnt/data/work04/audit.json').write_text(json.dumps(out,indent=2));
 for a in out:print(a['file'],a['triangles'],a['vertices'],a['materials'],a['animations'],a['skin_count']);print(a['meshes']);print(a['models'][:12])
