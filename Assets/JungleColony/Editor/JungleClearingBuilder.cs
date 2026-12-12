using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class JungleClearingBuilder
{
    const string Base = "Assets/JungleColony";
    const string Output = Base + "/Generated";
    const string Legacy = "Assets/FlowerKingdom/Generated/Prefabs/";
    [Serializable] class Layout { public Instance[] items; }
    [Serializable] class Instance { public string name, group; public float x,y,z,scale,yaw; }

    [MenuItem("Flower Kingdom/3 - Build Jungle Prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Output + "/Prefabs");
        AssetDatabase.Refresh();
        Shader shader = Shader.Find(GraphicsSettings.currentRenderPipeline == null ? "Standard" : "Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("Enable Built-in or URP.");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Output + "/Forest.mat");
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, Output + "/Forest.mat");
        }
        mat.shader = shader;
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Art/ForestPigments.png");
        mat.enableInstancing = true;
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .24f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .24f);
        EditorUtility.SetDirty(mat);
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[]{Base + "/Models"}))
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = mat;
                var parts = obj.GetComponentsInChildren<Transform>();
                var left = parts.FirstOrDefault(t => t.name.StartsWith("WingL",StringComparison.Ordinal));
                var right = parts.FirstOrDefault(t => t.name.StartsWith("WingR",StringComparison.Ordinal));
                if (left && right)
                {
                    var flap = obj.AddComponent<JungleWingBeat>();
                    flap.left = left; flap.right = right;
                    flap.degrees = model.name == "Swallowtail" ? 34 : 12;
                    flap.frequency = model.name == "EmeraldDragonfly" ? 12 : 4;
                }
                PrefabUtility.SaveAsPrefabAsset(obj, Output + "/Prefabs/" + model.name + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(obj); }
        }
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Flower Kingdom/4 - Create Jungle Clearing")]
    public static void Scene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Base + "/ForestLayout.json"));
        Build();
        var names = layout.items.Select(i=>i.name).Distinct().ToArray();
        if (names.Any(n=>!File.Exists(Output+"/Prefabs/"+n+".prefab") && !File.Exists(Legacy+n+".prefab"))) FlowerKingdomBuilder.Build();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var groups = new Dictionary<string, Transform>();
        foreach (var p in layout.items)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Output+"/Prefabs/"+p.name+".prefab");
            if (!prefab) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Legacy+p.name+".prefab");
            if (!prefab) throw new InvalidOperationException("Missing prefab " + p.name);
            if (!groups.TryGetValue(p.group,out var parent)) groups[p.group] = parent = new GameObject(p.group).transform;
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            t.SetPositionAndRotation(new Vector3(p.x,p.y,p.z), Quaternion.Euler(0,p.yaw,0));
            t.localScale = Vector3.one*p.scale;
        }
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Forest loam"; floor.transform.position=Vector3.down*.12f; floor.transform.localScale=new Vector3(23,.24f,18);
        floor.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/FlowerKingdom/Generated/Materials/soil.mat");
        var light=new GameObject("Canopy sunlight").AddComponent<Light>();
        light.type=LightType.Directional; light.color=new Color(1,.89f,.70f); light.intensity=1.25f;
        light.shadows=LightShadows.Soft; light.transform.rotation=Quaternion.Euler(46,-32,0);
        RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(.49f,.56f,.48f);
        var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";
        cam.transform.position=new Vector3(0,10,-14);cam.transform.LookAt(new Vector3(0,.55f,0));
        cam.orthographic=true;cam.orthographicSize=6.3f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.11f,.19f,.16f);
        cam.gameObject.AddComponent<AudioListener>(); cam.gameObject.AddComponent<JungleOverview>();
        var ambience = new GameObject("Forest dusk").AddComponent<AudioSource>();
        ambience.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Audio/ForestDusk.wav");
        ambience.volume=.28f; ambience.playOnAwake=true; ambience.loop=true;
        string path=AssetDatabase.GenerateUniqueAssetPath(Output+"/JungleClearing.unity");
        EditorSceneManager.SaveScene(scene,path);
        Debug.Log("Jungle clearing saved at "+path);
    }
}
