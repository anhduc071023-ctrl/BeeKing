using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BeeKing.Data;

namespace BeeKing.Simulation
{
    public enum DialogueMood { Regal = 0, Alert = 1, Victory = 2 }

    public class DialogueLine
    {
        public string speaker;
        public string subtitle;
        public string text;
        public DialogueMood mood = DialogueMood.Regal;
        public NodeId focusNode;
        public bool inHive;
    }

    public struct QuestNavigationTarget
    {
        public string questId;
        public string titleVi;
        public string guideHintVi;
        public string rewardLabelVi;
        public bool inHiveView;
        public bool preferBattleView;
        public bool openMutationModal;
        public int targetTier;
        public int targetCell;
        public NodeId targetNode;
        public bool canClaim;
        public float progress01;
        public int currentVal;
        public int goalVal;
        public string highlightKey;
    }

    public sealed class CampaignDirector
    {
        readonly BeeKingSimulation sim;
        public event Action<DialogueLine> OnDialogue;
        public event Action<List<DialogueLine>> OnDialogueSequence;
        public event Action<int> OnChapterCompleted;
        public event Action OnEndlessTurn1Blessing;
        public event Action<string> OnAudioEvent;

        public const string QueenSpeakerName = "Nữ Hoàng Mật Vàng";

        public string CurrentObjectiveTitle { get; private set; } = "";
        public string CurrentObjectiveDetail { get; private set; } = "";
        public float ObjectiveProgress01 { get; private set; }

        public CampaignDirector(BeeKingSimulation sim)
        {
            this.sim = sim;
            sim.RefreshFogOfWar();
            RefreshObjectiveText();
        }

        public static int StartingMarksForChapter(int chapter)
        {
            int ch = Mathf.Clamp(chapter, 1, 6);
            if (ch <= 1) return 0;
            if (ch == 2) return 4;
            if (ch >= 5) return 2;
            return 1;
        }

        static bool HasUnlockedAnyNewSpecies(KingdomSaveData st)
        {
            if (st?.unlockedMutations == null) return false;
            return st.unlockedMutations.Contains(MutationId.WaxArmor)
                || st.unlockedMutations.Contains(MutationId.WindWings)
                || st.unlockedMutations.Contains(MutationId.LargePollenBasket);
        }

        static int FindFirstEmptyCellInColony(ColonyData col)
        {
            if (col == null) return 8;
            int open = col.GetCellCountForTier(1);
            for (int i = 0; i < open; i++)
                if (col.cells[i] != null && col.cells[i].room == RoomType.Empty)
                    return i;
            return 8;
        }

        public NodeId EnsureTutorialMiniBossPresent()
        {
            var st = sim.State;
            var existing = st.nodes.FirstOrDefault(n => n.miniBossPresent && n.isRoamingMiniBoss);
            if (existing != null)
            {
                existing.discovered = true;
                return existing.id;
            }
            NodeId[] prefSpots = { NodeId.PumpkinTrellis, NodeId.Wildflower, NodeId.DitchHollow, NodeId.PomeloOrchard };
            var spot = prefSpots.Select(sim.GetNode).FirstOrDefault(n => n != null && !n.strongholdActive && !n.isOwned);
            if (spot != null)
            {
                spot.miniBossPresent = true;
                spot.isRoamingMiniBoss = true;
                spot.discovered = true;
                spot.miniBossType = ThreatType.OrchidMantisMiniBoss;
                return spot.id;
            }
            return NodeId.PumpkinTrellis;
        }

        public bool IsStoryGuidanceActive()
        {
            if (sim?.State == null || sim.State.mode != GameMode.Campaign) return false;
            var q = GetCurrentQuestTarget();
            return !string.IsNullOrEmpty(q.questId) && !q.questId.StartsWith("FREE_");
        }

        // Only pause enemy hive raids during the first 3 basic opening steps of Chapter 1 (before recruiting soldiers);
        // from Q4+ and throughout Chapters 2-6, enemies actively march in to steal larvae & assault the Hive Core!
        public bool ShouldPauseEnemyRaids()
        {
            if (sim?.State == null || sim.State.mode != GameMode.Campaign || sim.State.chapter != 1) return false;
            var q = GetCurrentQuestTarget();
            return q.questId == "Q1_GATHER_NECTAR" || q.questId == "Q2_BUILD_ROOMS" || q.questId == "Q3_RECRUIT_CASTE";
        }

        public QuestNavigationTarget GetCurrentQuestTarget()
        {
            var st = sim.State;
            var mother = sim.MotherColony;
            if (st.skippedQuestIds == null) st.skippedQuestIds = new List<string>();
            if (st.claimedQuestIds == null) st.claimedQuestIds = new List<string>();

            // CHAPTER 1 STORYLINE: 10 MERGED ONBOARDING QUESTS (Old Ch1 1–8 basics + Mutation Institute + Old Ch2 Military Institute & Tech Upgrade!)
            if (st.mode == GameMode.Campaign && st.chapter == 1)
            {
                int nectarProg = Mathf.Max(st.totalNectarDelivered, st.c1NectarDelivered);
                int roomsBuiltProg = (st.totalRoomsBuilt >= 1 || mother.CountReadyRooms(RoomType.BeeQuarters) > 4 || mother.CountReadyRooms(RoomType.HealingChamber) > 0) ? 1 : 0;
                bool unlockedSpecies = HasUnlockedAnyNewSpecies(st);
                bool hasInstitute = st.colonies.Any(c => c.isOwned && c.CountReadyRooms(RoomType.MutationInstitute) > 0) || unlockedSpecies;
                bool gotMiniBossOrMark = st.telemetry.miniBossesDefeated >= 1 || st.adaptationMarks >= 1 || unlockedSpecies;
                bool hasMilitary = st.colonies.Any(c => c.isOwned && c.CountReadyRooms(RoomType.GuardStation) > 0);
                int milCell = mother.TryFindRoomLocation(RoomType.GuardStation, out int milTier, out int foundMilCell) ? foundMilCell : FindFirstEmptyCellInColony(mother);
                bool upgradedAnyTech = st.colonies.Any(c => c.isOwned && (c.attackTechLevel > 0 || c.armorTechLevel > 0 || c.hasteTechLevel > 0 || c.combatSupportTechLevel > 0));
                var activeRoamMb = st.nodes.FirstOrDefault(n => n.miniBossPresent && n.isRoamingMiniBoss);
                NodeId mbTargetNode = activeRoamMb != null ? activeRoamMb.id : NodeId.PumpkinTrellis;
                int emptyCellIdx = FindFirstEmptyCellInColony(mother);
                int quartersCell = mother.TryFindRoomLocation(RoomType.BeeQuarters, out _, out int foundQCell) ? foundQCell : 4;
                bool scoutedAnyFog = st.telemetry.scoutsCompleted >= 1
                    || st.nodes.Any(n => n.discovered && n.id != NodeId.MotherHive && n.id != NodeId.Wildflower);
                bool reassignedQuarters = st.telemetry.quartersReassigned >= 1;
                bool boostedHatch = st.telemetry.royalJellyUsed >= 1 || mother.royalJellyLeft > 0f;

                var q8Unlock = BuildQuest("Q8_UNLOCK_SPECIES", "Hướng Dẫn 8/13 · Đột Biến Mở Ong Mới",
                    "Mở bảng [Đột Biến] -> mục Quân Sự -> dùng 1 Dấu mở khóa loài Ong Chiến Đấu mới.",
                    "+8M +5P +4S", true, false, 1, 0, NodeId.MotherHive,
                    unlockedSpecies ? 1 : 0, 1, "UNLOCK_MUTATION");
                q8Unlock.openMutationModal = true;

                var tutorial13 = new[]
                {
                    BuildQuest("Q1_GATHER_NECTAR", "Hướng Dẫn 1/13 · Gom 8 Mật Hoa",
                        "Mở [Bản Đồ] -> chọn 'Bãi Hoa Tinh Khiết' -> cử Ong Thợ thu 8 Mật về kho.",
                        "+4M +2P +4S", false, false, 1, 1, NodeId.Wildflower,
                        Mathf.Min(8, nectarProg), 8, "FORAGE_NECTAR"),

                    BuildQuest("Q2_BUILD_ROOMS", "Hướng Dẫn 2/13 · Xây Buồng Tổ Mới",
                        "Trong [Tổ Ong], chạm ô sáp trống để xây thêm 'Ô Ở Đàn Ong' hoặc 'Buồng Trị Thương'.",
                        "+4M +4P +3S", true, false, 1, emptyCellIdx, NodeId.MotherHive,
                        roomsBuiltProg, 1, "BUILD_ROOM_BASIC"),

                    BuildQuest("Q3_RECRUIT_CASTE", "Hướng Dẫn 3/13 · Tuyển 2 Quân Mới",
                        "Mở bảng [Ấu Trùng] ở thanh trên để tuyển thêm Vệ Binh hoặc Ong Nhổ Độc.",
                        "+5M +3P +2S", true, false, 1, 3, NodeId.MotherHive,
                        Mathf.Min(2, st.telemetry.larvaeRecruited), 2, "BTN_LARVAE"),

                    BuildQuest("Q4_SCOUT_FOG", "Hướng Dẫn 4/13 · Soi Sương Mù Bản Đồ",
                        "Bấm [Cử Trinh Sát Mở Sương] hoặc chọn 1 vùng sương mù bất kỳ trên Bản Đồ để soi sáng khu vực mới.",
                        "+6M +4P +3S", false, false, 1, 0, NodeId.AntOutpost,
                        scoutedAnyFog ? 1 : 0, 1, "SCOUT_FOG"),

                    BuildQuest("Q5_AUTO_FORAGE", "Hướng Dẫn 5/13 · Cài Tự Thu Trong Kho",
                        "Chạm [Kho Lương] (ô #1 trong tổ) -> cài số Ong Thợ kiếm Mật/Phấn và bật Tự Động Thu Hoạch.",
                        "+6M +5P +4S", true, false, 1, 1, NodeId.MotherHive,
                        mother.autoForageEnabled ? 1 : 0, 1, "BTN_AUTO_FORAGE"),

                    BuildQuest("Q6_KILL_MINIBOSS", "Hướng Dẫn 6/13 · Hạ Boss Phụ Lấy Dấu",
                        "Mở [Bản Đồ] -> chạm Boss Phụ tuần tra -> xuất quân tiêu diệt để lấy 1 Dấu Thích Nghi.",
                        "+6M +5P +4S", false, false, 1, 0, mbTargetNode,
                        gotMiniBossOrMark ? 1 : 0, 1, "ATTACK_MINIBOSS"),

                    BuildQuest("Q7_BUILD_INSTITUTE", "Hướng Dẫn 7/13 · Xây Viện Chuyển Dạng",
                        "Chạm ô sáp trống trong tổ -> xây [Viện Chuyển Dạng] để làm chủ gen đột biến.",
                        "+5M +4P +3S", true, false, 1, emptyCellIdx, NodeId.MotherHive,
                        hasInstitute ? 1 : 0, 1, "BUILD_INSTITUTE"),

                    q8Unlock,

                    BuildQuest("Q9_BUILD_MILITARY", "Hướng Dẫn 9/13 · Xây Viện Quân Sự",
                        "Chạm ô sáp trống -> xây [Viện Quân Sự] để mở khóa nâng cấp chất lượng toàn quân.",
                        "+6M +5P +4S +1D", true, false, 1, emptyCellIdx, NodeId.MotherHive,
                        hasMilitary ? 1 : 0, 1, "BUILD_MILITARY"),

                    BuildQuest("Q10_UPGRADE_MILITARY", "Hướng Dẫn 10/13 · Nâng Cấp Quân Đội",
                        "Chạm [Viện Quân Sự] -> nâng cấp nhánh công nghệ đầu tiên (Kim Độc / Giáp / Phản Xạ / Bụi Phấn).",
                        "+6M +5P +4S", true, false, hasMilitary ? milTier : 1, milCell, NodeId.MotherHive,
                        upgradedAnyTech ? 1 : 0, 1, "UPGRADE_MILITARY"),

                    BuildQuest("Q11_UPGRADE_QUEEN", "Hướng Dẫn 11/13 · Nâng Cấp Tổ (Buồng Chúa)",
                        "Chạm [Buồng Chúa] (ô #0 giữa tổ) -> bấm 'Nâng Buồng Chúa C2' để tăng độ bền Lõi Tổ & sức chứa đàn!",
                        "+10M +6P +5S", true, false, 1, 0, NodeId.MotherHive,
                        mother.queenLevel >= 2 ? 1 : 0, 1, "UPGRADE_QUEEN"),

                    BuildQuest("Q12_REASSIGN_QUARTERS", "Hướng Dẫn 12/13 · Đổi Chỗ Ở Đàn Ong",
                        "Chạm [Ô Ở Đàn Ong] -> chọn 'Đổi sang' loài ong mới (hoặc bấm 'Di Chuyển / Đổi Chỗ Buồng' để sắp xếp lại ô tổ)!",
                        "+8M +6P +4S", true, false, 1, quartersCell, NodeId.MotherHive,
                        reassignedQuarters ? 1 : 0, 1, "REASSIGN_QUARTERS"),

                    BuildQuest("Q13_BOOST_HATCH", "Hướng Dẫn 13/13 · Tăng Tốc Ấp Ấu Trùng",
                        "Chạm [Buồng Chúa] (ô #0 giữa tổ) -> bấm 'Bật Sữa Chúa 2× Tốc Ấp' (10M+6P) để đẻ & ấp ấu trùng nhanh gấp đôi!",
                        "+8M +6P +5S", true, false, 1, 0, NodeId.MotherHive,
                        boostedHatch ? 1 : 0, 1, "BOOST_HATCH")
                };

                foreach (var q in tutorial13)
                    if (!st.claimedQuestIds.Contains(q.questId) && q.canClaim) return q;
                foreach (var q in tutorial13)
                {
                    if (!st.claimedQuestIds.Contains(q.questId) && !st.skippedQuestIds.Contains(q.questId))
                    {
                        if (q.questId == "Q6_KILL_MINIBOSS" && !gotMiniBossOrMark && activeRoamMb == null)
                        {
                            var spawnedNode = EnsureTutorialMiniBossPresent();
                            var updated = q;
                            updated.targetNode = spawnedNode;
                            return updated;
                        }
                        return q;
                    }
                }
            }

            // CHAPTER 2 ONBOARDING (5 Detailed Step-by-Step Quests): Build Young Queen Chamber -> Hatch Young Queen -> Clear Occupied Hollow -> Send Settlement Expedition -> Manage & Share from Sub-Colony!
            if (st.mode == GameMode.Campaign && st.chapter == 2 && mother != null)
            {
                int emptyCellIdx = FindFirstEmptyCellInColony(mother);
                bool hasYqRoom = mother.TryFindRoomLocation(RoomType.YoungQueenChamber, out _, out int yqCell);
                if (!hasYqRoom) yqCell = emptyCellIdx;
                var firstSubCol = st.colonies.FirstOrDefault(c => c.isOwned && !c.isMotherHive);
                bool hasSubColony = firstSubCol != null;
                bool hasSettleInFlight = st.squads.Any(s => s.task == SquadTask.Settle);
                bool hasYoungQueenReady = mother.youngQueens >= 1 || hasSubColony || hasSettleInFlight;

                var clearedHollow = st.nodes.FirstOrDefault(n => BeeKingDefs.Nodes[n.id].type == NodeType.EmptyHollow && !BeeKingDefs.Nodes[n.id].sandboxOnly && !n.strongholdActive && !n.isOwned && n.discovered);
                var occupiedHollow = st.nodes.FirstOrDefault(n => BeeKingDefs.Nodes[n.id].type == NodeType.EmptyHollow && !BeeKingDefs.Nodes[n.id].sandboxOnly && n.strongholdActive && !n.isOwned);
                bool hasClearedHollow = clearedHollow != null || hasSubColony;
                NodeId clearSpot = occupiedHollow != null ? occupiedHollow.id : NodeId.CrossroadsHollow;
                NodeId settleSpot = clearedHollow != null ? clearedHollow.id : clearSpot;
                bool managedSubColony = st.telemetry.subColonyManaged >= 1;

                var ch2Tutorial = new[]
                {
                    BuildQuest("C2_Q1_BUILD_YOUNG_QUEEN", "Chương 2 (1/5) · Xây Buồng Chúa Non",
                        "Trong [Tổ Mẹ], chạm 1 ô sáp trống -> chọn xây [Buồng Chúa Non] để mở khóa cơ chế ấp Chúa Non tách đàn.",
                        "+10M +6P +4S", true, false, 1, emptyCellIdx, NodeId.MotherHive,
                        (hasYqRoom || hasSubColony) ? 1 : 0, 1, "BUILD_YOUNG_QUEEN"),

                    BuildQuest("C2_Q2_HATCH_YOUNG_QUEEN", "Chương 2 (2/5) · Ấp 1 Ong Chúa Non",
                        "Chạm vào [Buồng Chúa Non] vừa xây -> bấm 'Ấp 1 Chúa Non' (10M+6P) và chờ Chúa Non nở ra.",
                        "+8M +6P +6S", true, false, 1, yqCell, NodeId.MotherHive,
                        hasYoungQueenReady ? 1 : 0, 1, "HATCH_YOUNG_QUEEN"),

                    BuildQuest("C2_Q3_CLEAR_HOLLOW", "Chương 2 (3/5) · Chiếm Hốc Cây Trống",
                        "Mở [Bản Đồ] -> soi & đánh chiếm 1 Hốc Cây đang bị địch chiếm (Hốc Ngã Ba hoặc Hốc Bờ Mương) để giải phóng mặt bằng!",
                        "+10M +6P +6S", false, false, 1, 0, clearSpot,
                        hasClearedHollow ? 1 : 0, 1, "CLEAR_HOLLOW"),

                    BuildQuest("C2_Q4_SETTLE_SUBCOLONY", "Chương 2 (4/5) · Gửi Đoàn Lập Tổ Con",
                        "Vào [Buồng Chúa Non] ở Tổ Mẹ (hoặc chạm Hốc Trống trên Bản Đồ) -> bấm 'GỬI ĐOÀN LẬP TỔ CON' (1 Chúa Non + 2 Thợ + 1 Trinh Sát + 1 Vệ Binh)!",
                        "+12M +8P +6S", hasYqRoom, false, 1, yqCell, settleSpot,
                        hasSubColony ? 1 : 0, 1, "SETTLE_SUBCOLONY"),

                    BuildQuest("C2_Q5_MANAGE_SUBCOLONY", "Chương 2 (5/5) · Vận Hành & Cống Nạp Tổ Con",
                        "Sang [Tổ Con] mới lập -> chạm [Buồng Chúa] thử 'Chia Sẻ Tài Nguyên -> Tổ Mẹ' hoặc bật/tắt 'Tự Phát Triển & Cống Nạp'!",
                        "+10M +8P +6S", true, false, 1, 0, firstSubCol != null ? firstSubCol.colonyId : settleSpot,
                        managedSubColony ? 1 : 0, 1, "MANAGE_SUBCOLONY")
                };

                foreach (var q in ch2Tutorial)
                    if (!st.claimedQuestIds.Contains(q.questId) && q.canClaim) return q;
                foreach (var q in ch2Tutorial)
                    if (!st.claimedQuestIds.Contains(q.questId) && !st.skippedQuestIds.Contains(q.questId))
                        return q;
            }

            if (BeeKingDefs.IsEndlessMode(st.mode))
            {
                int nextW = st.endlessWave + 1;
                int nextMilestone = ((st.endlessWave / 5) + 1) * 5;
                var haz = st.endlessWaveActive ? st.activeWaveHazard : st.nextWaveHazard;
                string hazStr = haz != WaveHazardType.None ? $" · Bất lợi: {BeeKingDefs.WaveHazards[haz].nameVi}" : " · Trời quang";
                string title = st.endlessWaveActive
                    ? $"SINH TỒN · WAVE {st.endlessWave}{(st.endlessWave % 5 == 0 ? " (BOSS!)" : "")}"
                    : $"SINH TỒN · CHUẨN BỊ WAVE {nextW} ({Mathf.CeilToInt(st.endlessWaveCountdown)}s)";
                string hint = st.endlessWaveActive
                    ? $"Đang giao tranh Wave {st.endlessWave}{hazStr} · Boss đã hạ: {st.endlessBossesDefeated} · Mốc thẻ: W{nextMilestone}"
                    : $"Wave {nextW}{(nextW % 5 == 0 ? " (BOSS + MỞ THẺ!)" : "")}{hazStr} · Có thể tách đàn & gửi quân chi viện giữa các tổ!";
                return BuildQuest("FREE_ENDLESS_WAVE", title, hint,
                    st.endlessWaveActive ? "Xem Trận" : "Gọi Wave (+6M)",
                    true, st.endlessWaveActive, 1, 0, NodeId.MotherHive,
                    st.endlessWave % 5, 5, null);
            }

            // FREE-PLAY CHAPTER / SANDBOX OBJECTIVE (after 5 Ch1 tutorials, or in Ch 2–6 & Sandbox — zero forced checklists!)
            if (BeeKingDefs.IsSandboxMode(st.mode))
            {
                int totalSh = st.nodes.Count(n => BeeKingDefs.Nodes[n.id].hasStronghold);
                int clearedSh = st.nodes.Count(n => BeeKingDefs.Nodes[n.id].hasStronghold && !n.strongholdActive);
                var nextTarget = st.nodes.FirstOrDefault(n => n.strongholdActive)?.id ?? NodeId.ElderHornetCitadel;
                return BuildQuest("FREE_SANDBOX_OBJ", "Sa Bàn Tự Do · Chinh Phục Các Trùm",
                    $"Tự do xây đế chế 4 tổ con & săn 6 Đại Boss! Ổ Địch đã hạ: {clearedSh}/{totalSh}.",
                    "Tự Do", false, false, 1, 0, nextTarget, clearedSh, Mathf.Max(1, totalSh), null);
            }

            var chDef = BeeKingDefs.GetChapterDef(st.chapter);
            string bossName = BeeKingDefs.Enemies.TryGetValue(chDef.finalBossType, out var be) ? be.nameVi : "Trùm Cuối";

            if (st.mode == GameMode.Campaign && st.chapterClearSummaryPending)
            {
                int clearedCh = st.lastClearedChapter > 0 ? st.lastClearedChapter : st.chapter;
                return new QuestNavigationTarget
                {
                    questId = $"FREE_CH_{clearedCh}_CLEARED",
                    titleVi = $"HOÀN THÀNH CHƯƠNG {clearedCh}!",
                    guideHintVi = clearedCh < 6
                        ? $"Đã hạ {bossName}! Chạm để mở bảng tổng kết & sang Chương {clearedCh + 1} hoặc về Menu Chính."
                        : "Đã đại thắng toàn bộ chiến dịch! Chạm để mở bảng tổng kết thành tích.",
                    rewardLabelVi = "Mở Bảng Tổng Kết",
                    inHiveView = true,
                    preferBattleView = false,
                    targetTier = 1,
                    targetCell = 0,
                    targetNode = NodeId.MotherHive,
                    canClaim = false,
                    currentVal = 1,
                    goalVal = 1,
                    progress01 = 1f
                };
            }

            // STAGE 2: ALL REGULAR ENEMIES ON MAP WIPED OUT -> FINAL MISSION OF THIS CHAPTER: DEFEAT THE CHAPTER BOSS!
            if (st.chapterBossSpawned)
            {
                var bNode = sim.GetNode(chDef.finalBossNode);
                bool bossDone = bNode == null || (!bNode.strongholdActive && !bNode.miniBossPresent);
                string bLocName = BeeKingDefs.Nodes[chDef.finalBossNode].nameVi;
                return new QuestNavigationTarget
                {
                    questId = $"FREE_CH_{st.chapter}_BOSS",
                    titleVi = $"NV CUỐI C{st.chapter} · HẠ {bossName}",
                    guideHintVi = $"Toàn bộ địch thường đã bị quét sạch! Tổng tấn công [{bLocName}] tiêu diệt Trùm Cuối để qua Chương {(st.chapter < 6 ? st.chapter + 1 : 6)}!",
                    rewardLabelVi = "Tới Trùm Cuối",
                    inHiveView = false,
                    preferBattleView = false,
                    targetTier = 1,
                    targetCell = 0,
                    targetNode = chDef.finalBossNode,
                    canClaim = false,
                    currentVal = bossDone ? 1 : 0,
                    goalVal = 1,
                    progress01 = bossDone ? 1f : 0.85f
                };
            }

            // STAGE 1: CLEAR 100% OF ALL REGULAR ENEMY STRONGHOLDS ON THE MAP FIRST!
            int reqTotal = chDef.requiredStrongholds != null ? chDef.requiredStrongholds.Length : 1;
            int reqCleared = 0;
            NodeId nextStronghold = chDef.finalBossNode;
            if (chDef.requiredStrongholds != null)
            {
                foreach (var nid in chDef.requiredStrongholds)
                {
                    var n = sim.GetNode(nid);
                    if (n == null || !n.strongholdActive) reqCleared++;
                    else nextStronghold = nid;
                }
            }
            return new QuestNavigationTarget
            {
                questId = $"FREE_CH_{st.chapter}",
                titleVi = $"{chDef.titleVi} · Dọn Địch ({reqCleared}/{reqTotal})",
                guideHintVi = $"Quét sạch toàn bộ {reqTotal} căn cứ địch trên bản đồ để mở NV Cuối: Đánh {bossName}! · Biến số: {chDef.specialMechanicNameVi}",
                rewardLabelVi = "Tới Ổ Địch",
                inHiveView = false,
                preferBattleView = false,
                targetTier = 1,
                targetCell = 0,
                targetNode = nextStronghold,
                canClaim = false,
                currentVal = reqCleared,
                goalVal = reqTotal,
                progress01 = Mathf.Clamp01(reqCleared / (float)Mathf.Max(1, reqTotal))
            };
        }

        public bool SkipOrCycleCurrentQuest()
        {
            var st = sim.State;
            if (st.skippedQuestIds == null) st.skippedQuestIds = new List<string>();
            var cur = GetCurrentQuestTarget();
            if (cur.questId.StartsWith("FREE_"))
            {
                sim.Notify("Đã ở chế độ tự do phát triển — hãy tiêu diệt toàn bộ kẻ địch của chương để qua màn!");
                return false;
            }
            if (cur.canClaim) return ClaimCurrentQuestReward();
            if (!st.skippedQuestIds.Contains(cur.questId))
                st.skippedQuestIds.Add(cur.questId);

            var next = GetCurrentQuestTarget();
            RefreshObjectiveText();
            sim.Notify($"Đã chuyển sang: {next.titleVi}");
            return true;
        }

        QuestNavigationTarget BuildQuest(string id, string title, string hint, string reward, bool inHive, bool preferBattle, int tier, int cell, NodeId node, int cur, int goal, string highlightKey)
        {
            return new QuestNavigationTarget
            {
                questId = id,
                titleVi = title,
                guideHintVi = hint,
                rewardLabelVi = reward,
                inHiveView = inHive,
                preferBattleView = preferBattle,
                targetTier = tier,
                targetCell = cell,
                targetNode = node,
                canClaim = !sim.State.claimedQuestIds.Contains(id) && cur >= goal,
                currentVal = cur,
                goalVal = goal,
                progress01 = Mathf.Clamp01(cur / (float)Mathf.Max(1, goal)),
                highlightKey = highlightKey
            };
        }

        void GiveReward(string id, int nec, int pol, int wax, int marks)
        {
            var col = sim.MotherColony;
            if (col != null)
            {
                col.nectar = Mathf.Min(col.NectarCap, col.nectar + nec);
                col.pollen = Mathf.Min(col.PollenCap, col.pollen + pol);
                col.wax = Mathf.Min(col.WaxCap, col.wax + wax);
            }
            sim.State.adaptationMarks += marks;
            sim.State.claimedQuestIds.Add(id);
            OnAudioEvent?.Invoke("UI_Reward");
            string markStr = marks > 0 ? $", +{marks} Dấu" : "";
            sim.Notify($"Nhận thưởng: +{nec} Mật, +{pol} Phấn, +{wax} Sáp{markStr}!");
        }

        public bool ClaimCurrentQuestReward()
        {
            var q = GetCurrentQuestTarget();
            if (!q.canClaim) return false;
            if (sim.State.skippedQuestIds != null) sim.State.skippedQuestIds.Remove(q.questId);
            if (q.questId.StartsWith("Q_REPEAT_"))
            {
                sim.State.repeatableQuestCount++;
                GiveReward(q.questId, 11, 8, 5, 1);
                RefreshObjectiveText();
                return true;
            }
            switch (q.questId)
            {
                case "Q1_GATHER_NECTAR": GiveReward(q.questId, 4, 2, 4, 0); break;
                case "Q2_BUILD_ROOMS": GiveReward(q.questId, 4, 4, 3, 0); break;
                case "Q3_RECRUIT_CASTE": GiveReward(q.questId, 5, 3, 2, 0); break;
                case "Q4_SCOUT_FOG": GiveReward(q.questId, 6, 4, 3, 0); break;
                case "Q5_AUTO_FORAGE": GiveReward(q.questId, 6, 5, 4, 0); break;
                case "Q6_KILL_MINIBOSS": GiveReward(q.questId, 6, 5, 4, 0); break;
                case "Q7_BUILD_INSTITUTE": GiveReward(q.questId, 5, 4, 3, 0); break;
                case "Q8_UNLOCK_SPECIES": GiveReward(q.questId, 8, 5, 4, 0); break;
                case "Q9_BUILD_MILITARY": GiveReward(q.questId, 6, 5, 4, 1); break;
                case "Q10_UPGRADE_MILITARY": GiveReward(q.questId, 6, 5, 4, 0); break;
                case "Q11_UPGRADE_QUEEN": GiveReward(q.questId, 10, 6, 5, 0); break;
                case "Q12_REASSIGN_QUARTERS": GiveReward(q.questId, 8, 6, 4, 0); break;
                case "Q13_BOOST_HATCH": GiveReward(q.questId, 8, 6, 5, 0); break;
                case "C2_Q1_BUILD_YOUNG_QUEEN": GiveReward(q.questId, 10, 6, 4, 0); break;
                case "C2_Q2_HATCH_YOUNG_QUEEN": GiveReward(q.questId, 8, 6, 6, 0); break;
                case "C2_Q3_CLEAR_HOLLOW": GiveReward(q.questId, 10, 6, 6, 0); break;
                case "C2_Q4_SETTLE_SUBCOLONY": GiveReward(q.questId, 12, 8, 6, 0); break;
                case "C2_Q5_MANAGE_SUBCOLONY": GiveReward(q.questId, 10, 8, 6, 0); break;
                default: GiveReward(q.questId, 5, 3, 2, 0); break;
            }
            RefreshObjectiveText();
            TriggerGuidedQuestDialogueIfNeeded();
            return true;
        }

        public void TriggerGuidedQuestDialogueIfNeeded()
        {
            var st = sim.State;
            if (st == null || st.mode != GameMode.Campaign) return;
            var cur = GetCurrentQuestTarget();
            if (st.chapter == 1)
            {
                if (cur.questId == "Q2_BUILD_ROOMS")
                {
                    EmitSequenceOnce("TUT_Q2_BUILD", new List<DialogueLine>
                    {
                        QueenLine("Xây Dựng Tổ Ong", "Mật đã về kho! Hãy chạm một ô sáp trống trong Tổ để dựng thêm Ô Ở Đàn Ong hoặc Buồng Trị Thương.", DialogueMood.Regal, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "Q3_RECRUIT_CASTE")
                {
                    EmitSequenceOnce("TUT_Q3_LARVA", new List<DialogueLine>
                    {
                        QueenLine("Tuyển Quân Chiến Đấu", "Ta đã sinh sẵn Ấu Trùng! Hãy mở bảng Ấu Trùng để tuyển thêm Vệ Binh và Ong Nhổ Độc bảo vệ tổ.", DialogueMood.Regal, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "Q4_SCOUT_FOG")
                {
                    EmitSequenceOnce("TUT_Q4_SCOUT", new List<DialogueLine>
                    {
                        QueenLine("Xua Tan Sương Mù", "Rừng ngoài kia vẫn chìm trong sương — quân ta không thể tiến vào vùng chưa thám thính. Hãy cử 1 Ong Trinh Sát dò đường!", DialogueMood.Regal, NodeId.AntOutpost, false)
                    });
                }
                else if (cur.questId == "Q5_AUTO_FORAGE")
                {
                    EmitSequenceOnce("TUT_Q5_AUTOFORAGE", new List<DialogueLine>
                    {
                        QueenLine("Tự Động Thu Hoạch", "Để không tốn công điều thợ từng chuyến, hãy bật Tự Thu — đàn Ong Thợ sẽ tự luân phiên mang Mật & Phấn về kho!", DialogueMood.Regal, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "Q6_KILL_MINIBOSS")
                {
                    EmitSequenceOnce("TUT_Q6_MINIBOSS", new List<DialogueLine>
                    {
                        QueenLine("Boss Phụ & Dấu Thích Nghi", "Một Boss Phụ đột biến đang tuần tra ngoài thung lũng! Hạ gục nó sẽ rơi ra Dấu Thích Nghi quý giá và Thẻ Phước Lành Phấn Hoa.", DialogueMood.Alert, cur.targetNode, false)
                    });
                }
                else if (cur.questId == "Q7_BUILD_INSTITUTE")
                {
                    EmitSequenceOnce("TUT_Q7_INSTITUTE", new List<DialogueLine>
                    {
                        QueenLine("Viện Chuyển Dạng", "Tuyệt lắm! Giờ hãy dựng [Viện Chuyển Dạng] trong tổ để thuần hóa gen đột biến thành sức mạnh của riêng đàn ong!", DialogueMood.Victory, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "Q8_UNLOCK_SPECIES")
                {
                    EmitSequenceOnce("TUT_Q8_MUTATION", new List<DialogueLine>
                    {
                        QueenLine("Thức Tỉnh Loài Ong Mới", "Viện Chuyển Dạng đã sẵn sàng! Mở mục Đột Biến -> Quân Sự để dùng 1 Dấu đánh thức loài Ong Chiến Đấu đầu tiên.", DialogueMood.Victory, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "Q9_BUILD_MILITARY")
                {
                    EmitSequenceOnce("TUT_Q9_MILITARY", new List<DialogueLine>
                    {
                        QueenLine("Cơ Chế Chất Lượng · Viện Quân Sự", "Tổ ong 1 tầng tập trung vào chất lượng quân! Hãy xây [Viện Quân Sự] để mở khóa 4 nhánh công nghệ tăng Sát Thương, Giáp, Phản Xạ & Hồi Máu.", DialogueMood.Regal, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "Q10_UPGRADE_MILITARY")
                {
                    EmitSequenceOnce("TUT_Q10_UPGRADE_MIL", new List<DialogueLine>
                    {
                        QueenLine("Nâng Cấp Công Nghệ Đầu Tiên", "Viện Quân Sự đã xong và ta vừa có thêm Dấu! Hãy chạm [Viện Quân Sự] để rèn nhánh công nghệ Cấp 1 đầu tiên.", DialogueMood.Victory, NodeId.MotherHive, true)
                    });
                }
                else if (cur.questId == "FREE_CH_1")
                {
                    EmitSequenceOnce("TUT_CH1_FINAL_PUSH", new List<DialogueLine>
                    {
                        QueenLine("Tổng Tấn Công Rìa Rừng!", "Đàn ong đã thành thạo cả Đột Biến lẫn Viện Quân Sự! Hãy quét sạch 2 Nhà Địch ở rìa rừng để ép Trùm Kiến Chúa lộ diện!", DialogueMood.Alert, NodeId.AntOutpost, false)
                    });
                }
            }
            else if (st.chapter == 2)
            {
                if (cur.questId == "C2_Q2_SETTLE_SUBCOLONY")
                {
                    EmitSequenceOnce("TUT_C2_SETTLE", new List<DialogueLine>
                    {
                        QueenLine("Cơ Chế Mới · Tách Đàn Lập Tổ Con", "Buồng Chúa Non đã xong! Hãy đánh chiếm 1 Hốc Cây đang bị địch giữ, sau đó vào [Buồng Chúa Non] bấm Gửi Đoàn Lập Tổ Con.", DialogueMood.Victory, NodeId.MotherHive, true),
                        QueenLine("Lợi Ích Của Tổ Con", "Tổ Con tự phát triển, chia sẻ tài nguyên về Tổ Mẹ và có thể điều quân bay sang chi viện thủ nhà (tự quay về Tổ Con sau trận)!", DialogueMood.Regal, NodeId.DitchHollow, false)
                    });
                }
                else if (cur.questId == "FREE_CH_2")
                {
                    EmitSequenceOnce("TUT_CH2_FINAL_PUSH", new List<DialogueLine>
                    {
                        QueenLine("Thanh Tẩy Đêm Rừng Tơ!", "Tổ Con đã đứng vững giữa màn đêm! Hãy quét sạch các ổ độc để ép Nhện Chúa xuất hiện và mở đường sang Chương 3!", DialogueMood.Alert, NodeId.CrossroadsHollow, false)
                    });
                }
            }
        }

        public void NotifyMechanicEvent(string eventId)
        {
            var st = sim.State;
            if (st == null || st.mode != GameMode.Campaign) return;
            if (eventId == "BUILD_MILITARY_INSTITUTE")
            {
                EmitSequenceOnce("MECH_MILITARY_INSTITUTE", new List<DialogueLine>
                {
                    QueenLine("Cơ Chế · Viện Quân Sự", "Viện Quân Sự đã hoàn thành! Hãy nâng cấp 4 nhánh chất lượng quân để đánh thắng Boss & quái đột biến.", DialogueMood.Victory, NodeId.MotherHive, true)
                });
            }
        }

        public void StartChapter(int chapter)
        {
            var st = sim.State;
            st.chapter = Mathf.Clamp(chapter, 1, 6);
            st.chapterStage = 0;
            st.chapterClearSummaryPending = false;
            st.chapterBossSpawned = false;
            st.chapterFirstMiniBossBlessingDropped = false;
            st.highestUnlockedChapter = Mathf.Max(st.highestUnlockedChapter, st.chapter);

            var chDef = BeeKingDefs.GetChapterDef(st.chapter);
            var reqSet = new HashSet<NodeId>(chDef.requiredStrongholds ?? Array.Empty<NodeId>());

            // STAGE 1 SETUP: Populate ALL regular enemy strongholds on the map with PROGRESSIVE TIER DIFFICULTY (Ổ #1 < Ổ #2 < Ổ #3...)!
            if (st.mode == GameMode.Campaign)
            {
                // Start with 0 global cooldown so initial stronghold timers control the exact 1st raid arrival cleanly (no double delay!)
                st.globalRaidCooldown = 0f;
                int chCoreHp = 100 + st.chapter * 22;
                var tierMap = new Dictionary<NodeId, int>();
                if (chDef.requiredStrongholds != null)
                    for (int ti = 0; ti < chDef.requiredStrongholds.Length; ti++)
                        tierMap[chDef.requiredStrongholds[ti]] = ti;

                foreach (var n in st.nodes)
                {
                    var nDef = BeeKingDefs.Nodes[n.id];
                    n.isRoamingMiniBoss = false;
                    n.strongholdGrownGarrison = 0;
                    n.strongholdGrowthTimer = 0f;
                    if (tierMap.TryGetValue(n.id, out int tierIdx))
                    {
                        int tieredCoreHp = Mathf.RoundToInt(chCoreHp * (1f + Mathf.Min(tierIdx, 4) * 0.10f));
                        n.strongholdActive = true;
                        n.strongholdTierIndex = tierIdx;
                        n.strongholdHp = tieredCoreHp;
                        n.strongholdMaxHp = tieredCoreHp;
                        float baseInit = st.chapter <= 1 ? 30f : (st.chapter <= 3 ? 38f : 45f);
                        float tierStep = st.chapter <= 3 ? 22f : 20f;
                        n.nextRaidTimer = baseInit + tierIdx * tierStep;
                        n.miniBossPresent = false;
                    }
                    else if (nDef.type == NodeType.EmptyHollow && nDef.hasStronghold && st.chapter >= 2 && !n.isOwned)
                    {
                        // Every EmptyHollow site starts occupied by enemies — player MUST conquer it before sending a Young Queen to found a Sub-Colony!
                        int hollowTier = n.id == NodeId.DitchHollow ? 0 : 1;
                        int hollowHp = Mathf.RoundToInt(chCoreHp * (1f + hollowTier * 0.10f));
                        n.strongholdActive = true;
                        n.strongholdTierIndex = hollowTier;
                        n.strongholdHp = hollowHp;
                        n.strongholdMaxHp = hollowHp;
                        n.nextRaidTimer = 54f + hollowTier * 20f;
                        n.miniBossPresent = false;
                    }
                    else if (nDef.hasStronghold)
                    {
                        n.strongholdActive = false;
                        n.strongholdTierIndex = 0;
                        n.miniBossPresent = false;
                    }
                    else
                    {
                        n.miniBossPresent = false;
                    }
                }
                st.miniBossSpawnTimer = 42f;
            }

            switch (st.chapter)
            {
                case 1:
                    st.c1NectarDelivered = 0; st.c1AllReturnedTogether = true;
                    sim.SaveCheckpointSnapshot("C1_START");
                    break;
                case 2:
                    st.c2PollenDelivered = 0; st.c2DepotIntact = true;
                    if (!st.unlockedSpecialists.Contains(SpecialistId.Lua)) st.unlockedSpecialists.Add(SpecialistId.Lua);
                    sim.SaveCheckpointSnapshot("C2_START");
                    break;
                case 3:
                    st.c3LonganTrips = 0;
                    if (!st.unlockedSpecialists.Contains(SpecialistId.HoPhach)) st.unlockedSpecialists.Add(SpecialistId.HoPhach);
                    sim.SaveCheckpointSnapshot("C3_START");
                    break;
                case 4:
                    st.c4SubColonyNectar = 0;
                    if (!st.unlockedSpecialists.Contains(SpecialistId.Mam)) st.unlockedSpecialists.Add(SpecialistId.Mam);
                    sim.SaveCheckpointSnapshot("C4_START");
                    break;
                case 5:
                    st.c5AllyPollenParcels = 0; st.c5TimerLeft = 360f;
                    sim.SaveCheckpointSnapshot("C5_START");
                    break;
                case 6:
                    st.c6SharedNectar = 0; st.c6TimerLeft = 180f; st.c6RallyPlaced = false;
                    sim.SaveCheckpointSnapshot("C6_START");
                    break;
            }
            sim.RefreshFogOfWar();
            RefreshObjectiveText();

            if (st.mode == GameMode.Campaign)
            {
                EmitChapterOpeningSequence(st.chapter);
            }
        }

        public List<DialogueLine> BuildChapterOpeningSequence(int chapter)
        {
            int ch = Mathf.Clamp(chapter, 1, 6);
            var chDef = BeeKingDefs.GetChapterDef(ch);
            switch (ch)
            {
                case 1:
                    return new List<DialogueLine>
                    {
                        QueenLine("Chương 1 · Phấn Hoa Thức Tỉnh", "Nguồn nước ô nhiễm khiến cả khu rừng đột biến mất kiểm soát. Nhờ phấn Hoa Tinh Khiết, đàn ong ta đã thức tỉnh lại ý thức!", DialogueMood.Alert, NodeId.MotherHive, true),
                        QueenLine("Tổ 1 Tầng · Đột Biến & Viện Quân Sự", "Tổ ong 1 tầng tập trung nâng chất lượng quân: săn Boss Phụ mở Đột Biến, xây Viện Quân Sự nâng công nghệ rồi phá 2 Nhà Địch ép Kiến Chúa lộ diện!", DialogueMood.Regal, NodeId.Wildflower, false),
                        QueenLine("Bước 1 · Gom Mật Hoa", "Trước tiên hãy mở [Bản Đồ], chọn Bãi Hoa Tinh Khiết rồi cử Ong Thợ đi thu 8 Mật về kho làm nguồn lực khởi đầu.", DialogueMood.Regal, NodeId.Wildflower, false)
                    };
                case 2:
                    return new List<DialogueLine>
                    {
                        QueenLine("Chương 2 · Đêm Tơ & Tách Đàn", "Kiến Chúa đã bình tâm! Đàn tiên phong mang theo vật tư cùng 4 Dấu Thích Nghi để lập căn cứ giữa Đêm Rừng Tơ.", DialogueMood.Victory, NodeId.MotherHive, true),
                        QueenLine("Cơ Chế Mới · Tách Đàn Lập Tổ Con", "Từ Chương 2 mở khóa [Buồng Chúa Non]! Hãy xây buồng, ấp 1 Chúa Non, đánh chiếm Hốc Cây bị địch giữ rồi bấm Gửi Đoàn Lập Tổ Con!", DialogueMood.Regal, NodeId.MotherHive, true),
                        QueenLine("Tổ Con Tự Phát Triển & Chi Viện Bay", "Tổ Con TỰ xây, TỰ cống nạp tài nguyên về Tổ Mẹ và điều quân bay thẳng theo đường ngắn nhất sang hỗ trợ thủ nhà khi cần!", DialogueMood.Alert, chDef.finalBossNode, false)
                    };
                case 3:
                    return new List<DialogueLine>
                    {
                        QueenLine("Chương 3 · Đồi Nhãn Nhiễm Độc", "Đêm tơ đã tan! Đàn ta tiến lên Đồi Nhãn — nơi chiến trường rộng hơn và quái đột biến mang độc tố tự hồi máu.", DialogueMood.Regal, NodeId.LonganGrove, false),
                        QueenLine("Cơ Chế · Quái Tự Hồi Máu", "Côn trùng đột biến có +15% HP và tự hồi máu liên tục. Hãy dùng Ong Nhổ Độc gây Chảy Máu để cắt hồi máu địch!", DialogueMood.Alert, chDef.finalBossNode, false),
                        QueenLine("Phối Hợp Tổ Con & Quân Sự", "Kết hợp Tổ Con hỗ trợ thủ nhà cùng nâng cấp Viện Quân Sự để quét sạch 4 pháo đài và đối đầu Bọ Ngựa Phong Lan!", DialogueMood.Regal, NodeId.MotherHive, true)
                    };
                case 4:
                    return new List<DialogueLine>
                    {
                        QueenLine("Chương 4 · Hẻm Núi Cuồng Nộ 360°", "Dòng nước độc chảy vây bốn bề! Quái bốn hướng quanh hẻm núi đã rơi vào cơn điên loạn.", DialogueMood.Alert, NodeId.RivalHive, false),
                        QueenLine("Cơ Chế Mới · Cuồng Chiến", "Khi máu dưới 50%, địch hóa Cuồng Chiến đánh nhanh hơn +22%! Hãy bật Khiên Che Đàn và đưa Ong Phấn Hoa theo hồi máu.", DialogueMood.Alert, chDef.finalBossNode, false),
                        QueenLine("Chiến Thuật · Lập Tổ Con 360°", "Hãy ấp Ong Chúa Non lập Tổ Con ở hốc trống để chia lửa phòng thủ đa hướng, rồi thanh tẩy toàn bộ 4 pháo đài!", DialogueMood.Regal, NodeId.MotherHive, true)
                    };
                case 5:
                    return new List<DialogueLine>
                    {
                        QueenLine("Chương 5 · Đêm Bão Vách Giáp Sắt", "Gió bão lạnh buốt báo hiệu ta đã rất gần Cây Cổ Thụ Rừng Già!", DialogueMood.Regal, NodeId.BeetleFortress, false),
                        QueenLine("Cơ Chế Mới · Đêm Bão & Giáp Chitin", "Độc tố kết dày vỏ giáp khiến địch giảm 14% sát thương thường. Hãy dùng Ong Nhổ Độc (Chảy Máu) và Sát Thủ Gió (Chí Mạng) xuyên giáp!", DialogueMood.Alert, chDef.finalBossNode, false),
                        QueenLine("Cơ Chế Mới · Viện Quân Sự Cấp 2", "Nâng [Viện Quân Sự] lên Cấp 2 để mở khóa công nghệ Tinh Nhuệ C4–5 và hào quang +6% ATK/HP trước khi phá 4 pháo đài!", DialogueMood.Regal, NodeId.MotherHive, true)
                    };
                default:
                    return new List<DialogueLine>
                    {
                        QueenLine("Chương 6 · Lõi Cây Cổ Thụ Rừng Già", "Kia rồi — Cây Cổ Thụ Rừng Già! Nhưng nguồn nước độc đang làm cây héo khô từng ngày.", DialogueMood.Alert, NodeId.LycheeGarden, false),
                        QueenLine("Cảnh Báo Đại Trùm · Uy Áp Đế Vương", "Chúa Vò Vẽ càng đông quân ta càng mạnh & nhiều máu, có tuyệt kỹ Lôi Đình gây sát thương + CHOÁNG TOÀN SÂN 1.5s! Hãy tối ưu Đột Biến, Thẻ & Viện Quân Sự!", DialogueMood.Alert, NodeId.LycheeGarden, false),
                        QueenLine("Sứ Mệnh Tái Sinh Mùa Hoa", "Dẹp sạch 5 ổ độc và bình định Chúa Vò Vẽ để dâng Giọt Mật Tinh Khiết vào Lõi Cây Cổ Thụ — trả lại mùa hoa bình yên cho cả khu rừng!", DialogueMood.Victory, NodeId.LycheeGarden, false)
                    };
            }
        }

        public void ReplayCurrentChapterBriefing()
        {
            if (sim?.State == null) return;
            EmitSequence(BuildChapterOpeningSequence(sim.State.chapter));
        }

        void EmitChapterOpeningSequence(int chapter)
        {
            EmitSequence(BuildChapterOpeningSequence(chapter));
        }

        public void AdvanceToNextChapterAfterSummary()
        {
            var st = sim.State;
            st.chapterClearSummaryPending = false;
            if (st.chapter < 6)
            {
                int nextCh = st.chapter + 1;
                var prevMother = sim.MotherColony;
                int sumG = st.colonies.Sum(c => c.guards);
                int sumV = st.colonies.Sum(c => c.venomSpitters);
                int sumT = st.colonies.Sum(c => c.armorTanks);
                int sumA = st.colonies.Sum(c => c.windAssassins);
                int sumM = st.colonies.Sum(c => c.pollenMages);
                int prevNec = prevMother != null ? prevMother.nectar : 24;
                int prevPol = prevMother != null ? prevMother.pollen : 14;
                int prevWax = prevMother != null ? prevMother.wax : 10;

                // TÁCH ĐÀN TIỀN TIÊU (Balanced Vanguard Split-Off on every chapter advance!):
                // Leave the main colony behind to safeguard the purified region and bring a MODERATE vanguard swarm forward.
                // Keeps 100% of genetic Mutations, Specialists, Adaptation Marks & Military Institute research (capped per chapter tier),
                // preventing Ch2 -> Ch3+ snowballing while rewarding your progression!
                st.squads.Clear();
                sim.ActiveBattles.Clear();
                st.colonies.Clear();

                ColonyData splitColony;
                if (nextCh == 2)
                {
                    // Chapter 2 fresh colony rebuild: clears prior mutations so player rebuilds Viện Chuyển Dạng with 4 starting Marks & generous supplies!
                    st.unlockedMutations.Clear();
                    splitColony = BeeKingSimulation.CreateColony(NodeId.MotherHive, "Tổ Tách Đàn · Đêm Rừng Tơ", true);
                    splitColony.nectar = 42;
                    splitColony.pollen = 28;
                    splitColony.wax = 24;
                    splitColony.workers = 5;
                    splitColony.scouts = 2;
                    splitColony.guards = 4;
                    splitColony.venomSpitters = 2;
                    splitColony.pendingLarvae = 3;
                    CopyMilitaryTechCapped(prevMother, splitColony, 2);
                }
                else
                {
                    string hiveName = nextCh switch
                    {
                        3 => "Tổ Tách Đàn · Đồi Nhãn Độc",
                        4 => "Tổ Tách Đàn · Hẻm Cuồng Nộ",
                        5 => "Tổ Tách Đàn · Vách Giáp Đêm",
                        _ => "Tổ Tách Đàn · Gốc Cây Cổ Thụ"
                    };
                    splitColony = BeeKingSimulation.CreateColony(NodeId.MotherHive, hiveName, true);
                    splitColony.queenLevel = nextCh >= 5 ? 3 : 2;
                    splitColony.unlockedTiers = 2;
                    splitColony.tier2Level = nextCh == 6 ? 3 : (nextCh == 5 ? 2 : 1);

                    // Moderate vanguard army cap per chapter (Ch2 -> Ch3 keeps ~7-12 combat bees max so Ch3 stays balanced!)
                    splitColony.workers = nextCh == 3 ? 5 : (nextCh >= 6 ? 7 : 6);
                    splitColony.scouts = nextCh == 3 ? 1 : 2;
                    splitColony.guards = Mathf.Clamp(sumG, nextCh >= 5 ? 4 : 3, nextCh >= 5 ? 6 : 5);
                    splitColony.venomSpitters = Mathf.Clamp(sumV, nextCh >= 5 ? 3 : 2, nextCh >= 5 ? 5 : 4);
                    splitColony.armorTanks = Mathf.Clamp(sumT, 0, nextCh == 3 ? 2 : (nextCh >= 6 ? 4 : 3));
                    splitColony.windAssassins = Mathf.Clamp(sumA, 0, nextCh <= 4 ? 2 : 3);
                    splitColony.pollenMages = Mathf.Clamp(sumM, 0, nextCh == 3 ? 1 : 2);
                    splitColony.pendingLarvae = nextCh == 3 ? 2 : (nextCh >= 6 ? 4 : 3);

                    // Moderate carried-over supplies (never empty, never bloated!)
                    splitColony.nectar = Mathf.Clamp(prevNec / 2, 20 + nextCh * 2, 34 + nextCh * 5);
                    splitColony.pollen = Mathf.Clamp(prevPol / 2, 12 + nextCh * 2, 22 + nextCh * 3);
                    splitColony.wax = Mathf.Clamp(prevWax / 2, 10 + nextCh, 16 + nextCh * 3);

                    // Core forward rooms + Quarters matching every vanguard caste so housing is never negative
                    EnsureRoom(splitColony, RoomType.BroodChamber);
                    EnsureRoom(splitColony, RoomType.HoneyPollenStorage);
                    EnsureRoom(splitColony, RoomType.GuardStation);
                    EnsureRoom(splitColony, RoomType.MutationInstitute);
                    EnsureQuartersForVanguard(splitColony);

                    int techCap = nextCh == 3 ? 3 : (nextCh == 4 ? 4 : 5);
                    CopyMilitaryTechCapped(prevMother, splitColony, techCap);
                }

                st.colonies.Add(splitColony);
                st.mapLayoutSeed = UnityEngine.Random.Range(10000, 999999);
                foreach (var n in st.nodes)
                {
                    n.isOwned = n.id == NodeId.MotherHive;
                    n.discovered = n.id == NodeId.MotherHive || n.id == NodeId.Wildflower;
                }
                st.threats.Clear();
                if (st.purifiedNodes != null) st.purifiedNodes.Clear();
                if (st.activeBlessings != null) st.activeBlessings.Clear();
                st.chapterFirstMiniBossBlessingDropped = false;
                // Chapter starting Adaptation Marks: Ch2 starts with EXACTLY 4 Marks (rebuild mutations, hunt Mini-Bosses for more), Ch3+ preserves/floors!
                if (nextCh == 2)
                    st.adaptationMarks = StartingMarksForChapter(2);
                else
                    st.adaptationMarks = Mathf.Max(st.adaptationMarks, StartingMarksForChapter(nextCh));
                StartChapter(nextCh);
            }
            else
            {
                st.c6Completed = true;
                st.c6EndlessMode = true;
            }
        }

        static void CopyMilitaryTechCapped(ColonyData src, ColonyData dst, int cap)
        {
            if (src == null || dst == null) return;
            dst.squadCapTechLevel = Mathf.Min(src.squadCapTechLevel, 3);
            dst.attackTechLevel = Mathf.Min(src.attackTechLevel, cap);
            dst.armorTechLevel = Mathf.Min(src.armorTechLevel, cap);
            dst.hasteTechLevel = Mathf.Min(src.hasteTechLevel, cap);
            dst.combatSupportTechLevel = Mathf.Min(src.combatSupportTechLevel, cap);
        }

        static void EnsureQuartersForVanguard(ColonyData col)
        {
            if (col == null) return;
            BeeRole[] roles = { BeeRole.Worker, BeeRole.Scout, BeeRole.Guard, BeeRole.VenomSpitter, BeeRole.ArmorTank, BeeRole.WindAssassin, BeeRole.PollenMage };
            foreach (var r in roles)
            {
                int count = col.GetRoleTotalCount(r);
                while (count > 0 && col.GetRoleHousingCap(r) < count)
                {
                    if (!TryPlaceQuartersCell(col, r)) break;
                }
            }
        }

        static bool TryPlaceQuartersCell(ColonyData col, BeeRole role)
        {
            for (int t = 1; t <= col.MaxUnlockedTier; t++)
            {
                var arr = col.GetCellsForTier(t);
                int max = col.GetCellCountForTier(t);
                for (int i = 1; i < max; i++)
                {
                    if (arr[i] != null && arr[i].room == RoomType.Empty)
                    {
                        arr[i].room = RoomType.BeeQuarters;
                        arr[i].assignedCaste = role;
                        arr[i].roomLevel = 1;
                        arr[i].buildLeft = 0f;
                        return true;
                    }
                }
            }
            return false;
        }

        void UnlockNode(NodeId id)
        {
            var n = sim.GetNode(id);
            if (n != null && id == NodeId.Wildflower) n.discovered = true;
        }

        public void JumpToChapterForTestOrSelect(int chapter)
        {
            var st = sim.State;
            var mother = sim.MotherColony;
            // Chapter 2 starts as a fresh rebuild colony (mutations cleared so player rebuilds Viện Chuyển Dạng with 4 Marks & generous resources!)
            if (chapter == 2)
            {
                st.unlockedMutations.Clear();
                mother.nameVi = "Tổ Tách Đàn · Rừng Tơ";
                mother.nectar = Mathf.Max(mother.nectar, 42);
                mother.pollen = Mathf.Max(mother.pollen, 28);
                mother.wax = Mathf.Max(mother.wax, 24);
                mother.workers = Mathf.Max(mother.workers, 5);
                mother.scouts = Mathf.Max(mother.scouts, 2);
                mother.guards = Mathf.Max(mother.guards, 4);
                mother.venomSpitters = Mathf.Max(mother.venomSpitters, 2);
                mother.pendingLarvae = Mathf.Max(mother.pendingLarvae, 3);
            }
            if (chapter >= 3 && mother.queenLevel < 2) mother.queenLevel = 2;
            if (chapter >= 3) { EnsureRoom(mother, RoomType.BroodChamber); EnsureRoom(mother, RoomType.HoneyPollenStorage); EnsureRoom(mother, RoomType.DanceFloor); mother.unlockedTiers = Mathf.Max(mother.unlockedTiers, 2); }
            if (chapter >= 3)
            {
                EnsureRoom(mother, RoomType.GuardStation); EnsureRoom(mother, RoomType.MutationInstitute);
                if (!st.unlockedSpecialists.Contains(SpecialistId.Lua)) st.unlockedSpecialists.Add(SpecialistId.Lua);
                mother.guards = Mathf.Max(mother.guards, 4); mother.venomSpitters = Mathf.Max(mother.venomSpitters, 4);
                mother.wax = Mathf.Max(mother.wax, 16); mother.pollen = Mathf.Max(mother.pollen, 14); mother.nectar = Mathf.Max(mother.nectar, 32);
            }
            if (chapter >= 4)
            {
                if (!st.unlockedSpecialists.Contains(SpecialistId.HoPhach)) st.unlockedSpecialists.Add(SpecialistId.HoPhach);
                EnsureRoom(mother, RoomType.YoungQueenChamber);
            }
            if (chapter >= 5)
            {
                mother.queenLevel = 3; mother.unlockedTiers = 2; mother.tier2Level = 3;
            }
            if (chapter >= 6)
            {
                // Keep Map 6 shrouded in night fog so the player gradually reveals it with Scouts!
            }
            // Exact chapter starting Adaptation Marks: Ch1 = 0, Ch2-4 = 1, Ch5-6 = 2!
            st.adaptationMarks = StartingMarksForChapter(chapter);
            StartChapter(chapter);
        }

        static void EnsureRoom(ColonyData col, RoomType r)
        {
            if (col.CountRooms(r) > 0) return;
            for (int i = 2; i < col.OpenCellCount; i++)
                if (col.cells[i].room == RoomType.Empty) { col.cells[i].room = r; return; }
        }

        public void PlaceC6RallyPoint()
        {
            var st = sim.State;
            if (st.chapter != 6 || st.c6RallyPlaced) return;
            st.c6RallyPlaced = true; st.c6AllyArriveLeft = 30f;
            OnAudioEvent?.Invoke("Rally");
        }

        public void Tick(float dt)
        {
            var st = sim.State;
            if (BeeKingDefs.IsEndlessMode(st.mode))
            {
                TickEndlessSurvival(dt); RefreshObjectiveText(); return;
            }
            if (st.mode == GameMode.SandboxDeveloped || st.mode == GameMode.SandboxFounder)
            {
                TickSandboxWaves(dt); RefreshObjectiveText(); return;
            }
            if (st.mode != GameMode.Campaign || st.chapterClearSummaryPending) return;

            if (st.chapter == 5) st.c5TimerLeft = Mathf.Max(0f, st.c5TimerLeft - dt);
            if (st.chapter == 6)
            {
                st.c6TimerLeft = Mathf.Max(0f, st.c6TimerLeft - dt);
                if (st.c6RallyPlaced && !st.c6AllyArrived && st.c6AllyArriveLeft > 0f)
                {
                    st.c6AllyArriveLeft -= dt;
                    if (st.c6AllyArriveLeft <= 0f)
                    {
                        st.c6AllyArrived = true;
                        sim.DispatchSquad(NodeId.MotherHive, NodeId.LycheeGarden, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, 2, false, SpecialistId.None, MutationId.None, false, false, "Vệ Binh Đồng Minh", 2);
                        OnAudioEvent?.Invoke("Reinforce");
                    }
                }
            }

            // 2-STAGE CHAPTER PROGRESSION:
            // STAGE 1: Must eliminate 100% of ALL regular enemy strongholds & threats on the map -> unlocks FINAL MISSION: CHAPTER BOSS!
            if (!st.chapterBossSpawned)
            {
                if (AreAllRegularMapEnemiesDefeated(st.chapter))
                {
                    SpawnChapterFinalBoss(st.chapter);
                }
            }
            // STAGE 2: Once the Chapter Final Boss is defeated -> immediately clear lingering raids, WIN CHAPTER & UNLOCK NEXT CHAPTER!
            else if (AreAllChapterEnemiesDefeated(st.chapter))
            {
                int ch = st.chapter;
                foreach (var th in st.threats) th.isActive = false;
                int marksReward = ch >= 6 ? 4 : (ch >= 4 ? 2 : 1);
                if (ch == 6) { st.c6Completed = true; st.c6EndlessMode = true; st.endlessFestivalCount++; OnAudioEvent?.Invoke("FestivalWin"); }
                st.chapterClearSummaryPending = true;
                st.lastClearedChapter = ch;
                st.highestUnlockedChapter = Mathf.Max(st.highestUnlockedChapter, Mathf.Min(6, ch + 1));
                CompleteChapter(ch, $"C{ch}_CLEAR", marksReward);
            }

            sim.RefreshFogOfWar();
            RefreshObjectiveText();
            if (st.playTimeSeconds > 2f)
            {
                var mother = sim.MotherColony;
                if (mother != null)
                {
                    if (mother.CountReadyRooms(RoomType.GuardStation) > 0) NotifyMechanicEvent("BUILD_MILITARY_INSTITUTE");
                    if (mother.MaxUnlockedTier >= 2) NotifyMechanicEvent("UNLOCK_TIER2");
                }
                if (st.chapter == 1) TriggerGuidedQuestDialogueIfNeeded();
            }
        }

        public bool AreAllRegularMapEnemiesDefeated(int chapter)
        {
            var st = sim.State;
            if (st == null) return false;
            if (sim.ActiveBattles.Any(b => !b.isFinished)) return false;
            if (st.threats.Any(t => t.isActive)) return false;
            var chDef = BeeKingDefs.GetChapterDef(chapter);
            if (chDef.requiredStrongholds == null || chDef.requiredStrongholds.Length == 0) return false;
            foreach (var nid in chDef.requiredStrongholds)
            {
                var n = sim.GetNode(nid);
                if (n != null && (n.strongholdActive || (n.miniBossPresent && !n.isRoamingMiniBoss))) return false;
            }
            return true;
        }

        void SpawnChapterFinalBoss(int chapter)
        {
            var st = sim.State;
            var chDef = BeeKingDefs.GetChapterDef(chapter);
            st.chapterBossSpawned = true;
            var bossNode = sim.GetNode(chDef.finalBossNode);
            if (bossNode != null)
            {
                int bossCoreHp = 175 + chapter * 35;
                bossNode.strongholdActive = true;
                bossNode.strongholdTierIndex = Mathf.Max(3, chDef.requiredStrongholds != null ? chDef.requiredStrongholds.Length : 3);
                bossNode.strongholdGrownGarrison = 0;
                bossNode.strongholdGrowthTimer = 0f;
                bossNode.strongholdHp = bossCoreHp;
                bossNode.strongholdMaxHp = bossCoreHp;
                bossNode.miniBossPresent = true;
                bossNode.isRoamingMiniBoss = false;
                bossNode.miniBossType = chDef.finalBossType;
                bossNode.discovered = true; // Auto-reveal the Chapter Final Boss lair on the map!
                bossNode.nextRaidTimer = 44f;
            }
            string bossName = BeeKingDefs.Enemies.TryGetValue(chDef.finalBossType, out var be) ? be.nameVi : "Trùm Cuối";
            string locName = BeeKingDefs.Nodes[chDef.finalBossNode].nameVi;
            int bossGuardCount = Mathf.Clamp(10 + chapter - 1, 10, 15);
            OnAudioEvent?.Invoke("BossArrival");
            sim.Notify($"NHIỆM VỤ CUỐI CHƯƠNG {chapter}: {bossName} cùng {bossGuardCount} lính hộ vệ ĐÃ XUẤT HIỆN TẠI {locName.ToUpper()}!");
            EmitSequence(new List<DialogueLine>
            {
                QueenLine($"Cảnh Báo Trùm Cuối · Chương {chapter}", $"Tất cả ổ độc ngoài rìa đã bị thanh tẩy! {bossName} đang mất kiểm soát tại [{locName}] cùng {bossGuardCount} hộ vệ!", DialogueMood.Alert, chDef.finalBossNode, false),
                QueenLine($"Nhiệm Vụ Cuối · Chương {chapter}", chapter < 6
                    ? $"Hãy tổng lực bình định {bossName} để giải cứu vùng đất này và tiến gần hơn tới Cây Cổ Thụ Rừng Già!"
                    : "Bình định Chúa Vò Vẽ Hoàng Kim ngay — Giọt Mật Tinh Khiết sẽ làm Cây Cổ Thụ đơm hoa tỏa phấn cứu cả khu rừng!", DialogueMood.Alert, chDef.finalBossNode, false)
            });
        }

        public bool AreAllChapterEnemiesDefeated(int chapter)
        {
            var st = sim.State;
            if (st == null || !st.chapterBossSpawned) return false;
            if (sim.ActiveBattles.Any(b => !b.isFinished)) return false;
            // Once the Chapter Final Boss has spawned and been defeated, complete the chapter immediately!
            // (Never let a lingering marching raid or optional uncaptured hollow trap the player in a finished chapter.)
            var chDef = BeeKingDefs.GetChapterDef(chapter);
            var bossNode = sim.GetNode(chDef.finalBossNode);
            if (bossNode != null && (bossNode.strongholdActive || (bossNode.miniBossPresent && !bossNode.isRoamingMiniBoss)))
                return false;
            foreach (var n in st.nodes)
                if (n.miniBossPresent && !n.isRoamingMiniBoss) return false;
            return true;
        }

        void TickEndlessSurvival(float dt)
        {
            var st = sim.State;
            if (st.endlessGameOver) return;
            // Turn 1 immediately offers a starter Roguelike Blessing card!
            if (!st.endlessTurn1BlessingOffered)
            {
                st.endlessTurn1BlessingOffered = true;
                OnEndlessTurn1Blessing?.Invoke();
                return;
            }
            bool hasLiveHiveBat = sim.ActiveBattles.Any(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
            if (hasLiveHiveBat) { st.endlessWaveActive = true; return; }
            st.endlessWaveActive = false;
            st.endlessWaveCountdown -= dt;
            if (st.endlessWaveCountdown <= 0f)
                sim.LaunchEndlessWave(false);
        }

        void TickSandboxWaves(float dt)
        {
            var st = sim.State;
            st.sandboxWaveTimer -= dt;
            if (st.sandboxWaveTimer <= 0f)
            {
                st.sandboxWaveTimer = 62f;
                int roll = UnityEngine.Random.Range(0, 4);
                if (roll == 0) sim.SpawnThreat(ThreatType.HiveLarvaRaider, NodeId.MotherHive, NodeId.MotherHive);
                else if (roll == 1) sim.SpawnThreat(ThreatType.HornetHunter, NodeId.LonganGrove);
                else if (roll == 2) sim.SpawnThreat(ThreatType.SpiderAmbusher, NodeId.CrossroadsHollow);
                else sim.SpawnThreat(ThreatType.RivalColony, NodeId.RivalHive);
            }
        }

        void CompleteChapter(int chapter, string rewardId, int marks)
        {
            sim.State.telemetry.chapterClearTimes[chapter] = sim.State.playTimeSeconds;
            if (marks > 0) sim.GrantUniqueReward(rewardId, marks);
            OnAudioEvent?.Invoke("ChapterClear");
            OnChapterCompleted?.Invoke(chapter);
        }

        public void NotifyLonganDelivery() => sim.State.c3LonganTrips++;

        static DialogueLine QueenLine(string subtitle, string text, DialogueMood mood, NodeId focus, bool inHive) =>
            new DialogueLine { speaker = QueenSpeakerName, subtitle = subtitle, text = text, mood = mood, focusNode = focus, inHive = inHive };

        void EmitSequence(List<DialogueLine> lines)
        {
            if (lines == null || lines.Count == 0) return;
            if (OnDialogueSequence != null) OnDialogueSequence.Invoke(lines);
            else OnDialogue?.Invoke(lines[0]);
        }

        void EmitSequenceOnce(string dialogueId, List<DialogueLine> lines)
        {
            var st = sim?.State;
            if (st == null) return;
            if (st.seenDialogueIds == null) st.seenDialogueIds = new List<string>();
            if (st.seenDialogueIds.Contains(dialogueId)) return;
            st.seenDialogueIds.Add(dialogueId);
            EmitSequence(lines);
        }

        void EmitDialogue(string speaker, string text, NodeId focus, bool inHive) =>
            EmitSequence(new List<DialogueLine> { new DialogueLine { speaker = QueenSpeakerName, subtitle = speaker, text = text, mood = DialogueMood.Regal, focusNode = focus, inHive = inHive } });

        public void RefreshObjectiveText()
        {
            var q = GetCurrentQuestTarget();
            CurrentObjectiveTitle = q.titleVi;
            CurrentObjectiveDetail = $"{q.guideHintVi} ({q.currentVal}/{q.goalVal})";
            ObjectiveProgress01 = q.progress01;
        }
    }
}
