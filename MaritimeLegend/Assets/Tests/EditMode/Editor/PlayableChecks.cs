#if UNITY_EDITOR || MANUAL_SAILING_CHECKS
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using MaritimeLegend.Domain;
namespace MaritimeLegend.Editor {
public static class PlayableChecks {
 static int checks;static void Check(bool ok,string message){checks++;if(!ok)throw new Exception("PLAYABLE: "+message);}
 sealed class OpenWater:IStreamedSeaNavigation {public bool Loading=>false;public void ResolveMove(double x,double y,double nx,double ny,out double a,out double b){a=WorldMap.Wrap(nx);b=WorldMap.ClampY(ny);}}
 static void CheckSaves(Catalog c){
  string previous=SaveStore.TestDirectory;SaveStore.TestDirectory=Path.GetFullPath("Temp/SaveChecks/"+Guid.NewGuid().ToString("N"));
  try{
   var s=GameService.NewPlayable(c,0,"休闲",new Appearance(),"Save checks",123);
   for(int i=0;i<13;i++){s.gold=i;SaveStore.Save(s,i%2==0);}
   Check(SaveStore.PathFor(0)==SaveStore.PathFor(0,true)&&!File.Exists(Path.Combine(SaveStore.DirectoryPath,"slot0.auto.json")),"one file for all save callers");
   Check(SaveStore.Load(0).gold==12&&SaveStore.Load(0,true).gold==12,"current slot contains latest progress");
   var backups=SaveStore.Backups(0);Check(backups.Length==10,"exactly ten previous saves retained");
   for(int i=0;i<10;i++){var env=JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(backups[i]));Check(JsonUtility.FromJson<GameState>(env.payload).gold==11-i,"backup chronological contents "+i);}
   Check(!SaveProgress.NeedsSave(s),"successful save acknowledges discoveries and exploration");
   for(int i=0;i<299;i++)s.sailing.streamedExploration.Add(new StreamedHex{x=i,value=1});
   Check(!SaveProgress.NeedsSave(s),"299 new fog tiles do not trigger save");
   s.sailing.streamedExploration.Add(new StreamedHex{x=299,value=1});Check(SaveProgress.NeedsSave(s),"300 new fog tiles trigger save");
   SaveStore.Save(s);s=SaveStore.Load(0);Check(!SaveProgress.NeedsSave(s),"reload does not count known fog again");
   foreach(var tile in s.sailing.streamedExploration)tile.value=2;Check(!SaveProgress.NeedsSave(s),"partial to full visibility does not count twice");
   s.discovered.Add(1);Check(SaveProgress.NeedsSave(s),"new city triggers immediate save");
   string before=File.ReadAllText(SaveStore.PathFor(0));Directory.CreateDirectory(SaveStore.PathFor(0)+".tmp");bool failed=false;
   try{SaveStore.Save(s);}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
   Check(failed&&File.ReadAllText(SaveStore.PathFor(0))==before&&SaveProgress.NeedsSave(s),"failed write preserves current file and pending checkpoint");
   Directory.Delete(SaveStore.PathFor(0)+".tmp");SaveStore.Save(s);Check(!SaveProgress.NeedsSave(s),"failed checkpoint retries successfully");
   File.WriteAllText(SaveStore.PathFor(0),"broken");File.WriteAllText(SaveStore.Backups(0)[0],"broken");
   Check(SaveStore.Load(0,false,true)!=null,"recovery skips corrupt latest backup");
   // Old auto progress is imported on load, then no longer competes with the unified file.
   s.slot=1;s.gold=100;SaveStore.Save(s);string legacy=Path.Combine(SaveStore.DirectoryPath,"slot1.auto.json");
   File.Move(SaveStore.PathFor(1),legacy);s.gold=50;SaveStore.Save(s);
   var oldEnvelope=JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(SaveStore.PathFor(1)));oldEnvelope.unified=false;
   File.WriteAllText(SaveStore.PathFor(1),JsonUtility.ToJson(oldEnvelope));
   File.WriteAllText(legacy,File.ReadAllText(legacy));
   // Use payload timestamps, not filesystem copy times.
   var newer=JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(legacy));
   var older=JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(SaveStore.PathFor(1)));
   File.WriteAllText(legacy,JsonUtility.ToJson(older));File.WriteAllText(SaveStore.PathFor(1),JsonUtility.ToJson(newer).Replace("\"unified\":true","\"unified\":false"));
   Check(SaveStore.Load(1).gold==50,"latest legacy progress selected");
   var migrated=SaveStore.Load(1);migrated.gold=200;SaveStore.Save(migrated);Check(SaveStore.Load(1).gold==200,"unified save supersedes legacy auto file");
  }finally{SaveStore.TestDirectory=previous;}
 }
 public static void Run(){
  var c=CatalogLoader.Load();var s=GameService.NewPlayable(c,0,"休闲",new Appearance(),"Playable check",123);var g=new GameService(c,s);
  CheckSaves(c);
  Check(c.ports[s.city].name=="里斯本"&&s.home==s.city,"Lisbon start");Check(s.gold==999999,"gold");Check(s.ships.Count==2&&s.ships[0].type==1&&s.ships[1].type==0,"two initial ship types");
  Check(s.ships.All(sh=>sh.strength==0&&sh.cargoSlotCount==2&&sh.cargo.batches.Count==0),"empty two-slot holds");Check(new TradeSession(g).holds.Take(2).All(h=>h.slotLimit==2),"trade respects slots");
  // Simulate a save from before additional ports were introduced.
  var legacy=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));legacy.cities.RemoveRange(8,legacy.cities.Count-8);
  string kept=JsonUtility.ToJson(legacy.cities[0]);uint savedSeed=legacy.seed;int savedGold=legacy.gold;
  new GameService(c,legacy);
  Check(legacy.cities.Count==c.ports.Length&&legacy.seed==savedSeed&&legacy.gold==savedGold,"append ports without changing saved progress or random sequence");
  Check(JsonUtility.ToJson(legacy.cities[0])==kept,"existing city inventory and factories preserved");
  foreach(var city in legacy.cities.Skip(8)){
   Check(!city.license&&!legacy.discovered.Contains(city.id),"new ports remain undiscovered and unlicensed");
   foreach(var entry in city.market.Where(m=>c.ports[city.id].raw.Contains(m.product)))Check(GameService.SupplyFor(c.ports[city.id],entry.product) is PortSupply d?entry.stock==d.initial:entry.Stock(5)==100&&entry.Stock(4)>=1&&entry.Stock(4)<=20,"migrated city initial stock");
  }
  string migrated=JsonUtility.ToJson(legacy);new GameService(c,legacy);Check(JsonUtility.ToJson(legacy)==migrated,"port migration is idempotent");
  s.appearance.characterV2=7;s.appearance.equipmentMask=5;s.appearance.wardrobeIndex=1;s.appearance.portraitV2="07-C1";
  s.sailing.streamedExploration.Add(new StreamedHex{x=105,y=37,value=2});s.sailing.calendar.elapsedGameDays=42;
  SaveStore.TestDirectory=Path.GetFullPath("Temp/GlobalSaveChecks");try{SaveStore.Save(s,true);var restored=SaveStore.Load(s.slot,true);Check(JsonUtility.ToJson(restored)==JsonUtility.ToJson(s),"full disk snapshot preserves appearance, stats, factories, calendar, money, discoveries and fog");}finally{SaveStore.TestDirectory=null;}
  Check(s.discovered.Contains(s.city)&&s.visited.Contains(s.city),"starting city already discovered");
  var report=new StringBuilder("城市,商品,品质5初始量,品质4初始量,一小时后总量,24小时后总量\n");var before=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));g.MarketHour();var hour=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));for(int i=1;i<24;i++)g.MarketHour();
  foreach(var city in before.cities)foreach(var m in city.market){var product=c.Product(m.product);int h=hour.cities[city.id].market.First(e=>e.product==m.product).stock,day=s.cities[city.id].market.First(e=>e.product==m.product).stock;
   if(product.category=="R"&&c.ports[city.id].raw.Contains(product.id)){var d=GameService.SupplyFor(c.ports[city.id],m.product);if(d==null){Check(m.Stock(5)==100&&m.Stock(4)>=1&&m.Stock(4)<=20,"raw initial stock");Check(h==m.stock+5&&day==Math.Min(240,m.stock+120),"raw replenishment");}else{Check(m.stock==d.initial,"design initial stock");Check(Math.Abs(day-(d.initial+Math.Floor(d.hourly*24)-Math.Floor(d.dailyDemand)))<=2,"design 24-hour supply and consumption");}}
   report.Append(c.ports[city.id].name+","+product.name+","+m.Stock(5)+","+m.Stock(4)+","+h+","+day+"\n");
  }
  Directory.CreateDirectory("Documentation");File.WriteAllText("Documentation/CityEconomyAudit.csv",report.ToString(),new UTF8Encoding(true));
  s=before;g=new GameService(c,s);int gold=s.gold;g.UpgradeStrength(0);Check(s.ships[0].strength==1&&s.gold==gold-c.balance.upgrades.shipPrice&&!g.FleetCanEnterDeepWater,"all escorts need strength");g.UpgradeStrength(1);Check(g.FleetCanEnterDeepWater,"deep unlock");
  g.UpgradeStrength(0);g.UpgradeStrength(0);gold=s.gold;g.UpgradeStrength(0);Check(s.ships[0].strength==3&&s.gold==gold,"strength cap without charge");
  for(int i=0;i<4;i++)g.UpgradeCargo(0);gold=s.gold;g.UpgradeCargo(0);Check(s.ships[0].cargoSlotCount==6&&s.gold==gold,"slot cap without charge");
  s=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));g=new GameService(c,s);Check(s.ships[0].strength==3&&s.ships[0].cargoSlotCount==6&&s.city==0,"save roundtrip");
  s.pendingEvents.Clear();var map=JsonUtility.FromJson<WorldMapManifest>(Resources.Load<TextAsset>("Data/WorldMap/world").text);map.Validate();g.Depart(1);g.EnterStreamedSailing(map);g.SeaNavigation=new OpenWater();
  // Locate a real ordinary/deep boundary in the baked map and sail across it.
  double bx=0,by=0;bool found=false;for(int y=1;y<1023&&!found;y++)for(int x=1;x<2303&&!found;x++)if(SeaZones.At(x*5,y*5)==1&&SeaZones.At((x+1)*5,y*5)==2){bx=(x+1)*5-.001;by=y*5;found=true;}
  Check(found,"deep boundary exists");s.seaX=bx;s.seaY=by;s.heading=0;s.wind=0;s.trim=.5;s.ships[0].strength=0;g.Sail(1,1);Check(g.DeepWaterBlocked&&s.seaX==bx,"unupgraded fleet blocked");s.ships[0].strength=1;g.Sail(1,1);Check(!g.DeepWaterBlocked&&s.seaX!=bx,"upgraded fleet crosses");
  s.discovered.Clear();s.visited.Clear();var port=map.Port(1);s.seaX=WorldMap.Wrap(port.x+g.WorldCityDiscoveryRadius+1);s.seaY=port.y;g.DiscoverNearbyCities();Check(!s.discovered.Contains(1),"outside half vision");s.seaX=port.x;g.DiscoverNearbyCities();Check(s.discovered.Contains(1),"inside half vision discovered");int n=0;while(g.TryTakeCityDiscovery(out _))n++;g.DiscoverNearbyCities();Check(!g.TryTakeCityDiscovery(out _)&&n>0,"discovery once");
  foreach(string mode in new[]{"休闲","经典"}){
   var end=GameService.NewPlayable(c,0,mode,new Appearance(),"Ending",123);end.pendingEvents.Clear();end.finalVoyage=true;var service=new GameService(c,end);service.Depart(c.balance.quests.finalPort);service.EnterStreamedSailing(map);var final=map.Port(c.balance.quests.finalPort);end.seaX=final.x;end.seaY=final.y;service.Arrive();
   Check(mode=="休闲"?end.ended&&end.screen=="结局":!end.ended&&end.finalStage==1,"terminal arrival "+mode);
  }
  Debug.Log("PLAYABLE_CHECKS_PASS "+checks);
 }
}
}
#endif
