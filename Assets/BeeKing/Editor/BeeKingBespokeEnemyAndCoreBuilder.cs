using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using FlowerKingdom;

namespace BeeKing.Editor
{
    /// <summary>
    /// Procedurally sculpts realistic, articulated, multi-part PBR 3D prefabs (+Z nose-forward, +Y dorsal-up)
    /// for all remaining enemy species, bosses, Enemy Stronghold Core, and Player Royal Hive Core.
    /// Zero Unity primitives, zero Default-Material — every mesh & URP/Lit material is saved cleanly as an asset.
    /// </summary>
    public static class BeeKingBespokeEnemyAndCoreBuilder
    {
        public const string OutDir = "Assets/BeeKing/Generated/BespokeEnemies";
        const string MeshDir = OutDir + "/Meshes";
        const string MatDir = OutDir + "/Materials";
        const string PrefabDir = OutDir + "/Prefabs";

        public const string AntRaiderPrefabPath = PrefabDir + "/Enemy_AntRaider.prefab";
        public const string AntQueenBossPrefabPath = PrefabDir + "/Enemy_AntQueenBoss.prefab";
        public const string SpiderAmbusherPrefabPath = PrefabDir + "/Enemy_SpiderAmbusher.prefab";
        public const string SpiderQueenBossPrefabPath = PrefabDir + "/Enemy_SpiderQueenBoss.prefab";
        public const string HornetHunterPrefabPath = PrefabDir + "/Enemy_HornetHunter.prefab";
        public const string HornetBossPrefabPath = PrefabDir + "/Enemy_HornetBoss.prefab";
        public const string BeetleSoldierPrefabPath = PrefabDir + "/Enemy_BeetleSoldier.prefab";
        public const string StagBeetleBossPrefabPath = PrefabDir + "/Enemy_StagBeetleBoss.prefab";
        public const string WaxBorerPrefabPath = PrefabDir + "/Enemy_WaxBorer.prefab";
        public const string EnemyStrongholdCorePrefabPath = PrefabDir + "/Prop_EnemyStrongholdCore.prefab";
        public const string PlayerHiveCorePrefabPath = PrefabDir + "/Prop_PlayerHiveCore.prefab";

        [MenuItem("Flower Kingdom/9D - Build Bespoke 3D Enemies & Cores")]
        public static void BuildAllEnemiesAndCores()
        {
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);

            BuildAntQueenBossPrefab();
            BuildSpiderQueenBossPrefab();
            BuildHornetHunterPrefab();
            BuildHornetBossPrefab();
            BuildBeetleSoldierPrefab();
            BuildStagBeetleBossPrefab();
            BuildWaxBorerPrefab();
            BuildEnemyStrongholdCorePrefab();
            BuildPlayerHiveCorePrefab();

            AssetDatabase.SaveAssets();
            Debug.Log("Built bespoke PBR 3D enemy & core prefabs (with classic Ant/Spider rigs preserved for Queens).");
        }

        static GameObject InstantiateClassicRigForBoss(string classicPrefabPath, string bossName)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(classicPrefabPath);
            if (!src) throw new System.InvalidOperationException("Missing classic insect prefab at " + classicPrefabPath);
            var root = Object.Instantiate(src);
            root.name = bossName;

            // Remove LODGroup & LOD1_Static so the full articulated rig + Boss crown/wings stay visible at ALL zoom levels!
            var lodGrp = root.GetComponent<LODGroup>();
            if (lodGrp) Object.DestroyImmediate(lodGrp);
            var lod1 = root.transform.Find("LOD1_Static");
            if (!lod1)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "LOD1_Static") { lod1 = t; break; }
            }
            if (lod1) Object.DestroyImmediate(lod1.gameObject);
            return root;
        }

        static float SampleDorsalY(Mesh m, float targetZ, float bandZ, float maxAbsX, float fallbackY)
        {
            if (!m) return fallbackY;
            var verts = m.vertices;
            float bestY = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                if (Mathf.Abs(v.z - targetZ) <= bandZ && Mathf.Abs(v.x) <= maxAbsX && v.y > bestY)
                    bestY = v.y;
            }
            return bestY > float.MinValue * 0.5f ? bestY : fallbackY;
        }

        // =========================================================================
        // 1. KIẾN CHÚA ĐẠI ĐÀN (Enemy_AntQueenBoss) — Cloned directly from Classic Ant_Raider rig
        //    Preserves 100% smooth classic Ant walk animation + adds Royal Crown, Alate Wings & Brood Plates!
        // =========================================================================
        static void BuildAntQueenBossPrefab()
        {
            var matRoyal = MakePbrMat("AntQ_RoyalCrimson", new Color(0.58f, 0.09f, 0.07f), 0.34f, 0.82f);
            var matAmber = MakePbrMat("AntQ_BroodAmber", new Color(0.96f, 0.46f, 0.12f), 0.18f, 0.88f, new Color(0.85f, 0.28f, 0.06f) * 1.15f);
            var matGold = MakePbrMat("AntQ_CrownGold", new Color(0.92f, 0.68f, 0.20f), 0.72f, 0.82f, new Color(0.45f, 0.28f, 0.04f) * 0.45f);
            var matWing = MakeWingMat("AntQ_RoyalWing", new Color(0.92f, 0.56f, 0.24f, 0.42f));

            var root = InstantiateClassicRigForBoss("Assets/FlowerKingdom/Generated/Prefabs/Ant_Raider.prefab", "Enemy_AntQueenBoss");
            var motion = root.GetComponent<InsectMotion>();
            Transform visual = motion && motion.visual ? motion.visual : (root.transform.Find("Visual") ?? root.transform);
            Transform body = visual.Find("Body") ?? visual;

            // Sample exact dorsal mesh surface height at Head, Thorax & Gaster so ornaments embed 100% flush!
            Bounds bb = new Bounds(new Vector3(0f, 0.62f, 0f), new Vector3(0.36f, 0.36f, 1.10f));
            var bodyMf = body.GetComponent<MeshFilter>();
            Mesh bMesh = bodyMf ? bodyMf.sharedMesh : null;
            if (bMesh) bb = bMesh.bounds;

            float headZ = bb.max.z * 0.66f;
            float thoraxZ = bb.center.z + bb.extents.z * 0.15f;
            float gasterZ = bb.min.z * 0.52f;
            float headY = SampleDorsalY(bMesh, headZ, 0.09f, bb.extents.x * 0.65f, bb.center.y + 0.08f) - 0.025f;
            float thoraxY = SampleDorsalY(bMesh, thoraxZ, 0.10f, bb.extents.x * 0.65f, bb.center.y + 0.08f) - 0.020f;

            // 3-Horned Golden Royal Matriarch Crown embedded flush into Head/Pronotum
            var crestMesh = CreateCurvedHornMesh("AntQ_CrestHorn", 0.028f, 0.005f, 0.21f, 0.035f, false);
            AddPart(body, "RoyalCrest_C", crestMesh, matGold, new Vector3(0f, headY, headZ), Quaternion.Euler(28f, 0f, 0f));
            AddPart(body, "RoyalCrest_L", crestMesh, matGold, new Vector3(-bb.extents.x * 0.32f, headY - 0.015f, headZ - 0.02f), Quaternion.Euler(24f, -24f, 16f));
            AddPart(body, "RoyalCrest_R", crestMesh, matGold, new Vector3(bb.extents.x * 0.32f, headY - 0.015f, headZ - 0.02f), Quaternion.Euler(24f, 24f, -16f));

            // Armored Royal Thorax Mantle + Translucent Golden-Amber Alate Queen Wings rooted cleanly into Thorax!
            AddPart(body, "QueenThoraxMantle", CreateEllipsoidMesh("AntQ_Saddle", bb.extents.x * 0.62f, 0.052f, 0.16f, 16, 10), matRoyal, new Vector3(0f, thoraxY, thoraxZ), Quaternion.identity);
            var fWing = CreateWingMesh("AntQ_WF", 0.72f, 0.22f);
            var rWing = CreateWingMesh("AntQ_WR", 0.52f, 0.15f);
            for (int side = -1; side <= 1; side += 2)
            {
                var wf = AddPart(body, $"QueenWingF_{(side < 0 ? "L" : "R")}", fWing, matWing,
                    new Vector3(side * bb.extents.x * 0.42f, thoraxY + 0.01f, thoraxZ + 0.02f),
                    Quaternion.Euler(10f, side * -60f, side * 12f));
                if (side < 0) wf.transform.localScale = new Vector3(-1f, 1f, 1f);

                var wr = AddPart(body, $"QueenWingR_{(side < 0 ? "L" : "R")}", rWing, matWing,
                    new Vector3(side * bb.extents.x * 0.38f, thoraxY - 0.01f, thoraxZ - 0.05f),
                    Quaternion.Euler(8f, side * -70f, side * 8f));
                if (side < 0) wr.transform.localScale = new Vector3(-1f, 1f, 1f);
            }

            // Glowing Royal Brood Gaster Tergite Bands + Golden Stinger seated directly on Gaster surface!
            for (int i = 0; i < 3; i++)
            {
                float tz = Mathf.Lerp(gasterZ + 0.10f, bb.min.z + 0.14f, i / 2f);
                float gy = SampleDorsalY(bMesh, tz, 0.08f, bb.extents.x * 0.70f, bb.center.y + 0.08f) - 0.028f;
                float tw = bb.extents.x * (0.72f - i * 0.12f);
                AddPart(body, $"QueenBroodBand_{i}", CreateEllipsoidMesh($"AntQ_Band_{i}", tw, 0.042f, 0.058f, 14, 8),
                    i == 1 ? matAmber : matGold, new Vector3(0f, gy, tz), Quaternion.Euler(8f, 0f, 0f));
            }
            float tipY = SampleDorsalY(bMesh, bb.min.z + 0.05f, 0.06f, 0.08f, bb.center.y) - 0.04f;
            AddPart(body, "RoyalStinger", CreateCurvedHornMesh("AntQ_Stinger", 0.032f, 0.005f, 0.18f, -0.02f, false),
                matGold, new Vector3(0f, tipY, bb.min.z + 0.04f), Quaternion.identity);

            SavePrefab(root, AntQueenBossPrefabPath);
        }

        // =========================================================================
        // 2. NHỆN CHÚA TƠ ĐỘC (Enemy_SpiderQueenBoss) — Cloned directly from Classic Spider_Ambusher rig
        //    Preserves 100% smooth classic Spider walk animation (identity Leg_* pivots!) + Royal Widow Armor!
        // =========================================================================
        static void BuildSpiderQueenBossPrefab()
        {
            var matCrimsonMark = MakePbrMat("SpiderQ_WidowCrimson", new Color(0.84f, 0.12f, 0.14f), 0.25f, 0.84f, new Color(0.68f, 0.08f, 0.10f) * 1.05f);
            var matThorn = MakePbrMat("SpiderQ_BronzeThorn", new Color(0.82f, 0.58f, 0.20f), 0.72f, 0.82f, new Color(0.40f, 0.24f, 0.05f) * 0.40f);
            var matObsidian = MakePbrMat("SpiderQ_Obsidian", new Color(0.11f, 0.08f, 0.13f), 0.48f, 0.82f);

            var root = InstantiateClassicRigForBoss("Assets/FlowerKingdom/Generated/Prefabs/Spider_Ambusher.prefab", "Enemy_SpiderQueenBoss");
            var motion = root.GetComponent<InsectMotion>();
            Transform visual = motion && motion.visual ? motion.visual : (root.transform.Find("Visual") ?? root.transform);
            Transform body = visual.Find("Body") ?? visual;

            Bounds bb = new Bounds(new Vector3(0f, 0.64f, 0f), new Vector3(0.55f, 0.42f, 1.15f));
            var bodyMf = body.GetComponent<MeshFilter>();
            Mesh bMesh = bodyMf ? bodyMf.sharedMesh : null;
            if (bMesh) bb = bMesh.bounds;

            float headZ = bb.max.z * 0.46f;
            float abdZ = bb.min.z * 0.46f;
            float headY = SampleDorsalY(bMesh, headZ, 0.10f, bb.extents.x * 0.55f, bb.center.y + 0.05f) - 0.030f;

            // Royal Bronze-Gold 3-Spire Arachnid Diadem seated flush into Cephalothorax!
            var crownHorn = CreateCurvedHornMesh("SpiderQ_CrownHorn", 0.030f, 0.005f, 0.22f, 0.035f, false);
            AddPart(body, "QueenCrown_C", crownHorn, matThorn, new Vector3(0f, headY, headZ), Quaternion.Euler(26f, 0f, 0f));
            AddPart(body, "QueenCrown_L", crownHorn, matThorn, new Vector3(-bb.extents.x * 0.28f, headY - 0.02f, headZ - 0.02f), Quaternion.Euler(22f, -24f, 16f));
            AddPart(body, "QueenCrown_R", crownHorn, matThorn, new Vector3(bb.extents.x * 0.28f, headY - 0.02f, headZ - 0.02f), Quaternion.Euler(22f, 24f, -16f));

            // Glowing Crimson Widow Dorsal Hourglass Crests & Swept Chitin Thorns embedded directly on Abdomen!
            for (int t = 0; t < 3; t++)
            {
                float tz = Mathf.Lerp(abdZ + 0.10f, bb.min.z + 0.18f, t / 2f);
                float ay = SampleDorsalY(bMesh, tz, 0.09f, bb.extents.x * 0.60f, bb.max.y - 0.06f) - 0.032f;
                float tw = bb.extents.x * (0.50f - Mathf.Abs(t - 1) * 0.12f);
                AddPart(body, $"WidowCrest_{t}", CreateEllipsoidMesh($"SpiderQ_Plate_{t}", tw, 0.040f, 0.060f, 14, 8),
                    t == 1 ? matThorn : matCrimsonMark, new Vector3(0f, ay, tz), Quaternion.Euler(10f, 0f, 0f));
            }
            float spineY1 = SampleDorsalY(bMesh, abdZ + 0.04f, 0.10f, bb.extents.x * 0.75f, bb.max.y - 0.08f) - 0.055f;
            float spineY2 = SampleDorsalY(bMesh, abdZ - 0.14f, 0.10f, bb.extents.x * 0.75f, bb.max.y - 0.10f) - 0.065f;
            var backSpine = CreateCurvedHornMesh("SpiderQ_BackSpine", 0.026f, 0.005f, 0.19f, 0.03f, false);
            for (int side = -1; side <= 1; side += 2)
            {
                AddPart(body, $"QueenSpineA_{side}", backSpine, matObsidian, new Vector3(side * bb.extents.x * 0.52f, spineY1, abdZ + 0.04f), Quaternion.Euler(30f, side * 26f, 0f));
                AddPart(body, $"QueenSpineB_{side}", backSpine, matThorn, new Vector3(side * bb.extents.x * 0.46f, spineY2, abdZ - 0.14f), Quaternion.Euler(26f, side * 32f, 0f));
            }

            SavePrefab(root, SpiderQueenBossPrefabPath);
        }

        // =========================================================================
        // 5. VÒ VẼ SĂN MỒI (Enemy_HornetHunter) — Fierce Vespa Mandarinia Giant Hornet
        // =========================================================================
        static void BuildHornetHunterPrefab()
        {
            var matOrange = MakePbrMat("Hornet_VespaOrange", new Color(0.96f, 0.46f, 0.08f), 0.16f, 0.72f);
            var matPitch = MakePbrMat("Hornet_ObsidianChitin", new Color(0.08f, 0.06f, 0.05f), 0.32f, 0.78f);
            var matThorax = MakePbrMat("Hornet_DarkMahogany", new Color(0.16f, 0.09f, 0.06f), 0.25f, 0.66f);
            var matEye = MakePbrMat("Hornet_DarkEye", new Color(0.12f, 0.05f, 0.04f), 0.20f, 0.94f);
            var matWing = MakeWingMat("Hornet_RussetWing", new Color(0.78f, 0.48f, 0.22f, 0.44f));

            var root = new GameObject("Enemy_HornetHunter");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Broad Vespid Orange Head Shield (characteristic swollen temples/genae of Asian Giant Hornet!)
            AddPart(visual.transform, "HeadShield", CreateEllipsoidMesh("Hornet_Head", 0.195f, 0.165f, 0.155f, 18, 12), matOrange, new Vector3(0f, 0.06f, 0.46f), Quaternion.Euler(14f, 0f, 0f));
            var eyeMesh = CreateEllipsoidMesh("Hornet_Eye", 0.058f, 0.105f, 0.072f, 12, 10);
            AddPart(visual.transform, "Eye_L", eyeMesh, matEye, new Vector3(-0.155f, 0.08f, 0.50f), Quaternion.Euler(0f, -18f, 12f));
            AddPart(visual.transform, "Eye_R", eyeMesh, matEye, new Vector3(0.155f, 0.08f, 0.50f), Quaternion.Euler(0f, 18f, -12f));

            // Interlocking Pitch-Black Butcher Mandibles + Swept Antennae
            AddCurvedMandibles(visual.transform, joints, "Hornet", matPitch, new Vector3(0.082f, -0.05f, 0.57f), 0.19f, 0.048f);
            AddElbowedAntennae(visual.transform, joints, "Hornet", matPitch, new Vector3(0.062f, 0.16f, 0.56f), 0.16f, 0.22f);

            // Muscular Vespid Thorax + Scutellum Plate + Narrow Wasp Waist
            AddPart(visual.transform, "Thorax", CreateEllipsoidMesh("Hornet_Thorax", 0.22f, 0.21f, 0.27f, 18, 14), matThorax, new Vector3(0f, 0.07f, 0.15f), Quaternion.identity);
            AddPart(visual.transform, "Scutellum", CreateEllipsoidMesh("Hornet_Scutellum", 0.16f, 0.08f, 0.12f, 14, 10), matOrange, new Vector3(0f, 0.22f, 0.02f), Quaternion.identity);
            AddPart(visual.transform, "Petiole", CreateEllipsoidMesh("Hornet_Petiole", 0.065f, 0.065f, 0.09f, 10, 8), matPitch, new Vector3(0f, 0.03f, -0.12f), Quaternion.identity);

            // 6-Band Vivid Orange & Obsidian Vespid Gaster + Lethal Curved Stinger
            var abd = new GameObject("AbdomenGroup").transform;
            abd.SetParent(visual.transform, false);
            abd.localPosition = new Vector3(0f, 0.03f, -0.16f);
            abd.localRotation = Quaternion.Euler(14f, 0f, 0f);
            float[] sz = { -0.08f, -0.20f, -0.33f, -0.46f, -0.58f, -0.68f };
            float[] sr = { 0.17f, 0.23f, 0.24f, 0.21f, 0.15f, 0.095f };
            for (int i = 0; i < sz.Length; i++)
                AddPart(abd, $"VespaSeg_{i}", CreateEllipsoidMesh($"Hornet_Seg_{i}", sr[i], sr[i] * 0.92f, 0.115f, 16, 12), (i == 5 || i % 2 == 1) ? matOrange : matPitch, new Vector3(0f, 0f, sz[i]), Quaternion.identity);
            AddPart(abd, "VenomStinger", CreateCurvedHornMesh("Hornet_Stinger", 0.048f, 0.004f, 0.28f, -0.045f, false), matPitch, new Vector3(0f, 0f, -0.71f), Quaternion.identity);

            AddFourWings(visual.transform, joints, "Hornet", matWing, new Vector3(0.16f, 0.24f, 0.16f), 0.86f, 0.23f, 0.58f, 0.16f, 24f);
            AddArchedInsectLegs(visual.transform, joints, "Hornet", matPitch, matOrange, 3, 0.15f, -0.04f, new[] { 0.26f, 0.10f, -0.05f }, new[] { 30f, 0f, -34f }, 0.20f, 0.24f, 0.024f);

            AttachMotion(root, visual.transform, joints, true, 17.5f);
            SavePrefab(root, HornetHunterPrefabPath);
        }

        // =========================================================================
        // 6. ONG BẮP CÀY CHÚA ĐẠI NGÀN (Enemy_HornetBoss) — Sovereign Giant Hornet Empress
        // =========================================================================
        static void BuildHornetBossPrefab()
        {
            var matSovereignGold = MakePbrMat("HornetB_SovereignAmber", new Color(0.84f, 0.48f, 0.12f), 0.56f, 0.80f, new Color(0.35f, 0.16f, 0.02f) * 0.35f);
            var matObsidian = MakePbrMat("HornetB_ObsidianPlate", new Color(0.07f, 0.06f, 0.07f), 0.58f, 0.86f);
            var matDarkEye = MakePbrMat("HornetB_CompoundEye", new Color(0.14f, 0.04f, 0.04f), 0.35f, 0.95f, new Color(0.32f, 0.05f, 0.03f) * 0.45f);
            var matCrimson = MakePbrMat("HornetB_CrimsonStinger", new Color(0.76f, 0.16f, 0.08f), 0.45f, 0.88f, new Color(0.55f, 0.10f, 0.04f) * 0.65f);
            var matWing = MakeWingMat("HornetB_ImperialWing", new Color(0.82f, 0.52f, 0.22f, 0.44f));

            var root = new GameObject("Enemy_HornetBoss");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Sculpted Vespid Head Shield + Glossy Dark-Obsidian Compound Eyes
            AddPart(visual.transform, "Head", CreateEggMesh("HornetB_Head", 0.22f, 0.19f, 0.18f, -0.16f), matSovereignGold, new Vector3(0f, 0.09f, 0.54f), Quaternion.Euler(16f, 0f, 0f));
            var eyeMesh = CreateEllipsoidMesh("HornetB_Eye", 0.062f, 0.122f, 0.082f, 14, 10);
            AddPart(visual.transform, "Eye_L", eyeMesh, matDarkEye, new Vector3(-0.175f, 0.11f, 0.57f), Quaternion.Euler(0f, -20f, 14f));
            AddPart(visual.transform, "Eye_R", eyeMesh, matDarkEye, new Vector3(0.175f, 0.11f, 0.57f), Quaternion.Euler(0f, 20f, -14f));

            var warHorn = CreateCurvedHornMesh("HornetB_WarHorn", 0.038f, 0.005f, 0.28f, 0.05f, false);
            AddPart(visual.transform, "WarHorn_L", warHorn, matObsidian, new Vector3(-0.095f, 0.24f, 0.50f), Quaternion.Euler(28f, -22f, 18f));
            AddPart(visual.transform, "WarHorn_R", warHorn, matObsidian, new Vector3(0.095f, 0.24f, 0.50f), Quaternion.Euler(28f, 22f, -18f));
            AddPart(visual.transform, "WarCrest_C", warHorn, matCrimson, new Vector3(0f, 0.26f, 0.48f), Quaternion.Euler(34f, 0f, 0f));

            AddCurvedMandibles(visual.transform, joints, "HornetB", matObsidian, new Vector3(0.105f, -0.05f, 0.68f), 0.26f, 0.058f);
            AddElbowedAntennae(visual.transform, joints, "HornetB", matObsidian, new Vector3(0.075f, 0.20f, 0.66f), 0.20f, 0.28f);

            // Heavy Armored Sovereign Thorax + Shoulder Spines
            AddPart(visual.transform, "Thorax", CreateEllipsoidMesh("HornetB_Thorax", 0.29f, 0.27f, 0.34f, 20, 14), matObsidian, new Vector3(0f, 0.10f, 0.16f), Quaternion.identity);
            AddPart(visual.transform, "DorsalMantle", CreateEllipsoidMesh("HornetB_Mantle", 0.26f, 0.12f, 0.28f, 16, 12), matSovereignGold, new Vector3(0f, 0.30f, 0.16f), Quaternion.identity);
            AddPart(visual.transform, "ShoulderSpike_L", warHorn, matSovereignGold, new Vector3(-0.26f, 0.22f, 0.20f), Quaternion.Euler(-15f, -48f, 35f));
            AddPart(visual.transform, "ShoulderSpike_R", warHorn, matSovereignGold, new Vector3(0.26f, 0.22f, 0.20f), Quaternion.Euler(-15f, 48f, -35f));

            // Massive 7-Band Sovereign Gaster + Royal Lance Stinger
            var abd = new GameObject("RoyalAbdomen").transform;
            abd.SetParent(visual.transform, false);
            abd.localPosition = new Vector3(0f, 0.05f, -0.18f);
            abd.localRotation = Quaternion.Euler(15f, 0f, 0f);
            float[] sz = { -0.10f, -0.24f, -0.40f, -0.56f, -0.71f, -0.84f, -0.94f };
            float[] sr = { 0.22f, 0.30f, 0.32f, 0.29f, 0.23f, 0.16f, 0.10f };
            for (int i = 0; i < sz.Length; i++)
            {
                Material m = (i == 6) ? matCrimson : (i % 2 == 1 ? matSovereignGold : matObsidian);
                AddPart(abd, $"EmpressSeg_{i}", CreateEllipsoidMesh($"HornetB_Seg_{i}", sr[i], sr[i] * 0.92f, 0.135f, 18, 12), m, new Vector3(0f, 0f, sz[i]), Quaternion.identity);
            }
            AddPart(abd, "LanceStinger", CreateCurvedHornMesh("HornetB_Stinger", 0.064f, 0.005f, 0.38f, -0.06f, false), matCrimson, new Vector3(0f, 0f, -0.96f), Quaternion.identity);

            AddFourWings(visual.transform, joints, "HornetB", matWing, new Vector3(0.22f, 0.31f, 0.18f), 1.08f, 0.30f, 0.74f, 0.21f, 22f);
            AddArchedInsectLegs(visual.transform, joints, "HornetB", matObsidian, matSovereignGold, 3, 0.20f, -0.05f, new[] { 0.32f, 0.14f, -0.06f }, new[] { 30f, 0f, -34f }, 0.26f, 0.30f, 0.030f);

            AttachMotion(root, visual.transform, joints, true, 16f);
            SavePrefab(root, HornetBossPrefabPath);
        }

        // =========================================================================
        // 7. BỌ CÁNH CỨNG THIẾT GIÁP (Enemy_BeetleSoldier) — Glossy Horned Scarab/Rhino Beetle
        // =========================================================================
        static void BuildBeetleSoldierPrefab()
        {
            var matCarapace = MakePbrMat("Beetle_ObsidianBronze", new Color(0.11f, 0.13f, 0.16f), 0.68f, 0.84f);
            var matElytra = MakePbrMat("Beetle_CopperSheen", new Color(0.24f, 0.17f, 0.11f), 0.62f, 0.80f);
            var matHorn = MakePbrMat("Beetle_PolishedHorn", new Color(0.32f, 0.24f, 0.16f), 0.58f, 0.82f);
            var matEye = MakePbrMat("Beetle_AmberEye", new Color(0.95f, 0.62f, 0.16f), 0.15f, 0.90f, new Color(0.75f, 0.42f, 0.08f) * 0.8f);

            var root = new GameObject("Enemy_BeetleSoldier");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Armored Clypeus Head + Curved Nasal Rhino Horn
            AddPart(visual.transform, "Head", CreateEllipsoidMesh("Beetle_Head", 0.17f, 0.12f, 0.16f, 16, 12), matCarapace, new Vector3(0f, 0.14f, 0.42f), Quaternion.Euler(10f, 0f, 0f));
            AddPart(visual.transform, "NasalHorn", CreateCurvedHornMesh("Beetle_NoseHorn", 0.048f, 0.008f, 0.28f, 0.09f, true), matHorn, new Vector3(0f, 0.16f, 0.52f), Quaternion.Euler(-28f, 0f, 0f));
            var eyeMesh = CreateEllipsoidMesh("Beetle_Eye", 0.038f, 0.042f, 0.045f, 10, 8);
            AddPart(visual.transform, "Eye_L", eyeMesh, matEye, new Vector3(-0.145f, 0.15f, 0.45f), Quaternion.identity);
            AddPart(visual.transform, "Eye_R", eyeMesh, matEye, new Vector3(0.145f, 0.15f, 0.45f), Quaternion.identity);
            AddCurvedMandibles(visual.transform, joints, "Beetle", matHorn, new Vector3(0.085f, 0.09f, 0.54f), 0.16f, 0.040f);

            // Broad Domed Pronotum Shield + Thoracic Horn
            AddPart(visual.transform, "Pronotum", CreateEllipsoidMesh("Beetle_Pronotum", 0.30f, 0.20f, 0.23f, 18, 14), matCarapace, new Vector3(0f, 0.20f, 0.18f), Quaternion.Euler(6f, 0f, 0f));
            AddPart(visual.transform, "ThoraxHorn", CreateCurvedHornMesh("Beetle_ThoraxHorn", 0.052f, 0.010f, 0.22f, -0.04f, true), matHorn, new Vector3(0f, 0.35f, 0.26f), Quaternion.Euler(14f, 0f, 0f));

            // Split Paired Sculpted Elytra Wing-Cases + Ventral Abdomen
            AddPart(visual.transform, "VentralBody", CreateEllipsoidMesh("Beetle_Ventral", 0.29f, 0.16f, 0.38f, 16, 12), matCarapace, new Vector3(0f, 0.15f, -0.22f), Quaternion.identity);
            var elytraMesh = CreateEggMesh("Beetle_Elytron", 0.165f, 0.16f, 0.40f, 0.15f);
            AddPart(visual.transform, "Elytron_L", elytraMesh, matElytra, new Vector3(-0.145f, 0.24f, -0.22f), Quaternion.Euler(4f, 3f, 8f));
            AddPart(visual.transform, "Elytron_R", elytraMesh, matElytra, new Vector3(0.145f, 0.24f, -0.22f), Quaternion.Euler(4f, -3f, -8f));
            AddPart(visual.transform, "Scutellum", CreateEllipsoidMesh("Beetle_Scutellum", 0.065f, 0.045f, 0.075f, 10, 8), matHorn, new Vector3(0f, 0.35f, 0.0f), Quaternion.identity);

            // 6 Stout Armored Digging Legs
            AddArchedInsectLegs(visual.transform, joints, "Beetle", matCarapace, matHorn, 3, 0.22f, 0.12f, new[] { 0.22f, -0.02f, -0.28f }, new[] { 34f, 0f, -36f }, 0.24f, 0.26f, 0.032f);

            AttachMotion(root, visual.transform, joints, false, 9f);
            SavePrefab(root, BeetleSoldierPrefabPath);
        }

        // =========================================================================
        // 8. BỌ KẸP KÌM KHỔNG LỒ (Enemy_StagBeetleBoss) — Colossal Lucanid Stag Beetle
        // =========================================================================
        static void BuildStagBeetleBossPrefab()
        {
            var matArmor = MakePbrMat("Stag_GunmetalObsidian", new Color(0.09f, 0.10f, 0.13f), 0.74f, 0.86f);
            var matBronze = MakePbrMat("Stag_ForgedBronze", new Color(0.46f, 0.25f, 0.12f), 0.70f, 0.82f);
            var matAntler = MakePbrMat("Stag_CrimsonBronzeAntler", new Color(0.58f, 0.20f, 0.10f), 0.65f, 0.84f, new Color(0.35f, 0.08f, 0.03f) * 0.45f);
            var matEye = MakePbrMat("Stag_BlazeEye", new Color(1.0f, 0.48f, 0.12f), 0.15f, 0.92f, new Color(0.92f, 0.36f, 0.06f) * 1.2f);
            var matInnerWing = MakeWingMat("Stag_GoldUnderWing", new Color(0.96f, 0.72f, 0.26f, 0.42f));

            var root = new GameObject("Enemy_StagBeetleBoss");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Broad Flanged Lucanid Head Crest
            AddPart(visual.transform, "HeadPlate", CreateEllipsoidMesh("Stag_Head", 0.28f, 0.14f, 0.20f, 18, 12), matArmor, new Vector3(0f, 0.18f, 0.42f), Quaternion.Euler(6f, 0f, 0f));
            AddPart(visual.transform, "HeadCrownCrest", CreateEllipsoidMesh("Stag_HeadCrest", 0.31f, 0.06f, 0.14f, 14, 10), matBronze, new Vector3(0f, 0.27f, 0.40f), Quaternion.Euler(-12f, 0f, 0f));
            var eyeMesh = CreateEllipsoidMesh("Stag_Eye", 0.045f, 0.048f, 0.052f, 10, 8);
            AddPart(visual.transform, "Eye_L", eyeMesh, matEye, new Vector3(-0.23f, 0.19f, 0.46f), Quaternion.identity);
            AddPart(visual.transform, "Eye_R", eyeMesh, matEye, new Vector3(0.23f, 0.19f, 0.46f), Quaternion.identity);

            // MASSIVE SERRATED STAG ANTLER MANDIBLES (Jaw_L / Jaw_R articulated with Attack!)
            var antlerMain = CreateCurvedHornMesh("Stag_AntlerMain", 0.058f, 0.014f, 0.62f, 0.08f, true);
            var antlerTooth = CreateCurvedHornMesh("Stag_AntlerTooth", 0.028f, 0.005f, 0.16f, 0.01f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var jaw = new GameObject($"Jaw_{tag}").transform;
                jaw.SetParent(visual.transform, false);
                jaw.localPosition = new Vector3(side * 0.16f, 0.15f, 0.55f);
                jaw.localRotation = Quaternion.Euler(-6f, side * -12f, 0f);
                AddPart(jaw, "MainBeam", antlerMain, matAntler, Vector3.zero, Quaternion.Euler(0f, side * -8f, side * -12f));
                // Inner serrated pincer teeth!
                AddPart(jaw, "InnerTooth_1", antlerTooth, matBronze, new Vector3(side * -0.02f, 0.02f, 0.24f), Quaternion.Euler(0f, side * -68f, 0f));
                AddPart(jaw, "InnerTooth_2", antlerTooth, matBronze, new Vector3(side * -0.03f, 0.04f, 0.42f), Quaternion.Euler(0f, side * -62f, 0f));
                AddPart(jaw, "ForkTip", antlerTooth, matAntler, new Vector3(side * 0.01f, 0.07f, 0.52f), Quaternion.Euler(-18f, side * -32f, 0f));
                joints.Add(jaw);
            }
            AddElbowedAntennae(visual.transform, joints, "Stag", matArmor, new Vector3(0.20f, 0.16f, 0.52f), 0.18f, 0.18f);

            // Broad Armored Pronotum + Split Bronze-Obsidian Elytra + Subtle Golden Underwings
            AddPart(visual.transform, "Pronotum", CreateEllipsoidMesh("Stag_Pronotum", 0.36f, 0.22f, 0.25f, 18, 14), matArmor, new Vector3(0f, 0.23f, 0.14f), Quaternion.identity);
            AddPart(visual.transform, "PronotumRim", CreateEllipsoidMesh("Stag_Rim", 0.39f, 0.07f, 0.22f, 16, 10), matBronze, new Vector3(0f, 0.22f, 0.14f), Quaternion.identity);
            AddPart(visual.transform, "AbdomenCore", CreateEllipsoidMesh("Stag_Ventral", 0.34f, 0.18f, 0.44f, 16, 12), matArmor, new Vector3(0f, 0.17f, -0.28f), Quaternion.identity);

            var elytron = CreateEggMesh("Stag_Elytron", 0.195f, 0.18f, 0.46f, 0.16f);
            AddPart(visual.transform, "Elytron_L", elytron, matBronze, new Vector3(-0.175f, 0.28f, -0.28f), Quaternion.Euler(5f, 5f, 10f));
            AddPart(visual.transform, "Elytron_R", elytron, matBronze, new Vector3(0.175f, 0.28f, -0.28f), Quaternion.Euler(5f, -5f, -10f));
            var underWing = CreateWingMesh("Stag_UnderWing", 0.46f, 0.18f);
            AddPart(visual.transform, "UnderWing_L", underWing, matInnerWing, new Vector3(-0.08f, 0.27f, -0.18f), Quaternion.Euler(6f, -68f, 0f)).transform.localScale = new Vector3(-1f, 1f, 1f);
            AddPart(visual.transform, "UnderWing_R", underWing, matInnerWing, new Vector3(0.08f, 0.27f, -0.18f), Quaternion.Euler(6f, 68f, 0f));

            // 6 Heavy Spiked Legs
            AddArchedInsectLegs(visual.transform, joints, "Stag", matArmor, matBronze, 3, 0.26f, 0.14f, new[] { 0.18f, -0.08f, -0.34f }, new[] { 34f, 0f, -38f }, 0.30f, 0.34f, 0.038f);

            AttachMotion(root, visual.transform, joints, false, 8.5f);
            SavePrefab(root, StagBeetleBossPrefabPath);
        }

        // =========================================================================
        // 9. SÂU ĐỤC SÁP (Enemy_WaxBorer) — Armored Hive-Beetle / Wax-Moth Burrowing Larva
        // =========================================================================
        static void BuildWaxBorerPrefab()
        {
            var matHead = MakePbrMat("Borer_ChitinHead", new Color(0.32f, 0.12f, 0.06f), 0.28f, 0.78f);
            var matCream = MakePbrMat("Borer_CreamFlesh", new Color(0.92f, 0.82f, 0.58f), 0.04f, 0.52f);
            var matPlate = MakePbrMat("Borer_DorsalPlate", new Color(0.56f, 0.32f, 0.14f), 0.18f, 0.65f);
            var matDot = MakePbrMat("Borer_Spiracle", new Color(0.20f, 0.08f, 0.04f), 0.20f, 0.75f);

            var root = new GameObject("Enemy_WaxBorer");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Glossy Chitin Head Capsule + Chewing Mandibles
            AddPart(visual.transform, "HeadCapsule", CreateEllipsoidMesh("Borer_Head", 0.15f, 0.13f, 0.14f, 14, 12), matHead, new Vector3(0f, 0.12f, 0.44f), Quaternion.Euler(18f, 0f, 0f));
            AddCurvedMandibles(visual.transform, joints, "Borer", matDot, new Vector3(0.065f, 0.07f, 0.55f), 0.13f, 0.036f);

            // 7 Undulating Segmented Larval Rings + Dorsal Chitin Shields + Lateral Spiracles
            float[] sz = { 0.28f, 0.14f, -0.01f, -0.16f, -0.31f, -0.45f, -0.57f };
            float[] sr = { 0.165f, 0.195f, 0.210f, 0.205f, 0.185f, 0.155f, 0.110f };
            float[] sy = { 0.13f, 0.15f, 0.16f, 0.15f, 0.13f, 0.12f, 0.10f };
            var spiracle = CreateEllipsoidMesh("Borer_Dot", 0.022f, 0.022f, 0.022f, 8, 6);
            for (int i = 0; i < sz.Length; i++)
            {
                AddPart(visual.transform, $"Seg_{i}", CreateEllipsoidMesh($"Borer_Seg_{i}", sr[i], sr[i] * 0.86f, 0.115f, 16, 10), matCream, new Vector3(0f, sy[i], sz[i]), Quaternion.identity);
                AddPart(visual.transform, $"Shield_{i}", CreateEllipsoidMesh($"Borer_Plate_{i}", sr[i] * 0.72f, 0.045f, 0.075f, 12, 8), matPlate, new Vector3(0f, sy[i] + sr[i] * 0.78f, sz[i]), Quaternion.identity);
                if (i < 5)
                {
                    AddPart(visual.transform, $"SpirL_{i}", spiracle, matDot, new Vector3(-sr[i] * 0.94f, sy[i] + 0.02f, sz[i]), Quaternion.identity);
                    AddPart(visual.transform, $"SpirR_{i}", spiracle, matDot, new Vector3(sr[i] * 0.94f, sy[i] + 0.02f, sz[i]), Quaternion.identity);
                }
            }

            // 6 Thoracic Burrowing Claw-Legs
            AddArchedInsectLegs(visual.transform, joints, "Borer", matHead, matDot, 3, 0.13f, 0.08f, new[] { 0.30f, 0.16f, 0.02f }, new[] { 24f, 0f, -24f }, 0.12f, 0.14f, 0.020f);

            AttachMotion(root, visual.transform, joints, false, 8f);
            SavePrefab(root, WaxBorerPrefabPath);
        }

        // =========================================================================
        // 10. LÕI Ổ ĐỊCH (Prop_EnemyStrongholdCore) — Dark Chitin & Thorned Brood Spire
        //     (Replaces the blocky rotten log + giant cartoon red sphere!)
        // =========================================================================
        static void BuildEnemyStrongholdCorePrefab()
        {
            var matBark = MakePbrMat("Core_DarkRootBark", new Color(0.16f, 0.11f, 0.08f), 0.08f, 0.32f);
            var matChitin = MakePbrMat("Core_ObsidianThorn", new Color(0.12f, 0.08f, 0.10f), 0.45f, 0.76f);
            var matComb = MakePbrMat("Core_WildDarkComb", new Color(0.32f, 0.20f, 0.12f), 0.12f, 0.45f);
            var matHeart = MakePbrMat("Core_BioCrimsonAmber", new Color(0.95f, 0.22f, 0.12f), 0.10f, 0.88f, new Color(0.92f, 0.18f, 0.08f) * 1.45f);
            var matVein = MakePbrMat("Core_AmberVein", new Color(1.0f, 0.56f, 0.14f), 0.15f, 0.85f, new Color(0.95f, 0.42f, 0.08f) * 1.15f);

            var root = new GameObject("Prop_EnemyStrongholdCore");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            // Gnarled Organic Root Mound Base
            AddPart(visual.transform, "RootMound", CreateRockMesh("Core_BaseMound", 1.15f, 0.52f, 1.10f, 7), matBark, new Vector3(0f, 0.22f, 0f), Quaternion.identity);

            // 6 Spreading Buttress Root Tendrils
            var rootTendril = CreateCurvedHornMesh("Core_RootTendril", 0.18f, 0.03f, 0.95f, -0.18f, true);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f;
                AddPart(visual.transform, $"ButtressRoot_{i}", rootTendril, matBark, new Vector3(0f, 0.28f, 0f), Quaternion.Euler(18f, ang, 0f));
            }

            // Tiered Wild Paper-Wasp / Ant-Brood Comb Spire
            AddPart(visual.transform, "BroodTier_1", CreateRockMesh("Core_Comb1", 0.78f, 0.42f, 0.76f, 13), matComb, new Vector3(0f, 0.55f, 0f), Quaternion.Euler(0f, 25f, 0f));
            AddPart(visual.transform, "BroodTier_2", CreateRockMesh("Core_Comb2", 0.58f, 0.44f, 0.56f, 29), matComb, new Vector3(0f, 0.92f, 0f), Quaternion.Euler(0f, 70f, 0f));

            // 5 Curved Obsidian-Chitin Defensive Thorn Spires Arcing Around the Bio-Heart!
            var spireMesh = CreateCurvedHornMesh("Core_ChitinSpire", 0.14f, 0.015f, 1.35f, 0.24f, true);
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 72f + 18f;
                Vector3 p = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.22f, 0.68f);
                AddPart(visual.transform, $"ThornSpire_{i}", spireMesh, matChitin, p, Quaternion.Euler(-68f, ang + 180f, 0f));
            }

            // Faceted Glowing Crimson-Amber Bio-Heart Crystal Cluster (ZERO cartoon sphere!)
            var crystalTall = CreateCrystalPrismMesh("Core_HeartCrystalTall", 0.22f, 0.68f, 6);
            var crystalSub = CreateCrystalPrismMesh("Core_HeartCrystalSub", 0.13f, 0.44f, 6);
            AddPart(visual.transform, "BioHeartMain", crystalTall, matHeart, new Vector3(0f, 1.18f, 0f), Quaternion.Euler(6f, 15f, 4f));
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f + 35f;
                Vector3 off = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.98f, 0.22f);
                AddPart(visual.transform, $"BioShard_{i}", crystalSub, i % 2 == 0 ? matVein : matHeart, off, Quaternion.Euler(24f, ang, 0f));
            }

            SavePrefab(root, EnemyStrongholdCorePrefabPath);
        }

        // =========================================================================
        // 11. LÕI TỔ HOÀNG GIA (Prop_PlayerHiveCore) — Royal Beeswax Crown & Honey Crystal
        //     (Replaces the flat PrimitiveType.Quad around the Queen Chamber!)
        // =========================================================================
        static void BuildPlayerHiveCorePrefab()
        {
            var matRoyalWax = MakePbrMat("HiveCore_RoyalBeeswax", new Color(0.96f, 0.72f, 0.20f), 0.35f, 0.76f, new Color(0.55f, 0.34f, 0.05f) * 0.45f);
            var matGoldTrim = MakePbrMat("HiveCore_CrownGold", new Color(1.0f, 0.84f, 0.32f), 0.62f, 0.84f, new Color(0.75f, 0.52f, 0.10f) * 0.65f);
            var matHoneyGem = MakePbrMat("HiveCore_HoneyCrystal", new Color(1.0f, 0.78f, 0.16f), 0.12f, 0.92f, new Color(1.0f, 0.72f, 0.14f) * 1.35f);

            var root = new GameObject("Prop_PlayerHiveCore");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            // Ornate 6-Sided Hexagonal Royal Sanctuary Wreath in XY Cutaway Plane!
            var barMesh = CreateCrystalPrismMesh("HiveCore_HexBar", 0.085f, 0.92f, 6);
            var spireMesh = CreateCrystalPrismMesh("HiveCore_CrownSpire", 0.095f, 0.36f, 6);
            var gemMesh = CreateCrystalPrismMesh("HiveCore_GemNode", 0.11f, 0.24f, 6);

            const float R = 0.82f;
            for (int i = 0; i < 6; i++)
            {
                float a0 = (i * 60f + 30f) * Mathf.Deg2Rad;
                float a1 = ((i + 1) * 60f + 30f) * Mathf.Deg2Rad;
                Vector3 v0 = new Vector3(Mathf.Cos(a0) * R, Mathf.Sin(a0) * R, 0f);
                Vector3 v1 = new Vector3(Mathf.Cos(a1) * R, Mathf.Sin(a1) * R, 0f);
                Vector3 mid = (v0 + v1) * 0.5f;
                float edgeAng = Mathf.Atan2(v1.y - v0.y, v1.x - v0.x) * Mathf.Rad2Deg - 90f;

                AddPart(visual.transform, $"HexRim_{i}", barMesh, matRoyalWax, mid, Quaternion.Euler(0f, 0f, edgeAng));
                // Outward royal crown spire + glowing honey crystal at each vertex!
                float vertDeg = i * 60f + 30f - 90f;
                AddPart(visual.transform, $"CrownSpire_{i}", spireMesh, matGoldTrim, v0 * 1.10f, Quaternion.Euler(0f, 0f, vertDeg));
                AddPart(visual.transform, $"HoneyPearl_{i}", gemMesh, matHoneyGem, v0 * 0.96f + new Vector3(0f, 0f, -0.06f), Quaternion.Euler(90f, 0f, vertDeg));
            }

            // Top Royal Queen Tiara Crest
            AddPart(visual.transform, "QueenTopTiara", CreateCrystalPrismMesh("HiveCore_TopTiara", 0.14f, 0.48f, 6), matHoneyGem, new Vector3(0f, R * 1.18f, -0.05f), Quaternion.identity);

            SavePrefab(root, PlayerHiveCorePrefabPath);
        }

        // =========================================================================
        // Shared Multi-Jointed Anatomy Helpers (Legs, Spider Legs, Wings, Jaws, Meshes)
        // =========================================================================
        static void AddArchedInsectLegs(Transform parent, List<Transform> joints, string key, Material upperMat, Material lowerMat,
            int pairs, float xRoot, float yRoot, float[] zOffsets, float[] yaws, float femurLen, float tibiaLen, float radius)
        {
            var femurMesh = CreateCurvedHornMesh(key + "_Femur", radius, radius * 0.72f, femurLen, 0.015f, true);
            var tibiaMesh = CreateCurvedHornMesh(key + "_Tibia", radius * 0.72f, radius * 0.25f, tibiaLen, -0.015f, true);
            for (int r = 0; r < pairs; r++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var pivot = new GameObject($"Leg_{(side < 0 ? "L" : "R")}_{r}").transform;
                    pivot.SetParent(parent, false);
                    pivot.localPosition = new Vector3(side * xRoot, yRoot, zOffsets[r]);
                    pivot.localRotation = Quaternion.Euler(0f, side * yaws[r], 0f);
                    joints.Add(pivot);

                    // Femur angled up and outward
                    AddPart(pivot, "Femur", femurMesh, upperMat, Vector3.zero, Quaternion.Euler(-22f, side * 86f, 0f));
                    // Tibia angled sharply down to plant cleanly on ground!
                    Vector3 knee = new Vector3(side * femurLen * 0.90f, femurLen * 0.34f, 0f);
                    AddPart(pivot, "Tibia", tibiaMesh, lowerMat, knee, Quaternion.Euler(68f, side * 86f, 0f));
                }
            }
        }

        static void AddSpiderEightLegs(Transform parent, List<Transform> joints, string key, Material femurMat, Material tibiaMat,
            float xRoot, float yRoot, float femurLen, float tibiaLen, float radius, bool addKneeSpines, Mesh spineMesh)
        {
            var femurMesh = CreateCurvedHornMesh(key + "_SpFemur", radius, radius * 0.74f, femurLen, 0.02f, true);
            var tibiaMesh = CreateCurvedHornMesh(key + "_SpTibia", radius * 0.72f, radius * 0.20f, tibiaLen, -0.02f, true);
            float[] zOffs = { 0.30f, 0.20f, 0.09f, -0.02f };
            float[] yaws = { 46f, 16f, -18f, -48f };
            for (int r = 0; r < 4; r++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var pivot = new GameObject($"Leg_{(side < 0 ? "L" : "R")}_{r}").transform;
                    pivot.SetParent(parent, false);
                    pivot.localPosition = new Vector3(side * xRoot, yRoot, zOffs[r]);
                    pivot.localRotation = Quaternion.Euler(0f, side * yaws[r], 0f);
                    joints.Add(pivot);

                    AddPart(pivot, "Femur", femurMesh, femurMat, Vector3.zero, Quaternion.Euler(-38f, side * 88f, 0f));
                    Vector3 knee = new Vector3(side * femurLen * 0.78f, femurLen * 0.58f, 0f);
                    AddPart(pivot, "Tibia", tibiaMesh, tibiaMat, knee, Quaternion.Euler(64f, side * 88f, 0f));
                    if (addKneeSpines && spineMesh != null)
                        AddPart(pivot, "KneeSpine", spineMesh, tibiaMat, knee, Quaternion.Euler(-60f, side * 88f, 0f)).transform.localScale = Vector3.one * 0.55f;
                }
            }
        }

        static void AddCurvedMandibles(Transform parent, List<Transform> joints, string key, Material mat, Vector3 pos, float len, float rBase)
        {
            var jawMesh = CreateCurvedHornMesh(key + "_Mandible", rBase, rBase * 0.16f, len, 0.04f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                var jaw = new GameObject($"Jaw_{(side < 0 ? "L" : "R")}").transform;
                jaw.SetParent(parent, false);
                jaw.localPosition = new Vector3(side * pos.x, pos.y, pos.z);
                jaw.localRotation = Quaternion.Euler(12f, side * -18f, side * -85f);
                AddPart(jaw, "Pincer", jawMesh, mat, Vector3.zero, Quaternion.identity);
                joints.Add(jaw);
            }
        }

        static void AddElbowedAntennae(Transform parent, List<Transform> joints, string key, Material mat, Vector3 pos, float scapeLen, float funiculusLen)
        {
            var scape = CreateCurvedHornMesh(key + "_Scape", 0.016f, 0.012f, scapeLen, 0.01f, true);
            var funic = CreateCurvedHornMesh(key + "_Funic", 0.012f, 0.005f, funiculusLen, -0.02f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                var ant = new GameObject($"Antenna_{(side < 0 ? "L" : "R")}").transform;
                ant.SetParent(parent, false);
                ant.localPosition = new Vector3(side * pos.x, pos.y, pos.z);
                ant.localRotation = Quaternion.Euler(-32f, side * 28f, 0f);
                AddPart(ant, "Scape", scape, mat, Vector3.zero, Quaternion.identity);
                AddPart(ant, "Funiculus", funic, mat, new Vector3(0f, 0.01f, scapeLen * 0.94f), Quaternion.Euler(42f, side * 14f, 0f));
                joints.Add(ant);
            }
        }

        static void AddFourWings(Transform parent, List<Transform> joints, string key, Material mat, Vector3 rootOff, float fLen, float fWid, float rLen, float rWid, float sweep)
        {
            var fMesh = CreateWingMesh(key + "_WF", fLen, fWid);
            var rMesh = CreateWingMesh(key + "_WR", rLen, rWid);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var wf = new GameObject($"Wing_Front_{tag}").transform;
                wf.SetParent(parent, false);
                wf.localPosition = new Vector3(side * rootOff.x, rootOff.y, rootOff.z + 0.04f);
                wf.localRotation = Quaternion.Euler(0f, side * (-sweep), side * 12f);
                var wfArt = AddPart(wf, "Mesh", fMesh, mat, Vector3.zero, Quaternion.identity);
                if (side < 0) wfArt.transform.localScale = new Vector3(-1f, 1f, 1f);
                joints.Add(wf);

                var wr = new GameObject($"Wing_Rear_{tag}").transform;
                wr.SetParent(parent, false);
                wr.localPosition = new Vector3(side * rootOff.x * 0.92f, rootOff.y - 0.02f, rootOff.z - 0.08f);
                wr.localRotation = Quaternion.Euler(0f, side * (-sweep - 15f), side * 8f);
                var wrArt = AddPart(wr, "Mesh", rMesh, mat, Vector3.zero, Quaternion.identity);
                if (side < 0) wrArt.transform.localScale = new Vector3(-1f, 1f, 1f);
                joints.Add(wr);
            }
        }

        static void AttachMotion(GameObject root, Transform visual, List<Transform> joints, bool flying, float wingHz)
        {
            var m = root.AddComponent<InsectMotion>();
            m.visual = visual;
            m.joints = joints.ToArray();
            m.flying = flying;
            m.wingHz = wingHz;
            m.mode = flying ? InsectMotion.Mode.Fly : InsectMotion.Mode.Walk;
        }

        static GameObject AddPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static Mesh SaveMesh(Mesh mesh, string key)
        {
            string path = $"{MeshDir}/{key}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh CreateEllipsoidMesh(string key, float rx, float ry, float rz, int segs, int rings)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float sp = Mathf.Sin(phi), cp = Mathf.Cos(phi);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(rx * sp * Mathf.Cos(theta), ry * cp, rz * sp * Mathf.Sin(theta)));
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + stride;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        // Organic egg/teardrop carapace mesh (taperZ > 0 widens rear, taperZ < 0 widens front)
        static Mesh CreateEggMesh(string key, float rx, float ry, float rz, float taperZ)
        {
            const int segs = 16, rings = 12;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float cz = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                float scaleXY = 1f - taperZ * cz;
                for (int s = 0; s <= segs; s++)
                {
                    float theta = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(rx * sp * scaleXY * Mathf.Cos(theta), ry * sp * scaleXY * Mathf.Sin(theta), rz * cz));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + stride;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        // Curved tapered horn/limb/stinger mesh along +Z (forwardDir=true) or -Z (forwardDir=false)
        static Mesh CreateCurvedHornMesh(string key, float rBase, float rTip, float len, float curveY, bool forwardDir)
        {
            const int rings = 7, segs = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float dir = forwardDir ? 1f : -1f;
            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;
                float rad = Mathf.Lerp(rBase, rTip, Mathf.Pow(u, 0.85f));
                float z = dir * u * len;
                float y = curveY * (u * u);
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(rad * Mathf.Cos(a), y + rad * Mathf.Sin(a), z));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + stride;
                    if (forwardDir) { tris.Add(a); tris.Add(b); tris.Add(a + 1); tris.Add(a + 1); tris.Add(b); tris.Add(b + 1); }
                    else { tris.Add(a); tris.Add(a + 1); tris.Add(b); tris.Add(a + 1); tris.Add(b + 1); tris.Add(b); }
                }
            int tipIdx = verts.Count;
            verts.Add(new Vector3(0f, curveY, dir * (len + rTip * 0.5f)));
            int lastRing = rings * stride;
            for (int s = 0; s < segs; s++)
            {
                if (forwardDir) { tris.Add(lastRing + s); tris.Add(tipIdx); tris.Add(lastRing + s + 1); }
                else { tris.Add(lastRing + s); tris.Add(lastRing + s + 1); tris.Add(tipIdx); }
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        static Mesh CreateWingMesh(string key, float lengthX, float chordZ)
        {
            const int steps = 10;
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0f, 0.5f) };
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float x = u * lengthX;
                float halfZ = chordZ * 0.5f * Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);
                verts.Add(new Vector3(x, 0.004f, halfZ * 0.72f)); uvs.Add(new Vector2(u, 1f));
                verts.Add(new Vector3(x, -0.004f, -halfZ * 1.15f)); uvs.Add(new Vector2(u, 0f));
            }
            var tris = new List<int>();
            for (int i = 0; i < steps; i++)
            {
                int l0 = 1 + i * 2, t0 = l0 + 1, l1 = l0 + 2, t1 = l0 + 3;
                tris.Add(l0); tris.Add(l1); tris.Add(t0);
                tris.Add(t0); tris.Add(l1); tris.Add(t1);
                tris.Add(l0); tris.Add(t0); tris.Add(l1);
                tris.Add(t0); tris.Add(t1); tris.Add(l1);
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        static Mesh CreateRockMesh(string key, float rx, float ry, float rz, int seed)
        {
            const int segs = 12, rings = 8;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float sp = Mathf.Sin(phi), cp = Mathf.Cos(phi);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(sp * Mathf.Cos(theta), cp, sp * Mathf.Sin(theta));
                    float n = 0.80f + 0.34f * Mathf.PerlinNoise(dir.x * 2.3f + seed * 1.7f, dir.z * 2.3f + dir.y * 1.9f + seed * 0.9f);
                    verts.Add(new Vector3(dir.x * rx * n, dir.y * ry * n, dir.z * rz * n));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + stride;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        static Mesh CreateCrystalPrismMesh(string key, float radius, float height, int sides)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float half = height * 0.5f;
            float waist = half * 0.52f;
            verts.Add(new Vector3(0f, -half, 0f)); // 0: bottom apex
            verts.Add(new Vector3(0f, half, 0f));  // 1: top apex
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius * 0.86f, -waist, Mathf.Sin(a) * radius * 0.86f));
                verts.Add(new Vector3(Mathf.Cos(a) * radius, waist * 0.35f, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int b0 = 2 + i * 2, t0 = b0 + 1, b1 = 2 + next * 2, t1 = b1 + 1;
                tris.Add(0); tris.Add(b0); tris.Add(b1);
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
                tris.Add(t0); tris.Add(1); tris.Add(t1);
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        static Material MakePbrMat(string name, Color albedo, float metallic, float smoothness, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.color = albedo;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", albedo);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MakeWingMat(string name, Color col)
        {
            string path = $"{MatDir}/{name}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.68f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
