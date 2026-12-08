using System;
using UnityEngine;
namespace MaritimeLegend.Domain {
// Baked from distance to land. 0 shallow, 1 ordinary, 2 deep; independent of progress/weather.
public static class SeaZones {
 static byte[] cells;
 public static int At(double x,double y){
  if(cells==null){cells=Resources.Load<TextAsset>("Data/StreamedSeasV2/sea-zones").bytes;if(cells.Length!=2304*1024)throw new InvalidOperationException("Invalid sea zones");}
  return cells[Math.Min(1023,(int)(WorldMap.ClampY(y)/5))*2304+(int)(WorldMap.Wrap(x)/5)];
 }
 public static string Name(double x,double y)=>new[]{"浅水区","普通水区","深水区"}[At(x,y)];
 public static bool CrossesDeep(double x,double y,double nx,double ny){
  double dx=WorldMap.DeltaX(x,nx),dy=ny-y;int n=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy)/2));
  for(int i=1;i<=n;i++)if(At(x+dx*i/n,y+dy*i/n)==2)return true;return false;
 }
}
public partial class GameService {
 public bool DeepWaterBlocked {get;private set;}
 bool AllowSeaMove(double x,double y,double nx,double ny){DeepWaterBlocked=!FleetCanEnterDeepWater&&SeaZones.CrossesDeep(x,y,nx,ny);return !DeepWaterBlocked;}
}
}
