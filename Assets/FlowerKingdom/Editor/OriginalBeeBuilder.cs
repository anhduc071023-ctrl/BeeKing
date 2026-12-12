using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// Import the exact source rigs and attach LOD meshes to the original bones.
public sealed class FlowerKingdomBeeImporter : AssetPostprocessor {
    const string Root = "Assets/FlowerKingdom/OriginalBees/";
    void OnPreprocessModel() {
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Generic;
        m.importAnimation = !Path.GetFileNameWithoutExtension(assetPath).Contains("_LOD");
        m.optimizeGameObjects = false; // required for explicit LOD bone-path mapping
        m.importCameras = false; m.importLights = false;
        m.meshCompression = ModelImporterMeshCompression.Off; // do not distort skin/UV
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.CalculateMikk;
        m.isReadable = false;
        m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        m.animationCompression = ModelImporterAnimationCompression.Optimal;
        if (m.importAnimation) {
            var clips = m.defaultClipAnimations;
            foreach(var c in clips) c.loopTime = new[]{"Hover","Hive_Idle","Cruise","Guard_Stance","Escort"}.Contains(c.name);
            if (clips.Length > 0) m.clipAnimations = clips;
        }
    }
    void OnPreprocessTexture() {
        if (!assetPath.StartsWith("Assets/FlowerKingdom/", StringComparison.Ordinal)) return;
        if (!assetPath.Contains("/Textures/")) return;
        var t = (TextureImporter)assetImporter;
        t.sRGBTexture = true; t.mipmapEnabled = true; t.isReadable = false;
        t.maxTextureSize = assetPath.StartsWith(Root,StringComparison.Ordinal) ? 1024 : 256;
        var android = t.GetPlatformTextureSettings("Android");
        android.overridden = true; android.maxTextureSize = t.maxTextureSize;
        android.format = TextureImporterFormat.ASTC_6x6; android.compressionQuality = 80;
        t.SetPlatformTextureSettings(android);
    }
}
public static class OriginalBeeBuilder {
    const string Base = "Assets/FlowerKingdom", Out = Base+"/Generated";
    static readonly string[] Roles = {"Worker","Queen","Scout","Guard"};
    static string Rel(Transform root, Transform t) {
        if (!t) return null;
        if (t==root) return "";
        var names = new Stack<string>();
        while(t && t!=root){names.Push(t.name);t=t.parent;}
        if(t!=root) throw new InvalidOperationException("Bone outside model root");
        return string.Join("/",names);
    }
    static Transform Resolve(Transform root,string path) {
        if(path==null) return null;
        var t=path.Length==0?root:root.Find(path);
        if(!t)throw new InvalidOperationException("LOD bone/renderer path not found: "+path);
        return t;
    }
    static Material MaterialFor(string role, Material source,Texture2D atlas) {
        string n=source?source.name:"Cuticle and velvet";
        string kind=n.IndexOf("membrane",StringComparison.OrdinalIgnoreCase)>=0?"WingMembrane":n.IndexOf("vein",StringComparison.OrdinalIgnoreCase)>=0?"WingVeins":n.IndexOf("eye",StringComparison.OrdinalIgnoreCase)>=0?"Eye":"Body";
        bool wing=kind=="WingMembrane"; bool urp=GraphicsSettings.currentRenderPipeline!=null;
        var shader=Shader.Find(urp?"Universal Render Pipeline/Lit":"Standard");
        if(!shader)throw new InvalidOperationException("Missing Lit/Standard shader");
        string path=Out+"/Materials/"+role+"_"+kind+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}else mat.shader=shader;
        mat.color=new Color(1,1,1,wing ? .31f : 1f);mat.mainTexture=atlas;
        mat.mainTextureScale=Vector2.one;mat.mainTextureOffset=Vector2.zero;
        float smooth=kind=="Eye" ? .72f : wing ? .42f : .28f;
        if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",smooth);
        if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",smooth);
        if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0);
        if(mat.HasProperty("_Surface")){mat.SetFloat("_Surface",wing?1:0);mat.SetFloat("_Blend",0);if(wing)mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");}
        if(mat.HasProperty("_Mode")){mat.SetFloat("_Mode",wing?2:0);if(wing)mat.EnableKeyword("_ALPHABLEND_ON");else mat.DisableKeyword("_ALPHABLEND_ON");mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");mat.DisableKeyword("_ALPHATEST_ON");}
        if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",wing?0:2);
        if(mat.HasProperty("_SrcBlend"))mat.SetInt("_SrcBlend",(int)(wing?BlendMode.SrcAlpha:BlendMode.One));
        if(mat.HasProperty("_DstBlend"))mat.SetInt("_DstBlend",(int)(wing?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));
        if(mat.HasProperty("_ZWrite"))mat.SetInt("_ZWrite",wing?0:1);
        mat.SetOverrideTag("RenderType",wing?"Transparent":"Opaque");mat.renderQueue=wing?3000:2000;
        EditorUtility.SetDirty(mat);return mat;
    }
    static Renderer[] AddLOD(GameObject original,GameObject variant,string role,Texture2D atlas,int level) {
        var temp=(GameObject)PrefabUtility.InstantiatePrefab(variant);
        try {
            var result=new List<Renderer>();
            foreach(var src in temp.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                var targetParent=Resolve(original.transform,Rel(temp.transform,src.transform.parent));
                var go=new GameObject(src.name+"_LOD"+level);go.transform.SetParent(targetParent,false);
                go.transform.localPosition=src.transform.localPosition;go.transform.localRotation=src.transform.localRotation;go.transform.localScale=src.transform.localScale;
                var dst=go.AddComponent<SkinnedMeshRenderer>();dst.sharedMesh=src.sharedMesh;
                dst.bones=src.bones.Select(b=>Resolve(original.transform,Rel(temp.transform,b))).ToArray();dst.rootBone=Resolve(original.transform,Rel(temp.transform,src.rootBone));
                dst.sharedMaterials=src.sharedMaterials.Select(m=>MaterialFor(role,m,atlas)).ToArray();dst.localBounds=src.localBounds;dst.updateWhenOffscreen=false;dst.quality=SkinQuality.Bone4;
                result.Add(dst);
            }
            if(result.Count==0)throw new InvalidOperationException("No skinned mesh in "+variant.name);
            return result.ToArray();
        } finally { UnityEngine.Object.DestroyImmediate(temp); }
    }
    [MenuItem("Flower Kingdom/0 - Build Original Bee LOD Prefabs")]
    public static void Build(){
        Directory.CreateDirectory(Out+"/Materials");Directory.CreateDirectory(Out+"/Prefabs");Directory.CreateDirectory(Out+"/Controllers");AssetDatabase.Refresh();
        foreach(var role in Roles){
            string folder=Base+"/OriginalBees/"+role+"/", stem=role+"Bee";
            var original=AssetDatabase.LoadAssetAtPath<GameObject>(folder+stem+".fbx");var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"Textures/"+stem+"_Albedo.png");
            if(!original||!atlas)throw new InvalidOperationException("Missing original "+role);
            var root=new GameObject("Bee_"+role);var model=(GameObject)PrefabUtility.InstantiatePrefab(original,root.transform);
            try {
                // Unpack to allow adding renderer children and remapping bones in the prefab.
                PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                var high=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);if(high.Length==0)throw new InvalidOperationException("No original skinned mesh "+role);
                foreach(var r in high){r.sharedMaterials=r.sharedMaterials.Select(m=>MaterialFor(role,m,atlas)).ToArray();r.updateWhenOffscreen=false;r.quality=SkinQuality.Bone4;}
                var lod1=AddLOD(model,AssetDatabase.LoadAssetAtPath<GameObject>(folder+stem+"_LOD1.fbx"),role,atlas,1);
                var lod2=AddLOD(model,AssetDatabase.LoadAssetAtPath<GameObject>(folder+stem+"_LOD2.fbx"),role,atlas,2);
                var group=root.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.45f,high),new LOD(.16f,lod1),new LOD(.025f,lod2)});group.RecalculateBounds();
                var animator=model.GetComponent<Animator>();if(!animator)animator=model.AddComponent<Animator>();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
                string cp=Out+"/Controllers/"+role+".controller";var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
                if(!ac){ac=AnimatorController.CreateAnimatorControllerAtPath(cp);var sm=ac.layers[0].stateMachine;var clips=AssetDatabase.LoadAllAssetsAtPath(folder+stem+".fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
                    string idle=role=="Worker"?"Hover":role=="Queen"?"Hive_Idle":role=="Scout"?"Cruise":"Escort";
                    foreach(var clip in clips){var st=sm.AddState(clip.name);st.motion=clip;if(clip.name==idle)sm.defaultState=st;}
                    EditorUtility.SetDirty(ac);
                } animator.runtimeAnimatorController=ac;
                PrefabUtility.SaveAsPrefabAsset(root,Out+"/Prefabs/Bee_"+role+".prefab");
            } finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();Debug.Log("Original Bee LOD prefabs built (4 roles).");
    }
}
