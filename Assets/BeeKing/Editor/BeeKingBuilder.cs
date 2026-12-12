using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using FlowerKingdom.Audio;
using BeeKing.Data;
using BeeKing.Presentation;
using BeeKing.UI;

namespace BeeKing.Editor
{
    public static class BeeKingBuilder
    {
        public const string ScenePath = "Assets/Scenes/BeeKingMain.unity";
        const string FontsDir = "Assets/BeeKing/UI/Fonts";
        const string PrefabsDir = "Assets/BeeKing/Prefabs";

        [MenuItem("Flower Kingdom/9 - Build & Verify BeeKing Game")]
        public static void BuildAndVerifyAll()
        {
            BuildAll();
            BeeKingChecks.RunAllAndCapture();
        }

        [MenuItem("Flower Kingdom/9A - Build BeeKing Main Scene")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PrefabsDir);
            Directory.CreateDirectory(FontsDir);

            var pcRp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pcRp) GraphicsSettings.defaultRenderPipeline = pcRp;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.productName = "Vương Quốc Mùa Hoa";
            SetEditorGameViewToLandscape();

            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            var fontRegular = BuildDynamicFontAsset(FontsDir + "/BeeKing-Regular.ttf", FontsDir + "/BeeKing-Regular SDF.asset");
            var fontBold = BuildDynamicFontAsset(FontsDir + "/BeeKing-Bold.ttf", FontsDir + "/BeeKing-Bold SDF.asset");

            BeeKingIconGenerator.GenerateAll();
            BeeKingBespokeBeeBuilder.BuildAllBespokeBees();
            BeeKingBespokeEnemyAndCoreBuilder.BuildAllEnemiesAndCores();
            BeeKingBespokeEnvBuilder.BuildAllEnvironmentPrefabs();

            bool needPrefabs = !AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HiveSection/Generated/Art/TrunkSection.prefab") ||
                               !AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlowerKingdom/Generated/Prefabs/Bee_Worker.prefab") ||
                               !AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JungleColony/Generated/Prefabs/CreekPool.prefab");
            if (needPrefabs)
            {
                ReimportFolder("Assets/FlowerKingdom/OriginalBees");
                ReimportFolder("Assets/FlowerKingdom/Textures");
                ReimportFolder("Assets/FlowerKingdomAudio/Resources/ColonyAudio");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                HiveSectionBuilder.Create();
            }
            else
            {
                HiveSectionChecks.Run();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.60f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.43f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.20f, 0.14f);

            var rootGo = new GameObject("BeeKingGame");
            var controller = rootGo.AddComponent<BeeKingGameController>();

            var registry = rootGo.AddComponent<BeeKingAssetRegistry>();
            WireAssetRegistry(registry);
            controller.Registry = registry;

            int worldMask = ~(1 << 5);

            var hiveCamGo = new GameObject("HiveCamera");
            hiveCamGo.transform.SetParent(rootGo.transform, false);
            var hiveCam = hiveCamGo.AddComponent<Camera>();
            hiveCam.clearFlags = CameraClearFlags.SolidColor;
            hiveCam.backgroundColor = new Color(0.11f, 0.085f, 0.065f);
            hiveCam.rect = new Rect(0f, 0f, 1f, 1f);
            hiveCam.orthographic = true; hiveCam.orthographicSize = 5.4f;
            hiveCam.cullingMask = worldMask; hiveCam.depth = 0;
            hiveCamGo.tag = "MainCamera";
            hiveCamGo.AddComponent<AudioListener>();
            hiveCamGo.AddComponent<UniversalAdditionalCameraData>().renderType = CameraRenderType.Base;
            controller.HiveCamera = hiveCam;

            var valleyCamGo = new GameObject("ValleyCamera");
            valleyCamGo.transform.SetParent(rootGo.transform, false);
            var valleyCam = valleyCamGo.AddComponent<Camera>();
            valleyCam.clearFlags = CameraClearFlags.SolidColor;
            valleyCam.backgroundColor = new Color(0.12f, 0.22f, 0.16f);
            valleyCam.rect = new Rect(0f, 0f, 1f, 1f);
            valleyCam.orthographic = true; valleyCam.orthographicSize = 12.5f;
            valleyCam.cullingMask = worldMask; valleyCam.depth = 0; valleyCam.enabled = false;
            valleyCamGo.AddComponent<UniversalAdditionalCameraData>().renderType = CameraRenderType.Base;
            controller.ValleyCamera = valleyCam;

            var battleCamGo = new GameObject("BattleCamera");
            battleCamGo.transform.SetParent(rootGo.transform, false);
            var battleCam = battleCamGo.AddComponent<Camera>();
            battleCam.clearFlags = CameraClearFlags.SolidColor;
            battleCam.backgroundColor = new Color(0.14f, 0.20f, 0.14f);
            battleCam.rect = new Rect(0f, 0f, 1f, 1f);
            battleCam.fieldOfView = 38f;
            battleCam.cullingMask = worldMask; battleCam.depth = 0; battleCam.enabled = false;
            battleCamGo.AddComponent<UniversalAdditionalCameraData>().renderType = CameraRenderType.Base;
            controller.BattleCamera = battleCam;

            var hiveViewGo = new GameObject("HiveCutawayView");
            hiveViewGo.transform.SetParent(rootGo.transform, false);
            hiveViewGo.transform.position = new Vector3(0f, 250f, 0f);
            controller.HiveView = hiveViewGo.AddComponent<HiveCutawayWorldView>();

            var valleyViewGo = new GameObject("TerritoryValleyView");
            valleyViewGo.transform.SetParent(rootGo.transform, false);
            controller.ValleyView = valleyViewGo.AddComponent<TerritoryValleyWorldView>();

            var arenaViewGo = new GameObject("CombatArenaView");
            arenaViewGo.transform.SetParent(rootGo.transform, false);
            controller.ArenaView = arenaViewGo.AddComponent<CombatArenaWorldView>();

            var ttGo = new GameObject("MacroTurntableView");
            ttGo.transform.SetParent(rootGo.transform, false);
            controller.Turntable = ttGo.AddComponent<MacroBeeTurntableView>();

            var audioGo = new GameObject("AudioSystem");
            audioGo.transform.SetParent(rootGo.transform, false);
            var cs = audioGo.AddComponent<ColonySound>();
            var audioBridge = audioGo.AddComponent<BeeKingAudioBridge>();
            audioBridge.colonySound = cs;
            controller.Audio = audioBridge;
            controller.Juice = rootGo.AddComponent<BeeKingJuiceSystem>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var icons = rootGo.AddComponent<BeeKingIcons>();
            WireIcons(icons, fontRegular, fontBold);

            var hud = BuildLandscapeHUD(rootGo.transform, icons, out var canvas);
            controller.Hud = hud;
            controller.UiCanvas = canvas;
            controller.IntroPlayer = controller.gameObject.AddComponent<BeeKingIntroPlayer>();
            string[] introArtPaths =
            {
                "Assets/BeeKing/Intro/intro_01_lush_forest.jpg",
                "Assets/BeeKing/Intro/intro_02_polluted_water.jpg",
                "Assets/BeeKing/Intro/intro_03_mutated_insects.jpg",
                "Assets/BeeKing/Intro/intro_04_devastated_forest.jpg",
                "Assets/BeeKing/Intro/intro_05_pure_sapling.jpg",
                "Assets/BeeKing/Intro/intro_06_bee_awakening.jpg"
            };
            var introTexList = new System.Collections.Generic.List<Texture2D>();
            foreach (var ap in introArtPaths)
            {
                if (AssetImporter.GetAtPath(ap) is TextureImporter ti)
                {
                    bool dirty = false;
                    if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; dirty = true; }
                    if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                    if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                    if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; dirty = true; }
                    if (dirty) ti.SaveAndReimport();
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ap);
                if (tex) introTexList.Add(tex);
            }
            controller.IntroArtworks = introTexList.ToArray();
            controller.IntroAudioClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BeeKing/Intro/BeeKingIntroAudio.ogg");

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("BeeKingMain Landscape 1920x1080 scene built and saved at " + ScenePath);
        }

        public static void SetEditorGameViewToLandscape()
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var gvType = asm.GetType("UnityEditor.GameView");
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                if (gvType == null || sizesType == null) return;
                var gv = EditorWindow.GetWindow(gvType, false, null, false);
                var prop = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (gv != null && prop != null)
                {
                    // Find or add a 16:9 Landscape size (index 1 or 2 usually 16:9 Aspect or 1920x1080)
                    var groupProp = gvType.GetProperty("currentGroup", BindingFlags.Instance | BindingFlags.NonPublic);
                    var group = groupProp?.GetValue(gv);
                    if (group != null)
                    {
                        var getTotalCount = group.GetType().GetMethod("GetTotalCount");
                        var getGameViewSize = group.GetType().GetMethod("GetGameViewSize");
                        int total = (int)getTotalCount.Invoke(group, null);
                        for (int i = 0; i < total; i++)
                        {
                            var sz = getGameViewSize.Invoke(group, new object[] { i });
                            int w = (int)sz.GetType().GetProperty("width").GetValue(sz);
                            int h = (int)sz.GetType().GetProperty("height").GetValue(sz);
                            if (w > h && (w == 1920 || (w == 16 && h == 9) || w == 1280))
                            {
                                prop.SetValue(gv, i);
                                gv.Repaint();
                                return;
                            }
                        }
                    }
                    prop.SetValue(gv, 1);
                    gv.Repaint();
                }
            }
            catch { }
        }

        static void ReimportFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                AssetDatabase.ImportAsset(folder, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        }

        const string PrewarmVi =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "·×−+½" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊị" +
            "ỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

        static void DisableClearDynamicDataOnBuild(TMP_FontAsset fa)
        {
            if (!fa) return;
            var so = new SerializedObject(fa);
            var prop = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (prop != null) { prop.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static TMP_FontAsset BuildDynamicFontAsset(string ttfPath, string outAssetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath);
            if (existing != null)
            {
                bool invalidAtlas = existing.atlasTexture == null || existing.atlasTexture.width < 512 || existing.characterTable == null || existing.characterTable.Count < 50;
                if (invalidAtlas) { AssetDatabase.DeleteAsset(outAssetPath); existing = null; }
                else
                {
                    existing.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    existing.isMultiAtlasTexturesEnabled = true;
                    DisableClearDynamicDataOnBuild(existing);
                    existing.TryAddCharacters(PrewarmVi, out _);
                    EditorUtility.SetDirty(existing);
                    if (existing.atlasTexture) EditorUtility.SetDirty(existing.atlasTexture);
                    if (existing.material) EditorUtility.SetDirty(existing.material);
                    return existing;
                }
            }
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (!font) throw new InvalidOperationException("Missing font at " + ttfPath);
            var fa = TMP_FontAsset.CreateFontAsset(font, 44, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.isMultiAtlasTexturesEnabled = true;
            DisableClearDynamicDataOnBuild(fa);
            AssetDatabase.CreateAsset(fa, outAssetPath);
            if (fa.atlasTextures != null)
                foreach (var tex in fa.atlasTextures) if (tex) { tex.name = Path.GetFileNameWithoutExtension(outAssetPath) + "_Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
            if (fa.material) { fa.material.name = Path.GetFileNameWithoutExtension(outAssetPath) + "_Mat"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            fa.TryAddCharacters(PrewarmVi, out _);
            EditorUtility.SetDirty(fa);
            if (fa.atlasTexture) EditorUtility.SetDirty(fa.atlasTexture);
            if (fa.material) EditorUtility.SetDirty(fa.material);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static void WireAssetRegistry(BeeKingAssetRegistry r)
        {
            const string fk = "Assets/FlowerKingdom/Generated/Prefabs/";
            const string hs = "Assets/HiveSection/Generated/Art/";
            const string jc = "Assets/JungleColony/Generated/Prefabs/";

            r.trunkSectionPrefab = LoadPrefab(hs + "TrunkSection.prefab");
            r.combCellPrefab = LoadPrefab(hs + "CombCell.prefab");
            r.broodStagePrefabs = new[] { LoadPrefab(hs + "EggCluster.prefab"), LoadPrefab(hs + "CurledLarva.prefab"), LoadPrefab(hs + "CappedBrood.prefab"), LoadPrefab(hs + "EmergingBee.prefab") };

            string[] roomNames = { "QueenChamber", "WaxWorkshop", "BroodChamber", "HoneyPollenStorage", "DanceFloor", "GuardStation", "MutationInstitute", "YoungQueenChamber" };
            var activeList = roomNames.Select(n => LoadPrefab(fk + n + "_Active.prefab")).ToList();
            var buildList = roomNames.Select(n => LoadPrefab(fk + n + "_Building.prefab")).ToList();
            activeList.Add(LoadPrefab(fk + "BroodChamber_Active.prefab") ?? r.combCellPrefab);     // 9: BeeQuarters
            activeList.Add(LoadPrefab(fk + "HoneyPollenStorage_Active.prefab") ?? r.combCellPrefab); // 10: HealingChamber
            buildList.Add(LoadPrefab(fk + "BroodChamber_Building.prefab") ?? r.combCellPrefab);
            buildList.Add(LoadPrefab(fk + "HoneyPollenStorage_Building.prefab") ?? r.combCellPrefab);
            r.roomActivePrefabs = activeList.ToArray();
            r.roomBuildingPrefabs = buildList.ToArray();

            r.beePrefabs = new[]
            {
                LoadPrefab(fk + "Bee_Worker.prefab"),
                LoadPrefab(fk + "Bee_Scout.prefab"),
                LoadPrefab(fk + "Bee_Guard.prefab"),
                LoadPrefab(fk + "Bee_Queen.prefab"),
                LoadPrefab(BeeKingBespokeBeeBuilder.VenomSpitterPrefabPath),
                LoadPrefab(BeeKingBespokeBeeBuilder.ArmorTankPrefabPath),
                LoadPrefab(BeeKingBespokeBeeBuilder.WindAssassinPrefabPath),
                LoadPrefab(BeeKingBespokeBeeBuilder.PollenMagePrefabPath)
            };
            string[] mutNames = { "LargePollenBasket", "ExpandedHoneyCrop", "SilkPollen", "WindWings", "MistAntennae", "DurableWings", "WaxArmor", "VibrationWings", "PollenShield" };
            r.mutationPrefabs = mutNames.Select(n => LoadPrefab(fk + n + ".prefab")).ToArray();

            r.enemyPrefabs = new[]
            {
                LoadPrefab(fk + "Ant_Raider.prefab"),
                LoadPrefab(fk + "Spider_Ambusher.prefab"),
                LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.HornetHunterPrefabPath) ?? LoadPrefab(fk + "Hornet_Hunter.prefab"),
                LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.BeetleSoldierPrefabPath) ?? LoadPrefab(fk + "StagBeetle_Tank.prefab"),
                LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.HornetBossPrefabPath) ?? LoadPrefab(fk + "Hornet_Boss.prefab")
            };
            r.antQueenPrefab = LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.AntQueenBossPrefabPath);
            r.spiderQueenPrefab = LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.SpiderQueenBossPrefabPath);
            r.stagBeetleBossPrefab = LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.StagBeetleBossPrefabPath);
            r.enemyStrongholdCorePrefab = LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.EnemyStrongholdCorePrefabPath);
            r.playerHiveCorePrefab = LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.PlayerHiveCorePrefabPath);

            r.wildflowerStages = LoadBespokeFlowerTriplet(fk, "Wildflower");
            r.pumpkinStages = LoadBespokeFlowerTriplet(fk, "Pumpkin");
            r.longanStages = LoadBespokeFlowerTriplet(fk, "Longan");
            r.pomeloStages = LoadBespokeFlowerTriplet(fk, "Pomelo");
            r.lycheeStages = LoadBespokeFlowerTriplet(fk, "Lychee");

            r.motherTreePrefab = LoadPrefab(BeeKingBespokeEnvBuilder.MotherTreePath) ?? LoadPrefab(fk + "MotherTree_Hollow.prefab");
            r.honeycombClusterPrefab = LoadPrefab(fk + "Honeycomb_SevenCells.prefab");
            r.gardenTreePrefab = LoadPrefab(BeeKingBespokeEnvBuilder.OrchardTreePath) ?? LoadPrefab(fk + "Garden_Tree.prefab");
            r.gardenTrellisPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.WoodenTrellisPath) ?? LoadPrefab(fk + "Garden_Trellis.prefab");
            r.gardenDitchPrefab = LoadPrefab(fk + "Garden_Ditch.prefab");
            r.creekPoolPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.CreekPoolPath) ?? LoadPrefab(jc + "CreekPool.prefab");
            r.silkGatePrefab = LoadPrefab(jc + "SilkGate.prefab");
            r.rivalForagerPrefab = LoadPrefab(BeeKingBespokeBeeBuilder.RivalForestBeePrefabPath) ?? LoadPrefab(jc + "RivalForager.prefab");
            r.rivalSentinelPrefab = LoadPrefab(BeeKingBespokeBeeBuilder.RivalForestBeePrefabPath) ?? LoadPrefab(jc + "RivalSentinel.prefab");
            r.broadCanopyPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.ForestLushTreePath) ?? LoadPrefab(jc + "BroadCanopy.prefab");
            r.birdNestFernPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.FernClusterPath) ?? LoadPrefab(jc + "BirdNestFern.prefab");
            r.mossBoulderPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.MossBoulderPath) ?? LoadPrefab(jc + "MossBoulder.prefab");
            r.wildGingerPrefab = LoadPrefab(jc + "WildGinger.prefab");
            r.leafLitterPrefab = LoadPrefab(jc + "LeafLitter.prefab");
            r.waxBorerPrefab = LoadPrefab(BeeKingBespokeEnemyAndCoreBuilder.WaxBorerPrefabPath) ?? LoadPrefab(jc + "WaxBorer.prefab");
            r.mantisSoldierPrefab = LoadPrefab(BeeKingBespokeBeeBuilder.MantisSoldierPrefabPath) ?? LoadPrefab(jc + "OrchidMantis.prefab");
            r.orchidMantisPrefab = LoadPrefab(BeeKingBespokeBeeBuilder.OrchidMantisBossPrefabPath) ?? LoadPrefab(jc + "OrchidMantis.prefab");
            r.dragonflyPrefab = LoadPrefab(BeeKingBespokeBeeBuilder.DragonflyBossPrefabPath) ?? LoadPrefab(jc + "EmeraldDragonfly.prefab");
            r.rottenLogPrefab = LoadPrefab(jc + "RottenLog.prefab");
            r.buttressFigPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.CypressPinePath) ?? LoadPrefab(jc + "ButtressFig.prefab");
            r.mountainPeakPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.MountainPeakPath);
            r.cliffRidgePrefab = LoadPrefab(BeeKingBespokeEnvBuilder.CliffRidgePath);
            r.lushGrassPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.LushGrassPath);
            r.riverReedsPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.RiverReedsPath);
            r.waterLilyPrefab = LoadPrefab(BeeKingBespokeEnvBuilder.WaterLilyPath);
            r.soilMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/FlowerKingdom/Generated/Materials/soil.mat");

            r.dangerRingTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FlowerKingdom/VFX/DangerRing.png");
            r.shieldRingTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FlowerKingdom/VFX/ShieldRing.png");
            r.silkWebTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FlowerKingdom/VFX/SilkWeb.png");
            r.routeDotTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FlowerKingdom/VFX/RouteDot.png");
            r.pollenGlowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FlowerKingdom/VFX/PollenGlow.png");
            r.wingPulseTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FlowerKingdom/VFX/WingPulse.png");
        }

        static GameObject[] LoadBespokeFlowerTriplet(string fk, string stem) => new[]
        {
            LoadPrefab(BeeKingBespokeEnvBuilder.GetFlowerStagePath(stem, 0)) ?? LoadPrefab(fk + stem + "_Bud.prefab"),
            LoadPrefab(BeeKingBespokeEnvBuilder.GetFlowerStagePath(stem, 1)) ?? LoadPrefab(fk + stem + "_Bloom.prefab"),
            LoadPrefab(BeeKingBespokeEnvBuilder.GetFlowerStagePath(stem, 2)) ?? LoadPrefab(fk + stem + "_Wilt.prefab")
        };
        static GameObject LoadPrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        static void WireIcons(BeeKingIcons ic, TMP_FontAsset reg, TMP_FontAsset bold)
        {
            string g = BeeKingIconGenerator.OutDir + "/";
            string fk = "Assets/FlowerKingdom/Icons/";
            ic.fontRegular = reg; ic.fontBold = bold;

            ic.frameChitinPanel = LoadSprite(g + "Frame_ChitinPanel.png");
            ic.frameAmberCard = LoadSprite(g + "Frame_AmberCard.png");
            ic.frameGoldButton = LoadSprite(g + "Frame_GoldButton.png");
            ic.frameMossButton = LoadSprite(g + "Frame_MossButton.png");
            ic.frameDangerBanner = LoadSprite(g + "Frame_DangerBanner.png");
            ic.hexBadge = LoadSprite(g + "Icon_HexBadge.png");

            ic.iconNectar = LoadSprite(g + "Icon_Nectar.png");
            ic.iconPollen = LoadSprite(g + "Icon_Pollen.png");
            ic.iconWax = LoadSprite(g + "Icon_Wax.png");
            ic.iconMark = LoadSprite(g + "Icon_AdaptationMark.png");

            ic.iconQueen = LoadSprite(g + "Icon_Role_Queen.png");
            ic.iconWorker = LoadSprite(g + "Icon_Role_Worker.png");
            ic.iconScout = LoadSprite(g + "Icon_Role_Scout.png");
            ic.iconGuard = LoadSprite(g + "Icon_Role_Guard.png");
            ic.iconSpitter = LoadSprite(g + "Icon_Role_Spitter.png");
            ic.iconYoungQueen = LoadSprite(g + "Icon_Role_YoungQueen.png");

            ic.iconLua = LoadSprite(g + "Icon_Spec_Lua.png");
            ic.iconHoPhach = LoadSprite(g + "Icon_Spec_HoPhach.png");
            ic.iconMam = LoadSprite(g + "Icon_Spec_Mam.png");

            ic.iconCmdShield = LoadSprite(g + "Icon_Cmd_Shield.png");
            ic.iconCmdRetreat = LoadSprite(g + "Icon_Cmd_Retreat.png");
            ic.iconCmdHold = LoadSprite(g + "Icon_Cmd_Hold.png");
            ic.iconCmdReinforce = LoadSprite(g + "Icon_Cmd_Reinforce.png");

            ic.iconHazardAnt = LoadSprite(g + "Icon_Hazard_Ant.png");
            ic.iconHazardSpider = LoadSprite(g + "Icon_Hazard_Spider.png");
            ic.iconHazardHornet = LoadSprite(g + "Icon_Hazard_Hornet.png");
            ic.iconHazardRival = LoadSprite(g + "Icon_Hazard_Rival.png");
            ic.iconHazardBorer = LoadSprite(g + "Icon_Hazard_Borer.png");
            ic.iconHazardBoss = LoadSprite(g + "Icon_Hazard_Boss.png");
            ic.iconMiniBoss = LoadSprite(g + "Icon_MiniBoss.png");

            ic.iconNavHive = LoadSprite(g + "Icon_Nav_Hive.png");
            ic.iconNavValley = LoadSprite(g + "Icon_Nav_Valley.png");
            ic.iconNavSquad = LoadSprite(g + "Icon_Nav_Squad.png");
            ic.iconNavMutation = LoadSprite(g + "Icon_Nav_Mutation.png");
            ic.iconNavHome = LoadSprite(g + "Icon_Nav_Home.png");
            ic.iconNavSettings = LoadSprite(g + "Icon_Nav_Settings.png");
            ic.iconQuest = LoadSprite(g + "Icon_QuestChest.png");
            ic.iconTier = LoadSprite(g + "Icon_TierStack.png");
            ic.iconBattle = LoadSprite(g + "Icon_BattleSwords.png");
            ic.iconRoyalJelly = LoadSprite(g + "Icon_RoyalJelly.png");
            ic.iconQuarters = LoadSprite(g + "Icon_Room_Quarters.png");
            ic.iconHealing = LoadSprite(g + "Icon_Room_Healing.png");
            ic.iconAutoForage = LoadSprite(g + "Icon_AutoForage.png");

            ic.roomIcons = new[]
            {
                ic.hexBadge,
                LoadSprite(fk + "QueenChamber_Active.png") ?? ic.iconQueen,
                LoadSprite(fk + "WaxWorkshop_Active.png") ?? ic.iconWax,
                LoadSprite(fk + "BroodChamber_Active.png") ?? ic.iconWorker,
                LoadSprite(fk + "HoneyPollenStorage_Active.png") ?? ic.iconNectar,
                LoadSprite(fk + "DanceFloor_Active.png") ?? ic.iconNavValley,
                LoadSprite(fk + "GuardStation_Active.png") ?? ic.iconGuard,
                LoadSprite(fk + "MutationInstitute_Active.png") ?? ic.iconMark,
                LoadSprite(fk + "YoungQueenChamber_Active.png") ?? ic.iconYoungQueen,
                ic.iconQuarters ?? ic.iconWorker,
                ic.iconHealing ?? ic.iconRoyalJelly
            };
            ic.mutationIcons = new[] { ic.iconMark, LoadSprite(fk + "LargePollenBasket.png") ?? ic.iconPollen, LoadSprite(fk + "ExpandedHoneyCrop.png") ?? ic.iconNectar, LoadSprite(fk + "SilkPollen.png") ?? ic.iconPollen, LoadSprite(fk + "WindWings.png") ?? ic.iconScout, LoadSprite(fk + "MistAntennae.png") ?? ic.iconScout, LoadSprite(fk + "DurableWings.png") ?? ic.iconScout, LoadSprite(fk + "WaxArmor.png") ?? ic.iconGuard, LoadSprite(fk + "VibrationWings.png") ?? ic.iconGuard, LoadSprite(fk + "PollenShield.png") ?? ic.iconCmdShield };
            ic.blessingIcons = new[]
            {
                LoadSprite(g + "Icon_Blessing_0_VenomChainBurst.png") ?? ic.iconSpitter,
                LoadSprite(g + "Icon_Blessing_1_WaxShieldPollen.png") ?? ic.iconCmdShield,
                LoadSprite(g + "Icon_Blessing_2_AssassinCritReset.png") ?? ic.iconBattle,
                LoadSprite(g + "Icon_Blessing_3_ThornCarapace.png") ?? ic.iconGuard,
                LoadSprite(g + "Icon_Blessing_4_SwiftForager.png") ?? ic.iconAutoForage,
                LoadSprite(g + "Icon_Blessing_5_RoyalFrenzy.png") ?? ic.iconRoyalJelly,
                LoadSprite(g + "Icon_Blessing_6_HiveFortress.png") ?? ic.iconQueen,
                LoadSprite(g + "Icon_Blessing_7_TwinVenomBolt.png") ?? ic.iconSpitter,
                LoadSprite(g + "Icon_Blessing_8_GoldenLarvaBloom.png") ?? ic.iconPollen
            };
        }

        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        static BeeKingHUDController BuildLandscapeHUD(Transform parent, BeeKingIcons icons, out Canvas canvas)
        {
            var canvasGo = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(parent, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var hud = canvasGo.AddComponent<BeeKingHUDController>();
            hud.icons = icons;

            var safeGo = CreateUI("SafeAreaRoot", canvasGo.transform);
            safeGo.AddComponent<SafeAreaFitter>();
            var safeRt = safeGo.GetComponent<RectTransform>();
            StretchFull(safeRt);
            hud.safeRoot = safeRt;

            // World Overlay & HP Bar layers spanning the central 3D stage (clipped cleanly via RectMask2D!)
            var overlayGo = CreateUI("WorldOverlayLayer", safeRt);
            var overlayRt = overlayGo.GetComponent<RectTransform>();
            overlayRt.anchorMin = new Vector2(0.015f, 0.108f); overlayRt.anchorMax = new Vector2(0.688f, 0.895f);
            overlayRt.offsetMin = Vector2.zero; overlayRt.offsetMax = Vector2.zero;
            overlayGo.AddComponent<RectMask2D>();
            hud.worldOverlayLayer = overlayRt;

            var hpLayerGo = CreateUI("WorldHpBarLayer", safeRt);
            var hpLayerRt = hpLayerGo.GetComponent<RectTransform>();
            hpLayerRt.anchorMin = new Vector2(0.015f, 0.108f); hpLayerRt.anchorMax = new Vector2(0.688f, 0.895f);
            hpLayerRt.offsetMin = Vector2.zero; hpLayerRt.offsetMax = Vector2.zero;
            hpLayerGo.AddComponent<RectMask2D>();
            hud.worldHpBarLayer = hpLayerRt;

            // 1. TOP RESOURCE & STATUS BAR (Top 10% across screen)
            var topBar = CreateSlicedPanel("TopBar", safeRt, icons.frameChitinPanel, BeeKingTheme.PanelChitin);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.01f, 0.905f); topRt.anchorMax = new Vector2(0.99f, 0.992f);
            topRt.offsetMin = Vector2.zero; topRt.offsetMax = Vector2.zero;
            hud.topBar = topRt;

            var thl = topBar.AddComponent<HorizontalLayoutGroup>();
            thl.padding = new RectOffset(14, 14, 8, 8); thl.spacing = 8f;
            thl.childAlignment = TextAnchor.MiddleLeft;
            thl.childControlWidth = true; thl.childControlHeight = true; thl.childForceExpandWidth = false;

            for (int i = 0; i < 3; i++)
            {
                var tabBtn = CreateBtn("ColonyTab_" + i, topBar.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, "Tổ Mẹ", icons.fontBold, 17, out var tabLbl);
                tabLbl.textWrappingMode = TextWrappingModes.NoWrap;
                tabLbl.enableAutoSizing = true; tabLbl.fontSizeMin = 12; tabLbl.fontSizeMax = 17;
                var le = tabBtn.gameObject.AddComponent<LayoutElement>(); le.minWidth = 88f; le.preferredWidth = 94f; le.flexibleWidth = 0f;
                hud.colonyTabs[i] = tabBtn; hud.colonyTabLabels[i] = tabLbl;
            }

            hud.btnResNectar = CreateClickableResPill(topBar.transform, icons, icons.iconNectar, BeeKingTheme.NectarGold, "24/80", 122f, out hud.txtNectar);
            hud.btnResPollen = CreateClickableResPill(topBar.transform, icons, icons.iconPollen, BeeKingTheme.PollenSaffron, "10/45", 116f, out hud.txtPollen);
            hud.btnResWax = CreateClickableResPill(topBar.transform, icons, icons.iconWax, BeeKingTheme.BeeswaxCream, "8/36", 112f, out hud.txtWax);
            hud.btnResMarks = CreateClickableResPill(topBar.transform, icons, icons.iconMark, BeeKingTheme.AdaptationJade, "0", 78f, out hud.txtMarks);

            // Center Map / Wave Hazard Status Pill (Single-line debuff indicator ONLY — no Hive HP clutter!)
            var hazPill = CreateSlicedPanel("MapHazardPill", topBar.transform, icons.frameAmberCard, new Color(0.11f, 0.082f, 0.052f, 0.94f));
            var hazLe = hazPill.AddComponent<LayoutElement>(); hazLe.minWidth = 180f; hazLe.flexibleWidth = 1f;
            hud.txtPopulation = CreateTMP("TxtMapHazard", hazPill.transform, icons.fontBold, "Trời Quang · Không có hiệu ứng bất lợi", 15, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Center);
            hud.txtPopulation.textWrappingMode = TextWrappingModes.NoWrap;
            hud.txtPopulation.overflowMode = TextOverflowModes.Ellipsis;
            hud.txtPopulation.enableAutoSizing = true; hud.txtPopulation.fontSizeMin = 12; hud.txtPopulation.fontSizeMax = 15;
            var hTxtRt = hud.txtPopulation.GetComponent<RectTransform>();
            StretchFull(hTxtRt);
            hTxtRt.offsetMin = new Vector2(12f, 2f); hTxtRt.offsetMax = new Vector2(-12f, -2f);

            hud.btnPendingLarvae = CreateBtn("BtnLarvaPool", topBar.transform, icons.frameGoldButton, BeeKingTheme.MossSafe, "Ấu Trùng (2)", icons.fontBold, 16, out hud.txtPendingLarvae);
            hud.txtPendingLarvae.textWrappingMode = TextWrappingModes.NoWrap;
            hud.txtPendingLarvae.enableAutoSizing = true; hud.txtPendingLarvae.fontSizeMin = 12; hud.txtPendingLarvae.fontSizeMax = 16;
            var larLe = hud.btnPendingLarvae.gameObject.AddComponent<LayoutElement>(); larLe.minWidth = 136f; larLe.preferredWidth = 142f; larLe.flexibleWidth = 0f;

            hud.btnHelpGuide = CreateBtn("BtnHelp", topBar.transform, icons.frameGoldButton, BeeKingTheme.CardSurface, "?", icons.fontBold, 21, out _);
            var hlpLe = hud.btnHelpGuide.gameObject.AddComponent<LayoutElement>(); hlpLe.minWidth = 44f; hlpLe.preferredWidth = 44f; hlpLe.flexibleWidth = 0f;

            hud.btnNavPause = CreateBtn("BtnPause", topBar.transform, icons.frameGoldButton, BeeKingTheme.CardSurface, "II", icons.fontBold, 18, out hud.txtNavPause);
            var pauLe = hud.btnNavPause.gameObject.AddComponent<LayoutElement>(); pauLe.minWidth = 48f; pauLe.preferredWidth = 48f; pauLe.flexibleWidth = 0f;

            hud.btnNavSpeed = CreateBtn("BtnSpeed", topBar.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "1×", icons.fontBold, 18, out hud.txtNavSpeed);
            var spdLe = hud.btnNavSpeed.gameObject.AddComponent<LayoutElement>(); spdLe.minWidth = 54f; spdLe.preferredWidth = 54f; spdLe.flexibleWidth = 0f;
            hud.txtNavSpeed.color = BeeKingTheme.PanelChitin;

            hud.btnNavSettings = CreateNavBtn("NavSet", topBar.transform, icons, icons.iconNavSettings, "Cài Đặt");
            var setLe = hud.btnNavSettings.gameObject.AddComponent<LayoutElement>(); setLe.minWidth = 116f; setLe.preferredWidth = 120f; setLe.flexibleWidth = 0f;

            // 2. LEFT QUEST, AUTO-FORAGE & THREAT TRACKER (Compact Top-Left below TopBar)
            var leftPanel = CreateUI("LeftQuestPanel", safeRt);
            var lrt = leftPanel.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.01f, 0.50f); lrt.anchorMax = new Vector2(0.265f, 0.892f);
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            hud.leftQuestPanel = lrt;

            var lvl = leftPanel.AddComponent<VerticalLayoutGroup>();
            lvl.spacing = 8f; lvl.childControlWidth = true; lvl.childControlHeight = true; lvl.childForceExpandHeight = false;

            var questCard = CreateSlicedPanel("QuestCard", leftPanel.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var qLe = questCard.AddComponent<LayoutElement>(); qLe.minHeight = 166f; qLe.preferredHeight = 172f; qLe.flexibleHeight = 0f;

            var qvl = questCard.AddComponent<VerticalLayoutGroup>();
            qvl.padding = new RectOffset(12, 12, 10, 10); qvl.spacing = 6f;
            qvl.childControlWidth = true; qvl.childControlHeight = true; qvl.childForceExpandHeight = false;

            hud.txtQuestTitle = CreateTMP("QuestTitle", questCard.transform, icons.fontBold, "NV 1 · Thu Mật Về Kho Lương", 17, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            hud.txtQuestTitle.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            hud.txtQuestDetail = CreateTMP("QuestDetail", questCard.transform, icons.fontRegular, "Chạm để xem hướng dẫn", 13, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            hud.txtQuestDetail.gameObject.AddComponent<LayoutElement>().minHeight = 40f;

            var barBg = CreateUI("QuestBarBg", questCard.transform);
            var barLe = barBg.AddComponent<LayoutElement>(); barLe.minHeight = 8f; barLe.preferredHeight = 8f; barLe.flexibleHeight = 0f;
            var barBgImg = barBg.AddComponent<UnityEngine.UI.Image>(); barBgImg.color = BeeKingTheme.ElevatedSlot; barBgImg.raycastTarget = false;
            var barFill = CreateUI("QuestBarFill", barBg.transform); StretchFull(barFill.GetComponent<RectTransform>());
            var fillImg = barFill.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = icons.frameGoldButton; fillImg.type = UnityEngine.UI.Image.Type.Filled; fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImg.color = BeeKingTheme.AccentAmber; fillImg.raycastTarget = false;
            hud.imgQuestFill = fillImg;

            var qBtnRow = CreateUI("QuestBtnRow", questCard.transform);
            var qbrLe = qBtnRow.AddComponent<LayoutElement>(); qbrLe.minHeight = 38f; qbrLe.preferredHeight = 40f; qbrLe.flexibleHeight = 0f;
            var qbrHl = qBtnRow.AddComponent<HorizontalLayoutGroup>();
            qbrHl.spacing = 6f; qbrHl.childControlWidth = true; qbrHl.childControlHeight = true; qbrHl.childForceExpandWidth = false;

            hud.btnQuestAction = CreateBtn("BtnQuestClaimOrGuide", qBtnRow.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Chỉ Đường", icons.fontBold, 14, out hud.txtQuestRewardBtn);
            hud.txtQuestRewardBtn.enableAutoSizing = true; hud.txtQuestRewardBtn.fontSizeMin = 11; hud.txtQuestRewardBtn.fontSizeMax = 14;
            hud.btnQuestAction.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            hud.btnQuestSkip = CreateBtn("BtnQuestSkip", qBtnRow.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, "Đổi NV", icons.fontBold, 14, out var skipLbl);
            skipLbl.enableAutoSizing = true; skipLbl.fontSizeMin = 11; skipLbl.fontSizeMax = 14;
            var skLe = hud.btnQuestSkip.gameObject.AddComponent<LayoutElement>(); skLe.minWidth = 82f; skLe.preferredWidth = 86f;

            // Quick Scout Helper Dock (Auto-Forage lives strictly inside Kho Lương so worker counts stay 100% synced!)
            var quickCard = CreateSlicedPanel("QuickTacticalDock", leftPanel.transform, icons.frameChitinPanel, BeeKingTheme.PanelChitin);
            var qkLe = quickCard.AddComponent<LayoutElement>(); qkLe.minHeight = 52f; qkLe.preferredHeight = 54f; qkLe.flexibleHeight = 0f;
            var qkHl = quickCard.AddComponent<HorizontalLayoutGroup>();
            qkHl.padding = new RectOffset(6, 6, 6, 6); qkHl.spacing = 6f;
            qkHl.childControlWidth = true; qkHl.childControlHeight = true; qkHl.childForceExpandWidth = true; qkHl.childForceExpandHeight = true;

            hud.btnQuickAutoForage = null;
            hud.txtQuickAutoForage = null;
            hud.btnQuickScout = CreateNavBtn("BtnQuickScout", quickCard.transform, icons, icons.iconScout, "Cử Trinh Sát Mở Sương");
            hud.btnQuickScout.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Threat / Active Battle Jump Banner
            var threatGo = CreateSlicedPanel("ThreatBanner", leftPanel.transform, icons.frameDangerBanner, new Color(0.86f, 0.22f, 0.16f, 0.98f));
            var tLe = threatGo.AddComponent<LayoutElement>(); tLe.minHeight = 58f; tLe.preferredHeight = 62f; tLe.flexibleHeight = 0f;
            hud.btnThreatJump = threatGo.AddComponent<UnityEngine.UI.Button>();
            var thl2 = threatGo.AddComponent<HorizontalLayoutGroup>();
            thl2.padding = new RectOffset(10, 10, 8, 8); thl2.spacing = 8f; thl2.childAlignment = TextAnchor.MiddleLeft;
            thl2.childControlWidth = true; thl2.childControlHeight = true; thl2.childForceExpandWidth = false; thl2.childForceExpandHeight = false;
            var ticGo = CreateUI("ThreatIcon", threatGo.transform);
            var ticLe = ticGo.AddComponent<LayoutElement>(); ticLe.minWidth = 34f; ticLe.preferredWidth = 34f; ticLe.minHeight = 34f; ticLe.preferredHeight = 34f;
            hud.imgThreatIcon = ticGo.AddComponent<UnityEngine.UI.Image>(); hud.imgThreatIcon.sprite = icons.iconHazardHornet; hud.imgThreatIcon.preserveAspect = true; hud.imgThreatIcon.raycastTarget = false;
            hud.txtThreatMsg = CreateTMP("TxtThreat", threatGo.transform, icons.fontBold, "Cảnh báo", 14, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            hud.txtThreatMsg.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            threatGo.SetActive(false);
            hud.threatBannerObj = threatGo;

            // Quest Guide Floating Banner (center top below TopBar)
            var ptrGo = CreateSlicedPanel("QuestPointerBanner", safeRt, icons.frameAmberCard, new Color(0.14f, 0.26f, 0.14f, 0.97f));
            var ptrRt = ptrGo.GetComponent<RectTransform>();
            ptrRt.anchorMin = new Vector2(0.285f, 0.832f); ptrRt.anchorMax = new Vector2(0.680f, 0.892f);
            ptrRt.offsetMin = Vector2.zero; ptrRt.offsetMax = Vector2.zero;
            hud.txtQuestPointer = CreateTMP("TxtQuestPointer", ptrGo.transform, icons.fontBold, "", 17, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center);
            StretchFull(hud.txtQuestPointer.GetComponent<RectTransform>());
            ptrGo.SetActive(false);
            hud.questPointerBanner = ptrGo;

            // Toast Notification
            var toastBg = CreateSlicedPanel("ToastPill", safeRt, icons.frameAmberCard, new Color(0.11f, 0.08f, 0.05f, 0.96f));
            var toastRt = toastBg.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.29f, 0.115f); toastRt.anchorMax = new Vector2(0.675f, 0.170f);
            toastRt.offsetMin = Vector2.zero; toastRt.offsetMax = Vector2.zero;
            hud.txtToast = CreateTMP("TxtToast", toastBg.transform, icons.fontBold, "", 17, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center);
            StretchFull(hud.txtToast.GetComponent<RectTransform>());
            toastBg.SetActive(false);

            // 3. BOTTOM-LEFT VIEW & MULTI-TIER DOCK
            var navGo = CreateSlicedPanel("BottomNavBar", safeRt, icons.frameChitinPanel, BeeKingTheme.PanelChitin);
            var navRt = navGo.GetComponent<RectTransform>();
            navRt.anchorMin = new Vector2(0.01f, 0.012f); navRt.anchorMax = new Vector2(0.685f, 0.102f);
            navRt.offsetMin = Vector2.zero; navRt.offsetMax = Vector2.zero;
            hud.bottomNavBar = navRt;
            var nhl = navGo.AddComponent<HorizontalLayoutGroup>();
            nhl.padding = new RectOffset(8, 8, 6, 6); nhl.spacing = 6f; nhl.childControlWidth = true; nhl.childControlHeight = true;

            hud.btnNavHive = CreateNavBtn("NavHive", navGo.transform, icons, icons.iconNavHive, "Tổ Ong");
            hud.btnTier1 = CreateTierBtn("BtnT1", navGo.transform, icons, BeeKingTheme.ElevatedSlot, "Tầng 1", 76f);
            hud.btnTier2 = CreateTierBtn("BtnT2", navGo.transform, icons, BeeKingTheme.CardSurface, "+Tầng 2", 104f);
            hud.btnTierAll = CreateTierBtn("BtnTAll", navGo.transform, icons, BeeKingTheme.ElevatedSlot, "2 Tầng", 76f);
            hud.btnTier1.gameObject.SetActive(false);
            hud.btnTier2.gameObject.SetActive(false);
            hud.btnTierAll.gameObject.SetActive(false);
            hud.btnNavValley = CreateNavBtn("NavValley", navGo.transform, icons, icons.iconNavValley, "Bản Đồ");
            hud.btnNavBattle = CreateNavBtn("NavBattle", navGo.transform, icons, icons.iconBattle ? icons.iconBattle : icons.iconGuard, "Giao Tranh");
            hud.btnNavBattle.gameObject.SetActive(false);
            hud.btnNavMutation = CreateNavBtn("NavMut", navGo.transform, icons, icons.iconNavMutation, "Đột Biến");
            hud.btnNavLibrary = CreateNavBtn("NavLib", navGo.transform, icons, icons.iconQuest ? icons.iconQuest : icons.iconMark, "Thư Viện");
            hud.btnNavHome = CreateNavBtn("NavBlessings", navGo.transform, icons, icons.GetBlessingIcon((BlessingId)8) ?? icons.iconPollen, "Phước Lành");

            // 4. RIGHT INSPECTOR DRAWER (Right 30% of landscape screen with Medallion Header)
            var sheet = CreateSlicedPanel("RightDrawer", safeRt, icons.frameChitinPanel, BeeKingTheme.PanelChitin);
            var shRt = sheet.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0.695f, 0.012f); shRt.anchorMax = new Vector2(0.99f, 0.892f);
            shRt.offsetMin = Vector2.zero; shRt.offsetMax = Vector2.zero;
            hud.rightDrawer = shRt;

            var shLayout = sheet.AddComponent<VerticalLayoutGroup>();
            shLayout.padding = new RectOffset(14, 14, 12, 10); shLayout.spacing = 8f;
            shLayout.childControlWidth = true; shLayout.childControlHeight = true; shLayout.childForceExpandHeight = false;

            var hdrRow = CreateUI("SheetHeaderRow", sheet.transform);
            var hdrLe = hdrRow.AddComponent<LayoutElement>(); hdrLe.minHeight = 54f; hdrLe.preferredHeight = 54f; hdrLe.flexibleHeight = 0f;
            var hdrHl = hdrRow.AddComponent<HorizontalLayoutGroup>();
            hdrHl.spacing = 10f; hdrHl.childAlignment = TextAnchor.MiddleLeft;
            hdrHl.childControlWidth = true; hdrHl.childControlHeight = true; hdrHl.childForceExpandWidth = false; hdrHl.childForceExpandHeight = false;

            var hdrIcBg = CreateSlicedPanel("SheetIconBg", hdrRow.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var hdrIcLe = hdrIcBg.AddComponent<LayoutElement>(); hdrIcLe.minWidth = 48f; hdrIcLe.preferredWidth = 48f; hdrIcLe.minHeight = 48f; hdrIcLe.preferredHeight = 48f; hdrIcLe.flexibleHeight = 0f;
            var hdrIcImgGo = CreateUI("Icon", hdrIcBg.transform); StretchFull(hdrIcImgGo.GetComponent<RectTransform>());
            hdrIcImgGo.GetComponent<RectTransform>().offsetMin = new Vector2(4, 4); hdrIcImgGo.GetComponent<RectTransform>().offsetMax = new Vector2(-4, -4);
            hud.imgSheetIcon = hdrIcImgGo.AddComponent<UnityEngine.UI.Image>(); hud.imgSheetIcon.sprite = icons.iconQueen; hud.imgSheetIcon.preserveAspect = true; hud.imgSheetIcon.raycastTarget = false;

            var hdrTitleCol = CreateUI("SheetTitleCol", hdrRow.transform);
            var hdrColLe = hdrTitleCol.AddComponent<LayoutElement>(); hdrColLe.flexibleWidth = 1f; hdrColLe.flexibleHeight = 0f;
            var hdrVl = hdrTitleCol.AddComponent<VerticalLayoutGroup>();
            hdrVl.spacing = 2f; hdrVl.childControlWidth = true; hdrVl.childControlHeight = true; hdrVl.childForceExpandHeight = false;
            hud.txtSheetTitle = CreateTMP("SheetTitle", hdrTitleCol.transform, icons.fontBold, "Buồng Chúa", 20, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            hud.txtSheetTitle.enableAutoSizing = true; hud.txtSheetTitle.fontSizeMin = 15; hud.txtSheetTitle.fontSizeMax = 21;
            hud.txtSheetTitle.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0f;
            hud.txtSheetBadge = CreateTMP("SheetBadge", hdrTitleCol.transform, icons.fontBold, "Trung tâm tổ", 13, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Left);
            hud.txtSheetBadge.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0f;

            var divider = CreateUI("Divider", sheet.transform);
            var divLe = divider.AddComponent<LayoutElement>(); divLe.minHeight = 2f; divLe.preferredHeight = 2f; divLe.flexibleHeight = 0f;
            divider.AddComponent<UnityEngine.UI.Image>().color = new Color(0.86f, 0.64f, 0.28f, 0.38f);

            hud.txtSheetSubtitle = CreateTMP("SheetSubtitle", sheet.transform, icons.fontRegular, "Chọn ô sáp hoặc bãi hoa để ra lệnh.", 14, BeeKingTheme.TextSecondary, TextAlignmentOptions.Left);
            var subLe = hud.txtSheetSubtitle.gameObject.AddComponent<LayoutElement>(); subLe.minHeight = 36f; subLe.preferredHeight = 40f; subLe.flexibleHeight = 0f;

            var scrollGo = CreateUI("SheetScroll", sheet.transform);
            var srLe = scrollGo.AddComponent<LayoutElement>(); srLe.flexibleHeight = 1f; srLe.minHeight = 120f;
            var sr = scrollGo.AddComponent<UnityEngine.UI.ScrollRect>(); sr.horizontal = false; sr.vertical = true;
            var vp = CreateUI("Viewport", scrollGo.transform); StretchFull(vp.GetComponent<RectTransform>()); vp.AddComponent<RectMask2D>();
            vp.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.01f);
            var content = CreateUI("Content", vp.transform);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = Vector2.zero;
            var cvl = content.AddComponent<VerticalLayoutGroup>();
            cvl.spacing = 7f; cvl.padding = new RectOffset(2, 2, 2, 2);
            cvl.childControlWidth = true; cvl.childControlHeight = true; cvl.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp.GetComponent<RectTransform>(); sr.content = crt;
            hud.sheetContent = crt;

            // DUAL-BATTLE LIVE 2ND SCREEN PiP (Shown bottom-left when Hive is attacked during an away Arena battle!)
            BuildDualBattlePiPPanel(safeRt, icons, hud);

            // MODALS (Cleanly proportioned for 1920x1080 landscape)
            BuildTitleModal(safeRt, icons, hud);
            BuildLibraryModal(safeRt, icons, hud);
            BuildLarvaChoiceModal(safeRt, icons, hud);
            BuildResourceGuideModal(safeRt, icons, hud);
            BuildMutationModal(safeRt, icons, hud);
            BuildDialogueModal(safeRt, icons, hud);
            BuildSettingsModal(safeRt, icons, hud);
            BuildBattleResultModal(safeRt, icons, hud);
            BuildBlessingDraftModal(safeRt, icons, hud);
            BuildBlessingOverviewModal(safeRt, icons, hud);
            BuildVictoryModal(safeRt, icons, hud);

            SetLayerRecursive(canvasGo, 5);
            return hud;
        }

        static UnityEngine.UI.Button CreateClickableResPill(Transform parent, BeeKingIcons icons, Sprite icon, Color accent, string initial, float widthPx, out TextMeshProUGUI lbl)
        {
            var pill = CreateSlicedPanel("ResPill", parent, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var pLe = pill.AddComponent<LayoutElement>(); pLe.minWidth = widthPx; pLe.preferredWidth = widthPx; pLe.flexibleWidth = 0f;
            var btn = pill.AddComponent<UnityEngine.UI.Button>();
            var hl = pill.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(8, 8, 4, 4); hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var ic = CreateUI("Icon", pill.transform);
            var icLe = ic.AddComponent<LayoutElement>();
            icLe.minWidth = 32f; icLe.preferredWidth = 32f; icLe.minHeight = 32f; icLe.preferredHeight = 32f; icLe.flexibleWidth = 0f;
            var icImg = ic.AddComponent<UnityEngine.UI.Image>(); icImg.sprite = icon; icImg.preserveAspect = true; icImg.raycastTarget = false;

            lbl = CreateTMP("Val", pill.transform, icons.fontBold, initial, 17, accent, TextAlignmentOptions.Left);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.overflowMode = TextOverflowModes.Overflow;
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 13; lbl.fontSizeMax = 17;
            var lLe = lbl.gameObject.AddComponent<LayoutElement>(); lLe.flexibleWidth = 1f; lLe.minHeight = 30f;
            return btn;
        }

        static UnityEngine.UI.Button CreateNavBtn(string name, Transform parent, BeeKingIcons icons, Sprite icon, string title)
        {
            var go = CreateUI(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = icons.frameGoldButton; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = BeeKingTheme.ElevatedSlot;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.1f, 1.1f, 1.1f, 1f), new Color(0.85f, 0.85f, 0.85f, 1f), BeeKingTheme.AccentDisabled);

            var hl = go.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(8, 8, 4, 4); hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            if (icon)
            {
                var icGo = CreateUI("Icon", go.transform);
                var icLe = icGo.AddComponent<LayoutElement>(); icLe.minWidth = 26f; icLe.preferredWidth = 26f; icLe.minHeight = 26f; icLe.preferredHeight = 26f;
                var icImg = icGo.AddComponent<UnityEngine.UI.Image>(); icImg.sprite = icon; icImg.preserveAspect = true; icImg.raycastTarget = false;
            }
            var lbl = CreateTMP("Label", go.transform, icons.fontBold, title, 16, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 11; lbl.fontSizeMax = 16;
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return btn;
        }

        static UnityEngine.UI.Button CreateTierBtn(string name, Transform parent, BeeKingIcons icons, Color color, string text, float minW)
        {
            var btn = CreateBtn(name, parent, icons.frameGoldButton, color, text, icons.fontBold, 14, out var lbl);
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 11; lbl.fontSizeMax = 14;
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.minWidth = minW; le.preferredWidth = minW;
            return btn;
        }

        static void BuildTitleModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            // Translucent warm golden-bark scrim revealing the LIVE animated 3D sunlit Hive behind!
            var modal = CreateOpaqueBackdrop("TitleModal", safeRt, new Color(0.055f, 0.036f, 0.020f, 0.48f));
            StretchFull(modal.GetComponent<RectTransform>());

            // LEFT HERO CREST PANEL (Exact anchored 2.5% .. 44.0% width)
            var leftCard = CreateSlicedPanel("HeroCrestCard", modal.transform, icons.frameChitinPanel, new Color(0.10f, 0.070f, 0.042f, 0.86f));
            var lrt = leftCard.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.025f, 0.145f); lrt.anchorMax = new Vector2(0.440f, 0.945f);
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            var lvl = leftCard.AddComponent<VerticalLayoutGroup>();
            lvl.padding = new RectOffset(28, 28, 32, 28); lvl.spacing = 14f;
            lvl.childAlignment = TextAnchor.MiddleCenter;
            lvl.childControlWidth = true; lvl.childControlHeight = true; lvl.childForceExpandHeight = false;

            var crestRow = CreateUI("QueenCrestRow", leftCard.transform);
            var crLe = crestRow.AddComponent<LayoutElement>(); crLe.minHeight = 144f; crLe.preferredHeight = 144f; crLe.flexibleHeight = 0f;
            var crestWrap = CreateSlicedPanel("QueenCrestBadge", crestRow.transform, icons.frameAmberCard, new Color(0.24f, 0.16f, 0.07f, 0.96f));
            var cwRt = crestWrap.GetComponent<RectTransform>();
            cwRt.anchorMin = new Vector2(0.5f, 0.5f); cwRt.anchorMax = new Vector2(0.5f, 0.5f);
            cwRt.sizeDelta = new Vector2(138f, 138f);
            var crestImgGo = CreateUI("CrestIcon", crestWrap.transform);
            var crt = crestImgGo.GetComponent<RectTransform>(); StretchFull(crt); crt.offsetMin = new Vector2(16, 16); crt.offsetMax = new Vector2(-16, -16);
            var crestImg = crestImgGo.AddComponent<UnityEngine.UI.Image>(); crestImg.sprite = icons.iconQueen; crestImg.preserveAspect = true; crestImg.raycastTarget = false;

            var editionPill = CreateTMP("EditionPill", leftCard.transform, icons.fontBold, "CHIẾN THUẬT TỔ ONG 3D", 15, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Center);
            editionPill.gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            var title = CreateTMP("GameTitle", leftCard.transform, icons.fontBold, "VƯƠNG QUỐC MÙA HOA", 46, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
            title.enableAutoSizing = true; title.fontSizeMin = 30; title.fontSizeMax = 46;
            title.gameObject.AddComponent<LayoutElement>().minHeight = 60f;

            var sub = CreateTMP("GameSub", leftCard.transform, icons.fontRegular, "Nguồn nước ô nhiễm khiến côn trùng rừng già đột biến mất trí. Nhờ phấn Hoa Tinh Khiết thức tỉnh ý thức, hãy dẫn đàn ong tìm đường về Cây Cổ Thụ thanh tẩy khu rừng!", 16, BeeKingTheme.BeeswaxCream, TextAlignmentOptions.Center);
            var subLe = sub.gameObject.AddComponent<LayoutElement>(); subLe.minHeight = 72f; subLe.preferredHeight = 76f;

            var featRow = CreateUI("FeatureBadges", leftCard.transform);
            var fLe = featRow.AddComponent<LayoutElement>(); fLe.minHeight = 62f; fLe.preferredHeight = 64f; fLe.flexibleHeight = 0f;
            var fhl = featRow.AddComponent<HorizontalLayoutGroup>(); fhl.spacing = 8f; fhl.childControlWidth = true; fhl.childControlHeight = true; fhl.childForceExpandWidth = true;
            string[] feats =
            {
                "<b>XÂY DỰNG</b>\n<size=11><color=#EDE2CE>Đế chế trong tổ</color></size>",
                "<b>CHỈ HUY</b>\n<size=11><color=#EDE2CE>Quân đoàn ong</color></size>",
                "<b>TIẾN HÓA</b>\n<size=11><color=#EDE2CE>Giống loài mới</color></size>"
            };
            foreach (var ft in feats)
            {
                var pill = CreateSlicedPanel("FeatPill", featRow.transform, icons.frameAmberCard, new Color(0.18f, 0.13f, 0.08f, 0.95f));
                pill.AddComponent<LayoutElement>().preferredWidth = 100f;
                var plbl = CreateTMP("Lbl", pill.transform, icons.fontBold, ft, 14, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center);
                plbl.richText = true;
                plbl.enableAutoSizing = true; plbl.fontSizeMin = 10; plbl.fontSizeMax = 14;
                plbl.lineSpacing = 4f;
                var prt = plbl.GetComponent<RectTransform>(); StretchFull(prt); prt.offsetMin = new Vector2(6, 4); prt.offsetMax = new Vector2(-6, -4);
            }

            // RIGHT MODE SELECTION PANEL (Exact anchored 46.0% .. 97.5% width — ZERO overflow possible!)
            var rightCard = CreateSlicedPanel("ModeDockCard", modal.transform, icons.frameChitinPanel, new Color(0.10f, 0.072f, 0.044f, 0.93f));
            var rrt = rightCard.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.460f, 0.145f); rrt.anchorMax = new Vector2(0.975f, 0.945f);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var rvl = rightCard.AddComponent<VerticalLayoutGroup>();
            rvl.padding = new RectOffset(22, 22, 18, 16); rvl.spacing = 10f;
            rvl.childAlignment = TextAnchor.UpperCenter;
            rvl.childControlWidth = true; rvl.childControlHeight = true; rvl.childForceExpandHeight = false;

            CreateTMP("ModeHeader", rightCard.transform, icons.fontBold, "CHỌN CHẾ ĐỘ CHƠI", 21, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left).gameObject.AddComponent<LayoutElement>().minHeight = 28f;

            hud.btnContinueSave = CreateTitleModeCard(rightCard.transform, icons, icons.iconQueen,
                "TIẾP TỤC HÀNH TRÌNH", "Tải lại ván đang chơi dở gần nhất...", icons.frameMossButton ? icons.frameMossButton : icons.frameGoldButton, Color.white, false, 88f);
            hud.txtContinueSaveDesc = hud.btnContinueSave.transform.Find("TextCol/Desc")?.GetComponent<TextMeshProUGUI>();
            hud.btnContinueSave.gameObject.SetActive(false);

            hud.btnStartCampaign = CreateTitleModeCard(rightCard.transform, icons, icons.iconBattle ? icons.iconBattle : icons.iconQueen,
                "CHƠI CHIẾN DỊCH (6 CHƯƠNG)", "6 chương mở tự do · C1 Đột Biến & Quân Sự · C2 Tách Đàn Tổ Con · C6 Đại Boss.", icons.frameGoldButton, Color.white, true, 96f);

            var row1 = CreateUI("ModeRow1", rightCard.transform);
            var r1Le = row1.AddComponent<LayoutElement>(); r1Le.minHeight = 112f; r1Le.preferredHeight = 116f; r1Le.flexibleHeight = 0f;
            var r1hl = row1.AddComponent<HorizontalLayoutGroup>(); r1hl.spacing = 10f; r1hl.childControlWidth = true; r1hl.childControlHeight = true; r1hl.childForceExpandWidth = true;
            hud.btnStartEndless = CreateTitleModeCard(row1.transform, icons, icons.iconHazardBoss ? icons.iconHazardBoss : icons.iconBattle,
                "SINH TỒN VÔ TẬN", "Thủ Wave · Thẻ Phước Lành · Chi viện bay liên tổ.", icons.frameDangerBanner ? icons.frameDangerBanner : icons.frameAmberCard, new Color(0.76f, 0.22f, 0.16f, 1f), false, 112f);
            hud.txtEndlessRecordDesc = hud.btnStartEndless.transform.Find("TextCol/Desc")?.GetComponent<TextMeshProUGUI>();
            hud.btnTitleLibrary = CreateTitleModeCard(row1.transform, icons, icons.iconQuest ? icons.iconQuest : icons.iconMark,
                "THƯ VIỆN 3D", "Chỉ số Ong & Boss 3D.", icons.frameAmberCard, new Color(0.18f, 0.25f, 0.30f, 1f), false, 112f);

            var row2 = CreateUI("ModeRow2", rightCard.transform);
            var r2Le = row2.AddComponent<LayoutElement>(); r2Le.minHeight = 96f; r2Le.preferredHeight = 100f; r2Le.flexibleHeight = 0f;
            var r2hl = row2.AddComponent<HorizontalLayoutGroup>(); r2hl.spacing = 10f; r2hl.childControlWidth = true; r2hl.childControlHeight = true; r2hl.childForceExpandWidth = true;
            hud.btnTitleSettings = CreateTitleModeCard(row2.transform, icons, icons.iconNavSettings ? icons.iconNavSettings : icons.iconNavHive,
                "CÀI ĐẶT", "Âm thanh, đồ họa & FPS.", icons.frameAmberCard, BeeKingTheme.CardSurface, false, 96f);
            hud.btnTitleExit = CreateTitleModeCard(row2.transform, icons, icons.iconCmdRetreat ? icons.iconCmdRetreat : icons.iconHazardBoss,
                "THOÁT GAME", "Đóng trò chơi.", icons.frameDangerBanner ? icons.frameDangerBanner : icons.frameAmberCard, new Color(0.54f, 0.16f, 0.14f, 1f), false, 96f);

            // BOTTOM SLEEK WOODEN CHAPTER STRIP (Exact anchored 2.5% .. 97.5% width)
            var chapBar = CreateSlicedPanel("ChapterStrip", modal.transform, icons.frameChitinPanel, new Color(0.09f, 0.065f, 0.040f, 0.94f));
            var cbrt = chapBar.GetComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(0.025f, 0.030f); cbrt.anchorMax = new Vector2(0.975f, 0.120f);
            cbrt.offsetMin = Vector2.zero; cbrt.offsetMax = Vector2.zero;
            var cbHl = chapBar.AddComponent<HorizontalLayoutGroup>();
            cbHl.padding = new RectOffset(18, 18, 12, 12); cbHl.spacing = 10f; cbHl.childAlignment = TextAnchor.MiddleLeft;
            cbHl.childControlWidth = true; cbHl.childControlHeight = true; cbHl.childForceExpandWidth = false;

            var jHdr = CreateTMP("JumpHeader", chapBar.transform, icons.fontBold, "CHỌN NHANH CHƯƠNG:", 16, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            var jhLe = jHdr.gameObject.AddComponent<LayoutElement>(); jhLe.minWidth = 200f; jhLe.preferredWidth = 205f;

            string[] chapNames = { "C1 · Thức Tỉnh", "C2 · Tách Đàn", "C3 · Đồi Độc", "C4 · Cuồng Nộ", "C5 · Đêm Giáp", "C6 · Cổ Thụ" };
            for (int i = 0; i < 6; i++)
            {
                hud.btnJumpChapter[i] = CreateBtn($"JumpC{i + 1}", chapBar.transform, icons.frameAmberCard, BeeKingTheme.CardSurface, chapNames[i], icons.fontBold, 16, out var cl);
                cl.enableAutoSizing = true; cl.fontSizeMin = 12; cl.fontSizeMax = 16;
                var cle = hud.btnJumpChapter[i].gameObject.AddComponent<LayoutElement>(); cle.minWidth = 80f; cle.preferredWidth = 120f; cle.flexibleWidth = 1f;
            }

            hud.titleModal = modal;
        }

        static UnityEngine.UI.Button CreateTitleModeCard(Transform parent, BeeKingIcons icons, Sprite ic, string title, string desc, Sprite frame, Color tint, bool darkText, float minH)
        {
            var go = CreateSlicedPanel("TitleCard_" + title, parent, frame, tint);
            var le = go.AddComponent<LayoutElement>(); le.minWidth = 120f; le.preferredWidth = 200f; le.minHeight = minH; le.preferredHeight = minH; le.flexibleWidth = 1f; le.flexibleHeight = 0f;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.08f, 1.08f, 1.08f, 1f), new Color(0.86f, 0.86f, 0.86f, 1f), BeeKingTheme.AccentDisabled);

            var hl = go.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(14, 14, 10, 10); hl.spacing = 12f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            if (ic)
            {
                var icGo = CreateUI("Icon", go.transform);
                var icLe = icGo.AddComponent<LayoutElement>(); icLe.minWidth = 44f; icLe.preferredWidth = 44f; icLe.minHeight = 44f; icLe.preferredHeight = 44f;
                var img = icGo.AddComponent<UnityEngine.UI.Image>(); img.sprite = ic; img.preserveAspect = true; img.raycastTarget = false;
            }

            var col = CreateUI("TextCol", go.transform);
            var colLe = col.AddComponent<LayoutElement>(); colLe.minWidth = 80f; colLe.preferredWidth = 120f; colLe.flexibleWidth = 1f;
            var vl = col.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 4f; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;
            var tLbl = CreateTMP("Title", col.transform, icons.fontBold, title, darkText ? 22 : 17, darkText ? BeeKingTheme.PanelChitin : BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            tLbl.enableAutoSizing = true; tLbl.fontSizeMin = 13; tLbl.fontSizeMax = darkText ? 22 : 18;
            tLbl.gameObject.AddComponent<LayoutElement>().minHeight = 26f;
            var dLbl = CreateTMP("Desc", col.transform, icons.fontRegular, desc, 13, darkText ? new Color(0.20f, 0.13f, 0.05f, 1f) : BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            dLbl.enableAutoSizing = true; dLbl.fontSizeMin = 11; dLbl.fontSizeMax = 14;
            dLbl.gameObject.AddComponent<LayoutElement>().minHeight = 36f;
            return btn;
        }

        static void BuildLibraryModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("LibraryModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.86f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.08f, 0.058f, 0.040f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.05f, 0.05f); mrt.anchorMax = new Vector2(0.95f, 0.95f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(24, 24, 20, 20); vl.spacing = 12f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            // Header + 2 Tabs + Close
            var hdr = CreateUI("LibHeader", modal.transform);
            var hLe = hdr.AddComponent<LayoutElement>(); hLe.minHeight = 56f; hLe.preferredHeight = 56f; hLe.flexibleHeight = 0f;
            var hhl = hdr.AddComponent<HorizontalLayoutGroup>(); hhl.spacing = 12f; hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            var ttl = CreateTMP("LibTitle", hdr.transform, icons.fontBold, "THƯ VIỆN CHIẾN BINH & KẺ THÙ 3D", 26, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            ttl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            hud.btnLibTabBees = CreateBtn("TabBees", hdr.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "QUÂN ONG CHIẾN ĐẤU", icons.fontBold, 18, out var bLbl);
            bLbl.color = BeeKingTheme.PanelChitin;
            hud.btnLibTabBees.gameObject.AddComponent<LayoutElement>().minWidth = 240f;

            hud.btnLibTabEnemies = CreateBtn("TabEnemies", hdr.transform, icons.frameGoldButton, BeeKingTheme.CardSurface, "KẺ THÙ & BOSS", icons.fontBold, 18, out _);
            hud.btnLibTabEnemies.gameObject.AddComponent<LayoutElement>().minWidth = 200f;

            hud.btnLibClose = CreateBtn("BtnLibClose", hdr.transform, icons.frameGoldButton, BeeKingTheme.HazardCrimson, "Đóng", icons.fontBold, 18, out _);
            hud.btnLibClose.gameObject.AddComponent<LayoutElement>().minWidth = 110f;

            // 3-Column Body: Left = Selectable List, Center = Interactive 3D Turntable, Right = Full Stats & Skills
            var body = CreateUI("LibBody", modal.transform);
            body.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var bhl = body.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 16f; bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = false;

            // Left Scrollable List
            var listPanel = CreateSlicedPanel("LibListPanel", body.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var lpLe = listPanel.AddComponent<LayoutElement>(); lpLe.minWidth = 370f; lpLe.preferredWidth = 390f;
            var lsr = listPanel.AddComponent<UnityEngine.UI.ScrollRect>(); lsr.horizontal = false; lsr.vertical = true;
            var lvp = CreateUI("VP", listPanel.transform); StretchFull(lvp.GetComponent<RectTransform>()); lvp.AddComponent<RectMask2D>();
            lvp.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.01f);
            var lContent = CreateUI("Content", lvp.transform);
            var lcrt = lContent.GetComponent<RectTransform>(); lcrt.anchorMin = new Vector2(0, 1); lcrt.anchorMax = new Vector2(1, 1); lcrt.pivot = new Vector2(0.5f, 1);
            lcrt.anchoredPosition = Vector2.zero; lcrt.sizeDelta = Vector2.zero;
            var lvl2 = lContent.AddComponent<VerticalLayoutGroup>(); lvl2.padding = new RectOffset(10, 10, 10, 10); lvl2.spacing = 8f;
            lvl2.childControlWidth = true; lvl2.childControlHeight = true; lvl2.childForceExpandHeight = false;
            lContent.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            lsr.viewport = lvp.GetComponent<RectTransform>(); lsr.content = lcrt;
            hud.libraryListRoot = lcrt;

            // Center 3D Turntable Showcase
            var ttWrap = CreateSlicedPanel("LibTurntablePanel", body.transform, icons.frameAmberCard, new Color(0.11f, 0.09f, 0.07f, 1f));
            var twLe = ttWrap.AddComponent<LayoutElement>(); twLe.minWidth = 440f; twLe.preferredWidth = 460f;
            var tvl = ttWrap.AddComponent<VerticalLayoutGroup>(); tvl.padding = new RectOffset(16, 16, 16, 16); tvl.spacing = 10f;
            tvl.childAlignment = TextAnchor.UpperCenter; tvl.childControlWidth = true; tvl.childControlHeight = true; tvl.childForceExpandHeight = false;

            hud.txtLibUnitName = CreateTMP("UnitName", ttWrap.transform, icons.fontBold, "Ong Vệ Binh", 26, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
            hud.txtLibUnitName.gameObject.AddComponent<LayoutElement>().minHeight = 36f;
            hud.txtLibUnitTier = CreateTMP("UnitTier", ttWrap.transform, icons.fontBold, "Chiến Binh Cận Chiến", 16, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Center);
            hud.txtLibUnitTier.gameObject.AddComponent<LayoutElement>().minHeight = 26f;

            var ttFrame = CreateUI("TurntableRawWrap", ttWrap.transform);
            ttFrame.AddComponent<LayoutElement>().flexibleHeight = 1f;
            ttFrame.AddComponent<RectMask2D>();
            var ttRaw = CreateUI("LibTurntableRaw", ttFrame.transform);
            var ttRt = ttRaw.GetComponent<RectTransform>();
            StretchFull(ttRt);
            var libArf = ttRaw.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            libArf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            libArf.aspectRatio = 1f;
            hud.imgLibraryTurntable = ttRaw.AddComponent<UnityEngine.UI.RawImage>();
            hud.imgLibraryTurntable.raycastTarget = false;

            CreateTMP("RotateHint", ttWrap.transform, icons.fontRegular, "Kéo ngang trên khung 3D để xoay mô hình 360 độ", 15, BeeKingTheme.TextSecondary, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            // Right Full Stats & Skills Panel
            var statPanel = CreateSlicedPanel("LibStatPanel", body.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            statPanel.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var svl = statPanel.AddComponent<VerticalLayoutGroup>();
            svl.padding = new RectOffset(22, 22, 20, 20); svl.spacing = 12f;
            svl.childControlWidth = true; svl.childControlHeight = true; svl.childForceExpandHeight = false;

            CreateTMP("StatHeader", statPanel.transform, icons.fontBold, "CHỈ SỐ CHIẾN ĐẤU CHI TIẾT", 22, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left).gameObject.AddComponent<LayoutElement>().minHeight = 32f;

            hud.libStatBarFills = new UnityEngine.UI.Image[5];
            hud.libStatLabels = new TextMeshProUGUI[5];
            string[] statNames = { "Máu (HP)", "Sát Thương (ATK)", "Tốc Đánh (đòn/giây)", "Tầm Đánh (m)", "Tốc Độ Di Chuyển (m/s)" };
            Color[] statColors = { BeeKingTheme.MossSafe, BeeKingTheme.HazardCrimson, BeeKingTheme.AccentAmber, new Color(0.28f, 0.84f, 1f, 1f), BeeKingTheme.PollenSaffron };
            for (int i = 0; i < 5; i++)
            {
                var row = CreateUI("StatRow_" + i, statPanel.transform);
                var rLe2 = row.AddComponent<LayoutElement>(); rLe2.minHeight = 52f; rLe2.preferredHeight = 54f; rLe2.flexibleHeight = 0f;
                var rvl2 = row.AddComponent<VerticalLayoutGroup>(); rvl2.spacing = 5f; rvl2.childControlWidth = true; rvl2.childControlHeight = true; rvl2.childForceExpandHeight = false;
                hud.libStatLabels[i] = CreateTMP("Lbl", row.transform, icons.fontBold, statNames[i], 17, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
                hud.libStatLabels[i].gameObject.AddComponent<LayoutElement>().minHeight = 24f;
                var bg = CreateUI("BarBg", row.transform);
                var bLe2 = bg.AddComponent<LayoutElement>(); bLe2.minHeight = 16f; bLe2.preferredHeight = 16f; bLe2.flexibleHeight = 0f;
                bg.AddComponent<UnityEngine.UI.Image>().color = new Color(0.08f, 0.06f, 0.04f, 0.92f);
                var fl = CreateUI("Fill", bg.transform); StretchFull(fl.GetComponent<RectTransform>());
                var fImg = fl.AddComponent<UnityEngine.UI.Image>();
                fImg.sprite = icons.frameGoldButton; fImg.type = UnityEngine.UI.Image.Type.Filled; fImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fImg.color = statColors[i]; fImg.raycastTarget = false;
                hud.libStatBarFills[i] = fImg;
            }

            var skillBox = CreateSlicedPanel("SkillBox", statPanel.transform, icons.frameChitinPanel, new Color(0.10f, 0.08f, 0.05f, 0.96f));
            skillBox.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var skVl = skillBox.AddComponent<VerticalLayoutGroup>(); skVl.padding = new RectOffset(16, 16, 14, 14); skVl.spacing = 8f;
            skVl.childControlWidth = true; skVl.childControlHeight = true; skVl.childForceExpandHeight = false;
            CreateTMP("SkillHdr", skillBox.transform, icons.fontBold, "KỸ NĂNG ĐẶC BIỆT & MỞ KHÓA / KHẮC CHẾ", 18, BeeKingTheme.NectarGold, TextAlignmentOptions.Left).gameObject.AddComponent<LayoutElement>().minHeight = 26f;
            hud.txtLibSkillDesc = CreateTMP("SkillBody", skillBox.transform, icons.fontRegular, "", 17, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            hud.txtLibSkillDesc.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            hud.txtLibCounterDesc = CreateTMP("CounterBody", skillBox.transform, icons.fontBold, "", 16, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Left);
            hud.txtLibCounterDesc.gameObject.AddComponent<LayoutElement>().minHeight = 46f;

            scrim.SetActive(false);
            hud.libraryModal = scrim;
        }

        static void BuildLarvaChoiceModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("LarvaChoiceModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.84f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.08f, 0.06f, 0.044f, 1.0f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.06f, 0.10f); mrt.anchorMax = new Vector2(0.94f, 0.90f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(24, 24, 20, 20); vl.spacing = 12f; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            CreateTMP("LarvaTitle", modal.transform, icons.fontBold, "ẤU TRÙNG ĐÃ NỞ — CHỌN GIỐNG ONG TUYỂN DỤNG", 28, BeeKingTheme.NectarGold, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 40f;
            hud.txtLarvaCount = CreateTMP("LarvaCount", modal.transform, icons.fontBold, "Ấu Trùng Sẵn Sàng Tuyển: 2", 22, BeeKingTheme.MossSafe, TextAlignmentOptions.Center);
            hud.txtLarvaCount.gameObject.AddComponent<LayoutElement>().minHeight = 30f;
            hud.txtLarvaHint = CreateTMP("LarvaHint", modal.transform, icons.fontRegular, "Mở thêm Đột Biến để tuyển Ong Thiết Giáp, Sát Thủ Gió & Pháp Sư Phấn!", 17, BeeKingTheme.TextSecondary, TextAlignmentOptions.Center);
            hud.txtLarvaHint.gameObject.AddComponent<LayoutElement>().minHeight = 26f;

            var row = CreateUI("CasteCards", modal.transform);
            row.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10f; hl.childControlWidth = true; hl.childControlHeight = true;
            hud.larvaCardsRoot = row.GetComponent<RectTransform>();

            hud.toggleAutoHatch = CreateToggleRow(modal.transform, icons, "Tự động tuyển theo giống vừa chọn khi Chúa đẻ thêm");
            hud.btnHatchClose = CreateModalBtn(modal.transform, icons, "Đóng Bảng Tuyển Quân", BeeKingTheme.ElevatedSlot, false);

            scrim.SetActive(false);
            hud.larvaChoiceModal = scrim;
        }

        static UnityEngine.UI.Button CreateCasteCard(Transform parent, BeeKingIcons icons, Sprite ic, string title, string cost, string desc, Color bg)
        {
            var go = CreateSlicedPanel("Caste_" + title, parent, icons.frameAmberCard, bg);
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.1f, 1.1f, 1.1f, 1f), new Color(0.85f, 0.85f, 0.85f, 1f), BeeKingTheme.AccentDisabled);
            var vl = go.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(14, 14, 16, 14); vl.spacing = 8f; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            var icGo = CreateUI("Icon", go.transform);
            icGo.AddComponent<LayoutElement>().minHeight = 84f;
            var img = icGo.AddComponent<UnityEngine.UI.Image>(); img.sprite = ic; img.preserveAspect = true; img.raycastTarget = false;

            CreateTMP("Title", go.transform, icons.fontBold, title, 21, BeeKingTheme.NectarGold, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 32f;
            CreateTMP("Cost", go.transform, icons.fontBold, cost, 17, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 26f;
            CreateTMP("Desc", go.transform, icons.fontRegular, desc, 16, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            return btn;
        }

        static void BuildResourceGuideModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("ResourceGuideModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.85f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.08f, 0.058f, 0.040f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.16f, 0.14f); mrt.anchorMax = new Vector2(0.84f, 0.86f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(28, 28, 22, 22); vl.spacing = 12f; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            hud.txtResGuideTitle = CreateTMP("GuideTitle", modal.transform, icons.fontBold, "HƯỚNG DẪN TÀI NGUYÊN", 26, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
            hud.txtResGuideTitle.gameObject.AddComponent<LayoutElement>().minHeight = 40f;

            var bodyCard = CreateSlicedPanel("GuideBodyCard", modal.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            bodyCard.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var bvl = bodyCard.AddComponent<VerticalLayoutGroup>();
            bvl.padding = new RectOffset(22, 22, 18, 18); bvl.childControlWidth = true; bvl.childControlHeight = true;
            hud.txtResGuideBody = CreateTMP("GuideBody", bodyCard.transform, icons.fontRegular, "", 19, BeeKingTheme.TextPrimary, TextAlignmentOptions.TopLeft);
            hud.txtResGuideBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var footer = CreateUI("GuideFooter", modal.transform);
            var fLe = footer.AddComponent<LayoutElement>(); fLe.minHeight = 48f; fLe.preferredHeight = 48f;
            var fhl = footer.AddComponent<HorizontalLayoutGroup>(); fhl.spacing = 12f; fhl.childControlWidth = true; fhl.childControlHeight = true;
            hud.btnResGuidePrev = CreateModalBtn(footer.transform, icons, "< Trang Trước", BeeKingTheme.ElevatedSlot, false);
            hud.btnResGuideNext = CreateModalBtn(footer.transform, icons, "Trang Tiếp >", BeeKingTheme.CardSurface, false);
            hud.btnResGuideClose = CreateModalBtn(footer.transform, icons, "Đã Hiểu · Đóng", BeeKingTheme.AccentAmber, true);

            scrim.SetActive(false);
            hud.resourceGuideModal = scrim;
        }

        static void BuildMutationModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("MutationModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.86f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.08f, 0.058f, 0.040f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.06f, 0.06f); mrt.anchorMax = new Vector2(0.94f, 0.94f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(24, 24, 18, 18); vl.spacing = 12f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            // Cohesive Top Header Bar matching LibraryModal (Icon + Title + Marks Pill + Sleek Close Button!)
            var hdr = CreateUI("MutHeaderBar", modal.transform);
            var hLe = hdr.AddComponent<LayoutElement>(); hLe.minHeight = 50f; hLe.preferredHeight = 50f; hLe.flexibleHeight = 0f;
            var hhl = hdr.AddComponent<HorizontalLayoutGroup>(); hhl.spacing = 12f; hhl.childAlignment = TextAnchor.MiddleLeft;
            hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            var hdrIc = CreateUI("MutHdrIcon", hdr.transform);
            var hicLe = hdrIc.AddComponent<LayoutElement>(); hicLe.minWidth = 36f; hicLe.preferredWidth = 36f; hicLe.minHeight = 36f; hicLe.preferredHeight = 36f;
            var hicImg = hdrIc.AddComponent<UnityEngine.UI.Image>(); hicImg.sprite = icons.iconNavMutation ? icons.iconNavMutation : icons.iconMark; hicImg.preserveAspect = true; hicImg.raycastTarget = false;

            var ttl = CreateTMP("MutHeader", hdr.transform, icons.fontBold, "VIỆN CHUYỂN DẠNG & ĐỘT BIẾN GEN 3D", 25, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            ttl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var marksPill = CreateSlicedPanel("MutMarksPill", hdr.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var mpLe = marksPill.AddComponent<LayoutElement>(); mpLe.minWidth = 152f; mpLe.preferredWidth = 160f; mpLe.minHeight = 42f; mpLe.preferredHeight = 42f;
            var mphl = marksPill.AddComponent<HorizontalLayoutGroup>(); mphl.padding = new RectOffset(10, 10, 6, 6); mphl.spacing = 6f; mphl.childAlignment = TextAnchor.MiddleCenter;
            mphl.childControlWidth = true; mphl.childControlHeight = true; mphl.childForceExpandWidth = false;
            var mkIc = CreateUI("Icon", marksPill.transform);
            var mkLe = mkIc.AddComponent<LayoutElement>(); mkLe.minWidth = 26f; mkLe.preferredWidth = 26f; mkLe.minHeight = 26f; mkLe.preferredHeight = 26f;
            var mkImg = mkIc.AddComponent<UnityEngine.UI.Image>(); mkImg.sprite = icons.iconMark; mkImg.preserveAspect = true; mkImg.raycastTarget = false;
            hud.txtMutMarksBadge = CreateTMP("TxtMutMarks", marksPill.transform, icons.fontBold, "Dấu: 0", 17, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Left);
            hud.txtMutMarksBadge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            hud.btnMutClose = CreateBtn("BtnMutClose", hdr.transform, icons.frameGoldButton, BeeKingTheme.HazardCrimson, "Đóng", icons.fontBold, 17, out _);
            var clsLe = hud.btnMutClose.gameObject.AddComponent<LayoutElement>(); clsLe.minWidth = 108f; clsLe.preferredWidth = 108f; clsLe.minHeight = 42f; clsLe.preferredHeight = 42f;

            // 2-Column Body: Left = Aspect-Safe Clipped 3D Turntable + Compact Role Tabs; Right = Selected Detail Card + Rich Mutation List
            var split = CreateUI("MutSplit", modal.transform);
            split.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var shl = split.AddComponent<HorizontalLayoutGroup>(); shl.spacing = 16f; shl.childControlWidth = true; shl.childControlHeight = true; shl.childForceExpandWidth = false;

            var leftCol = CreateSlicedPanel("LeftTurntableCol", split.transform, icons.frameAmberCard, new Color(0.11f, 0.09f, 0.07f, 1f));
            var lcLe = leftCol.AddComponent<LayoutElement>(); lcLe.minWidth = 430f; lcLe.preferredWidth = 445f;
            leftCol.AddComponent<RectMask2D>();
            var lvl = leftCol.AddComponent<VerticalLayoutGroup>();
            lvl.padding = new RectOffset(14, 14, 14, 12); lvl.spacing = 8f;
            lvl.childAlignment = TextAnchor.UpperCenter; lvl.childControlWidth = true; lvl.childControlHeight = true; lvl.childForceExpandHeight = false;

            CreateTMP("PreviewHdr", leftCol.transform, icons.fontBold, "MÔ HÌNH BIẾN THỂ 3D", 17, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            var ttWrap = CreateSlicedPanel("TurntableViewport", leftCol.transform, icons.frameChitinPanel, new Color(0.08f, 0.065f, 0.05f, 1f));
            ttWrap.AddComponent<LayoutElement>().flexibleHeight = 1f;
            ttWrap.AddComponent<RectMask2D>();
            var ttRaw = CreateUI("TurntableRaw", ttWrap.transform);
            var ttRt = ttRaw.GetComponent<RectTransform>();
            ttRt.anchorMin = new Vector2(0.04f, 0.04f); ttRt.anchorMax = new Vector2(0.96f, 0.96f);
            ttRt.offsetMin = Vector2.zero; ttRt.offsetMax = Vector2.zero;
            var arf = ttRaw.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1f;
            hud.imgTurntable = ttRaw.AddComponent<UnityEngine.UI.RawImage>();
            hud.imgTurntable.raycastTarget = false;

            CreateTMP("PreviewHint", leftCol.transform, icons.fontRegular, "Chọn giống ong bên dưới để xem biến thể 3D", 13, BeeKingTheme.TextSecondary, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 20f;

            var roleRow = CreateUI("TurntableRoles", leftCol.transform);
            var rLe = roleRow.AddComponent<LayoutElement>(); rLe.minHeight = 38f; rLe.preferredHeight = 38f; rLe.flexibleHeight = 0f;
            var rhl = roleRow.AddComponent<HorizontalLayoutGroup>(); rhl.spacing = 5f; rhl.childControlWidth = true; rhl.childControlHeight = true;
            string[] rNames = { "Thợ", "Trinh Sát", "Vệ Binh", "Chúa", "Nhổ Độc" };
            for (int i = 0; i < 5; i++)
            {
                hud.btnTurntableRoles[i] = CreateBtn("Role_" + i, roleRow.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, rNames[i], icons.fontBold, 13, out var rl);
                rl.enableAutoSizing = true; rl.fontSizeMin = 10; rl.fontSizeMax = 13;
            }

            var rightCol = CreateUI("RightCol", split.transform);
            rightCol.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var rvl = rightCol.AddComponent<VerticalLayoutGroup>(); rvl.spacing = 12f; rvl.childControlWidth = true; rvl.childControlHeight = true; rvl.childForceExpandHeight = false;

            // Selected Mutation Summary + Proportional Unlock Button right inside header card!
            var cmpBox = CreateSlicedPanel("CompareCard", rightCol.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var cmpLe = cmpBox.AddComponent<LayoutElement>(); cmpLe.minHeight = 136f; cmpLe.preferredHeight = 140f; cmpLe.flexibleHeight = 0f;
            var cmpHl = cmpBox.AddComponent<HorizontalLayoutGroup>();
            cmpHl.padding = new RectOffset(18, 18, 12, 12); cmpHl.spacing = 14f; cmpHl.childAlignment = TextAnchor.MiddleLeft;
            cmpHl.childControlWidth = true; cmpHl.childControlHeight = true; cmpHl.childForceExpandWidth = false;

            var cmpTextCol = CreateUI("CompareTextCol", cmpBox.transform);
            cmpTextCol.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var cvl = cmpTextCol.AddComponent<VerticalLayoutGroup>();
            cvl.spacing = 5f; cvl.childControlWidth = true; cvl.childControlHeight = true; cvl.childForceExpandHeight = false;
            hud.txtMutCompareTitle = CreateTMP("CmpTitle", cmpTextCol.transform, icons.fontBold, "Giỏ Phấn Lớn", 20, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left);
            hud.txtMutCompareTitle.enableAutoSizing = true; hud.txtMutCompareTitle.fontSizeMin = 15; hud.txtMutCompareTitle.fontSizeMax = 20;
            hud.txtMutCompareTitle.gameObject.AddComponent<LayoutElement>().minHeight = 26f;
            hud.txtMutCompareBenefit = CreateTMP("CmpBenefit", cmpTextCol.transform, icons.fontRegular, "Lợi ích:", 16, BeeKingTheme.MossSafe, TextAlignmentOptions.Left);
            hud.txtMutCompareBenefit.gameObject.AddComponent<LayoutElement>().minHeight = 24f;
            hud.txtMutCompareTradeoff = CreateTMP("CmpTrade", cmpTextCol.transform, icons.fontRegular, "Đánh đổi:", 15, BeeKingTheme.HazardCrimson, TextAlignmentOptions.Left);
            hud.txtMutCompareTradeoff.gameObject.AddComponent<LayoutElement>().minHeight = 22f;

            var cmpBtnWrap = CreateUI("UnlockBtnWrap", cmpBox.transform);
            var cbLe = cmpBtnWrap.AddComponent<LayoutElement>(); cbLe.minWidth = 212f; cbLe.preferredWidth = 216f;
            var cbVl = cmpBtnWrap.AddComponent<VerticalLayoutGroup>();
            cbVl.childAlignment = TextAnchor.MiddleCenter; cbVl.childControlWidth = true; cbVl.childControlHeight = true; cbVl.childForceExpandHeight = false;
            hud.btnMutUnlock = CreateBtn("BtnMutUnlock", cmpBtnWrap.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Mở Khóa (1 Dấu)", icons.fontBold, 16, out var unlLbl);
            unlLbl.color = BeeKingTheme.PanelChitin;
            unlLbl.enableAutoSizing = true; unlLbl.fontSizeMin = 12; unlLbl.fontSizeMax = 16;
            var unlLe = hud.btnMutUnlock.gameObject.AddComponent<LayoutElement>(); unlLe.minHeight = 48f; unlLe.preferredHeight = 48f; unlLe.flexibleHeight = 0f;

            // 2 Category Tabs: 1. Nâng Cấp Quân Sự | 2. Nâng Cấp Phát Triển
            var tabRow = CreateUI("MutCategoryTabs", rightCol.transform);
            var trLe = tabRow.AddComponent<LayoutElement>(); trLe.minHeight = 46f; trLe.preferredHeight = 46f; trLe.flexibleHeight = 0f;
            var thl2 = tabRow.AddComponent<HorizontalLayoutGroup>(); thl2.spacing = 10f; thl2.childControlWidth = true; thl2.childControlHeight = true; thl2.childForceExpandWidth = true;
            hud.btnMutTabMilitary = CreateBtn("TabMutMilitary", tabRow.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "1. NÂNG CẤP QUÂN SỰ", icons.fontBold, 17, out var milLbl);
            milLbl.color = BeeKingTheme.PanelChitin;
            hud.btnMutTabDevelopment = CreateBtn("TabMutDevelopment", tabRow.transform, icons.frameGoldButton, BeeKingTheme.CardSurface, "2. NÂNG CẤP PHÁT TRIỂN", icons.fontBold, 17, out _);

            // Scrollable Filtered Mutation List inside Sliced Chitin Frame
            var srGo = CreateSlicedPanel("MutScroll", rightCol.transform, icons.frameChitinPanel, new Color(0.09f, 0.068f, 0.046f, 0.96f));
            srGo.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var sr = srGo.AddComponent<UnityEngine.UI.ScrollRect>(); sr.horizontal = false; sr.vertical = true;
            var vp = CreateUI("VP", srGo.transform); StretchFull(vp.GetComponent<RectTransform>());
            vp.GetComponent<RectTransform>().offsetMin = new Vector2(8, 8); vp.GetComponent<RectTransform>().offsetMax = new Vector2(-8, -8);
            vp.AddComponent<RectMask2D>();
            vp.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.01f);
            var content = CreateUI("ListContent", vp.transform);
            var crt = content.GetComponent<RectTransform>(); crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = Vector2.zero;
            var lvl2 = content.AddComponent<VerticalLayoutGroup>(); lvl2.padding = new RectOffset(4, 4, 4, 4); lvl2.spacing = 7f;
            lvl2.childControlWidth = true; lvl2.childControlHeight = true; lvl2.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp.GetComponent<RectTransform>(); sr.content = crt;
            hud.mutationListRoot = crt;

            scrim.SetActive(false);
            hud.mutationModal = scrim;
        }

        static void BuildDialogueModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var modal = CreateSlicedPanel("DialogueModal", safeRt, icons.frameChitinPanel, new Color(0.095f, 0.068f, 0.044f, 0.98f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.03f, 0.115f); mrt.anchorMax = new Vector2(0.680f, 0.315f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;
            var hl = modal.AddComponent<HorizontalLayoutGroup>(); hl.padding = new RectOffset(14, 18, 12, 12); hl.spacing = 16f;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var pFrame = CreateSlicedPanel("QueenPortraitFrame", modal.transform, icons.frameAmberCard, BeeKingTheme.QueenGoldGlow);
            var pLe = pFrame.AddComponent<LayoutElement>(); pLe.minWidth = 176f; pLe.preferredWidth = 176f; pLe.minHeight = 176f; pLe.preferredHeight = 176f;
            hud.imgDialoguePortraitFrame = pFrame.GetComponent<UnityEngine.UI.Image>();
            var pImgGo = CreateUI("QueenPortraitImg", pFrame.transform);
            var pRt = pImgGo.GetComponent<RectTransform>(); StretchFull(pRt); pRt.offsetMin = new Vector2(5f, 5f); pRt.offsetMax = new Vector2(-5f, -5f);
            hud.imgDialoguePortrait = pImgGo.AddComponent<UnityEngine.UI.Image>();
            hud.imgDialoguePortrait.preserveAspect = true;
            hud.imgDialoguePortrait.sprite = Resources.Load<Sprite>("Portraits/QueenPortrait_Regal") ?? icons.iconQueen;

            var col = CreateUI("DialogueContentCol", modal.transform);
            var colLe = col.AddComponent<LayoutElement>(); colLe.flexibleWidth = 1f; colLe.minHeight = 176f; colLe.preferredHeight = 176f;
            var vl = col.AddComponent<VerticalLayoutGroup>(); vl.spacing = 6f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            var hdr = CreateUI("DlgHeader", col.transform);
            var hLe = hdr.AddComponent<LayoutElement>(); hLe.minHeight = 30f; hLe.preferredHeight = 30f; hLe.flexibleHeight = 0f;
            var hhl = hdr.AddComponent<HorizontalLayoutGroup>(); hhl.spacing = 10f; hhl.childAlignment = TextAnchor.MiddleLeft;
            hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            hud.txtDialogueSpeaker = CreateTMP("Speaker", hdr.transform, icons.fontBold, "Nữ Hoàng Mật Vàng", 21, BeeKingTheme.QueenGoldGlow, TextAlignmentOptions.Left);
            hud.txtDialogueSpeaker.gameObject.AddComponent<LayoutElement>().minWidth = 190f;
            hud.txtDialogueSubtitle = CreateTMP("Subtitle", hdr.transform, icons.fontBold, "· Chương 1 · Phấn Hoa Thức Tỉnh", 15, BeeKingTheme.TextSecondary, TextAlignmentOptions.Left);
            hud.txtDialogueSubtitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.txtDialogueProgress = CreateTMP("Progress", hdr.transform, icons.fontBold, "1 / 4", 15, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Right);
            hud.txtDialogueProgress.gameObject.AddComponent<LayoutElement>().minWidth = 56f;

            var div = CreateUI("DlgDiv", col.transform);
            var dLe = div.AddComponent<LayoutElement>(); dLe.minHeight = 2f; dLe.preferredHeight = 2f; dLe.flexibleHeight = 0f;
            div.AddComponent<UnityEngine.UI.Image>().color = BeeKingTheme.WoodDivider;

            hud.txtDialogueBody = CreateTMP("Body", col.transform, icons.fontRegular, "Lời thoại...", 18, BeeKingTheme.TextPrimary, TextAlignmentOptions.TopLeft);
            hud.txtDialogueBody.lineSpacing = 4f;
            hud.txtDialogueBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var row = CreateUI("DlgBtns", col.transform);
            var rLe = row.AddComponent<LayoutElement>(); rLe.minHeight = 40f; rLe.preferredHeight = 40f; rLe.flexibleHeight = 0f;
            var bhl = row.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 10f; bhl.childAlignment = TextAnchor.MiddleRight;
            bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = false;
            var hint = CreateTMP("DlgHint", row.transform, icons.fontRegular, "Bấm Tiếp để nghe lời chỉ dẫn của Nữ Hoàng", 13, BeeKingTheme.TextMuted, TextAlignmentOptions.Left);
            hint.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.btnDialogueSkip = CreateBtn("BtnSkip", row.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, "Bỏ Qua", icons.fontBold, 16, out _);
            hud.btnDialogueSkip.gameObject.AddComponent<LayoutElement>().minWidth = 110f;
            hud.btnDialogueNext = CreateBtn("BtnNext", row.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Tiếp Tục >", icons.fontBold, 16, out var nLbl);
            nLbl.color = BeeKingTheme.PanelChitin;
            hud.btnDialogueNext.gameObject.AddComponent<LayoutElement>().minWidth = 162f;
            modal.SetActive(false); hud.dialogueModal = modal;
        }

        static void BuildSettingsModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("SettingsModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.85f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.08f, 0.058f, 0.040f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.17f, 0.04f); mrt.anchorMax = new Vector2(0.83f, 0.96f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(24, 24, 16, 16); vl.spacing = 7f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            // Clean Header Bar with Icon, Title & Top-Right Close Button
            var hdr = CreateUI("SetHeaderBar", modal.transform);
            var hLe = hdr.AddComponent<LayoutElement>(); hLe.minHeight = 44f; hLe.preferredHeight = 44f; hLe.flexibleHeight = 0f;
            var hhl = hdr.AddComponent<HorizontalLayoutGroup>(); hhl.spacing = 10f; hhl.childAlignment = TextAnchor.MiddleLeft;
            hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            var sIc = CreateUI("SetIcon", hdr.transform);
            var sicLe = sIc.AddComponent<LayoutElement>(); sicLe.minWidth = 30f; sicLe.preferredWidth = 30f; sicLe.minHeight = 30f; sicLe.preferredHeight = 30f;
            var sicImg = sIc.AddComponent<UnityEngine.UI.Image>(); sicImg.sprite = icons.iconNavSettings; sicImg.preserveAspect = true; sicImg.raycastTarget = false;

            var sttl = CreateTMP("SetHeader", hdr.transform, icons.fontBold, "CÀI ĐẶT DI ĐỘNG · ÂM THANH & ĐỒ HỌA", 22, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            sttl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            hud.btnSettingsClose = CreateBtn("BtnSetClose", hdr.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Đóng", icons.fontBold, 16, out var setClsLbl);
            setClsLbl.color = BeeKingTheme.PanelChitin;
            var scLe = hud.btnSettingsClose.gameObject.AddComponent<LayoutElement>(); scLe.minWidth = 104f; scLe.preferredWidth = 104f; scLe.minHeight = 40f; scLe.preferredHeight = 40f;

            var bodyWrap = CreateUI("SettingsList", modal.transform);
            bodyWrap.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var bvl = bodyWrap.AddComponent<VerticalLayoutGroup>(); bvl.spacing = 6f;
            bvl.childControlWidth = true; bvl.childControlHeight = true; bvl.childForceExpandHeight = false;

            hud.sliderMusic = CreateSliderRow(bodyWrap.transform, icons, "Âm Lượng Nhạc Nền");
            hud.sliderSfx = CreateSliderRow(bodyWrap.transform, icons, "Âm Lượng Hiệu Ứng");

            // Mobile Graphics Quality Segmented Row (Thấp / Trung / Cao)
            var gfxRow = CreateSlicedPanel("GfxRow", bodyWrap.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var gLe = gfxRow.AddComponent<LayoutElement>(); gLe.minHeight = 48f; gLe.preferredHeight = 48f; gLe.flexibleHeight = 0f;
            var ghl = gfxRow.AddComponent<HorizontalLayoutGroup>();
            ghl.padding = new RectOffset(14, 10, 6, 6); ghl.spacing = 8f; ghl.childAlignment = TextAnchor.MiddleLeft;
            ghl.childControlWidth = true; ghl.childControlHeight = true; ghl.childForceExpandWidth = false;
            CreateTMP("GfxLbl", gfxRow.transform, icons.fontBold, "Chất Lượng Đồ Họa (Mobile)", 16, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.btnGfxLow = CreateBtn("BtnGfxLow", gfxRow.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, "Thấp (Mượt)", icons.fontBold, 14, out _);
            hud.btnGfxLow.gameObject.AddComponent<LayoutElement>().minWidth = 112f;
            hud.btnGfxMed = CreateBtn("BtnGfxMed", gfxRow.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Trung", icons.fontBold, 14, out _);
            hud.btnGfxMed.gameObject.AddComponent<LayoutElement>().minWidth = 86f;
            hud.btnGfxHigh = CreateBtn("BtnGfxHigh", gfxRow.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, "Cao", icons.fontBold, 14, out _);
            hud.btnGfxHigh.gameObject.AddComponent<LayoutElement>().minWidth = 80f;

            // Mobile FPS / Battery Saver Segmented Row (30 FPS / 60 FPS)
            var fpsRow = CreateSlicedPanel("FpsRow", bodyWrap.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var fLe = fpsRow.AddComponent<LayoutElement>(); fLe.minHeight = 48f; fLe.preferredHeight = 48f; fLe.flexibleHeight = 0f;
            var fhl2 = fpsRow.AddComponent<HorizontalLayoutGroup>();
            fhl2.padding = new RectOffset(14, 10, 6, 6); fhl2.spacing = 8f; fhl2.childAlignment = TextAnchor.MiddleLeft;
            fhl2.childControlWidth = true; fhl2.childControlHeight = true; fhl2.childForceExpandWidth = false;
            CreateTMP("FpsLbl", fpsRow.transform, icons.fontBold, "Khung Hình & Tiết Kiệm Pin", 16, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.btnFps30 = CreateBtn("BtnFps30", fpsRow.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot, "30 FPS (Pin)", icons.fontBold, 14, out _);
            hud.btnFps30.gameObject.AddComponent<LayoutElement>().minWidth = 122f;
            hud.btnFps60 = CreateBtn("BtnFps60", fpsRow.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "60 FPS (Mượt)", icons.fontBold, 14, out _);
            hud.btnFps60.gameObject.AddComponent<LayoutElement>().minWidth = 128f;

            hud.toggleMute = CreateToggleRow(bodyWrap.transform, icons, "Tắt Toàn Bộ Âm Thanh");
            hud.toggleVibration = CreateToggleRow(bodyWrap.transform, icons, "Rung Phản Hồi Xúc Giác");
            hud.toggleReducedMotion = CreateToggleRow(bodyWrap.transform, icons, "Giảm Chuyển Động Trong Tổ");
            hud.toggleHighContrast = CreateToggleRow(bodyWrap.transform, icons, "Đường Bay Tương Phản Cao");
            hud.toggleShake = CreateToggleRow(bodyWrap.transform, icons, "Rung Camera Khi Giao Tranh");

            // Balanced 4-Button Mobile Action Footer Row
            var actRow = CreateUI("SettingsActionRow", modal.transform);
            var arLe = actRow.AddComponent<LayoutElement>(); arLe.minHeight = 48f; arLe.preferredHeight = 48f; arLe.flexibleHeight = 0f;
            var ahl = actRow.AddComponent<HorizontalLayoutGroup>(); ahl.spacing = 8f; ahl.childControlWidth = true; ahl.childControlHeight = true;
            hud.btnRestartStage = CreateModalBtn(actRow.transform, icons, "Chơi Lại Màn", BeeKingTheme.HazardCrimson, false);
            hud.btnRetryCheckpoint = CreateModalBtn(actRow.transform, icons, "Checkpoint", BeeKingTheme.ElevatedSlot, false);
            hud.btnResetProgress = CreateModalBtn(actRow.transform, icons, "Xóa Tiến Độ C1", new Color(0.38f, 0.12f, 0.10f, 1f), false);
            hud.btnBackToTitle = CreateModalBtn(actRow.transform, icons, "Màn Hình Chính", BeeKingTheme.CardSurface, false);

            scrim.SetActive(false);
            hud.settingsModal = scrim;
        }

        static void BuildBlessingDraftModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("BlessingDraftModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.86f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.085f, 0.062f, 0.042f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.06f, 0.12f); mrt.anchorMax = new Vector2(0.94f, 0.88f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(28, 28, 22, 24); vl.spacing = 14f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            var sub = CreateTMP("BlessingSub", modal.transform, icons.fontBold, "PHƯỚC LÀNH PHẤN HOA · ROGUELIKE BUILD", 15, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Center);
            sub.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            var ttl = CreateTMP("BlessingTitle", modal.transform, icons.fontBold, "CHỌN 1 PHƯỚC LÀNH CƯỜNG HÓA ĐÀN ONG", 28, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
            ttl.enableAutoSizing = true; ttl.fontSizeMin = 20; ttl.fontSizeMax = 28;
            ttl.gameObject.AddComponent<LayoutElement>().minHeight = 38f;
            var hint = CreateTMP("BlessingHint", modal.transform, icons.fontRegular, "Hiệu lực kéo dài suốt chương hiện tại — hãy kết hợp nhiều thẻ tạo lối chơi riêng!", 16, BeeKingTheme.TextSecondary, TextAlignmentOptions.Center);
            hint.gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            var cardRow = CreateUI("BlessingCardRow", modal.transform);
            cardRow.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var hl = cardRow.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 18f; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            for (int i = 0; i < 3; i++)
            {
                var card = CreateSlicedPanel($"BlessingCard_{i}", cardRow.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
                var cbtn = card.AddComponent<UnityEngine.UI.Button>();
                BeeKingTheme.ApplyButtonColors(cbtn, Color.white, new Color(1.08f, 1.08f, 1.08f, 1f), new Color(0.86f, 0.86f, 0.86f, 1f), BeeKingTheme.AccentDisabled);
                var cvl = card.AddComponent<VerticalLayoutGroup>();
                cvl.padding = new RectOffset(20, 20, 18, 18); cvl.spacing = 12f;
                cvl.childAlignment = TextAnchor.UpperCenter;
                cvl.childControlWidth = true; cvl.childControlHeight = true; cvl.childForceExpandHeight = false;

                var accentBar = CreateUI("AccentBar", card.transform);
                var abLe = accentBar.AddComponent<LayoutElement>(); abLe.minHeight = 8f; abLe.preferredHeight = 8f; abLe.flexibleHeight = 0f;
                var abImg = accentBar.AddComponent<UnityEngine.UI.Image>(); abImg.color = BeeKingTheme.AccentAmber; abImg.raycastTarget = false;

                var tag = CreateTMP("Tag", card.transform, icons.fontBold, "PHƯỚC LÀNH", 14, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Center);
                tag.gameObject.AddComponent<LayoutElement>().minHeight = 22f;

                var iconWrap = CreateUI("IconWrap", card.transform);
                var iwLe = iconWrap.AddComponent<LayoutElement>(); iwLe.minHeight = 148f; iwLe.preferredHeight = 152f; iwLe.flexibleHeight = 0f;
                var icGo = CreateUI("BlessingIcon", iconWrap.transform);
                var icRt = icGo.GetComponent<RectTransform>();
                icRt.anchorMin = new Vector2(0.5f, 0.5f); icRt.anchorMax = new Vector2(0.5f, 0.5f);
                icRt.sizeDelta = new Vector2(146f, 146f);
                var icImg = icGo.AddComponent<UnityEngine.UI.Image>();
                icImg.sprite = icons.GetBlessingIcon((BlessingId)i);
                icImg.preserveAspect = true;
                icImg.raycastTarget = false;

                var title = CreateTMP("Title", card.transform, icons.fontBold, "Tên Phước Lành", 22, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
                title.enableAutoSizing = true; title.fontSizeMin = 16; title.fontSizeMax = 22;
                title.gameObject.AddComponent<LayoutElement>().minHeight = 32f;

                var desc = CreateTMP("Desc", card.transform, icons.fontRegular, "Mô tả chi tiết hiệu ứng...", 16, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
                desc.lineSpacing = 4f;
                desc.enableAutoSizing = true; desc.fontSizeMin = 13; desc.fontSizeMax = 17;
                desc.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

                var pickPill = CreateSlicedPanel("PickPill", card.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber);
                var ppLe = pickPill.AddComponent<LayoutElement>(); ppLe.minHeight = 48f; ppLe.preferredHeight = 48f; ppLe.flexibleHeight = 0f;
                var ppLbl = CreateTMP("PickLbl", pickPill.transform, icons.fontBold, "CHỌN THẺ NÀY", 17, BeeKingTheme.PanelChitin, TextAlignmentOptions.Center);
                StretchFull(ppLbl.GetComponent<RectTransform>());

                hud.btnBlessingCards[i] = cbtn;
                hud.imgBlessingAccents[i] = abImg;
                hud.imgBlessingIcons[i] = icImg;
                hud.txtBlessingTags[i] = tag;
                hud.txtBlessingTitles[i] = title;
                hud.txtBlessingDescs[i] = desc;
            }

            scrim.SetActive(false);
            hud.blessingModal = scrim;
        }

        static void BuildBlessingOverviewModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("BlessingOverviewModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.86f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.085f, 0.062f, 0.042f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.14f, 0.10f); mrt.anchorMax = new Vector2(0.86f, 0.90f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(28, 28, 22, 22); vl.spacing = 14f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            var hdr = CreateUI("OverviewHdr", modal.transform);
            var hLe = hdr.AddComponent<LayoutElement>(); hLe.minHeight = 52f; hLe.preferredHeight = 52f; hLe.flexibleHeight = 0f;
            var hhl = hdr.AddComponent<HorizontalLayoutGroup>(); hhl.spacing = 12f; hhl.childAlignment = TextAnchor.MiddleLeft;
            hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            var ttl = CreateTMP("OverviewTitle", hdr.transform, icons.fontBold, "THẺ PHƯỚC LÀNH ĐÃ CHỌN", 26, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            ttl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            hud.txtBlessingOverviewSummary = CreateTMP("OverviewCount", hdr.transform, icons.fontBold, "0/4 Thẻ", 18, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Right);
            hud.txtBlessingOverviewSummary.gameObject.AddComponent<LayoutElement>().minWidth = 120f;

            hud.btnBlessingOverviewClose = CreateBtn("BtnOverviewClose", hdr.transform, icons.frameGoldButton, BeeKingTheme.HazardCrimson, "Đóng", icons.fontBold, 17, out _);
            var cLe = hud.btnBlessingOverviewClose.gameObject.AddComponent<LayoutElement>(); cLe.minWidth = 112f; cLe.preferredWidth = 112f;

            var scrollPanel = CreateSlicedPanel("OverviewScroll", modal.transform, icons.frameAmberCard, new Color(0.10f, 0.075f, 0.048f, 0.96f));
            scrollPanel.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var sr = scrollPanel.AddComponent<UnityEngine.UI.ScrollRect>(); sr.horizontal = false; sr.vertical = true;
            var vp = CreateUI("VP", scrollPanel.transform); StretchFull(vp.GetComponent<RectTransform>()); vp.AddComponent<RectMask2D>();
            vp.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.01f);
            var content = CreateUI("Content", vp.transform);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = Vector2.zero;
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(24, 24, 20, 20);
            grid.cellSize = new Vector2(270f, 250f);
            grid.spacing = new Vector2(22f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp.GetComponent<RectTransform>(); sr.content = crt;
            hud.blessingOverviewListRoot = crt;

            // Tap-to-Inspect Card Detail Panel at bottom of Blessing Gallery
            var detPanel = CreateSlicedPanel("BlessingDetailPanel", modal.transform, icons.frameAmberCard, new Color(0.14f, 0.10f, 0.06f, 0.98f));
            var dLe = detPanel.AddComponent<LayoutElement>(); dLe.minHeight = 96f; dLe.preferredHeight = 100f; dLe.flexibleHeight = 0f;
            var dhl = detPanel.AddComponent<HorizontalLayoutGroup>();
            dhl.padding = new RectOffset(18, 18, 10, 10); dhl.spacing = 16f; dhl.childAlignment = TextAnchor.MiddleLeft;
            dhl.childControlWidth = true; dhl.childControlHeight = true; dhl.childForceExpandWidth = false; dhl.childForceExpandHeight = false;

            var dIcGo = CreateUI("DetailIcon", detPanel.transform);
            var dicLe = dIcGo.AddComponent<LayoutElement>(); dicLe.minWidth = 68f; dicLe.preferredWidth = 68f; dicLe.minHeight = 68f; dicLe.preferredHeight = 68f;
            hud.imgBlessingDetailIcon = dIcGo.AddComponent<UnityEngine.UI.Image>();
            hud.imgBlessingDetailIcon.preserveAspect = true; hud.imgBlessingDetailIcon.raycastTarget = false;

            var dTxtCol = CreateUI("DetailTextCol", detPanel.transform);
            dTxtCol.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var dvl = dTxtCol.AddComponent<VerticalLayoutGroup>();
            dvl.spacing = 4f; dvl.childAlignment = TextAnchor.MiddleLeft; dvl.childControlWidth = true; dvl.childControlHeight = true; dvl.childForceExpandHeight = false;
            hud.txtBlessingDetailTitle = CreateTMP("DetailTitle", dTxtCol.transform, icons.fontBold, "Chạm vào thẻ để xem hiệu ứng", 20, BeeKingTheme.NectarGold, TextAlignmentOptions.Left);
            hud.txtBlessingDetailTitle.gameObject.AddComponent<LayoutElement>().minHeight = 28f;
            hud.txtBlessingDetailDesc = CreateTMP("DetailDesc", dTxtCol.transform, icons.fontRegular, "Chọn bất kỳ thẻ Phước Lành nào phía trên để xem thông tin chi tiết.", 16, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            hud.txtBlessingDetailDesc.enableAutoSizing = true; hud.txtBlessingDetailDesc.fontSizeMin = 13; hud.txtBlessingDetailDesc.fontSizeMax = 16;
            hud.txtBlessingDetailDesc.gameObject.AddComponent<LayoutElement>().minHeight = 42f;
            hud.blessingDetailPanel = detPanel;

            scrim.SetActive(false);
            hud.blessingOverviewModal = scrim;
        }

        static void BuildDualBattlePiPPanel(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var panel = CreateSlicedPanel("DualBattlePiPPanel", safeRt, icons.frameDangerBanner ? icons.frameDangerBanner : icons.frameChitinPanel, new Color(0.24f, 0.06f, 0.05f, 0.97f));
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.01f, 0.112f); prt.anchorMax = new Vector2(0.295f, 0.495f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;

            var vl = panel.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(10, 10, 8, 8); vl.spacing = 6f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            hud.txtDualHiveAlert = CreateTMP("DualHiveAlert", panel.transform, icons.fontBold, "CẢNH BÁO! TỔ BỊ TẤN CÔNG · HP: 180/180", 15, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center);
            hud.txtDualHiveAlert.enableAutoSizing = true; hud.txtDualHiveAlert.fontSizeMin = 12; hud.txtDualHiveAlert.fontSizeMax = 15;
            hud.txtDualHiveAlert.gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            var hpBg = CreateUI("DualHiveHpBg", panel.transform);
            var hLe = hpBg.AddComponent<LayoutElement>(); hLe.minHeight = 10f; hLe.preferredHeight = 10f; hLe.flexibleHeight = 0f;
            hpBg.AddComponent<UnityEngine.UI.Image>().color = new Color(0.08f, 0.04f, 0.04f, 0.92f);
            var hpFillGo = CreateUI("Fill", hpBg.transform); StretchFull(hpFillGo.GetComponent<RectTransform>());
            var hpFill = hpFillGo.AddComponent<UnityEngine.UI.Image>();
            hpFill.sprite = icons.frameGoldButton; hpFill.type = UnityEngine.UI.Image.Type.Filled; hpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            hpFill.color = BeeKingTheme.MossSafe; hpFill.raycastTarget = false;
            hud.imgDualHiveHpFill = hpFill;

            var feedWrap = CreateOpaqueBackdrop("DualHiveFeedWrap", panel.transform, new Color(0.05f, 0.04f, 0.03f, 1f));
            var fwLe = feedWrap.AddComponent<LayoutElement>(); fwLe.minHeight = 175f; fwLe.flexibleHeight = 1f;
            var rawGo = CreateUI("DualHiveFeedRaw", feedWrap.transform);
            var rawRt = rawGo.GetComponent<RectTransform>(); StretchFull(rawRt);
            rawRt.offsetMin = new Vector2(3, 3); rawRt.offsetMax = new Vector2(-3, -3);
            hud.imgDualHiveFeed = rawGo.AddComponent<UnityEngine.UI.RawImage>();
            hud.imgDualHiveFeed.raycastTarget = false;

            var btnRow = CreateUI("DualBattleBtnRow", panel.transform);
            var brLe = btnRow.AddComponent<LayoutElement>(); brLe.minHeight = 46f; brLe.preferredHeight = 48f; brLe.flexibleHeight = 0f;
            var bhl = btnRow.AddComponent<HorizontalLayoutGroup>(); bhl.spacing = 6f; bhl.childControlWidth = true; bhl.childControlHeight = true;

            hud.btnDualRecallDefend = CreateBtn("BtnDualRecall", btnRow.transform, icons.frameGoldButton, BeeKingTheme.HazardCrimson, "ĐIỀU QUÂN VỀ CỨU TỔ!", icons.fontBold, 14, out var rl);
            rl.enableAutoSizing = true; rl.fontSizeMin = 11; rl.fontSizeMax = 14;
            hud.btnDualRecallDefend.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.6f;

            hud.btnDualViewHive = CreateBtn("BtnDualViewHive", btnRow.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Vào Tổ", icons.fontBold, 14, out var vl2);
            vl2.color = BeeKingTheme.PanelChitin;
            hud.btnDualViewHive.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.75f;

            panel.SetActive(false);
            hud.dualBattlePipObj = panel;
        }

        static void BuildBattleResultModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("BattleResultModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.80f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.09f, 0.065f, 0.044f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.22f, 0.21f); mrt.anchorMax = new Vector2(0.78f, 0.79f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(30, 30, 24, 24); vl.spacing = 12f;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            var hdrRow = CreateUI("ResultHdr", modal.transform);
            var hLe = hdrRow.AddComponent<LayoutElement>(); hLe.minHeight = 68f; hLe.preferredHeight = 68f; hLe.flexibleHeight = 0f;
            var hhl = hdrRow.AddComponent<HorizontalLayoutGroup>(); hhl.spacing = 14f; hhl.childAlignment = TextAnchor.MiddleCenter;
            hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            var icGo = CreateUI("ResultIcon", hdrRow.transform);
            var icLe = icGo.AddComponent<LayoutElement>(); icLe.minWidth = 60f; icLe.preferredWidth = 60f; icLe.minHeight = 60f; icLe.preferredHeight = 60f;
            hud.imgBattleResultIcon = icGo.AddComponent<UnityEngine.UI.Image>();
            hud.imgBattleResultIcon.sprite = icons.iconBattle ? icons.iconBattle : icons.iconQuest;
            hud.imgBattleResultIcon.preserveAspect = true; hud.imgBattleResultIcon.raycastTarget = false;

            hud.txtBattleResultTitle = CreateTMP("ResultTitle", hdrRow.transform, icons.fontBold, "CHIẾN THẮNG!", 34, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left);
            hud.txtBattleResultTitle.enableAutoSizing = true; hud.txtBattleResultTitle.fontSizeMin = 24; hud.txtBattleResultTitle.fontSizeMax = 34;

            hud.txtBattleResultSubtitle = CreateTMP("ResultSub", modal.transform, icons.fontBold, "Tổng kết trận chiến", 19, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Center);
            hud.txtBattleResultSubtitle.gameObject.AddComponent<LayoutElement>().minHeight = 28f;

            var sumCard = CreateSlicedPanel("SummaryCard", modal.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            sumCard.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var svl = sumCard.AddComponent<VerticalLayoutGroup>(); svl.padding = new RectOffset(18, 18, 14, 14); svl.spacing = 6f;
            svl.childControlWidth = true; svl.childControlHeight = true;
            hud.txtBattleResultSummary = CreateTMP("SummaryBody", sumCard.transform, icons.fontRegular, "", 20, BeeKingTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            hud.txtBattleResultSummary.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var lootCard = CreateSlicedPanel("LootCard", modal.transform, icons.frameAmberCard, new Color(0.14f, 0.27f, 0.16f, 0.98f));
            var lLe = lootCard.AddComponent<LayoutElement>(); lLe.minHeight = 96f; lLe.preferredHeight = 104f; lLe.flexibleHeight = 0f;
            var lvl2 = lootCard.AddComponent<VerticalLayoutGroup>(); lvl2.padding = new RectOffset(18, 18, 10, 10); lvl2.spacing = 4f;
            lvl2.childControlWidth = true; lvl2.childControlHeight = true;
            CreateTMP("LootHdr", lootCard.transform, icons.fontBold, "CHIẾN LỢI PHẨM THU HOẠCH ĐƯỢC", 16, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            hud.txtBattleResultLoot = CreateTMP("LootBody", lootCard.transform, icons.fontBold, "+20 Mật · +14 Phấn · +10 Sáp · +2 Dấu", 22, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
            hud.txtBattleResultLoot.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            hud.battleResultLootBox = lootCard;

            var footer = CreateUI("ResultFooter", modal.transform);
            var fLe = footer.AddComponent<LayoutElement>(); fLe.minHeight = 62f; fLe.preferredHeight = 62f; fLe.flexibleHeight = 0f;
            var fhl = footer.AddComponent<HorizontalLayoutGroup>(); fhl.spacing = 12f; fhl.childControlWidth = true; fhl.childControlHeight = true;

            hud.btnBattleResultClaim = CreateModalBtn(footer.transform, icons, "NHẬN CHIẾN LỢI PHẨM", BeeKingTheme.MossSafe, false);
            hud.btnBattleResultClaim.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.btnBattleResultRetry = CreateModalBtn(footer.transform, icons, "Chơi Lại Checkpoint", BeeKingTheme.AccentAmber, true);
            hud.btnBattleResultRetry.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.8f;
            hud.btnBattleResultRetry.gameObject.SetActive(false);

            scrim.SetActive(false);
            hud.battleResultModal = scrim;
        }

        static void BuildVictoryModal(RectTransform safeRt, BeeKingIcons icons, BeeKingHUDController hud)
        {
            var scrim = CreateOpaqueBackdrop("VictoryModal", safeRt, new Color(0.02f, 0.015f, 0.01f, 0.88f));
            StretchFull(scrim.GetComponent<RectTransform>());
            var modal = CreateSlicedPanel("Card", scrim.transform, icons.frameChitinPanel, new Color(0.08f, 0.058f, 0.040f, 0.99f));
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.14f, 0.07f); mrt.anchorMax = new Vector2(0.86f, 0.93f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;

            var vl = modal.AddComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(28, 28, 20, 20); vl.spacing = 12f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            // TOP SHAREABLE RANK CREST HEADER (Hex Rank Badge S/A/B + Title + Score + Verdict)
            var topRow = CreateSlicedPanel("RankBannerRow", modal.transform, icons.frameAmberCard, new Color(0.14f, 0.10f, 0.06f, 0.96f));
            var trLe = topRow.AddComponent<LayoutElement>(); trLe.minHeight = 132f; trLe.preferredHeight = 136f; trLe.flexibleHeight = 0f;
            var thl = topRow.AddComponent<HorizontalLayoutGroup>();
            thl.padding = new RectOffset(20, 20, 12, 12); thl.spacing = 18f; thl.childAlignment = TextAnchor.MiddleLeft;
            thl.childControlWidth = true; thl.childControlHeight = true; thl.childForceExpandWidth = false;

            var badgeGo = CreateUI("RankHexBadge", topRow.transform);
            var bLe = badgeGo.AddComponent<LayoutElement>(); bLe.minWidth = 108f; bLe.preferredWidth = 108f; bLe.minHeight = 108f; bLe.preferredHeight = 108f;
            hud.imgVictoryRankBadge = badgeGo.AddComponent<UnityEngine.UI.Image>();
            hud.imgVictoryRankBadge.sprite = icons.hexBadge ? icons.hexBadge : icons.frameGoldButton;
            hud.imgVictoryRankBadge.color = BeeKingTheme.NectarGold;
            hud.imgVictoryRankBadge.preserveAspect = true;
            hud.txtVictoryRankGrade = CreateTMP("RankGrade", badgeGo.transform, icons.fontBold, "S", 52, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
            StretchFull(hud.txtVictoryRankGrade.GetComponent<RectTransform>());

            var titleCol = CreateUI("RankTitleCol", topRow.transform);
            titleCol.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var tvl = titleCol.AddComponent<VerticalLayoutGroup>(); tvl.spacing = 4f; tvl.childAlignment = TextAnchor.MiddleLeft;
            tvl.childControlWidth = true; tvl.childControlHeight = true; tvl.childForceExpandHeight = false;
            hud.txtVictoryHeader = CreateTMP("VicTitle", titleCol.transform, icons.fontBold, "CHIẾN THẮNG CHƯƠNG!", 30, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left);
            hud.txtVictoryHeader.enableAutoSizing = true; hud.txtVictoryHeader.fontSizeMin = 20; hud.txtVictoryHeader.fontSizeMax = 30;
            hud.txtVictoryHeader.gameObject.AddComponent<LayoutElement>().minHeight = 36f;
            hud.txtVictoryScore = CreateTMP("VicScore", titleCol.transform, icons.fontBold, "ĐIỂM: 4,200 · THẺ THÀNH TÍCH VƯƠNG QUỐC MÙA HOA", 18, BeeKingTheme.AdaptationJade, TextAlignmentOptions.Left);
            hud.txtVictoryScore.gameObject.AddComponent<LayoutElement>().minHeight = 26f;
            hud.txtVictoryVerdict = CreateTMP("VicVerdict", titleCol.transform, icons.fontRegular, "CHIẾN THẮNG SẮC BÉN · ĐỈNH CAO!", 16, BeeKingTheme.BeeswaxCream, TextAlignmentOptions.Left);
            hud.txtVictoryVerdict.gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            var statsCard = CreateSlicedPanel("VicStatsCard", modal.transform, icons.frameAmberCard, BeeKingTheme.CardSurface);
            statsCard.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var svl = statsCard.AddComponent<VerticalLayoutGroup>(); svl.padding = new RectOffset(22, 22, 14, 14); svl.childControlWidth = true; svl.childControlHeight = true;
            hud.txtVictoryStats = CreateTMP("VicStats", statsCard.transform, icons.fontRegular, "", 18, BeeKingTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            hud.txtVictoryStats.enableAutoSizing = true; hud.txtVictoryStats.fontSizeMin = 14; hud.txtVictoryStats.fontSizeMax = 19;
            hud.txtVictoryStats.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // SHAREABLE BUILD SHOWCASE STRIP (Displays Icons of Active Roguelike Blessings from this run!)
            var buildRow = CreateSlicedPanel("VicBuildStrip", modal.transform, icons.frameAmberCard, new Color(0.11f, 0.085f, 0.055f, 0.96f));
            var brLe = buildRow.AddComponent<LayoutElement>(); brLe.minHeight = 76f; brLe.preferredHeight = 78f; brLe.flexibleHeight = 0f;
            var bhl = buildRow.AddComponent<HorizontalLayoutGroup>();
            bhl.padding = new RectOffset(16, 16, 8, 8); bhl.spacing = 10f; bhl.childAlignment = TextAnchor.MiddleLeft;
            bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = false;
            var bTitle = CreateTMP("BuildLbl", buildRow.transform, icons.fontBold, "THẺ PHƯỚC LÀNH:", 15, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left);
            bTitle.gameObject.AddComponent<LayoutElement>().minWidth = 152f;
            hud.victoryBlessingIcons = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6; i++)
            {
                var icGo = CreateUI($"VicBlessIcon_{i}", buildRow.transform);
                var ile = icGo.AddComponent<LayoutElement>(); ile.minWidth = 56f; ile.preferredWidth = 56f; ile.minHeight = 56f; ile.preferredHeight = 56f;
                var img = icGo.AddComponent<UnityEngine.UI.Image>();
                img.preserveAspect = true; img.raycastTarget = false;
                icGo.SetActive(false);
                hud.victoryBlessingIcons[i] = img;
            }
            hud.txtVictoryBuildEmpty = CreateTMP("BuildEmpty", buildRow.transform, icons.fontRegular, "Chưa trang bị thẻ Phước Lành", 15, BeeKingTheme.TextMuted, TextAlignmentOptions.Left);
            hud.txtVictoryBuildEmpty.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.victoryBuildStrip = buildRow;

            var footer = CreateUI("VicFooter", modal.transform);
            var fLe = footer.AddComponent<LayoutElement>(); fLe.minHeight = 54f; fLe.preferredHeight = 54f; fLe.flexibleHeight = 0f;
            var fhl = footer.AddComponent<HorizontalLayoutGroup>(); fhl.spacing = 12f; fhl.childControlWidth = true; fhl.childControlHeight = true;
            hud.btnVictoryTitle = CreateModalBtn(footer.transform, icons, "Về Màn Hình Chính", BeeKingTheme.ElevatedSlot, false);
            hud.btnVictoryEndless = CreateModalBtn(footer.transform, icons, "Tiếp Tục Chương Mới", BeeKingTheme.AccentAmber, true);

            scrim.SetActive(false);
            hud.victoryModal = scrim;

            // CHAPTER 6 ANCIENT TREE BLOOM FINALE CINEMATIC BANNER
            var finBar = CreateSlicedPanel("AncientTreeFinaleBanner", safeRt, icons.frameChitinPanel, new Color(0.11f, 0.08f, 0.04f, 0.94f));
            var frt = finBar.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0.10f, 0.045f); frt.anchorMax = new Vector2(0.90f, 0.165f);
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var finHl = finBar.AddComponent<HorizontalLayoutGroup>();
            finHl.padding = new RectOffset(24, 20, 12, 12); finHl.spacing = 16f; finHl.childAlignment = TextAnchor.MiddleLeft;
            finHl.childControlWidth = true; finHl.childControlHeight = true; finHl.childForceExpandWidth = false;

            var finTxt = CreateTMP("FinaleText", finBar.transform, icons.fontBold,
                "GIỌT MẬT TINH KHIẾT ĐÃ THẤM VÀO LÕI CÂY CỔ THỤ — RỪNG GIÀ BỪNG NỞ MÙA HOA MỚI!", 20, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Left);
            finTxt.enableAutoSizing = true; finTxt.fontSizeMin = 15; finTxt.fontSizeMax = 21;
            finTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            hud.btnSkipFinale = CreateBtn("BtnSkipFinale", finBar.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber, "Xem Thẻ Xếp Hạng >", icons.fontBold, 16, out var fl);
            fl.color = BeeKingTheme.PanelChitin;
            hud.btnSkipFinale.gameObject.AddComponent<LayoutElement>().minWidth = 205f;
            finBar.SetActive(false);
            hud.finaleBannerObj = finBar;
        }

        static UnityEngine.UI.Slider CreateSliderRow(Transform parent, BeeKingIcons icons, string title)
        {
            var row = CreateSlicedPanel("Slider_" + title, parent, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var rLe = row.AddComponent<LayoutElement>(); rLe.minHeight = 48f; rLe.preferredHeight = 48f; rLe.flexibleHeight = 0f;
            var hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(16, 18, 6, 6); hl.spacing = 16f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var lbl = CreateTMP("Lbl", row.transform, icons.fontRegular, title, 17, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var sGo = CreateUI("Slider", row.transform);
            var sLe = sGo.AddComponent<LayoutElement>(); sLe.minWidth = 285f; sLe.preferredWidth = 295f; sLe.minHeight = 24f; sLe.preferredHeight = 24f;
            var s = sGo.AddComponent<UnityEngine.UI.Slider>();
            s.minValue = 0f; s.maxValue = 1f; s.value = 0.8f;

            var bg = CreateSlicedPanel("Bg", sGo.transform, icons.frameChitinPanel, new Color(0.08f, 0.06f, 0.04f, 0.96f));
            var bgRt = bg.GetComponent<RectTransform>(); StretchFull(bgRt);
            bgRt.offsetMin = new Vector2(0f, 5f); bgRt.offsetMax = new Vector2(0f, -5f);

            var fillArea = CreateUI("FillArea", sGo.transform);
            var faRt = fillArea.GetComponent<RectTransform>(); StretchFull(faRt);
            faRt.offsetMin = new Vector2(3f, 7f); faRt.offsetMax = new Vector2(-3f, -7f);

            var fill = CreateSlicedPanel("Fill", fillArea.transform, icons.frameGoldButton, BeeKingTheme.AccentAmber);
            var fillRt = fill.GetComponent<RectTransform>(); StretchFull(fillRt);

            var handleSlide = CreateUI("HandleSlideArea", sGo.transform);
            var hsRt = handleSlide.GetComponent<RectTransform>(); StretchFull(hsRt);
            hsRt.offsetMin = new Vector2(8f, 0f); hsRt.offsetMax = new Vector2(-8f, 0f);

            var handle = CreateUI("Handle", handleSlide.transform);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(20f, 20f);
            var hImg = handle.AddComponent<UnityEngine.UI.Image>();
            hImg.sprite = icons.hexBadge ? icons.hexBadge : icons.frameGoldButton;
            hImg.preserveAspect = true;
            hImg.color = BeeKingTheme.PollenSaffron;

            s.fillRect = fillRt;
            s.handleRect = hRt;
            s.targetGraphic = hImg;
            return s;
        }

        static UnityEngine.UI.Toggle CreateToggleRow(Transform parent, BeeKingIcons icons, string title)
        {
            var row = CreateSlicedPanel("Toggle_" + title, parent, icons.frameAmberCard, BeeKingTheme.CardSurface);
            var rLe = row.AddComponent<LayoutElement>(); rLe.minHeight = 44f; rLe.preferredHeight = 44f; rLe.flexibleHeight = 0f;
            var hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(16, 16, 6, 6); hl.spacing = 12f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var box = CreateSlicedPanel("CheckBg", row.transform, icons.frameGoldButton, BeeKingTheme.ElevatedSlot);
            var ble = box.AddComponent<LayoutElement>(); ble.minWidth = 28f; ble.preferredWidth = 28f; ble.minHeight = 28f; ble.preferredHeight = 28f;

            // CRITICAL FIX: Zero offsetMin/offsetMax after setting anchorMin/anchorMax so Checkmark stays strictly inside the 28x28 box!
            var chk = CreateUI("Checkmark", box.transform);
            var crt = chk.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.18f, 0.18f); crt.anchorMax = new Vector2(0.82f, 0.82f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var cImg = chk.AddComponent<UnityEngine.UI.Image>();
            cImg.sprite = icons.hexBadge ? icons.hexBadge : icons.frameGoldButton;
            cImg.preserveAspect = true;
            cImg.color = BeeKingTheme.AccentAmber;
            cImg.raycastTarget = false;

            var lbl = CreateTMP("Lbl", row.transform, icons.fontRegular, title, 17, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var t = row.AddComponent<UnityEngine.UI.Toggle>();
            t.targetGraphic = box.GetComponent<UnityEngine.UI.Image>();
            t.graphic = cImg;
            return t;
        }

        static UnityEngine.UI.Button CreateModalBtn(Transform parent, BeeKingIcons icons, string label, Color col, bool darkText)
        {
            var btn = CreateBtn("Btn_" + label, parent, icons.frameGoldButton, col, label, icons.fontBold, 18, out var tmp);
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 13; tmp.fontSizeMax = 18;
            var le = btn.gameObject.AddComponent<LayoutElement>(); le.minHeight = 48f; le.preferredHeight = 48f; le.flexibleHeight = 0f;
            if (darkText) tmp.color = BeeKingTheme.PanelChitin;
            return btn;
        }

        static UnityEngine.UI.Button CreateBtn(string name, Transform parent, Sprite sprite, Color color, string text, TMP_FontAsset font, float size, out TextMeshProUGUI label)
        {
            var go = CreateUI(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>(); img.sprite = sprite; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = color;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.1f, 1.1f, 1.1f, 1f), new Color(0.85f, 0.85f, 0.85f, 1f), BeeKingTheme.AccentDisabled);
            label = CreateTMP("Label", go.transform, font, text, size, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
            label.raycastTarget = false; StretchFull(label.GetComponent<RectTransform>());
            return btn;
        }

        static GameObject CreateOpaqueBackdrop(string name, Transform parent, Color color)
        {
            var go = CreateUI(name, parent); go.AddComponent<UnityEngine.UI.Image>().color = color; return go;
        }

        static GameObject CreateSlicedPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = CreateUI(name, parent); var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = color; return go;
        }

        static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = CreateUI(name, parent); var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font; if (font && font.material) tmp.fontSharedMaterial = font.material;
            tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal; tmp.raycastTarget = false;
            return tmp;
        }

        static GameObject CreateUI(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return go; }
        static void StretchFull(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        static void SetLayerRecursive(GameObject go, int layer) { go.layer = layer; foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer); }
    }
}
