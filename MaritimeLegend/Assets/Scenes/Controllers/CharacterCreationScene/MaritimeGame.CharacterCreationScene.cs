using System;
using System.Linq;
using UnityEngine;
using MaritimeLegend.Domain;
using GUI=MaritimeLegend.LiveGui;
namespace MaritimeLegend { public partial class MaritimeGame {
 static readonly string[] V2Names={"欧洲男","欧洲女","亚洲男","亚洲女","非洲男","非洲女","拉美男","拉美女"};
 GameObject creationStudio;Camera creationCamera;RenderTexture creationImage;CityPixelWalker creationActor;string creationKey;
 Texture SelectedCharacterPreview(Appearance appearance){
  int id=Mathf.Clamp(appearance.characterV2,1,8);string key=JsonUtility.ToJson(appearance);
  if(creationStudio==null){creationStudio=new GameObject("Character selection studio");creationStudio.transform.position=new Vector3(0,-1000,0);creationCamera=new GameObject("Portrait camera").AddComponent<Camera>();creationCamera.transform.SetParent(creationStudio.transform,false);creationCamera.transform.localPosition=new Vector3(0,2,-10);creationCamera.orthographic=true;creationCamera.orthographicSize=2.2f;creationCamera.clearFlags=CameraClearFlags.SolidColor;creationCamera.backgroundColor=new Color(.08f,.13f,.16f,1);creationCamera.cullingMask=1<<29;var light=new GameObject("Character preview light").AddComponent<Light>();light.transform.SetParent(creationStudio.transform,false);light.type=LightType.Directional;light.intensity=1.1f;light.cullingMask=1<<29;light.transform.localRotation=Quaternion.Euler(15,0,0);creationCamera.enabled=false;creationImage=new RenderTexture(400,560,24);creationCamera.targetTexture=creationImage;}
  if(creationKey!=key){if(creationActor!=null){creationActor.gameObject.SetActive(false);Destroy(creationActor.gameObject);}creationActor=CityPixelWalker.CreateSelected(creationStudio.transform,Shader.Find("Maritime/CitySprite"),appearance);creationActor.ApplySavedAppearance(appearance);foreach(var t in creationActor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=29;creationKey=key;}
  creationActor.Pose(0,4);creationCamera.Render();return creationImage;
 }
 internal void Templates(){
  if(look.characterV2<1){look=StateFactory.Appearance(c);look.characterV2=1;look.portraitV2="01-C1";}
  Label(85,50,1500,70,"创建人物  /  01 选择角色",heading);Label(90,125,1600,45,"角色和穿搭将随存档保存，并用于城市场景。",small);
  for(int i=0;i<8;i++){float x=90+i%4*445,y=200+i/4*325;Panel(new Rect(x,y,415,300));var a=StateFactory.Appearance(c);a.characterV2=i+1;a.portraitV2=(i+1).ToString("00")+"-C1";
   var portrait=CharacterChoicePortrait(i+1);if(portrait!=null)GUI.DrawTexture(new Rect(x+95,y+10,225,220),portrait,ScaleMode.ScaleToFit);
   if(Btn(x+20,y+240,375,48,V2Names[i]+(look.characterV2==i+1?" ✓":"")))look=a;
  }
  if(Btn(1380,930,420,65,"下一步 · 定制服装"))Change("定制");if(Btn(90,930,240,65,"返回选档"))Change("存档");
 }
 readonly Texture2D[] choicePortraits=new Texture2D[8];
 Texture2D CharacterChoicePortrait(int id){if(choicePortraits[id-1]==null)choicePortraits[id-1]=V2SavePortrait.CreatePreset(id.ToString("00")+"-C1");return choicePortraits[id-1];}
 internal void Customize(){
  Label(75,45,1600,65,"创建人物  /  02 穿搭与配饰",heading);Panel(new Rect(75,140,530,750));GUI.DrawTexture(new Rect(130,175,410,575),SelectedCharacterPreview(look),ScaleMode.ScaleToFit);Label(140,790,440,55,V2Names[look.characterV2-1]);
  Label(665,150,180,45,"家族继承人");playerName=GUI.TextField(new Rect(880,148,355,48),playerName,c.balance.ui.nameLength,field);
  bool modular=new[]{1,2,3,7,8}.Contains(look.characterV2);
  if(modular){string[] labels={"头饰","披风","配饰"};for(int i=0;i<3;i++){int bit=1<<i;if(Btn(665,260+i*100,530,65,labels[i]+((look.equipmentMask&bit)!=0?" ✓":" ○")))look.equipmentMask^=bit;}}
  else if(look.characterV2==6){for(int i=0;i<3;i++)if(Btn(665,260+i*100,530,65,CityCartoonWardrobe.Names[i]+(look.wardrobeIndex==i?" ✓":"")))look.wardrobeIndex=i;}
  else {
   if(Btn(665,260,530,65,"服装配色 C"+(look.clothingColor+1)))look.clothingColor=(look.clothingColor+1)%8;
   if(look.characterV2==4){if(Btn(665,360,530,65,"服装款式 "+(look.wardrobeIndex+1)))look.wardrobeIndex=1-look.wardrobeIndex;}
   if(look.characterV2==5){
    if(Btn(665,360,530,65,"头饰 "+look.headwear))look.headwear=(look.headwear+1)%4;
    if(Btn(665,460,530,65,"披风 "+look.capeStyle))look.capeStyle=(look.capeStyle+1)%7;
    if(Btn(665,560,530,65,"航海配饰 "+look.accessoryStyle))look.accessoryStyle=(look.accessoryStyle+1)%4;
   }
  }
  Panel(new Rect(1280,145,545,745));Label(1310,173,480,55,"从里斯本启航",heading);Label(1310,255,470,210,"初始城市：里斯本\n普通主船 + 小三角帆船\n999999金币 · 每船2个空货仓");
  if(Btn(1310,710,220,70,"休闲 · 无海战"+(mode=="休闲"?" ✓":"")))mode="休闲";if(Btn(1550,710,220,70,"经典 · 海战"+(mode=="经典"?" ✓":"")))mode="经典";
  if(Btn(1280,930,545,70,"从里斯本开启航程")){s=GameService.NewPlayable(c,slot,mode,look,string.IsNullOrWhiteSpace(playerName)?c.initial.game.name:playerName,smoke?MaritimeLegend.Tests.TestData.UInt("Smoke","seed"):(uint)DateTime.UtcNow.Ticks);s.settings=CatalogLoader.Copy(menuSettings);g=new GameService(c,s);home=s.home;selectedPort=(home+1)%c.ports.Length;industry=s.startingIndustries[0];Change("城市");Save(false);Notify("制造初始技能：配方、工艺、品质各1级；产业专长："+string.Join("、",s.startingIndustries.Select(i=>c.industries[i])));}if(Btn(75,930,300,70,"返回角色选择"))Change("模板");
 }
}}
