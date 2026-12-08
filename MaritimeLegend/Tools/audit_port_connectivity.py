"""Check accessible ocean near each berth; --repair relocates isolated berths to nearby open water."""
import json,sys
from pathlib import Path
import numpy as np
from scipy.ndimage import label
root=Path(__file__).resolve().parents[1];r=root/'Assets/Resources/Data/StreamedSeasV2';a=json.loads((r/'atlas.json').read_text());water=np.ones((2048,4608),bool)
for k,o in enumerate(a['ocean']):
 if o:continue
 x,y=k%72,k//72;c=np.frombuffer((r/f'Chunks/{x:02}_{y:02}.bytes').read_bytes(),dtype='<f4',offset=16).reshape(3,131,131)[1]
 water[y*64:(y+1)*64,x*64:(x+1)*64]=c[1:129:2,1:129:2] < -9*960/1672
labels,n=label(water);counts=np.bincount(labels.ravel());counts[0]=0;connected={int(counts.argmax())}
while True:
 old=len(connected)
 for l,rgt in zip(labels[:,0],labels[:,-1]):
  if l and rgt and (int(l) in connected or int(rgt) in connected):connected.update((int(l),int(rgt)))
 if old==len(connected):break
result=[]
for p in a['ports']:
 ix,iy=round(p['x']/2.5)%4608,min(2047,round(p['y']/2.5));ok=int(labels[iy,ix]) in connected
 item={'id':p['id'],'name':p['name'],'original_berth':[p['x'],p['y']]}
 if not ok and '--repair' in sys.argv:
  options=[]
  for dy in range(-32,33):
   for dx in range(-32,33):
    xx=(ix+dx)%4608;yy=iy+dy
    if 0<=yy<2048 and int(labels[yy,xx]) in connected:options.append(((dx*2.5)**2+(dy*2.5)**2,xx*2.5,yy*2.5))
  assert options,p
  dist,p['x'],p['y']=min(options);item['relocation_units']=dist**.5;ok=True
 item['berth']=[p['x'],p['y']];item['connected']=ok;result.append(item);print(p['name'],ok,item.get('relocation_units',0))
assert all(p['connected'] for p in result)
if '--repair' in sys.argv:(r/'atlas.json').write_text(json.dumps(a,ensure_ascii=False,indent=2),encoding='utf-8')
(root/'Documentation/PortConnectivityAudit.json').write_text(json.dumps({'sample_step':2.5,'clearance':9*960/1672,'ports':result},ensure_ascii=False,indent=2),encoding='utf-8')
