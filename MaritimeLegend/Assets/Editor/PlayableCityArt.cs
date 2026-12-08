using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace MaritimeLegend.Editor {
public static class PlayableCityArt {
 public static void Run(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var root=new GameObject("City thumbnail studio");var camera=root.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=7.5f;camera.aspect=16f/9;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.43f,.69f,.80f);
  camera.transform.position=new Vector3(27,24,42);camera.transform.LookAt(new Vector3(0,3,0));
  var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.transform.rotation=Quaternion.Euler(45,-30,0);RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
  var water=GameObject.CreatePrimitive(PrimitiveType.Plane);water.transform.localScale=new Vector3(30,1,30);water.transform.position=Vector3.down*.2f;var waterMat=new Material(Shader.Find("Standard"));waterMat.color=new Color(.08f,.39f,.51f);water.GetComponent<Renderer>().sharedMaterial=waterMat;
  var material=new Material(Resources.Load<Shader>("Shaders/CoastalCity3D"));
  var project=new DirectoryInfo(Path.GetFullPath("."));if(project.Name==".BuildWorkspace")project=project.Parent;
  string source=Path.Combine(project.Parent.FullName,"ArtSource/ManualSailingV2/CityThumbnails");string ready="Assets/Resources/Sprites/Cities/Sailing";Directory.CreateDirectory(source);Directory.CreateDirectory(ready);
  var rt=new RenderTexture(768,432,24);camera.targetTexture=rt;
  foreach(var template in ManualSeaPortCatalog.WorldAll){
   var port=new ManualSeaPort{id=template.id,height=template.height,aspect=template.aspect,spawnX=.5f,spawnY=.4f};
   var mesh=CoastalCityMesh.Build(port,(x,z)=>.3f);var city=new GameObject(template.name);city.AddComponent<MeshFilter>().sharedMesh=mesh;city.AddComponent<MeshRenderer>().sharedMaterial=material;city.transform.position=Vector3.up*port.height*.5f;
   camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(768,432,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,768,432),0,0);tex.Apply();var bytes=tex.EncodeToPNG();RenderTexture.active=old;
   File.WriteAllBytes(source+"/"+template.id+".png",bytes);File.WriteAllBytes(ready+"/"+template.gamePortId+".png",bytes);
   UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(city);UnityEngine.Object.DestroyImmediate(mesh);
  }
  AssetDatabase.Refresh();Debug.Log("PLAYABLE_CITY_ART_PASS "+ManualSeaPortCatalog.WorldAll.Length);
  UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(light.gameObject);UnityEngine.Object.DestroyImmediate(water);rt.Release();
 }
}
}
