from fbx_audit import *
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import shutil,hashlib
W=Path('/mnt/data/work04'); ROOT=Path('/mnt/data/FlowerKingdom_04'); A=ROOT/'Unity/Assets/FlowerKingdom';
# Rebuild binary node offsets; preserve every untouched property byte-for-byte.
def readraw(d,i=27):
 end,n,plen,nlen=struct.unpack_from('<IIIB',d,i)
 if not end:return None,i+13
 i+=13;nm=d[i:i+nlen].decode();i+=nlen;raw=d[i:i+plen];i+=plen;cs=[];null=False
 while i<end:
  c,i=readraw(d,i)
  if c is None:null=True;break
  cs.append(c)
 assert i==end,(nm,i,end)
 return [nm,n,raw,cs,null],end

def encode(n,pos):
 nm,c,raw,cs,null=n;nb=nm.encode();start=pos+13+len(nb)+len(raw);out=[]
 for q in cs:
  b=encode(q,start);out.append(b);start+=len(b)
 if null:out.append(b'\0'*13);start+=13
 return struct.pack('<IIIB',start,c,len(raw),len(nb))+nb+raw+b''.join(out)
def ch(n,k):return next((x for x in n[3] if x[0]==k),None)
def arr(n,a):
 assert n[1]==1 and chr(n[2][0]) in 'fdlibc';typ=n[2][:1];raw=a.tobytes();z=zlib.compress(raw,6);n[2]=typ+struct.pack('<III',len(a),1,len(z))+z

def opt(src,dst,level):
 d=src.read_bytes();rr=[];i=27
 while True:
  x,i=readraw(d,i)
  if x is None:break
  rr.append(x)
 footer=d[i:]; rawob=next(x for x in rr if x[0]=='Objects')[3]; p=parse(src);ob=p['Objects'][2]; assert len(rawob)==len(ob)
 byid={x[1][0]:(x,y) for x,y in zip(ob,rawob) if x[1] and isinstance(x[1][0],int)};con=[x[1] for x in p['Connections'][2] if x[1][0]=='OO'];
 for g in [x for x in ob if x[0]=='Geometry' and x[1][2]=='Mesh']:
  rg=byid[g[1][0]][1]; v=child(g,'Vertices')[1][0].reshape(-1,3);idx=child(g,'PolygonVertexIndex')[1][0];ar=np.where(idx<0,-idx-1,idx);ends=np.where(idx<0)[0];poly=np.split(ar,ends[:-1]+1);b=np.concatenate([np.roll(q,1) for q in poly]);n,lab=connected_components(coo_matrix((np.ones(len(ar)),(ar,b)),shape=(len(v),len(v))).tocsr(),directed=False);cnt=np.bincount(lab);mats=child(child(g,'LayerElementMaterial'),'Materials')[1][0];pc=np.array([lab[q[0]] for q in poly]);small=cnt[pc];keep=np.ones(len(poly),bool)
  if 'Pollen' in name(g):keep=small>20 if level==2 else (small>20)|(pc%4==0)
  else:
   hair=(small==6)&(mats==0);keep[hair]=(pc[hair]%20==0) if level==1 else False
   if level==2:keep[(small==8)&(mats==3)]=False
  corner=np.repeat(keep,np.diff(np.r_[-1,ends])); used=np.unique(ar[corner]); remap=np.full(len(v),-1,dtype=np.int32);remap[used]=np.arange(len(used)); newidx=remap[ar[corner]];newidx[idx[corner]<0]=-newidx[idx[corner]<0]-1
  arr(ch(rg,'Vertices'),v[used].ravel());arr(ch(rg,'PolygonVertexIndex'),newidx.astype(idx.dtype));
  for k,field,mask in [('LayerElementNormal','NormalsIndex',used),('LayerElementUV','UVIndex',corner),('LayerElementMaterial','Materials',keep)]:
   s=child(child(g,k),field)[1][0];arr(ch(ch(rg,k),field),s[mask]);
  # Skin cluster connections: cluster -> skin -> geometry. Preserve matrices and bone links.
  skinids=[a for _,a,b in con if b==g[1][0] and a in byid and byid[a][0][0]=='Deformer'];
  for sid in skinids:
   for _,a,b in con:
    if b!=sid or a not in byid:continue
    cl,cr=byid[a];ii=child(cl,'Indexes');ww=child(cl,'Weights');
    if ii is None:continue
    inds=ii[1][0];wt=ww[1][0];mask=remap[inds]>=0;arr(ch(cr,'Indexes'),remap[inds[mask]].astype(inds.dtype));arr(ch(cr,'Weights'),wt[mask]);
 # relative texture references for portable path (leave embedded data and all original material data intact)
 out=[d[:27]];pos=27
 for r in rr:
  b=encode(r,pos);out.append(b);pos+=len(b)
 out.append(b'\0'*13);pos+=13
 # FBX footer contains fixed 16-byte magic, alignment, version and reserved region. Preserve suffix with adjusted alignment.
 # Blender FBX exporter pads after first 16-byte footer magic to 16-byte boundary.
 origpad=(16-((i+16)%16))%16;newpad=(16-((pos+16)%16))%16
 if origpad==0:origpad=16
 if newpad==0:newpad=16
 out.append(footer[:16]+b'\0'*newpad+footer[16+origpad:]);dst.write_bytes(b''.join(out));
 return audit(dst)

def validate(src,dst):
 a=parse(src);b=parse(dst);ao=a['Objects'][2];bo=b['Objects'][2];assert len(ao)==len(bo)
 for x,y in zip(ao,bo):
  assert x[:2]==y[:2]
  if x[0]=='AnimationStack':assert name(x)==name(y)
 for g in [x for x in bo if x[0]=='Geometry']:
  v=child(g,'Vertices')[1][0].reshape(-1,3);i=child(g,'PolygonVertexIndex')[1][0];ind=np.where(i<0,-i-1,i);assert ind.min()>=0 and ind.max()<len(v)
  assert len(child(child(g,'LayerElementNormal'),'NormalsIndex')[1][0])==len(v)
  assert len(child(child(g,'LayerElementUV'),'UVIndex')[1][0])==len(i)
  assert len(child(child(g,'LayerElementMaterial'),'Materials')[1][0])==sum(i<0)
  cons=[x[1] for x in b['Connections'][2] if x[1][0]=='OO'];byid={x[1][0]:x for x in bo if x[1] and isinstance(x[1][0],int)};weights=np.zeros(len(v))
  for _,s,t in cons:
   if t!=g[1][0] or s not in byid or byid[s][0]!='Deformer':continue
   for _,c,t2 in cons:
    if t2!=s or c not in byid:continue
    x=byid[c];inds=child(x,'Indexes');w=child(x,'Weights');
    if inds is not None:
     ids=inds[1][0];assert len(ids)==len(w[1][0]);assert np.all((ids>=0)&(ids<len(v)));np.add.at(weights,ids,w[1][0])
  assert np.allclose(weights,1,atol=.002),(name(g),weights.min(),weights.max())
 return True
if __name__=='__main__':
 shutil.copytree('/mnt/data/FlowerKingdom_StyleMatched/Unity',ROOT/'Unity',dirs_exist_ok=True); report=[]
 for src in sorted(W.glob('*/*.fbx')):
  role=src.parent.name; dest=A/'OriginalBees'/role;dest.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dest/src.name);shutil.copytree(src.parent/'Textures',dest/'Textures',dirs_exist_ok=True); s=ROOT/'SourceBlender'/role;s.mkdir(parents=True,exist_ok=True);shutil.copy2(src.with_suffix('.blend'),s/src.with_suffix('.blend').name);shutil.copytree(src.parent/'Textures',s/'Textures',dirs_exist_ok=True)
  a=audit(src);r={'role':role,'LOD0':a['triangles'],'clips':a['animations'],'source_sha256':hashlib.sha256(src.read_bytes()).hexdigest()}
  for level in [1,2]:
   d=dest/(src.stem+'_LOD'+str(level)+'.fbx');aa=opt(src,d,level);validate(src,d);r['LOD'+str(level)]=aa['triangles'];assert aa['animations']==a['animations']
  report.append(r);print(r,flush=True)
 (ROOT/'Bee_LOD_Audit.json').write_text(json.dumps(report,indent=2))
