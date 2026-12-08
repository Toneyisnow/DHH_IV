using System;
using System.IO;
using UnityEngine;
using MaritimeLegend.Domain;
namespace MaritimeLegend {public partial class MaritimeGame {
 string saveReturn="标题";
 readonly GameState[] slotPreviews=new GameState[7];
 readonly string[] slotErrors=new string[7];
 readonly bool[] slotExists=new bool[7];
 bool slotsCached;
 internal void OpenSlots(string mode){if(mode=="save"){Save(false);return;}saveReturn=page;slotMode=mode;paused=false;slotsCached=false;Change("存档");}
 void CacheSlots(){
  for(int i=0;i<7;i++){
   slotPreviews[i]=null;slotErrors[i]="";slotExists[i]=SaveStore.Exists(i);
   if(slotExists[i])try{slotPreviews[i]=SaveStore.Load(i);}catch(Exception ex){slotErrors[i]=ex.Message;}
  }
  slotsCached=true;
 }
 Texture2D CreateSlotPortrait(GameState state)=>V2SavePortrait.Create(state);
 void ActivateSlot(int index){
  slot=index;
  if(slotPreviews[index]!=null)Load(index,false);
  else if(!slotExists[index])Change("模板");
 }
 bool SlotButton(float x,float y,float w,float h,string value,bool enabled=true){bool old=LiveGui.enabled;LiveGui.enabled=old&&enabled;LiveGui.backgroundColor=new Color(.22f,.145f,.075f,.9f);bool clicked=LiveGui.Button(new Rect(x,y,w,h),value,button);LiveGui.enabled=old;LiveGui.backgroundColor=Color.white;if(clicked)sound.Cue(1);return clicked;}
 internal void Slots(SaveSelectionPresentation art){
  if(!slotsCached)CacheSlots();
  art.SetPreviews(slotPreviews,CreateSlotPortrait);
  bool enabled=LiveGui.enabled;
  int clicked=art.Draw(enabled);
  LiveGui.enabled=enabled;
  var caption=new GUIStyle(small){fontSize=22,alignment=TextAnchor.MiddleCenter};caption.normal.textColor=new Color(.95f,.86f,.65f);
  Label(620,35,680,48,"选择航海档案",caption);
  for(int i=0;i<7;i++){
   var q=art.Corners(i);float x=(q[2].x+q[3].x)/2,y=Mathf.Max(q[2].y,q[3].y)-6;
   var saved=slotPreviews[i];
   string cardLabel=saved!=null?saved.name+"  "+GameCalendar.Date(Math.Max(0,saved.sailing?.calendar?.elapsedGameDays??0)):slotExists[i]?"档案损坏 "+(i+1):"新档案"+(i+1);
   var cardCaption=new GUIStyle(caption){fontSize=18,wordWrap=false};
   Label(x-175,y,350,30,cardLabel,cardCaption);
  }
  if(clicked>=0)ActivateSlot(clicked);
  int focus=art.Focus;var preview=slotPreviews[focus];
  Fill(new Rect(0,997,1920,83),new Color(.025f,.018f,.009f,.88f));
  string info=preview!=null?preview.name:slotErrors[focus]!=""?"档案损坏，可尝试备份恢复":"新游戏";
  Label(270,1009,920,31,"档案 "+(focus+1)+"  /  "+info,small);
  string savedTime="";
  if(preview!=null)savedTime=DateTime.TryParse(preview.lastUtc,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind,out var timestamp)?timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"):preview.lastUtc;
  Label(270,1043,920,28,preview!=null?"最后存档时间："+savedTime:"鼠标选择 / 方向键移动 / Enter 确认",small);
  if(SlotButton(35,1012,195,48,"返回")){slotsCached=false;Change(saveReturn);}
  if(SlotButton(1210,1012,225,48,preview!=null?"读取档案":"新游戏",preview!=null||(!slotExists[focus]))){art.Select(focus);ActivateSlot(focus);}
  if(slotErrors[focus]!=""&&SlotButton(1690,1012,205,48,"尝试备份恢复"))Load(focus,false,true);
  LiveGui.MaskReferenceViewport();
 }
}}
