using System;
using System.Linq;
namespace MaritimeLegend.Domain { public partial class GameService {
 public static PortSupply SupplyFor(Port port,string product)=>port.supplies?.FirstOrDefault(x=>x.product==product);
 public int MarketCapacity(int city,string product){var d=SupplyFor(C.ports[city],product);return d==null?(int)C.market.maxStock:Math.Max((int)C.market.maxStock,d.initial*2);}
 static void ApplyDesignInitial(Catalog c,Port port,MarketEntry entry){
  var d=SupplyFor(port,entry.product);if(d==null)return;
  entry.stock=0;entry.qualityStock=new int[c.market.qualityFactors.Length];
  // The design's initial stock is the total; retain the game's secondary-quality share.
  int secondary=(int)Math.Floor(d.initial*.1);
  entry.ChangeStock(c.initial.creation.starterMaterialQuality,d.initial-secondary);
  entry.ChangeStock(c.balance.economy.initialSecondaryQuality,secondary);
 }
 void EnsureMarketProducts(){foreach(var city in S.cities)foreach(var p in C.products)if(!city.market.Any(m=>m.product==p.id)){
  var entry=new MarketEntry{product=p.id,qualityStock=new int[C.market.qualityFactors.Length]};ApplyDesignInitial(C,C.ports[city.id],entry);city.market.Add(entry);
 }}
 void DesignMarketHour(CityState city,MarketEntry m,PortSupply d){
  m.supplyRemainder+=d.hourly;int added=(int)Math.Floor(m.supplyRemainder);m.supplyRemainder-=added;
  m.ChangeStock(C.initial.creation.starterMaterialQuality,Math.Max(0,Math.Min(added,MarketCapacity(city.id,m.product)-m.stock)));
  m.demandRemainder+=d.dailyDemand/C.balance.world.hoursPerDay;int demand=(int)Math.Floor(m.demandRemainder);m.demandRemainder-=demand;
  for(int q=0;q<C.market.qualityFactors.Length&&demand>0;q++){int take=Math.Min(demand,m.Stock(q));m.ChangeStock(q,-take);demand-=take;}
 }
}}
