using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using FlowerKingdom.Hive;

public static class HiveSectionBuilder {
    const string Root="Assets/HiveSection", Generated=Root+"/Generated", Legacy="Assets/FlowerKingdom/Generated/Prefabs/";
    static readonly string[] Geometry={"TrunkSection","CombCell","EggCluster","CurledLarva","CappedBrood","EmergingBee"};
    static readonly string[] Rooms={"QueenChamber","WaxWorkshop","BroodChamber","HoneyPollenStorage","DanceFloor","GuardStation","MutationInstitute","YoungQueenChamber"};
    static readonly string[] Pigments={"heart","bark","ridge","split","deep","rim","wax","lip","wall","honey","gold","cream","larva","pupa","dark","moss","lightmoss"};
    static readonly string[] Colors={"795136","392e25","574034","986d49","382518","c48b50","d99b43","f0c477","a26630","a95416","eeba4c","f1dfae","e8cfa2","c79762","65402e","53634a","798052"};
    [MenuItem("Flower Kingdom/6 - Create Hive Cutaway")]
    public static void Create(){
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        HiveSectionChecks.Run();
        string forestFolder="Assets/JungleColony/Generated";
        string path=AssetDatabase.IsValidFolder(forestFolder)?AssetDatabase.FindAssets("t:Scene JungleClearing",new[]{forestFolder})
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p,StringComparer.Ordinal).FirstOrDefault():null;
        if(path==null){
            JungleClearingBuilder.Scene();
            var current=SceneManager.GetActiveScene().path;
            if(string.IsNullOrEmpty(current)||!Path.GetFileName(current).StartsWith("JungleClearing",StringComparison.Ordinal))return;
            path=current;
        }
        Directory.CreateDirectory(Generated+"/Art");AssetDatabase.Refresh();
        if(Rooms.Any(r=>!AssetDatabase.LoadAssetAtPath<GameObject>(Legacy+r+"_Active.prefab"))||!AssetDatabase.LoadAssetAtPath<GameObject>(Legacy+"Bee_Queen.prefab"))FlowerKingdomBuilder.Build();
        var palettes=Materials();
        var models=Geometry.Select(n=>BuildMesh(n,palettes)).ToArray();
        var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
        string dest=AssetDatabase.GenerateUniqueAssetPath(Generated+"/HiveAndGarden.unity");
        if(!EditorSceneManager.SaveScene(scene,dest))throw new IOException("Could not create "+dest);
        var exterior=new GameObject("Vườn và các bãi ngoài tổ");
        foreach(var item in scene.GetRootGameObjects())if(item!=exterior)item.transform.SetParent(exterior.transform,true);
        var interior=new GameObject("Mặt cắt hốc nhãn");var root=new GameObject("Quản lý tổ");
        var view=root.AddComponent<HiveSectionView>();view.outside=exterior;view.inside=interior;
        view.gardenCamera=exterior.GetComponentInChildren<Camera>(true);
        var camera=new GameObject("Camera mặt cắt").AddComponent<Camera>();camera.transform.SetParent(interior.transform,false);
        camera.transform.localPosition=new Vector3(0,0,-16);camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.105f,.095f,.076f);camera.orthographic=true;camera.orthographicSize=6;camera.gameObject.AddComponent<AudioListener>();view.hiveCamera=camera;
        var sun=new GameObject("Ánh sáng cửa tổ").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;sun.color=new Color(1,.89f,.74f);sun.transform.SetParent(interior.transform,false);sun.transform.localRotation=Quaternion.Euler(26,-32,0);
        view.geometry=models;view.activeRooms=Rooms.Select(s=>Load(s+"_Active")).ToArray();view.buildingRooms=Rooms.Select(s=>Load(s+"_Building")).ToArray();view.bees=new[]{"Queen","Worker","Scout","Guard"}.Select(s=>Load("Bee_"+s)).ToArray();
        view.speaker=root.AddComponent<AudioSource>();view.speaker.playOnAwake=false;
        string audio="Assets/FlowerKingdomAudio/Resources/ColonyAudio";
        string[] ids={"BuildDone","WaxDeposit","QueenUpgrade","TrainGuard","QueenHatch","Hatch","NectarDeposit","PollenDeposit","ScoutReveal","Dispatch","BuildStart","QueueAdd"};
        view.cues=AssetDatabase.IsValidFolder(audio)?AssetDatabase.FindAssets("t:AudioClip",new[]{audio}).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p=>ids.Any(id=>Path.GetFileNameWithoutExtension(p)==id+"_01")).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray():new AudioClip[0];
        exterior.SetActive(false);
        // Editable design-time view; the runtime creates the cells for the saved population.
        var layout=new GameObject("Xem trước mặt cắt");layout.transform.SetParent(interior.transform,false);
        var preview=(GameObject)PrefabUtility.InstantiatePrefab(models[0],layout.transform);
        for(int i=0;i<19;i++){var tile=(GameObject)PrefabUtility.InstantiatePrefab(models[1],layout.transform);Vector2 p=ColonyInterior.Position(i);tile.transform.localPosition=new Vector3(p.x,p.y,0);}
        view.editorPreview=layout;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Selection.activeGameObject=root;
        Debug.Log("Cảnh mặt cắt đã sẵn sàng: "+dest);
    }
    static GameObject Load(string name){
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Legacy+name+".prefab");
        if(!prefab)throw new InvalidOperationException("Missing "+name);
        return prefab;
    }
    static Dictionary<string,Material> Materials(){
        var result=new Dictionary<string,Material>();
        var shader=Shader.Find(GraphicsSettings.currentRenderPipeline==null?"Standard":"Universal Render Pipeline/Lit");
        if(!shader)throw new InvalidOperationException("Built-in or URP Lit shader required.");
        for(int i=0;i<Pigments.Length;i++){
            string id=Pigments[i],path=Generated+"/Art/"+id+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
            m.shader=shader;ColorUtility.TryParseHtmlString("#"+Colors[i],out var color);m.color=color;
            float gloss=id=="honey"||id=="cream"||id=="larva"?.55f:.24f;
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",gloss);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",gloss);
            m.enableInstancing=true;EditorUtility.SetDirty(m);result[id]=m;
        }
        return result;
    }
    static GameObject BuildMesh(string name,Dictionary<string,Material> materials){
        using(var br=new BinaryReader(File.OpenRead(Root+"/Geometry/"+name+".bytes"))){
            if(Encoding.ASCII.GetString(br.ReadBytes(4))!="HSC1")throw new InvalidDataException(name);
            int vertices=br.ReadInt32(),faces=br.ReadInt32(),groups=br.ReadInt32();
            var palette=new Material[groups];var indices=new List<int>[groups];
            for(int g=0;g<groups;g++){
                var chars=new StringBuilder();byte ch;while((ch=br.ReadByte())!=0)chars.Append((char)ch);
                palette[g]=materials[chars.ToString()];indices[g]=new List<int>();
            }
            var pos=new Vector3[vertices];var norm=new Vector3[vertices];
            for(int i=0;i<vertices;i++){pos[i]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());norm[i]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());}
            for(int f=0;f<faces;f++){
                int a=br.ReadInt32(),b=br.ReadInt32(),c=br.ReadInt32(),g=br.ReadInt32();indices[g].Add(c);indices[g].Add(b);indices[g].Add(a);
            }
            string path=Generated+"/Art/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
            mesh.name=name;mesh.indexFormat=vertices>65535?IndexFormat.UInt32:IndexFormat.UInt16;mesh.vertices=pos;mesh.normals=norm;mesh.subMeshCount=groups;
            for(int i=0;i<groups;i++)mesh.SetTriangles(indices[i],i);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var obj=new GameObject(name);
            try{obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterials=palette;return PrefabUtility.SaveAsPrefabAsset(obj,Generated+"/Art/"+name+".prefab");}
            finally{UnityEngine.Object.DestroyImmediate(obj);}
        }
    }
}
