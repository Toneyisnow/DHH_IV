"""Validate every world tile and bake stable sea zones from nearest land (wrapped longitude)."""
import json, struct
from pathlib import Path
import numpy as np
from scipy.ndimage import distance_transform_edt, label
ROOT=Path(__file__).resolve().parents[1]
r=ROOT/'Assets/Resources'
atlas=json.loads((r/'Data/StreamedSeasV2/atlas.json').read_text(encoding='utf-8-sig'))
land=np.zeros((1024,2304),dtype=bool)
count=0
for k,ocean in enumerate(atlas['ocean']):
 if ocean: continue
 x,y=k%72,k//72
 data=(r/f'Data/StreamedSeasV2/Chunks/{x:02}_{y:02}.bytes').read_bytes()
 assert struct.unpack('<4i',data[:16])==(0x53563232,x,y,131)
 assert len(data)==16+131*131*12
 a=np.frombuffer(data,dtype='<f4',offset=16).reshape(3,131,131)
 assert np.isfinite(a).all()
 land[y*32:(y+1)*32,x*32:(x+1)*32]=(a[1,1:129,1:129].reshape(32,4,32,4).max(axis=(1,3))>=0)
 count+=1
# Every 5-unit cell overlapping land participates in the distance field.
d=distance_transform_edt(np.tile(~land,(1,3)))[:,2304:4608]*5
threshold=float(np.quantile(d[~land],.85))
zones=np.where(d<=30,0,np.where(d<=threshold,1,2)).astype('uint8')
(r/'Data/StreamedSeasV2/sea-zones.bytes').write_bytes(zones.tobytes())
ports=[p for f in (r/'Data/Cities').glob('ports*.json') for p in json.loads(f.read_text(encoding='utf-8-sig'))['ports']]
arts=json.loads((r/'Data/StreamedSeasV2/cities.json').read_text(encoding='utf-8-sig'))['ports']
assert {p['id'] for p in ports}=={p['id'] for p in atlas['ports']}=={p['gamePortId'] for p in arts}
for p in arts: assert (r/f"Models/ManualSailing/Ports3D/{p['id']}.json").exists(),p
report={'cities':len(ports),'world_tiles':2304,'validated_land_tiles':count,'implicit_ocean_tiles':sum(atlas['ocean']), 'zone_cell_units':5,'shallow_distance':30,'deep_distance':threshold,'water_zone_percent':{str(i):float(np.mean(zones[~land]==i)*100) for i in range(3)}}
for p in atlas['ports']: assert zones[min(1023,int(p['y']/5)),int(p['x']/5)]<2,p
out=ROOT/'Documentation/PlayableWorldAudit.json';out.write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report,indent=2))
