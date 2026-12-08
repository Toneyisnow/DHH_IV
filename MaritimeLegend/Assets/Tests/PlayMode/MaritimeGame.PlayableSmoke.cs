#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using MaritimeLegend.Domain;
namespace MaritimeLegend {public partial class MaritimeGame {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void StartPlayableSmoke(){if(Environment.GetCommandLineArgs().Contains("-playableSmoke")){var game=FindAnyObjectByType<MaritimeGame>();if(game)game.StartCoroutine(game.PlayableSmoke());}}
 IEnumerator PlayableSmoke(){
  yield return null;
  string output=Path.GetFullPath("ArtSource/PlayableReview");Directory.CreateDirectory(output);SaveStore.TestDirectory=Path.Combine(output,"TestSaves");
  LiveGui.Camera.targetTexture=new RenderTexture(1920,1080,24);LiveGui.Camera.targetTexture.Create();
  for(int character=1;character<=8;character++){
   var choice=StateFactory.Appearance(c);choice.characterV2=character;choice.portraitV2=character.ToString("00")+"-C1";choice.equipmentMask=7;choice.wardrobeIndex=character==6?2:1;choice.headwear=2;choice.capeStyle=3;choice.accessoryStyle=2;
   SelectedCharacterPreview(choice);yield return null;
   var prev=RenderTexture.active;RenderTexture.active=creationImage;var image=new Texture2D(creationImage.width,creationImage.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,"character-"+character+".png"),image.EncodeToPNG());RenderTexture.active=prev;Destroy(image);
   if(creationActor.CharacterId!=character)throw new Exception("Character selection mismatch");
  }
  look=StateFactory.Appearance(c);look.characterV2=7;look.portraitV2="07-C1";look.equipmentMask=7;page="模板";yield return new WaitForSecondsRealtime(1);LiveGui.Capture(Path.Combine(output,"character-selection.png"));page="定制";yield return new WaitForSecondsRealtime(1);LiveGui.Capture(Path.Combine(output,"character-customize.png"));
  s=GameService.NewPlayable(c,0,"休闲",look,"可玩版验收",123);s.pendingEvents.Clear();g=new GameService(c,s);g.Workflow.Stop();paused=false;Change("城市");
  yield return new WaitForSecondsRealtime(2);
  if(currentCity.Diorama.PixelWalker.CharacterId!=look.characterV2)throw new Exception("City actor differs from selected appearance");
  var entered=SaveStore.Load(s.slot,true);if(entered.city!=0||entered.appearance.characterV2!=7||entered.appearance.equipmentMask!=7)throw new Exception("City entry autosave lost appearance");
  currentCity.Diorama.View.Render();LiveGui.Capture(Path.Combine(output,"selected-character-city.png"));
  Change("船坞");g.UpgradeStrength(0);Change("城市");
  if(SaveStore.Load(s.slot,true).ships[0].strength!=1)throw new Exception("Leaving shipyard did not save upgrade");
  Change("船坞");
  yield return new WaitForSecondsRealtime(2);LiveGui.Capture(Path.Combine(output,"shipyard.png"));
  page="市场";yield return new WaitForSecondsRealtime(2);TradeUiSmoke.CapturePanel(Path.Combine(output,"empty-holds.png"),tradePanel);
  if(s.ships.Any(sh=>sh.cargo.batches.Count!=0)){Debug.LogError("PLAYABLE_SMOKE_FAIL seeded cargo");Application.Quit(1);yield break;}
  foreach(var p in c.ports){if(!s.discovered.Contains(p.id))s.discovered.Add(p.id);if(!s.visited.Contains(p.id))s.visited.Add(p.id);}g.Depart(1);Change("航海");if(!SaveStore.Load(s.slot,true).atSea)throw new Exception("Departure autosave missing");EnsureManualSea();
  foreach(var port in worldSea.Map.ports){
   s.seaX=port.x;s.seaY=port.y;s.sailing.manualFollowers=null;worldSeaOwner=null;EnsureManualSea();seaStopped=true;
   float until=Time.realtimeSinceStartup+45;
   while((!worldSea.NavigationReady||!worldSea.HasPort(port.id))&&Time.realtimeSinceStartup<until)yield return new WaitForSecondsRealtime(.2f);
   if(!worldSea.NavigationReady||!worldSea.HasPort(port.id)){Debug.LogError("PLAYABLE_SMOKE_FAIL port "+port.name+" "+worldSea.Diagnostic);Application.Quit(1);yield break;}
   if(s.sailing.manualFollowers.Length!=1){Debug.LogError("PLAYABLE_SMOKE_FAIL follower count");Application.Quit(1);yield break;}
   worldSea.SetView(0,35);yield return new WaitForSecondsRealtime(.3f);worldSea.Capture(Path.Combine(output,"port-"+port.id+".png"));Debug.Log("PLAYABLE_PORT_PASS "+port.id+" "+port.name);
  }
  var discovered=worldSea.Map.Port(1);s.seaX=discovered.x;s.seaY=discovered.y;s.sailing.manualFollowers=null;worldSeaOwner=null;s.discovered.Remove(1);s.visited.Remove(1);EnsureManualSea();g.DiscoverNearbyCities();
  yield return new WaitForSecondsRealtime(2);LiveGui.Capture(Path.Combine(output,"discovery.png"));
  if(discoveryCity!=1||!g.CityDiscoveryOpen){Debug.LogError("PLAYABLE_SMOKE_FAIL discovery modal");Application.Quit(1);yield break;}
  g.CityDiscoveryOpen=false;discoveryCity=-1;SaveStore.Save(s);var loaded=SaveStore.Load(0);if(loaded.ships.Count!=2||loaded.home!=0){Debug.LogError("PLAYABLE_SMOKE_FAIL save");Application.Quit(1);yield break;}
  s.mode="经典";s.atSea=false;s.city=c.balance.quests.finalPort;s.pendingEvents.Clear();StartBattle(true);targetSails=false;
  for(int step=0;step<3000&&page=="战斗";step++){
   var delta=battleTarget-battlePlayer;battleAngle=Mathf.Atan2(delta.y,delta.x)+(delta.magnitude<460?Mathf.PI/2:0);
   if(battleCooldown<=0&&delta.magnitude<=c.balance.combat.playerRange&&Broadside(battlePlayer,battleTarget,battleAngle))Fire();BattleTick(.1f);
  }
  if(!s.ended||page!="结局"){Debug.LogError("PLAYABLE_SMOKE_FAIL final combat");Application.Quit(1);yield break;}
  yield return new WaitForSecondsRealtime(1);LiveGui.Capture(Path.Combine(output,"ending.png"));
  Debug.Log("PLAYABLE_FINAL_COMBAT_PASS");
  Debug.Log("PLAYABLE_SMOKE_PASS all catalog city renders, two ships, empty market holds, discovery image, save roundtrip");Application.Quit(0);
 }
}}
#endif
