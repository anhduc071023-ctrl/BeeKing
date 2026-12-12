using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeeKing.Editor
{
    /// <summary>
    /// Procedurally builds 100% upright (+Y skyward!), cohesive PBR 3D botanical & terrain prefabs:
    /// Ancient Mother Tree, Lush Forest Hardwood, Orchard Blossom Tree, Mountain Cypress Pine,
    /// Sculpted Mountain Peaks & Cliff Ridges, Mossy Boulder Clusters, Fern Fronds, Lush Grass Tufts,
    /// Cattail River Reeds, Floating Lotus Lily Pads, Creek Pool, Wooden Trellis, and 15 Flower Stages.
    /// </summary>
    public static class BeeKingBespokeEnvBuilder
    {
        public const string OutDir = "Assets/BeeKing/Generated/BespokeEnv";
        const string MeshDir = OutDir + "/Meshes";
        const string MatDir = OutDir + "/Materials";
        const string PrefabDir = OutDir + "/Prefabs";

        public const string MotherTreePath = PrefabDir + "/Env_MotherTree.prefab";
        public const string ForestLushTreePath = PrefabDir + "/Env_ForestTree_Lush.prefab";
        public const string OrchardTreePath = PrefabDir + "/Env_ForestTree_Orchard.prefab";
        public const string CypressPinePath = PrefabDir + "/Env_CypressPine.prefab";
        public const string MountainPeakPath = PrefabDir + "/Env_MountainPeak.prefab";
        public const string CliffRidgePath = PrefabDir + "/Env_CliffRidge.prefab";
        public const string MossBoulderPath = PrefabDir + "/Env_MossBoulderCluster.prefab";
        public const string FernClusterPath = PrefabDir + "/Env_FernCluster.prefab";
        public const string LushGrassPath = PrefabDir + "/Env_LushGrassTuft.prefab";
        public const string RiverReedsPath = PrefabDir + "/Env_RiverReeds.prefab";
        public const string WaterLilyPath = PrefabDir + "/Env_WaterLilyPad.prefab";
        public const string CreekPoolPath = PrefabDir + "/Env_CreekPool.prefab";
        public const string WoodenTrellisPath = PrefabDir + "/Env_WoodenTrellis.prefab";

        public static string GetFlowerStagePath(string stem, int stage) =>
            $"{PrefabDir}/Flower_{stem}_{(stage == 0 ? "Bud" : stage == 1 ? "Bloom" : "Wilt")}.prefab";

        [MenuItem("Flower Kingdom/9E - Build Bespoke 3D Nature & Terrain Prefabs")]
        public static void BuildAllEnvironmentPrefabs()
        {
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);

            BuildMotherTreePrefab();
            BuildForestLushTreePrefab();
            BuildOrchardTreePrefab();
            BuildCypressPinePrefab();
            BuildMountainPeakPrefab();
            BuildCliffRidgePrefab();
            BuildMossBoulderClusterPrefab();
            BuildFernClusterPrefab();
            BuildLushGrassTuftPrefab();
            BuildRiverReedsPrefab();
            BuildWaterLilyPadPrefab();
            BuildCreekPoolPrefab();
            BuildWoodenTrellisPrefab();

            BuildFlowerSet("Wildflower", new Color(0.98f, 0.76f, 0.18f), new Color(0.72f, 0.36f, 0.92f), 7);
            BuildFlowerSet("Pumpkin", new Color(1.0f, 0.58f, 0.10f), new Color(0.98f, 0.78f, 0.16f), 5);
            BuildFlowerSet("Longan", new Color(0.96f, 0.90f, 0.58f), new Color(0.92f, 0.78f, 0.32f), 6);
            BuildFlowerSet("Pomelo", new Color(0.98f, 0.98f, 0.92f), new Color(0.96f, 0.84f, 0.30f), 5);
            BuildFlowerSet("Lychee", new Color(0.96f, 0.48f, 0.54f), new Color(0.98f, 0.82f, 0.48f), 6);

            AssetDatabase.SaveAssets();
            Debug.Log("Built all upright PBR 3D botanical, mountain, river, and flower prefabs.");
        }

        // =========================================================================
        // 1. CÂY NHÃN MẸ CỔ THỤ (Env_MotherTree) — Upright +Y Ancient Sanctuary Tree
        // =========================================================================
        static void BuildMotherTreePrefab()
        {
            var matBark = MakePbrMat("Env_AncientBark", new Color(0.28f, 0.18f, 0.11f), 0.04f, 0.28f);
            var matDarkLeaf = MakePbrMat("Env_CanopyDeep", new Color(0.14f, 0.36f, 0.16f), 0.02f, 0.36f);
            var matMidLeaf = MakePbrMat("Env_CanopyLush", new Color(0.22f, 0.49f, 0.20f), 0.02f, 0.40f);
            var matSunLeaf = MakePbrMat("Env_CanopySunlit", new Color(0.35f, 0.62f, 0.24f), 0.03f, 0.44f);
            var matHoneyGlow = MakePbrMat("Env_HiveHollowGlow", new Color(1.0f, 0.74f, 0.18f), 0.15f, 0.85f, new Color(0.95f, 0.62f, 0.12f) * 1.25f);
            var matWaxComb = MakePbrMat("Env_GoldenComb", new Color(0.92f, 0.66f, 0.18f), 0.20f, 0.68f);

            var root = new GameObject("Env_MotherTree");
            // Upright Fluted Trunk (strictly +Y from y=0 to y=2.25!)
            AddPart(root.transform, "MainTrunk", CreateUprightTrunkMesh("Env_MotherTrunk", 0.48f, 0.28f, 2.25f, 0.08f, 11), matBark, Vector3.zero, Quaternion.identity);

            // 5 Flaring Buttress Roots gripping the earth at y=0
            var rootMesh = CreateUprightTrunkMesh("Env_MotherRoot", 0.20f, 0.05f, 0.95f, 0.05f, 21);
            for (int i = 0; i < 5; i++)
            {
                float yaw = i * 72f + 15f;
                AddPart(root.transform, $"ButtressRoot_{i}", rootMesh, matBark, new Vector3(0f, 0.45f, 0f), Quaternion.Euler(122f, yaw, 0f));
            }

            // Warm Glowing Hive Entrance Hollow on Trunk Front
            AddPart(root.transform, "HollowRim", CreateFoliageCloudMesh("Env_HollowRim", 0.24f, 0.30f, 0.12f, 3), matBark, new Vector3(0f, 0.92f, 0.34f), Quaternion.identity);
            AddPart(root.transform, "HollowGoldenGlow", CreateFoliageCloudMesh("Env_HollowCore", 0.16f, 0.22f, 0.09f, 5), matHoneyGlow, new Vector3(0f, 0.92f, 0.38f), Quaternion.identity);

            // 4 Spreading Upper Boughs + Hanging Golden Honeycombs
            var boughMesh = CreateUprightTrunkMesh("Env_MotherBough", 0.18f, 0.07f, 1.35f, 0.06f, 31);
            var combMesh = CreateFoliageCloudMesh("Env_HangingComb", 0.18f, 0.26f, 0.18f, 9);
            float[] boughYaws = { 25f, 115f, 205f, 295f };
            for (int i = 0; i < 4; i++)
            {
                AddPart(root.transform, $"Bough_{i}", boughMesh, matBark, new Vector3(0f, 1.75f, 0f), Quaternion.Euler(46f, boughYaws[i], 0f));
            }
            AddPart(root.transform, "HangingComb_1", combMesh, matWaxComb, new Vector3(0.58f, 1.68f, 0.32f), Quaternion.identity);
            AddPart(root.transform, "HangingComb_2", combMesh, matWaxComb, new Vector3(-0.52f, 1.74f, -0.28f), Quaternion.identity);

            // Multi-Layered Lush Sunlit Canopy Domes (9 organic leaf clusters!)
            var domeBig = CreateFoliageCloudMesh("Env_CanopyBig", 1.18f, 0.68f, 1.14f, 41);
            var domeMed = CreateFoliageCloudMesh("Env_CanopyMed", 0.82f, 0.54f, 0.80f, 53);
            var domeTop = CreateFoliageCloudMesh("Env_CanopyTop", 0.92f, 0.58f, 0.90f, 67);

            AddPart(root.transform, "CanopyCore", domeBig, matMidLeaf, new Vector3(0f, 2.55f, 0f), Quaternion.identity);
            AddPart(root.transform, "CanopyCrown", domeTop, matSunLeaf, new Vector3(0.05f, 3.05f, -0.04f), Quaternion.Euler(0f, 40f, 0f));
            Vector3[] subDomes =
            {
                new Vector3(-0.82f, 2.28f, 0.35f), new Vector3(0.84f, 2.32f, 0.28f),
                new Vector3(-0.48f, 2.35f, -0.76f), new Vector3(0.56f, 2.26f, -0.72f),
                new Vector3(0.02f, 2.42f, 0.82f), new Vector3(-0.55f, 2.78f, 0.22f), new Vector3(0.58f, 2.80f, -0.18f)
            };
            for (int i = 0; i < subDomes.Length; i++)
            {
                Material lm = (i >= 5) ? matSunLeaf : (i % 2 == 0 ? matDarkLeaf : matMidLeaf);
                AddPart(root.transform, $"CanopyCluster_{i}", domeMed, lm, subDomes[i], Quaternion.Euler(0f, i * 51f, 0f));
            }

            SavePrefab(root, MotherTreePath);
        }

        // =========================================================================
        // 2. CÂY RỪNG TÁN RỘNG THẲNG ĐỨNG (Env_ForestTree_Lush) — 100% Upright +Y
        // =========================================================================
        static void BuildForestLushTreePrefab()
        {
            var matBark = MakePbrMat("Env_HardwoodBark", new Color(0.25f, 0.17f, 0.11f), 0.03f, 0.26f);
            var matDeep = MakePbrMat("Env_ForestDeepGreen", new Color(0.12f, 0.33f, 0.15f), 0.02f, 0.34f);
            var matMid = MakePbrMat("Env_ForestJadeGreen", new Color(0.19f, 0.45f, 0.19f), 0.02f, 0.38f);
            var matBright = MakePbrMat("Env_ForestSunLeaf", new Color(0.31f, 0.58f, 0.22f), 0.03f, 0.42f);

            var root = new GameObject("Env_ForestTree_Lush");
            AddPart(root.transform, "Trunk", CreateUprightTrunkMesh("Env_LushTrunk", 0.30f, 0.16f, 2.10f, 0.07f, 17), matBark, Vector3.zero, Quaternion.identity);
            var branchMesh = CreateUprightTrunkMesh("Env_LushBranch", 0.12f, 0.05f, 1.05f, 0.04f, 23);
            for (int i = 0; i < 3; i++)
                AddPart(root.transform, $"Branch_{i}", branchMesh, matBark, new Vector3(0f, 1.55f, 0f), Quaternion.Euler(42f, i * 120f + 20f, 0f));

            var cMain = CreateFoliageCloudMesh("Env_LushCloudMain", 0.95f, 0.62f, 0.92f, 71);
            var cSub = CreateFoliageCloudMesh("Env_LushCloudSub", 0.68f, 0.48f, 0.66f, 83);
            AddPart(root.transform, "CrownMain", cMain, matMid, new Vector3(0f, 2.35f, 0f), Quaternion.identity);
            AddPart(root.transform, "CrownTop", cSub, matBright, new Vector3(0.06f, 2.82f, 0.04f), Quaternion.Euler(0f, 35f, 0f));
            AddPart(root.transform, "CrownL", cSub, matDeep, new Vector3(-0.62f, 2.08f, 0.24f), Quaternion.Euler(0f, 90f, 0f));
            AddPart(root.transform, "CrownR", cSub, matMid, new Vector3(0.60f, 2.12f, 0.18f), Quaternion.Euler(0f, 160f, 0f));
            AddPart(root.transform, "CrownB", cSub, matDeep, new Vector3(-0.08f, 2.05f, -0.58f), Quaternion.Euler(0f, 230f, 0f));
            AddPart(root.transform, "CrownSun", cSub, matBright, new Vector3(0.28f, 2.58f, 0.34f), Quaternion.Euler(0f, 305f, 0f));

            // Base moss cushion so trunk blends naturally into grass
            AddPart(root.transform, "RootMoss", CreateFoliageCloudMesh("Env_RootMossPad", 0.52f, 0.14f, 0.50f, 91), matMid, new Vector3(0f, 0.06f, 0f), Quaternion.identity);
            SavePrefab(root, ForestLushTreePath);
        }

        // =========================================================================
        // 3. CÂY VƯỜN HOA TRÁI THẲNG ĐỨNG (Env_ForestTree_Orchard) — Blooming Canopy
        // =========================================================================
        static void BuildOrchardTreePrefab()
        {
            var matBark = MakePbrMat("Env_OrchardBark", new Color(0.30f, 0.20f, 0.13f), 0.03f, 0.28f);
            var matLeaf = MakePbrMat("Env_OrchardLeaf", new Color(0.23f, 0.50f, 0.21f), 0.02f, 0.40f);
            var matSun = MakePbrMat("Env_OrchardSunLeaf", new Color(0.36f, 0.63f, 0.25f), 0.03f, 0.44f);
            var matBlossom = MakePbrMat("Env_OrchardBlossom", new Color(0.98f, 0.86f, 0.46f), 0.04f, 0.55f, new Color(0.45f, 0.35f, 0.08f) * 0.30f);

            var root = new GameObject("Env_ForestTree_Orchard");
            AddPart(root.transform, "Trunk", CreateUprightTrunkMesh("Env_OrchardTrunk", 0.26f, 0.14f, 1.90f, 0.06f, 37), matBark, Vector3.zero, Quaternion.identity);
            var bMesh = CreateUprightTrunkMesh("Env_OrchardBranch", 0.10f, 0.04f, 0.95f, 0.03f, 43);
            for (int i = 0; i < 3; i++)
                AddPart(root.transform, $"Bough_{i}", bMesh, matBark, new Vector3(0f, 1.42f, 0f), Quaternion.Euler(45f, i * 120f + 50f, 0f));

            var mainCloud = CreateFoliageCloudMesh("Env_OrchardMain", 0.90f, 0.56f, 0.88f, 97);
            var subCloud = CreateFoliageCloudMesh("Env_OrchardSub", 0.62f, 0.44f, 0.62f, 103);
            var bloomCluster = CreateFoliageCloudMesh("Env_OrchardBloom", 0.20f, 0.16f, 0.20f, 109);

            AddPart(root.transform, "CanopyCenter", mainCloud, matLeaf, new Vector3(0f, 2.12f, 0f), Quaternion.identity);
            AddPart(root.transform, "CanopyCrown", subCloud, matSun, new Vector3(0f, 2.55f, 0f), Quaternion.Euler(0f, 45f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 25f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.56f, 1.96f + (i % 2) * 0.12f, Mathf.Sin(a) * 0.56f);
                AddPart(root.transform, $"CanopySide_{i}", subCloud, i % 2 == 0 ? matLeaf : matSun, p, Quaternion.Euler(0f, i * 75f, 0f));
                AddPart(root.transform, $"Blossom_{i}", bloomCluster, matBlossom, p + new Vector3(0f, 0.30f, 0f), Quaternion.identity);
            }
            AddPart(root.transform, "BlossomTop", bloomCluster, matBlossom, new Vector3(0.12f, 2.86f, 0.10f), Quaternion.identity);
            SavePrefab(root, OrchardTreePath);
        }

        // =========================================================================
        // 4. CÂY TÙNG BÁCH NÚI THẲNG ĐỨNG (Env_CypressPine) — Tiered Conifer Spire
        // =========================================================================
        static void BuildCypressPinePrefab()
        {
            var matBark = MakePbrMat("Env_PineBark", new Color(0.24f, 0.15f, 0.10f), 0.03f, 0.25f);
            var matPineDark = MakePbrMat("Env_PineDeep", new Color(0.10f, 0.29f, 0.16f), 0.02f, 0.34f);
            var matPineLight = MakePbrMat("Env_PineTip", new Color(0.18f, 0.42f, 0.21f), 0.03f, 0.38f);

            var root = new GameObject("Env_CypressPine");
            AddPart(root.transform, "Trunk", CreateUprightTrunkMesh("Env_PineTrunk", 0.22f, 0.07f, 2.60f, 0.03f, 59), matBark, Vector3.zero, Quaternion.identity);

            float[] tierY = { 0.85f, 1.45f, 2.02f, 2.52f };
            float[] tierR = { 0.92f, 0.76f, 0.58f, 0.38f };
            float[] tierH = { 0.95f, 0.88f, 0.80f, 0.72f };
            for (int i = 0; i < 4; i++)
            {
                var cone = CreateScallopedPineConeMesh($"Env_PineTier_{i}", tierR[i], tierH[i], 10);
                AddPart(root.transform, $"PineTier_{i}", cone, i >= 2 ? matPineLight : matPineDark, new Vector3(0f, tierY[i], 0f), Quaternion.Euler(0f, i * 24f, 0f));
            }
            SavePrefab(root, CypressPinePath);
        }

        // =========================================================================
        // 5 & 6. NÚI ĐÁ & VÁCH ĐÁ THUNG LŨNG (Env_MountainPeak & Env_CliffRidge)
        // =========================================================================
        static void BuildMountainPeakPrefab()
        {
            var matSlate = MakePbrMat("Env_MountainSlate", new Color(0.27f, 0.30f, 0.29f), 0.06f, 0.24f);
            var matWarmRock = MakePbrMat("Env_MountainGranite", new Color(0.35f, 0.34f, 0.30f), 0.05f, 0.22f);
            var matMossSlope = MakePbrMat("Env_MountainMoss", new Color(0.18f, 0.36f, 0.18f), 0.02f, 0.30f);

            var root = new GameObject("Env_MountainPeak");
            AddPart(root.transform, "MainPeak", CreateMountainSpireMesh("Env_MtnMain", 2.10f, 2.85f, 1.95f, 13), matSlate, Vector3.zero, Quaternion.identity);
            AddPart(root.transform, "ShoulderPeakL", CreateMountainSpireMesh("Env_MtnSubL", 1.35f, 1.85f, 1.30f, 29), matWarmRock, new Vector3(-1.25f, 0f, 0.28f), Quaternion.Euler(0f, 38f, 0f));
            AddPart(root.transform, "ShoulderPeakR", CreateMountainSpireMesh("Env_MtnSubR", 1.25f, 1.65f, 1.20f, 47), matSlate, new Vector3(1.18f, 0f, -0.22f), Quaternion.Euler(0f, -45f, 0f));
            AddPart(root.transform, "MossyFoothill", CreateFoliageCloudMesh("Env_MtnFoothill", 2.25f, 0.55f, 1.85f, 61), matMossSlope, new Vector3(0f, 0.22f, 0.15f), Quaternion.identity);
            SavePrefab(root, MountainPeakPath);
        }

        static void BuildCliffRidgePrefab()
        {
            var matRock = MakePbrMat("Env_MountainSlate", new Color(0.27f, 0.30f, 0.29f), 0.06f, 0.24f);
            var matMoss = MakePbrMat("Env_MountainMoss", new Color(0.18f, 0.36f, 0.18f), 0.02f, 0.30f);

            var root = new GameObject("Env_CliffRidge");
            AddPart(root.transform, "RidgeCenter", CreateMountainSpireMesh("Env_CliffC", 2.40f, 1.75f, 1.35f, 73), matRock, Vector3.zero, Quaternion.identity);
            AddPart(root.transform, "RidgeSideA", CreateMountainSpireMesh("Env_CliffA", 1.65f, 1.35f, 1.15f, 89), matRock, new Vector3(-1.55f, 0f, 0.18f), Quaternion.Euler(0f, 22f, 0f));
            AddPart(root.transform, "RidgeSideB", CreateMountainSpireMesh("Env_CliffB", 1.55f, 1.25f, 1.10f, 101), matRock, new Vector3(1.50f, 0f, -0.15f), Quaternion.Euler(0f, -28f, 0f));
            AddPart(root.transform, "MossCap", CreateFoliageCloudMesh("Env_CliffMoss", 2.30f, 0.38f, 1.10f, 113), matMoss, new Vector3(0f, 0.28f, 0.12f), Quaternion.identity);
            SavePrefab(root, CliffRidgePath);
        }

        // =========================================================================
        // 7. CỤM ĐÁ RÊU PHONG (Env_MossBoulderCluster)
        // =========================================================================
        static void BuildMossBoulderClusterPrefab()
        {
            var matStone = MakePbrMat("Env_RiverStone", new Color(0.34f, 0.33f, 0.30f), 0.06f, 0.32f);
            var matMoss = MakePbrMat("Env_LushMoss", new Color(0.20f, 0.44f, 0.18f), 0.02f, 0.38f);

            var root = new GameObject("Env_MossBoulderCluster");
            AddPart(root.transform, "MainBoulder", CreateFoliageCloudMesh("Env_BoulderMain", 0.58f, 0.42f, 0.52f, 127), matStone, new Vector3(0f, 0.18f, 0f), Quaternion.Euler(0f, 15f, 0f));
            AddPart(root.transform, "MossBlanket", CreateFoliageCloudMesh("Env_BoulderMoss", 0.46f, 0.16f, 0.42f, 131), matMoss, new Vector3(0.02f, 0.42f, 0.02f), Quaternion.identity);
            AddPart(root.transform, "SideStoneA", CreateFoliageCloudMesh("Env_BoulderSubA", 0.34f, 0.26f, 0.32f, 137), matStone, new Vector3(0.48f, 0.11f, -0.22f), Quaternion.Euler(0f, 55f, 0f));
            AddPart(root.transform, "SideStoneB", CreateFoliageCloudMesh("Env_BoulderSubB", 0.26f, 0.20f, 0.25f, 149), matStone, new Vector3(-0.42f, 0.09f, 0.24f), Quaternion.Euler(0f, -40f, 0f));
            SavePrefab(root, MossBoulderPath);
        }

        // =========================================================================
        // 8, 9, 10, 11. DƯƠNG XỈ, BỤI CỎ XANH, LAU SẬY BỜ SÔNG & HOA SÚNG NƯỚC
        // =========================================================================
        static void BuildFernClusterPrefab()
        {
            var matFern = MakeDoubleSidedLeafMat("Env_FernLeaf", new Color(0.18f, 0.52f, 0.20f));
            var matFernBright = MakeDoubleSidedLeafMat("Env_FernYoung", new Color(0.30f, 0.64f, 0.24f));

            var root = new GameObject("Env_FernCluster");
            var frond = CreateArchedLeafBladeMesh("Env_FernFrond", 0.20f, 0.85f, -0.22f);
            for (int i = 0; i < 9; i++)
            {
                float yaw = i * 40f + (i % 2) * 12f;
                float tilt = (i < 3) ? 26f : 48f;
                AddPart(root.transform, $"Frond_{i}", frond, i < 3 ? matFernBright : matFern, new Vector3(0f, 0.05f, 0f), Quaternion.Euler(tilt, yaw, 0f));
            }
            SavePrefab(root, FernClusterPath);
        }

        static void BuildLushGrassTuftPrefab()
        {
            var matGrassA = MakeDoubleSidedLeafMat("Env_GrassEmerald", new Color(0.22f, 0.56f, 0.20f));
            var matGrassB = MakeDoubleSidedLeafMat("Env_GrassSunlit", new Color(0.36f, 0.68f, 0.24f));

            var root = new GameObject("Env_LushGrassTuft");
            var blade = CreateArchedLeafBladeMesh("Env_GrassBlade", 0.085f, 0.58f, -0.10f);
            for (int i = 0; i < 10; i++)
            {
                float yaw = i * 36f + 9f;
                float r = (i % 3) * 0.08f;
                Vector3 pos = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad) * r, 0f, Mathf.Sin(yaw * Mathf.Deg2Rad) * r);
                AddPart(root.transform, $"Blade_{i}", blade, i % 2 == 0 ? matGrassA : matGrassB, pos, Quaternion.Euler(14f + (i % 3) * 10f, yaw, 0f));
            }
            SavePrefab(root, LushGrassPath);
        }

        static void BuildRiverReedsPrefab()
        {
            var matStem = MakeDoubleSidedLeafMat("Env_ReedBlade", new Color(0.24f, 0.48f, 0.20f));
            var matCattail = MakePbrMat("Env_CattailHead", new Color(0.36f, 0.20f, 0.10f), 0.02f, 0.25f);

            var root = new GameObject("Env_RiverReeds");
            var blade = CreateArchedLeafBladeMesh("Env_ReedLeaf", 0.065f, 0.95f, -0.06f);
            var stalk = CreateUprightTrunkMesh("Env_ReedStalk", 0.022f, 0.014f, 1.15f, 0.01f, 5);
            var head = CreateFoliageCloudMesh("Env_CattailCyl", 0.045f, 0.16f, 0.045f, 7);

            for (int i = 0; i < 7; i++)
            {
                float yaw = i * 51f;
                Vector3 off = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad) * 0.12f, 0f, Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.12f);
                AddPart(root.transform, $"ReedLeaf_{i}", blade, matStem, off, Quaternion.Euler(10f + (i % 2) * 8f, yaw, 0f));
            }
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = new Vector3((k - 1) * 0.11f, 0f, (k % 2 - 0.5f) * 0.08f);
                AddPart(root.transform, $"Stalk_{k}", stalk, matStem, p, Quaternion.Euler(k * 3f - 3f, k * 45f, 0f));
                AddPart(root.transform, $"Cattail_{k}", head, matCattail, p + new Vector3(0f, 0.98f, 0f), Quaternion.identity);
            }
            SavePrefab(root, RiverReedsPath);
        }

        static void BuildWaterLilyPadPrefab()
        {
            var matPad = MakePbrMat("Env_LilyPadGreen", new Color(0.18f, 0.48f, 0.22f), 0.04f, 0.62f);
            var matLotus = MakePbrMat("Env_LotusPink", new Color(0.98f, 0.62f, 0.74f), 0.05f, 0.58f, new Color(0.45f, 0.18f, 0.28f) * 0.25f);
            var matGold = MakePbrMat("Env_LotusStamen", new Color(1.0f, 0.84f, 0.22f), 0.10f, 0.70f);

            var root = new GameObject("Env_WaterLilyPad");
            var padMesh = CreateFoliageCloudMesh("Env_LilyDisc", 0.42f, 0.025f, 0.42f, 19);
            AddPart(root.transform, "PadMain", padMesh, matPad, new Vector3(0f, 0.02f, 0f), Quaternion.identity);
            AddPart(root.transform, "PadSmall", padMesh, matPad, new Vector3(0.48f, 0.02f, 0.28f), Quaternion.Euler(0f, 65f, 0f)).transform.localScale = Vector3.one * 0.68f;

            var petal = CreateArchedLeafBladeMesh("Env_LotusPetal", 0.085f, 0.20f, 0.04f);
            for (int i = 0; i < 6; i++)
                AddPart(root.transform, $"LotusPetal_{i}", petal, matLotus, new Vector3(0f, 0.04f, 0f), Quaternion.Euler(48f, i * 60f, 0f));
            AddPart(root.transform, "LotusCenter", CreateFoliageCloudMesh("Env_LotusCore", 0.065f, 0.055f, 0.065f, 3), matGold, new Vector3(0f, 0.07f, 0f), Quaternion.identity);
            SavePrefab(root, WaterLilyPath);
        }

        static void BuildCreekPoolPrefab()
        {
            var matWater = MakeWaterMat("Env_ShimmerWater", new Color(0.14f, 0.58f, 0.64f, 0.88f));
            var matStone = MakePbrMat("Env_RiverStone", new Color(0.34f, 0.33f, 0.30f), 0.06f, 0.32f);

            var root = new GameObject("Env_CreekPool");
            AddPart(root.transform, "PoolSurface", CreateFoliageCloudMesh("Env_PoolDisc", 1.35f, 0.03f, 1.05f, 2), matWater, new Vector3(0f, 0.03f, 0f), Quaternion.identity);
            var pebble = CreateFoliageCloudMesh("Env_RimPebble", 0.24f, 0.12f, 0.20f, 41);
            for (int i = 0; i < 10; i++)
            {
                float a = (i / 10f) * Mathf.PI * 2f;
                AddPart(root.transform, $"RimStone_{i}", pebble, matStone, new Vector3(Mathf.Cos(a) * 1.28f, 0.05f, Mathf.Sin(a) * 0.98f), Quaternion.Euler(0f, i * 37f, 0f));
            }
            SavePrefab(root, CreekPoolPath);
        }

        static void BuildWoodenTrellisPrefab()
        {
            var matWood = MakePbrMat("Env_BambooWood", new Color(0.46f, 0.32f, 0.16f), 0.04f, 0.35f);
            var matVine = MakeDoubleSidedLeafMat("Env_VineLeaf", new Color(0.22f, 0.54f, 0.19f));

            var root = new GameObject("Env_WoodenTrellis");
            var post = CreateUprightTrunkMesh("Env_TrellisPost", 0.055f, 0.045f, 1.35f, 0.01f, 3);
            var bar = CreateUprightTrunkMesh("Env_TrellisBar", 0.038f, 0.038f, 1.75f, 0.005f, 5);

            AddPart(root.transform, "Post_FL", post, matWood, new Vector3(-0.72f, 0f, 0.42f), Quaternion.identity);
            AddPart(root.transform, "Post_FR", post, matWood, new Vector3(0.72f, 0f, 0.42f), Quaternion.identity);
            AddPart(root.transform, "Post_BL", post, matWood, new Vector3(-0.72f, 0f, -0.42f), Quaternion.identity);
            AddPart(root.transform, "Post_BR", post, matWood, new Vector3(0.72f, 0f, -0.42f), Quaternion.identity);

            for (int i = 0; i < 3; i++)
                AddPart(root.transform, $"BeamX_{i}", bar, matWood, new Vector3(-0.86f, 1.30f, -0.38f + i * 0.38f), Quaternion.Euler(0f, 0f, -90f));

            var vineCloud = CreateFoliageCloudMesh("Env_VinePad", 0.52f, 0.18f, 0.46f, 77);
            AddPart(root.transform, "VineCanopyL", vineCloud, matVine, new Vector3(-0.35f, 1.38f, 0f), Quaternion.identity);
            AddPart(root.transform, "VineCanopyR", vineCloud, matVine, new Vector3(0.38f, 1.36f, 0.06f), Quaternion.Euler(0f, 45f, 0f));
            SavePrefab(root, WoodenTrellisPath);
        }

        // =========================================================================
        // 12. 15 BÃI HOA 3D ĐA TẦNG (Bud / Bloom / Wilt for all 5 Flower Species!)
        // =========================================================================
        static void BuildFlowerSet(string stem, Color petalMain, Color petalAlt, int petalCount)
        {
            var matLeaf = MakeDoubleSidedLeafMat($"Flw_{stem}_Leaf", new Color(0.20f, 0.52f, 0.19f));
            var matWiltLeaf = MakeDoubleSidedLeafMat($"Flw_{stem}_WiltLeaf", new Color(0.38f, 0.36f, 0.18f));
            var matPetalA = MakeDoubleSidedLeafMat($"Flw_{stem}_PetalA", petalMain);
            var matPetalB = MakeDoubleSidedLeafMat($"Flw_{stem}_PetalB", petalAlt);
            var matBud = MakePbrMat($"Flw_{stem}_Bud", Color.Lerp(petalMain, new Color(0.35f, 0.58f, 0.22f), 0.45f), 0.04f, 0.50f);
            var matWilt = MakePbrMat($"Flw_{stem}_Wilt", Color.Lerp(petalMain, new Color(0.35f, 0.26f, 0.16f), 0.65f), 0.02f, 0.25f);
            var matCenter = MakePbrMat($"Flw_{stem}_Stamen", new Color(1.0f, 0.84f, 0.18f), 0.08f, 0.72f, new Color(0.75f, 0.55f, 0.08f) * 0.45f);

            var leafBlade = CreateArchedLeafBladeMesh($"Flw_{stem}_BasalLeaf", 0.16f, 0.58f, -0.14f);
            var stalkMesh = CreateUprightTrunkMesh($"Flw_{stem}_Stalk", 0.028f, 0.018f, 0.68f, 0.015f, 9);
            var petalMesh = CreateArchedLeafBladeMesh($"Flw_{stem}_PetalMesh", 0.12f, 0.26f, -0.04f);
            var budBulb = CreateFoliageCloudMesh($"Flw_{stem}_BudBulb", 0.11f, 0.16f, 0.11f, 15);
            var stamenCore = CreateFoliageCloudMesh($"Flw_{stem}_Core", 0.085f, 0.065f, 0.085f, 5);

            Vector3[] clusterOffsets =
            {
                new Vector3(0f, 0f, 0f), new Vector3(-0.56f, 0f, 0.34f), new Vector3(0.58f, 0f, 0.28f),
                new Vector3(-0.38f, 0f, -0.52f), new Vector3(0.46f, 0f, -0.46f)
            };

            for (int stage = 0; stage < 3; stage++)
            {
                var root = new GameObject($"Flower_{stem}_{stage}");
                bool isWilt = stage == 2;
                Material curLeaf = isWilt ? matWiltLeaf : matLeaf;

                for (int c = 0; c < clusterOffsets.Length; c++)
                {
                    Vector3 basePos = clusterOffsets[c];
                    for (int l = 0; l < 5; l++)
                        AddPart(root.transform, $"Leaf_{c}_{l}", leafBlade, curLeaf, basePos + Vector3.up * 0.03f, Quaternion.Euler(isWilt ? 68f : 46f, l * 72f + c * 23f, 0f));

                    float hScale = c == 0 ? 1.12f : 0.90f + (c % 2) * 0.10f;
                    var stalk = AddPart(root.transform, $"Stalk_{c}", stalkMesh, curLeaf, basePos, Quaternion.Euler(isWilt ? 18f : 4f, c * 65f, 0f));
                    stalk.transform.localScale = new Vector3(1f, hScale, 1f);

                    Vector3 topPos = basePos + new Vector3(0f, 0.66f * hScale, 0f);
                    if (stage == 0) // Bud
                    {
                        AddPart(root.transform, $"Bud_{c}", budBulb, matBud, topPos, Quaternion.identity);
                    }
                    else if (stage == 1) // Lush Full Bloom!
                    {
                        Material pMat = c % 2 == 0 ? matPetalA : matPetalB;
                        for (int p = 0; p < petalCount; p++)
                        {
                            float pyaw = p * (360f / petalCount) + c * 15f;
                            AddPart(root.transform, $"Petal_{c}_{p}", petalMesh, pMat, topPos, Quaternion.Euler(62f, pyaw, 0f));
                        }
                        AddPart(root.transform, $"Stamen_{c}", stamenCore, matCenter, topPos + Vector3.up * 0.04f, Quaternion.identity);
                    }
                    else // Wilt
                    {
                        AddPart(root.transform, $"WiltedHead_{c}", budBulb, matWilt, topPos + new Vector3(0.06f, -0.06f, 0f), Quaternion.Euler(55f, c * 40f, 0f));
                    }
                }
                SavePrefab(root, GetFlowerStagePath(stem, stage));
            }
        }

        // =========================================================================
        // Procedural Upright Botanical & Terrain Mesh Generators (+Y strictly up!)
        // =========================================================================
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

        // Upright vertical tree trunk from y=0 straight up to y=height along +Y!
        static Mesh CreateUprightTrunkMesh(string key, float rBase, float rTop, float height, float bendSway, int seed)
        {
            const int rings = 8, segs = 12;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = v * height;
                float flare = v < 0.22f ? (1f - v / 0.22f) * 0.28f : 0f;
                float rad = Mathf.Lerp(rBase, rTop, Mathf.Pow(v, 0.78f)) * (1f + flare);
                float swayX = Mathf.Sin(v * Mathf.PI * 1.15f + seed) * bendSway * v;
                float swayZ = Mathf.Cos(v * Mathf.PI * 0.95f + seed * 0.7f) * bendSway * v;
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    float flute = 1f + 0.08f * Mathf.Sin(a * 5f + v * 2.5f);
                    verts.Add(new Vector3(swayX + Mathf.Cos(a) * rad * flute, y, swayZ + Mathf.Sin(a) * rad * flute));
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
            int cap = verts.Count;
            verts.Add(new Vector3(0f, height, 0f)); uvs.Add(new Vector2(0.5f, 1f));
            int topStart = rings * stride;
            for (int s = 0; s < segs; s++) { tris.Add(topStart + s); tris.Add(cap); tris.Add(topStart + s + 1); }

            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        static Mesh CreateFoliageCloudMesh(string key, float rx, float ry, float rz, int seed)
        {
            const int segs = 14, rings = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float sp = Mathf.Sin(phi), cp = Mathf.Cos(phi);
                for (int s = 0; s <= segs; s++)
                {
                    float theta = (s / (float)segs) * Mathf.PI * 2f;
                    Vector3 d = new Vector3(sp * Mathf.Cos(theta), cp, sp * Mathf.Sin(theta));
                    float n = 0.84f + 0.28f * Mathf.PerlinNoise(d.x * 2.2f + seed * 1.3f, d.z * 2.2f + d.y * 1.8f + seed * 0.7f);
                    verts.Add(new Vector3(d.x * rx * n, d.y * ry * n, d.z * rz * n));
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

        static Mesh CreateScallopedPineConeMesh(string key, float rBot, float height, int lobes)
        {
            const int rings = 6;
            int segs = lobes * 3;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = v * height;
                float baseR = Mathf.Lerp(rBot, 0.02f, Mathf.Pow(v, 0.88f));
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float scallop = 1f + (1f - v) * 0.16f * Mathf.Cos(a * lobes);
                    float droop = (1f - v) * -0.08f * Mathf.Max(0f, Mathf.Cos(a * lobes));
                    verts.Add(new Vector3(Mathf.Cos(a) * baseR * scallop, y + droop, Mathf.Sin(a) * baseR * scallop));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + stride;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                    // Underside cap for rich shadow silhouette
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        static Mesh CreateMountainSpireMesh(string key, float rx, float height, float rz, int seed)
        {
            const int rings = 7, segs = 12;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = v * height;
                float profile = Mathf.Lerp(1.0f, 0.06f, Mathf.Pow(v, 0.82f));
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float ridge = 0.76f + 0.42f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.8f + seed, v * 2.4f + Mathf.Sin(a) * 1.8f + seed * 0.6f);
                    verts.Add(new Vector3(Mathf.Cos(a) * rx * profile * ridge, y, Mathf.Sin(a) * rz * profile * ridge));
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
            int apex = verts.Count;
            verts.Add(new Vector3(0f, height * 1.02f, 0f));
            int topRing = rings * stride;
            for (int s = 0; s < segs; s++) { tris.Add(topRing + s); tris.Add(apex); tris.Add(topRing + s + 1); }

            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, key);
        }

        // Double-sided arched botanical leaf/grass/petal blade rising along +Y and curving outward along +Z
        static Mesh CreateArchedLeafBladeMesh(string key, float maxWidth, float length, float archZ)
        {
            const int steps = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float y = u * length;
                float z = -archZ * (u * u);
                float halfW = maxWidth * 0.5f * Mathf.Sin(Mathf.Pow(u, 0.62f) * Mathf.PI);
                verts.Add(new Vector3(-halfW, y, z));
                verts.Add(new Vector3(0f, y, z - halfW * 0.18f)); // central midrib crease!
                verts.Add(new Vector3(halfW, y, z));
            }
            for (int i = 0; i < steps; i++)
            {
                int r0 = i * 3, r1 = r0 + 3;
                for (int k = 0; k < 2; k++)
                {
                    tris.Add(r0 + k); tris.Add(r1 + k); tris.Add(r0 + k + 1);
                    tris.Add(r0 + k + 1); tris.Add(r1 + k); tris.Add(r1 + k + 1);
                    // Backface
                    tris.Add(r0 + k); tris.Add(r0 + k + 1); tris.Add(r1 + k);
                    tris.Add(r0 + k + 1); tris.Add(r1 + k + 1); tris.Add(r1 + k);
                }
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

        static Material MakeDoubleSidedLeafMat(string name, Color albedo)
        {
            var m = MakePbrMat(name, albedo, 0.02f, 0.42f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MakeWaterMat(string name, Color col)
        {
            string path = $"{MatDir}/{name}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.90f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.12f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.05f, 0.24f, 0.28f));
            }
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 2990;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
