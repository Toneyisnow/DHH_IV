using System;
using System.Collections.Generic;
using UnityEngine;
using MaritimeLegend.Domain;
namespace MaritimeLegend {
[Serializable] public class SpriteUv {public float x,y,width,height;public static implicit operator Rect(SpriteUv v)=>new Rect(v.x,v.y,v.width,v.height);}
[Serializable] public class SpriteRectCatalog {public SpriteUv[] rects;public int columns,rows;}
public sealed partial class CityDiorama : MonoBehaviour {
 public Camera View {get;private set;} public RenderTexture Image {get;private set;} public Transform Player {get;private set;}
 public Rect ScreenViewport=new Rect(32,35,1516,932);public string Status="点击石板道路行走，走近地点后进入。";
 public int WeatherIndex {get;private set;}public string WeatherName=>new[]{"晴日浮尘","港湾海雾","微雨潮汐"}[WeatherIndex];
 public readonly Dictionary<string,Vector3> Landmarks=new Dictionary<string,Vector3>();
 public int Facing {get;private set;}public int PathLength=>path.Count;public float WalkedDistance {get;private set;}
 CityDefinition definition;CityLens lens;Light sun;Material stone,wall,wood,metal,water;
 readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();readonly List<Rect> obstacles=new List<Rect>();readonly List<Transform> flags=new List<Transform>();readonly List<ParticleSystem> atmosphere=new List<ParticleSystem>();
 CityWalkGrid grid;List<Vector3> path=new List<Vector3>();string arrival="";bool venice;Transform shadow;MaritimeGame game;WorldSession world;
 public CityPixelWalker PixelWalker {get;private set;}
 public void CyclePlayerCharacter(){
  var previous=PixelWalker;
  int[] order={5,6,4,1,2,3,7,8};
  int next=order[(Array.IndexOf(order,previous.CharacterId)+1)%order.Length];
  var replacement=CityPixelWalker.CreateCartoon(Player,definition.spriteShader,next);
  replacement.transform.rotation=previous.transform.rotation;
  replacement.CopyMotionFrom(previous);
  PixelWalker=replacement;walkerQuad=replacement.transform;
  CityPixelWalker.SelectPlayerVisual(next);
  previous.gameObject.SetActive(false);Destroy(previous.gameObject);
 }
 const int ArtLayer=20,FloorLayer=21;
 T Own<T>(T o)where T:UnityEngine.Object {owned.Add(o);return o;}
 public void Initialize(CityDefinition city){definition=city;venice=city.cityId==2;game=FindAnyObjectByType<MaritimeGame>();world=FindAnyObjectByType<WorldSession>();
  var cameraObject=new GameObject("CityCamera");cameraObject.transform.SetParent(transform);View=cameraObject.AddComponent<Camera>();View.orthographic=false;View.fieldOfView=42;View.nearClipPlane=.3f;View.farClipPlane=180;View.transform.rotation=Quaternion.Euler(32,0,0);View.renderingPath=RenderingPath.Forward;View.clearFlags=CameraClearFlags.SolidColor;View.backgroundColor=new Color(.61f,.76f,.80f);View.cullingMask=(1<<ArtLayer)|(1<<FloorLayer)|(1<<22);View.allowHDR=true;View.allowMSAA=false;View.depthTextureMode=DepthTextureMode.Depth;
  Image=Own(new RenderTexture(1516,932,24,RenderTextureFormat.ARGBHalf));Image.Create();View.targetTexture=Image;
  lens=cameraObject.AddComponent<CityLens>();lens.shader=city.depthShader;lens.sharpBand=7.5f;lens.blur=5.5f;
  if(LiveGui.Camera!=null)LiveGui.Camera.cullingMask&=~((1<<ArtLayer)|(1<<FloorLayer)|(1<<22));
  var sunObject=new GameObject("Daylight sun");sunObject.transform.SetParent(transform);sun=sunObject.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.94f,.81f);sun.intensity=1.0f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.9f;sun.shadowBias=.025f;sun.shadowNormalBias=.18f;sun.cullingMask=View.cullingMask;sun.transform.rotation=Quaternion.Euler(48,-48,0);QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowDistance=150;QualitySettings.shadowCascades=4;QualitySettings.pixelLightCount=6;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.23f,.27f,.32f);
  stone=Surface(new Color(.68f,.62f,.50f),true);wall=Surface(new Color(.50f,.47f,.38f));wood=Surface(new Color(.24f,.15f,.085f));metal=Surface(new Color(.13f,.14f,.13f));water=Own(new Material(city.waterShader));water.SetColor("_Color",venice?new Color(.055f,.23f,.21f):new Color(.045f,.22f,.27f));
  CityPixelMaterials.Apply(wall,"stone");CityPixelMaterials.Apply(wood,"wood");
  Box("Sea",new Vector3(0,-.62f,3),new Vector3(280,.15f,280),water,false);
  BuildDaylightTown();
  Physics.SyncTransforms();grid=new CityWalkGrid(obstacles);
  var actor=new GameObject("Player eight-direction sprite");actor.transform.SetParent(transform);Player=actor.transform;Player.position=grid.Snap(venice?new Vector3(-4,0,-2):new Vector3(0,0,-2));
  int character=CityPixelWalker.ResolvePlayerVisual(world.State);
  string preset=CityPixelWalker.ResolveCharacter(world.State)!=0?world.State.appearance.portraitV2:"04-C1";
  PixelWalker=world.State.appearance.characterV2>0?CityPixelWalker.CreateSelected(actor.transform,definition.spriteShader,world.State.appearance):CityPixelWalker.CreateCartoon(actor.transform,definition.spriteShader,character);
   PixelWalker.ApplySavedAppearance(world.State.appearance);
  walkerQuad=PixelWalker.transform;walkerQuad.rotation=View.transform.rotation;
  shadow=Blob(Player.position,.55f,.36f);var focus=new GameObject("Focus plane");focus.transform.SetParent(transform);focus.transform.position=new Vector3(0,.6f,2);lens.focus=Player;FollowCamera(.016f,true);
  for(int i=0;i<5;i++){Vector3 p=grid.Snap(new Vector3((i-2)*3,0,i%2==0?0:6));var resident=new GameObject("Harbor resident");resident.transform.SetParent(transform);resident.transform.position=p;var npc=CityPixelWalker.Create(resident.transform,i%2==0?5:4,definition.spriteShader,(i%2==0?"05-C":"04-C")+(i+1));npc.transform.rotation=View.transform.rotation;npc.Pose((i*2)%8,4);Blob(p,.4f,.28f);}

  Particles("Golden dust",new Vector3(0,3,4),new Vector3(18,5,13),new Color(1,.84f,.48f,.35f),.035f,1.5f,13);
  Particles("Sea mist",new Vector3(0,.1f,-6),new Vector3(22,.8f,5),new Color(.7f,.8f,.79f,.065f),2.2f,.22f,12);
  Particles("Chimney smoke",new Vector3(-4,6,8),new Vector3(.2f,.2f,.2f),new Color(.53f,.48f,.4f,.22f),.32f,.7f,10);
  Particles("Falling leaves",new Vector3(-5,5,2),new Vector3(3,2,5),new Color(.6f,.4f,.16f,.7f),.08f,.1f,10);
  Particles("Rain",new Vector3(0,7,3),new Vector3(22,3,18),new Color(.6f,.75f,.85f,.35f),.025f,.1f,80);
  var reflection=View.gameObject.AddComponent<CityWaterReflection>();reflection.water=water;reflection.waterRenderer=transform.Find("Sea").GetComponent<Renderer>();reflection.waterHeight=-.545f;
  WeatherIndex=world.State.cities[city.cityId].weatherPreset;ApplyWeather();Status="石阶与桥梁可行走；建筑按真实深度遮挡角色。";
 }
 Material Surface(Color color,bool tiled=false){var m=Own(new Material(definition.surfaceShader));m.color=color;if(tiled)CityPixelMaterials.Apply(m,"cobble");return m;}

 GameObject Box(string name,Vector3 position,Vector3 scale,Material material,bool walkable){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(transform);go.transform.position=position;go.transform.localScale=scale;go.layer=walkable?FloorLayer:ArtLayer;go.GetComponent<Renderer>().sharedMaterial=material;if(!walkable)Destroy(go.GetComponent<Collider>());return go;}
 float HeightAt(float x,float z){return !venice&&Mathf.Abs(x)<=11&&z>=5&&z<=13?1.83f:0;}
 Material SpriteMaterial(Texture2D tex,Rect uv,Color tint){var m=Own(new Material(definition.spriteShader));m.mainTexture=tex;m.mainTextureScale=new Vector2(uv.width,uv.height);m.mainTextureOffset=new Vector2(uv.x,uv.y);m.SetColor("_Tint",tint);return m;}
 GameObject Quad(string name,Transform parent,Material material,float width,float height){var mesh=Own(new Mesh());mesh.vertices=new[]{new Vector3(-width/2,0,0),new Vector3(width/2,0,0),new Vector3(-width/2,height,0),new Vector3(width/2,height,0)};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,2,3,1};mesh.RecalculateNormals();var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=ArtLayer;go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;return go;}
 Transform Blob(Vector3 p,float width,float depth){var tex=Own(new Texture2D(32,32,TextureFormat.RGBA32,false));for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=new Vector2((x-15.5f)/16,(y-15.5f)/16).magnitude;tex.SetPixel(x,y,new Color(.05f,.04f,.025f,Mathf.Clamp01(1-d)*.36f));}tex.Apply();var m=Own(new Material(definition.atmosphereShader));m.mainTexture=tex;var q=Quad("Contact shadow",transform,m,width,depth);q.transform.position=p+new Vector3(0,.035f,-depth/2);q.transform.rotation=Quaternion.Euler(90,0,0);q.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return q.transform;}
 void Barrel(Vector3 p,float radius){var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name="Coopered barrel";go.transform.SetParent(transform);go.transform.position=p+Vector3.up*.3f;go.transform.localScale=new Vector3(radius*2,.3f,radius*2);go.layer=ArtLayer;go.GetComponent<Renderer>().sharedMaterial=wood;Destroy(go.GetComponent<Collider>());for(int j=0;j<2;j++){var band=GameObject.CreatePrimitive(PrimitiveType.Cylinder);band.transform.SetParent(go.transform,false);band.transform.localPosition=new Vector3(0,j==0?-.65f:.65f,0);band.transform.localScale=new Vector3(1.04f,.05f,1.04f);band.layer=ArtLayer;band.GetComponent<Renderer>().sharedMaterial=metal;Destroy(band.GetComponent<Collider>());}}
 void Crates(Vector3 p){for(int i=0;i<5;i++){Vector3 q=p+new Vector3(i%3*.5f,i/3*.5f,0);Box("Cargo crate",q+Vector3.up*.25f,Vector3.one*.48f,wood,false);Box("Crate strap",q+new Vector3(0,.25f,-.245f),new Vector3(.07f,.48f,.02f),metal,false);}}
 void Mast(Vector3 p){Box("Foreground mast",p+Vector3.up*3,new Vector3(.14f,6,.14f),wood,false);Box("Yardarm",p+Vector3.up*4.7f,new Vector3(2.5f,.1f,.1f),wood,false);var material=Surface(new Color(.71f,.57f,.32f));var flag=Quad("Wind driven canvas",transform,material,1.7f,1.1f);flag.transform.position=p+new Vector3(.8f,3.5f,0);flag.transform.rotation=View.transform.rotation;flags.Add(flag.transform);}
 void Boat(Vector3 p){var go=Box("Gondola hull",p,new Vector3(.8f,.28f,3.4f),wood,false);go.transform.rotation=Quaternion.Euler(0,-12,0);Box("Gondola seat",p+Vector3.up*.25f,new Vector3(.9f,.18f,.35f),wood,false);}
 void Lantern(Vector3 p){Box("Quay lamp post",p+Vector3.up*.65f,new Vector3(.065f,1.3f,.065f),metal,false);var mat=Surface(new Color(.85f,.52f,.17f));mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(1.2f,.65f,.18f));Box("Warm lantern glass",p+Vector3.up*1.35f,new Vector3(.18f,.25f,.18f),mat,false);var go=new GameObject("Lantern light");go.transform.SetParent(transform);go.transform.position=p+Vector3.up*1.4f;var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.59f,.23f);light.intensity=.65f;light.range=3;light.shadows=LightShadows.Soft;light.shadowBias=.025f;light.shadowNormalBias=.1f;light.renderMode=LightRenderMode.ForcePixel;light.cullingMask=View.cullingMask;}
 void Particles(string name,Vector3 position,Vector3 size,Color color,float particleSize,float speed,int max){var go=new GameObject(name);go.transform.SetParent(transform);go.transform.position=position;go.layer=ArtLayer;var ps=go.AddComponent<ParticleSystem>();ps.Stop();var main=ps.main;main.startLifetime=10;main.startSpeed=speed;main.startSize=particleSize;main.startColor=color;main.maxParticles=max;main.simulationSpace=ParticleSystemSimulationSpace.World;var emission=ps.emission;emission.rateOverTime=max/5f;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=size;var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.x=.1f;velocity.y=name=="Rain"?-5:name.Contains("leaves")?-.3f:name.Contains("smoke")?.18f:.015f;velocity.z=.04f;var mat=Own(new Material(definition.atmosphereShader));mat.SetFloat("_Mode",2);mat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);mat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);mat.SetInt("_ZWrite",0);mat.EnableKeyword("_ALPHABLEND_ON");mat.renderQueue=3000;var tex=Own(new Texture2D(16,16));for(int y=0;y<16;y++)for(int x=0;x<16;x++){float d=new Vector2((x-7.5f)/8,(y-7.5f)/8).magnitude;tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(1-d)));}tex.Apply();mat.mainTexture=tex;go.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;if(name=="Rain"){go.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Stretch;go.GetComponent<ParticleSystemRenderer>().lengthScale=3;}ps.Play();ps.Simulate(5,true,false);ps.Play();atmosphere.Add(ps);}
 public void CycleWeather(){WeatherIndex=(WeatherIndex+1)%3;world.State.cities[definition.cityId].weatherPreset=WeatherIndex;ApplyWeather();}
 void ApplyWeather(){
  // Warm directional daylight and cool skylight preserve readable shaded facades.
  bool mist=WeatherIndex==1,rainy=WeatherIndex==2;
  lens.fog=mist?.85f:rainy?.38f:.22f;
  sun.color=rainy?new Color(.85f,.91f,1):new Color(1,.94f,.82f);
  sun.intensity=rainy?.65f:mist?.95f:1.22f;
  sun.shadowStrength=rainy?.55f:mist?.72f:.92f;
  RenderSettings.ambientLight=rainy?new Color(.25f,.29f,.35f):new Color(.27f,.32f,.38f);water.SetFloat("_Wind",WeatherIndex==2?2.3f:1);foreach(var ps in atmosphere){var main=ps.main;if(ps.name=="Rain"){var rain=ps.emission;rain.enabled=WeatherIndex==2;if(WeatherIndex!=2)ps.Clear();}if(ps.name.Contains("mist")){main.startSize=WeatherIndex==1?3.2f:2.2f;var e=ps.emission;e.rateOverTime=WeatherIndex==1?5:1.4f;}}Status="天气："+WeatherName+" · 光照、雾与风同步变化";}
 public Vector2 Project(Vector3 p){var v=View.WorldToViewportPoint(p);if(v.z<=View.nearClipPlane)return new Vector2(-1000,-1000);return new Vector2(ScreenViewport.x+v.x*ScreenViewport.width,ScreenViewport.y+(1-v.y)*ScreenViewport.height);}
 public void GoTo(Vector3 target,string destination=""){path=grid.Path(Player.position,target);arrival=destination;Status=path.Count==0?"该位置无法到达，请选择石板路或桥面。":"正在沿道路行走…";}
 public bool HasPath(Vector3 from,Vector3 to)=>grid.Path(from,to).Count>0;
 void Update(){if(Player==null||world.Paused)return;float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);Vector2 keys=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));bool keyboard=keys.sqrMagnitude>.01f;bool moved=keyboard&&MoveKeyboard(keys,dt);
 if(!keyboard&&Input.GetMouseButtonDown(0)&&ScreenViewport.Contains(LiveGui.Mouse)&&!LiveGui.PointerOverControl){Vector2 p=LiveGui.Mouse;var ray=View.ViewportPointToRay(new Vector3((p.x-ScreenViewport.x)/ScreenViewport.width,1-(p.y-ScreenViewport.y)/ScreenViewport.height,0));if(Physics.Raycast(ray,out var hit,180,1<<FloorLayer))GoTo(hit.point);else Status="水域不可步行，请沿石阶、码头或拱桥前进。";}
 if(!keyboard&&path.Count>0){Vector3 before=Player.position;Player.position=Vector3.MoveTowards(before,path[0],dt*4.2f*world.State.settings.moveSpeed);WalkedDistance+=Vector3.Distance(before,Player.position);moved=(Player.position-before).sqrMagnitude>.000001f;Vector3 d=Player.position-before;if(d.sqrMagnitude>.000001f)Facing=MaritimeLegend.CharacterArt.PixelWalkActor.DirectionFor(new Vector2(d.x,d.z));if(Vector3.Distance(Player.position,path[0])<.025f)path.RemoveAt(0);if(path.Count==0){Status="已到达。";if(arrival!=""){string next=arrival;arrival="";game.Change(next);}}}
 PixelWalker.Animate(Facing,moved&&(keyboard||path.Count>0),dt);
 FollowCamera(dt);shadow.position=Player.position+new Vector3(0,.035f,-.18f);foreach(var flag in flags){var mesh=flag.GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i].z=Mathf.Sin(Time.time*2.3f+vertices[i].x*4)*.10f;mesh.vertices=vertices;}
 }
 void OnDestroy(){kit?.Dispose();if(Image!=null)Image.Release();foreach(var o in owned)if(o!=null)Destroy(o);}
}
}
