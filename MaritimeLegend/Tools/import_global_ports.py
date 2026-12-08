"""Import the supplied 1024 design, preserving legacy IDs and explicit aliases.
Coordinates are approximate gameplay coastal anchors, refined against terrain below.
"""
import csv,json,copy,random
from pathlib import Path
import numpy as np
from scipy.ndimage import label, distance_transform_edt
root=Path(__file__).resolve().parents[1]; res=root/'Assets/Resources'; data=res/'Data'; source=root/'Documentation/Design1024'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf-8')
rows=list(csv.DictReader((source/'航海世家_港口候选清单.csv').open(encoding='utf-8-sig')))
economy=list(csv.DictReader((source/'航海世家_城市原料产量价格模拟.csv').open(encoding='utf-8-sig')))
assert len(rows)==161
# Same order as supplied CSV, longitude/latitude. Inland cities use coastal approach ports.
coords='''
0.6,51.5 -2.7,51.5 -6.2,53.3 -3.2,56 4.5,52.5 4.1,52 4.2,51.4 3.2,51.3 8.7,53.9 8.5,53.6 10.9,54 12.6,55.7 10.7,59.9 5.3,60.4 18.7,59.3 24,57.1 18.7,54.4 18.3,57.6 11.8,57.7 29.5,60
-9.1,38.7 -8.7,41.1 -6.4,36.8 -6.3,36.5 -4.4,36.7 -0.3,39.4 2.2,41.4 -3.8,43.5 -1.1,45.5 -2.2,47.3 -1.2,46.2 -3,43.4 -15.4,28.1 -16.9,32.6
5.3,43.3 8.9,44.4 10.3,43.6 12.3,45.4 14.3,40.8 15.3,37.1 13.4,38.1 10.2,43.5 23.6,37.9 25.1,35.3 33.6,34.9 18.1,42.7 29,41 22.9,40.6 35.5,33.9 29.9,31.2 31.8,31.5 34.7,32 13.2,32.9 10.3,36.8 3.1,36.8 -5.3,35.9
-16.4,20.6 -23.5,14.9 -15.6,11.9 -4,5.2 -0.2,5.5 5.2,5.5 6.7,0.3 13.2,-8.8 13.4,-12.6 -13.2,8.5 9.5,4
18.4,-33.9 34.7,-20.2 40.7,-15 39.7,-4 40.1,-3.2 45.3,2 39.2,-6.2 39.5,-9 49.4,-18.2 31,-29.9
45,12.8 58.6,23.6 56.5,27.1 48.5,29.9 39.1,21.5 32.6,29.9 39.5,15.6 54,12.6 73.8,15.4 75.8,11.3 76.2,10 79.8,6.9 71,20.7 72.5,22.3 72.8,18.9
102.2,2.2 95.3,5.6 104.9,-2.3 106.8,-6.1 112.7,-7.2 104.9,-2.3 115,4.9 120.9,14.6 119.4,-5.1 128.2,-3.7 129.9,-4.5 127.4,0.8 125.6,-8.5 115.2,-8.7 104,-1
113.6,22.2 118.7,24.9 120.8,30.3 121.9,29.9 119.7,26 113.6,22.8 120.2,23 121.4,25.2 121.7,25.1 129.9,32.7 135.4,34.7 135.4,34.6 139.8,35.6 127.7,26.2 126.6,37.5 129.1,35.1 124.4,39.8 108.2,16.1 106.7,20.8
-82.4,23.1 -75.9,20 -69.9,18.5 -76.8,18 -96.1,19.2 -89.7,21.3 -86,15.9 -79.5,9 -79.7,9.6 -75.5,10.4 -67,10.6 -71.6,10.7 -63.9,11 -90.8,13.9
-34.9,-8.1 -38.5,-13 -43.2,-22.9 -52.3,4.9 -58.4,-34.6 -56.2,-34.9 -77.2,-12 -71.6,-33 -77.1,-12.1 -44.3,-2.5
-71,42.4 -74,40.7 -71.2,46.8 -122.4,37.8 -99.9,16.8 151.2,-33.9 147.3,-42.9 174.8,-36.8 178.4,-18.1 144.8,13.5 -149.6,-17.5
'''
coords=[tuple(map(float,s.split(','))) for s in coords.split()];assert len(coords)==len(rows)
aliases={'雅加达':'巴达维亚','巴邻旁':'巨港','特尔纳特':'德尔纳特'}
regions={'北欧':'north_sea','西欧':'mediterranean_sea','地中海':'mediterranean_sea','西非':'africa','东南非':'africa','阿拉伯印度':'indian_ocean','东南亚':'southeast_asia','东亚':'east_asia','加勒比中美':'new_world','南美':'new_world','北美大洋洲':'new_world'}
manifest=read(data/'manifest.json');ports=sorted([p for f in (data/'Cities').glob('ports*.json') for p in read(f)['ports'] if p['id']<19],key=lambda p:p['id']);arts=read(data/'StreamedSeasV2/cities.json')['ports'];arts=[p for p in arts if p['gamePortId']<19]
atlas=read(data/'StreamedSeasV2/atlas.json');atlas['ports']=[p for p in atlas['ports'] if p['id']<19]
defaults=read(data/'Sailing/defaults.json');defaults['sailingDefaults']['portRegions']=defaults['sailingDefaults']['portRegions'][:19]
products={p['name']:p for f in (data/'Products').glob('products-*.json') for p in read(f)['products']}
if '海盐' not in products:
 salt=copy.deepcopy(products['小麦']);salt.update(id='sea_salt',name='海盐',basePrice=15,allowedCities=[])
 products['海盐']=salt;write(data/'Products/products-08.json',{'products':[salt]})
 order=read(data/'Products/order.json');order['productOrder'].append('sea_salt');write(data/'Products/order.json',order)
if 'Products/products-08' not in manifest['content']:manifest['content'].insert(9,'Products/products-08')
rawaliases={'宝石原石':'原石','原木':'木材'}
print('raw products',[(k,v['id']) for k,v in products.items() if v['category']=='R'])
mapping=[]
for row,(lon,lat) in zip(rows,coords):
 name=aliases.get(row['城市'],row['城市']);p=next((p for p in ports if p['name']==name),None)
 if p is None:
  i=len(ports);p=copy.deepcopy(ports[0]);p.update(id=i,name=name,cityKey=f'GlobalPort{i}City',x=(lon+180)/360,y=(80-lat)/160,raw=[],trait=row['区域']+'贸易港',region=0,qualityBonus=0,productionLevelBonus=0,productionFeeFactors=[1]*8,productionDurationFactors=[1]*8);ports.append(p)
  defaults['sailingDefaults']['portRegions'].append(regions[row['区域']]);atlas['ports'].append(dict(id=i,name=name,x=(lon+180)*32,y=(lat+80)*32,longitude=lon,latitude=lat))
  art=dict(id=f'global_port_{i}',name=name,gamePortId=i,height=13,aspect=1.55);arts.append(art)
  template='hangzhou' if row['区域']=='东亚' else 'malacca' if row['区域']=='东南亚' else 'goa' if row['区域']=='阿拉伯印度' else 'alexandria' if row['区域'] in ('西非','东南非') else 'lisbon'
  layout=read(res/f'Models/ManualSailing/Ports3D/{template}.json');rng=random.Random(i)
  for b in layout['buildings']:b['h']*=rng.uniform(.85,1.25)
  layout['wall']=[min(1,max(0,x*rng.uniform(.9,1.1))) for x in layout['wall']]
  write(root.parent/f"ArtSource/ManualSailingV2/Ports3D/{art['id']}.json",layout)
  write(res/f"Models/ManualSailing/Ports3D/{art['id']}.json",layout)
 # Duplicate Palembang rows deliberately use the later 巴邻旁 economic scenario;
 # do not sum two alternative estimates for one city. See GlobalCityScopeAudit.txt.
 p['supplies']=[]
 for e in economy:
  if e['城市']!=row['城市']:continue
  product=products.get(e['原料']) or products.get(rawaliases.get(e['原料'],''));assert product and product['category']=='R',e['原料']
  p['supplies'].append(dict(product=product['id'],hourly=float(e['每小时补货']),initial=int(float(e['初始库存'])),basePrice=float(e['当地初始基准价']),dailyDemand=float(e['每日NPC估计需求'])))
 p['raw']=[x['product'] for x in p['supplies']]+(['p44'] if 'p44' in p['raw'] else [])
 mapping.append(dict(source=row['城市'],id=p['id'],name=p['name'],region=row['区域'],anchor=[lon,lat]))
# Legacy ports not listed retain existing supplies, identity and progress.
write(source/'CityMapping.json',dict(sourceRows=161,uniqueSourceCities=len(set(x['id'] for x in mapping)),runtimeCities=len(ports),mapping=mapping))
# Snap new anchors to connected coastal water; do not change already tested legacy berths.
water=np.ones((2048,4608),bool);height=np.zeros_like(water,dtype=np.float32);coast=np.full_like(height,-1000)
for k,o in enumerate(atlas['ocean']):
 if o:continue
 x,y=k%72,k//72;a=np.frombuffer((data/f'StreamedSeasV2/Chunks/{x:02}_{y:02}.bytes').read_bytes(),dtype='<f4',offset=16).reshape(3,131,131)
 height[y*64:(y+1)*64,x*64:(x+1)*64]=a[0,1:129:2,1:129:2];coast[y*64:(y+1)*64,x*64:(x+1)*64]=a[1,1:129:2,1:129:2]
water=coast < -9*960/1672;labels,n=label(water);counts=np.bincount(labels.ravel());counts[0]=0;connected={int(counts.argmax())}
for _ in range(4):
 for l,r in zip(labels[:,0],labels[:,-1]):
  if l and r and (int(l) in connected or int(r) in connected):connected.update((int(l),int(r)))
valid=np.isin(labels,list(connected))&(coast>-25)
yy,xx=np.where(valid)
placement=[];occupied=[]
for p in atlas['ports']:
 if p['id']<19:occupied.append((p['x'],p['y']));continue
 ox,oy=p['x'],p['y'];dx=np.abs(xx*2.5-ox);dx=np.minimum(dx,11520-dx);score=dx**2+(yy*2.5-oy)**2
 # Keep neighbouring city berths distinct, including Osaka/Sakai and Lima/Callao.
 for j in np.argsort(score)[:10000]:
  bx,by=float(xx[j]*2.5),float(yy[j]*2.5)
  if all((bx-x)**2+(by-y)**2>30**2 for x,y in occupied):break
 else:raise ValueError(p)
 p['x'],p['y']=bx,by;occupied.append((bx,by));placement.append(dict(id=p['id'],name=p['name'],anchor=[ox,oy],berth=[bx,by],offset=float(score[j]**.5)))
write(root/'Documentation/GlobalPortPlacement.json',placement)
write(data/'StreamedSeasV2/atlas.json',atlas);write(data/'StreamedSeasV2/cities.json',{'ports':arts});write(data/'Sailing/defaults.json',defaults)
# The legacy world uses a different coastline. Keep its validated existing berths,
# and independently snap newly introduced ones instead of copying streamed coordinates.
old=read(data/'WorldMap/world.json');previous={p['id']:p for p in old['ports']}
legacy=np.full((2048,4608),1000,dtype=np.float32)
for f in (data/'WorldMap/Chunks').glob('*.bytes'):
 x,y=map(int,f.stem.split('_'));a=np.frombuffer(f.read_bytes(),dtype='<f4',offset=16).reshape(67,67)
 legacy[y*64:(y+1)*64,x*64:(x+1)*64]=a[1:65,1:65]
ly,lx=np.where((legacy>=4)&(legacy<30))
old['ports']=[]
for p in atlas['ports']:
 q=copy.deepcopy(previous.get(p['id'],p))
 if p['id'] not in previous:
  dx=np.abs(lx*2.5-p['x']);dx=np.minimum(dx,11520-dx);j=np.argmin(dx**2+(ly*2.5-p['y'])**2);q['x'],q['y']=float(lx[j]*2.5),float(ly[j]*2.5)
 old['ports'].append(q)
write(data/'WorldMap/world.json',old)
# Chunk JSON by actual UTF8 byte size (catalog limit16KiB).
paths=[];batch=[]
def flush():
 idx=len(paths);name='Cities/ports' if idx==0 else f'Cities/ports-{idx:02}';write(data/(name+'.json'),{'ports':batch});paths.append(name)
for p in ports:
 if batch and len(json.dumps({'ports':batch+[p]},ensure_ascii=False,indent=2).encode())>15000:flush();batch=[]
 batch.append(p)
if batch:flush()
manifest['content']=[x for x in manifest['content'] if not x.startswith('Cities/ports')];manifest['content'][17:17]=paths;write(data/'manifest.json',manifest)
print('Imported',len(rows),'rows into',len(ports),'ports;',len(paths),'files')
