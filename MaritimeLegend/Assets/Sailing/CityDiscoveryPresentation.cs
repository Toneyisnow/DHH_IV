using UnityEngine;
using MaritimeLegend.Domain;
using GUI=MaritimeLegend.LiveGui;
namespace MaritimeLegend {public partial class MaritimeGame {
 int discoveryCity=-1;GameService discoveryOwner;
 void BeginCityDiscovery(){
  if(discoveryOwner!=g){discoveryOwner=g;discoveryCity=-1;}
  if(discoveryCity<0&&!paused&&!g.DialogueOpen&&g.TryTakeCityDiscovery(out discoveryCity)){g.CityDiscoveryOpen=true;seaStopped=true;Save(true);}
 }
 void CityDiscoveryUI(){
  if(discoveryCity<0||paused)return;
  bool enabled=GUI.enabled;GUI.enabled=true;
  Fill(new Rect(0,0,1920,1080),new Color(0,0,0,.65f));Panel(new Rect(570,230,780,610));
  Label(620,260,680,65,"发现"+c.ports[discoveryCity].name+"城市！",heading);
  var picture=Resources.Load<Texture2D>("Sprites/Cities/Sailing/"+discoveryCity);
  if(picture)GUI.DrawTexture(new Rect(630,345,660,360),picture,ScaleMode.ScaleToFit);
  if(Btn(750,745,420,60,"记入海图，继续探索")){discoveryCity=-1;g.CityDiscoveryOpen=false;Save(true);}
  GUI.enabled=enabled;
 }
}}
