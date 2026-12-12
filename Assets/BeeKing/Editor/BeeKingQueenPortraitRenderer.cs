using System.IO;
using UnityEditor;
using UnityEngine;
using BeeKing.Presentation;

namespace BeeKing.Editor
{
    public static class BeeKingQueenPortraitRenderer
    {
        const string QueenPrefabPath = "Assets/FlowerKingdom/Generated/Prefabs/Bee_Queen.prefab";
        const string OutDir = "Assets/BeeKing/Resources/Portraits";

        [MenuItem("Flower Kingdom/9C - Render 3D Queen Bee Portraits")]
        public static void RenderAllMoods()
        {
            var queenPf = AssetDatabase.LoadAssetAtPath<GameObject>(QueenPrefabPath);
            if (!queenPf)
            {
                Debug.LogError("BeeKingQueenPortraitRenderer: Missing Bee_Queen.prefab at " + QueenPrefabPath);
                return;
            }
            Directory.CreateDirectory(OutDir);

            RenderPortrait(queenPf, Path.Combine(OutDir, "QueenPortrait_Regal.png"),
                bgCenter: new Color(0.28f, 0.18f, 0.06f),
                bgEdge: new Color(0.08f, 0.05f, 0.02f),
                keyCol: new Color(1.00f, 0.93f, 0.76f), keyInt: 2.2f,
                rimCol: new Color(1.00f, 0.76f, 0.28f), rimInt: 1.5f,
                yawDeg: 38f, pitchDeg: -8f, rollDeg: 4f, sparkles: false);

            RenderPortrait(queenPf, Path.Combine(OutDir, "QueenPortrait_Alert.png"),
                bgCenter: new Color(0.36f, 0.11f, 0.06f),
                bgEdge: new Color(0.09f, 0.03f, 0.02f),
                keyCol: new Color(1.00f, 0.85f, 0.68f), keyInt: 2.3f,
                rimCol: new Color(1.00f, 0.34f, 0.16f), rimInt: 2.1f,
                yawDeg: 28f, pitchDeg: 6f, rollDeg: -6f, sparkles: false);

            RenderPortrait(queenPf, Path.Combine(OutDir, "QueenPortrait_Victory.png"),
                bgCenter: new Color(0.42f, 0.29f, 0.08f),
                bgEdge: new Color(0.11f, 0.07f, 0.02f),
                keyCol: new Color(1.00f, 0.97f, 0.82f), keyInt: 2.5f,
                rimCol: new Color(1.00f, 0.88f, 0.38f), rimInt: 2.0f,
                yawDeg: 44f, pitchDeg: -14f, rollDeg: 8f, sparkles: true);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] files =
            {
                "Assets/BeeKing/Resources/Portraits/QueenPortrait_Regal.png",
                "Assets/BeeKing/Resources/Portraits/QueenPortrait_Alert.png",
                "Assets/BeeKing/Resources/Portraits/QueenPortrait_Victory.png"
            };
            foreach (var f in files)
            {
                var ti = AssetImporter.GetAtPath(f) as TextureImporter;
                if (ti != null)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.SaveAndReimport();
                }
            }
            Debug.Log("Rendered 3 crisp 3D Bee_Queen model portraits to " + OutDir);
        }

        static void RenderPortrait(GameObject queenPf, string outPath,
            Color bgCenter, Color bgEdge,
            Color keyCol, float keyInt,
            Color rimCol, float rimInt,
            float yawDeg, float pitchDeg, float rollDeg, bool sparkles)
        {
            const int S = 512;
            var stage = new GameObject("_QueenPortraitStudio");
            stage.transform.position = new Vector3(0f, -950f, 0f);

            // Warm stylized honeycomb vignette backdrop quad behind the Queen
            var bgTex = BuildHoneycombBackdropTex(bgCenter, bgEdge, sparkles);
            var bgQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bgQuad.transform.SetParent(stage.transform, false);
            bgQuad.transform.localPosition = new Vector3(0f, 0f, 2.6f);
            bgQuad.transform.localScale = new Vector3(4.5f, 4.5f, 1f);
            bgQuad.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(bgTex, Color.white, 1900);

            // Instantiate ACTUAL 3D Bee_Queen model centered nicely facing slightly right toward dialogue text!
            // Note: Bee_Queen faces -X natively -> BeeForwardCorrection (0,90,0) points nose to +Z,
            // so rotating by (0, 90 + 180 - yawDeg, 0) turns her head toward camera (+Z -> -Z) angled slightly right!
            Quaternion poseRot = Quaternion.Euler(pitchDeg, 180f - yawDeg, rollDeg) * BeeKingAssetRegistry.BeeForwardCorrection;
            var queen = BeeKingAssetRegistry.InstantiateNormalized(queenPf, stage.transform, new Vector3(-0.10f, 0.02f, 0f), 1.50f, poseRot, false);
            if (queen != null)
            {
                var anim = queen.GetComponentInChildren<Animator>();
                if (anim) anim.enabled = false;
            }

            // 3-Point Warm Painterly Studio Lighting
            var keyGo = new GameObject("KeyLight");
            keyGo.transform.SetParent(stage.transform, false);
            keyGo.transform.localRotation = Quaternion.Euler(28f, -35f, 0f);
            var keyL = keyGo.AddComponent<Light>();
            keyL.type = LightType.Directional; keyL.color = keyCol; keyL.intensity = keyInt; keyL.shadows = LightShadows.None;

            var rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(stage.transform, false);
            rimGo.transform.localRotation = Quaternion.Euler(18f, 145f, 0f);
            var rimL = rimGo.AddComponent<Light>();
            rimL.type = LightType.Directional; rimL.color = rimCol; rimL.intensity = rimInt; rimL.shadows = LightShadows.None;

            var fillGo = new GameObject("FillPoint");
            fillGo.transform.SetParent(stage.transform, false);
            fillGo.transform.localPosition = new Vector3(0.9f, -0.4f, -1.6f);
            var fillL = fillGo.AddComponent<Light>();
            fillL.type = LightType.Point; fillL.color = new Color(1f, 0.85f, 0.52f); fillL.intensity = 2.4f; fillL.range = 8f;

            var camGo = new GameObject("PortraitCam");
            camGo.transform.SetParent(stage.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.08f, -2.15f);
            camGo.transform.LookAt(stage.transform.position + new Vector3(0f, 0.02f, 0f));
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgEdge;
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 15f;

            var rt = new RenderTexture(S, S, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, S, S), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;

            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(bgTex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(stage);
        }

        static Texture2D BuildHoneycombBackdropTex(Color centerCol, Color edgeCol, bool sparkles)
        {
            const int S = 512;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            var px = new Color32[S * S];

            // Soft golden bokeh halo coordinates (normalized -1..1) for Victory mood
            Vector3[] bokeh =
            {
                new Vector3(-0.62f,  0.54f, 0.16f),
                new Vector3( 0.58f,  0.48f, 0.14f),
                new Vector3(-0.46f, -0.48f, 0.13f),
                new Vector3( 0.64f, -0.36f, 0.18f),
                new Vector3(-0.18f,  0.66f, 0.11f),
                new Vector3( 0.24f, -0.62f, 0.12f),
                new Vector3(-0.74f,  0.04f, 0.10f),
                new Vector3( 0.72f,  0.08f, 0.11f)
            };

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float nx = (x - S * 0.5f) / (S * 0.5f);
                    float ny = (y - S * 0.5f) / (S * 0.5f);
                    float r = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    Color c = Color.Lerp(centerCol, edgeCol, Mathf.Pow(r, 1.25f));

                    // Warm soft radial aura behind the 3D Queen Bee
                    float halo = Mathf.Exp(-r * r * 3.4f);
                    c += new Color(0.24f, 0.16f, 0.04f, 0f) * halo;

                    // Subtle smooth honeycomb cell pattern in background
                    float gx = x / 54f;
                    float gy = y / 46.8f;
                    float rowOff = (Mathf.FloorToInt(gy) % 2) * 0.5f;
                    float fx = Mathf.Abs(Mathf.Repeat(gx + rowOff, 1f) - 0.5f);
                    float fy = Mathf.Abs(Mathf.Repeat(gy, 1f) - 0.5f);
                    float hexDist = Mathf.Max(fx, fx * 0.5f + fy * 0.866f);
                    float hexRim = Mathf.SmoothStep(0.42f, 0.485f, hexDist) * (1f - r * 0.68f);
                    c += new Color(0.18f, 0.12f, 0.03f, 0f) * hexRim;

                    if (sparkles)
                    {
                        float glow = 0f;
                        for (int i = 0; i < bokeh.Length; i++)
                        {
                            float dx = nx - bokeh[i].x;
                            float dy = ny - bokeh[i].y;
                            float d = Mathf.Sqrt(dx * dx + dy * dy) / bokeh[i].z;
                            if (d < 1f) glow += (1f - d) * (1f - d) * 0.55f;
                        }
                        c = Color.Lerp(c, new Color(1f, 0.92f, 0.54f), Mathf.Clamp01(glow));
                    }
                    c.a = 1f;
                    px[y * S + x] = c;
                }
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
