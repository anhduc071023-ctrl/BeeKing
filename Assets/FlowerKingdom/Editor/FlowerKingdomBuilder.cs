using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using FlowerKingdom;
public static class FlowerKingdomBuilder {
 const string Base="Assets/FlowerKingdom", Out=Base+"/Generated";
 [Serializable] class MatDef { public string name,hex;public float alpha,smoothness; public bool textureIsColor; }
 [Serializable] class Palette {public MatDef[] materials;}
 [Serializable] class ModelDef {public string name,category,path;public int triangles;}
 [Serializable] class PartDef {public string name,path;public float x,y,z;}
 [Serializable] class RigDef {public string name;public bool flying;public PartDef[] parts;}
 [Serializable] class Manifest {public ModelDef[] models;public RigDef[] rigs;}
 [Serializable] class Item {public string name;public float x,y,z,scale;}
 [Serializable] class Layout {public Item[] items;}
 static Dictionary<string,Material> materials=new Dictionary<string,Material>();
 static T Read<T>(string path)=>JsonUtility.FromJson<T>(File.ReadAllText(path));
 static void Ensure(string path){if(!Directory.Exists(path))Directory.CreateDirectory(path);}
 static float F(string v)=>float.Parse(v,CultureInfo.InvariantCulture);
 static void SaveMesh(Mesh mesh,string path){var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);}else AssetDatabase.CreateAsset(mesh,path);}
 static void SetupMaterials(){materials.Clear();var pal=Read<Palette>(Base+"/Textures/Palette.json");bool urp=GraphicsSettings.currentRenderPipeline!=null;Shader shader=Shader.Find(urp?"Universal Render Pipeline/Lit":"Standard");if(!shader)shader=Shader.Find("Standard");if(!shader)throw new Exception("No supported shader found.");
  foreach(var d in pal.materials){string p=Out+"/Materials/"+d.name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,p);}else m.shader=shader;
   ColorUtility.TryParseHtmlString(d.hex,out var col);col.a=d.alpha;m.color=d.textureIsColor?new Color(1,1,1,d.alpha):col;var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"/Textures/"+d.name+".png");m.mainTexture=tex;m.mainTextureScale=new Vector2(2,2);m.enableInstancing=d.alpha>=.99f;
   string normalPath=Base+"/Textures/"+d.name+"_Normal.png";
   if(File.Exists(normalPath) && m.HasProperty("_BumpMap")){
     var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);m.SetTexture("_BumpMap",normal);m.SetTextureScale("_BumpMap",m.mainTextureScale);m.EnableKeyword("_NORMALMAP");if(m.HasProperty("_BumpScale"))m.SetFloat("_BumpScale",.42f);
   }
   if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",d.smoothness);if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",d.smoothness);if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0);
   bool transparent=d.alpha<.99f;
   if(m.HasProperty("_Surface")){m.SetFloat("_Surface",transparent?1:0);m.SetFloat("_Blend",0);m.SetFloat("_Cull",transparent?0:2);m.SetOverrideTag("RenderType",transparent?"Transparent":"Opaque");if(transparent)m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");}
   if(m.HasProperty("_Mode")){m.SetFloat("_Mode",transparent?2:0);m.SetOverrideTag("RenderType",transparent?"Transparent":"Opaque");if(transparent)m.EnableKeyword("_ALPHABLEND_ON");else m.DisableKeyword("_ALPHABLEND_ON");}
   if(m.HasProperty("_SrcBlend"))m.SetInt("_SrcBlend",(int)(transparent?BlendMode.SrcAlpha:BlendMode.One));if(m.HasProperty("_DstBlend"))m.SetInt("_DstBlend",(int)(transparent?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));if(m.HasProperty("_ZWrite"))m.SetInt("_ZWrite",transparent?0:1);m.renderQueue=transparent?3000:2000;EditorUtility.SetDirty(m);materials[d.name]=m;
  }
 }
 // Parse the supplied OBJ ourselves so axes, per-material submeshes and pivot coordinates remain exact.
 static GameObject MeshObject(string obj,string name,string meshKey,Transform parent){var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var groups=new Dictionary<string,List<int>>();List<int> tri=null;
  foreach(string line in File.ReadLines(obj)){var p=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);if(p.Length==0)continue;switch(p[0]){case "v":v.Add(new Vector3(F(p[1]),F(p[2]),F(p[3])));break;case "vn":n.Add(new Vector3(F(p[1]),F(p[2]),F(p[3])));break;case "vt":uv.Add(new Vector2(F(p[1]),F(p[2])));break;case "usemtl":if(!groups.TryGetValue(p[1],out tri)){tri=new List<int>();groups.Add(p[1],tri);}break;case "f":for(int i=3;i>=1;i--)tri.Add(int.Parse(p[i].Split('/')[0],CultureInfo.InvariantCulture)-1);break;}}
  var mesh=new Mesh{name=meshKey,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(v);if(n.Count==v.Count)mesh.SetNormals(n);if(uv.Count==v.Count)mesh.SetUVs(0,uv);mesh.subMeshCount=groups.Count;int k=0;foreach(var group in groups)mesh.SetTriangles(group.Value,k++);if(n.Count!=v.Count)mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();string path=Out+"/Meshes/"+meshKey+".asset";SaveMesh(mesh,path);
  var go=new GameObject(name);if(parent)go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);go.AddComponent<MeshRenderer>().sharedMaterials=groups.Keys.Select(x=>materials[x]).ToArray();return go;
 }
 [MenuItem("Flower Kingdom/1 - Build Prefabs")]
 public static void Build(){BuildSupport();OriginalBeeBuilder.Build();}
 [MenuItem("Flower Kingdom/5 - Rebuild 53 Macro Models")]
 public static void BuildSupport(){Ensure(Out+"/Meshes");Ensure(Out+"/Materials");Ensure(Out+"/Prefabs");AssetDatabase.Refresh();SetupMaterials();var man=Read<Manifest>(Base+"/Models/Manifest.json");
  try{for(int i=0;i<man.models.Length;i++){var def=man.models[i];EditorUtility.DisplayProgressBar("Flower Kingdom",def.name,(float)i/man.models.Length);var r=man.rigs.FirstOrDefault(x=>x.name==def.name);GameObject root;
    if(r==null){root=MeshObject(def.path,def.name,def.name,null);}else{root=new GameObject(def.name);var visual=new GameObject("Visual");visual.transform.SetParent(root.transform,false);var joints=new List<Transform>();foreach(var p in r.parts){var part=MeshObject(p.path,p.name,def.name+"_"+p.name,visual.transform);part.transform.localPosition=new Vector3(p.x,p.y,p.z);if(p.name!="Body")joints.Add(part.transform);}var motion=root.AddComponent<InsectMotion>();motion.visual=visual.transform;motion.joints=joints.ToArray();motion.flying=r.flying;motion.mode=r.flying?InsectMotion.Mode.Fly:InsectMotion.Mode.Walk;}
    string lodPath=Base+"/LOD/"+def.name+".obj";if(File.Exists(lodPath)){var high=root.GetComponentsInChildren<Renderer>();var low=MeshObject(lodPath,"LOD1_Static",def.name+"_LOD1",root.transform).GetComponent<Renderer>();var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.22f,high),new LOD(.025f,new[]{low})});lod.RecalculateBounds();}
    PrefabUtility.SaveAsPrefabAsset(root,Out+"/Prefabs/"+def.name+".prefab");UnityEngine.Object.DestroyImmediate(root);
   }}finally{EditorUtility.ClearProgressBar();AssetDatabase.SaveAssets();AssetDatabase.Refresh();}Debug.Log("Macro prefabs built: "+man.models.Length);
 }
 [MenuItem("Flower Kingdom/2 - Create Garden Demo")]
 public static void Garden(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;Build();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var layout=Read<Layout>(Base+"/Models/GardenLayout.json");var world=new GameObject("Garden");foreach(var p in layout.items){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Out+"/Prefabs/"+p.name+".prefab");var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,world.transform);obj.transform.position=new Vector3(p.x,p.y,p.z);obj.transform.localScale=Vector3.one*p.scale;var motion=obj.GetComponent<InsectMotion>();if(motion)motion.demoCycle=true;}
  var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Garden Ground";ground.transform.position=new Vector3(0,-.13f,0);ground.transform.localScale=new Vector3(12,.24f,10);ground.GetComponent<Renderer>().sharedMaterial=materials["soil"];
  var light=new GameObject("Warm Sun").AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.88f,.69f);light.intensity=1.1f;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(48,-35,0);
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.47f,.51f,.40f);RenderSettings.fog=false;
  var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=8.5f;cam.transform.position=new Vector3(8,17,14);cam.transform.LookAt(new Vector3(0,.3f,0));cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.15f,.20f,.15f);cam.gameObject.AddComponent<AudioListener>();Ensure(Out+"/Scenes");EditorSceneManager.SaveScene(scene,Out+"/Scenes/Garden_Demo.unity");AssetDatabase.SaveAssets();Debug.Log("Garden demo created. Press Play to test procedural motions.");
 }
}
