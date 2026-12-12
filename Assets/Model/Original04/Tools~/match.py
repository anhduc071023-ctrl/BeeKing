import json,shutil,struct,os,glob
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
R=Path('/mnt/data/FlowerKingdom_04'); A=R/'Unity/Assets/FlowerKingdom'; W=Path('/mnt/data/work04')
# original atlas cells (top-left origin), tileable mirrored samples; preserve authentic grain.
imgs={p.parent.parent.name:np.array(Image.open(p).convert('RGB')) for p in W.glob('*/Textures/*.png')}
def cell(role,x,y):return imgs[role][y*256+16:(y+1)*256-16,x*256+16:(x+1)*256-16]
# mapping of new palette to original atlas and deliberately selected environmental analogues
mapping={'black':('Guard',3,0),'dark':('Guard',2,0),'brown':('Guard',0,1),'rust':('Queen',0,3),'orange':('Queen',1,1),'gold':('Scout',1,1),'honey':('Guard',0,3),'wax':('Worker',0,2),'cream':('Worker',3,2),'pollen':('Worker',1,1),'green':('Scout',2,2),'leaf':('Scout',2,2),'stem':('Scout',1,3),'bark':('Guard',0,1),'barkdark':('Guard',2,0),'barklight':('Guard',1,0),'soil':('Guard',2,3),'silk':('Scout',2,1),'wing':('Worker',2,1),'vein':('Guard',3,1),'fur':('Worker',1,0),'fur_dark':('Guard',1,0),'fur_light':('Scout',1,0),'moss':('Scout',1,3),'moss_light':('Scout',2,2),'eye_glint':('Worker',3,2),'chitin_light':('Guard',0,3),'white':('Worker',3,2),'yellow':('Guard',3,3)}
# retain existing hue for environmental accents while sourcing original grain
keep={'leaf','stem','bark','barkdark','barklight','soil','moss','moss_light','honey','rust','vein','silk','orange','pollen'}
pal=A/'Textures/Palette.json';p=json.loads(pal.read_text()); rows=[];colors={}
for d in p['materials']:
 k=d['name'];before=d['hex'];old=np.array([int(before[i:i+2],16) for i in (1,3,5)])
 if k in mapping:
  pix=cell(*mapping[k]);med=np.median(pix,axis=(0,1));target=np.round(med*.75+old*.25).astype(int) if k not in keep else np.round(med*.30+old*.70).astype(int)
  # normalized luma grain, mirrored repeat across four quadrants; no seams at outer edges.
  gray=pix.mean(axis=2);grain=np.clip(gray/max(1,np.median(gray)),.78,1.22);grain=np.concatenate([grain,grain[:,::-1]],axis=1);grain=np.concatenate([grain,grain[::-1]],axis=0)
  tx=np.clip(grain[:,:,None]*target[None,None,:],0,255).astype('uint8');Image.fromarray(tx).resize((256,256),Image.Resampling.LANCZOS).save(A/'Textures'/f'{k}.png');d['hex']='#'+''.join(f'{x:02x}' for x in target);d['textureIsColor']=True
 else:d['textureIsColor']=False
 if k=='wing':d['alpha']=.31;d['smoothness']=.42
 if k in ('fur','fur_dark','fur_light','bark','soil','moss'):d['smoothness']=.18
 if k in ('wax','cream'):d['smoothness']=.38
 colors[k]=d;rows.append((k,before,d['hex']))
pal.write_text(json.dumps(p,indent=2))
# update existing geometry material representations, no proxy content retained.
for folder in [A/'Models/07_Bee_Proxies', *list((A/'RigParts').glob('Proxy_Bee_*'))]:
 if folder.exists():shutil.rmtree(folder)
man=A/'Models/Manifest.json';m=json.loads(man.read_text());m['models']=[x for x in m['models'] if not x['name'].startswith('Proxy_Bee_')];m['rigs']=[x for x in m['rigs'] if not x['name'].startswith('Proxy_Bee_')];man.write_text(json.dumps(m,indent=2))
lay=A/'Models/GardenLayout.json';l=json.loads(lay.read_text());
for it in l['items']:
 if it['name'].startswith('Proxy_Bee_'):it['name']=it['name'].replace('Proxy_Bee_','Bee_')
lay.write_text(json.dumps(l,indent=2))
for f in A.rglob('*.mtl'):
 lines=[];k=None
 for ln in f.read_text().splitlines():
  if ln.startswith('newmtl '):k=ln.split()[1]
  if k in colors:
   d=colors[k];h=d['hex'];rgb=[int(h[i:i+2],16)/255 for i in (1,3,5)]
   if ln.startswith('Kd '):ln='Kd '+' '.join(f'{c:.5f}' for c in rgb)
   if ln.startswith('d '):ln=f'd {d["alpha"]}'
  lines.append(ln)
 f.write_text('\n'.join(lines)+'\n')
for f in A.rglob('*.glb'):
 b=f.read_bytes();magic,ver,n=struct.unpack_from('<4sII',b);ln,typ=struct.unpack_from('<I4s',b,12); j=json.loads(b[20:20+ln]); tail=b[20+ln:]
 for mat in j.get('materials',[]):
  d=colors.get(mat.get('name')); 
  if not d:continue
  h=d['hex'];rgb=[int(h[i:i+2],16)/255 for i in (1,3,5)];mat.setdefault('pbrMetallicRoughness',{})['baseColorFactor']=rgb+[d['alpha']];mat['pbrMetallicRoughness']['roughnessFactor']=1-d['smoothness'];mat['alphaMode']='BLEND' if d['alpha']<1 else 'OPAQUE'
 raw=json.dumps(j,separators=(',',':')).encode();raw+=b' '*((-len(raw))%4);f.write_bytes(struct.pack('<4sII',magic,ver,20+len(raw)+len(tail))+struct.pack('<I4s',len(raw),typ)+raw+tail)
# patch builder to use color atlas correctly, use original bee prefab generator and improve framing/lighting.
b=A/'Editor/FlowerKingdomBuilder.cs';s=b.read_text().replace('public float alpha,smoothness;','public float alpha,smoothness; public bool textureIsColor;').replace('m.color=col;var tex=', 'm.color=d.textureIsColor?new Color(1,1,1,d.alpha):col;var tex=').replace('m.mainTextureScale=new Vector2(2,2);','m.mainTextureScale=new Vector2(2,2);m.enableInstancing=!transparentPlaceholder;'.replace('!transparentPlaceholder','d.alpha>=.99f')).replace('Debug.Log("Flower Kingdom prefabs built: "+man.models.Length);','OriginalBeeBuilder.Build();Debug.Log("Flower Kingdom prefabs built: "+(man.models.Length+4));').replace('cam.orthographicSize=11.5f;','cam.orthographicSize=8.5f;').replace('light.intensity=1.2f;','light.intensity=1.1f;');b.write_text(s)
# visual swatch sheet from actual output texture crops
img=Image.new('RGB',(1000,((len(rows)+4)//5)*126+75),'#202820');dr=ImageDraw.Draw(img);dr.text((20,18),'FLOWER KINGDOM / ORIGINAL ATLAS MATERIAL MATCH',fill='#e5d5b0');dr.text((20,40),'Left: previous tint    Right: new tint and atlas grain',fill='#c9c2a7')
for idx,(k,old,new) in enumerate(rows):
 x=20+idx%5*196;y=70+idx//5*126;dr.rectangle((x,y,x+64,y+80),fill=old);dr.rectangle((x+66,y,x+176,y+80),fill=new);t=A/'Textures'/f'{k}.png'
 if t.exists() and colors[k].get('textureIsColor'):img.paste(Image.open(t).resize((110,80)),(x+66,y))
 dr.text((x,y+87),k,fill='#e5d5b0')
img.save(R/'Material_Match.png');shutil.copy2(W/'texture_sheet.jpg',R/'Original_Atlases.jpg');print(len(m['models']), 'non-bee asset models',len(mapping),'atlas matched materials')
