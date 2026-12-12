using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using TMPro;
using BeeKing.Data;
using BeeKing.Simulation;
using BeeKing.UI;

namespace BeeKing.Editor
{
    public static class BeeKingChecks
    {
        static void Require(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException("BEEKING CHECK FAILED: " + msg);
        }

        [MenuItem("Flower Kingdom/9B - Verify All GDD Rules & Capture UI")]
        public static void RunAllAndCapture()
        {
            BeeKing.UI.BeeKingIntroPlayer.SkipInTests = true;
            try
            {
                HiveSectionChecks.Run();
                VerifyBespoke3DBeePrefabs();
                VerifyCoreEconomyAndCrossTierRelocation();
                VerifyEvolvedCastesUncappedDispatchAndRealWorkers();
                VerifyFogOfWarScoutWatchpostChapterMapsAndQuests();
                VerifyDeeperCombatOrganicVenomCasualtiesHiveCoreAndLoot();
                VerifyMutationsAndAtomicSave();
                VerifyEndlessSurvivalAndRankSystem();
                VerifyGameDevSkillUpgrades();
                VerifySceneAndCaptureLandscapeStates();
                Debug.Log("ALL BEEKING CHECKS PASSED");
            }
            finally
            {
                BeeKing.UI.BeeKingIntroPlayer.SkipInTests = false;
            }
        }

        static void VerifyBespoke3DBeePrefabs()
        {
            string[] paths =
            {
                BeeKingBespokeBeeBuilder.VenomSpitterPrefabPath,
                BeeKingBespokeBeeBuilder.ArmorTankPrefabPath,
                BeeKingBespokeBeeBuilder.WindAssassinPrefabPath,
                BeeKingBespokeBeeBuilder.PollenMagePrefabPath,
                BeeKingBespokeBeeBuilder.RivalForestBeePrefabPath,
                BeeKingBespokeBeeBuilder.MantisSoldierPrefabPath,
                BeeKingBespokeBeeBuilder.OrchidMantisBossPrefabPath,
                BeeKingBespokeBeeBuilder.DragonflyBossPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.AntQueenBossPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.SpiderQueenBossPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.HornetHunterPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.HornetBossPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.BeetleSoldierPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.StagBeetleBossPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.WaxBorerPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.EnemyStrongholdCorePrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.PlayerHiveCorePrefabPath
            };
            foreach (var p in paths)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                Require(pf != null, "Missing bespoke 3D prefab at " + p);
                var renderers = pf.GetComponentsInChildren<Renderer>(true);
                Require(renderers.Length >= 8, $"Bespoke prefab {pf.name} must have rich multi-part geometry (found {renderers.Length})");
                foreach (var r in renderers)
                    foreach (var m in r.sharedMaterials)
                        Require(m != null && !m.name.Contains("Default-Material"), $"No Default-Material on bespoke prefab {pf.name}/{r.name}");
            }

            // Classic Ant & Spider verification + Smooth identity Leg_* pivots on classic & Queen Boss rigs!
            string[] classicAndQueenRigs =
            {
                "Assets/FlowerKingdom/Generated/Prefabs/Ant_Raider.prefab",
                "Assets/FlowerKingdom/Generated/Prefabs/Spider_Ambusher.prefab",
                BeeKingBespokeEnemyAndCoreBuilder.AntQueenBossPrefabPath,
                BeeKingBespokeEnemyAndCoreBuilder.SpiderQueenBossPrefabPath
            };
            foreach (var rp in classicAndQueenRigs)
            {
                var rpf = AssetDatabase.LoadAssetAtPath<GameObject>(rp);
                Require(rpf != null, "Missing classic/queen rig at " + rp);
                var mot = rpf.GetComponent<FlowerKingdom.InsectMotion>();
                Require(mot != null && mot.joints != null && mot.joints.Length >= 8, $"Rig {rpf.name} has articulated InsectMotion joints");
                foreach (var j in mot.joints)
                {
                    if (j != null && j.name.StartsWith("Leg"))
                        Require(Quaternion.Angle(j.localRotation, Quaternion.identity) < 0.5f,
                            $"Leg pivot {rpf.name}/{j.name} MUST preserve identity localRotation for smooth non-broken walk animation!");
                }
            }

            // Verify Upright (+Y) 3D Trees & Nature Prefabs (ZERO fallen/sideways trees!)
            string[] uprightTrees =
            {
                BeeKingBespokeEnvBuilder.MotherTreePath,
                BeeKingBespokeEnvBuilder.ForestLushTreePath,
                BeeKingBespokeEnvBuilder.OrchardTreePath,
                BeeKingBespokeEnvBuilder.CypressPinePath
            };
            foreach (var tp in uprightTrees)
            {
                var tpf = AssetDatabase.LoadAssetAtPath<GameObject>(tp);
                Require(tpf != null, "Missing upright tree prefab at " + tp);
                var tmpInst = UnityEngine.Object.Instantiate(tpf);
                try
                {
                    var rends = tmpInst.GetComponentsInChildren<Renderer>(true);
                    Require(rends.Length >= 5, $"Tree {tpf.name} has rich layered canopy");
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    Require(b.size.y > b.size.x * 0.90f && b.size.y > b.size.z * 0.90f,
                        $"Tree {tpf.name} MUST stand upright along +Y (size={b.size})");
                }
                finally { UnityEngine.Object.DestroyImmediate(tmpInst); }
            }
        }

        static void VerifyCoreEconomyAndCrossTierRelocation()
        {
            var sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var m = sim.MotherColony;
            Require(m.workers == 4 && m.scouts == 1 && m.guards == 3 && m.venomSpitters == 2, "Initial colony counts valid");
            Require(m.cells.Length == 19 && m.tier2Cells.Length == 19, "Both Hive tiers have unified 19-cell architecture");
            Require(m.hiveHp == m.HiveMaxHp && m.HiveMaxHp == 60, "MotherHive starts with reduced 1/3 Hive Core HP (60 HP)");
            Require(sim.TryDepositCargo(NodeId.MotherHive, "tx_test_1", ResourceType.Nectar, 8, out int dep, out _) && dep == 8, "First deposit succeeds");
            Require(!sim.TryDepositCargo(NodeId.MotherHive, "tx_test_1", ResourceType.Nectar, 8, out _, out _), "Duplicate deposit blocked");

            m.wax = 30;
            Require(sim.CanBuildInCell(m, 11, 1), "Direct empty cell #12 buildable without + badge");
            Require(sim.BuildRoom(NodeId.MotherHive, 8, RoomType.BeeQuarters) == null, "Start build in empty cell #9");
            Require(sim.BuildRoom(NodeId.MotherHive, 9, RoomType.HealingChamber) == null, "Queue second build in empty cell #10");
            Require(sim.BuildRoom(NodeId.MotherHive, 10, RoomType.BeeQuarters) != null, "Reject third queued build");
            Require(sim.CancelBuild(NodeId.MotherHive, 9) == null, "Cancel queued build refunds 100%");
            Require(sim.CancelBuild(NodeId.MotherHive, 8) == null, "Cancel active build refunds 50%");

            // Single-Tier Hive enforcement: Tier 2 digging is removed so players focus on quality upgrades!
            m.queenLevel = 2; m.nectar = 80; m.pollen = 60; m.wax = 60;
            Require(BeeKingDefs.MaxHiveTiers == 1 && m.MaxUnlockedTier == 1 && sim.UnlockNextHiveTier(NodeId.MotherHive) != null,
                "Hive is strictly 1-tier (Tier 2 digging removed cleanly)");
            Require(sim.RelocateRoom(NodeId.MotherHive, 1, 0, 1, 8) == null && m.cells[8].room == RoomType.QueenChamber,
                "Relocating rooms within Tier 1 works cleanly");
            Require(sim.RelocateRoom(NodeId.MotherHive, 1, 8, 1, 0) == null && m.cells[0].room == RoomType.QueenChamber,
                "Moving QueenChamber back to cell 0 works cleanly");

            // Auto-Forage immediate dispatch & real worker budget sync check
            m.workers = 4;
            Require(sim.SetAutoForageConfig(NodeId.MotherHive, true, 2, 1) == null, "SetAutoForageConfig succeeds");
            int afBusy = sim.BusyForageWorkers(NodeId.MotherHive, ResourceType.Nectar) + sim.BusyForageWorkers(NodeId.MotherHive, ResourceType.Pollen);
            int afFree = sim.FreeWorkers(m);
            Require(afBusy + afFree == m.workers && afBusy > 0,
                $"Auto-Forage dispatches immediately & busy ({afBusy}) + free ({afFree}) == total workers ({m.workers})!");

            // Military Institute ("Viện Quân Sự") 4-pillar Quality Upgrades (REQUIRES Adaptation Marks: 1 Mark C1-C3, 2 Marks C4-C5!)
            m.cells[8].room = RoomType.GuardStation; m.cells[8].buildLeft = 0f; m.cells[8].roomLevel = 1;
            m.nectar = 500; m.pollen = 400; m.wax = 100;
            sim.State.adaptationMarks = 0;
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 1) != null, "Military Institute upgrade MUST require Adaptation Marks (fails at 0 marks)");
            sim.State.adaptationMarks = 40;
            for (int lv = 0; lv < 3; lv++)
            {
                int beforeMarks = sim.State.adaptationMarks;
                Require(sim.UpgradeArmyTech(NodeId.MotherHive, 1) == null, $"Upgrade ATK tech to {lv + 1}");
                Require(sim.State.adaptationMarks == beforeMarks - 1, $"C{lv + 1} tech consumes 1 Adaptation Mark");
                Require(sim.UpgradeArmyTech(NodeId.MotherHive, 2) == null, $"Upgrade Armor/HP tech to {lv + 1}");
                Require(sim.UpgradeArmyTech(NodeId.MotherHive, 3) == null, $"Upgrade Haste/Crit tech to {lv + 1}");
                Require(sim.UpgradeArmyTech(NodeId.MotherHive, 4) == null, $"Upgrade Battlefield Support tech to {lv + 1}");
            }
            Require(m.CombatPollenHealBonus == 2, "Support Tech C3 boosts PollenMage heal by +2 HP (total 4 HP)");
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 1) != null, "Lv4 tech requires Military Institute Lv2");
            Require(sim.UpgradeCellRoom(NodeId.MotherHive, 8, 1) == null && m.cells[8].roomLevel == 2, "Upgrade Military Institute to Lv2");
            int marksBeforeElite = sim.State.adaptationMarks;
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 1) == null && sim.State.adaptationMarks == marksBeforeElite - 2, "Elite C4 tech consumes 2 Adaptation Marks");
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 1) == null && m.attackTechLevel == 5, "Military Institute Lv2 unlocks ATK tech up to Lv5");
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 2) == null && sim.UpgradeArmyTech(NodeId.MotherHive, 2) == null && m.armorTechLevel == 5, "Military Institute Lv2 unlocks Armor tech up to Lv5");
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 3) == null && sim.UpgradeArmyTech(NodeId.MotherHive, 3) == null && m.hasteTechLevel == 5, "Military Institute Lv2 unlocks Haste/Crit tech up to Lv5");
            Require(sim.UpgradeArmyTech(NodeId.MotherHive, 4) == null && sim.UpgradeArmyTech(NodeId.MotherHive, 4) == null && m.combatSupportTechLevel == 5, "Military Institute Lv2 unlocks Support tech up to Lv5");
            Require(m.CombatAttackMultiplier > 1.65f && m.CombatHpMultiplier > 1.75f && m.CombatPollenHealBonus == 3 && m.CombatBleedDmgBonus == 2 && m.CombatKillSustainHeal == 2, "Max Military Institute tech significantly boosts army quality (PollenMage +3 bonus -> 5 HP total)");
        }

        static void VerifyEvolvedCastesUncappedDispatchAndRealWorkers()
        {
            var sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.SandboxDeveloped));
            var m = sim.MotherColony;
            Require(sim.IsRoleUnlocked(BeeRole.ArmorTank) && sim.IsRoleUnlocked(BeeRole.WindAssassin) && sim.IsRoleUnlocked(BeeRole.PollenMage), "Evolved combat castes unlocked by mutations");

            m.guards = 8; m.venomSpitters = 6; m.armorTanks = 3; m.windAssassins = 4; m.pollenMages = 2;
            string err = sim.DispatchSquad(NodeId.MotherHive, NodeId.CrossroadsHollow, SquadTask.Reinforce, ResourceType.Nectar,
                0, 0, 8, false, SpecialistId.None, MutationId.None, false, false, "Đại Quân Công Thành", 6, 3, 4, 2);
            Require(err == null, "Uncapped combat dispatch of 23 combat bees (0 workers) succeeded: " + err);

            m.workers = 4;
            Require(sim.SetAutoForageConfig(NodeId.MotherHive, true, 3, 5) == null, "SetAutoForage clamps to real workers");
            Require(m.autoNectarWorkers + m.autoPollenWorkers <= m.workers, $"Real worker cap enforced ({m.autoNectarWorkers}+{m.autoPollenWorkers} <= {m.workers})");
        }

        static void VerifyFogOfWarScoutWatchpostChapterMapsAndQuests()
        {
            // Verify 360° centered radial layouts & randomized seeds around MotherHive at (0,0,0)
            Require(BeeKingDefs.GetNodeWorldPos(NodeId.MotherHive, 1, 11111, GameMode.Campaign) == Vector3.zero, "MotherHive sits at map center (0,0,0)");
            Vector3 p1 = BeeKingDefs.GetNodeWorldPos(NodeId.AntOutpost, 1, 11111, GameMode.Campaign);
            Vector3 p2 = BeeKingDefs.GetNodeWorldPos(NodeId.AntOutpost, 2, 11111, GameMode.Campaign);
            Vector3 p4 = BeeKingDefs.GetNodeWorldPos(NodeId.AntOutpost, 4, 11111, GameMode.Campaign);
            Vector3 p6 = BeeKingDefs.GetNodeWorldPos(NodeId.AntOutpost, 6, 11111, GameMode.Campaign);
            Vector3 pRand = BeeKingDefs.GetNodeWorldPos(NodeId.AntOutpost, 1, 88888, GameMode.Campaign);
            Require(Vector3.Distance(p1, p2) > 3f && Vector3.Distance(p2, p4) > 3f && Vector3.Distance(p4, p6) > 3f && Vector3.Distance(p1, pRand) > 3f,
                "All 6 chapters & random seeds produce distinct 360° radial layouts");

            // Huge Boss-Rich Sandbox ("Sa Bàn Khởi Nguyên") verification!
            var founderSim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.SandboxFounder));
            Require(founderSim.State.nodes.Count == 19, $"SandboxFounder has expanded 19-node map (got {founderSim.State.nodes.Count})");
            Require(founderSim.State.nodes.Count(n => n.miniBossPresent) >= 5, "SandboxFounder populates >=5 strong Boss Guardians across quadrants");
            float campMaxR = BeeKingDefs.Nodes.Keys.Where(k => !BeeKingDefs.Nodes[k].sandboxOnly)
                .Max(k => BeeKingDefs.GetNodeWorldPos(k, 4, 12345, GameMode.Campaign).magnitude);
            float sandMaxR = BeeKingDefs.Nodes.Keys
                .Max(k => BeeKingDefs.GetNodeWorldPos(k, 4, 12345, GameMode.SandboxFounder).magnitude);
            Require(sandMaxR >= campMaxR * 1.45f, $"Sandbox map is much bigger than Campaign ({sandMaxR:0.0}m vs {campMaxR:0.0}m)");

            // Fog-of-War blocks BOTH combat attacks AND worker foraging on undiscovered nodes!
            var sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var antNode = sim.GetNode(NodeId.AntOutpost);
            var pumpkinNode = sim.GetNode(NodeId.PumpkinTrellis);
            Require(!antNode.discovered && !pumpkinNode.discovered, "AntOutpost & PumpkinTrellis start shrouded in Fog-of-War");
            string fogAtkErr = sim.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 2, false, SpecialistId.None, MutationId.None);
            Require(fogAtkErr != null && fogAtkErr.Contains("sương mù"), "Attacking undiscovered node blocked by Fog-of-War");
            string fogForageErr = sim.DispatchSquad(NodeId.MotherHive, NodeId.PumpkinTrellis, SquadTask.Forage, ResourceType.Nectar, 2, 0, 0, false, SpecialistId.None, MutationId.None);
            Require(fogForageErr != null && fogForageErr.Contains("sương mù"), "Foraging undiscovered node blocked by Fog-of-War");

            // Deplete all discovered flowers -> Auto-foragers MUST NOT enter fogged PumpkinTrellis, and MUST raise depleted warning!
            sim.GetNode(NodeId.Wildflower).currentNectar = 0;
            sim.GetNode(NodeId.Wildflower).currentPollen = 0;
            sim.MotherColony.autoForageEnabled = true;
            sim.MotherColony.autoForageTimer = 0.05f;
            sim.Tick(0.2f);
            Require(sim.State.squads.Count == 0 && sim.MotherColony.forageDepletedWaitingExplore,
                "Depleted discovered patches raise waiting-for-explore warning & NEVER send workers into fog!");

            // 1-USE CONSUMABLE SCOUT: DispatchScoutNearestFog picks nearest fogged node, illuminates it permanently, then vanishes (-1 scout)!
            int scoutsBefore = sim.MotherColony.scouts;
            Require(sim.DispatchScoutNearestFog(NodeId.MotherHive) == null, "DispatchScoutNearestFog launches nearest fog scout");
            NodeId scoutTarget = sim.State.squads[0].targetNode;
            for (int i = 0; i < 120 && !sim.GetNode(scoutTarget).discovered; i++) sim.Tick(0.5f);
            Require(sim.GetNode(scoutTarget).discovered, "1-use Scout permanently uncovered nearest fogged node");
            Require(sim.MotherColony.scouts == scoutsBefore - 1 && sim.State.squads.Count == 0,
                $"1-use Scout consumed and vanished cleanly after revealing ({sim.MotherColony.scouts} == {scoutsBefore - 1}, squads={sim.State.squads.Count})");

            // Chapter 1 starts with 0 Adaptation Marks and guides players through 8 steps (Q1-Q5 basics + Q6 Mini-Boss -> Q7 Institute -> Q8 Unlock New Species)!
            var ch1Sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var ch1Camp = new CampaignDirector(ch1Sim);
            ch1Camp.StartChapter(1);
            Require(ch1Sim.State.adaptationMarks == 0, "Chapter 1 starts with 0 Adaptation Marks");
            ch1Sim.TryDepositCargo(NodeId.MotherHive, "tx_q1_ch1", ResourceType.Nectar, 10, out _, out _);
            var qReady = ch1Camp.GetCurrentQuestTarget();
            Require(qReady.questId == "Q1_GATHER_NECTAR" && qReady.canClaim, "Ch1 Tutorial 1/8 completes & is claimable");
            Require(ch1Camp.ClaimCurrentQuestReward(), "Ch1 Tutorial 1/8 reward claimed cleanly");
            Require(ch1Sim.State.adaptationMarks == 0, "Basic tutorial Q1-Q5 do NOT hand out free Marks (must kill Mini-Boss for 1st Mark!)");
            var qNext = ch1Camp.GetCurrentQuestTarget();
            Require(ch1Camp.SkipOrCycleCurrentQuest() && ch1Camp.GetCurrentQuestTarget().questId != qNext.questId, "Đổi hướng dẫn hoạt động");

            // Verify Q4_SCOUT_FOG completes when scouting ANY fogged node (not restricted to AntOutpost!)
            ch1Sim.State.skippedQuestIds.Clear();
            ch1Sim.State.claimedQuestIds.AddRange(new[] { "Q2_BUILD_ROOMS", "Q3_RECRUIT_CASTE" });
            ch1Sim.GetNode(NodeId.PumpkinTrellis).discovered = true; // Non-AntOutpost node discovered!
            var q4Any = ch1Camp.GetCurrentQuestTarget();
            Require(q4Any.questId == "Q4_SCOUT_FOG" && q4Any.canClaim && ch1Camp.ClaimCurrentQuestReward(),
                $"Q4_SCOUT_FOG completes & claims when scouting ANY fogged node (got {q4Any.questId}, claim={q4Any.canClaim})");
            ch1Sim.State.claimedQuestIds.Add("Q5_AUTO_FORAGE");
            var q6Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q6Obj.questId == "Q6_KILL_MINIBOSS" && !q6Obj.inHiveView && ch1Sim.GetNode(q6Obj.targetNode).miniBossPresent,
                $"After Q1-Q5, guides player to kill Roaming Mini-Boss for 1st Mark (got {q6Obj.questId} at {q6Obj.targetNode})");
            ch1Sim.State.telemetry.miniBossesDefeated = 1;
            ch1Sim.State.adaptationMarks = 1;
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q6_KILL_MINIBOSS" && ch1Camp.ClaimCurrentQuestReward(), "Q6 Mini-Boss tutorial completes & claims cleanly");

            var q7Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q7Obj.questId == "Q7_BUILD_INSTITUTE" && q7Obj.inHiveView, $"After Mini-Boss, guides player to build Mutation Institute (got {q7Obj.questId})");
            ch1Sim.MotherColony.cells[8].room = RoomType.MutationInstitute; ch1Sim.MotherColony.cells[8].buildLeft = 0f;
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q7_BUILD_INSTITUTE" && ch1Camp.ClaimCurrentQuestReward(), "Q7 Institute tutorial completes & claims cleanly");

            var q8Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q8Obj.questId == "Q8_UNLOCK_SPECIES" && q8Obj.openMutationModal, $"After building Institute, guides player to open Mutation modal & unlock new species (got {q8Obj.questId})");
            Require(ch1Sim.UnlockMutation(MutationId.WaxArmor) == null, "Spend the 1 Mini-Boss Mark to unlock ArmorTank (WaxArmor)");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q8_UNLOCK_SPECIES" && ch1Camp.ClaimCurrentQuestReward(), "Q8 Unlock Species tutorial completes & claims cleanly");

            // Merged Ch1 + Ch2 tutorials: Q9 Build Military Institute -> Q10 Upgrade Military Tech!
            var q9Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q9Obj.questId == "Q9_BUILD_MILITARY" && q9Obj.inHiveView, $"After Q8, Ch1 guides player to build Viện Quân Sự (got {q9Obj.questId})");
            ch1Sim.MotherColony.cells[9].room = RoomType.GuardStation; ch1Sim.MotherColony.cells[9].buildLeft = 0f;
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q9_BUILD_MILITARY" && ch1Camp.ClaimCurrentQuestReward(), "Q9 Build Military Institute completes & claims (+1 Mark)");

            var q10Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q10Obj.questId == "Q10_UPGRADE_MILITARY" && q10Obj.inHiveView, $"After Q9, Ch1 guides player to upgrade Military Tech (got {q10Obj.questId})");
            ch1Sim.MotherColony.nectar = 40; ch1Sim.MotherColony.pollen = 30; ch1Sim.MotherColony.wax = 20;
            Require(ch1Sim.UpgradeArmyTech(NodeId.MotherHive, 1) == null, "Upgrade first Military Tech branch cleanly in Ch1");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q10_UPGRADE_MILITARY" && ch1Camp.ClaimCurrentQuestReward(), "Q10 Upgrade Military Tech completes & claims cleanly");

            var q11Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q11Obj.questId == "Q11_UPGRADE_QUEEN" && q11Obj.inHiveView && q11Obj.targetCell == 0,
                $"After Q10, Ch1 guides player to upgrade Queen Chamber (got {q11Obj.questId})");
            ch1Sim.MotherColony.queenLevel = 2;
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q11_UPGRADE_QUEEN" && ch1Camp.ClaimCurrentQuestReward(), "Q11 Upgrade Queen Chamber completes & claims cleanly");

            var q12Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q12Obj.questId == "Q12_REASSIGN_QUARTERS" && q12Obj.inHiveView,
                $"After Q11, Ch1 guides player to reassign BeeQuarters / relocate room (got {q12Obj.questId})");
            Require(ch1Sim.RelocateRoom(NodeId.MotherHive, 1, 0, 1, 10) == null && ch1Sim.RelocateRoom(NodeId.MotherHive, 1, 10, 1, 0) == null,
                "Relocating a room increments quartersReassigned cleanly");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q12_REASSIGN_QUARTERS" && ch1Camp.ClaimCurrentQuestReward(), "Q12 Reassign/Relocate tutorial completes & claims cleanly");

            var q13Obj = ch1Camp.GetCurrentQuestTarget();
            Require(q13Obj.questId == "Q13_BOOST_HATCH" && q13Obj.inHiveView && q13Obj.targetCell == 0,
                $"After Q12, Ch1 guides player to activate Royal Jelly 2x hatch boost (got {q13Obj.questId})");
            ch1Sim.MotherColony.nectar = 30; ch1Sim.MotherColony.pollen = 20;
            Require(ch1Sim.ActivateRoyalJellyBoost(NodeId.MotherHive) == null, "ActivateRoyalJellyBoost succeeds");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "Q13_BOOST_HATCH" && ch1Camp.ClaimCurrentQuestReward(), "Q13 Boost Hatch tutorial completes & claims cleanly");

            var freeObj = ch1Camp.GetCurrentQuestTarget();
            Require(freeObj.questId == "FREE_CH_1", $"After 13 merged Ch1 tutorials, switches to free-play Chapter Objective (got {freeObj.questId})");

            // Verify exact starting Adaptation Marks per chapter: Ch1=0, Ch2=4, Ch3-4=1, Ch5-6=2!
            for (int testCh = 1; testCh <= 6; testCh++)
            {
                var mSim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
                var mCamp = new CampaignDirector(mSim);
                mCamp.JumpToChapterForTestOrSelect(testCh);
                int expectedMarks = testCh <= 1 ? 0 : (testCh == 2 ? 4 : (testCh >= 5 ? 2 : 1));
                Require(mSim.State.adaptationMarks == expectedMarks, $"Chapter {testCh} starts with {expectedMarks} Adaptation Marks (got {mSim.State.adaptationMarks})");

                // Verify every chapter opens with multi-beat short dialogue from Nữ Hoàng Mật Vàng introducing its new mechanics, with ZERO 4th-wall meta phrasing!
                var seq = mCamp.BuildChapterOpeningSequence(testCh);
                Require(seq != null && seq.Count >= 3, $"Chapter {testCh} must have >=3 short dialogue beats (got {seq?.Count ?? 0})");
                foreach (var dl in seq)
                {
                    Require(dl.speaker == CampaignDirector.QueenSpeakerName && !string.IsNullOrEmpty(dl.subtitle), $"Chapter {testCh} beat has Queen speaker & subtitle");
                    Require(!string.IsNullOrEmpty(dl.text) && dl.text.Length <= 195, $"Chapter {testCh} dialogue beat must stay short & punchy (len={dl.text?.Length})");
                    Require(!dl.text.Contains("tạm ngưng") && !dl.text.Contains("xanh lá") && !dl.text.Contains("sáng xanh"),
                        $"Chapter {testCh} dialogue must NOT contain meta phrasing ('tạm ngưng' / 'xanh lá'): {dl.text}");
                }
            }

            // Verify all 3 stylized painterly Queen Portrait textures exist in Resources/Portraits
            Require(Resources.Load<Texture2D>("Portraits/QueenPortrait_Regal") != null, "Missing Portraits/QueenPortrait_Regal.png");
            Require(Resources.Load<Texture2D>("Portraits/QueenPortrait_Alert") != null, "Missing Portraits/QueenPortrait_Alert.png");
            Require(Resources.Load<Texture2D>("Portraits/QueenPortrait_Victory") != null, "Missing Portraits/QueenPortrait_Victory.png");

            // Verify Chapter 1 has exactly 2 strongholds & PauseEnemyAttackTimers freezes raids during tutorial guidance!
            Require(BeeKingDefs.GetChapterDef(1).requiredStrongholds.Length == 2,
                "Chapter 1 has exactly 2 enemy strongholds before Boss spawns");
            ch1Sim.PauseEnemyAttackTimers = true;
            float raidBefore = ch1Sim.GetNode(NodeId.AntOutpost).nextRaidTimer;
            ch1Sim.State.playTimeSeconds = 120f;
            ch1Sim.Tick(5f);
            Require(Mathf.Approximately(ch1Sim.GetNode(NodeId.AntOutpost).nextRaidTimer, raidBefore),
                "PauseEnemyAttackTimers freezes enemy raid timers during story/tutorial guidance!");
            ch1Sim.PauseEnemyAttackTimers = false;

            // 2-STAGE CHAPTER PROGRESSION:
            // Stage 1: Clearing ONLY 1 stronghold MUST NOT finish the chapter or spawn the Boss yet!
            Require(ch1Sim.State.highestUnlockedChapter == 1 && !ch1Sim.State.chapterClearSummaryPending && !ch1Sim.State.chapterBossSpawned,
                "Starts with only Ch1 unlocked & Final Boss sealed until both Ch1 strongholds are cleared");
            ch1Sim.GetNode(NodeId.AntOutpost).strongholdActive = false;
            ch1Camp.Tick(0.2f);
            Require(!ch1Sim.State.chapterBossSpawned && !ch1Sim.State.chapterClearSummaryPending,
                "Clearing only 1 stronghold does NOT spawn Final Boss or end Chapter 1!");

            // Clear 2nd Ch1 stronghold (CrossroadsHollow) -> triggers Stage 2: FINAL MISSION (AntQueenBoss at AntOutpost)!
            ch1Sim.GetNode(NodeId.CrossroadsHollow).strongholdActive = false;
            ch1Camp.Tick(0.2f);
            Require(ch1Sim.State.chapterBossSpawned && !ch1Sim.State.chapterClearSummaryPending,
                "Clearing both 2 Ch1 enemy strongholds spawns Ch1 Final Boss as Final Mission (does NOT auto-win yet!)");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "FREE_CH_1_BOSS" && ch1Sim.GetNode(NodeId.AntOutpost).miniBossType == ThreatType.AntQueenBoss,
                "Final Mission targets AntQueenBoss at AntOutpost (matching Ant species base)!");

            // Stage 2: Defeat Ch1 Final Boss (AntQueenBoss at AntOutpost) even if a lingering raid is active -> NOW Chapter 1 wins immediately, clears raids & unlocks Ch2!
            ch1Sim.State.threats.Add(new ThreatData { threatId = "lingering_raid_test", type = ThreatType.AntRaider, node = NodeId.AntOutpost, originStronghold = NodeId.AntOutpost, targetColony = NodeId.MotherHive, isProactiveRaid = true, isActive = true });
            ch1Sim.MotherColony.queenLevel = 2;
            ch1Sim.MotherColony.unlockedTiers = 2;
            ch1Sim.MotherColony.guards = 12;
            ch1Sim.State.unlockedMutations.Add(MutationId.ExpandedHoneyCrop);
            ch1Sim.GetNode(NodeId.AntOutpost).strongholdActive = false;
            ch1Sim.GetNode(NodeId.AntOutpost).miniBossPresent = false;
            ch1Camp.Tick(0.2f);
            Require(ch1Sim.State.chapterClearSummaryPending && ch1Sim.State.lastClearedChapter == 1 && ch1Sim.State.highestUnlockedChapter == 2 && !ch1Sim.State.threats.Any(t => t.isActive),
                "Defeating Ch1 Final Boss triggers Chapter Summary immediately, clears lingering raids & sequentially unlocks Ch2!");
            ch1Camp.AdvanceToNextChapterAfterSummary();
            Require(ch1Sim.State.chapter == 2 && !ch1Sim.State.chapterBossSpawned && ch1Sim.GetNode(NodeId.AntOutpost).strongholdActive && ch1Sim.GetNode(NodeId.RivalHive).strongholdActive,
                "Advancing to Ch2 populates all 4 Ch2 regular strongholds and holds SpiderQueenBoss for Ch2's Final Mission!");
            Require(ch1Sim.MotherColony.queenLevel == 1 && ch1Sim.MotherColony.unlockedTiers == 1 && ch1Sim.MotherColony.guards == 4
                    && ch1Sim.MotherColony.nectar >= 40 && ch1Sim.MotherColony.pollen >= 25 && ch1Sim.MotherColony.wax >= 20
                    && ch1Sim.State.adaptationMarks == 4 && ch1Sim.State.unlockedMutations.Count == 0,
                $"Ch1 -> Ch2 creates a fresh rebuild colony with generous resources, 4 Marks & cleared mutations (N={ch1Sim.MotherColony.nectar}, P={ch1Sim.MotherColony.pollen}, W={ch1Sim.MotherColony.wax}, Marks={ch1Sim.State.adaptationMarks}, Mut={ch1Sim.State.unlockedMutations.Count})!");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "C2_Q1_BUILD_YOUNG_QUEEN" && ch1Camp.IsStoryGuidanceActive(),
                "Chapter 2 onboarding starts by introducing Tách Đàn Lập Tổ Con (C2_Q1_BUILD_YOUNG_QUEEN)!");
            // Verify balanced Chapter 2-6 raid spacing (active pressure, NO double-delay & NO spam!)
            Require(ch1Sim.State.globalRaidCooldown == 0f && BeeKingSimulation.GetChapterRaidSpacing(2) == 50f && BeeKingSimulation.GetChapterRaidSpacing(6) == 36f,
                $"Ch2-6 raid intervals are crisp & balanced (initCd={ch1Sim.State.globalRaidCooldown}s, c2={BeeKingSimulation.GetChapterRaidSpacing(2)}s, c6={BeeKingSimulation.GetChapterRaidSpacing(6)}s)");
            // Walk through all 5 detailed Ch2 Sub-Colony tutorial steps!
            ch1Sim.MotherColony.cells[8].room = RoomType.YoungQueenChamber; ch1Sim.MotherColony.cells[8].buildLeft = 0f;
            Require(ch1Camp.GetCurrentQuestTarget().questId == "C2_Q1_BUILD_YOUNG_QUEEN" && ch1Camp.ClaimCurrentQuestReward(), "C2 Q1 Build YoungQueenChamber claims cleanly");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "C2_Q2_HATCH_YOUNG_QUEEN", "C2 Q2 guides hatching 1 Young Queen");
            ch1Sim.MotherColony.youngQueens = 1;
            Require(ch1Camp.ClaimCurrentQuestReward(), "C2 Q2 Hatch Young Queen claims cleanly");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "C2_Q3_CLEAR_HOLLOW", "C2 Q3 guides clearing an occupied Hollow");
            ch1Sim.GetNode(NodeId.DitchHollow).discovered = true; ch1Sim.GetNode(NodeId.DitchHollow).strongholdActive = false;
            Require(ch1Camp.ClaimCurrentQuestReward(), "C2 Q3 Clear Hollow claims cleanly");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "C2_Q4_SETTLE_SUBCOLONY", "C2 Q4 guides sending Settlement Expedition");
            Require(BeeKingDefs.Rooms[RoomType.YoungQueenChamber].minChapter == 2,
                "YoungQueenChamber (Tách Đàn Lập Tổ Con) unlocks in Chapter 2 (minChapter == 2)!");
            Require(BeeKingDefs.IsNightChapter(2) && BeeKingDefs.IsNightChapter(5) && BeeKingDefs.IsNightChapter(6) &&
                    !BeeKingDefs.IsNightChapter(1) && !BeeKingDefs.IsNightChapter(3) && !BeeKingDefs.IsNightChapter(4),
                "Chapters 2, 5 & 6 are Night Maps (Chapters 1, 3, 4 are Day Maps)!");

            // Verify Ch2 -> Ch3 moderate Vanguard Split-Off ("Tách Đàn Tiền Tiêu") & Chapter 3 free-play!
            ch1Sim.MotherColony.guards = 20; ch1Sim.MotherColony.venomSpitters = 12;
            ch1Sim.MotherColony.armorTanks = 8; ch1Sim.MotherColony.windAssassins = 6; ch1Sim.MotherColony.pollenMages = 4;
            ch1Sim.MotherColony.nectar = 180; ch1Sim.MotherColony.pollen = 140; ch1Sim.MotherColony.wax = 90;
            ch1Sim.MotherColony.attackTechLevel = 2; ch1Sim.MotherColony.combatSupportTechLevel = 1;
            ch1Sim.State.unlockedMutations.Add(MutationId.WaxArmor);
            ch1Sim.State.colonies.Add(BeeKingSimulation.CreateColony(NodeId.CrossroadsHollow, "Tổ Con C2", false));
            ch1Camp.AdvanceToNextChapterAfterSummary();
            Require(ch1Sim.State.chapter == 3 && ch1Sim.State.colonies.Count == 1,
                "Ch2 -> Ch3 splits off a single clean Vanguard colony (leaving sub-colonies behind to guard Ch2)");
            Require(ch1Camp.GetCurrentQuestTarget().questId == "FREE_CH_3",
                $"Chapter 3 transitions directly to free-play Chapter Objective (got {ch1Camp.GetCurrentQuestTarget().questId})!");
            var c3Col = ch1Sim.MotherColony;
            Require(c3Col.guards == 5 && c3Col.venomSpitters == 4 && c3Col.armorTanks == 2 && c3Col.windAssassins == 2 && c3Col.pollenMages == 1,
                $"Ch2 -> Ch3 Vanguard army MUST be moderately capped (got G={c3Col.guards}, V={c3Col.venomSpitters}, T={c3Col.armorTanks}, A={c3Col.windAssassins}, M={c3Col.pollenMages})");
            Require(c3Col.nectar <= 49 && c3Col.pollen <= 31 && c3Col.wax <= 25 && c3Col.attackTechLevel == 2 && c3Col.combatSupportTechLevel == 1 && ch1Sim.State.unlockedMutations.Contains(MutationId.WaxArmor),
                $"Ch2 -> Ch3 Vanguard caps supplies moderately while preserving Mutations & Military Tech (N={c3Col.nectar}, P={c3Col.pollen}, W={c3Col.wax}, atkLv={c3Col.attackTechLevel})");
        }

        static void VerifyDeeperCombatOrganicVenomCasualtiesHiveCoreAndLoot()
        {
            // Verify combat class rebalance stats
            Require(Mathf.Approximately(BeeKingDefs.Roles[BeeRole.PollenMage].attackRange, 7.0f), "PollenMage range == 7.0m");
            Require(Mathf.Approximately(BeeKingDefs.Roles[BeeRole.WindAssassin].attackRange, 1.80f) && BeeKingDefs.Roles[BeeRole.WindAssassin].maxHp == 13 && BeeKingDefs.Roles[BeeRole.WindAssassin].attack == 10,
                "WindAssassin is 1.8m glass-cannon high-DPS (10 base ATK)");
            Require(Mathf.Approximately(BeeKingDefs.Roles[BeeRole.ArmorTank].attackRange, 1.00f), "ArmorTank frontline melee range == 1.0m");

            // Scene A1: STRICT Inside-Hive Priority — With soldiers alive, enemies CANNOT bypass soldiers to hit Hive Core or Workers!
            var simIntercept = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simIntercept.MotherColony.guards = 3; simIntercept.MotherColony.armorTanks = 2; simIntercept.MotherColony.workers = 3;
            int coreStartHp = simIntercept.MotherColony.hiveHp;
            simIntercept.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batInt = simIntercept.ActiveBattles[0];
            var queenCoreUnit = batInt.units.Find(u => u.isHiveCore);
            Require(queenCoreUnit != null && Vector2.Distance(queenCoreUnit.pos, BeeKingDefs.HexWorldPos(0)) < 0.05f && Vector2.Distance(batInt.broodChamberPos, BeeKingDefs.HexWorldPos(3)) < 0.05f,
                "Hive Core HP is attached DIRECTLY to Queen Chamber (cell #0), separate from BroodChamber (cell #3)!");
            for (int i = 0; i < 25 && !batInt.isFinished; i++) simIntercept.Tick(0.25f);
            Require(simIntercept.MotherColony.hiveHp == coreStartHp, "With combat soldiers alive, enemies CANNOT bypass them to damage Hive Core!");

            // Scene A2: Without soldiers, enemies kill Workers FIRST before destroying Hive Core!
            var simDefeat = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simDefeat.MotherColony.guards = 0; simDefeat.MotherColony.venomSpitters = 0; simDefeat.MotherColony.workers = 2; simDefeat.MotherColony.hiveHp = 28;
            simDefeat.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batHiveFail = simDefeat.ActiveBattles[0];
            bool coreHitWhileWorkersAlive = false;
            for (int i = 0; i < 200 && !batHiveFail.isFinished; i++)
            {
                simDefeat.Tick(0.25f);
                bool workersLiving = batHiveFail.units.Any(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0);
                var coreU = batHiveFail.units.Find(u => u.isHiveCore);
                if (workersLiving && coreU != null && coreU.hp < 28) coreHitWhileWorkersAlive = true;
            }
            Require(!coreHitWhileWorkersAlive, "Enemies kill Workers BEFORE attacking Hive Core when no soldiers exist!");
            Require(batHiveFail.isFinished && !batHiveFail.playerWon && batHiveFail.hiveDestroyed && simDefeat.MotherColony.hiveHp == 0,
                "Undefended Hive Core drops to 0 HP after Workers fall");

            // Scene B: Wounded bees blocked from attack dispatch, BUT defend Hive when raided
            var simWound = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simWound.MotherColony.guards = 3; simWound.MotherColony.venomSpitters = 0;
            simWound.MotherColony.woundedBees.Add(new WoundedBeeData { role = BeeRole.Guard, hp = 12, maxHp = 22 });
            simWound.MotherColony.woundedBees.Add(new WoundedBeeData { role = BeeRole.Guard, hp = 14, maxHp = 22 });
            Require(simWound.FreeGuards(simWound.MotherColony) == 1, "Wounded guards cannot be dispatched to attack");
            simWound.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batDef = simWound.ActiveBattles[0];
            Require(batDef.units.Count(u => u.isPlayer && !u.isStructure && u.beeRole == BeeRole.Guard) == 3, "Healthy + wounded guards all fight to defend Hive");

            // Scene B2: ZERO PHANTOM CLONES — If ALL combat bees are dispatched away, ONLY home Workers defend the Hive!
            var simNoClone = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simNoClone.GetNode(NodeId.AntOutpost).discovered = true;
            simNoClone.MotherColony.guards = 3; simNoClone.MotherColony.venomSpitters = 2; simNoClone.MotherColony.workers = 4;
            Require(simNoClone.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 3, false, SpecialistId.None, MutationId.None, false, false, "Đội Đánh Xa", 2) == null,
                "Dispatch ALL combat bees away");
            Require(simNoClone.FreeGuards(simNoClone.MotherColony) == 0 && simNoClone.FreeVenomSpitters(simNoClone.MotherColony) == 0, "0 combat bees remain at home");
            simNoClone.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batNoClone = simNoClone.ActiveBattles.Find(b => b.kind == BattleKind.InsideHiveDefense);
            Require(batNoClone != null, "InsideHiveDefense starts");
            int phantomSoldiers = batNoClone.units.Count(u => u.isPlayer && !u.isStructure && u.beeRole != BeeRole.Worker);
            int homeWorkers = batNoClone.units.Count(u => u.isPlayer && !u.isStructure && u.beeRole == BeeRole.Worker);
            Require(phantomSoldiers == 0 && homeWorkers == 4, $"ZERO phantom combat clones when army is away (soldiers={phantomSoldiers}, workers={homeWorkers})");

            // Scene B3: STOLEN LARVAE = DEFEAT + ZERO LOOT!
            var simSteal = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simSteal.MotherColony.guards = 0; simSteal.MotherColony.venomSpitters = 0; simSteal.MotherColony.workers = 1;
            simSteal.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batSteal = simSteal.ActiveBattles[0];
            batSteal.larvaeLostEscaped = 1;
            foreach (var eu in batSteal.units) if (!eu.isPlayer) { eu.hp = 0; eu.isDying = true; }
            for (int i = 0; i < 12 && !batSteal.isFinished; i++) simSteal.Tick(0.20f);
            Require(batSteal.isFinished && !batSteal.playerWon && batSteal.larvaeStolenDefeat && batSteal.rewardNectar == 0 && batSteal.rewardPollen == 0,
                $"Having larvae stolen MUST end in DEFEAT with larvaeStolenDefeat=true and ZERO loot (fin={batSteal.isFinished}, won={batSteal.playerWon}, steal={batSteal.larvaeStolenDefeat}, nec={batSteal.rewardNectar})");

            // Scene B4: STRICT SPECIES MATCHING (AntOutpost -> AntRaider, CrossroadsHollow -> SpiderAmbusher, BeetleFortress -> BeetleSoldier!)
            var simSpecies = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.SandboxFounder));
            foreach (var n in simSpecies.State.nodes) n.discovered = true;
            simSpecies.MotherColony.guards = 12;
            void CheckNodeGarrisonSpecies(NodeId nid, ThreatType expectedSpecies)
            {
                simSpecies.ActiveBattles.Clear();
                simSpecies.State.squads.Clear();
                var sq = new SquadData { squadId = "sq_" + nid, homeColony = NodeId.MotherHive, targetNode = nid, guards = 3 };
                var b = simSpecies.LaunchStrongholdAssault(nid, sq);
                var nonStructEnemies = b.units.Where(u => !u.isPlayer && !u.isStructure && !(BeeKingDefs.Enemies.TryGetValue(u.enemyType, out var ec) && ec.isBoss)).ToList();
                Require(nonStructEnemies.Count > 0 && nonStructEnemies.All(u => u.enemyType == expectedSpecies),
                    $"Node {nid} ({BeeKingDefs.Nodes[nid].nameVi}) MUST spawn {expectedSpecies} (got {string.Join(",", nonStructEnemies.Select(e => e.enemyType))})");
            }
            CheckNodeGarrisonSpecies(NodeId.AntOutpost, ThreatType.AntRaider);
            CheckNodeGarrisonSpecies(NodeId.CrossroadsHollow, ThreatType.SpiderAmbusher);
            CheckNodeGarrisonSpecies(NodeId.BeetleFortress, ThreatType.BeetleSoldier);

            // Scene B5: EMERGENCY RECALL TO DEFEND HIVE — ONLY living bees return, dead bees NEVER resurrect,
            //           exact mid-fight HP is preserved (NO full-HP heal!), and home defenders are NEVER duplicated!
            var simRec = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simRec.GetNode(NodeId.AntOutpost).discovered = true;
            simRec.MotherColony.guards = 5; simRec.MotherColony.venomSpitters = 2; simRec.MotherColony.workers = 4;
            // Keep 1 Guard at home; dispatch 4 Guards + 2 VenomSpitters to attack AntOutpost!
            Require(simRec.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 4, false, SpecialistId.None, MutationId.None, false, false, "Đội Công Thành", 2) == null,
                "Dispatch 4 Guards + 2 Spitters leaving 1 Guard at home");
            var sqAway = simRec.State.squads[0];
            var batAway = simRec.LaunchStrongholdAssault(NodeId.AntOutpost, sqAway);
            Require(batAway != null, "Away stronghold battle started");

            // Also start an InsideHiveDefense raid at MotherHive (1 home Guard + 4 Workers defend!)
            simRec.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batHome = simRec.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
            Require(batHome != null && batHome.units.Count(u => u.isPlayer && u.beeRole == BeeRole.Guard) == 1,
                "MotherHive defense starts with ONLY the 1 Guard left at home");

            // Simulate mid-battle carnage in batAway: kill 2 Guards & 1 VenomSpitter, wound remaining 2 Guards (5 HP, 11 HP) & 1 Spitter (4 HP)!
            var awayGuards = batAway.units.Where(u => u.isPlayer && u.beeRole == BeeRole.Guard).ToList();
            var awaySpitters = batAway.units.Where(u => u.isPlayer && u.beeRole == BeeRole.VenomSpitter).ToList();
            awayGuards[0].hp = 0; // dies permanently
            awayGuards[1].hp = 0; // dies permanently
            awayGuards[2].hp = 5; // survives wounded at 5 HP!
            awayGuards[3].hp = 11; // survives wounded at 11 HP!
            awaySpitters[0].hp = 0; // dies permanently
            awaySpitters[1].hp = 4; // survives wounded at 4 HP!

            // Player clicks "Trở về tổ hộ giá" (EmergencyRecallToDefendHive) -> NO instant teleport; survivors retreat & FLY HOME along shortest path!
            Require(simRec.EmergencyRecallToDefendHive(NodeId.MotherHive) == null, "EmergencyRecallToDefendHive executes cleanly");
            Require(batAway.isFinished && batAway.wasRetreat && batAway.silentEmergencyRecall, "Away battle immediately ends in silent retreat");
            Require(simRec.MotherColony.guards == 3 && simRec.MotherColony.venomSpitters == 1,
                $"Dead away bees MUST stay permanently dead (guards={simRec.MotherColony.guards}==3, spitters={simRec.MotherColony.venomSpitters}==1)");
            var returningRecSq = simRec.State.squads.Find(s => s.homeColony == NodeId.MotherHive && s.state == SquadState.ReturningHome && s.TotalCombatCount > 0);
            Require(returningRecSq != null && returningRecSq.routePath.Count == 2,
                "Recalled away squad MUST fly home along shortest direct path (NO instant teleport!)");
            Require(batHome.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.Guard) == 1,
                "Before recalled squad finishes flying home, batHome still only has its 1 original Guard!");
            // Complete the flight home so recalled survivors physically arrive into InsideHiveDefense
            returningRecSq.segmentProgress = 0.999f;
            simRec.Tick(0.05f);

            var homeGuardsAfter = batHome.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.Guard).Select(u => u.hp).OrderBy(x => x).ToList();
            var homeSpittersAfter = batHome.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.VenomSpitter).Select(u => u.hp).ToList();
            Require(BeeKingDefs.Roles[BeeRole.Guard].maxHp == 20 && BeeKingDefs.Roles[BeeRole.Guard].attack == 3,
                "Guard Bee rebalanced to 20 HP and 3 ATK");
            Require(BeeKingDefs.Roles[BeeRole.ArmorTank].maxHp == 42 && BeeKingDefs.Roles[BeeRole.ArmorTank].attack == 4,
                "ArmorTank rebalanced to 42 HP and 4 ATK");
            Require(BeeKingDefs.Roles[BeeRole.WindAssassin].attack == 10 && Mathf.Approximately(BeeKingDefs.Roles[BeeRole.PollenMage].attackInterval, 2.5f),
                "WindAssassin base ATK = 10 & PollenMage throws every 2.5s");
            Require(BeeKingDefs.Enemies[ThreatType.MantisSoldier].baseAttack >= 20,
                "MantisSoldier has lethal single-target 20+ ATK");
            Require(homeGuardsAfter.Count == 3 && homeGuardsAfter[0] == 5 && homeGuardsAfter[1] == 11 && homeGuardsAfter[2] == 20,
                $"Home defense MUST have 1 original Guard (20 HP) + 2 recalled wounded Guards (5 HP & 11 HP), ZERO resurrection/clones! Got [{string.Join(",", homeGuardsAfter)}]");
            Require(homeSpittersAfter.Count == 1 && homeSpittersAfter[0] == 4,
                $"Home defense MUST have ONLY 1 recalled wounded VenomSpitter at exact 4 HP (NOT 14 HP)! Got [{string.Join(",", homeSpittersAfter)}]");

            // Scene B5b: STRICT NO-CLONING WHEN HOME DEFENDERS DIE & ZERO OUTSIDE FORCES EXIST!
            // Reproduces exact bug report: soldiers defending inside hive nearly all die -> pressing Phòng Hộ MUST NOT spawn/clone a duplicate squad!
            var simNoDup = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simNoDup.MotherColony.guards = 4; simNoDup.MotherColony.venomSpitters = 2; simNoDup.MotherColony.workers = 3;
            simNoDup.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var batNoDup = simNoDup.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
            Require(batNoDup != null && simNoDup.FreeGuards(simNoDup.MotherColony) == 0 && simNoDup.FreeVenomSpitters(simNoDup.MotherColony) == 0,
                "While home defenders fight in InsideHiveDefense, FreeGuards & FreeVenomSpitters MUST be 0 (not free to clone!)");
            // Kill 3 of 4 Guards and both Spitters so only 1 wounded Guard (5 HP) + 3 Workers remain
            var defGuards = batNoDup.units.Where(u => u.isPlayer && !u.isStructure && u.beeRole == BeeRole.Guard).ToList();
            for (int gi = 0; gi < 3; gi++) { defGuards[gi].hp = 0; defGuards[gi].isDying = true; }
            defGuards[3].hp = 5;
            foreach (var spu in batNoDup.units.Where(u => u.isPlayer && u.beeRole == BeeRole.VenomSpitter)) { spu.hp = 0; spu.isDying = true; }
            simNoDup.Tick(0.1f);
            string recEmptyErr = simNoDup.EmergencyRecallToDefendHive(NodeId.MotherHive);
            string reinfBlockedErr = simNoDup.SendAllCombatReinforcements(batNoDup.battleId, NodeId.MotherHive);
            int livingGuardsAfter = batNoDup.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && u.beeRole == BeeRole.Guard);
            int livingSpittersAfter = batNoDup.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && u.beeRole == BeeRole.VenomSpitter);
            Require(recEmptyErr != null && reinfBlockedErr != null && livingGuardsAfter == 1 && defGuards[3].hp == 5 && livingSpittersAfter == 0,
                $"Pressing Phòng Hộ with 0 outside squads MUST NOT spawn or resurrect any units! (guards={livingGuardsAfter}, hp={defGuards[3].hp}, spitters={livingSpittersAfter})");

            // Scene B5c: WIN MINI-BOSS -> RETURNING HOME -> HIVE RAIDED -> PRESS HỘ GIÁ (AND NATURAL ARRIVAL INTO ACTIVE HIVE DEFENSE)!
            // Reproduces exact user bug report: win mini-boss, while flying home hive is raided, pressing Hộ Giá MUST bring all returning survivors into hiveBat!
            {
                // Sub-case A: Press EmergencyRecallToDefendHive while winning mini-boss squad is ReturningHome
                var simMbRec = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
                simMbRec.MotherColony.guards = 5; simMbRec.MotherColony.venomSpitters = 2; simMbRec.MotherColony.workers = 2;
                simMbRec.GetNode(NodeId.CrossroadsHollow).discovered = true;
                simMbRec.GetNode(NodeId.CrossroadsHollow).strongholdActive = false;
                simMbRec.GetNode(NodeId.CrossroadsHollow).miniBossPresent = true;
                simMbRec.GetNode(NodeId.CrossroadsHollow).miniBossType = ThreatType.OrchidMantisMiniBoss;
                Require(simMbRec.DispatchSquad(NodeId.MotherHive, NodeId.CrossroadsHollow, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 5, false, SpecialistId.None, MutationId.None, false, false, "Đội Săn Boss", 2) == null,
                    "Dispatch full army to Mini-Boss");
                var mbSq = simMbRec.State.squads.Find(s => s.targetNode == NodeId.CrossroadsHollow);
                Require(mbSq != null && simMbRec.FastForwardSquadToTarget(mbSq.squadId) == null, "Mini-Boss squad engages immediately");
                var batMb = simMbRec.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.WildForestSkirmish);
                Require(batMb != null, "Mini-Boss skirmish started");

                // Simulate winning Mini-Boss: 1 Guard died, 2 Guards wounded (9 HP, 14 HP), 2 Guards full (23 HP), 2 Spitters wounded (6 HP, 10 HP)
                var mbGuards = batMb.units.Where(u => u.isPlayer && u.beeRole == BeeRole.Guard).ToList();
                var mbSpitters = batMb.units.Where(u => u.isPlayer && u.beeRole == BeeRole.VenomSpitter).ToList();
                mbGuards[0].hp = 0; mbGuards[0].isDying = true; batMb.totalFallen++; batMb.fallenByRole[BeeRole.Guard] = 1;
                mbGuards[1].hp = 9; mbGuards[2].hp = 14;
                mbSpitters[0].hp = 6; mbSpitters[1].hp = 10;
                foreach (var eu in batMb.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
                simMbRec.Tick(0.1f);

                Require(batMb.isFinished && batMb.playerWon, "Mini-Boss battle finished in victory");
                Require(mbSq.state == SquadState.ReturningHome && mbSq.guards == 4 && mbSq.venomSpitters == 2,
                    $"Victorious Mini-Boss squad is ReturningHome with 4 Guards + 2 Spitters (got state={mbSq.state}, g={mbSq.guards}, s={mbSq.venomSpitters})");
                Require(simMbRec.MotherColony.woundedBees.Count == 0,
                    $"Wounded Mini-Boss survivors MUST stay on returning squad until arriving home (NOT duplicated into woundedBees early! got {simMbRec.MotherColony.woundedBees.Count})");

                // Raid hits MotherHive while squad is ReturningHome!
                simMbRec.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
                var batHiveMb = simMbRec.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
                Require(batHiveMb != null, "InsideHiveDefense launched while returning from Mini-Boss");
                int soldiersBeforeRecall = batHiveMb.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && BeeKingDefs.Roles[u.beeRole].isCombatUnit);
                Require(soldiersBeforeRecall == 0, $"0 combat soldiers should be inside hive before Hộ Giá (got {soldiersBeforeRecall})");

                // Player presses Hộ Giá (EmergencyRecallToDefendHive) -> squad keeps flying home (NO teleport!), then joins upon arrival!
                Require(simMbRec.EmergencyRecallToDefendHive(NodeId.MotherHive) == null, "Hộ Giá succeeds for ReturningHome Mini-Boss squad");
                Require(mbSq.state == SquadState.ReturningHome && simMbRec.State.squads.Contains(mbSq), "ReturningHome squad continues flying home without teleporting");
                mbSq.segmentProgress = 0.999f;
                simMbRec.Tick(0.05f);
                var recalledGuards = batHiveMb.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.Guard).Select(u => u.hp).OrderBy(x => x).ToList();
                var recalledSpitters = batHiveMb.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.VenomSpitter).Select(u => u.hp).OrderBy(x => x).ToList();
                Require(recalledGuards.Count == 4 && recalledGuards[0] == 9 && recalledGuards[1] == 14 && recalledGuards[2] == 20 && recalledGuards[3] == 20,
                    $"Hộ Giá MUST bring all 4 surviving Guards with exact HP [9,14,20,20]! Got [{string.Join(",", recalledGuards)}]");
                Require(recalledSpitters.Count == 2 && recalledSpitters[0] == 6 && recalledSpitters[1] == 10,
                    $"Hộ Giá MUST bring both surviving Spitters with exact HP [6,10]! Got [{string.Join(",", recalledSpitters)}]");

                // Sub-case B: Returning squad finishes flight naturally while InsideHiveDefense is active -> MUST auto-join hiveBat!
                var simMbArr = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
                simMbArr.MotherColony.guards = 3; simMbArr.MotherColony.workers = 2;
                simMbArr.GetNode(NodeId.CrossroadsHollow).discovered = true;
                simMbArr.GetNode(NodeId.CrossroadsHollow).strongholdActive = false;
                simMbArr.GetNode(NodeId.CrossroadsHollow).miniBossPresent = true;
                simMbArr.GetNode(NodeId.CrossroadsHollow).miniBossType = ThreatType.OrchidMantisMiniBoss;
                simMbArr.DispatchSquad(NodeId.MotherHive, NodeId.CrossroadsHollow, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 3, false, SpecialistId.None, MutationId.None);
                var arrSq = simMbArr.State.squads.Find(s => s.targetNode == NodeId.CrossroadsHollow);
                simMbArr.FastForwardSquadToTarget(arrSq.squadId);
                var batMb2 = simMbArr.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.WildForestSkirmish);
                var g2 = batMb2.units.Where(u => u.isPlayer && u.beeRole == BeeRole.Guard).ToList();
                g2[0].hp = 11; // wounded survivor
                foreach (var eu in batMb2.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
                simMbArr.Tick(0.1f);
                Require(arrSq.state == SquadState.ReturningHome, "Sub-case B squad is ReturningHome");
                simMbArr.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
                var batHiveArr = simMbArr.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
                Require(batHiveArr != null, "Sub-case B InsideHiveDefense active");
                // Fast-advance returning squad flight to doorstep of MotherHive
                arrSq.routeIndex = Mathf.Max(0, (arrSq.routePath?.Count ?? 1) - 2);
                arrSq.segmentProgress = 0.99f;
                simMbArr.Tick(0.5f);
                var arrivedGuards = batHiveArr.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.Guard).Select(u => u.hp).OrderBy(x => x).ToList();
                Require(arrivedGuards.Count == 3 && arrivedGuards[0] <= 11 && arrivedGuards[1] > 0 && arrivedGuards[2] > 0,
                    $"Returning squad arriving home during InsideHiveDefense MUST auto-join hiveBat with exact HP! Got [{string.Join(",", arrivedGuards)}]");
            }

            // Scene B6: POLLEN MAGE SMART TRIAGE (+3 HP heal & ALWAYS targets lowest-HP injured ally!) + LATE-CHAPTER SWARM SCALING + BOSS CHARGE/SWEEP ("Càn Lướt")!
            var simPol = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simPol.State.unlockedMutations.Add(MutationId.LargePollenBasket);
            simPol.GetNode(NodeId.AntOutpost).discovered = true;
            simPol.MotherColony.guards = 2; simPol.MotherColony.pollenMages = 1;
            var sqPol = new SquadData { squadId = "sq_pol", homeColony = NodeId.MotherHive, targetNode = NodeId.AntOutpost, guards = 2, pollenMages = 1 };
            var batPol = simPol.LaunchStrongholdAssault(NodeId.AntOutpost, sqPol);
            var polGuards = batPol.units.Where(u => u.isPlayer && u.beeRole == BeeRole.Guard).ToList();
            var polMage = batPol.units.Find(u => u.isPlayer && u.beeRole == BeeRole.PollenMage);
            polGuards[0].hp = polGuards[0].maxHp; // Full HP
            polGuards[1].hp = 6;                  // Lowest HP injured ally!
            polGuards[1].pos = new Vector2(-2.2f, 2.2f); // Offset clearly away from enemies so targetUnitId MUST be polGuards[1]!
            polMage.attackCooldown = 0f;
            CombatProjectileState capturedBomb = null;
            for (int i = 0; i < 30 && capturedBomb == null; i++)
            {
                simPol.Tick(0.15f);
                capturedBomb = batPol.projectiles.Find(p => p.isPollenHeal);
            }
            Require(capturedBomb != null && capturedBomb.targetUnitId == polGuards[1].unitId,
                $"PollenMage MUST prioritize lobbing Pollen Bomb onto lowest-HP injured ally ({polGuards[1].unitId}, got {capturedBomb?.targetUnitId})");
            int hpBeforeDet = polGuards[1].hp;
            for (int i = 0; i < 15 && batPol.projectiles.Contains(capturedBomb); i++) simPol.Tick(0.10f);
            Require(polGuards[1].hp == hpBeforeDet + 5 && polGuards[1].fervorLeft > 0f,
                $"Base PollenMage (Support C0) heals +5 HP per 2s bomb & grants Fervor ({hpBeforeDet} -> {polGuards[1].hp})");
            // Verify upgrading Military Institute Support Tech upgrades PollenMage heal from +5 HP -> +6 HP (C1)!
            batPol.playerPollenHealBonus = 1;
            polGuards[1].hp = 10;
            polGuards[1].pos = new Vector2(-5.2f, 2.5f); // safely away from enemy melee while testing heal amount
            foreach (var eu in batPol.units.Where(u => !u.isPlayer && !u.isStructure)) eu.attackCooldown = 10f;
            polMage.attackCooldown = 0f;
            CombatProjectileState upgradedBomb = null;
            for (int i = 0; i < 30 && upgradedBomb == null; i++)
            {
                simPol.Tick(0.15f);
                upgradedBomb = batPol.projectiles.Find(p => p.isPollenHeal);
            }
            int hpBeforeUp = polGuards[1].hp;
            for (int i = 0; i < 15 && batPol.projectiles.Contains(upgradedBomb); i++) simPol.Tick(0.10f);
            Require(polGuards[1].hp == hpBeforeUp + 6,
                $"Upgraded PollenMage (Support C1) heals +6 HP ({hpBeforeUp} -> {polGuards[1].hp})");

            // Scene B6b: ROGUELIKE 1/3 POLLEN BLESSINGS (FIRST MINI-BOSS ONLY + 4-5 MAP CAP) + MAP NODE PURIFICATION CHECK!
            {
                var simBl = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
                Require(simBl.MaxBlessingsCurrentMap == 4 && BeeKingDefs.MaxBlessingsForChapter(3, GameMode.Campaign) == 4 &&
                        BeeKingDefs.MaxBlessingsForChapter(4, GameMode.Campaign) == 5 && BeeKingDefs.MaxBlessingsForChapter(6, GameMode.Campaign) == 5,
                    "Roguelike Blessing map cap is 4 for Ch1-3 and 5 for Ch4-6");

                // 1st Mini-Boss in chapter MUST drop a Roguelike Blessing card; 2nd Mini-Boss in same chapter MUST NOT!
                var mbNode = simBl.GetNode(NodeId.LonganGrove);
                mbNode.discovered = true; mbNode.strongholdActive = false;
                mbNode.miniBossPresent = true; mbNode.miniBossType = ThreatType.OrchidMantisMiniBoss;
                simBl.MotherColony.guards = 5;
                var sqMb1 = new SquadData { squadId = "sq_mb1", homeColony = NodeId.MotherHive, targetNode = NodeId.LonganGrove, guards = 3 };
                var batMb1 = simBl.LaunchSkirmishAtNode(NodeId.LonganGrove, sqMb1, new ThreatData { threatId = "t_mb1", type = ThreatType.OrchidMantisMiniBoss, node = NodeId.LonganGrove, isActive = true });
                foreach (var eu in batMb1.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
                simBl.Tick(0.1f);
                Require(batMb1.isFinished && batMb1.playerWon && batMb1.grantsBlessingDraft && simBl.State.chapterFirstMiniBossBlessingDropped,
                    "1st Mini-Boss victory of the chapter MUST grant a Roguelike Blessing card!");

                // Spawn & kill a 2nd Mini-Boss on the same chapter -> MUST NOT drop another Roguelike Blessing card!
                mbNode.miniBossPresent = true; mbNode.miniBossType = ThreatType.StagBeetleMiniBoss;
                var sqMb2 = new SquadData { squadId = "sq_mb2", homeColony = NodeId.MotherHive, targetNode = NodeId.LonganGrove, guards = 3 };
                var batMb2 = simBl.LaunchSkirmishAtNode(NodeId.LonganGrove, sqMb2, new ThreatData { threatId = "t_mb2", type = ThreatType.StagBeetleMiniBoss, node = NodeId.LonganGrove, isActive = true });
                foreach (var eu in batMb2.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
                simBl.Tick(0.1f);
                Require(batMb2.isFinished && batMb2.playerWon && !batMb2.grantsBlessingDraft,
                    "2nd Mini-Boss in the same chapter MUST NOT grant another Roguelike Blessing card!");

                var picks = simBl.DrawBlessingChoices(3);
                Require(picks != null && picks.Count == 3 && picks.Distinct().Count() == 3, "DrawBlessingChoices(3) yields 3 distinct Roguelike Blessings");
                int baseMaxHp = simBl.MotherColony.HiveMaxHp;
                Require(simBl.SelectBlessing(BlessingId.HiveFortress) == null && simBl.MotherColony.HiveMaxHp == baseMaxHp + 24,
                    "HiveFortress Blessing grants +24 HiveMaxHp");
                int baseLarvae = simBl.MotherColony.pendingLarvae;
                Require(simBl.SelectBlessing(BlessingId.GoldenLarvaBloom) == null && simBl.MotherColony.pendingLarvae == baseLarvae + 1,
                    "GoldenLarvaBloom Blessing immediately grants +1 larva");
                var wSq = new SquadData { workers = 2 };
                float spdBefore = simBl.ComputeSquadSpeed(wSq, false);
                int cargoBefore = simBl.ComputeSquadMaxCargo(wSq);
                Require(simBl.SelectBlessing(BlessingId.SwiftForager) == null &&
                        simBl.ComputeSquadSpeed(wSq, false) > spdBefore * 1.15f &&
                        simBl.ComputeSquadMaxCargo(wSq) == cargoBefore + 1,
                    "SwiftForager Blessing boosts worker speed +20% and cargo +1");
                Require(simBl.SelectBlessing(BlessingId.WaxShieldPollen) == null, "4th Blessing applies cleanly in Ch1");
                // Ch1 cap == 4 -> 5th Blessing MUST be blocked!
                Require(simBl.SelectBlessing(BlessingId.VenomChainBurst) != null && simBl.DrawBlessingChoices(3).Count == 0,
                    "Ch1 strictly caps Roguelike Blessings at 4 cards!");
                // Switching to Ch4 raises cap to 5 cards!
                simBl.State.chapter = 4;
                Require(simBl.SelectBlessing(BlessingId.VenomChainBurst) == null && simBl.State.activeBlessings.Count == 5 && simBl.DrawBlessingChoices(3).Count == 0,
                    "Ch4 allows up to 5 Roguelike Blessings and caps cleanly at 5!");

                simBl.GetNode(NodeId.AntOutpost).discovered = true;
                var sqPur = new SquadData { squadId = "sq_pur", homeColony = NodeId.MotherHive, targetNode = NodeId.AntOutpost, guards = 3 };
                NodeId purifiedFired = NodeId.MotherHive;
                simBl.OnNodePurified += nid => purifiedFired = nid;
                var batPur = simBl.LaunchStrongholdAssault(NodeId.AntOutpost, sqPur);
                Require(batPur.hasWaxShieldPollen && batPur.hasVenomChainBurst && batPur.hasHiveFortress,
                    "Active Roguelike Blessings propagate into SwarmBattle");
                foreach (var eu in batPur.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
                simBl.Tick(0.1f);
                Require(purifiedFired == NodeId.AntOutpost && simBl.State.purifiedNodes.Contains(NodeId.AntOutpost) && !batPur.grantsBlessingDraft,
                    "Conquering a Stronghold marks node purified & respects 5-card map cap");
            }

            // Progressive Stronghold Tiering (Ổ #1 < Ổ #2 < Ổ #3) + Growth Over Time + 10-15 Boss Lair Army + Campaign Roaming Mini-Bosses!
            var simProg = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var campProg = new CampaignDirector(simProg);
            campProg.StartChapter(1);
            var n1 = simProg.GetNode(NodeId.AntOutpost);       // Ổ #1 (tier 0)
            var n2 = simProg.GetNode(NodeId.CrossroadsHollow); // Ổ #2 (tier 1)
            var n3 = simProg.GetNode(NodeId.LonganGrove);      // Inactive in Ch1 (only 2 enemy bases!)
            Require(n1.strongholdActive && n2.strongholdActive && !n3.strongholdActive && n1.strongholdTierIndex == 0 && n2.strongholdTierIndex == 1,
                "Chapter 1 has 2 active strongholds with sequential difficulty tiers 0 < 1");
            Require(simProg.EstimateStrongholdGarrisonCount(n1) < simProg.EstimateStrongholdGarrisonCount(n2),
                $"Stronghold garrison scales progressively across Ổ #1 ({simProg.EstimateStrongholdGarrisonCount(n1)}) < Ổ #2 ({simProg.EstimateStrongholdGarrisonCount(n2)})");

            // Stronghold Growth Over Time + Campaign Roaming Mini-Boss spawn!
            for (int i = 0; i < 80; i++) simProg.Tick(1.0f); // 80s elapsed
            Require(n1.strongholdGrownGarrison >= 1, $"Enemy stronghold breeds extra defenders over time (grown={n1.strongholdGrownGarrison})");
            Require(simProg.State.nodes.Any(x => x.miniBossPresent && x.isRoamingMiniBoss),
                "Roaming Mini-Bosses spawn automatically in Campaign!");

            // Boss Lair Army check: Ch1 Final Boss has 10..15 guards + 1 Boss; Ch6 Final Boss has 15 guards + 1 Boss!
            var simScale = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simScale.State.chapter = 6;
            simScale.State.chapterBossSpawned = true;
            simScale.GetNode(NodeId.LycheeGarden).strongholdActive = true;
            simScale.GetNode(NodeId.LycheeGarden).miniBossPresent = true;
            simScale.GetNode(NodeId.LycheeGarden).miniBossType = ThreatType.HornetBoss;
            simScale.GetNode(NodeId.LycheeGarden).discovered = true;
            var sqCh6 = new SquadData { squadId = "sq_ch6", homeColony = NodeId.MotherHive, targetNode = NodeId.LycheeGarden, guards = 4 };
            var batCh6 = simScale.LaunchStrongholdAssault(NodeId.LycheeGarden, sqCh6);
            int ch6GuardsOnly = batCh6.units.Count(u => !u.isPlayer && !u.isStructure && u.enemyType != ThreatType.HornetBoss);
            var ch6HornetSmall = batCh6.units.Find(u => !u.isPlayer && u.enemyType == ThreatType.HornetBoss);
            Require(ch6GuardsOnly >= 15 && ch6HornetSmall != null,
                $"Chapter 6 Final Boss Lair spawns 15 guards + HornetBoss (got {ch6GuardsOnly} guards)");

            // Final Boss Anti-Swarm Scaling + Map-Wide Damage & 1.5s Stun skill verification!
            int bossHpSmallSwarm = ch6HornetSmall.maxHp;
            int bossAtkSmallSwarm = ch6HornetSmall.attack;
            var simFinalBig = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simFinalBig.State.chapter = 6;
            simFinalBig.State.chapterBossSpawned = true;
            simFinalBig.GetNode(NodeId.LycheeGarden).strongholdActive = true;
            simFinalBig.GetNode(NodeId.LycheeGarden).miniBossPresent = true;
            simFinalBig.GetNode(NodeId.LycheeGarden).miniBossType = ThreatType.HornetBoss;
            simFinalBig.GetNode(NodeId.LycheeGarden).discovered = true;
            var sqCh6Big = new SquadData { squadId = "sq_ch6_big", homeColony = NodeId.MotherHive, targetNode = NodeId.LycheeGarden, guards = 10, armorTanks = 4, venomSpitters = 4 };
            var batCh6Big = simFinalBig.LaunchStrongholdAssault(NodeId.LycheeGarden, sqCh6Big);
            var ch6HornetBig = batCh6Big.units.Find(u => !u.isPlayer && u.enemyType == ThreatType.HornetBoss);
            Require(ch6HornetBig != null && ch6HornetBig.maxHp > bossHpSmallSwarm && ch6HornetBig.attack > bossAtkSmallSwarm,
                $"Final Boss MUST scale up HP & ATK with larger player swarm (small={bossHpSmallSwarm}/{bossAtkSmallSwarm} vs big={ch6HornetBig?.maxHp}/{ch6HornetBig?.attack})");

            // Trigger Final Boss Cycle 0: LÔI ĐÌNH ĐẾ VƯƠNG (Map-Wide Damage + 1.5s Arena-Wide Stun!)
            ch6HornetBig.bossSkillCycle = 0;
            ch6HornetBig.skillCooldown = 0.05f;
            bool sawGlobalTelegraph = false;
            bool sawGlobalStorm = false;
            for (int ti = 0; ti < 30; ti++)
            {
                simFinalBig.Tick(0.10f);
                if (batCh6Big.vfxEvents.Any(v => v.kind == CombatVfxKind.GlobalStunTelegraph)) sawGlobalTelegraph = true;
                if (batCh6Big.vfxEvents.Any(v => v.kind == CombatVfxKind.GlobalStunStorm)) { sawGlobalStorm = true; break; }
            }
            var livingAfterStorm = batCh6Big.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0).ToList();
            Require(sawGlobalTelegraph && sawGlobalStorm && livingAfterStorm.Count > 0 && livingAfterStorm.All(p => p.stunLeft >= 1.3f),
                $"Final Boss Lôi Đình Đế Vương telegraphs, casts GlobalStunStorm, and stuns EVERY player unit on the arena for 1.5s (tele={sawGlobalTelegraph}, storm={sawGlobalStorm}, minStun={(livingAfterStorm.Count > 0 ? livingAfterStorm.Min(p => p.stunLeft) : 0f):0.2f}s)");

            // Boss Alternate Charge/Sweep ("Càn Lướt") Skill verification (OrchidMantisMiniBoss LƯỚT HÁI HOA ĐAO!)
            var simBoss = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simBoss.MotherColony.guards = 4;
            var sqBoss = new SquadData { squadId = "sq_mb", homeColony = NodeId.MotherHive, targetNode = NodeId.LonganGrove, guards = 4 };
            var batBoss = simBoss.LaunchSkirmishAtNode(NodeId.LonganGrove, sqBoss, new ThreatData { threatId = "mb_test", type = ThreatType.OrchidMantisMiniBoss, node = NodeId.LonganGrove, isActive = true });
            var mantisBoss = batBoss.units.Find(u => !u.isPlayer && u.enemyType == ThreatType.OrchidMantisMiniBoss);
            Require(mantisBoss != null, "OrchidMantisMiniBoss spawned");
            mantisBoss.bossSkillCycle = 1; // Trigger ÁM SÁT LẺN RA HÀNG SAU (backline blink assassinate)!
            mantisBoss.skillCooldown = 0.05f;
            Vector2 bossPosBefore = mantisBoss.pos;
            bool sawAssassinBanner = false;
            for (int i = 0; i < 30; i++)
            {
                simBoss.Tick(0.15f);
                if (batBoss.activeBossSkillBanner != null && batBoss.activeBossSkillBanner.Contains("ÁM SÁT")) sawAssassinBanner = true;
                if (mantisBoss.bossSkillCycle >= 2) break;
            }
            Require(sawAssassinBanner && mantisBoss.bossSkillCycle >= 2 && Vector2.Distance(bossPosBefore, mantisBoss.pos) >= 1.5f,
                $"OrchidMantisMiniBoss executes backline assassination blink (banner={sawAssassinBanner}, cycle={mantisBoss.bossSkillCycle}, moved={Vector2.Distance(bossPosBefore, mantisBoss.pos):0.0}m)");

            // Scene C: Ch1 Final Boss (AntQueenBoss) Swarm Skill + VenomSpitter Bleed + PollenMage Bomb AoE + Fervor + ZERO lasers + ClaimBattleLoot!
            var simC = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var campC = new CampaignDirector(simC);
            campC.StartChapter(1);
            // Clear the 3 regular Ch1 outposts so Final Mission spawns AntQueenBoss at AntOutpost!
            simC.GetNode(NodeId.AntOutpost).strongholdActive = false;
            simC.GetNode(NodeId.CrossroadsHollow).strongholdActive = false;
            simC.GetNode(NodeId.LonganGrove).strongholdActive = false;
            campC.Tick(0.2f);
            simC.State.unlockedMutations.AddRange(new[] { MutationId.WaxArmor, MutationId.WindWings, MutationId.LargePollenBasket });
            simC.MotherColony.armorTanks = 6; simC.MotherColony.guards = 10; simC.MotherColony.windAssassins = 8;
            simC.MotherColony.venomSpitters = 8; simC.MotherColony.pollenMages = 4;
            Require(simC.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 10, false, SpecialistId.None, MutationId.None, false, false, "Đội Hạ Kiến Chúa", 8, 6, 8, 4) == null, "Dispatch final boss siege army");
            Require(simC.State.squads[0].state == SquadState.MovingToTarget, "Outbound attack squad visibly marches (MovingToTarget)");
            for (int i = 0; i < 100 && simC.ActiveBattles.Count == 0; i++) simC.Tick(0.5f);
            Require(simC.ActiveBattles.Count == 1 && simC.ActiveBattles[0].kind == BattleKind.TerritorySiege, "Arriving squad launches TerritorySiege");

            var batC = simC.ActiveBattles[0];
            int ch1BossGuards = batC.units.Count(u => !u.isPlayer && !u.isStructure && u.enemyType != ThreatType.AntQueenBoss);
            Require(batC.units.Any(u => !u.isPlayer && u.enemyType == ThreatType.AntQueenBoss) && ch1BossGuards >= 10 && ch1BossGuards <= 15,
                $"Ch1 Final Mission spawns AntQueenBoss + 10-15 guards (got {ch1BossGuards} guards)!");
            bool sawVenomDroplet = false, sawLaserBeam = false, sawBleed = false, sawBleedCircleVfx = false, sawVenomShotFlower = false, sawPollenCloud = false, sawFervor = false;
            for (int i = 0; i < 450 && !batC.isFinished; i++)
            {
                simC.Tick(0.20f);
                if (batC.projectiles.Any(p => p.isVenom)) sawVenomDroplet = true;
                if (batC.vfxEvents.Any(v => v.kind == CombatVfxKind.VenomBeam)) sawLaserBeam = true;
                if (batC.vfxEvents.Any(v => v.kind == CombatVfxKind.BleedDrip)) sawBleedCircleVfx = true;
                if (batC.vfxEvents.Any(v => v.vfxId != null && (v.vfxId.StartsWith("vspl") || v.vfxId.StartsWith("vsp")))) sawVenomShotFlower = true;
                if (batC.units.Any(u => !u.isPlayer && u.bleedLeft > 0f)) sawBleed = true;
                if (batC.vfxEvents.Any(v => v.kind == CombatVfxKind.PollenCloud)) sawPollenCloud = true;
                if (batC.units.Any(u => u.isPlayer && u.fervorLeft > 0f)) sawFervor = true;
            }
            Require(sawVenomDroplet && !sawLaserBeam && sawBleed && !sawBleedCircleVfx && !sawVenomShotFlower,
                "VenomSpitter shoots droplets with ZERO lasers/green flower splashes and ZERO red BleedDrip circles");
            Require(sawPollenCloud && sawFervor, "PollenMage lobs Pollen Bomb creating PollenCloud AoE & Fervor buff");
            Require(batC.isFinished && batC.playerWon && !batC.lootClaimed && batC.rewardNectar > 0, "Victory spoils await ClaimBattleLoot");
            Require(simC.ClaimBattleLoot(batC) && batC.lootClaimed && !simC.ClaimBattleLoot(batC), "ClaimBattleLoot awards once");

            for (int i = 0; i < 80 && simC.State.squads.Count > 0; i++) simC.Tick(0.5f);
            Require(simC.State.squads.Count == 0, "Returning combat squad lands home cleanly");
        }

        static void VerifyMutationsAndAtomicSave()
        {
            // RULE CHECK: Basic 3-species upgrades do NOT require MutationInstitute, whereas new-species mutations DO!
            var simRule = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            simRule.State.adaptationMarks = 5;
            Require(simRule.MotherColony.CountReadyRooms(RoomType.MutationInstitute) == 0, "Fresh colony has no MutationInstitute");
            Require(simRule.UnlockMutation(MutationId.ExpandedHoneyCrop) == null,
                "Basic 3-species upgrade (ExpandedHoneyCrop) unlocks WITHOUT MutationInstitute!");
            string blockedSpeciesErr = simRule.UnlockMutation(MutationId.WaxArmor);
            Require(blockedSpeciesErr != null && blockedSpeciesErr.Contains("Viện Chuyển Dạng"),
                "New-species mutation (WaxArmor -> ArmorTank) MUST require built MutationInstitute first!");

            // Build MutationInstitute -> now species mutation succeeds, triggers Quarters guide event, and starts with 0 housing cap until Quarters built!
            BeeRole guidedRole = BeeRole.Worker;
            simRule.OnNewSpeciesUnlocked += r => guidedRole = r;
            simRule.MotherColony.cells[8].room = RoomType.MutationInstitute;
            simRule.MotherColony.cells[8].buildLeft = 0f;
            Require(simRule.UnlockMutation(MutationId.WaxArmor) == null, "WaxArmor unlocks cleanly after building MutationInstitute");
            Require(guidedRole == BeeRole.ArmorTank, "Unlocking ArmorTank fires OnNewSpeciesUnlocked Quarters guide!");
            Require(simRule.MotherColony.GetRoleHousingCap(BeeRole.ArmorTank) == 0,
                "Newly unlocked ArmorTank has 0 housing cap until player builds & assigns BeeQuarters for ArmorTank!");
            simRule.MotherColony.cells[9].room = RoomType.BeeQuarters;
            simRule.MotherColony.cells[9].assignedCaste = BeeRole.ArmorTank;
            Require(simRule.MotherColony.GetRoleHousingCap(BeeRole.ArmorTank) >= 4,
                "Assigning BeeQuarters to ArmorTank grants housing cap >= 4");

            var sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var camp = new CampaignDirector(sim);
            camp.JumpToChapterForTestOrSelect(5);
            sim.State.adaptationMarks = 15;
            foreach (MutationId id in Enum.GetValues(typeof(MutationId)))
            {
                if (id == MutationId.None || sim.State.unlockedMutations.Contains(id)) continue;
                Require(sim.UnlockMutation(id) == null, $"Unlock mutation {id}");
            }
            Require(sim.State.unlockedMutations.Count == 9, "All 9 mutations unlocked");

            string testPath = Path.Combine(Application.temporaryCachePath, "beeking_test_save.json");
            if (File.Exists(testPath)) File.Delete(testPath);
            if (File.Exists(testPath + ".bak")) File.Delete(testPath + ".bak");
            sim.MotherColony.hiveHp = 42;
            sim.SaveCheckpointSnapshot("CP1");
            Require(AtomicSaveManager.WriteSave(sim.State, testPath), "Save write 1");
            Require(AtomicSaveManager.WriteSave(sim.State, testPath), "Save write 2");
            File.WriteAllText(testPath, "{BAD");
            var recovered = AtomicSaveManager.LoadSave(testPath);
            Require(recovered != null && recovered.colonies[0].hiveHp == 42, "Save backup preserves Hive Core HP");
        }

        static void VerifyEndlessSurvivalAndRankSystem()
        {
            // 1. Endless Survival Mode Setup + Turn 1 Starter Roguelike Blessing Card
            var sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival));
            var camp = new CampaignDirector(sim);
            Require(BeeKingDefs.IsEndlessMode(sim.State.mode), "EndlessSurvival mode recognized");
            Require(sim.MaxBlessingsCurrentMap == 9, "EndlessSurvival allows up to all 9 Roguelike Blessing cards");
            Require(sim.MotherColony.youngQueens >= 1, "EndlessSurvival starts with YoungQueen ready for splitting off sub-colonies");
            Require(sim.GetNode(NodeId.CrossroadsHollow).discovered && sim.GetNode(NodeId.DitchHollow).discovered,
                "EndlessSurvival pre-discovers 2 empty hollows for rapid sub-colony expansion");

            bool turn1CardOffered = false;
            camp.OnEndlessTurn1Blessing += () => turn1CardOffered = true;
            camp.Tick(0.2f);
            Require(turn1CardOffered && sim.State.endlessTurn1BlessingOffered, "Endless Turn 1 immediately offers starter Roguelike Blessing card!");
            var turn1Choices = sim.DrawBlessingChoices(3);
            Require(turn1Choices.Count == 3 && sim.SelectBlessing(turn1Choices[0]) == null, "Turn 1 Blessing card selected cleanly");

            // 2. Wave 1 early-call bonus (+6 Nectar) & Launch
            int necBefore = sim.MotherColony.nectar;
            var w1Bat = sim.LaunchEndlessWave(true);
            Require(w1Bat != null && w1Bat.isEndlessWave && w1Bat.endlessWaveNumber == 1, "Wave 1 launches as Endless InsideHiveDefense");
            Require(sim.MotherColony.nectar == Mathf.Min(sim.MotherColony.NectarCap, necBefore + 6), "Calling wave early grants +6 Nectar bonus");
            // Clear Wave 1
            foreach (var eu in w1Bat.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
            sim.Tick(0.15f);
            Require(w1Bat.isFinished && w1Bat.playerWon && !w1Bat.grantsBlessingDraft, "Wave 1 win does NOT drop extra card (only Turn 1 + every 5 waves!)");

            // 3. Sub-Colony Mutual Reinforcement (Real living bees transferred directly into sister colony's active InsideHiveDefense, ZERO cloning!)
            var subCol = new ColonyData
            {
                colonyId = NodeId.CrossroadsHollow,
                nameVi = "Tổ Con Ngã Ba",
                isMotherHive = false,
                isOwned = true,
                queenLevel = 1,
                unlockedTiers = 1,
                hiveHp = 180,
                workers = 4,
                guards = 5,
                venomSpitters = 3
            };
            subCol.cells = new CombCellData[19];
            for (int ci = 0; ci < 19; ci++) subCol.cells[ci] = new CombCellData { room = RoomType.Empty };
            subCol.cells[0].room = RoomType.QueenChamber;
            sim.State.colonies.Add(subCol);
            sim.GetNode(NodeId.CrossroadsHollow).isOwned = true;

            // Jump to Wave 5 (Boss Milestone Wave -> guaranteed WaveHazard + Boss unit + Blessing Card drop!)
            sim.State.endlessWave = 4;
            sim.State.nextWaveHazard = BeeKingSimulation.RollWaveHazard(5);
            Require(sim.State.nextWaveHazard != WaveHazardType.None, "Milestone Wave 5 MUST roll a Wave Hazard debuff!");
            var w5Bat = sim.LaunchEndlessWave(false);
            Require(w5Bat != null && w5Bat.endlessWaveNumber == 5 && w5Bat.waveHazard != WaveHazardType.None,
                "Wave 5 launches with guaranteed active Wave Hazard");
            Require(w5Bat.units.Any(u => !u.isPlayer && SwarmCombatEngine.IsBossType(u.enemyType)),
                "Wave 5 milestone spawns an escalating Boss enemy!");

            int motherTotalBefore = sim.MotherColony.TotalCombatBees;
            int subTotalBefore = subCol.TotalCombatBees;
            int subFreeBefore = sim.FreeTotalCombatBees(subCol);
            int w5DefendersBefore = w5Bat.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0);
            Require(sim.SendInterColonyReinforcements(NodeId.CrossroadsHollow, NodeId.MotherHive, 6) == null,
                "Sister colony dispatches 6 real living combat bees to fly to MotherHive Wave 5 defense!");
            var lentSq = sim.State.squads.Find(s => s.isLentDefenseAid && s.homeColony == NodeId.CrossroadsHollow && s.targetNode == NodeId.MotherHive);
            Require(lentSq != null && lentSq.state == SquadState.MovingToTarget && lentSq.routePath.Count == 2,
                "Inter-colony defense aid flies shortest direct path (NO instant teleport!)");
            Require(w5Bat.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0) == w5DefendersBefore,
                "Before lent defense squad finishes flying, Wave 5 defender count has NOT teleported yet");
            lentSq.segmentProgress = 0.999f;
            sim.Tick(0.05f);
            int w5DefendersAfter = w5Bat.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0);
            Require(w5DefendersAfter == w5DefendersBefore + 6, $"Exact +6 lent reinforcements physically arrived into Wave 5 defense ({w5DefendersBefore} -> {w5DefendersAfter})");
            Require(sim.FreeTotalCombatBees(subCol) == subFreeBefore - 6 && subCol.TotalCombatBees == subTotalBefore && sim.MotherColony.TotalCombatBees == motherTotalBefore,
                "Lent Sub-Colony defenders stay owned by Sub-Colony and are reserved while defending (ZERO cloning / ZERO permanent theft!)");

            // Simulate 1 lent defender KIA and 1 lent defender wounded -> verify KIA & wounded return accurately to Sub-Colony!
            var lentUnits = w5Bat.units.Where(u => u.isPlayer && u.isLentReinforcement && u.sourceColony == NodeId.CrossroadsHollow).ToList();
            Require(lentUnits.Count == 6, $"All 6 lent units carry sourceColony=CrossroadsHollow (got {lentUnits.Count})");
            lentUnits[0].hp = 0; lentUnits[0].isDying = true; w5Bat.totalFallen++; w5Bat.RecordFallen(NodeId.CrossroadsHollow, lentUnits[0].beeRole);
            lentUnits[1].hp = Mathf.Max(2, lentUnits[1].maxHp / 2);

            // Defeat Wave 5 Boss -> grants Roguelike Blessing card draft & auto-returns all surviving lent defenders to Sub-Colony!
            foreach (var eu in w5Bat.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
            sim.Tick(0.15f);
            Require(w5Bat.isFinished && w5Bat.playerWon && w5Bat.grantsBlessingDraft && sim.State.endlessBossesDefeated == 1,
                "Clearing Wave 5 Boss grants Roguelike Blessing card draft & increments endlessBossesDefeated!");
            Require(subCol.TotalCombatBees == subTotalBefore - 1 && sim.MotherColony.TotalCombatBees == motherTotalBefore,
                $"After defense ends, 5 surviving lent defenders auto-return to Sub-Colony & 1 KIA deducts from Sub-Colony (sub={subCol.TotalCombatBees}/{subTotalBefore - 1}, mother={sim.MotherColony.TotalCombatBees}/{motherTotalBefore})");
            Require(subCol.woundedBees.Count == 1 && sim.FreeTotalCombatBees(subCol) == subFreeBefore - 2,
                $"Wounded lent defender returns to Sub-Colony HealingChamber and 4 healthy return free immediately (wounded={subCol.woundedBees.Count}, free={sim.FreeTotalCombatBees(subCol)}/{subFreeBefore - 2})");

            // 4. Performance Rank Grading SS / S / A / B / C
            BeeKingDefs.ComputePerformanceRank(true, 26, 9500, out string gSS, out _, out _);
            BeeKingDefs.ComputePerformanceRank(true, 16, 5400, out string gS, out _, out _);
            BeeKingDefs.ComputePerformanceRank(true, 11, 3200, out string gA, out _, out _);
            BeeKingDefs.ComputePerformanceRank(true, 6, 1500, out string gB, out _, out _);
            BeeKingDefs.ComputePerformanceRank(true, 2, 400, out string gC, out _, out _);
            Require(gSS == "SS" && gS == "S" && gA == "A" && gB == "B" && gC == "C",
                $"ComputePerformanceRank tiers verified (got {gSS}/{gS}/{gA}/{gB}/{gC})");
        }

        static void VerifyGameDevSkillUpgrades()
        {
            // 1. Audio dB/Perceptual Volume Curve (audio-design skill)
            Require(Mathf.Approximately(FlowerKingdom.Audio.ColonySound.LinearToPerceptualGain(0f), 0f), "Audio perceptual curve true mute at 0");
            Require(Mathf.Approximately(FlowerKingdom.Audio.ColonySound.LinearToPerceptualGain(0.5f), 0.25f), "Audio perceptual curve halves loudness cleanly at 0.5");
            Require(Mathf.Approximately(FlowerKingdom.Audio.ColonySound.LinearToPerceptualGain(1f), 1f), "Audio perceptual curve reaches full gain at 1.0");

            // 2. Game Feel: Trauma Shake, Hit-Stop (without touching Time.timeScale) & ReducedMotion accessibility
            var juiceGo = new GameObject("TempJuiceVerify");
            try
            {
                var juice = juiceGo.AddComponent<BeeKing.Presentation.BeeKingJuiceSystem>();
                juice.ApplySettings(new GameSettingsData { cameraShake = true, reducedMotion = false, vibrationEnabled = false });
                juice.TriggerFeedback(BeeKing.Presentation.FeedbackTier.BossImpact);
                Require(juice.Trauma >= 0.5f && juice.HitStopRemaining >= 0.05f, "BossImpact triggers trauma shake & hit-stop");
                float filtered = juice.FilterSimDelta(0.02f);
                Require(filtered < 0.01f && Mathf.Approximately(Time.timeScale, 1f), "Hit-stop slows sim delta cleanly WITHOUT altering Time.timeScale");

                juice.ApplySettings(new GameSettingsData { cameraShake = true, reducedMotion = true, vibrationEnabled = false });
                juice.TriggerFeedback(BeeKing.Presentation.FeedbackTier.BossImpact);
                Require(Mathf.Approximately(juice.Trauma, 0f), "ReducedMotion suppresses camera trauma cleanly");
            }
            finally { UnityEngine.Object.DestroyImmediate(juiceGo); }

            // 3. Roguelike Blessing Synergy Sets (2/3 cards activate Combo Bonus!)
            var synSim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival));
            Require(synSim.SelectBlessing(BlessingId.VenomChainBurst) == null, "Pick 1st VenomStrike card");
            Require(!BeeKingDefs.IsSynergyActive(synSim.State.activeBlessings, BlessingSynergySet.VenomStrikeSet), "1/2 cards does NOT activate synergy yet");
            Require(synSim.SelectBlessing(BlessingId.TwinVenomBolt) == null, "Pick 2nd VenomStrike card -> activates combo!");
            Require(BeeKingDefs.IsSynergyActive(synSim.State.activeBlessings, BlessingSynergySet.VenomStrikeSet), "2/2 VenomStrike cards activates Bộ Độc & Bão Kích!");
            Require(synSim.SelectBlessing(BlessingId.WaxShieldPollen) == null && synSim.SelectBlessing(BlessingId.ThornCarapace) == null, "Pick 2 WaxFortress cards");
            Require(BeeKingDefs.CountActiveSynergies(synSim.State.activeBlessings) == 2, "2 Blessing Synergy Sets active simultaneously");
            var synBat = synSim.LaunchEndlessWave(false);
            Require(synBat != null && synBat.hasVenomSynergy && synBat.hasFortressSynergy && synBat.playerBleedDmgBonus >= 1 && synBat.playerCritChanceBonus >= 0.039f,
                "Active Synergy Sets apply rebalanced live combat bonuses (Bleed +1, Crit +4%, Fortress -8% dmg & regen)!");

            // 4. Deterministic Daily Challenge Seed (roguelike skill: identical seed -> identical hazards & 1/3 card offers!)
            int dailySeed = BeeKingDefs.GetTodayDailySeed(out string dateKey);
            Require(dailySeed >= 100000 && !string.IsNullOrEmpty(dateKey), $"Daily seed deterministic & valid ({dateKey} -> #{dailySeed})");
            var dData1 = BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival);
            dData1.isDailyRun = true; dData1.dailyDateKey = dateKey; dData1.dailySeed = dailySeed;
            var dData2 = BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival);
            dData2.isDailyRun = true; dData2.dailyDateKey = dateKey; dData2.dailySeed = dailySeed;
            var dSim1 = new BeeKingSimulation(dData1);
            var dSim2 = new BeeKingSimulation(dData2);
            var c1 = dSim1.DrawBlessingChoices(3);
            var c2 = dSim2.DrawBlessingChoices(3);
            Require(c1.Count == 3 && c1[0] == c2[0] && c1[1] == c2[1] && c1[2] == c2[2],
                "Daily Challenge deterministic seed produces IDENTICAL 1/3 Blessing Draft cards across runs!");
            for (int w = 1; w <= 20; w++)
                Require(BeeKingSimulation.RollWaveHazard(w, dailySeed) == BeeKingSimulation.RollWaveHazard(w, dailySeed),
                    $"Daily Challenge Wave {w} hazard is 100% deterministic!");

            // 5. Endless Wave 1..20 Pressure Curve Auditor (tower-defense skill: smooth monotonic boss/wave HP & ATK growth, zero brick-wall cliff!)
            int[] checkWaves = { 1, 5, 10, 15, 20 };
            int prevHp = 0, prevAtk = 0;
            foreach (int w in checkWaves)
            {
                var wSim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival));
                wSim.State.endlessWave = w - 1;
                var wb = wSim.LaunchEndlessWave(false);
                int totalEnemyHp = wb.units.Where(u => !u.isPlayer).Sum(u => u.maxHp);
                int totalEnemyAtk = wb.units.Where(u => !u.isPlayer).Sum(u => u.attack);
                Require(totalEnemyHp > prevHp, $"Endless Wave {w} total enemy HP ({totalEnemyHp}) scales cleanly above prior milestone ({prevHp})!");
                Require(totalEnemyAtk > prevAtk, $"Endless Wave {w} total enemy ATK ({totalEnemyAtk}) scales cleanly above prior milestone ({prevAtk})!");
                prevHp = totalEnemyHp;
                prevAtk = totalEnemyAtk;
            }

            // 6. Autonomous Sub-Colonies: Enemy-held Hollows must be conquered first, settle costs 1 YQ + 2W + 1Sc + 1G + 10M + 6P + 6S, and ALL-IN defense aid auto-returns!
            var subSim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival));
            subSim.MotherColony.attackTechLevel = 2;
            subSim.MotherColony.armorTechLevel = 1;
            subSim.MotherColony.youngQueens = 1;
            subSim.MotherColony.workers = 4;
            subSim.MotherColony.scouts = 2;
            subSim.MotherColony.guards = 3;
            subSim.MotherColony.nectar = 30;
            subSim.MotherColony.pollen = 20;
            subSim.MotherColony.wax = 16;
            var hollowNode = subSim.GetNode(NodeId.DitchHollow);
            hollowNode.discovered = true;
            Require(hollowNode.strongholdActive && subSim.QuickSettleSubColony(NodeId.MotherHive, NodeId.DitchHollow) != null,
                "Cannot settle Sub-Colony into an EmptyHollow while occupied by enemies!");
            hollowNode.strongholdActive = false; hollowNode.isOwned = false;

            Require(subSim.QuickSettleSubColony(NodeId.MotherHive, NodeId.DitchHollow) == null, "1-Tap QuickSettleSubColony dispatches cleanly after conquering hollow");
            for (int i = 0; i < 60 && subSim.State.colonies.Count < 2; i++) subSim.Tick(1.0f);
            Require(subSim.State.colonies.Count == 2, "QuickSettleSubColony establishes new Sub-Colony cleanly");

            var subCol = subSim.GetColony(NodeId.DitchHollow);
            Require(subCol != null && subCol.scouts >= 1 && subCol.pollen >= 6 && subCol.autoDevelopEnabled && subCol.attackTechLevel == 2 && subCol.armorTechLevel == 1,
                $"Sub-Colony starts with Scout + Pollen/Wax/Nectar + AutoDevelop=ON & inherits shared Military Tech (atk={subCol?.attackTechLevel}, arm={subCol?.armorTechLevel})!");

            // Upgrading Military Tech on Mother Hive automatically syncs to Sub-Colony!
            subSim.MotherColony.nectar = 60; subSim.MotherColony.pollen = 40; subSim.MotherColony.wax = 20; subSim.State.adaptationMarks = 5;
            subSim.MotherColony.cells[8].room = RoomType.GuardStation; subSim.MotherColony.cells[8].buildLeft = 0f;
            Require(subSim.UpgradeArmyTech(NodeId.MotherHive, 1) == null && subCol.attackTechLevel == 3,
                $"Upgrading Military Tech at Mother Hive syncs automatically to Sub-Colony (sub atk={subCol.attackTechLevel})!");

            // Simulate 45s -> autonomous Sub-Colony builds rooms, recruits bees & auto-shares surplus resources back to Mother Hive!
            subCol.nectar = 30; subCol.pollen = 20; subCol.wax = 14; subCol.pendingLarvae = 3;
            int popBefore = subCol.TotalPopulation;
            int motherNectarBefore = subSim.MotherColony.nectar;
            subSim.MotherColony.nectar = 10;
            for (int i = 0; i < 45; i++) subSim.Tick(1.0f);
            Require(subCol.TotalPopulation > popBefore, $"Autonomous Sub-Colony recruits bees on its own ({popBefore} -> {subCol.TotalPopulation})!");
            Require(subCol.totalSharedNectar > 0 && subSim.MotherColony.nectar > 10,
                $"Autonomous Sub-Colony auto-shares surplus resources to Mother Hive (sharedNectar={subCol.totalSharedNectar}, motherN={subSim.MotherColony.nectar})!");

            // Sub-Colony rules: Strictly 1 Tier ONLY, shares resources freely, defense-only (NEVER attacks or joins away battles!), auto-returns after defense!
            subCol.nectar = 40; subCol.wax = 30; subCol.queenLevel = 2; subCol.guards = 5;
            Require(subCol.MaxUnlockedTier == 1 && subSim.UnlockNextHiveTier(NodeId.DitchHollow) != null,
                "Sub-Colony is strictly capped at 1 Tier and cannot unlock Tier 2!");
            Require(subSim.ShareResourcesBetweenColonies(NodeId.DitchHollow, NodeId.MotherHive) == null,
                "1-Tap ShareResourcesBetweenColonies succeeds");
            subSim.GetNode(NodeId.AntOutpost).discovered = true;
            subSim.GetNode(NodeId.AntOutpost).strongholdActive = true;
            Require(subSim.DispatchSquad(NodeId.DitchHollow, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 3, false, SpecialistId.None, MutationId.None) != null,
                "Sub-Colony army CANNOT be dispatched to attack enemy strongholds!");
            Require(subSim.MobilizeAllSubColonyArmiesTo(NodeId.MotherHive) != null,
                "Sub-Colony army CANNOT be pulled to Mother Hive outside an active InsideHiveDefense!");
            var awaySq = new SquadData { squadId = "sq_away_sub_chk", homeColony = NodeId.MotherHive, targetNode = NodeId.AntOutpost, guards = 2 };
            var awayBat = subSim.LaunchStrongholdAssault(NodeId.AntOutpost, awaySq);
            Require(subSim.SendSisterColonyBattleReinforcements(awayBat.battleId, NodeId.DitchHollow, 4) != null,
                "Sub-Colony army CANNOT reinforce away BattleArena attacks!");
            subSim.ActiveBattles.Clear();

            // When Mother Hive IS raided (InsideHiveDefense), MobilizeAllSubColonyArmiesTo lends ALL (>6) defenders & auto-returns them after victory!
            subCol.guards = 9;
            subSim.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var defBatSub = subSim.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == NodeId.MotherHive);
            int subFreePreDef = subSim.FreeTotalCombatBees(subCol);
            int subTotalPreDef = subCol.TotalCombatBees;
            Require(subFreePreDef >= 9 && defBatSub != null && subSim.MobilizeAllSubColonyArmiesTo(NodeId.MotherHive) == null,
                "Sub-Colony dispatches ALL free defenders (>=9) to fly into Mother Hive InsideHiveDefense in 1 click!");
            Require(subSim.FreeTotalCombatBees(subCol) == 0, $"ALL free Sub-Colony defenders lent & reserved while flying/defending Mother Hive (free={subSim.FreeTotalCombatBees(subCol)})");
            var mobSq = subSim.State.squads.Find(s => s.isLentDefenseAid && s.homeColony == NodeId.DitchHollow && s.targetNode == NodeId.MotherHive);
            Require(mobSq != null && mobSq.state == SquadState.MovingToTarget, "Mobilized Sub-Colony army flies in real time (NO instant teleport!)");
            mobSq.segmentProgress = 0.999f;
            subSim.Tick(0.05f);
            foreach (var pu in defBatSub.units.Where(u => u.isPlayer && u.isLentReinforcement)) pu.hp = pu.maxHp;
            foreach (var eu in defBatSub.units.Where(u => !u.isPlayer)) { eu.hp = 0; eu.isDying = false; }
            subSim.Tick(0.15f);
            Require(defBatSub.isFinished && subCol.TotalCombatBees == subTotalPreDef && subSim.FreeTotalCombatBees(subCol) == subFreePreDef,
                $"Surviving lent Sub-Colony defenders automatically return home to Sub-Colony after defending Mother Hive! (fin={defBatSub.isFinished}, tot={subCol.TotalCombatBees}/{subTotalPreDef}, free={subSim.FreeTotalCombatBees(subCol)}/{subFreePreDef}, w={subCol.woundedBees.Count})");

            // 7. Map 6 Night + Gradual Scout Fog + Stronghold Power Tiers + Shortest-Path Direct Flight (NO looping / NO away-reinforce teleport!)
            Require(BeeKingDefs.IsNightChapter(6), "Chapter 6 MUST be a Night chapter!");
            var ch6Sim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            var ch6Dir = new CampaignDirector(ch6Sim);
            ch6Dir.JumpToChapterForTestOrSelect(6);
            Require(!ch6Sim.GetNode(NodeId.LycheeGarden).discovered && !ch6Sim.GetNode(NodeId.SharedDepot).discovered,
                "Chapter 6 starts shrouded in fog for gradual Scout exploration!");
            Require(ch6Sim.GetStrongholdDisplayLevel(ch6Sim.GetNode(NodeId.AntOutpost)) < ch6Sim.GetStrongholdDisplayLevel(ch6Sim.GetNode(NodeId.BeetleFortress)),
                "Strongholds display progressive Levels so players can pick weaker targets first!");

            // Verify shortest-path routing returns direct 2-node Euclidean flight (zero detour/looping)
            var directRoute = ch6Sim.FindRoute(NodeId.MotherHive, NodeId.BeetleFortress, false, false, out float directDist);
            float expectedDist = Mathf.Max(6f, Vector3.Distance(ch6Sim.NodeWorldPos(NodeId.MotherHive), ch6Sim.NodeWorldPos(NodeId.BeetleFortress)));
            Require(directRoute != null && directRoute.Count == 2 && directRoute[0] == NodeId.MotherHive && directRoute[1] == NodeId.BeetleFortress && Mathf.Approximately(directDist, expectedDist),
                $"FindRoute MUST return direct shortest Euclidean flight path (count={directRoute?.Count}, dist={directDist:0.1f}/{expectedDist:0.1f})");

            // Verify away-battle reinforcement flies in real time and merges cleanly upon arrival
            var reinfSim = new BeeKingSimulation(BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));
            reinfSim.MotherColony.guards = 6;
            reinfSim.GetNode(NodeId.AntOutpost).discovered = true;
            reinfSim.GetNode(NodeId.AntOutpost).strongholdActive = true;
            Require(reinfSim.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 2, false, SpecialistId.None, MutationId.None) == null, "Initial assault squad dispatched");
            var initSq = reinfSim.State.squads.Find(s => s.targetNode == NodeId.AntOutpost);
            reinfSim.FastForwardSquadToTarget(initSq.squadId);
            var activeAwayBat = reinfSim.ActiveBattles.Find(b => !b.isFinished && b.mapNode == NodeId.AntOutpost);
            Require(activeAwayBat != null, "Away stronghold battle started");
            int awayCountBefore = activeAwayBat.units.Count(u => u.isPlayer && !u.isStructure);
            Require(reinfSim.SendBattleReinforcements(activeAwayBat.battleId, NodeId.MotherHive, BeeRole.Guard, 2) == null, "Away battle reinforcement dispatched");
            var flyReinfSq = reinfSim.State.squads.Find(s => s != initSq && s.targetNode == NodeId.AntOutpost && s.state == SquadState.MovingToTarget);
            Require(flyReinfSq != null && activeAwayBat.units.Count(u => u.isPlayer && !u.isStructure) == awayCountBefore,
                "Away reinforcement flies in real time and does NOT teleport into battle!");
            flyReinfSq.segmentProgress = 0.999f;
            reinfSim.Tick(0.05f);
            Require(activeAwayBat.units.Count(u => u.isPlayer && !u.isStructure) == awayCountBefore + 2 && flyReinfSq.state == SquadState.InCombat,
                "Flying reinforcement physically merges into active away battle upon arrival!");
        }

        static void VerifySceneAndCaptureLandscapeStates()
        {
            BeeKingBuilder.SetEditorGameViewToLandscape();
            var scene = EditorSceneManager.OpenScene(BeeKingBuilder.ScenePath, OpenSceneMode.Single);
            Require(scene.IsValid(), "BeeKingMain opens cleanly");

            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                    Require(m == null || !m.name.Contains("Default-Material"), "No Default-Material on " + r.name);

            foreach (var tmp in UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Require(tmp.font != null && tmp.font.name.Contains("BeeKing"), "Vietnamese TMP font assigned on " + tmp.name);

            var gc = UnityEngine.Object.FindFirstObjectByType<BeeKingGameController>();
            Require(gc != null && gc.Registry.beePrefabs.Length >= 8 && gc.Registry.beePrefabs[4] != null && gc.Registry.beePrefabs[5] != null && gc.Registry.beePrefabs[6] != null,
                "All bespoke 3D bee prefabs wired into BeeKingAssetRegistry");
            Require(gc.Hud.btnRestartStage != null, "Settings modal includes 'Chơi Lại Màn Hiện Tại' button (btnRestartStage)");
            Require(gc.Hud.btnStartEndless != null && gc.Hud.btnTitleLibrary != null && gc.Hud.btnTitleSettings != null && gc.Hud.btnTitleExit != null && gc.Hud.imgVictoryRankBadge != null && gc.Hud.finaleBannerObj != null && gc.Hud.btnMutTabMilitary != null && gc.Hud.btnMutTabDevelopment != null,
                "Title Menu (Campaign, Endless, 3D Library, Settings, Exit), RankCard, Finale & Mutation 2-Tabs wired cleanly");
            Require(gc.Hud.safeRoot != null && gc.Hud.safeRoot.GetComponent<SafeAreaFitter>() != null,
                "Mobile SafeAreaFitter attached to HUD safeRoot!");

            var data = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            var mother = data.colonies[0];
            mother.guards = 6; mother.venomSpitters = 6; mother.armorTanks = 3; mother.windAssassins = 3; mother.pollenMages = 2;
            mother.scouts = 3; mother.nectar = 48; mother.pollen = 32; mother.wax = 26;
            data.unlockedMutations.AddRange(new[] { MutationId.WaxArmor, MutationId.WindWings, MutationId.LargePollenBasket });

            gc.InitSimulation(data);
            gc.EnsureHivePipTexture();
            gc.HiveView.Initialize(gc.Registry, gc.HiveCamera);
            gc.ValleyView.Initialize(gc.Registry, gc.ValleyCamera);
            gc.ArenaView.Initialize(gc.Registry, gc.BattleCamera);
            gc.Turntable.Initialize(gc.Registry);
            gc.Hud.Bind(gc);
            gc.Hud.ShowTitleModal(false);

            string capDir = "Temp/UIReview";
            Directory.CreateDirectory(capDir);

            // 1. FULL-MAP SEAMLESS FOG-OF-WAR (NO glowing rings, NO floating arrow) + 1-USE SCOUT FLYING + DEPLETED WARNING!
            gc.Sim.DispatchScoutNearestFog(NodeId.MotherHive); // Reveals AntOutpost & vanishes!
            for (int i = 0; i < 80 && !gc.Sim.GetNode(NodeId.AntOutpost).discovered; i++) gc.Sim.Tick(0.5f);
            // Send 2nd 1-use Scout mid-flight toward next nearest fogged node (PumpkinTrellis) carving fog live!
            gc.Sim.DispatchScoutNearestFog(NodeId.MotherHive);
            gc.Sim.Tick(1.6f);
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.FocusOverview();
            gc.ValleyView.SelectNode(NodeId.PumpkinTrellis); // Fogged node showing 1-use Scout UI!
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "01_FullMap_CleanFog_OneUseScout.png"));

            // 2. Bespoke 3D Bee_VenomSpitter Close-Up (3/4 dramatic profile showing fused curved tail stinger + toxic abdomen!)
            gc.SetViewMode(ViewMode.Hive);
            gc.Hud.OpenLibraryModal(false, BeeRole.VenomSpitter);
            gc.Turntable.SetYaw(112f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "02_Bespoke3D_VenomSpitter_CloseUp.png"));

            // 3. Bespoke 3D Bee_ArmorTank Close-Up (3/4 hero angle showing forged gold-bronze pauldrons, rhino horn & carapace!)
            gc.Hud.OpenLibraryModal(false, BeeRole.ArmorTank);
            gc.Turntable.SetYaw(62f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "03_Bespoke3D_ArmorTank_CloseUp.png"));

            // 4. Bespoke 3D Bee_WindAssassin Close-Up (3/4 predator angle showing twin cyan scythe blades + swept falcon wings!)
            gc.Hud.OpenLibraryModal(false, BeeRole.WindAssassin);
            gc.Turntable.SetYaw(64f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "04_Bespoke3D_WindAssassin_CloseUp.png"));
            gc.Hud.libraryModal.SetActive(false);

            // 5. BattleArena: Pollen Bomb Lob + PollenCloud AoE + Bleed + Tank (1m) / Assassin (1.8m) Formation!
            gc.Sim.State.squads.Clear();
            gc.Sim.GetNode(NodeId.AntOutpost).discovered = true;
            gc.Sim.DispatchSquad(NodeId.MotherHive, NodeId.AntOutpost, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 2, false, SpecialistId.None, MutationId.None, false, false, "Đội Tinh Nhuệ", 3, 2, 2, 2);
            var sqElite = gc.Sim.State.squads.Last();
            var batArena = gc.Sim.LaunchStrongholdAssault(NodeId.AntOutpost, sqElite);
            for (int s = 0; s < 16; s++)
            {
                gc.Sim.Tick(0.22f);
                if (batArena.projectiles.Any(p => p.isPollenHeal) && batArena.vfxEvents.Any(v => v.kind == CombatVfxKind.PollenCloud)) break;
            }
            gc.ActiveBattleId = batArena.battleId;
            gc.SetViewMode(ViewMode.BattleArena);
            gc.ArenaView.SetZoomLevel(0.88f);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.BattleCamera, Path.Combine(capDir, "10_CombatRebalance_PollenBombCloud_Bleed_TankAssassin.png"));

            // 5b. REGRESSION CHECK: Back-to-back Away Battle (Battle #1 had PollenMage -> Battle #2 has ONLY Guards + VenomSpitter on SAME stage!)
            // Verifies VenomSpitter NEVER renders as Bee_PollenMage or fires PollenBombOrb due to stale actor/UID collision!
            var venomPf = gc.Registry.GetBeePrefab(BeeRole.VenomSpitter);
            var pollenPf = gc.Registry.GetBeePrefab(BeeRole.PollenMage);
            Require(venomPf != null && pollenPf != null && venomPf != pollenPf && venomPf.name.Contains("Bee_Venom") && pollenPf.name.Contains("Bee_Pollen"),
                $"VenomSpitter ({venomPf?.name}) and PollenMage ({pollenPf?.name}) prefabs MUST be distinct and correctly wired!");
            gc.ArenaView.SyncView(null, false);
            gc.Sim.ActiveBattles.Clear();
            gc.Sim.State.squads.Clear();
            gc.Sim.GetNode(NodeId.AntOutpost).strongholdActive = true;
            var sqVenomOnly = new SquadData { squadId = "sq_venom_only", homeColony = NodeId.MotherHive, targetNode = NodeId.AntOutpost, guards = 2, venomSpitters = 4, pollenMages = 0 };
            var batVenomOnly = gc.Sim.LaunchStrongholdAssault(NodeId.AntOutpost, sqVenomOnly);
            bool sawVenomProj = false;
            for (int s = 0; s < 24; s++)
            {
                gc.Sim.Tick(0.16f);
                if (batVenomOnly.projectiles.Any(p => p.fromPlayer && p.isVenom && !p.isPollenHeal)) { sawVenomProj = true; break; }
            }
            gc.ActiveBattleId = batVenomOnly.battleId;
            gc.SetViewMode(ViewMode.BattleArena);
            gc.ArenaView.SyncView(batVenomOnly, true);
            Require(sawVenomProj, "VenomSpitter-only away battle fired player venom projectiles!");
            Require(batVenomOnly.units.All(u => u.unitId.StartsWith(batVenomOnly.battleId + "_")),
                "All combat unitIds MUST be prefixed with battleId to prevent cross-battle actor collision!");
            Require(!batVenomOnly.units.Any(u => u.isPlayer && u.beeRole == BeeRole.PollenMage),
                "VenomSpitter-only away battle MUST contain 0 PollenMage units!");
            Require(!batVenomOnly.projectiles.Any(p => p.isPollenHeal),
                "VenomSpitter-only away battle MUST fire 0 PollenBomb (isPollenHeal) projectiles!");
            int activeVenomActors = 0, activePollenActors = 0, activePollenBombs = 0, activeVenomDrops = 0;
            for (int ci = 0; ci < gc.ArenaView.worldRoot.childCount; ci++)
            {
                var ch = gc.ArenaView.worldRoot.GetChild(ci);
                if (!ch.gameObject.activeInHierarchy) continue;
                if (ch.name.Contains("Bee_Venom")) activeVenomActors++;
                if (ch.name.Contains("Bee_Pollen")) activePollenActors++;
                if (ch.Find("PollenBombOrb") != null) activePollenBombs++;
                if (ch.Find("VenomDroplet") != null) activeVenomDrops++;
            }
            Require(activeVenomActors >= 4 && activePollenActors == 0 && activePollenBombs == 0 && activeVenomDrops >= 1,
                $"Back-to-back away battle MUST show 4 Bee_Venom actors + VenomDroplets and 0 Bee_Pollen / 0 PollenBombOrb! (venom={activeVenomActors}, pollen={activePollenActors}, bombs={activePollenBombs}, drops={activeVenomDrops})");
            gc.ArenaView.SetZoomLevel(0.84f);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.BattleCamera, Path.Combine(capDir, "10b_VenomSpitter_AwayBattle_NoPollenLeak.png"));

            // 6. Inside-Hive Combat: Camera pans DIRECTLY onto the live clash, ZERO scatter, Soldiers intercepting!
            gc.Sim.ActiveBattles.Clear();
            mother.queenLevel = 2; mother.wax = 30;
            gc.Sim.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var hiveBatCheck = gc.GetActiveHiveDefenseBattle();
            Require(hiveBatCheck != null && gc.HiveView.ActiveTier == 1, "Inside-Hive raid runs on single-tier Hive cleanly");
            for (int s = 0; s < 12; s++) gc.Sim.Tick(0.22f);
            gc.SetViewMode(ViewMode.Hive);
            gc.HiveView.FocusOnHiveBattle(hiveBatCheck);
            Require(Vector2.Distance(gc.HiveView.PanOffset, hiveBatCheck.GetCombatFocusPos()) < 1.2f, "Hive camera pans directly onto live combat clash!");
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "11_InsideHive_NoScatter_SoldierIntercept.png"));

            // 7. Clean 360° World Map (ZERO static clutter lines — ONLY live marching flight line!) + Huge Sandbox!
            var sandData = BeeKingSimulation.CreateNewKingdom(GameMode.SandboxFounder);
            foreach (var n in sandData.nodes) n.discovered = true;
            gc.InitSimulation(sandData);
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.SyncView(gc.Sim, true, true, false);
            int staticEdges = 0;
            for (int ci = 0; ci < gc.ValleyView.worldRoot.childCount; ci++)
                if (gc.ValleyView.worldRoot.GetChild(ci).name.StartsWith("Edge_")) staticEdges++;
            Require(staticEdges == 0, $"Static connecting lines removed cleanly (found {staticEdges})");
            gc.Sim.DispatchSquad(NodeId.MotherHive, NodeId.Wildflower, SquadTask.Forage, ResourceType.Nectar, 2, 0, 0, false, SpecialistId.None, MutationId.None);
            gc.Sim.Tick(1.2f);
            gc.ValleyView.FocusOverview();
            gc.ValleyView.SelectNode(NodeId.ElderHornetCitadel);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "13_CleanMap_NoStaticLines_LiveFlightOnly.png"));

            // 8. Chapter 1 Final Boss Mission -> Defeat AntQueenBoss at AntOutpost -> Victory Summary & Sequential Unlock Modal!
            var ch1SummaryData = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            gc.InitSimulation(ch1SummaryData);
            gc.Campaign.StartChapter(1);
            gc.Hud.dialogueModal.SetActive(false);
            gc.Sim.GetNode(NodeId.AntOutpost).strongholdActive = false;
            gc.Sim.GetNode(NodeId.CrossroadsHollow).strongholdActive = false;
            gc.Sim.GetNode(NodeId.LonganGrove).strongholdActive = false;
            gc.Campaign.Tick(0.2f); // Triggers Stage 2: AntQueenBoss Final Mission at AntOutpost!
            gc.Hud.dialogueModal.SetActive(false);
            gc.Sim.GetNode(NodeId.AntOutpost).strongholdActive = false;
            gc.Sim.GetNode(NodeId.AntOutpost).miniBossPresent = false;
            gc.Campaign.Tick(0.2f); // Defeating AntQueenBoss completes Ch1!
            gc.SetViewMode(ViewMode.Hive);
            gc.Hud.ShowChapterSummary(1, gc.Sim.State);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "14_Chapter1Summary_SequentialUnlock_AntQueen.png"));
            gc.Sim.State.chapterClearSummaryPending = false;
            gc.Hud.victoryModal.SetActive(false);

            // 9. Settings Modal with "Chơi Lại Màn Hiện Tại" button!
            gc.Hud.settingsModal.SetActive(true);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "15_SettingsModal_RestartStageButton.png"));
            gc.Hud.settingsModal.SetActive(false);

            // 10. Stolen Larvae Defeat Modal (ZERO loot + loss breakdown!)
            var stealSample = new SwarmBattle
            {
                battleId = "preview_steal",
                kind = BattleKind.InsideHiveDefense,
                mapNode = NodeId.MotherHive,
                homeColony = NodeId.MotherHive,
                isFinished = true,
                playerWon = false,
                larvaeStolenDefeat = true,
                larvaeLostEscaped = 2,
                totalFallen = 3,
                totalWoundedSurvivors = 1,
                rewardNectar = 0,
                rewardPollen = 0,
                rewardWax = 0
            };
            stealSample.fallenByRole[BeeRole.Guard] = 1;
            stealSample.fallenByRole[BeeRole.Worker] = 2;
            gc.Hud.ShowBattleResultModal(stealSample);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "16_StolenLarvae_DefeatSummary_NoLoot.png"));
            gc.Hud.battleResultModal.SetActive(false);

            // 11. Brand-New Bespoke 3D Enemy Models Close-Up (RivalForestBee + MantisSoldier + OrchidMantisBoss!)
            gc.SetViewMode(ViewMode.Hive);
            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.RivalColony);
            gc.Turntable.SetYaw(58f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "18_Bespoke3D_RivalForestBee_CloseUp.png"));

            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.MantisSoldier);
            gc.Turntable.SetYaw(56f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "19_Bespoke3D_MantisSoldier_CloseUp.png"));

            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.OrchidMantisMiniBoss);
            gc.Turntable.SetYaw(54f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "20_Bespoke3D_OrchidMantisBoss_CloseUp.png"));

            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.DragonflyMiniBoss);
            gc.Turntable.SetYaw(54f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "21_Bespoke3D_DragonflyBoss_CloseUp.png"));
            gc.Hud.libraryModal.SetActive(false);

            // 12. Arena visual check: OrchidMantisMiniBoss + MantisSoldier standing cleanly ON TOP of ground + Dragonfly facing head-first!
            var sandArena = BeeKingSimulation.CreateNewKingdom(GameMode.SandboxFounder);
            sandArena.colonies[0].guards = 4; sandArena.colonies[0].armorTanks = 2;
            gc.InitSimulation(sandArena);
            var sqTest = new SquadData { squadId = "sq_vis", homeColony = NodeId.MotherHive, targetNode = NodeId.MantisSanctum, guards = 4, armorTanks = 2 };
            var batVis = gc.Sim.LaunchStrongholdAssault(NodeId.MantisSanctum, sqTest);
            // Add a DragonflyMiniBoss hovering cleanly in front so we verify BOTH Mantis ground feet & Dragonfly +Z facing in 1 frame!
            batVis.units.Add(new CombatUnitState
            {
                unitId = batVis.NextUid("df_vis"), isPlayer = false, enemyType = ThreatType.DragonflyMiniBoss,
                labelVi = "Boss: Chuồn Chuồn Bão Ngọc", pos = new Vector2(1.4f, 1.5f), facing = Vector2.left,
                hp = 225, maxHp = 225, attack = 11, speed = 3.1f, attackRange = 3.2f, attackInterval = 1.8f, slotIndex = 99
            });
            gc.ActiveBattleId = batVis.battleId;
            gc.SetViewMode(ViewMode.BattleArena);
            gc.ArenaView.SetZoomLevel(0.85f);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.BattleCamera, Path.Combine(capDir, "22_Arena_MantisOnGround_DragonflyFacing.png"));

            // 13. Lush Valley Map Overhaul (River, Mountains, Upright Trees, Ferns, Grass & Blooming Flowers!)
            var lushMapData = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            foreach (var n in lushMapData.nodes) n.discovered = true;
            gc.InitSimulation(lushMapData);
            gc.Campaign.StartChapter(1);
            gc.Hud.dialogueModal.SetActive(false);
            gc.Sim.DispatchSquad(NodeId.MotherHive, NodeId.LonganGrove, SquadTask.Forage, ResourceType.Nectar, 2, 0, 1, false, SpecialistId.None, MutationId.None);
            gc.Sim.Tick(1.4f);
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.FocusOverview();
            gc.ValleyView.SelectNode(NodeId.AntOutpost);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "23_LushValleyMap_River_Mountains_UprightTrees.png"));

            // 14. Redesigned Settings Modal — Verify Checkmark strictly inside Checkbox (ZERO overflow!)
            gc.SetViewMode(ViewMode.Hive);
            gc.Settings.muted = false;
            gc.Settings.vibrationEnabled = true;
            gc.Settings.highContrastTrails = true;
            gc.Settings.cameraShake = true;
            gc.Hud.OpenSettingsModal();
            Canvas.ForceUpdateCanvases();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(gc.Hud.safeRoot);
            foreach (var tog in gc.Hud.settingsModal.GetComponentsInChildren<UnityEngine.UI.Toggle>(true))
            {
                var boxRt = tog.targetGraphic.rectTransform;
                var chkRt = tog.graphic.rectTransform;
                Require(chkRt.offsetMin == Vector2.zero && chkRt.offsetMax == Vector2.zero && chkRt.rect.width <= boxRt.rect.width && chkRt.rect.height <= boxRt.rect.height,
                    $"Toggle {tog.name} checkmark MUST fit inside CheckBg ({chkRt.rect.size} vs {boxRt.rect.size})");
            }
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "25_SettingsModal_CrispCheckboxes_Sliders.png"));
            gc.Hud.settingsModal.SetActive(false);

            // 15. Redesigned Mutation Modal — Verify 3D Turntable strictly inside frame + sleek buttons!
            gc.Sim.State.adaptationMarks = 4;
            gc.Hud.OpenMutationModal();
            Canvas.ForceUpdateCanvases();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(gc.Hud.safeRoot);
            var ttRawRt = gc.Hud.imgTurntable.rectTransform;
            var ttParentRt = ttRawRt.parent as RectTransform;
            Require(ttRawRt.rect.width <= ttParentRt.rect.width + 1f && ttRawRt.rect.height <= ttParentRt.rect.height + 1f,
                $"Mutation TurntableRaw MUST NOT overflow its parent card ({ttRawRt.rect.size} vs {ttParentRt.rect.size})");
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "26_MutationModal_Framed3D_CompactButtons.png"));
            gc.Hud.mutationModal.SetActive(false);

            // 16. New Bespoke 3D Bosses in Library (SpiderQueenBoss, StagBeetleMiniBoss, HornetBoss)
            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.SpiderQueenBoss);
            gc.Turntable.SetYaw(48f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "27_Library3D_SpiderQueenBoss_CloseUp.png"));

            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.StagBeetleMiniBoss);
            gc.Turntable.SetYaw(52f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "28_Library3D_StagBeetleBoss_CloseUp.png"));

            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.HornetBoss);
            gc.Turntable.SetYaw(54f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "29_Library3D_HornetBoss_CloseUp.png"));
            gc.Hud.libraryModal.SetActive(false);

            // 17. Overhauled Battle Arena: Sculpted Stronghold Core + Bespoke Enemies + Multi-Layer VFX + Forest Stream & Mountains!
            var siegeShow = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            siegeShow.colonies[0].guards = 4; siegeShow.colonies[0].armorTanks = 3; siegeShow.colonies[0].venomSpitters = 4; siegeShow.colonies[0].windAssassins = 3; siegeShow.colonies[0].pollenMages = 2;
            siegeShow.unlockedMutations.AddRange(new[] { MutationId.WaxArmor, MutationId.WindWings, MutationId.LargePollenBasket });
            siegeShow.nodes.Find(n => n.id == NodeId.CrossroadsHollow).miniBossPresent = true;
            siegeShow.nodes.Find(n => n.id == NodeId.CrossroadsHollow).miniBossType = ThreatType.SpiderQueenBoss;
            gc.InitSimulation(siegeShow);
            var sqSiege = new SquadData { squadId = "sq_siege_vfx", homeColony = NodeId.MotherHive, targetNode = NodeId.CrossroadsHollow, guards = 4, armorTanks = 3, venomSpitters = 4, windAssassins = 3, pollenMages = 2 };
            var batSiege = gc.Sim.LaunchStrongholdAssault(NodeId.CrossroadsHollow, sqSiege);
            for (int s = 0; s < 14; s++) gc.Sim.Tick(0.22f);
            gc.Sim.Combat.TriggerBattleShield(batSiege.battleId);
            gc.Sim.Tick(0.15f);
            gc.ActiveBattleId = batSiege.battleId;
            gc.SetViewMode(ViewMode.BattleArena);
            gc.ArenaView.SetZoomLevel(0.95f);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.BattleCamera, Path.Combine(capDir, "24_BattleArena_StrongholdCore_NewEnemies_VFX.png"));

            // 18. Inside-Hive Royal Crown Core + Bespoke Ant Raiders!
            gc.Sim.ActiveBattles.Clear();
            gc.Sim.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
            var hbRoyal = gc.GetActiveHiveDefenseBattle();
            for (int s = 0; s < 8; s++) gc.Sim.Tick(0.20f);
            gc.SetViewMode(ViewMode.Hive);
            gc.HiveView.FocusOnHiveBattle(hbRoyal);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "30_InsideHive_RoyalCrownCore_BespokeAnts.png"));

            // 19. Title Screen & Larva Choice Modal End-to-End UI Cohesion Check!
            gc.Sim.ActiveBattles.Clear();
            gc.ActiveColony.pendingLarvae = 3;
            gc.Hud.OpenLarvaChoiceModal();
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "32_LarvaModal_CrispCheckbox_Cards.png"));
            gc.Hud.larvaChoiceModal.SetActive(false);

            gc.Hud.ShowTitleModal(true);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "31_TitleScreen_CohesiveUI.png"));
            gc.Hud.ShowTitleModal(false);

            // 20. Classic Ant Queen Boss Close-Up + Night Maps (Chapter 2 & Chapter 5) + Night Spider Battle!
            Require(gc.Registry.enemyPrefabs[0] != null && gc.Registry.enemyPrefabs[0].name == "Ant_Raider" &&
                    gc.Registry.enemyPrefabs[1] != null && gc.Registry.enemyPrefabs[1].name == "Spider_Ambusher",
                "Classic Ant_Raider and Spider_Ambusher prefabs restored to Registry!");

            gc.SetViewMode(ViewMode.Hive);
            gc.Hud.OpenLibraryModal(true, BeeRole.Guard, ThreatType.AntQueenBoss);
            gc.Turntable.SetYaw(54f);
            CaptureFrame(gc.HiveCamera, Path.Combine(capDir, "37_Library3D_AntQueenBoss_CloseUp.png"));
            gc.Hud.libraryModal.SetActive(false);

            // Chapter 2 Night Map ("Đêm Rừng Tơ Nhện") with Moonlight, Lanterns & Glowing Fireflies!
            var nightCh2Data = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            nightCh2Data.highestUnlockedChapter = 6;
            gc.InitSimulation(nightCh2Data);
            gc.Campaign.JumpToChapterForTestOrSelect(2);
            gc.Hud.dialogueModal.SetActive(false);
            foreach (var n in gc.Sim.State.nodes) n.discovered = true;
            gc.Sim.MotherColony.guards = 5; gc.Sim.MotherColony.venomSpitters = 4; gc.Sim.MotherColony.armorTanks = 2;
            gc.Sim.State.unlockedMutations.Add(MutationId.WaxArmor);
            gc.Sim.DispatchSquad(NodeId.MotherHive, NodeId.PumpkinTrellis, SquadTask.Forage, ResourceType.Pollen, 2, 0, 1, false, SpecialistId.None, MutationId.None);
            gc.Sim.Tick(1.4f);
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.FocusOverview();
            gc.ValleyView.SelectNode(NodeId.CrossroadsHollow);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "34_NightMap_Chapter2_Moonlight_Fireflies.png"));

            // Chapter 2 Night Battle Arena with Classic Spider_Ambusher & Cloned SpiderQueenBoss!
            gc.Sim.GetNode(NodeId.CrossroadsHollow).miniBossPresent = true;
            gc.Sim.GetNode(NodeId.CrossroadsHollow).miniBossType = ThreatType.SpiderQueenBoss;
            var sqNight = new SquadData { squadId = "sq_night_c2", homeColony = NodeId.MotherHive, targetNode = NodeId.CrossroadsHollow, guards = 5, venomSpitters = 4, armorTanks = 2 };
            var batNight = gc.Sim.LaunchStrongholdAssault(NodeId.CrossroadsHollow, sqNight);
            for (int s = 0; s < 12; s++) gc.Sim.Tick(0.22f);
            gc.ActiveBattleId = batNight.battleId;
            gc.SetViewMode(ViewMode.BattleArena);
            gc.ArenaView.SetZoomLevel(0.92f);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.BattleCamera, Path.Combine(capDir, "35_NightArena_ClassicSpider_SmoothAnim.png"));

            // Chapter 5 Night Map ("Đêm Pháo Đài Giáp Sắt & Gió Bão")!
            var nightCh5Data = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            nightCh5Data.highestUnlockedChapter = 6;
            gc.InitSimulation(nightCh5Data);
            gc.Campaign.JumpToChapterForTestOrSelect(5);
            gc.Hud.dialogueModal.SetActive(false);
            foreach (var n in gc.Sim.State.nodes) n.discovered = true;
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.FocusOverview();
            gc.ValleyView.SelectNode(NodeId.BeetleFortress);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "36_NightMap_Chapter5_StormFortress.png"));

            // Chapter 3 Enemy-Held Hollow with Red Stronghold Ring + Green Settle Outer Ring!
            var hollowVisData = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            hollowVisData.highestUnlockedChapter = 6;
            gc.InitSimulation(hollowVisData);
            gc.Campaign.JumpToChapterForTestOrSelect(3);
            gc.Hud.ClearDialogueSilent();
            gc.Sim.GetNode(NodeId.DitchHollow).discovered = true;
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.FocusNode(NodeId.DitchHollow);
            gc.ValleyView.SelectNode(NodeId.DitchHollow);
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "37_Hollow_RedStronghold_Plus_GreenSettleRing.png"));

            // Chapter 6 Night Map (Fogged, Scout-revealed gradually) -> Dawn Sunrise Ancient Tree Purification Finale!
            var ch6VisData = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            ch6VisData.highestUnlockedChapter = 6;
            gc.InitSimulation(ch6VisData);
            gc.Campaign.JumpToChapterForTestOrSelect(6);
            gc.Hud.ClearDialogueSilent();
            gc.SetViewMode(ViewMode.WorldMap);
            gc.ValleyView.FocusOverview();
            gc.Hud.RebuildContextSheet();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "38_Chapter6_NightFog_BeforePurify.png"));

            gc.StartChapter6AncientTreeFinale();
            gc.ValleyView.SyncView(gc.Sim, true, true, false);
            for (int f = 0; f < 16; f++) gc.ValleyView.SyncView(gc.Sim, true, true, false);
            gc.ValleyView.SetAncientTreeSunriseForCapture(1f);
            gc.SyncWorldLightingTheme();
            gc.ValleyView.FocusOverview();
            gc.Hud.RefreshTopAndOverlays();
            CaptureFrame(gc.ValleyCamera, Path.Combine(capDir, "39_Chapter6_DawnSunrise_AncientTreeFinale.png"));
            gc.FinishAncientTreeFinale();

            EditorSceneManager.OpenScene(BeeKingBuilder.ScenePath, OpenSceneMode.Single);
            Debug.Log("Captured Landscape 1920x1080 verification frames to " + capDir);
        }

        static void CaptureFrame(Camera worldCam, string outPath, bool renderDualPip = false)
        {
            const int OutW = 1920, OutH = 1080;
            Vector2 gv = Handles.GetMainGameViewSize();
            bool gvLandscape = gv.x > gv.y && gv.x >= 960f;
            int renderW = gvLandscape ? Mathf.Clamp(Mathf.RoundToInt(gv.x), 960, 2560) : OutW;
            int renderH = gvLandscape ? Mathf.Clamp(Mathf.RoundToInt(gv.y), 540, 1440) : OutH;

            var rt = RenderTexture.GetTemporary(renderW, renderH, 24, RenderTextureFormat.ARGB32);
            RenderTexture scaledRt = null;
            var prevWorldRt = worldCam.targetTexture;
            var prevWorldEn = worldCam.enabled;
            var prevActive = RenderTexture.active;

            var gc = UnityEngine.Object.FindFirstObjectByType<BeeKingGameController>();
            Action<ScriptableRenderContext, Camera> drawOverlay = (ctx, rendered) =>
            {
                if (rendered != worldCam) return;
                var cmd = new CommandBuffer { name = "BeeKingLandscapeCapture" };
                cmd.SetRenderTarget(rt);
                ctx.ExecuteCommandBuffer(cmd);
                cmd.Release();
                ctx.DrawUIOverlay(worldCam);
                ctx.Submit();
            };

            RenderPipelineManager.endCameraRendering += drawOverlay;
            try
            {
                if (renderDualPip)
                {
                    var hiveBat = gc.GetActiveHiveDefenseBattle();
                    gc.HiveView.SyncView(gc.Sim, true, true);
                    gc.HiveView.RenderPiPFeed(gc.EnsureHivePipTexture(), hiveBat != null ? hiveBat.targetChamberPos : Vector2.zero);
                }

                worldCam.enabled = true;
                worldCam.targetTexture = rt;
                gc.SyncWorldLightingTheme();
                if (worldCam == gc.HiveCamera) gc.HiveView.SyncView(gc.Sim, true, true);
                else if (worldCam == gc.ValleyCamera) gc.ValleyView.SyncView(gc.Sim, true, true, false);
                else if (worldCam == gc.BattleCamera && gc.ArenaView) gc.ArenaView.SyncView(gc.GetActiveAwayBattle() ?? gc.GetCurrentActiveBattle(), true);

                gc.Hud.RefreshTopAndOverlays();
                Canvas.ForceUpdateCanvases();
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(gc.Hud.safeRoot);
                Canvas.ForceUpdateCanvases();
                worldCam.Render();

                var readRt = rt;
                if (renderW != OutW || renderH != OutH)
                {
                    scaledRt = RenderTexture.GetTemporary(OutW, OutH, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(rt, scaledRt);
                    readRt = scaledRt;
                }
                RenderTexture.active = readRt;
                var tex = new Texture2D(OutW, OutH, TextureFormat.RGB24, false);
                try { tex.ReadPixels(new Rect(0, 0, OutW, OutH), 0, 0); tex.Apply(); File.WriteAllBytes(outPath, tex.EncodeToPNG()); }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= drawOverlay;
                RenderTexture.active = prevActive;
                worldCam.targetTexture = prevWorldRt;
                worldCam.enabled = prevWorldEn;
                RenderTexture.ReleaseTemporary(rt);
                if (scaledRt != null) RenderTexture.ReleaseTemporary(scaledRt);
            }
        }
    }
}
