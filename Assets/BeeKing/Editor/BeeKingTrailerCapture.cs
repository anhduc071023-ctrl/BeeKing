using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using BeeKing.Data;
using BeeKing.Simulation;
using BeeKing.Presentation;
using BeeKing.UI;

namespace BeeKing.Editor
{
    /// <summary>
    /// Deterministic 1920x1080 20fps gameplay footage recorder for BeeKing Marketing Trailer.
    /// Captures 8 live animated gameplay clips into Temp/TrailerFrames/clipXX/frame_XXXX.jpg
    /// with full 3D worlds + live UGUI HUD overlay.
    /// </summary>
    public static class BeeKingTrailerCapture
    {
        const int OutW = 1920;
        const int OutH = 1080;
        const int Fps = 20;
        const float Dt = 1f / Fps;

        static void CloseAllModals(BeeKingGameController gc)
        {
            if (!gc || !gc.Hud) return;
            gc.Hud.ClearDialogueSilent();
            if (gc.Hud.titleModal) gc.Hud.titleModal.SetActive(false);
            if (gc.Hud.libraryModal) gc.Hud.libraryModal.SetActive(false);
            if (gc.Hud.mutationModal) gc.Hud.mutationModal.SetActive(false);
            if (gc.Hud.larvaChoiceModal) gc.Hud.larvaChoiceModal.SetActive(false);
            if (gc.Hud.resourceGuideModal) gc.Hud.resourceGuideModal.SetActive(false);
            if (gc.Hud.settingsModal) gc.Hud.settingsModal.SetActive(false);
            if (gc.Hud.blessingModal) gc.Hud.blessingModal.SetActive(false);
            if (gc.Hud.blessingOverviewModal) gc.Hud.blessingOverviewModal.SetActive(false);
            if (gc.Hud.victoryModal) gc.Hud.victoryModal.SetActive(false);
            if (gc.Hud.battleResultModal) gc.Hud.battleResultModal.SetActive(false);
            if (gc.Hud.dialogueModal) gc.Hud.dialogueModal.SetActive(false);
        }

        [MenuItem("Flower Kingdom/9C - Re-Record Clips 05 to 08 (Clean Modals)")]
        public static void RecordClips05To08Only()
        {
            RecordInternal(true);
        }

        [MenuItem("Flower Kingdom/9B - Record Trailer Gameplay Clips (1080p)")]
        public static void RecordAllTrailerClips()
        {
            RecordInternal(false);
        }

        static void RecordInternal(bool only05To08)
        {
            BeeKingBuilder.SetEditorGameViewToLandscape();
            BeeKingIntroPlayer.SkipInTests = true;
            string rootDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "TrailerFrames"));
            if (!only05To08 && Directory.Exists(rootDir)) Directory.Delete(rootDir, true);
            Directory.CreateDirectory(rootDir);

            var scene = EditorSceneManager.OpenScene(BeeKingBuilder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException("Failed to open BeeKingMain scene.");
            var gc = UnityEngine.Object.FindFirstObjectByType<BeeKingGameController>();
            if (!gc) throw new InvalidOperationException("BeeKingGameController missing.");

            var rt = RenderTexture.GetTemporary(OutW, OutH, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(OutW, OutH, TextureFormat.RGB24, false);
            float clock = 0.5f;
            BeeKingDefs.VisualDeltaOverride = Dt;

            void CaptureRange(string clipName, int frames, Camera cam, Action<int, float> perFrame, bool includeUi = true)
            {
                string dir = Path.Combine(rootDir, clipName);
                Directory.CreateDirectory(dir);

                var prevRt = cam.targetTexture;
                var prevEn = cam.enabled;
                var prevActive = RenderTexture.active;

                Action<ScriptableRenderContext, Camera> drawUi = (ctx, rendered) =>
                {
                    if (!includeUi || rendered != cam) return;
                    var cmd = new CommandBuffer { name = "TrailerUiOverlay" };
                    cmd.SetRenderTarget(rt);
                    ctx.ExecuteCommandBuffer(cmd);
                    cmd.Release();
                    ctx.DrawUIOverlay(cam);
                    ctx.Submit();
                };

                RenderPipelineManager.endCameraRendering += drawUi;
                try
                {
                    cam.enabled = true;
                    cam.targetTexture = rt;
                    for (int f = 0; f < frames; f++)
                    {
                        clock += Dt;
                        BeeKingDefs.VisualTimeOverride = clock;
                        perFrame?.Invoke(f, f * Dt);

                        gc.SyncWorldLightingTheme();
                        if (cam == gc.HiveCamera) gc.HiveView.SyncView(gc.Sim, true, true);
                        else if (cam == gc.ValleyCamera) gc.ValleyView.SyncView(gc.Sim, true, true, false);
                        else if (cam == gc.BattleCamera && gc.ArenaView) gc.ArenaView.SyncView(gc.GetActiveAwayBattle() ?? gc.GetCurrentActiveBattle(), true);

                        if (includeUi && gc.Hud)
                        {
                            gc.Hud.RefreshTopAndOverlays();
                            Canvas.ForceUpdateCanvases();
                        }
                        cam.Render();

                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, OutW, OutH), 0, 0);
                        tex.Apply(false);
                        byte[] jpg = tex.EncodeToJPG(88);
                        File.WriteAllBytes(Path.Combine(dir, $"frame_{f:D5}.jpg"), jpg);
                    }
                    Debug.Log($"[TrailerCapture] Recorded {clipName}: {frames} frames ({frames / (float)Fps:0.1f}s)");
                }
                finally
                {
                    RenderPipelineManager.endCameraRendering -= drawUi;
                    RenderTexture.active = prevActive;
                    cam.targetTexture = prevRt;
                    cam.enabled = prevEn;
                }
            }

            try
            {
                if (!only05To08)
                {
                // =========================================================================
                // CLIP 01: Title Menu -> Live 3D Hive Opening (10s = 200 frames)
                // =========================================================================
                var k1 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                k1.colonies[0].nectar = 48; k1.colonies[0].pollen = 28; k1.colonies[0].wax = 24;
                k1.colonies[0].guards = 6; k1.colonies[0].workers = 8; k1.colonies[0].scouts = 2;
                gc.InitSimulation(k1);
                gc.HiveView.Initialize(gc.Registry, gc.HiveCamera);
                gc.ValleyView.Initialize(gc.Registry, gc.ValleyCamera);
                if (gc.ArenaView) gc.ArenaView.Initialize(gc.Registry, gc.BattleCamera);
                gc.Turntable.Initialize(gc.Registry);
                gc.Hud.Bind(gc);
                gc.SetViewMode(ViewMode.Hive);
                gc.Hud.ShowTitleModal(true);
                CaptureRange("clip01_title_hive", 200, gc.HiveCamera, (f, t) =>
                {
                    if (f == 100)
                    {
                        gc.Hud.ShowTitleModal(false);
                        gc.HiveView.SelectTierAndCell(1, 0);
                        gc.Hud.RebuildContextSheet();
                    }
                    gc.Sim.Tick(Dt);
                });

                // =========================================================================
                // CLIP 02: 1-Tier Quality Hive Building, Economy & Military Tech (18s = 360f)
                // =========================================================================
                var k2 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                var m2 = k2.colonies[0];
                m2.queenLevel = 2; m2.nectar = 65; m2.pollen = 42; m2.wax = 36;
                m2.workers = 8; m2.guards = 6; m2.venomSpitters = 4; m2.scouts = 2;
                m2.cells[6].room = RoomType.MutationInstitute; m2.cells[6].buildLeft = 0f;
                m2.cells[7].room = RoomType.GuardStation; m2.cells[7].buildLeft = 0f;
                m2.cells[8].room = RoomType.HealingChamber; m2.cells[8].buildLeft = 0f;
                k2.adaptationMarks = 4;
                gc.InitSimulation(k2);
                gc.SetViewMode(ViewMode.Hive);
                gc.Hud.ShowTitleModal(false);
                gc.Sim.SetAutoForageConfig(NodeId.MotherHive, true, 4, 2);
                gc.HiveView.SelectTierAndCell(1, 0);
                gc.Hud.RebuildContextSheet();
                CaptureRange("clip02_hive_economy", 360, gc.HiveCamera, (f, t) =>
                {
                    if (f == 75) { gc.HiveView.SelectTierAndCell(1, 7); gc.Hud.RebuildContextSheet(); }
                    if (f == 145) { gc.Sim.UpgradeArmyTech(NodeId.MotherHive, 1); gc.Hud.RebuildContextSheet(); }
                    if (f == 210) { gc.Sim.UpgradeArmyTech(NodeId.MotherHive, 2); gc.Hud.RebuildContextSheet(); }
                    if (f == 265) { gc.HiveView.SelectTierAndCell(1, 6); gc.Hud.RebuildContextSheet(); }
                    gc.Sim.Tick(Dt);
                });

                // =========================================================================
                // CLIP 03: World Map, Fog Scouting & Real-Time Shortest-Path Flight (18s = 360f)
                // =========================================================================
                var k3 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                k3.colonies[0].workers = 8; k3.colonies[0].scouts = 4; k3.colonies[0].guards = 6; k3.colonies[0].venomSpitters = 4;
                gc.InitSimulation(k3);
                gc.SetViewMode(ViewMode.WorldMap);
                gc.Hud.ShowTitleModal(false);
                gc.ValleyView.FocusOverview();
                gc.Hud.RebuildContextSheet();
                CaptureRange("clip03_worldmap_flight", 360, gc.ValleyCamera, (f, t) =>
                {
                    if (f == 25)
                    {
                        gc.Sim.DispatchScoutNearestFog(NodeId.MotherHive);
                        gc.Sim.DispatchSquad(NodeId.MotherHive, NodeId.Wildflower, SquadTask.Forage, ResourceType.Nectar, 4, 0, 0, false, SpecialistId.None, MutationId.None);
                        gc.Hud.RebuildContextSheet();
                    }
                    if (f == 140)
                    {
                        gc.Sim.GetNode(NodeId.AntOutpost).discovered = true;
                        gc.Sim.GetNode(NodeId.PumpkinTrellis).discovered = true;
                        gc.Sim.RefreshFogOfWar();
                        gc.Sim.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 4, false, SpecialistId.None, MutationId.None, false, false, "Đội Tiên Phong", 2);
                        gc.ValleyView.SelectNode(NodeId.AntOutpost);
                        gc.Hud.RebuildContextSheet();
                    }
                    gc.Sim.Tick(Dt * 1.4f);
                });

                // =========================================================================
                // CLIP 04: Evolution / Mutation Modal + 3D Bee Library Showcase (18s = 360f)
                // =========================================================================
                var k4 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                k4.adaptationMarks = 5;
                k4.colonies[0].cells[6].room = RoomType.MutationInstitute; k4.colonies[0].cells[6].buildLeft = 0f;
                k4.unlockedMutations.Add(MutationId.WaxArmor);
                k4.unlockedMutations.Add(MutationId.WindWings);
                k4.unlockedMutations.Add(MutationId.LargePollenBasket);
                gc.InitSimulation(k4);
                gc.SetViewMode(ViewMode.Hive);
                gc.Hud.ShowTitleModal(false);
                gc.Hud.OpenMutationModal();
                CaptureRange("clip04_mutations_3d", 360, gc.HiveCamera, (f, t) =>
                {
                    if (f == 110) { if (gc.Hud.mutationModal) gc.Hud.mutationModal.SetActive(false); gc.Hud.OpenLibraryModal(true, BeeRole.ArmorTank, ThreatType.AntRaider); }
                    if (f == 175) gc.Hud.OpenLibraryModal(true, BeeRole.WindAssassin, ThreatType.AntRaider);
                    if (f == 240) gc.Hud.OpenLibraryModal(true, BeeRole.PollenMage, ThreatType.AntRaider);
                    if (f == 300) gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.HornetBoss);
                    gc.Turntable.RotateByDrag(2.4f);
                });
                CloseAllModals(gc);
                } // end !only05To08

                // Ensure views & HUD are bound cleanly when jumping straight to clip 05!
                if (only05To08)
                {
                    gc.HiveView.Initialize(gc.Registry, gc.HiveCamera);
                    gc.ValleyView.Initialize(gc.Registry, gc.ValleyCamera);
                    if (gc.ArenaView) gc.ArenaView.Initialize(gc.Registry, gc.BattleCamera);
                    gc.Turntable.Initialize(gc.Registry);
                    gc.Hud.Bind(gc);
                }

                // =========================================================================
                // CLIP 05: Tactical Swarm Combat + Pollen Bomb + Shield + Flying Reinforce (22s = 440f)
                // =========================================================================
                CloseAllModals(gc);
                var k5 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                k5.chapter = 3;
                k5.unlockedMutations.Add(MutationId.WaxArmor);
                k5.unlockedMutations.Add(MutationId.WindWings);
                k5.unlockedMutations.Add(MutationId.LargePollenBasket);
                k5.activeBlessings.Add(BlessingId.VenomChainBurst);
                k5.activeBlessings.Add(BlessingId.AssassinCritReset);
                var m5 = k5.colonies[0];
                m5.attackTechLevel = 2; m5.armorTechLevel = 2; m5.hasteTechLevel = 2; m5.combatSupportTechLevel = 2;
                m5.guards = 6; m5.armorTanks = 4; m5.windAssassins = 5; m5.venomSpitters = 4; m5.pollenMages = 3;
                gc.InitSimulation(k5);
                gc.Sim.GetNode(NodeId.LonganGrove).discovered = true;
                gc.Sim.GetNode(NodeId.LonganGrove).strongholdActive = true;
                var sq5 = new SquadData { squadId = "sq_tr5", homeColony = NodeId.MotherHive, targetNode = NodeId.LonganGrove, guards = 3, armorTanks = 3, windAssassins = 3, venomSpitters = 3, pollenMages = 2 };
                gc.Sim.State.squads.Add(sq5);
                var bat5 = gc.Sim.LaunchStrongholdAssault(NodeId.LonganGrove, sq5);
                gc.ActiveBattleId = bat5.battleId;
                gc.SetViewMode(ViewMode.BattleArena);
                CloseAllModals(gc);
                gc.Hud.ShowTitleModal(false);
                gc.Hud.RebuildContextSheet();
                CaptureRange("clip05_swarm_combat", 440, gc.BattleCamera, (f, t) =>
                {
                    if (gc.Hud.battleResultModal && gc.Hud.battleResultModal.activeSelf) gc.Hud.battleResultModal.SetActive(false);
                    if (gc.Hud.dialogueModal && gc.Hud.dialogueModal.activeSelf) gc.Hud.ClearDialogueSilent();
                    if (f == 120 && !bat5.isFinished) gc.Sim.Combat.TriggerBattleShield(bat5.battleId);
                    if (f == 195 && !bat5.isFinished) gc.Sim.Combat.TriggerVenomVolley(bat5.battleId);
                    if (f == 250 && !bat5.isFinished)
                    {
                        gc.Sim.SendAllCombatReinforcements(bat5.battleId, NodeId.MotherHive);
                        var rsq = gc.Sim.State.squads.Find(s => s != sq5 && s.targetNode == NodeId.LonganGrove && s.state == SquadState.MovingToTarget);
                        if (rsq != null) rsq.segmentProgress = 0.85f; // visibly arrives shortly after!
                    }
                    gc.ArenaView.SetZoomLevel(Mathf.Lerp(1.10f, 0.92f, Mathf.PingPong(t * 0.08f, 1f)));
                    gc.Sim.Tick(Dt);
                });

                // =========================================================================
                // CLIP 06: Chapter 2 Night Map, Hollow Conquest & Sub-Colony Aid (18s = 360f)
                // =========================================================================
                var k6 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                gc.InitSimulation(k6);
                gc.Campaign.JumpToChapterForTestOrSelect(2);
                gc.Sim.GetNode(NodeId.DitchHollow).discovered = true;
                gc.Sim.GetNode(NodeId.CrossroadsHollow).discovered = true;
                gc.Sim.GetNode(NodeId.CrossroadsHollow).strongholdActive = false;
                gc.Sim.GetNode(NodeId.CrossroadsHollow).isOwned = true;
                var sub6 = BeeKingSimulation.CreateColony(NodeId.CrossroadsHollow, "Tổ Con Ngã Ba", false);
                sub6.guards = 6; sub6.armorTanks = 2; sub6.workers = 4;
                gc.Sim.State.colonies.Add(sub6);
                gc.Sim.RefreshFogOfWar();
                gc.SetViewMode(ViewMode.WorldMap);
                CloseAllModals(gc);
                gc.Hud.ShowTitleModal(false);
                gc.ValleyView.FocusOverview();
                gc.ValleyView.SelectNode(NodeId.DitchHollow);
                gc.Hud.RebuildContextSheet();
                CaptureRange("clip06_night_subcolony", 360, gc.ValleyCamera, (f, t) =>
                {
                    if (gc.Hud.battleResultModal && gc.Hud.battleResultModal.activeSelf) gc.Hud.battleResultModal.SetActive(false);
                    if (gc.Hud.dialogueModal && gc.Hud.dialogueModal.activeSelf) gc.Hud.ClearDialogueSilent();
                    if (f == 110)
                    {
                        gc.Sim.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
                        gc.SetViewMode(ViewMode.WorldMap);
                        gc.Sim.SendInterColonyReinforcements(NodeId.CrossroadsHollow, NodeId.MotherHive);
                        gc.ValleyView.SelectNode(NodeId.CrossroadsHollow);
                        gc.Hud.RebuildContextSheet();
                    }
                    if (f == 235)
                    {
                        gc.SetViewMode(ViewMode.Hive);
                        var hb = gc.GetActiveHiveDefenseBattle();
                        if (hb != null) gc.HiveView.FocusOnHiveBattle(hb);
                        gc.Hud.RebuildContextSheet();
                    }
                    gc.Sim.Tick(Dt * 1.2f);
                });

                // =========================================================================
                // CLIP 07: Epic Boss Fights -> Final Boss HornetBoss (Uy Áp + Global Stun 1.5s!) (28s = 560f)
                // =========================================================================
                // Part 7A: StagBeetleMiniBoss Seismic Slam & Spikes (6s = 120f)
                var k7a = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                k7a.chapter = 5;
                k7a.colonies[0].guards = 5; k7a.colonies[0].armorTanks = 3; k7a.colonies[0].windAssassins = 3; k7a.colonies[0].pollenMages = 2;
                gc.InitSimulation(k7a);
                var sq7a = new SquadData { squadId = "sq_7a", homeColony = NodeId.MotherHive, targetNode = NodeId.BeetleFortress, guards = 4, armorTanks = 3, windAssassins = 3, pollenMages = 2 };
                gc.Sim.State.squads.Add(sq7a);
                var bat7a = gc.Sim.LaunchSkirmishAtNode(NodeId.BeetleFortress, sq7a, new ThreatData { threatId = "th_stag", type = ThreatType.StagBeetleMiniBoss, node = NodeId.BeetleFortress, isActive = true });
                var stag = bat7a.units.Find(u => !u.isPlayer && u.enemyType == ThreatType.StagBeetleMiniBoss);
                if (stag != null) { stag.bossSkillCycle = 0; stag.skillCooldown = 0.6f; }
                gc.ActiveBattleId = bat7a.battleId;
                gc.SetViewMode(ViewMode.BattleArena);
                CloseAllModals(gc);
                gc.Hud.ShowTitleModal(false);
                gc.Hud.RebuildContextSheet();
                CaptureRange("clip07a_boss_stag", 120, gc.BattleCamera, (f, t) =>
                {
                    if (gc.Hud.battleResultModal && gc.Hud.battleResultModal.activeSelf) gc.Hud.battleResultModal.SetActive(false);
                    if (gc.Hud.dialogueModal && gc.Hud.dialogueModal.activeSelf) gc.Hud.ClearDialogueSilent();
                    if (f == 65 && stag != null && !stag.isDying) { stag.bossSkillCycle = 1; stag.skillCooldown = 0.1f; }
                    gc.Sim.Tick(Dt);
                });

                // Part 7B: Chapter 6 Final Boss HornetBoss — Uy Áp Đế Vương + Lôi Đình Toàn Sân Choáng 1.5s! (22s = 440f)
                var k7b = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                k7b.chapter = 6;
                k7b.chapterBossSpawned = true;
                k7b.unlockedMutations.Add(MutationId.WaxArmor);
                k7b.unlockedMutations.Add(MutationId.WindWings);
                k7b.unlockedMutations.Add(MutationId.LargePollenBasket);
                k7b.activeBlessings.Add(BlessingId.WaxShieldPollen);
                k7b.activeBlessings.Add(BlessingId.AssassinCritReset);
                k7b.activeBlessings.Add(BlessingId.VenomChainBurst);
                var m7b = k7b.colonies[0];
                m7b.attackTechLevel = 4; m7b.armorTechLevel = 4; m7b.hasteTechLevel = 4; m7b.combatSupportTechLevel = 4;
                m7b.guards = 6; m7b.armorTanks = 4; m7b.windAssassins = 4; m7b.venomSpitters = 3; m7b.pollenMages = 3;
                gc.InitSimulation(k7b);
                gc.Sim.GetNode(NodeId.LycheeGarden).discovered = true;
                gc.Sim.GetNode(NodeId.LycheeGarden).strongholdActive = true;
                gc.Sim.GetNode(NodeId.LycheeGarden).miniBossPresent = true;
                gc.Sim.GetNode(NodeId.LycheeGarden).miniBossType = ThreatType.HornetBoss;
                var sq7b = new SquadData { squadId = "sq_7b", homeColony = NodeId.MotherHive, targetNode = NodeId.LycheeGarden, guards = 5, armorTanks = 4, windAssassins = 4, venomSpitters = 3, pollenMages = 3 };
                gc.Sim.State.squads.Add(sq7b);
                var bat7b = gc.Sim.LaunchStrongholdAssault(NodeId.LycheeGarden, sq7b);
                var hornet = bat7b.units.Find(u => !u.isPlayer && u.enemyType == ThreatType.HornetBoss);
                if (hornet != null) { hornet.bossSkillCycle = 0; hornet.skillCooldown = 1.2f; }
                gc.ActiveBattleId = bat7b.battleId;
                gc.SetViewMode(ViewMode.BattleArena);
                CloseAllModals(gc);
                gc.Hud.ShowTitleModal(false);
                gc.Hud.RebuildContextSheet();
                CaptureRange("clip07b_final_boss_hornet", 440, gc.BattleCamera, (f, t) =>
                {
                    if (gc.Hud.battleResultModal && gc.Hud.battleResultModal.activeSelf) gc.Hud.battleResultModal.SetActive(false);
                    if (gc.Hud.dialogueModal && gc.Hud.dialogueModal.activeSelf) gc.Hud.ClearDialogueSilent();
                    // Ensure Lôi Đình Đế Vương (Global Stun 1.5s) fires clearly around t=2.8s and Bão Độc Càn Quét around t=10s!
                    if (f == 45 && !bat7b.isFinished) gc.Sim.Combat.TriggerBattleShield(bat7b.battleId);
                    if (f == 180 && hornet != null && !hornet.isDying && !hornet.skillTelegraphActive) { hornet.bossSkillCycle = 1; hornet.skillCooldown = 0.1f; }
                    if (f == 300 && hornet != null && !hornet.isDying && !hornet.skillTelegraphActive) { hornet.bossSkillCycle = 2; hornet.skillCooldown = 0.1f; }
                    gc.ArenaView.SetZoomLevel(Mathf.Lerp(1.08f, 0.90f, Mathf.PingPong(t * 0.09f, 1f)));
                    gc.Sim.Tick(Dt);
                });

                // =========================================================================
                // CLIP 08: Blessing Cards + Chapter 6 Dawn Sunrise Finale (18s = 360f)
                // =========================================================================
                var k8 = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
                gc.InitSimulation(k8);
                gc.Campaign.JumpToChapterForTestOrSelect(6);
                foreach (var n in gc.Sim.State.nodes) { n.discovered = true; n.strongholdActive = false; }
                gc.Sim.RefreshFogOfWar();
                gc.SetViewMode(ViewMode.WorldMap);
                CloseAllModals(gc);
                gc.Hud.ShowTitleModal(false);
                gc.ValleyView.FocusOverview();
                gc.Hud.ShowBlessingDraftModal(new System.Collections.Generic.List<BlessingId> { BlessingId.VenomChainBurst, BlessingId.WaxShieldPollen, BlessingId.AssassinCritReset });
                CaptureRange("clip08_blessings_sunrise", 360, gc.ValleyCamera, (f, t) =>
                {
                    if (gc.Hud.dialogueModal && gc.Hud.dialogueModal.activeSelf) gc.Hud.ClearDialogueSilent();
                    if (f == 110)
                    {
                        if (gc.Hud.blessingModal) gc.Hud.blessingModal.SetActive(false);
                        gc.StartChapter6AncientTreeFinale();
                    }
                    if (f >= 110)
                    {
                        float p = Mathf.Clamp01((f - 110) / 220f);
                        gc.ValleyView.SetAncientTreeSunriseForCapture(p);
                        gc.ValleyView.FocusOverview();
                    }
                });
                gc.FinishAncientTreeFinale();
            }
            finally
            {
                BeeKingDefs.VisualTimeOverride = -1f;
                BeeKingDefs.VisualDeltaOverride = -1f;
                BeeKingIntroPlayer.SkipInTests = false;
                UnityEngine.Object.DestroyImmediate(tex);
                RenderTexture.ReleaseTemporary(rt);
                EditorSceneManager.OpenScene(BeeKingBuilder.ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[TrailerCapture] ALL 9 GAMEPLAY CLIPS RECORDED SUCCESSFULLY to " + rootDir);
        }
    }
}
