using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using FlowerKingdom;

namespace BeeKing.Editor
{
    /// <summary>
    /// Procedurally sculpts 4 bespoke, articulated, multi-part 3D Bee combat prefabs
    /// (VenomSpitter, ArmorTank, WindAssassin, PollenMage) with native +Z nose-forward,
    /// +Y dorsal-up orientation, InsectMotion wing/leg/jaw/antenna rigging, and URP/Lit PBR materials.
    /// </summary>
    public static class BeeKingBespokeBeeBuilder
    {
        public const string OutDir = "Assets/BeeKing/Generated/BespokeBees";
        const string MeshDir = OutDir + "/Meshes";
        const string MatDir = OutDir + "/Materials";
        const string PrefabDir = OutDir + "/Prefabs";

        public const string VenomSpitterPrefabPath = PrefabDir + "/Bee_VenomSpitter.prefab";
        public const string ArmorTankPrefabPath = PrefabDir + "/Bee_ArmorTank.prefab";
        public const string WindAssassinPrefabPath = PrefabDir + "/Bee_WindAssassin.prefab";
        public const string PollenMagePrefabPath = PrefabDir + "/Bee_PollenMage.prefab";
        public const string RivalForestBeePrefabPath = PrefabDir + "/Enemy_RivalForestBee.prefab";
        public const string MantisSoldierPrefabPath = PrefabDir + "/Enemy_MantisSoldier.prefab";
        public const string OrchidMantisBossPrefabPath = PrefabDir + "/Enemy_OrchidMantisBoss.prefab";
        public const string DragonflyBossPrefabPath = PrefabDir + "/Enemy_EmeraldDragonflyBoss.prefab";

        [MenuItem("Flower Kingdom/9C - Build Bespoke 3D Combat Bee Prefabs")]
        public static void BuildAllBespokeBees()
        {
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);

            BuildVenomSpitterPrefab();
            BuildArmorTankPrefab();
            BuildWindAssassinPrefab();
            BuildPollenMagePrefab();
            BuildRivalForestBeePrefab();
            BuildMantisSoldierPrefab();
            BuildOrchidMantisBossPrefab();
            BuildDragonflyBossPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built 8 bespoke 3D articulated prefabs (4 Combat Bees + RivalForestBee + MantisSoldier + OrchidMantisBoss + EmeraldDragonflyBoss).");
        }

        // =========================================================================
        // 1. ONG NHỔ ĐỘC (Bee_VenomSpitter) — Sleek Dark-Emerald + Swollen Bio-Venom Abdomen + Fused Curved Tail Stinger!
        // =========================================================================
        static void BuildVenomSpitterPrefab()
        {
            var matChitin = MakePbrMat("Venom_Chitin", new Color(0.11f, 0.16f, 0.13f), 0.18f, 0.62f);
            var matEmerald = MakePbrMat("Venom_EmeraldBand", new Color(0.14f, 0.88f, 0.40f), 0.08f, 0.78f, new Color(0.10f, 0.68f, 0.28f) * 1.15f);
            var matSac = MakePbrMat("Venom_GlowSac", new Color(0.24f, 1.0f, 0.46f), 0.05f, 0.88f, new Color(0.18f, 0.92f, 0.36f) * 1.45f);
            var matStinger = MakePbrMat("Venom_StingerTip", new Color(0.46f, 1.0f, 0.56f), 0.25f, 0.90f, new Color(0.22f, 0.88f, 0.38f) * 1.1f);
            var matEye = MakePbrMat("Venom_Eye", new Color(0.32f, 1.0f, 0.52f), 0.10f, 0.92f, new Color(0.18f, 0.72f, 0.32f) * 0.9f);
            var matWing = MakeWingMat("Venom_Wing", new Color(0.76f, 0.98f, 0.84f, 0.36f));

            var root = new GameObject("Bee_VenomSpitter");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Sculpted Head (+Z = +0.44)
            AddMeshPart(visual.transform, "Head", CreateEllipsoidMesh("Venom_Head", 0.165f, 0.155f, 0.155f, 16, 12), matChitin, new Vector3(0f, 0.04f, 0.43f), Quaternion.Euler(14f, 0f, 0f));
            AddMeshPart(visual.transform, "Eye_L", CreateEllipsoidMesh("Venom_Eye", 0.068f, 0.095f, 0.075f, 12, 10), matEye, new Vector3(-0.135f, 0.065f, 0.465f), Quaternion.Euler(0f, -18f, 12f));
            AddMeshPart(visual.transform, "Eye_R", AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Venom_Eye.asset"), matEye, new Vector3(0.135f, 0.065f, 0.465f), Quaternion.Euler(0f, 18f, -12f));
            // Dorsal venom crest on head
            AddMeshPart(visual.transform, "HeadCrest", CreateTaperedConeMesh("Venom_Crest", 0.045f, 0.008f, 0.16f, 10), matEmerald, new Vector3(0f, 0.16f, 0.40f), Quaternion.Euler(-45f, 0f, 0f));

            // Articulated Mandibles & Antennae
            AddMandibles(visual.transform, joints, "Venom", matEmerald, new Vector3(0.065f, -0.05f, 0.54f), 0.11f);
            AddAntennae(visual.transform, joints, "Venom", matChitin, new Vector3(0.055f, 0.14f, 0.54f), 0.24f);

            // Sleek Thorax (+Z = +0.13) with emerald bio-vein shoulder plates
            AddMeshPart(visual.transform, "Thorax", CreateEllipsoidMesh("Venom_Thorax", 0.21f, 0.19f, 0.25f, 18, 14), matChitin, new Vector3(0f, 0.06f, 0.13f), Quaternion.identity);
            AddMeshPart(visual.transform, "ThoraxVein", CreateEllipsoidMesh("Venom_ThoraxVein", 0.13f, 0.07f, 0.21f, 14, 10), matEmerald, new Vector3(0f, 0.22f, 0.12f), Quaternion.identity);

            // Swollen Curved Bio-Venom Abdomen (-Z = -0.10 to -0.62) + FUSED Tail Stinger (-0.60 to -0.84)!
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.02f, -0.08f);
            abdPivot.localRotation = Quaternion.Euler(12f, 0f, 0f); // Natural sleek downward hornet-curve!

            // 5-segment banded abdomen (contiguous overlapping rings ending in glowing toxic sac)
            float[] segZ = { -0.08f, -0.19f, -0.31f, -0.43f, -0.53f };
            float[] segR = { 0.165f, 0.225f, 0.235f, 0.185f, 0.115f };
            float[] segL = { 0.11f, 0.125f, 0.13f, 0.12f, 0.10f };
            for (int i = 0; i < segZ.Length; i++)
            {
                Material m = (i == 4) ? matSac : (i % 2 == 1 ? matEmerald : matChitin);
                AddMeshPart(abdPivot, $"AbdSeg_{i}", CreateEllipsoidMesh($"Venom_AbdSeg_{i}", segR[i], segR[i] * 0.94f, segL[i], 16, 12), m, new Vector3(0f, 0f, segZ[i]), Quaternion.identity);
            }
            // FUSED CURVED STINGER directly emerging from rear pole of AbdSeg_4 (Z = -0.57 -> -0.82 along -Z)!
            AddMeshPart(abdPivot, "FusedTailStinger", CreateCurvedStingerMesh("Venom_Stinger", 0.056f, 0.005f, 0.27f, -0.045f, 12), matStinger, new Vector3(0f, 0f, -0.56f), Quaternion.identity);

            // 4 Translucent Emerald-Veined Wings
            AddWings(visual.transform, joints, "Venom", matWing, new Vector3(0.14f, 0.21f, 0.15f), 0.74f, 0.23f, 0.50f, 0.16f, 18f);
            // 6 Articulated Legs
            AddSixLegs(visual.transform, joints, "Venom", matChitin, 0.14f, -0.06f, 0.26f);

            AttachInsectMotion(root, visual.transform, joints, true, 16f);
            SavePrefab(root, VenomSpitterPrefabPath);
        }

        // =========================================================================
        // 2. ONG THIẾT GIÁP (Bee_ArmorTank) — Heavy Forged Gold-Bronze Carapace, Pauldrons & Horned Crest!
        // =========================================================================
        static void BuildArmorTankPrefab()
        {
            var matBronze = MakePbrMat("Tank_DarkBronze", new Color(0.22f, 0.16f, 0.10f), 0.55f, 0.56f);
            var matGoldPlate = MakePbrMat("Tank_GoldArmor", new Color(0.92f, 0.68f, 0.20f), 0.72f, 0.76f, new Color(0.45f, 0.28f, 0.04f) * 0.35f);
            var matTrim = MakePbrMat("Tank_AmberGlow", new Color(1.0f, 0.76f, 0.18f), 0.30f, 0.82f, new Color(0.85f, 0.52f, 0.08f) * 0.85f);
            var matEye = MakePbrMat("Tank_Eye", new Color(1.0f, 0.58f, 0.12f), 0.10f, 0.90f, new Color(0.95f, 0.45f, 0.06f) * 1.0f);
            var matWing = MakeWingMat("Tank_Wing", new Color(1.0f, 0.92f, 0.72f, 0.38f));

            var root = new GameObject("Bee_ArmorTank");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Armored Rhino-Crested Head
            AddMeshPart(visual.transform, "Head", CreateEllipsoidMesh("Tank_Head", 0.21f, 0.19f, 0.18f, 16, 12), matBronze, new Vector3(0f, 0.05f, 0.44f), Quaternion.Euler(10f, 0f, 0f));
            AddMeshPart(visual.transform, "BrowShield", CreateEllipsoidMesh("Tank_BrowShield", 0.23f, 0.09f, 0.16f, 14, 10), matGoldPlate, new Vector3(0f, 0.18f, 0.47f), Quaternion.Euler(22f, 0f, 0f));
            AddMeshPart(visual.transform, "RhinoHorn", CreateTaperedConeMesh("Tank_Horn", 0.055f, 0.010f, 0.24f, 12), matGoldPlate, new Vector3(0f, 0.18f, 0.56f), Quaternion.Euler(62f, 0f, 0f));
            AddMeshPart(visual.transform, "Eye_L", CreateEllipsoidMesh("Tank_Eye", 0.068f, 0.090f, 0.070f, 12, 10), matEye, new Vector3(-0.175f, 0.07f, 0.48f), Quaternion.Euler(0f, -15f, 8f));
            AddMeshPart(visual.transform, "Eye_R", AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Tank_Eye.asset"), matEye, new Vector3(0.175f, 0.07f, 0.48f), Quaternion.Euler(0f, 15f, -8f));

            // Heavy Serrated Armored Mandibles & Stout Antennae
            AddMandibles(visual.transform, joints, "Tank", matGoldPlate, new Vector3(0.095f, -0.06f, 0.56f), 0.16f);
            AddAntennae(visual.transform, joints, "Tank", matBronze, new Vector3(0.075f, 0.16f, 0.55f), 0.20f);

            // Massive Fortified Thorax + Twin Forged Shoulder Pauldrons + Dorsal Shield Dome!
            AddMeshPart(visual.transform, "ThoraxCore", CreateEllipsoidMesh("Tank_Thorax", 0.30f, 0.26f, 0.31f, 18, 14), matBronze, new Vector3(0f, 0.08f, 0.12f), Quaternion.identity);
            AddMeshPart(visual.transform, "DorsalCarapace", CreateEllipsoidMesh("Tank_Carapace", 0.29f, 0.14f, 0.30f, 16, 12), matGoldPlate, new Vector3(0f, 0.27f, 0.11f), Quaternion.identity);
            AddMeshPart(visual.transform, "Pauldron_L", CreateEllipsoidMesh("Tank_Pauldron", 0.14f, 0.16f, 0.24f, 14, 10), matGoldPlate, new Vector3(-0.30f, 0.14f, 0.16f), Quaternion.Euler(0f, 10f, 24f));
            AddMeshPart(visual.transform, "Pauldron_R", AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Tank_Pauldron.asset"), matGoldPlate, new Vector3(0.30f, 0.14f, 0.16f), Quaternion.Euler(0f, -10f, -24f));
            AddMeshPart(visual.transform, "DorsalSpike1", CreateTaperedConeMesh("Tank_Spike", 0.042f, 0.008f, 0.15f, 8), matTrim, new Vector3(0f, 0.37f, 0.18f), Quaternion.Euler(-25f, 0f, 0f));
            AddMeshPart(visual.transform, "DorsalSpike2", AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Tank_Spike.asset"), matTrim, new Vector3(0f, 0.35f, 0.02f), Quaternion.Euler(-35f, 0f, 0f));

            // Heavy Plated Barrel Abdomen
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.04f, -0.14f);
            abdPivot.localRotation = Quaternion.Euler(6f, 0f, 0f);
            float[] segZ = { -0.08f, -0.22f, -0.36f, -0.49f };
            float[] segR = { 0.27f, 0.30f, 0.26f, 0.18f };
            for (int i = 0; i < segZ.Length; i++)
            {
                AddMeshPart(abdPivot, $"ArmorAbd_{i}", CreateEllipsoidMesh($"Tank_Abd_{i}", segR[i], segR[i] * 0.88f, 0.14f, 16, 12), i % 2 == 0 ? matBronze : matGoldPlate, new Vector3(0f, 0f, segZ[i]), Quaternion.identity);
            }
            AddMeshPart(abdPivot, "TailGuard", CreateCurvedStingerMesh("Tank_TailSpike", 0.075f, 0.012f, 0.16f, -0.02f, 10), matBronze, new Vector3(0f, 0f, -0.56f), Quaternion.identity);

            // Broad Heavy Wings + Thick Armored Legs
            AddWings(visual.transform, joints, "Tank", matWing, new Vector3(0.20f, 0.28f, 0.14f), 0.72f, 0.28f, 0.48f, 0.20f, 12f);
            AddSixLegs(visual.transform, joints, "Tank", matBronze, 0.22f, -0.09f, 0.30f);

            AttachInsectMotion(root, visual.transform, joints, true, 12.5f);
            SavePrefab(root, ArmorTankPrefabPath);
        }

        // =========================================================================
        // 3. ONG SÁT THỦ GIÓ (Bee_WindAssassin) — Sleek Midnight-Obsidian, Twin Scythe Wind Blades & Falcon Swept Wings!
        // =========================================================================
        static void BuildWindAssassinPrefab()
        {
            var matObsidian = MakePbrMat("Wind_Obsidian", new Color(0.09f, 0.12f, 0.20f), 0.38f, 0.72f);
            var matCyan = MakePbrMat("Wind_CyanBlade", new Color(0.18f, 0.92f, 1.0f), 0.20f, 0.90f, new Color(0.12f, 0.78f, 1.0f) * 1.4f);
            var matSilver = MakePbrMat("Wind_SteelTrim", new Color(0.62f, 0.80f, 0.92f), 0.70f, 0.80f);
            var matEye = MakePbrMat("Wind_Eye", new Color(0.24f, 0.96f, 1.0f), 0.10f, 0.94f, new Color(0.16f, 0.86f, 1.0f) * 1.4f);
            var matWing = MakeWingMat("Wind_FalconWing", new Color(0.62f, 0.95f, 1.0f, 0.40f));

            var root = new GameObject("Bee_WindAssassin");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Razor-Slim Predator Head
            AddMeshPart(visual.transform, "Head", CreateEllipsoidMesh("Wind_Head", 0.145f, 0.130f, 0.175f, 16, 12), matObsidian, new Vector3(0f, 0.05f, 0.48f), Quaternion.Euler(16f, 0f, 0f));
            AddMeshPart(visual.transform, "Eye_L", CreateEllipsoidMesh("Wind_Eye", 0.056f, 0.082f, 0.092f, 12, 10), matEye, new Vector3(-0.115f, 0.07f, 0.515f), Quaternion.Euler(0f, -22f, 18f));
            AddMeshPart(visual.transform, "Eye_R", AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Wind_Eye.asset"), matEye, new Vector3(0.115f, 0.07f, 0.515f), Quaternion.Euler(0f, 22f, -18f));
            AddMandibles(visual.transform, joints, "Wind", matCyan, new Vector3(0.055f, -0.03f, 0.61f), 0.13f);
            AddAntennae(visual.transform, joints, "Wind", matCyan, new Vector3(0.045f, 0.13f, 0.58f), 0.28f);

            // Aerodynamic Sleek Thorax + Dorsal Wind-Fin Crest
            AddMeshPart(visual.transform, "Thorax", CreateEllipsoidMesh("Wind_Thorax", 0.175f, 0.165f, 0.27f, 18, 14), matObsidian, new Vector3(0f, 0.06f, 0.16f), Quaternion.identity);
            AddMeshPart(visual.transform, "WindFin", CreateBladeMesh("Wind_DorsalFin", 0.030f, 0.16f, 0.34f), matCyan, new Vector3(0f, 0.22f, 0.12f), Quaternion.Euler(-18f, 0f, 0f));

            // TWIN SCYTHE MANTIS WIND BLADES mounted on Fore-Arms (articulated with Attack!)
            var bladeMesh = CreateScytheBladeMesh("Wind_ScytheBlade", 0.035f, 0.09f, 0.44f);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var armJoint = new GameObject($"Jaw_Scythe_{tag}").transform; // Driven by InsectMotion Jaw strike!
                armJoint.SetParent(visual.transform, false);
                armJoint.localPosition = new Vector3(side * 0.16f, -0.02f, 0.30f);
                armJoint.localRotation = Quaternion.Euler(8f, side * 18f, side * -12f);
                AddMeshPart(armJoint, $"ScytheBlade_{tag}", bladeMesh, matCyan, new Vector3(side * 0.06f, -0.02f, 0.18f), Quaternion.identity);
                AddMeshPart(armJoint, $"ScytheGuard_{tag}", CreateEllipsoidMesh($"Wind_ArmGuard_{tag}", 0.045f, 0.045f, 0.10f, 10, 8), matSilver, new Vector3(side * 0.02f, 0f, 0.04f), Quaternion.identity);
                joints.Add(armJoint);
            }

            // Needle-Slim Tapered Wasp Abdomen + Razor Cyan Stinger
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.04f, -0.09f);
            abdPivot.localRotation = Quaternion.Euler(4f, 0f, 0f);
            float[] segZ = { -0.08f, -0.21f, -0.35f, -0.49f, -0.61f };
            float[] segR = { 0.13f, 0.165f, 0.155f, 0.115f, 0.075f };
            for (int i = 0; i < segZ.Length; i++)
                AddMeshPart(abdPivot, $"WindAbd_{i}", CreateEllipsoidMesh($"Wind_Abd_{i}", segR[i], segR[i] * 0.90f, 0.125f, 14, 10), i % 2 == 1 ? matCyan : matObsidian, new Vector3(0f, 0f, segZ[i]), Quaternion.identity);
            AddMeshPart(abdPivot, "RazorStinger", CreateCurvedStingerMesh("Wind_Stinger", 0.042f, 0.004f, 0.26f, -0.015f, 10), matSilver, new Vector3(0f, 0f, -0.64f), Quaternion.identity);

            // Swept-Back High-Speed Falcon Wings + Slim Legs
            AddWings(visual.transform, joints, "Wind", matWing, new Vector3(0.13f, 0.19f, 0.16f), 0.88f, 0.19f, 0.58f, 0.13f, 34f);
            AddSixLegs(visual.transform, joints, "Wind", matObsidian, 0.12f, -0.07f, 0.24f);

            AttachInsectMotion(root, visual.transform, joints, true, 19f);
            SavePrefab(root, WindAssassinPrefabPath);
        }

        // =========================================================================
        // 4. ONG PHÁP SƯ PHẤN (Bee_PollenMage) — Royal Golden-Violet Healer + Crown + Twin Glowing Pollen Orbs!
        // =========================================================================
        static void BuildPollenMagePrefab()
        {
            var matRoyal = MakePbrMat("Mage_RoyalViolet", new Color(0.32f, 0.16f, 0.48f), 0.25f, 0.65f);
            var matGold = MakePbrMat("Mage_GoldVelvet", new Color(0.98f, 0.78f, 0.20f), 0.35f, 0.72f, new Color(0.60f, 0.42f, 0.05f) * 0.40f);
            var matPollenOrb = MakePbrMat("Mage_PollenOrb", new Color(1.0f, 0.92f, 0.28f), 0.05f, 0.85f, new Color(1.0f, 0.86f, 0.18f) * 1.45f);
            var matEye = MakePbrMat("Mage_Eye", new Color(1.0f, 0.88f, 0.36f), 0.10f, 0.90f, new Color(0.95f, 0.78f, 0.20f) * 0.95f);
            var matWing = MakeWingMat("Mage_FairyWing", new Color(1.0f, 0.94f, 0.65f, 0.42f));

            var root = new GameObject("Bee_PollenMage");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Royal Crowned Head
            AddMeshPart(visual.transform, "Head", CreateEllipsoidMesh("Mage_Head", 0.16f, 0.15f, 0.15f, 16, 12), matRoyal, new Vector3(0f, 0.06f, 0.42f), Quaternion.Euler(12f, 0f, 0f));
            AddMeshPart(visual.transform, "Eye_L", CreateEllipsoidMesh("Mage_Eye", 0.065f, 0.088f, 0.072f, 12, 10), matEye, new Vector3(-0.13f, 0.08f, 0.46f), Quaternion.Euler(0f, -16f, 10f));
            AddMeshPart(visual.transform, "Eye_R", AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mage_Eye.asset"), matEye, new Vector3(0.13f, 0.08f, 0.46f), Quaternion.Euler(0f, 16f, -10f));
            // 3-Prong Golden Crown
            var crownMesh = CreateTaperedConeMesh("Mage_CrownSpike", 0.030f, 0.006f, 0.14f, 8);
            AddMeshPart(visual.transform, "Crown_C", crownMesh, matGold, new Vector3(0f, 0.22f, 0.43f), Quaternion.Euler(8f, 0f, 0f));
            AddMeshPart(visual.transform, "Crown_L", crownMesh, matGold, new Vector3(-0.065f, 0.20f, 0.42f), Quaternion.Euler(6f, 0f, 22f));
            AddMeshPart(visual.transform, "Crown_R", crownMesh, matGold, new Vector3(0.065f, 0.20f, 0.42f), Quaternion.Euler(6f, 0f, -22f));
            AddAntennae(visual.transform, joints, "Mage", matGold, new Vector3(0.055f, 0.15f, 0.52f), 0.22f);

            // Plush Golden-Violet Thorax
            AddMeshPart(visual.transform, "Thorax", CreateEllipsoidMesh("Mage_Thorax", 0.22f, 0.20f, 0.24f, 18, 14), matGold, new Vector3(0f, 0.07f, 0.13f), Quaternion.identity);
            AddMeshPart(visual.transform, "RoyalMantle", CreateEllipsoidMesh("Mage_Mantle", 0.20f, 0.09f, 0.20f, 14, 10), matRoyal, new Vector3(0f, 0.22f, 0.10f), Quaternion.identity);

            // Plump Banded Royal Abdomen
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.03f, -0.09f);
            abdPivot.localRotation = Quaternion.Euler(8f, 0f, 0f);
            float[] segZ = { -0.08f, -0.20f, -0.33f, -0.45f };
            float[] segR = { 0.19f, 0.23f, 0.21f, 0.14f };
            for (int i = 0; i < segZ.Length; i++)
                AddMeshPart(abdPivot, $"MageAbd_{i}", CreateEllipsoidMesh($"Mage_Abd_{i}", segR[i], segR[i] * 0.94f, 0.125f, 16, 12), i % 2 == 0 ? matGold : matRoyal, new Vector3(0f, 0f, segZ[i]), Quaternion.identity);
            AddMeshPart(abdPivot, "TailTip", CreateCurvedStingerMesh("Mage_TailTip", 0.045f, 0.008f, 0.14f, -0.02f, 10), matGold, new Vector3(0f, 0f, -0.50f), Quaternion.identity);

            // Twin Oversized Glowing Healing Pollen Orbs on hind baskets!
            var orbMesh = CreateEllipsoidMesh("Mage_PollenOrbMesh", 0.115f, 0.115f, 0.115f, 14, 10);
            AddMeshPart(visual.transform, "PollenOrb_L", orbMesh, matPollenOrb, new Vector3(-0.23f, -0.10f, -0.16f), Quaternion.identity);
            AddMeshPart(visual.transform, "PollenOrb_R", orbMesh, matPollenOrb, new Vector3(0.23f, -0.10f, -0.16f), Quaternion.identity);

            // Broad Radiant Fairy Wings + Legs
            AddWings(visual.transform, joints, "Mage", matWing, new Vector3(0.15f, 0.22f, 0.15f), 0.78f, 0.29f, 0.56f, 0.22f, 14f);
            AddSixLegs(visual.transform, joints, "Mage", matRoyal, 0.15f, -0.06f, 0.24f);

            AttachInsectMotion(root, visual.transform, joints, true, 14f);
            SavePrefab(root, PollenMagePrefabPath);
        }

        // =========================================================================
        // Shared Articulated Rig Builders (Wings, Legs, Mandibles, Antennae)
        // =========================================================================
        static void AddWings(Transform parent, List<Transform> joints, string prefix, Material mat, Vector3 rootOffset, float fLen, float fWid, float rLen, float rWid, float sweepDeg)
        {
            var fMesh = CreateWingMesh(prefix + "_WingFront", fLen, fWid);
            var rMesh = CreateWingMesh(prefix + "_WingRear", rLen, rWid);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var wf = new GameObject($"Wing_Front_{tag}").transform;
                wf.SetParent(parent, false);
                wf.localPosition = new Vector3(side * rootOffset.x, rootOffset.y, rootOffset.z + 0.04f);
                wf.localRotation = Quaternion.Euler(0f, side * (-sweepDeg), side * 12f);
                var wfArt = AddMeshPart(wf, "Mesh", fMesh, mat, Vector3.zero, Quaternion.identity);
                if (side < 0) wfArt.transform.localScale = new Vector3(-1f, 1f, 1f);
                joints.Add(wf);

                var wr = new GameObject($"Wing_Rear_{tag}").transform;
                wr.SetParent(parent, false);
                wr.localPosition = new Vector3(side * rootOffset.x * 0.92f, rootOffset.y - 0.02f, rootOffset.z - 0.08f);
                wr.localRotation = Quaternion.Euler(0f, side * (-sweepDeg - 16f), side * 8f);
                var wrArt = AddMeshPart(wr, "Mesh", rMesh, mat, Vector3.zero, Quaternion.identity);
                if (side < 0) wrArt.transform.localScale = new Vector3(-1f, 1f, 1f);
                joints.Add(wr);
            }
        }

        static void AddSixLegs(Transform parent, List<Transform> joints, string prefix, Material mat, float spreadX, float yPos, float len)
        {
            var legMesh = CreateTaperedConeMesh(prefix + "_Leg", 0.026f, 0.010f, len, 8);
            float[] zOffs = { 0.25f, 0.11f, -0.04f };
            float[] yaws = { 28f, 0f, -32f };
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                for (int k = 0; k < 3; k++)
                {
                    var leg = new GameObject($"Leg_{tag}_{k}").transform;
                    leg.SetParent(parent, false);
                    leg.localPosition = new Vector3(side * spreadX, yPos, zOffs[k]);
                    leg.localRotation = Quaternion.Euler(0f, side * yaws[k], side * -42f);
                    AddMeshPart(leg, "Limb", legMesh, mat, new Vector3(0f, -len * 0.45f, 0f), Quaternion.Euler(180f, 0f, 0f));
                    joints.Add(leg);
                }
            }
        }

        static void AddMandibles(Transform parent, List<Transform> joints, string prefix, Material mat, Vector3 pos, float len)
        {
            var mMesh = CreateTaperedConeMesh(prefix + "_Mandible", 0.028f, 0.006f, len, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var jaw = new GameObject($"Jaw_{tag}").transform;
                jaw.SetParent(parent, false);
                jaw.localPosition = new Vector3(side * pos.x, pos.y, pos.z);
                jaw.localRotation = Quaternion.Euler(78f, side * -18f, 0f);
                AddMeshPart(jaw, "Fang", mMesh, mat, new Vector3(0f, len * 0.45f, 0f), Quaternion.identity);
                joints.Add(jaw);
            }
        }

        static void AddAntennae(Transform parent, List<Transform> joints, string prefix, Material mat, Vector3 pos, float len)
        {
            var aMesh = CreateTaperedConeMesh(prefix + "_Antenna", 0.015f, 0.006f, len, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var ant = new GameObject($"Antenna_{tag}").transform;
                ant.SetParent(parent, false);
                ant.localPosition = new Vector3(side * pos.x, pos.y, pos.z);
                ant.localRotation = Quaternion.Euler(48f, side * 24f, 0f);
                AddMeshPart(ant, "Feel", aMesh, mat, new Vector3(0f, len * 0.48f, 0f), Quaternion.identity);
                joints.Add(ant);
            }
        }

        static void AttachInsectMotion(GameObject root, Transform visual, List<Transform> joints, bool flying, float wingHz)
        {
            var m = root.AddComponent<InsectMotion>();
            m.visual = visual;
            m.joints = joints.ToArray();
            m.flying = flying;
            m.wingHz = wingHz;
            m.mode = flying ? InsectMotion.Mode.Fly : InsectMotion.Mode.Idle;
        }

        // =========================================================================
        // 5. CHIẾN BINH ONG RỪNG (Enemy_RivalForestBee) — Lean, Feral Jungle Killer-Bee / Tiger-Striped Wild Wasp!
        //    (100% distinct from bulky gold-bronze ArmorTank: ZERO pauldrons, ZERO armor plates — sleek, jagged & savage!)
        // =========================================================================
        static void BuildRivalForestBeePrefab()
        {
            var matCharcoal = MakePbrMat("RivalBee_FeralCharcoal", new Color(0.10f, 0.09f, 0.09f), 0.12f, 0.36f);
            var matForestFur = MakePbrMat("RivalBee_JungleMossFur", new Color(0.22f, 0.25f, 0.14f), 0.05f, 0.22f);
            var matBoneOchre = MakePbrMat("RivalBee_TigerOchre", new Color(0.86f, 0.72f, 0.32f), 0.08f, 0.44f);
            var matFeralEye = MakePbrMat("RivalBee_FeralAmberEye", new Color(0.96f, 0.74f, 0.14f), 0.10f, 0.90f, new Color(0.85f, 0.56f, 0.04f) * 0.85f);
            var matObsidian = MakePbrMat("RivalBee_ObsidianClaw", new Color(0.06f, 0.06f, 0.07f), 0.38f, 0.78f);
            var matWing = MakeWingMat("RivalBee_SmokyDarkWing", new Color(0.36f, 0.34f, 0.30f, 0.46f));

            var root = new GameObject("Enemy_RivalForestBee");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Narrow Predatory Wasp-Like Head with fierce elongated obsidian mandibles & wild swept antennae
            AddMeshPart(visual.transform, "Head", CreateEllipsoidMesh("RivalBee_Head", 0.145f, 0.14f, 0.155f, 16, 12), matCharcoal, new Vector3(0f, 0.04f, 0.47f), Quaternion.Euler(20f, 0f, 0f));
            var eyeMesh = CreateEllipsoidMesh("RivalBee_Eye", 0.058f, 0.105f, 0.075f, 12, 10);
            AddMeshPart(visual.transform, "Eye_L", eyeMesh, matFeralEye, new Vector3(-0.122f, 0.06f, 0.50f), Quaternion.Euler(6f, -22f, 18f));
            AddMeshPart(visual.transform, "Eye_R", eyeMesh, matFeralEye, new Vector3(0.122f, 0.06f, 0.50f), Quaternion.Euler(6f, 22f, -18f));
            // Savage elongated curved black mandibles (feral predator look)
            AddMandibles(visual.transform, joints, "RivalBee", matObsidian, new Vector3(0.058f, -0.055f, 0.58f), 0.19f);
            AddAntennae(visual.transform, joints, "RivalBee", matCharcoal, new Vector3(0.045f, 0.135f, 0.57f), 0.32f);

            // Lean, Narrow Wasp-Waisted Fuzzy Jungle Thorax (NO bulky pauldrons, NO armor plates!)
            AddMeshPart(visual.transform, "Thorax", CreateEllipsoidMesh("RivalBee_Thorax", 0.165f, 0.16f, 0.24f, 18, 14), matForestFur, new Vector3(0f, 0.05f, 0.18f), Quaternion.identity);
            AddMeshPart(visual.transform, "WaistPetiole", CreateEllipsoidMesh("RivalBee_Petiole", 0.065f, 0.065f, 0.11f, 12, 10), matCharcoal, new Vector3(0f, 0.02f, -0.05f), Quaternion.identity);
            // Bristling feral dorsal spines along thorax back (organic wild bee hair tufts)
            var bristleMesh = CreateTaperedConeMesh("RivalBee_Bristle", 0.018f, 0.003f, 0.14f, 8);
            for (int b = 0; b < 3; b++)
                AddMeshPart(visual.transform, $"Bristle_{b}", bristleMesh, matBoneOchre, new Vector3(0f, 0.195f - b * 0.012f, 0.28f - b * 0.10f), Quaternion.Euler(-42f - b * 8f, 0f, 0f));

            // Long, Slender, Sharply Tapered Tiger-Striped Wild Wasp Abdomen (6 narrow bands + extra-long black stinger!)
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.01f, -0.10f);
            abdPivot.localRotation = Quaternion.Euler(20f, 0f, 0f);
            float[] segZ = { -0.07f, -0.18f, -0.30f, -0.43f, -0.55f, -0.66f };
            float[] segR = { 0.125f, 0.165f, 0.175f, 0.155f, 0.120f, 0.078f };
            float[] segL = { 0.095f, 0.105f, 0.115f, 0.110f, 0.100f, 0.090f };
            for (int i = 0; i < segZ.Length; i++)
            {
                Material m = (i % 2 == 1) ? matBoneOchre : matCharcoal;
                AddMeshPart(abdPivot, $"TigerSeg_{i}", CreateEllipsoidMesh($"RivalBee_Abd_{i}", segR[i], segR[i] * 0.90f, segL[i], 16, 12), m, new Vector3(0f, 0f, segZ[i]), Quaternion.identity);
            }
            AddMeshPart(abdPivot, "FeralStinger", CreateCurvedStingerMesh("RivalBee_Stinger", 0.044f, 0.004f, 0.34f, -0.055f, 12), matObsidian, new Vector3(0f, 0f, -0.68f), Quaternion.identity);

            // Narrow Razor-Swept Dark Smoky Wings (swept sharply back at 36 deg!) + 6 Long Thin Spiny Legs
            AddWings(visual.transform, joints, "RivalBee", matWing, new Vector3(0.11f, 0.19f, 0.18f), 0.86f, 0.18f, 0.56f, 0.13f, 36f);
            AddSixLegs(visual.transform, joints, "RivalBee", matObsidian, 0.12f, -0.06f, 0.34f);

            AttachInsectMotion(root, visual.transform, joints, true, 19f);
            SavePrefab(root, RivalForestBeePrefabPath);
        }

        // =========================================================================
        // 6. BỌ NGỰA SĂN MỒI (Enemy_MantisSoldier) — Sleek Emerald-Jade Predatory Praying Mantis!
        // =========================================================================
        static void BuildMantisSoldierPrefab()
        {
            var matEmerald = MakePbrMat("Mantis_Emerald", new Color(0.14f, 0.58f, 0.22f), 0.18f, 0.68f);
            var matLime = MakePbrMat("Mantis_LimeLeaf", new Color(0.44f, 0.84f, 0.24f), 0.12f, 0.74f);
            var matDarkJade = MakePbrMat("Mantis_DarkJade", new Color(0.08f, 0.30f, 0.12f), 0.24f, 0.62f);
            var matBlade = MakePbrMat("Mantis_RazorEdge", new Color(0.84f, 0.98f, 0.56f), 0.35f, 0.88f, new Color(0.32f, 0.65f, 0.16f) * 0.45f);
            var matEye = MakePbrMat("Mantis_GoldEye", new Color(0.98f, 0.78f, 0.12f), 0.15f, 0.94f, new Color(0.90f, 0.65f, 0.06f) * 0.90f);
            var matWing = MakeWingMat("Mantis_LeafWing", new Color(0.56f, 0.92f, 0.42f, 0.46f));

            var root = new GameObject("Enemy_MantisSoldier");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Iconic Triangular Praying Mantis Head perched proudly atop elongated neck
            var headPivot = new GameObject("HeadGroup").transform;
            headPivot.SetParent(visual.transform, false);
            headPivot.localPosition = new Vector3(0f, 0.38f, 0.56f);
            headPivot.localRotation = Quaternion.Euler(26f, 0f, 0f);
            AddMeshPart(headPivot, "HeadSkull", CreateEllipsoidMesh("Mantis_Head", 0.175f, 0.125f, 0.105f, 16, 12), matLime, Vector3.zero, Quaternion.identity);
            AddMeshPart(headPivot, "JawSnout", CreateTaperedConeMesh("Mantis_Snout", 0.085f, 0.025f, 0.13f, 10), matEmerald, new Vector3(0f, -0.095f, 0.02f), Quaternion.Euler(180f, 0f, 0f));
            var mEye = CreateEllipsoidMesh("Mantis_Eye", 0.075f, 0.085f, 0.078f, 14, 10);
            AddMeshPart(headPivot, "Eye_L", mEye, matEye, new Vector3(-0.155f, 0.035f, 0.025f), Quaternion.Euler(0f, -18f, 16f));
            AddMeshPart(headPivot, "Eye_R", mEye, matEye, new Vector3(0.155f, 0.035f, 0.025f), Quaternion.Euler(0f, 18f, -16f));
            AddAntennae(headPivot, joints, "Mantis", matDarkJade, new Vector3(0.055f, 0.09f, 0.05f), 0.34f);

            // Elongated Sculpted Pronotum (slender rising praying-mantis neck + dorsal leaf keel)
            AddMeshPart(visual.transform, "PronotumNeck", CreateEllipsoidMesh("Mantis_Neck", 0.092f, 0.085f, 0.30f, 16, 12), matEmerald, new Vector3(0f, 0.21f, 0.30f), Quaternion.Euler(-34f, 0f, 0f));
            AddMeshPart(visual.transform, "NeckKeel", CreateBladeMesh("Mantis_NeckKeel", 0.035f, 0.075f, 0.44f), matLime, new Vector3(0f, 0.26f, 0.28f), Quaternion.Euler(-34f, 0f, 0f));
            AddMeshPart(visual.transform, "ProthoraxCollar", CreateEllipsoidMesh("Mantis_Collar", 0.135f, 0.085f, 0.14f, 14, 10), matDarkJade, new Vector3(0f, 0.08f, 0.08f), Quaternion.identity);

            // TWIN ARTICULATED RAPTORIAL SCYTHE FORELEGS (signature mantis praying-strike arms!)
            var coxaMesh = CreateTaperedConeMesh("Mantis_Coxa", 0.038f, 0.032f, 0.26f, 10);
            var femurMesh = CreateEllipsoidMesh("Mantis_Femur", 0.052f, 0.072f, 0.19f, 12, 10);
            var scytheMesh = CreateScytheBladeMesh("Mantis_Scythe", 0.024f, 0.095f, 0.36f);
            var spineMesh = CreateTaperedConeMesh("Mantis_Spine", 0.016f, 0.003f, 0.07f, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var armPivot = new GameObject($"ScytheArm_{tag}").transform;
                armPivot.SetParent(visual.transform, false);
                armPivot.localPosition = new Vector3(side * 0.11f, 0.26f, 0.42f);
                armPivot.localRotation = Quaternion.Euler(14f, side * 14f, -side * 8f);
                joints.Add(armPivot);

                // Upper arm dropping down-forward
                AddMeshPart(armPivot, "Coxa", coxaMesh, matDarkJade, new Vector3(side * 0.03f, -0.10f, 0.07f), Quaternion.Euler(36f, 0f, -side * 12f));
                // Heavy muscular raptorial femur rising forward
                AddMeshPart(armPivot, "Femur", femurMesh, matEmerald, new Vector3(side * 0.05f, -0.14f, 0.24f), Quaternion.Euler(-22f, side * 8f, 0f));
                // 3 razor spine teeth under femur
                for (int sp = 0; sp < 3; sp++)
                    AddMeshPart(armPivot, $"Tooth_{sp}", spineMesh, matBlade, new Vector3(side * 0.05f, -0.19f + sp * 0.022f, 0.18f + sp * 0.07f), Quaternion.Euler(165f, 0f, 0f));
                // Curved serrated predatory scythe blade slashing forward!
                AddMeshPart(armPivot, "ScytheBlade", scytheMesh, matBlade, new Vector3(side * 0.05f, -0.06f, 0.35f), Quaternion.Euler(52f, side * 6f, 0f));
            }

            // Sleek Segmented Leaf-Emerald Abdomen + Folded Leaf Tegmina Wing Covers + Twin Tail Cerci
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.06f, -0.04f);
            abdPivot.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            float[] aZ = { -0.08f, -0.22f, -0.37f, -0.52f, -0.65f };
            float[] aRx = { 0.14f, 0.185f, 0.195f, 0.155f, 0.095f };
            float[] aRy = { 0.105f, 0.125f, 0.12f, 0.095f, 0.065f };
            for (int i = 0; i < aZ.Length; i++)
                AddMeshPart(abdPivot, $"Abd_{i}", CreateEllipsoidMesh($"Mantis_Abd_{i}", aRx[i], aRy[i], 0.115f, 16, 10), i % 2 == 0 ? matEmerald : matLime, new Vector3(0f, 0f, aZ[i]), Quaternion.identity);
            var cercusMesh = CreateTaperedConeMesh("Mantis_Cercus", 0.024f, 0.004f, 0.15f, 8);
            AddMeshPart(abdPivot, "Cercus_L", cercusMesh, matDarkJade, new Vector3(-0.05f, 0.02f, -0.74f), Quaternion.Euler(-76f, -18f, 0f));
            AddMeshPart(abdPivot, "Cercus_R", cercusMesh, matDarkJade, new Vector3(0.05f, 0.02f, -0.74f), Quaternion.Euler(-76f, 18f, 0f));

            // Layered Leaf-Green Wing Covers (Tegmina) folded neatly along the back
            var tegMesh = CreateWingMesh("Mantis_Tegmina", 0.62f, 0.24f);
            for (int side = -1; side <= 1; side += 2)
            {
                var wp = new GameObject($"Wing_{(side < 0 ? "L" : "R")}").transform;
                wp.SetParent(visual.transform, false);
                wp.localPosition = new Vector3(side * 0.07f, 0.16f, 0.02f);
                wp.localRotation = Quaternion.Euler(10f, side * -74f, side * 12f);
                var wg = AddMeshPart(wp, "Tegmina", tegMesh, matWing, Vector3.zero, Quaternion.identity);
                if (side < 0) wg.transform.localScale = new Vector3(-1f, 1f, 1f);
                joints.Add(wp);
            }

            // 4 Slender Articulated Praying-Mantis Walking Legs (Mid + Rear pairs)
            AddMantisWalkingLegs(visual.transform, joints, "Mantis", matDarkJade, matEmerald, null, false);

            AttachInsectMotion(root, visual.transform, joints, false, 6f);
            SavePrefab(root, MantisSoldierPrefabPath);
        }

        // =========================================================================
        // 7. BOSS: BỌ NGỰA PHONG LAN (Enemy_OrchidMantisBoss) — Menacing Dark-Botanical Assassin Predator!
        //    (Natural bone-porcelain, dusty antique rose-mauve, deep wine-burgundy chitin & dark brass blades — ZERO toy plastic!)
        // =========================================================================
        static void BuildOrchidMantisBossPrefab()
        {
            var matBoneIvory = MakePbrMat("Orchid_BonePorcelain", new Color(0.84f, 0.77f, 0.72f), 0.12f, 0.48f);
            var matAntiqueRose = MakePbrMat("Orchid_AntiqueRose", new Color(0.64f, 0.30f, 0.39f), 0.14f, 0.52f);
            var matWineChitin = MakePbrMat("Orchid_WineChitin", new Color(0.24f, 0.06f, 0.11f), 0.30f, 0.66f);
            var matDarkBrass = MakePbrMat("Orchid_DarkBrass", new Color(0.50f, 0.35f, 0.19f), 0.68f, 0.72f);
            var matGarnetEye = MakePbrMat("Orchid_GarnetEye", new Color(0.76f, 0.06f, 0.14f), 0.18f, 0.94f, new Color(0.68f, 0.04f, 0.10f) * 0.95f);
            var matWing = MakeWingMat("Orchid_VeinedWing", new Color(0.76f, 0.52f, 0.58f, 0.44f));

            var root = new GameObject("Enemy_OrchidMantisBoss");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Sharp Angular Triangular Assassin Head + Swept Back Thorn-Sepal Crown + Piercing Deep-Garnet Eyes
            var headPivot = new GameObject("HeadGroup").transform;
            headPivot.SetParent(visual.transform, false);
            headPivot.localPosition = new Vector3(0f, 0.46f, 0.60f);
            headPivot.localRotation = Quaternion.Euler(28f, 0f, 0f);
            AddMeshPart(headPivot, "HeadWedge", CreateBladeMesh("Orchid_HeadWedge", 0.165f, 0.115f, 0.21f), matBoneIvory, new Vector3(0f, -0.02f, 0f), Quaternion.Euler(-12f, 0f, 0f));
            AddMeshPart(headPivot, "JawSnout", CreateTaperedConeMesh("Orchid_Snout", 0.078f, 0.018f, 0.16f, 8), matWineChitin, new Vector3(0f, -0.105f, 0.03f), Quaternion.Euler(180f, 0f, 0f));
            var oEye = CreateEllipsoidMesh("Orchid_Eye", 0.068f, 0.088f, 0.072f, 14, 10);
            AddMeshPart(headPivot, "Eye_L", oEye, matGarnetEye, new Vector3(-0.155f, 0.035f, 0.02f), Quaternion.Euler(0f, -24f, 20f));
            AddMeshPart(headPivot, "Eye_R", oEye, matGarnetEye, new Vector3(0.155f, 0.035f, 0.02f), Quaternion.Euler(0f, 24f, -20f));
            // Swept sharp thorn-sepal horns (organic insectoid crown, NOT rounded toy petals!)
            var hornSepal = CreateScytheBladeMesh("Orchid_CrownHorn", 0.014f, 0.055f, 0.24f);
            AddMeshPart(headPivot, "CrownSpike_C", hornSepal, matWineChitin, new Vector3(0f, 0.09f, -0.02f), Quaternion.Euler(-125f, 0f, 0f));
            AddMeshPart(headPivot, "CrownSpike_L", hornSepal, matAntiqueRose, new Vector3(-0.075f, 0.08f, -0.02f), Quaternion.Euler(-118f, -26f, 22f));
            AddMeshPart(headPivot, "CrownSpike_R", hornSepal, matAntiqueRose, new Vector3(0.075f, 0.08f, -0.02f), Quaternion.Euler(-118f, 26f, -22f));
            AddAntennae(headPivot, joints, "Orchid", matWineChitin, new Vector3(0.052f, 0.085f, 0.05f), 0.42f);

            // Lean Sculpted Arched Pronotum Neck + Razor-Thin Swept Botanical Shoulder Blades!
            AddMeshPart(visual.transform, "PronotumNeck", CreateEllipsoidMesh("Orchid_Neck", 0.082f, 0.078f, 0.34f, 16, 12), matBoneIvory, new Vector3(0f, 0.25f, 0.30f), Quaternion.Euler(-38f, 0f, 0f));
            AddMeshPart(visual.transform, "NeckDorsalBlade", CreateBladeMesh("Orchid_NeckRidge", 0.028f, 0.095f, 0.50f), matWineChitin, new Vector3(0f, 0.31f, 0.28f), Quaternion.Euler(-38f, 0f, 0f));
            var shoulderLeaf = CreateWingMesh("Orchid_ShoulderBlade", 0.34f, 0.14f);
            for (int side = -1; side <= 1; side += 2)
            {
                var sl = AddMeshPart(visual.transform, $"ShoulderSepal_{(side < 0 ? "L" : "R")}", shoulderLeaf, matAntiqueRose, new Vector3(side * 0.08f, 0.20f, 0.22f), Quaternion.Euler(-22f, side * -32f, side * 14f));
                if (side < 0) sl.transform.localScale = new Vector3(-1f, 1f, 1f);
            }

            // MASSIVE VICIOUS SERRATED PREDATOR SCYTHE ARMS (long lean limbs + 0.54m curved burgundy/brass razor blades!)
            var oCoxa = CreateTaperedConeMesh("Orchid_Coxa", 0.036f, 0.028f, 0.32f, 10);
            var oFemur = CreateBladeMesh("Orchid_FemurBlade", 0.042f, 0.098f, 0.40f);
            var oScythe = CreateScytheBladeMesh("Orchid_Scythe", 0.022f, 0.110f, 0.54f);
            var oSpine = CreateTaperedConeMesh("Orchid_Spine", 0.016f, 0.003f, 0.095f, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var armPivot = new GameObject($"OrchidScythe_{tag}").transform;
                armPivot.SetParent(visual.transform, false);
                armPivot.localPosition = new Vector3(side * 0.11f, 0.32f, 0.45f);
                armPivot.localRotation = Quaternion.Euler(14f, side * 15f, -side * 8f);
                joints.Add(armPivot);

                AddMeshPart(armPivot, "Coxa", oCoxa, matWineChitin, new Vector3(side * 0.035f, -0.12f, 0.08f), Quaternion.Euler(34f, 0f, -side * 12f));
                AddMeshPart(armPivot, "Femur", oFemur, matBoneIvory, new Vector3(side * 0.06f, -0.17f, 0.29f), Quaternion.Euler(-24f, side * 8f, 0f));
                for (int sp = 0; sp < 5; sp++)
                    AddMeshPart(armPivot, $"RazorTooth_{sp}", oSpine, matDarkBrass, new Vector3(side * 0.06f, -0.22f + sp * 0.018f, 0.18f + sp * 0.062f), Quaternion.Euler(165f, 0f, 0f));
                AddMeshPart(armPivot, "PredatorScythe", oScythe, matWineChitin, new Vector3(side * 0.06f, -0.07f, 0.42f), Quaternion.Euler(54f, side * 6f, 0f));
                // Metallic dark-brass cutting edge rib along scythe spine
                AddMeshPart(armPivot, "ScytheEdge", CreateScytheBladeMesh("Orchid_ScytheEdge", 0.010f, 0.036f, 0.50f), matDarkBrass, new Vector3(side * 0.06f, -0.09f, 0.43f), Quaternion.Euler(54f, side * 6f, 0f));
            }

            // Layered Sharp Overlapping Chitin-Petal Shield Abdomen (sculpted organic flat plates, NOT round spheres!)
            var abdPivot = new GameObject("AbdomenGroup").transform;
            abdPivot.SetParent(visual.transform, false);
            abdPivot.localPosition = new Vector3(0f, 0.08f, -0.03f);
            abdPivot.localRotation = Quaternion.Euler(14f, 0f, 0f);
            float[] aZ = { -0.09f, -0.24f, -0.40f, -0.56f, -0.71f };
            float[] aRx = { 0.145f, 0.225f, 0.255f, 0.195f, 0.110f };
            float[] aRy = { 0.075f, 0.085f, 0.078f, 0.065f, 0.048f };
            for (int i = 0; i < aZ.Length; i++)
            {
                Material segMat = i == 1 || i == 3 ? matAntiqueRose : (i == 4 ? matWineChitin : matBoneIvory);
                AddMeshPart(abdPivot, $"ArmorPlate_{i}", CreateEllipsoidMesh($"Orchid_Abd_{i}", aRx[i], aRy[i], 0.125f, 16, 10), segMat, new Vector3(0f, 0f, aZ[i]), Quaternion.Euler(8f, 0f, 0f));
                // Lateral sharp petal edge fins flaring cleanly off abdomen plates
                if (i == 1 || i == 2)
                {
                    var sideFin = CreateBladeMesh($"Orchid_SideFin_{i}", 0.025f, 0.12f, 0.28f);
                    AddMeshPart(abdPivot, $"FinL_{i}", sideFin, matWineChitin, new Vector3(-aRx[i] * 0.92f, 0.01f, aZ[i]), Quaternion.Euler(0f, -24f, 76f));
                    AddMeshPart(abdPivot, $"FinR_{i}", sideFin, matWineChitin, new Vector3(aRx[i] * 0.92f, 0.01f, aZ[i]), Quaternion.Euler(0f, 24f, -76f));
                }
            }
            AddMeshPart(abdPivot, "DorsalKeel", CreateBladeMesh("Orchid_AbdSpine", 0.028f, 0.075f, 0.62f), matDarkBrass, new Vector3(0f, 0.085f, -0.37f), Quaternion.identity);
            var tailSpike = CreateScytheBladeMesh("Orchid_TailSpike", 0.015f, 0.055f, 0.28f);
            AddMeshPart(abdPivot, "TailBlade_L", tailSpike, matWineChitin, new Vector3(-0.08f, 0.03f, -0.74f), Quaternion.Euler(14f, 152f, 10f));
            AddMeshPart(abdPivot, "TailBlade_R", tailSpike, matWineChitin, new Vector3(0.08f, 0.03f, -0.74f), Quaternion.Euler(14f, -152f, -10f));

            // Smoky Veined Translucent Predator Wings
            var oWingMesh = CreateWingMesh("Orchid_Wing", 0.90f, 0.28f);
            for (int side = -1; side <= 1; side += 2)
            {
                var wp = new GameObject($"OrchidWing_{(side < 0 ? "L" : "R")}").transform;
                wp.SetParent(visual.transform, false);
                wp.localPosition = new Vector3(side * 0.09f, 0.19f, 0.05f);
                wp.localRotation = Quaternion.Euler(12f, side * -58f, side * 14f);
                var wg = AddMeshPart(wp, "PetalWing", oWingMesh, matWing, Vector3.zero, Quaternion.identity);
                if (side < 0) wg.transform.localScale = new Vector3(-1f, 1f, 1f);
                joints.Add(wp);
            }

            // 4 Slender Razor-Jointed Walking Legs with Sharp Tapered Leaf-Blade Femur Shields (NOT fat pink balloons!)
            AddMantisWalkingLegs(visual.transform, joints, "Orchid", matWineChitin, matDarkBrass, matAntiqueRose, true);

            AttachInsectMotion(root, visual.transform, joints, false, 8f);
            SavePrefab(root, OrchidMantisBossPrefabPath);
        }

        // =========================================================================
        // 8. BOSS: CHUỒN CHUỒN BÃO NGỌC (Enemy_EmeraldDragonflyBoss) — Iridescent Sapphire-Emerald Aerial Predator!
        //    Native +Z HEAD-FORWARD, +Y DORSAL-UP orientation (NEVER faces backwards!)
        // =========================================================================
        static void BuildDragonflyBossPrefab()
        {
            var matEmerald = MakePbrMat("Drag_IridescentEmerald", new Color(0.06f, 0.56f, 0.44f), 0.62f, 0.84f);
            var matSapphire = MakePbrMat("Drag_DeepSapphire", new Color(0.05f, 0.22f, 0.34f), 0.58f, 0.78f);
            var matCyanGlow = MakePbrMat("Drag_StormCyan", new Color(0.18f, 0.96f, 0.86f), 0.25f, 0.92f, new Color(0.10f, 0.86f, 0.74f) * 1.15f);
            var matGoldSpar = MakePbrMat("Drag_GoldTrim", new Color(0.86f, 0.68f, 0.22f), 0.72f, 0.80f);
            var matEye = MakePbrMat("Drag_JewelEye", new Color(0.12f, 1.0f, 0.78f), 0.20f, 0.96f, new Color(0.08f, 0.92f, 0.68f) * 1.1f);
            var matWing = MakeWingMat("Drag_CrystalWing", new Color(0.54f, 0.98f, 0.92f, 0.42f));

            var root = new GameObject("Enemy_EmeraldDragonflyBoss");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var joints = new List<Transform>();

            // Iconic Wrap-Around Dragonfly Helmet Head (+Z = +0.52) with Huge Iridescent Compound Eyes!
            AddMeshPart(visual.transform, "HeadCore", CreateEllipsoidMesh("Drag_Head", 0.16f, 0.145f, 0.15f, 16, 12), matSapphire, new Vector3(0f, 0.06f, 0.50f), Quaternion.identity);
            var dEye = CreateEllipsoidMesh("Drag_Eye", 0.115f, 0.135f, 0.115f, 16, 12);
            AddMeshPart(visual.transform, "CompoundEye_L", dEye, matEye, new Vector3(-0.115f, 0.085f, 0.535f), Quaternion.Euler(0f, -14f, 10f));
            AddMeshPart(visual.transform, "CompoundEye_R", dEye, matEye, new Vector3(0.115f, 0.085f, 0.535f), Quaternion.Euler(0f, 14f, -10f));
            AddMeshPart(visual.transform, "FronsCrest", CreateBladeMesh("Drag_Frons", 0.045f, 0.085f, 0.18f), matGoldSpar, new Vector3(0f, 0.18f, 0.48f), Quaternion.Euler(-22f, 0f, 0f));
            AddMandibles(visual.transform, joints, "Drag", matSapphire, new Vector3(0.06f, -0.05f, 0.61f), 0.13f);
            AddAntennae(visual.transform, joints, "Drag", matGoldSpar, new Vector3(0.045f, 0.16f, 0.61f), 0.16f);

            // Muscular Metallic Aerodynamic Dragonfly Thorax (+Z = +0.18) with Dual Dorsal Gale Fins
            AddMeshPart(visual.transform, "Thorax", CreateEllipsoidMesh("Drag_Thorax", 0.20f, 0.19f, 0.27f, 18, 14), matEmerald, new Vector3(0f, 0.07f, 0.18f), Quaternion.Euler(-10f, 0f, 0f));
            AddMeshPart(visual.transform, "ThoraxArmor", CreateEllipsoidMesh("Drag_ThoraxPlate", 0.155f, 0.10f, 0.22f, 14, 10), matSapphire, new Vector3(0f, 0.19f, 0.16f), Quaternion.Euler(-10f, 0f, 0f));
            AddMeshPart(visual.transform, "GaleCrest", CreateBladeMesh("Drag_GaleCrest", 0.032f, 0.12f, 0.36f), matCyanGlow, new Vector3(0f, 0.27f, 0.14f), Quaternion.identity);

            // Signature 4 WIDE OUTSTRETCHED CRYSTAL DRAGONFLY WINGS with Golden Leading-Edge Spars & Wingtip Marks!
            var foreWingMesh = CreateWingMesh("Drag_ForeWing", 1.18f, 0.24f);
            var hindWingMesh = CreateWingMesh("Drag_HindWing", 1.06f, 0.28f);
            var sparMesh = CreateTaperedConeMesh("Drag_WingSpar", 0.015f, 0.004f, 1.08f, 8);
            var stigmaMesh = CreateEllipsoidMesh("Drag_Stigma", 0.075f, 0.008f, 0.032f, 10, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                // Forewing
                var fw = new GameObject($"ForeWing_{tag}").transform;
                fw.SetParent(visual.transform, false);
                fw.localPosition = new Vector3(side * 0.15f, 0.21f, 0.24f);
                fw.localRotation = Quaternion.Euler(4f, side * -8f, side * 8f);
                var fwm = AddMeshPart(fw, "Membrane", foreWingMesh, matWing, Vector3.zero, Quaternion.identity);
                if (side < 0) fwm.transform.localScale = new Vector3(-1f, 1f, 1f);
                AddMeshPart(fw, "LeadingSpar", sparMesh, matGoldSpar, new Vector3(side * 0.54f, 0.006f, 0.055f), Quaternion.Euler(0f, 0f, -side * 90f));
                AddMeshPart(fw, "Pterostigma", stigmaMesh, matCyanGlow, new Vector3(side * 0.92f, 0.008f, 0.048f), Quaternion.identity);
                joints.Add(fw);

                // Hindwing (slightly wider & swept gently back)
                var hw = new GameObject($"HindWing_{tag}").transform;
                hw.SetParent(visual.transform, false);
                hw.localPosition = new Vector3(side * 0.15f, 0.19f, 0.06f);
                hw.localRotation = Quaternion.Euler(2f, side * 14f, side * 3f);
                var hwm = AddMeshPart(hw, "Membrane", hindWingMesh, matWing, Vector3.zero, Quaternion.identity);
                if (side < 0) hwm.transform.localScale = new Vector3(-1f, 1f, 1f);
                AddMeshPart(hw, "LeadingSpar", sparMesh, matGoldSpar, new Vector3(side * 0.48f, 0.006f, 0.052f), Quaternion.Euler(0f, 0f, -side * 90f));
                AddMeshPart(hw, "Pterostigma", stigmaMesh, matCyanGlow, new Vector3(side * 0.84f, 0.008f, 0.045f), Quaternion.identity);
                joints.Add(hw);
            }

            // Iconic Long, Graceful 7-Segment Articulated Dragonfly Tail extending rearward along -Z!
            var tailPivot = new GameObject("DragonflyTail").transform;
            tailPivot.SetParent(visual.transform, false);
            tailPivot.localPosition = new Vector3(0f, 0.04f, -0.06f);
            tailPivot.localRotation = Quaternion.Euler(3f, 0f, 0f);
            float[] tZ = { -0.07f, -0.22f, -0.38f, -0.54f, -0.70f, -0.85f, -0.99f };
            float[] tR = { 0.115f, 0.095f, 0.082f, 0.076f, 0.072f, 0.068f, 0.056f };
            for (int i = 0; i < tZ.Length; i++)
            {
                Material sm = i % 2 == 0 ? matEmerald : matSapphire;
                AddMeshPart(tailPivot, $"TailSeg_{i}", CreateEllipsoidMesh($"Drag_TailSeg_{i}", tR[i], tR[i] * 0.92f, 0.098f, 14, 10), sm, new Vector3(0f, 0f, tZ[i]), Quaternion.identity);
                if (i == 1 || i == 3 || i == 5)
                    AddMeshPart(tailPivot, $"StormRing_{i}", CreateEllipsoidMesh($"Drag_Ring_{i}", tR[i] * 1.12f, tR[i] * 1.05f, 0.028f, 14, 8), matCyanGlow, new Vector3(0f, 0f, tZ[i] - 0.05f), Quaternion.identity);
            }
            // Twin swept aerodynamic tail clasper blades at rear tip (-Z = -1.12)
            var clasper = CreateBladeMesh("Drag_Clasper", 0.022f, 0.042f, 0.22f);
            AddMeshPart(tailPivot, "Clasper_L", clasper, matGoldSpar, new Vector3(-0.042f, 0.01f, -1.10f), Quaternion.Euler(0f, -18f, 14f));
            AddMeshPart(tailPivot, "Clasper_R", clasper, matGoldSpar, new Vector3(0.042f, 0.01f, -1.10f), Quaternion.Euler(0f, 18f, -14f));

            // 6 Tucked Aerial Hunter Legs beneath thorax
            AddSixLegs(visual.transform, joints, "Drag", matSapphire, 0.13f, -0.08f, 0.26f);

            AttachInsectMotion(root, visual.transform, joints, true, 22f);
            SavePrefab(root, DragonflyBossPrefabPath);
        }

        static void AddMantisWalkingLegs(Transform parent, List<Transform> joints, string key, Material upperMat, Material lowerMat, Material petalLobeMat, bool withOrchidPetals)
        {
            var upperMesh = CreateTaperedConeMesh(key + "_WalkUpper", 0.024f, 0.016f, 0.36f, 8);
            var lowerMesh = CreateTaperedConeMesh(key + "_WalkLower", 0.016f, 0.006f, 0.44f, 8);
            Mesh petalFinMesh = withOrchidPetals ? CreateWingMesh(key + "_LegLeafFin", 0.28f, 0.14f) : null;

            float[] zOffsets = { -0.02f, -0.26f };
            float[] yawSpread = { 22f, -32f };
            for (int row = 0; row < 2; row++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var legPivot = new GameObject($"WalkLeg_{row}_{(side < 0 ? "L" : "R")}").transform;
                    legPivot.SetParent(parent, false);
                    legPivot.localPosition = new Vector3(side * 0.10f, 0.02f, zOffsets[row]);
                    legPivot.localRotation = Quaternion.Euler(0f, side * yawSpread[row], 0f);
                    joints.Add(legPivot);

                    // Slender angular femur angled up-outward
                    AddMeshPart(legPivot, "Femur", upperMesh, upperMat, new Vector3(side * 0.14f, 0.03f, 0f), Quaternion.Euler(0f, 0f, -side * 72f));
                    // Razor-thin organic botanical leaf-fin shield on femur (sharp & realistic, NEVER chunky!)
                    if (withOrchidPetals && petalFinMesh != null && petalLobeMat != null)
                    {
                        var fin = AddMeshPart(legPivot, "LeafFin", petalFinMesh, petalLobeMat, new Vector3(side * 0.04f, 0.01f, -0.01f), Quaternion.Euler(35f, side * 12f, -side * 12f));
                        if (side < 0) fin.transform.localScale = new Vector3(-1f, 1f, 1f);
                    }
                    // Needle-slender lower tibia extending to ground
                    AddMeshPart(legPivot, "Tibia", lowerMesh, lowerMat, new Vector3(side * 0.31f, -0.16f, -0.02f), Quaternion.Euler(0f, 0f, side * 14f));
                }
            }
        }

        static GameObject AddMeshPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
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

        // =========================================================================
        // Procedural Saved Meshes (Clean normals, UVs, zero runtime allocations)
        // =========================================================================
        static Mesh SaveMeshAsset(Mesh mesh, string key)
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
            return SaveMeshAsset(m, key);
        }

        static Mesh CreateTaperedConeMesh(string key, float rBot, float rTop, float height, int segs)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float half = height * 0.5f;
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                verts.Add(new Vector3(rBot * ca, -half, rBot * sa));
                verts.Add(new Vector3(rTop * ca, half, rTop * sa));
            }
            for (int i = 0; i < segs; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
            int tipCenter = verts.Count;
            verts.Add(new Vector3(0f, half + rTop * 0.5f, 0f));
            for (int i = 0; i < segs; i++) { tris.Add(i * 2 + 1); tris.Add(tipCenter); tris.Add((i + 1) * 2 + 1); }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, key);
        }

        // Smooth curved tapered stinger running strictly from Z=0 rearward to Z=-length (fused cleanly into abdomen rear pole!)
        static Mesh CreateCurvedStingerMesh(string key, float rBase, float rTip, float length, float droopY, int segs)
        {
            const int rings = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;
                float rad = Mathf.Lerp(rBase, rTip, Mathf.Pow(u, 0.85f));
                float z = -u * length;
                float y = droopY * (u * u);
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
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, key);
        }

        // Wing mesh extending along +X (mirror X=-1 for Left wing) with teardrop oval contour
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
                // Double-sided triangles
                tris.Add(l0); tris.Add(t0); tris.Add(l1);
                tris.Add(t0); tris.Add(t1); tris.Add(l1);
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, key);
        }

        static Mesh CreateBladeMesh(string key, float w, float h, float len)
        {
            var m = new Mesh { name = key };
            m.vertices = new[]
            {
                new Vector3(0f, 0f, len * 0.5f),
                new Vector3(0f, h, -len * 0.25f),
                new Vector3(0f, 0f, -len * 0.5f),
                new Vector3(-w, h * 0.35f, 0f),
                new Vector3(w, h * 0.35f, 0f)
            };
            m.triangles = new[]
            {
                0, 1, 4,  1, 2, 4,  0, 4, 2,
                0, 3, 1,  1, 3, 2,  0, 2, 3
            };
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, key);
        }

        static Mesh CreateScytheBladeMesh(string key, float thick, float width, float len)
        {
            const int segs = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float z = u * len;
                float curveY = -0.11f * u * u;
                float w = width * Mathf.Sin(Mathf.Pow(u, 0.55f) * Mathf.PI * 0.92f + 0.12f);
                float t = thick * (1f - u * 0.78f);
                verts.Add(new Vector3(0f, curveY + w * 0.5f, z));
                verts.Add(new Vector3(t, curveY, z));
                verts.Add(new Vector3(0f, curveY - w * 0.5f, z));
                verts.Add(new Vector3(-t, curveY, z));
            }
            for (int i = 0; i < segs; i++)
            {
                int r0 = i * 4, r1 = r0 + 4;
                for (int k = 0; k < 4; k++)
                {
                    int k1 = (k + 1) % 4;
                    tris.Add(r0 + k); tris.Add(r1 + k); tris.Add(r0 + k1);
                    tris.Add(r0 + k1); tris.Add(r1 + k); tris.Add(r1 + k1);
                }
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, key);
        }

        // =========================================================================
        // Saved URP/Lit PBR Materials (Zero Default-Material!)
        // =========================================================================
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
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.65f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
