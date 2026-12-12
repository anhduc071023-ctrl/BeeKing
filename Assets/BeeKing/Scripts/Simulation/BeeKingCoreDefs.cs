using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeeKing.Data
{
    public enum ResourceType { Nectar, Pollen, Wax, AdaptationMarks }

    public enum RoomType
    {
        Empty = 0,
        QueenChamber = 1,
        WaxWorkshop = 2,
        BroodChamber = 3,
        HoneyPollenStorage = 4,
        DanceFloor = 5,
        GuardStation = 6,
        MutationInstitute = 7,
        YoungQueenChamber = 8,
        BeeQuarters = 9,
        HealingChamber = 10
    }

    public enum OrderType
    {
        Worker = 0,
        Scout = 1,
        Guard = 2,
        YoungQueen = 3,
        WaxPress = 4,
        QueenUpgrade = 5,
        Larva = 6,
        VenomSpitter = 7,
        ArmorTank = 8,
        WindAssassin = 9,
        PollenMage = 10
    }

    public enum BeeRole
    {
        Worker = 0,
        Scout = 1,
        Guard = 2,
        YoungQueen = 3,
        VenomSpitter = 4,
        ArmorTank = 5,
        WindAssassin = 6,
        PollenMage = 7
    }

    public enum SpecialistId { None = 0, Lua = 1, HoPhach = 2, Mam = 3 }

    public enum MutationBranch { None = 0, Foraging = 1, Flight = 2, Defense = 3 }

    public enum MutationId
    {
        None = 0,
        // Foraging
        LargePollenBasket = 1,
        ExpandedHoneyCrop = 2,
        SilkPollen = 3,
        // Flight
        WindWings = 4,
        MistAntennae = 5,
        DurableWings = 6,
        // Defense
        WaxArmor = 7,
        VibrationWings = 8,
        PollenShield = 9
    }

    public enum NodeId
    {
        MotherHive = 0,
        Wildflower = 1,
        PumpkinTrellis = 2,
        CrossroadsHollow = 3,
        LonganGrove = 4,
        DitchHollow = 5,
        PomeloOrchard = 6,
        AllyHive = 7,
        RivalHive = 8,
        LycheeGarden = 9,
        SharedDepot = 10,
        AntOutpost = 11,
        BeetleFortress = 12,
        SunlitOrchard = 13,
        DeepHollow = 14,
        MantisSanctum = 15,
        StagCanyon = 16,
        DragonflyMarsh = 17,
        ElderHornetCitadel = 18
    }

    public enum NodeType { PlayerHive, FlowerPatch, EmptyHollow, AllyHive, RivalHive, SharedDepot, EnemyOutpost }

    public enum ThreatType
    {
        AntRaider = 0,
        SpiderAmbusher = 1,
        HornetHunter = 2,
        RivalColony = 3,
        WaxBorer = 4,
        HornetBoss = 5,
        OrchidMantisMiniBoss = 6,
        StagBeetleMiniBoss = 7,
        DragonflyMiniBoss = 8,
        EnemyStrongholdGarrison = 9,
        HiveLarvaRaider = 10,
        AntQueenBoss = 11,
        SpiderQueenBoss = 12,
        BeetleSoldier = 13,
        MantisSoldier = 14
    }

    public enum BattleKind
    {
        InsideHiveDefense = 0,
        WildForestSkirmish = 1,
        TerritorySiege = 2
    }

    public enum SquadState
    {
        IdleAtHive = 0,
        MovingToTarget = 1,
        DoingTask = 2,
        ReturningHome = 3,
        InCombat = 4,
        Snared = 5,
        Retreating = 6,
        WaitingOverflow = 7,
        Settling = 8,
        ScoutingWatch = 9
    }

    public enum SquadTask
    {
        Forage = 0,
        Scout = 1,
        Escort = 2,
        GuardHold = 3,
        Settle = 4,
        Reinforce = 5,
        ClearBorer = 6,
        Rally = 7
    }

    public enum BlessingId
    {
        VenomChainBurst = 0,
        WaxShieldPollen = 1,
        AssassinCritReset = 2,
        ThornCarapace = 3,
        SwiftForager = 4,
        RoyalFrenzy = 5,
        HiveFortress = 6,
        TwinVenomBolt = 7,
        GoldenLarvaBloom = 8
    }

    public enum BlessingSynergySet
    {
        None = 0,
        VenomStrikeSet = 1,   // Độc & Bão Kích (VenomChainBurst, TwinVenomBolt, AssassinCritReset)
        WaxFortressSet = 2,   // Thành Trì Sáp (WaxShieldPollen, ThornCarapace, HiveFortress)
        BloomSwarmSet = 3     // Mùa Hoa Sinh Sôi (SwiftForager, RoyalFrenzy, GoldenLarvaBloom)
    }

    [Serializable]
    public class BlessingSynergyDef
    {
        public BlessingSynergySet set;
        public string nameVi;
        public string bonusDescVi;
        public Color accentColor;
        public int requiredCount = 2;
    }

    [Serializable]
    public class BlessingDef
    {
        public BlessingId id;
        public BlessingSynergySet synergySet;
        public string nameVi;
        public string tagVi;
        public string descVi;
        public Color accentColor;
    }

    public enum GameMode { Campaign = 0, SandboxDeveloped = 1, SandboxFounder = 2, MacroShowcase = 3, EndlessSurvival = 4 }

    public enum WaveHazardType
    {
        None = 0,
        ToxicFog = 1,      // Sương Độc: Địch +15% HP & tự hồi máu, quân ta đánh chậm -10%
        WebStorm = 2,      // Bão Tơ Nhện: Đòn địch làm chậm quân ta & Khiên hồi lâu hơn +3s
        BloodMoon = 3,     // Trăng Máu: Địch dưới 50% máu Cuồng Chiến (+22% tốc đánh), thưởng +1 Dấu
        IronCarapace = 4,  // Vỏ Giáp Đột Biến: Địch giảm 18% sát thương thường (cần Chảy Máu/Chí Mạng)
        AcidRain = 5       // Mưa Axit: Chiến binh ta mất 1 HP mỗi 4.5s (cần Ong Phấn & Khiên!)
    }

    public class WaveHazardDef
    {
        public WaveHazardType type;
        public string nameVi;
        public string shortDescVi;
        public Color badgeColor;
    }

    public struct RoleStats
    {
        public BeeRole role;
        public string nameVi;
        public string shortNameVi;
        public int maxHp;
        public int attack;
        public float attackInterval;
        public float speedMps;
        public int baseCargo;
        public int batchCount;
        public int nectarCost;
        public int pollenCost;
        public float trainSeconds;
        public float attackRange;
        public bool isCombatUnit;
        public MutationId requiredMutation;
        public string specialSkillVi;
        public string roleSummaryVi;
    }

    public struct EnemyCatalogEntry
    {
        public ThreatType type;
        public string nameVi;
        public string tierLabelVi;
        public int baseHp;
        public int baseAttack;
        public float attackInterval;
        public float attackRange;
        public float speedMps;
        public bool isBoss;
        public string specialSkillVi;
        public string counterTipVi;
    }

    public struct RoomDef
    {
        public RoomType type;
        public string nameVi;
        public string shortNameVi;
        public string descVi;
        public int waxCost;
        public int pollenCost;
        public float buildSeconds;
        public int maxPerColony;
        public int minQueenLevel;
        public int minChapter;
        public bool requiresChapter3Cleared;
        public bool fixedRoom;
    }

    public struct MutationDef
    {
        public MutationId id;
        public MutationBranch branch;
        public int tier;
        public MutationId prerequisite;
        public int markCost;
        public int minChapter;
        public string nameVi;
        public string benefitVi;
        public string tradeoffVi;
        public string assetKey;
        public BeeRole unlocksRole;
    }

    public struct NodeDef
    {
        public NodeId id;
        public NodeType type;
        public string nameVi;
        public string descVi;
        public Vector3 worldPos;
        public int maxNectar;
        public int maxPollen;
        public float bloomDuration;
        public float cycleOffset;
        public int minChapter;
        public string flowerPrefabBase;
        public bool hasStronghold;
        public int chapterRegion;
        public string strongholdNameVi;
        public int strongholdHp;
        public int rewardNectar;
        public int rewardPollen;
        public int rewardWax;
        public int rewardMarks;
        public bool sandboxOnly;
        public bool hasBossGuardian;
        public ThreatType bossGuardianType;
        public ThreatType garrisonEnemyType;
    }

    public struct EdgeDef
    {
        public NodeId from;
        public NodeId to;
        public float distanceMeters;
        public bool hasSilkRisk;
        public bool isDetourRoute;
        public bool hasWindRisk;
        public bool isBossEastRoute;
        public bool isWestBypassRoute;
    }

    public struct ResourceGuideEntry
    {
        public ResourceType resource;
        public string nameVi;
        public string roleDescVi;
        public string sourceDescVi;
    }

    public struct ChapterDef
    {
        public int chapter;
        public string titleVi;
        public string storyIntroVi;
        public string epilogueVi;
        public string specialMechanicNameVi;
        public string specialMechanicDescVi;
        public ThreatType finalBossType;
        public NodeId finalBossNode;
        public NodeId[] requiredStrongholds;
        public bool hasMutatedEnemies;
        public bool hasBerserkEnemies;
        public bool hasHardenedCarapace;
        public bool hasToxicWebbing;
    }

    public static class BeeKingDefs
    {
        public const float FlowerCycleSeconds = 210f;
        public const float WildflowerGuaranteeInterval = 80f;
        public const float MaxSegmentMeters = 36f;
        public const float BaseHarvestSeconds = 13f;
        public const float ExtendedHarvestSeconds = 18f;
        public const float BaseScoutSeconds = 6f;
        public const float FastScoutSeconds = 2.5f;
        public const float SettleBuildSeconds = 10f;
        public const float DisengageSeconds = 2f;
        public const float HoldPointWarmupSeconds = 5f;
        public const float ExhaustedRecoverySeconds = 45f;
        public const float RestHealSeconds = 12f;
        public const float BlockadeDurationSeconds = 30f;
        public const float MutationSwapSeconds = 10f;
        public const int MutationSwapPollenCost = 2;
        public const int SettleNectarCost = 10;
        public const int SettlePollenCost = 6;
        public const int SettleWaxCost = 6;
        public const int SettleMinWorkers = 2;
        public const int SettleMinGuards = 1;
        public const int SettleMinScouts = 1;
        public const int MaxRegularBeesPerSquad = 8;
        public const int MaxActiveSquadsPerColony = 6;
        public const int MaxSubColonies = 2;
        public static int MaxSubColoniesForMode(GameMode mode) => (mode == GameMode.SandboxFounder || mode == GameMode.SandboxDeveloped) ? 4 : MaxSubColonies;
        public const int SharedDepotWinNectar = 40;
        public const float QueenLarvaInterval = 38f;
        public const int MaxHiveTiers = 1;
        public const int Tier2WaxCost = 10;
        public const float TierVerticalSpacing = 14.5f;
        public const float BaseVisionRadius = 11.5f;
        public const float ScoutRevealRadius = 12.8f;

        static int cachedLayoutKey = int.MinValue;
        static readonly Dictionary<NodeId, Vector3> cachedLayout = new Dictionary<NodeId, Vector3>();

        public static bool IsSandboxMode(GameMode mode) => mode == GameMode.SandboxFounder || mode == GameMode.SandboxDeveloped;
        public static bool IsEndlessMode(GameMode mode) => mode == GameMode.EndlessSurvival;

        // Randomized 360° Multi-Directional Radial Layout centered around MotherHive at (0, 0, 0)!
        // Ch1 focuses threats in 1-2 directions; Ch2-3 expand to 2-3 directions; Ch4-6 & huge Sandbox surround 360°!
        public static Vector3 GetNodeWorldPos(NodeId id, int chapter) => GetNodeWorldPos(id, chapter, 0, GameMode.Campaign);

        public static Vector3 GetNodeWorldPos(NodeId id, int chapter, int layoutSeed, GameMode mode)
        {
            int ch = Mathf.Clamp(chapter, 1, 6);
            int effSeed = layoutSeed != 0 ? layoutSeed : (104729 + ch * 7919);
            int key = (effSeed * 397) ^ (ch * 31) ^ ((int)mode * 17);
            if (cachedLayoutKey != key || cachedLayout.Count == 0)
            {
                BuildRadialMapLayout(ch, effSeed, mode);
                cachedLayoutKey = key;
            }
            return cachedLayout.TryGetValue(id, out var pos) ? pos : Vector3.zero;
        }

        static void BuildRadialMapLayout(int ch, int seed, GameMode mode)
        {
            cachedLayout.Clear();
            bool sandbox = IsSandboxMode(mode);
            float scale = sandbox ? 1.50f : 1.0f;
            float aspectZ = sandbox ? 0.78f : 0.72f;
            var rng = new System.Random(seed ^ (ch * 131071) ^ ((int)mode * 49999));

            // MotherHive is ALWAYS at the center of the world so threats radiate around it!
            cachedLayout[NodeId.MotherHive] = Vector3.zero;

            // Seeded random base bearing + guaranteed 60° compass shift per chapter so every chapter & seed is completely distinct!
            var seedRng = new System.Random(seed);
            float baseBearing = (float)(seedRng.NextDouble() * Mathf.PI * 2.0) + (ch - 1) * 1.0472f;
            float Jitter(float amp) => (float)((rng.NextDouble() * 2.0 - 1.0) * amp);

            // Angular span grows with chapter: Ch1 focuses early nodes on 1-2 sectors (~125°), Ch2-3 on ~240°, Ch4-6 & Sandbox full 360°!
            float earlyArc = sandbox ? Mathf.PI * 2.0f : (ch == 1 ? 2.15f : ch == 2 ? 3.4f : ch == 3 ? 4.5f : Mathf.PI * 2.0f);

            // Ring 1 (Inner perimeter around MotherHive): Wildflower & AntOutpost (+ SunlitOrchard in Sandbox)
            PlaceRadial(NodeId.Wildflower, baseBearing + earlyArc * 0.14f + Jitter(0.22f), (9.4f + Jitter(0.8f)) * scale, aspectZ);
            PlaceRadial(NodeId.AntOutpost, baseBearing + earlyArc * 0.56f + Jitter(0.24f), (12.2f + Jitter(0.9f)) * scale, aspectZ);

            // Ring 2 (Mid perimeter: multi-directional expansion)
            NodeId[] midNodes = { NodeId.PumpkinTrellis, NodeId.CrossroadsHollow, NodeId.DitchHollow, NodeId.PomeloOrchard, NodeId.LonganGrove };
            for (int i = 0; i < midNodes.Length; i++)
            {
                float frac = (i + 0.5f) / midNodes.Length;
                float ang = baseBearing + (sandbox || ch >= 4 ? frac * Mathf.PI * 2f : (frac - 0.15f) * Mathf.Min(Mathf.PI * 2f, earlyArc + 1.4f)) + Jitter(0.26f);
                float rad = (15.6f + (i % 2) * 2.4f + Jitter(1.4f)) * scale;
                PlaceRadial(midNodes[i], ang, rad, aspectZ);
            }

            // Ring 3 (Outer multi-front strongholds & allies all around 360°)
            NodeId[] outerNodes = { NodeId.RivalHive, NodeId.BeetleFortress, NodeId.AllyHive, NodeId.LycheeGarden, NodeId.SharedDepot };
            for (int i = 0; i < outerNodes.Length; i++)
            {
                float ang = baseBearing + 0.35f + (i / (float)outerNodes.Length) * Mathf.PI * 2f + Jitter(0.24f);
                float rad = (22.0f + (i == 4 ? 2.8f : (i % 2) * 1.8f) + Jitter(1.4f)) * scale;
                PlaceRadial(outerNodes[i], ang, rad, aspectZ);
            }

            // Extra Huge Sandbox ("Sa Bàn Khởi Nguyên") wilderness & 4 Boss Stronghold Domains across all 4 quadrants!
            PlaceRadial(NodeId.SunlitOrchard, baseBearing + Mathf.PI * 1.25f + Jitter(0.25f), 11.2f * scale, aspectZ);
            PlaceRadial(NodeId.DeepHollow, baseBearing + Mathf.PI * 1.75f + Jitter(0.25f), 17.5f * scale, aspectZ);
            PlaceRadial(NodeId.MantisSanctum, baseBearing + 0.25f + Jitter(0.20f), 26.8f * scale, aspectZ);
            PlaceRadial(NodeId.StagCanyon, baseBearing + Mathf.PI * 0.5f + 0.25f + Jitter(0.20f), 27.2f * scale, aspectZ);
            PlaceRadial(NodeId.DragonflyMarsh, baseBearing + Mathf.PI + 0.25f + Jitter(0.20f), 27.6f * scale, aspectZ);
            PlaceRadial(NodeId.ElderHornetCitadel, baseBearing + Mathf.PI * 1.5f + 0.25f + Jitter(0.20f), 29.5f * scale, aspectZ);

            // Clean repulsion relaxation pass so NO two nodes ever overlap visually!
            float minSep = sandbox ? 8.8f : 6.4f;
            var keys = new List<NodeId>(cachedLayout.Keys);
            for (int iter = 0; iter < 14; iter++)
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    if (keys[i] == NodeId.MotherHive) continue;
                    for (int j = 0; j < keys.Count; j++)
                    {
                        if (i == j) continue;
                        Vector3 pi = cachedLayout[keys[i]];
                        Vector3 pj = cachedLayout[keys[j]];
                        Vector3 diff = pi - pj;
                        diff.y = 0f;
                        float d = diff.magnitude;
                        float req = keys[j] == NodeId.MotherHive ? (sandbox ? 11.8f : 9.6f) : minSep;
                        if (d < req)
                        {
                            Vector3 dir = d > 0.01f ? diff / d : new Vector3(Mathf.Cos(i * 1.3f), 0f, Mathf.Sin(i * 1.3f));
                            float push = (req - d) * (keys[j] == NodeId.MotherHive ? 1.0f : 0.55f);
                            cachedLayout[keys[i]] = pi + dir * push;
                        }
                    }
                }
            }
        }

        static void PlaceRadial(NodeId id, float angleRad, float radius, float aspectZ)
        {
            cachedLayout[id] = new Vector3(Mathf.Cos(angleRad) * radius, 0f, Mathf.Sin(angleRad) * radius * aspectZ);
        }

        public static readonly Dictionary<int, ChapterDef> Chapters = new Dictionary<int, ChapterDef>
        {
            {
                1, new ChapterDef
                {
                    chapter = 1,
                    titleVi = "Chương 1 · Phấn Hoa Thức Tỉnh",
                    storyIntroVi = "Nguồn nước ô nhiễm khiến cả khu rừng đột biến mất trí. Nhờ phấn Hoa Tinh Khiết khôi phục ý thức, hãy làm chủ Đột Biến & Viện Quân Sự để khởi đầu hành trình cứu Cây Cổ Thụ!",
                    epilogueVi = "Kiến Chúa đã bình tâm sau cơn điên loạn, vùng rìa rừng dần xanh trở lại! Đàn ong đã thành thạo Đột Biến lẫn Viện Quân Sự và sẵn sàng lập Tổ Con giữa Đêm Rừng Tơ (Chương 2)!",
                    specialMechanicNameVi = "Đột Biến & Viện Quân Sự",
                    specialMechanicDescVi = "Săn Boss Phụ lấy Dấu Thích Nghi, xây Viện Chuyển Dạng mở Loài Ong Mới và xây Viện Quân Sự nâng chất lượng toàn quân!",
                    finalBossType = ThreatType.AntQueenBoss,
                    finalBossNode = NodeId.AntOutpost,
                    requiredStrongholds = new[] { NodeId.AntOutpost, NodeId.CrossroadsHollow }
                }
            },
            {
                2, new ChapterDef
                {
                    chapter = 2,
                    titleVi = "Chương 2 · Đêm Tơ & Tách Đàn",
                    storyIntroVi = "Đàn ong tiến vào Đêm Rừng Tơ với 4 Dấu Thích Nghi. Xây Buồng Chúa Non, đánh chiếm Hốc Cây để lập Tổ Con tự phát triển & hỗ trợ thủ nhà!",
                    epilogueVi = "Tổ Con đầu tiên đã đứng vững giữa màn đêm và lưới tơ độc đã tan! Ánh đom đóm soi sáng lối lên Đồi Nhãn Nhiễm Độc (Chương 3)!",
                    specialMechanicNameVi = "Tách Đàn Lập Tổ Con & Đêm Tơ Độc",
                    specialMechanicDescVi = "Mở khóa Buồng Chúa Non lập Tổ Con tự phát triển, chia sẻ tài nguyên & chi viện bay thủ nhà giữa màn đêm tơ độc!",
                    finalBossType = ThreatType.SpiderQueenBoss,
                    finalBossNode = NodeId.CrossroadsHollow,
                    requiredStrongholds = new[] { NodeId.AntOutpost, NodeId.CrossroadsHollow, NodeId.LonganGrove, NodeId.RivalHive },
                    hasToxicWebbing = true
                }
            },
            {
                3, new ChapterDef
                {
                    chapter = 3,
                    titleVi = "Chương 3 · Đồi Nhãn Nhiễm Độc",
                    storyIntroVi = "Côn trùng trên Đồi Nhãn đột biến nặng (+15% HP & tự hồi máu). Kết hợp Tổ Con, Viện Quân Sự và Ong Nhổ Độc khắc chế bầy quái hồi máu!",
                    epilogueVi = "Đồi Nhãn đã ngừng phát tán độc tố và bắt đầu đâm chồi mới! Con đường vào Hẻm Núi Cuồng Nộ (Chương 4) đã mở!",
                    specialMechanicNameVi = "Quái Đột Biến Tự Hồi Máu",
                    specialMechanicDescVi = "Quái đột biến +15% HP & tự hồi máu — dùng Ong Nhổ Độc Chảy Máu, Tổ Con và nâng cấp Viện Quân Sự để áp đảo!",
                    finalBossType = ThreatType.OrchidMantisMiniBoss,
                    finalBossNode = NodeId.LonganGrove,
                    requiredStrongholds = new[] { NodeId.AntOutpost, NodeId.CrossroadsHollow, NodeId.RivalHive, NodeId.BeetleFortress },
                    hasMutatedEnemies = true
                }
            },
            {
                4, new ChapterDef
                {
                    chapter = 4,
                    titleVi = "Chương 4 · Hẻm Núi Cuồng Nộ 360°",
                    storyIntroVi = "Dòng nước đục chảy quanh 4 phía khiến bầy quái hóa Cuồng Chiến khi mất máu! Hãy dùng Ong Chúa Non lập Tổ Con, phá 4 ổ độc rồi bình định Chuồn Chuồn Bão Ngọc!",
                    epilogueVi = "Cơn bão cuồng nộ trong hẻm núi đã dịu xuống! Phía trước là Đêm Bão Vách Giáp Sắt (Chương 5), cửa ngõ dẫn tới Cây Cổ Thụ!",
                    specialMechanicNameVi = "Cuồng Chiến & Lập Tổ Con (360°)",
                    specialMechanicDescVi = "Địch dưới 50% máu nổi điên (+22% tốc đánh) và tập kích đa hướng — lập Tổ Con giữ vững mặt trận!",
                    finalBossType = ThreatType.DragonflyMiniBoss,
                    finalBossNode = NodeId.RivalHive,
                    requiredStrongholds = new[] { NodeId.AntOutpost, NodeId.CrossroadsHollow, NodeId.LonganGrove, NodeId.BeetleFortress },
                    hasMutatedEnemies = true,
                    hasBerserkEnemies = true
                }
            },
            {
                5, new ChapterDef
                {
                    chapter = 5,
                    titleVi = "Chương 5 · Đêm Bão Vách Giáp Sắt",
                    storyIntroVi = "Đêm gió bão lạnh giá gần nguồn độc làm lớp vỏ côn trùng hóa Giáp Chitin cứng cáp! Hãy nâng Viện Quân Sự Cấp 2, phối hợp Chảy Máu & Chí Mạng xuyên giáp phá đường tới Cây Cổ Thụ!",
                    epilogueVi = "Vách đá bão đêm đã lặng gió, bóng dáng Cây Cổ Thụ Rừng Già héo úa đã hiện ra trước mắt! Trận chiến tái sinh cuối cùng (Chương 6) bắt đầu!",
                    specialMechanicNameVi = "Map Đêm · Giáp Chitin & Tinh Nhuệ C5",
                    specialMechanicDescVi = "Địch mang Giáp Chitin giảm 14% đòn thường — khắc chế bằng Chảy Máu, Chí Mạng & Viện Quân Sự Cấp 2!",
                    finalBossType = ThreatType.StagBeetleMiniBoss,
                    finalBossNode = NodeId.BeetleFortress,
                    requiredStrongholds = new[] { NodeId.AntOutpost, NodeId.CrossroadsHollow, NodeId.LonganGrove, NodeId.RivalHive },
                    hasHardenedCarapace = true
                }
            },
            {
                6, new ChapterDef
                {
                    chapter = 6,
                    titleVi = "Chương 6 · Lõi Cây Cổ Thụ Rừng Già",
                    storyIntroVi = "Cây Cổ Thụ Rừng Già đang héo dần giữa 5 ổ độc cuối cùng và Chúa Vò Vẽ mất trí! Hãy dốc toàn quân tinh nhuệ thanh tẩy khu rừng để dâng Giọt Mật Tinh Khiết vào Lõi Cây Cổ Thụ!",
                    epilogueVi = "GIỌT MẬT TINH KHIẾT ĐÃ THẤM VÀO LÕI CÂY CỔ THỤ! Cây già bừng nở muôn hoa, tỏa phấn vàng thanh tẩy dòng nước và toàn khu rừng — côn trùng trở lại bình yên đón Mùa Hoa mới!",
                    specialMechanicNameVi = "Uy Áp Đế Vương & Sấm Sét Choáng Toàn Sân",
                    specialMechanicDescVi = "Chúa Vò Vẽ càng mạnh & nhiều máu khi quân ta quá đông! Hãy tối ưu Đột Biến, Thẻ Phước Lành, Viện Quân Sự và bật Che Đàn tránh đòn Choáng 1.5s toàn sân!",
                    finalBossType = ThreatType.HornetBoss,
                    finalBossNode = NodeId.LycheeGarden,
                    requiredStrongholds = new[] { NodeId.AntOutpost, NodeId.CrossroadsHollow, NodeId.LonganGrove, NodeId.RivalHive, NodeId.BeetleFortress },
                    hasMutatedEnemies = true,
                    hasBerserkEnemies = true,
                    hasHardenedCarapace = true
                }
            }
        };

        public static ChapterDef GetChapterDef(int ch) => Chapters[Mathf.Clamp(ch, 1, 6)];

        public static bool IsNightChapter(int chapter) => chapter == 2 || chapter == 5 || chapter == 6;

        // Roguelike Pollen Blessing cap per map: Endless up to all 9 cards; Ch1-3 max 4 cards; Ch4-6 & Sandbox max 5 cards
        public static int MaxBlessingsForChapter(int chapter, GameMode mode)
            => IsEndlessMode(mode) ? 9 : (IsSandboxMode(mode) ? 5 : (chapter >= 4 ? 5 : 4));

        public static readonly Dictionary<WaveHazardType, WaveHazardDef> WaveHazards = new Dictionary<WaveHazardType, WaveHazardDef>
        {
            { WaveHazardType.None, new WaveHazardDef { type = WaveHazardType.None, nameVi = "Trời Quang", shortDescVi = "Không có hiệu ứng bất lợi.", badgeColor = new Color(0.45f, 0.85f, 0.50f) } },
            { WaveHazardType.ToxicFog, new WaveHazardDef { type = WaveHazardType.ToxicFog, nameVi = "Sương Độc Nghẹt Thở", shortDescVi = "Địch +15% HP & tự hồi máu · Quân ta đánh chậm 10%!", badgeColor = new Color(0.56f, 0.28f, 0.82f) } },
            { WaveHazardType.WebStorm, new WaveHazardDef { type = WaveHazardType.WebStorm, nameVi = "Bão Tơ Nhện Đêm", shortDescVi = "Đòn địch bắn tơ làm chậm · Khiên hồi lâu hơn +3s!", badgeColor = new Color(0.76f, 0.82f, 0.92f) } },
            { WaveHazardType.BloodMoon, new WaveHazardDef { type = WaveHazardType.BloodMoon, nameVi = "Trăng Máu Cuồng Nộ", shortDescVi = "Địch dưới 50% HP đánh nhanh +22% (Thưởng thêm +1 Dấu)!", badgeColor = new Color(0.95f, 0.24f, 0.24f) } },
            { WaveHazardType.IronCarapace, new WaveHazardDef { type = WaveHazardType.IronCarapace, nameVi = "Vỏ Giáp Đột Biến", shortDescVi = "Địch giảm 18% ST thường — dùng Chảy Máu & Chí Mạng xuyên giáp!", badgeColor = new Color(0.92f, 0.62f, 0.22f) } },
            { WaveHazardType.AcidRain, new WaveHazardDef { type = WaveHazardType.AcidRain, nameVi = "Mưa Axit Xói Mòn", shortDescVi = "Chiến binh mất 1 HP mỗi 4.5s — rất cần Ong Phấn hồi máu!", badgeColor = new Color(0.32f, 0.92f, 0.42f) } }
        };

        public static void ComputePerformanceRank(bool isEndless, int waveOrChapter, int score, out string grade, out Color gradeColor, out string verdictVi)
        {
            if (isEndless)
            {
                if (waveOrChapter >= 25 || score >= 9000) { grade = "SS"; gradeColor = new Color(1.00f, 0.88f, 0.34f); verdictVi = "HUYỀN THOẠI ĐẾ CHẾ MÙA HOA!"; return; }
                if (waveOrChapter >= 15 || score >= 5200) { grade = "S";  gradeColor = new Color(1.00f, 0.78f, 0.22f); verdictVi = "BẬC THẦY CHIẾN THUẬT PHÒNG THỦ!"; return; }
                if (waveOrChapter >= 10 || score >= 3000) { grade = "A";  gradeColor = new Color(0.38f, 0.92f, 0.56f); verdictVi = "CHỈ HUY XUẤT SẮC VƯỢT BÃO ĐỘC!"; return; }
                if (waveOrChapter >= 5  || score >= 1400) { grade = "B";  gradeColor = new Color(0.42f, 0.82f, 0.96f); verdictVi = "VỮNG VÀNG GIỮ TỔ — THỬ BUILD MỚI!"; return; }
                grade = "C"; gradeColor = new Color(0.84f, 0.62f, 0.44f); verdictVi = "KHỞI ĐẦU KIÊN CƯỜNG — TÁCH ĐÀN SỚM HƠN NHÉ!";
                return;
            }
            if (score >= 4600) { grade = "SS"; gradeColor = new Color(1.00f, 0.88f, 0.34f); verdictVi = "TOÀN THẮNG HOÀN HẢO · HUYỀN THOẠI!"; return; }
            if (score >= 3400) { grade = "S";  gradeColor = new Color(1.00f, 0.78f, 0.22f); verdictVi = "CHIẾN THẮNG SẮC BÉN · ĐỈNH CAO!"; return; }
            if (score >= 2400) { grade = "A";  gradeColor = new Color(0.38f, 0.92f, 0.56f); verdictVi = "CHỈ HUY TÀI TÌNH · RẤT TỐT!"; return; }
            if (score >= 1500) { grade = "B";  gradeColor = new Color(0.42f, 0.82f, 0.96f); verdictVi = "HOÀN THÀNH SỨ MỆNH VỮNG VÀNG!"; return; }
            grade = "C"; gradeColor = new Color(0.84f, 0.62f, 0.44f); verdictVi = "VƯỢT QUA GIAN KHÓ — NÂNG VIỆN QUÂN SỰ ĐỂ ĐẠT HẠNG S!";
        }

        public static void GetChapterMapTheme(int chapter, out string titleVi, out Color groundTint, out Color sunColor)
        {
            switch (Mathf.Clamp(chapter, 1, 6))
            {
                case 1: titleVi = "C1 · Rìa Rừng Hoa Tinh Khiết"; groundTint = new Color(0.58f, 0.50f, 0.34f); sunColor = new Color(1f, 0.94f, 0.78f); break;
                case 2: titleVi = "C2 · Đêm Rừng Tơ Ô Nhiễm (Map Đêm)"; groundTint = new Color(0.18f, 0.25f, 0.38f); sunColor = new Color(0.56f, 0.72f, 1.0f); break;
                case 3: titleVi = "C3 · Đồi Nhãn Nhiễm Độc"; groundTint = new Color(0.44f, 0.49f, 0.36f); sunColor = new Color(0.98f, 0.92f, 0.78f); break;
                case 4: titleVi = "C4 · Hẻm Núi Cuồng Nộ"; groundTint = new Color(0.56f, 0.42f, 0.30f); sunColor = new Color(1f, 0.84f, 0.64f); break;
                case 5: titleVi = "C5 · Đêm Bão Vách Giáp Sắt (Map Đêm)"; groundTint = new Color(0.16f, 0.23f, 0.35f); sunColor = new Color(0.52f, 0.68f, 0.98f); break;
                default: titleVi = "C6 · Đêm Lõi Cây Cổ Thụ (Map Đêm)"; groundTint = new Color(0.14f, 0.21f, 0.34f); sunColor = new Color(0.50f, 0.68f, 0.98f); break;
            }
        }

        public static readonly Vector2Int[] HexAxial = MakeHexGrid();

        static Vector2Int[] MakeHexGrid()
        {
            var list = new List<Vector2Int> { Vector2Int.zero };
            var dirs = new[]
            {
                new Vector2Int(-1, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1),
                new Vector2Int(1, -1), new Vector2Int(1, 0), new Vector2Int(0, 1)
            };
            for (int r = 1; r <= 2; r++)
            {
                var a = new Vector2Int(r, 0);
                foreach (var d in dirs)
                {
                    for (int j = 0; j < r; j++)
                    {
                        list.Add(a);
                        a += d;
                    }
                }
            }
            return list.ToArray();
        }

        public static Vector2 HexWorldPos(int cellIndex)
        {
            var p = HexAxial[Mathf.Clamp(cellIndex, 0, HexAxial.Length - 1)];
            return new Vector2(1.425f * p.x, 1.64545f * (p.y + 0.5f * p.x));
        }

        // Both Hive Tiers (Tầng 1 & Tầng 2) share the EXACT same authentic 19-cell hexagonal TrunkSection layout!
        public static Vector2 TierCellWorldPos(int tier, int cellIndex)
        {
            int t = Mathf.Clamp(tier, 1, MaxHiveTiers);
            Vector2 hex = HexWorldPos(cellIndex);
            return new Vector2(hex.x, hex.y - (t - 1) * TierVerticalSpacing);
        }

        public static bool AreHexAdjacent(int a, int b)
        {
            var d = HexAxial[Mathf.Clamp(a, 0, 18)] - HexAxial[Mathf.Clamp(b, 0, 18)];
            return Mathf.Max(Mathf.Abs(d.x), Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.x + d.y))) == 1;
        }

        public static int OpenCellsForQueenLevel(int level) => level <= 1 ? 13 : (level == 2 ? 16 : 19);
        public static int OpenCellsForSubTierLevel(int level) => level <= 1 ? 7 : (level == 2 ? 12 : 19);
        public static int PopCapForQueenLevel(int level) => level <= 1 ? 26 : (level == 2 ? 42 : 64);
        public static int GetQuartersCapacity(BeeRole role, int roomLevel = 1) =>
            (role == BeeRole.Scout || role == BeeRole.ArmorTank ? 4 : 6) + (roomLevel > 1 ? 2 : 0);

        public static readonly BeeRole[] CombatRoles =
        {
            BeeRole.Guard,
            BeeRole.VenomSpitter,
            BeeRole.ArmorTank,
            BeeRole.WindAssassin,
            BeeRole.PollenMage
        };

        public static readonly BeeRole[] AllAssignableQuartersRoles =
        {
            BeeRole.Worker,
            BeeRole.Scout,
            BeeRole.Guard,
            BeeRole.VenomSpitter,
            BeeRole.ArmorTank,
            BeeRole.WindAssassin,
            BeeRole.PollenMage
        };

        public static int GetDailySeedForDate(DateTime utcDate, out string dateKey)
        {
            dateKey = utcDate.ToString("dd/MM/yyyy");
            int ymd = utcDate.Year * 10000 + utcDate.Month * 100 + utcDate.Day;
            unchecked
            {
                int h = ymd * 1103515245 + 12345;
                h ^= (h >> 16);
                return Mathf.Abs(h == int.MinValue ? 777777 : h) % 899999 + 100000;
            }
        }

        public static int GetTodayDailySeed(out string dateKey) => GetDailySeedForDate(DateTime.UtcNow, out dateKey);

        public static readonly Dictionary<BlessingSynergySet, BlessingSynergyDef> BlessingSynergies = new Dictionary<BlessingSynergySet, BlessingSynergyDef>
        {
            {
                BlessingSynergySet.VenomStrikeSet, new BlessingSynergyDef
                {
                    set = BlessingSynergySet.VenomStrikeSet,
                    nameVi = "Bộ Độc & Bão Kích",
                    bonusDescVi = "Kích hoạt (2+ thẻ): +1 ST Chảy Máu/Độc & +4% Chí Mạng toàn quân!",
                    accentColor = new Color(0.28f, 0.94f, 0.72f, 1f),
                    requiredCount = 2
                }
            },
            {
                BlessingSynergySet.WaxFortressSet, new BlessingSynergyDef
                {
                    set = BlessingSynergySet.WaxFortressSet,
                    nameVi = "Bộ Thành Trì Sáp",
                    bonusDescVi = "Kích hoạt (2+ thẻ): Giảm -8% ST nhận vào toàn quân & Lõi Tổ tự hồi +1 HP mỗi 8s!",
                    accentColor = new Color(1.00f, 0.80f, 0.28f, 1f),
                    requiredCount = 2
                }
            },
            {
                BlessingSynergySet.BloomSwarmSet, new BlessingSynergyDef
                {
                    set = BlessingSynergySet.BloomSwarmSet,
                    nameVi = "Bộ Mùa Hoa Sinh Sôi",
                    bonusDescVi = "Kích hoạt (2+ thẻ): Thắng Công Thành hoặc Thủ Wave tặng thêm +1 Ấu Trùng & +4 Mật!",
                    accentColor = new Color(0.56f, 0.94f, 0.42f, 1f),
                    requiredCount = 2
                }
            }
        };

        public static BlessingSynergySet GetBlessingSynergy(BlessingId id) => id switch
        {
            BlessingId.VenomChainBurst or BlessingId.TwinVenomBolt or BlessingId.AssassinCritReset => BlessingSynergySet.VenomStrikeSet,
            BlessingId.WaxShieldPollen or BlessingId.ThornCarapace or BlessingId.HiveFortress => BlessingSynergySet.WaxFortressSet,
            BlessingId.SwiftForager or BlessingId.RoyalFrenzy or BlessingId.GoldenLarvaBloom => BlessingSynergySet.BloomSwarmSet,
            _ => BlessingSynergySet.None
        };

        public static int CountSynergyOwned(List<BlessingId> owned, BlessingSynergySet set)
        {
            if (owned == null || set == BlessingSynergySet.None) return 0;
            int cnt = 0;
            for (int i = 0; i < owned.Count; i++)
                if (GetBlessingSynergy(owned[i]) == set) cnt++;
            return cnt;
        }

        public static bool IsSynergyActive(List<BlessingId> owned, BlessingSynergySet set) =>
            set != BlessingSynergySet.None && CountSynergyOwned(owned, set) >= 2;

        public static int CountActiveSynergies(List<BlessingId> owned)
        {
            int c = 0;
            if (IsSynergyActive(owned, BlessingSynergySet.VenomStrikeSet)) c++;
            if (IsSynergyActive(owned, BlessingSynergySet.WaxFortressSet)) c++;
            if (IsSynergyActive(owned, BlessingSynergySet.BloomSwarmSet)) c++;
            return c;
        }

        public static readonly Dictionary<BlessingId, BlessingDef> Blessings = new Dictionary<BlessingId, BlessingDef>
        {
            {
                BlessingId.VenomChainBurst, new BlessingDef
                {
                    id = BlessingId.VenomChainBurst, nameVi = "Nọc Độc Dây Chuyền", tagVi = "ĐỘC TỐ · AOE",
                    descVi = "Địch chết khi đang bị Chảy Máu sẽ nổ gây 4 ST lan & nhiễm Chảy Máu 2.5s cho tối đa 2 địch gần!",
                    accentColor = new Color(0.28f, 0.90f, 0.44f, 1f)
                }
            },
            {
                BlessingId.WaxShieldPollen, new BlessingDef
                {
                    id = BlessingId.WaxShieldPollen, nameVi = "Phấn Hoa Giáp Sáp", tagVi = "PHẤN HOA · KHIÊN",
                    descVi = "Bom Ong Phấn hồi máu kèm tạo Khiên Sáp giảm 25% sát thương nhận vào trong 3 giây cho đồng minh!",
                    accentColor = new Color(1.00f, 0.84f, 0.30f, 1f)
                }
            },
            {
                BlessingId.AssassinCritReset, new BlessingDef
                {
                    id = BlessingId.AssassinCritReset, nameVi = "Sát Thủ Liên Hoàn", tagVi = "CHÍ MẠNG · TỐC ĐÁNH",
                    descVi = "Tăng +5% tỉ lệ Chí Mạng toàn quân; mỗi đòn Chí Mạng giảm 25% thời gian chờ đòn tiếp theo!",
                    accentColor = new Color(0.32f, 0.90f, 1.00f, 1f)
                }
            },
            {
                BlessingId.ThornCarapace, new BlessingDef
                {
                    id = BlessingId.ThornCarapace, nameVi = "Giáp Gai Phản Đòn", tagVi = "PHÒNG THỦ · PHẢN ST",
                    descVi = "Thiết Giáp & Vệ Binh phản lại 2 sát thương chuẩn mỗi khi bị địch cận chiến đánh trúng!",
                    accentColor = new Color(0.95f, 0.52f, 0.24f, 1f)
                }
            },
            {
                BlessingId.SwiftForager, new BlessingDef
                {
                    id = BlessingId.SwiftForager, nameVi = "Thợ Mật Thần Tốc", tagVi = "KINH TẾ · BAY NHANH",
                    descVi = "Ong Thợ & Trinh Sát bay nhanh hơn +20%, chở thêm +1 Mật/Phấn mỗi chuyến & miễn nhiễm bẫy tơ!",
                    accentColor = new Color(0.42f, 0.86f, 0.48f, 1f)
                }
            },
            {
                BlessingId.RoyalFrenzy, new BlessingDef
                {
                    id = BlessingId.RoyalFrenzy, nameVi = "Phấn Hoa Cuồng Nhiệt", tagVi = "LẬT KÈO · SINH TỒN",
                    descVi = "Khi chiến binh ta tụt dưới 40% máu, lập tức hồi +2 HP & tăng +20% tốc đánh trong 3.5 giây (1 lần/trận)!",
                    accentColor = new Color(0.96f, 0.36f, 0.32f, 1f)
                }
            },
            {
                BlessingId.HiveFortress, new BlessingDef
                {
                    id = BlessingId.HiveFortress, nameVi = "Lõi Tổ Kim Cương", tagVi = "THỦ TỔ · BỀN BỈ",
                    descVi = "Tăng ngay +24 HP tối đa & hồi +24 HP cho Lõi Tổ, đồng thời +12% ATK toàn quân khi thủ trong tổ!",
                    accentColor = new Color(0.98f, 0.76f, 0.26f, 1f)
                }
            },
            {
                BlessingId.TwinVenomBolt, new BlessingDef
                {
                    id = BlessingId.TwinVenomBolt, nameVi = "Độc Châm Song Tiễn", tagVi = "TẦM XA · SONG TIỄN",
                    descVi = "Ong Nhổ Độc có 25% xác suất bắn thêm 1 tia nọc độc thứ 2 (75% ST) vào kẻ địch kế cận!",
                    accentColor = new Color(0.24f, 0.88f, 0.70f, 1f)
                }
            },
            {
                BlessingId.GoldenLarvaBloom, new BlessingDef
                {
                    id = BlessingId.GoldenLarvaBloom, nameVi = "Mùa Hoa Sinh Nở", tagVi = "TĂNG QUÂN · TỨC THÌ",
                    descVi = "Giảm 12% thời gian đẻ ấu trùng suốt chương này, đồng thời nhận ngay +1 Ấu Trùng & +8 Mật vào Tổ Mẹ!",
                    accentColor = new Color(1.00f, 0.72f, 0.82f, 1f)
                }
            }
        };

        public static readonly Dictionary<ResourceType, ResourceGuideEntry> ResourceGuide = new Dictionary<ResourceType, ResourceGuideEntry>
        {
            { ResourceType.Nectar, new ResourceGuideEntry { resource = ResourceType.Nectar, nameVi = "Mật Hoa Tinh Khiết (Nectar)", roleDescVi = "Dòng mật quý dùng để ấp ấu trùng, ép Sáp Ong, nâng Buồng Chúa và tích lũy dâng vào Lõi Cây Cổ Thụ Rừng Già.", sourceDescVi = "Cử Ong Thợ thu hoạch từ Hoa Tinh Khiết, Vườn Nhãn, Vườn Bưởi, Vườn Vải hoặc thanh tẩy ổ độc." } },
            { ResourceType.Pollen, new ResourceGuideEntry { resource = ResourceType.Pollen, nameVi = "Phấn Hoa Thức Tỉnh (Pollen)", roleDescVi = "Phấn hoa thanh tẩy giúp đàn ong giữ vững ý thức, tuyển chiến binh (Vệ Binh, Nhổ Độc, Ong Đột Biến) và ấp Chúa Non.", sourceDescVi = "Giàn Bí Vàng (32 Phấn/đợt), Bãi Hoa Tinh Khiết, hoặc thưởng diệt Boss Phụ & thanh tẩy Ổ Độc." } },
            { ResourceType.Wax, new ResourceGuideEntry { resource = ResourceType.Wax, nameVi = "Sáp Ong (Beeswax)", roleDescVi = "Vật liệu xây buồng chức năng tinh gọn trong tổ 1 tầng, nâng cấp chất lượng phòng và dựng Tổ Con tiến sâu vào rừng già.", sourceDescVi = "Ép 4 Mật -> 2 Sáp tại Xưởng Sáp trong tổ, hoặc nhận từ Rương Nhiệm Vụ & Chiến Thắng." } },
            { ResourceType.AdaptationMarks, new ResourceGuideEntry { resource = ResourceType.AdaptationMarks, nameVi = "Dấu Thích Nghi (Marks)", roleDescVi = "Tinh chất đột biến quý hiếm dùng cho CẢ HAI: mở khóa Loài Ong Mới tại Viện Chuyển Dạng VÀ nâng cấp chất lượng quân (kể cả hồi máu Ong Phấn) tại Viện Quân Sự!", sourceDescVi = "Chương 1 khởi đầu 0 Dấu — săn Boss Phụ tuần tra (+1 Dấu) hoặc thanh tẩy Ổ Độc! Chương 2–4 khởi đầu 1 Dấu, Chương 5–6 khởi đầu 2 Dấu." } }
        };

        public static readonly Dictionary<BeeRole, RoleStats> Roles = new Dictionary<BeeRole, RoleStats>
        {
            {
                BeeRole.Worker, new RoleStats
                {
                    role = BeeRole.Worker, nameVi = "Ong Thợ", shortNameVi = "Thợ",
                    maxHp = 8, attack = 1, attackInterval = 2.2f, speedMps = 3.2f, baseCargo = 2,
                    batchCount = 2, nectarCost = 4, pollenCost = 2, trainSeconds = 18f, attackRange = 0.85f,
                    isCombatUnit = false, requiredMutation = MutationId.None,
                    specialSkillVi = "Tự động thu hoạch Mật/Phấn về Kho Lương & xây dựng buồng tổ (không ra chiến trường).",
                    roleSummaryVi = "Xương sống kinh tế của vương quốc ong."
                }
            },
            {
                BeeRole.Scout, new RoleStats
                {
                    role = BeeRole.Scout, nameVi = "Ong Trinh Sát", shortNameVi = "Trinh Sát",
                    maxHp = 8, attack = 2, attackInterval = 1.9f, speedMps = 5.5f, baseCargo = 0,
                    batchCount = 1, nectarCost = 3, pollenCost = 2, trainSeconds = 18f, attackRange = 0.95f,
                    isCombatUnit = false, requiredMutation = MutationId.None,
                    specialSkillVi = "Bay cực nhanh 5.5 m/s phá sương mù bản đồ, tìm kho mật ẩn (+8M +4P) & báo động tập kích.",
                    roleSummaryVi = "Đôi mắt tốc độ cao dẫn đường cho cả đàn."
                }
            },
            {
                BeeRole.Guard, new RoleStats
                {
                    role = BeeRole.Guard, nameVi = "Ong Vệ Binh", shortNameVi = "Vệ Binh",
                    maxHp = 20, attack = 3, attackInterval = 1.95f, speedMps = 3.2f, baseCargo = 0,
                    batchCount = 2, nectarCost = 6, pollenCost = 4, trainSeconds = 26f, attackRange = 1.05f,
                    isCombatUnit = true, requiredMutation = MutationId.None,
                    specialSkillVi = "Tuyến đầu cận chiến (20 HP · 3 ST): Lao chích theo nhịp rồi giật lùi giữ vị trí. Kích hoạt Che Đàn giảm 60% sát thương.",
                    roleSummaryVi = "Tuyến đầu cận chiến bền bỉ bảo vệ tổ & công thành."
                }
            },
            {
                BeeRole.YoungQueen, new RoleStats
                {
                    role = BeeRole.YoungQueen, nameVi = "Chúa Non", shortNameVi = "Chúa Non",
                    maxHp = 26, attack = 0, attackInterval = 2.5f, speedMps = 2.8f, baseCargo = 0,
                    batchCount = 1, nectarCost = 10, pollenCost = 6, trainSeconds = 22f, attackRange = 0.8f,
                    isCombatUnit = false, requiredMutation = MutationId.None,
                    specialSkillVi = "Dẫn đoàn tách đàn lập Tổ Con TỰ PHÁT TRIỂN (tự xây, tự tuyển quân & chia sẻ tài nguyên + quân sự về Tổ Mẹ)!",
                    roleSummaryVi = "Mở rộng đế chế tự động sinh tài nguyên & quân chi viện."
                }
            },
            {
                BeeRole.VenomSpitter, new RoleStats
                {
                    role = BeeRole.VenomSpitter, nameVi = "Ong Nhổ Độc", shortNameVi = "Nhổ Độc",
                    maxHp = 14, attack = 5, attackInterval = 2.15f, speedMps = 3.3f, baseCargo = 0,
                    batchCount = 2, nectarCost = 6, pollenCost = 6, trainSeconds = 24f, attackRange = 5.0f,
                    isCombatUnit = true, requiredMutation = MutationId.None,
                    specialSkillVi = "Phun giọt nọc độc tầm xa (5.0m) làm chậm địch 35% & gây CHẢY MÁU (-2 ST/s trong 4.2s)!",
                    roleSummaryVi = "Xạ thủ tầm xa gây độc, làm chậm & chảy máu chủ lực."
                }
            },
            {
                BeeRole.ArmorTank, new RoleStats
                {
                    role = BeeRole.ArmorTank, nameVi = "Ong Thiết Giáp", shortNameVi = "Thiết Giáp",
                    maxHp = 42, attack = 4, attackInterval = 2.35f, speedMps = 2.6f, baseCargo = 0,
                    batchCount = 1, nectarCost = 8, pollenCost = 6, trainSeconds = 28f, attackRange = 1.00f,
                    isCombatUnit = true, requiredMutation = MutationId.WaxArmor,
                    specialSkillVi = "Giáp Lá Cà Tuyến Đầu (42 HP · 4 ST · 1.0m): Hút đòn kết liễu che cho Vệ Binh & Sát Thủ, giảm 35% sát thương nhận vào & phản 1 ST!",
                    roleSummaryVi = "Khiên sống cận chiến 42 HP mở khóa qua Đột Biến [Giáp Sáp]."
                }
            },
            {
                BeeRole.WindAssassin, new RoleStats
                {
                    role = BeeRole.WindAssassin, nameVi = "Ong Sát Thủ Gió", shortNameVi = "Sát Thủ",
                    maxHp = 13, attack = 10, attackInterval = 1.48f, speedMps = 5.2f, baseCargo = 0,
                    batchCount = 2, nectarCost = 7, pollenCost = 7, trainSeconds = 24f, attackRange = 1.80f,
                    isCombatUnit = true, requiredMutation = MutationId.WindWings,
                    specialSkillVi = "Sát Thương Cực Đại · Máu Giấy (13 HP · 10 ST): Đứng sau hàng Thiết Giáp chém gió tầm 1.8m, 35% chí mạng 1.8×!",
                    roleSummaryVi = "Chủ lực sát thương máu giấy tầm 1.8m sau hàng tank."
                }
            },
            {
                BeeRole.PollenMage, new RoleStats
                {
                    role = BeeRole.PollenMage, nameVi = "Ong Pháp Sư Phấn", shortNameVi = "Pháp Sư",
                    maxHp = 17, attack = 3, attackInterval = 2.50f, speedMps = 3.0f, baseCargo = 0,
                    batchCount = 1, nectarCost = 7, pollenCost = 8, trainSeconds = 26f, attackRange = 7.00f,
                    isCombatUnit = true, requiredMutation = MutationId.LargePollenBasket,
                    specialSkillVi = "Bom Bụi Phấn Tầm Xa (7.0m · ném mỗi 2.5s): Ưu tiên ném vào đồng minh ít máu nhất, nổ bụi phấn hồi +5 HP (nâng thêm tại Viện Quân Sự) & buff NHIỆT HUYẾT kèm sát thương nhẹ lên địch!",
                    roleSummaryVi = "Hỗ trợ ném bom phấn mỗi 2.5s (+5 HP) tầm xa 7.0m & buff Nhiệt Huyết."
                }
            }
        };

        public static readonly Dictionary<ThreatType, EnemyCatalogEntry> Enemies = new Dictionary<ThreatType, EnemyCatalogEntry>
        {
            {
                ThreatType.AntRaider, new EnemyCatalogEntry
                {
                    type = ThreatType.AntRaider, nameVi = "Kiến Lửa Đột Kích", tierLabelVi = "Lính Thường · C1",
                    baseHp = 40, baseAttack = 3, attackInterval = 2.15f, attackRange = 1.0f, speedMps = 1.85f, isBoss = false,
                    specialSkillVi = "Lao vào cắn giữ tuyến; nếu tổ hết ong lính sẽ diệt ong thợ rồi phá tổ cướp ấu trùng.",
                    counterTipVi = "Luôn giữ Ong Thiết Giáp / Vệ Binh trong tổ để chặn đầu."
                }
            },
            {
                ThreatType.SpiderAmbusher, new EnemyCatalogEntry
                {
                    type = ThreatType.SpiderAmbusher, nameVi = "Nhện Rừng Tơ Độc", tierLabelVi = "Lính Tinh Nhuệ · C2",
                    baseHp = 58, baseAttack = 5, attackInterval = 2.25f, attackRange = 2.8f, speedMps = 2.0f, isBoss = false,
                    specialSkillVi = "Bắn tia tơ độc tầm trung làm chậm & trói chân đội ong thiếu hộ tống.",
                    counterTipVi = "Dùng Ong Thiết Giáp chắn tuyến đầu cho Ong Sát Thủ Gió đứng sau chém."
                }
            },
            {
                ThreatType.HornetHunter, new EnemyCatalogEntry
                {
                    type = ThreatType.HornetHunter, nameVi = "Vò Vẽ Thợ Săn", tierLabelVi = "Lính Không Chiến · C3",
                    baseHp = 60, baseAttack = 5, attackInterval = 2.10f, attackRange = 1.25f, speedMps = 2.65f, isBoss = false,
                    specialSkillVi = "Bay cơ động áp sát tiêu diệt hàng xạ thủ & tuần tra các vườn hoa lớn.",
                    counterTipVi = "Kích hoạt Che Đàn đúng nhịp và dùng Pháp Sư Phấn buff Nhiệt Huyết."
                }
            },
            {
                ThreatType.RivalColony, new EnemyCatalogEntry
                {
                    type = ThreatType.RivalColony, nameVi = "Chiến Binh Ong Rừng", tierLabelVi = "Lính Tinh Nhuệ · C4",
                    baseHp = 68, baseAttack = 6, attackInterval = 2.00f, attackRange = 1.15f, speedMps = 2.75f, isBoss = false,
                    specialSkillVi = "Hội đồng đông đúc, tấn công nhanh và chủ động mở tập kích đa hướng.",
                    counterTipVi = "Kèm theo Ong Pháp Sư Phấn buff Nhiệt Huyết và gửi Tiếp Viện liên tục."
                }
            },
            {
                ThreatType.WaxBorer, new EnemyCatalogEntry
                {
                    type = ThreatType.WaxBorer, nameVi = "Bọ Phá Sáp", tierLabelVi = "Kẻ Phá Hoại Trong Tổ",
                    baseHp = 50, baseAttack = 4, attackInterval = 2.4f, attackRange = 0.9f, speedMps = 1.4f, isBoss = false,
                    specialSkillVi = "Gặm nứt tường sáp gây đình trệ sản xuất trong tổ nếu không diệt kịp.",
                    counterTipVi = "Cử Ong Thợ dọn sạch ngay khi phát hiện vết nứt sáp trong tổ."
                }
            },
            {
                ThreatType.OrchidMantisMiniBoss, new EnemyCatalogEntry
                {
                    type = ThreatType.OrchidMantisMiniBoss, nameVi = "Boss: Bọ Ngựa Phong Lan", tierLabelVi = "BOSS · Rừng Hoang",
                    baseHp = 225, baseAttack = 10, attackInterval = 2.00f, attackRange = 1.45f, speedMps = 2.20f, isBoss = true,
                    specialSkillVi = "ÁM SÁT HẬU TUYẾN: Tốc biến thẳng ra sau lưng đội hình ong (ưu tiên Ong Phấn & Ong Nhổ Độc) tung song trảm chữ X chí mạng!",
                    counterTipVi = "Đặt Vệ Binh / Thiết Giáp bọc hậu bảo vệ Pháp Sư Phấn và bật Che Đàn khi thấy dấu đỏ xuất hiện phía sau!"
                }
            },
            {
                ThreatType.StagBeetleMiniBoss, new EnemyCatalogEntry
                {
                    type = ThreatType.StagBeetleMiniBoss, nameVi = "Boss: Bọ Cánh Cứng Sừng Thép", tierLabelVi = "BOSS · Thiết Giáp",
                    baseHp = 270, baseAttack = 10, attackInterval = 2.25f, attackRange = 1.35f, speedMps = 1.80f, isBoss = true,
                    specialSkillVi = "XUNG PHONG ĐỊA CHẤN: Lao thẳng về phía trước đẩy lùi toàn bộ quân cản đường rồi dậm đất nứt địa chấn làm CHOÁNG 1.25s + dựng giáp giảm 50% ST!",
                    counterTipVi = "Dùng Ong Nhổ Độc gây Chảy Máu xuyên giáp kết hợp Sát Thủ Gió đánh sau lưng Thiết Giáp."
                }
            },
            {
                ThreatType.DragonflyMiniBoss, new EnemyCatalogEntry
                {
                    type = ThreatType.DragonflyMiniBoss, nameVi = "Boss: Chuồn Chuồn Bão Ngọc", tierLabelVi = "BOSS · Không Chiến",
                    baseHp = 230, baseAttack = 10, attackInterval = 1.80f, attackRange = 3.2f, speedMps = 3.15f, isBoss = true,
                    specialSkillVi = "LOẠN VŨ CHÉM XOÁY: Lướt vào giữa đàn ong tung 3 luồng gió chém xoáy 360° đẩy văng và phóng loạt 5 phi tiêu gió ngọc!",
                    counterTipVi = "Bật Che Đàn đúng nhịp & dùng Pháp Sư Phấn ném bom hồi máu đồng loạt!"
                }
            },
            {
                ThreatType.HornetBoss, new EnemyCatalogEntry
                {
                    type = ThreatType.HornetBoss, nameVi = "Đại Boss: Chúa Vò Vẽ Hoàng Kim", tierLabelVi = "ĐẠI BOSS · Siêu Cấp",
                    baseHp = 380, baseAttack = 12, attackInterval = 1.90f, attackRange = 1.60f, speedMps = 2.55f, isBoss = true,
                    specialSkillVi = "UY ÁP ĐẾ VƯƠNG (Quân ta càng đông, Boss càng nhiều máu & mạnh hơn!) · LÔI ĐÌNH ĐẾ VƯƠNG (Sát thương & CHOÁNG TOÀN SÂN 1.5s) · BÃO ĐỘC & ĐỘC CHÂM THIÊN GIÁNG!",
                    counterTipVi = "Đừng spam số lượng thô! Tối ưu Đột Biến, Thẻ Phước Lành, Viện Quân Sự C4–5 và bật Che Đàn ngay khi thấy cảnh báo Lôi Đình Toàn Sân!"
                }
            },
            {
                ThreatType.AntQueenBoss, new EnemyCatalogEntry
                {
                    type = ThreatType.AntQueenBoss, nameVi = "Trùm C1: Kiến Chúa Đại Đàn", tierLabelVi = "TRÙM CUỐI · Chương 1",
                    baseHp = 230, baseAttack = 8, attackInterval = 2.10f, attackRange = 1.35f, speedMps = 1.65f, isBoss = true,
                    specialSkillVi = "HIỆU LỆNH ĐẠI ĐÀN: Liên tục triệu hồi từng đợt Kiến Lửa cuồng nhiệt (+3–4 con mỗi nhịp) tràn ngập chiến trường kèm sóng Pheromone & phun axit hỗ trợ!",
                    counterTipVi = "Dồn sát thương diệt Kiến Chúa thật nhanh bằng Sát Thủ Gió & Nhổ Độc trước khi đàn kiến con áp đảo!"
                }
            },
            {
                ThreatType.SpiderQueenBoss, new EnemyCatalogEntry
                {
                    type = ThreatType.SpiderQueenBoss, nameVi = "Trùm C2: Nhện Chúa Tơ Độc", tierLabelVi = "TRÙM CUỐI · Chương 2",
                    baseHp = 250, baseAttack = 9, attackInterval = 2.05f, attackRange = 3.10f, speedMps = 1.90f, isBoss = true,
                    specialSkillVi = "PHUN NỌC & BẮN TƠ ĐỘC: Bắn mạng nhện diện rộng (3.6m) làm chậm sâu 4.2s kết hợp nhả vũng nọc axit & loạt cầu độc ăn mòn từ xa!",
                    counterTipVi = "Dùng Sát Thủ Gió áp sát nhanh và Pháp Sư Phấn đứng xa ném Bom Phấn hồi máu liên tục!"
                }
            },
            {
                ThreatType.BeetleSoldier, new EnemyCatalogEntry
                {
                    type = ThreatType.BeetleSoldier, nameVi = "Bọ Cánh Cứng Hộ Vệ", tierLabelVi = "Lính Thiết Giáp · C5",
                    baseHp = 66, baseAttack = 5, attackInterval = 2.30f, attackRange = 1.15f, speedMps = 1.75f, isBoss = false,
                    specialSkillVi = "Vỏ giáp cứng cáp chuyên thủ Pháo Đài Bọ Cánh Cứng & Hẻm Núi Bọ Sừng.",
                    counterTipVi = "Dùng Ong Nhổ Độc gây Chảy Máu xuyên giáp và Sát Thủ Gió chí mạng!"
                }
            },
            {
                ThreatType.MantisSoldier, new EnemyCatalogEntry
                {
                    type = ThreatType.MantisSoldier, nameVi = "Bọ Ngựa Săn Mồi", tierLabelVi = "Lính Sát Thủ · Đơn Mục Tiêu",
                    baseHp = 56, baseAttack = 20, attackInterval = 2.75f, attackRange = 1.35f, speedMps = 2.35f, isBoss = false,
                    specialSkillVi = "CHÉM KẾT LIỄU ĐƠN MỤC TIÊU (20 ST): Một nhát chém sát thương cực mạnh lên mục tiêu đơn lẻ nếu không có Ong Thiết Giáp chắn đòn!",
                    counterTipVi = "Bắt buộc cho Ong Thiết Giáp (-35% ST) đứng tuyến đầu hút đòn kết liễu!"
                }
            },
            {
                ThreatType.EnemyStrongholdGarrison, new EnemyCatalogEntry
                {
                    type = ThreatType.EnemyStrongholdGarrison, nameVi = "Lõi Ổ Địch Phòng Thủ", tierLabelVi = "PHÁO ĐÀI CÔNG THÀNH",
                    baseHp = 190, baseAttack = 7, attackInterval = 8.0f, attackRange = 6.0f, speedMps = 0f, isBoss = true,
                    specialSkillVi = "BÁO ĐỘNG & PHÁO AXIT (Hồi 8.5s): Triệu hồi tiếp viện hộ vệ + bắn pháo axit có vòng cảnh báo đỏ!",
                    counterTipVi = "Gửi quân Tiếp Viện liên tục để ép vỡ Lõi Ổ Địch trước khi lính hộ vệ ra quá đông."
                }
            }
        };

        public static readonly Dictionary<RoomType, RoomDef> Rooms = new Dictionary<RoomType, RoomDef>
        {
            { RoomType.Empty, new RoomDef { type = RoomType.Empty, nameVi = "Ô Sáp Trống", shortNameVi = "", descVi = "Chạm trực tiếp vào ô sáp trống để xây dựng buồng chức năng hoặc Ô Ở Đàn Ong.", waxCost = 0, pollenCost = 0, buildSeconds = 0, maxPerColony = 57, minQueenLevel = 1, minChapter = 1, fixedRoom = false } },
            { RoomType.QueenChamber, new RoomDef { type = RoomType.QueenChamber, nameVi = "Buồng Chúa", shortNameVi = "Chúa", descVi = "Trung tâm tổ 1 tầng: sinh ấu trùng định kỳ & nâng cấp mở thêm ô xây dựng và sức chứa quân.", waxCost = 0, pollenCost = 0, buildSeconds = 0, maxPerColony = 1, minQueenLevel = 1, minChapter = 1, fixedRoom = true } },
            { RoomType.WaxWorkshop, new RoomDef { type = RoomType.WaxWorkshop, nameVi = "Xưởng Sáp", shortNameVi = "Sáp", descVi = "Chuyên ép 4 Mật thành 2 Sáp Ong dùng xây dựng & nâng cấp tổ.", waxCost = 0, pollenCost = 0, buildSeconds = 0, maxPerColony = 2, minQueenLevel = 1, minChapter = 1, fixedRoom = false } },
            { RoomType.BroodChamber, new RoomDef { type = RoomType.BroodChamber, nameVi = "Buồng Ấu Trùng", shortNameVi = "Ấu trùng", descVi = "Chuyên ấp trứng & tuyển giống ong mới.", waxCost = 5, pollenCost = 2, buildSeconds = 12f, maxPerColony = 4, minQueenLevel = 1, minChapter = 1 } },
            { RoomType.HoneyPollenStorage, new RoomDef { type = RoomType.HoneyPollenStorage, nameVi = "Kho Lương", shortNameVi = "Kho", descVi = "Kho Mật & Phấn để Ong Thợ thật bay ra thu hoạch mang về tự động.", waxCost = 6, pollenCost = 0, buildSeconds = 16f, maxPerColony = 3, minQueenLevel = 1, minChapter = 1 } },
            { RoomType.DanceFloor, new RoomDef { type = RoomType.DanceFloor, nameVi = "Sàn Vũ Điệu", shortNameVi = "Vũ điệu", descVi = "Ghim tuyến bay cố định cho đội hỗn hợp kèm Vệ Binh hộ tống.", waxCost = 6, pollenCost = 3, buildSeconds = 15f, maxPerColony = 1, minQueenLevel = 1, minChapter = 2 } },
            { RoomType.GuardStation, new RoomDef { type = RoomType.GuardStation, nameVi = "Viện Quân Sự", shortNameVi = "Quân sự", descVi = "Nâng chất lượng toàn quân (Cấp 1–5): Sát thương, Giáp/HP, Tốc đánh + Chí mạng & Hồi máu/Chảy máu!", waxCost = 8, pollenCost = 4, buildSeconds = 18f, maxPerColony = 2, minQueenLevel = 1, minChapter = 1 } },
            { RoomType.MutationInstitute, new RoomDef { type = RoomType.MutationInstitute, nameVi = "Viện Chuyển Dạng", shortNameVi = "Viện", descVi = "Bắt buộc xây trước để nghiên cứu Đột Biến sinh loài Ong Chiến Đấu mới (Thiết Giáp, Sát Thủ, Pháp Sư)!", waxCost = 9, pollenCost = 8, buildSeconds = 20f, maxPerColony = 1, minQueenLevel = 1, minChapter = 1 } },
            { RoomType.YoungQueenChamber, new RoomDef { type = RoomType.YoungQueenChamber, nameVi = "Buồng Chúa Non", shortNameVi = "Chúa non", descVi = "Mở khóa từ Chương 2! Ấp 1 Chúa Non để lập Tổ Con tự phát triển, chia sẻ tài nguyên & hỗ trợ thủ nhà.", waxCost = 9, pollenCost = 6, buildSeconds = 16f, maxPerColony = 1, minQueenLevel = 1, minChapter = 2 } },
            { RoomType.BeeQuarters, new RoomDef { type = RoomType.BeeQuarters, nameVi = "Ô Ở Đàn Ong", shortNameVi = "Ô ở", descVi = "Phân loài ong sinh sống (Thợ / Vệ Binh / Nhổ Độc / Sát Thủ / Pháp Sư tối đa 6; Trinh Sát / Thiết Giáp tối đa 4).", waxCost = 4, pollenCost = 0, buildSeconds = 10f, maxPerColony = 18, minQueenLevel = 1, minChapter = 1 } },
            { RoomType.HealingChamber, new RoomDef { type = RoomType.HealingChamber, nameVi = "Buồng Trị Thương", shortNameVi = "Trị thương", descVi = "Hồi máu nhanh (1.6 HP/s) cho tới 6 ong bị thương từ chiến trường về.", waxCost = 5, pollenCost = 4, buildSeconds = 14f, maxPerColony = 3, minQueenLevel = 1, minChapter = 1 } }
        };

        public static readonly Dictionary<MutationId, MutationDef> Mutations = new Dictionary<MutationId, MutationDef>
        {
            { MutationId.LargePollenBasket, new MutationDef { id = MutationId.LargePollenBasket, branch = MutationBranch.Foraging, tier = 1, markCost = 1, minChapter = 1, nameVi = "Giỏ Phấn Lớn", benefitVi = "Thợ mang 3 Phấn + MỞ KHÓA [Ong Pháp Sư Phấn] (Hồi máu & đánh xa)!", tradeoffVi = "Tốc độ chở phấn giảm 15%. Mật giữ tải cơ bản.", assetKey = "LargePollenBasket", unlocksRole = BeeRole.PollenMage } },
            { MutationId.ExpandedHoneyCrop, new MutationDef { id = MutationId.ExpandedHoneyCrop, branch = MutationBranch.Foraging, tier = 1, markCost = 1, minChapter = 1, nameVi = "Diều Mật Rộng", benefitVi = "Thợ mang 3 Mật thay vì 2.", tradeoffVi = "Thời gian hút mật tăng từ 6s lên 9s.", assetKey = "ExpandedHoneyCrop", unlocksRole = BeeRole.Worker } },
            { MutationId.SilkPollen, new MutationDef { id = MutationId.SilkPollen, branch = MutationBranch.Foraging, tier = 2, prerequisite = MutationId.LargePollenBasket, markCost = 2, minChapter = 4, nameVi = "Phấn Bám Tơ", benefitVi = "Chuyến giao >=6 Phấn nhận thêm +2 Phấn tại kho.", tradeoffVi = "Giảm 10% tốc độ đội. Tối đa 1 lần thưởng/chuyến.", assetKey = "SilkPollen", unlocksRole = BeeRole.Worker } },

            { MutationId.WindWings, new MutationDef { id = MutationId.WindWings, branch = MutationBranch.Flight, tier = 1, markCost = 1, minChapter = 1, nameVi = "Cánh Gió", benefitVi = "Tốc độ tăng 25% + MỞ KHÓA [Ong Sát Thủ Gió] (Chí mạng cực nhanh)!", tradeoffVi = "Lúc về có hàng tốc độ giảm 10%.", assetKey = "WindWings", unlocksRole = BeeRole.WindAssassin } },
            { MutationId.MistAntennae, new MutationDef { id = MutationId.MistAntennae, branch = MutationBranch.Flight, tier = 1, markCost = 1, minChapter = 2, nameVi = "Râu Sương", benefitVi = "Trinh sát dò trong 2s và lộ cảnh báo nút kế bên.", tradeoffVi = "Cần Trinh sát; tải tối đa cả đội giảm 2.", assetKey = "MistAntennae", unlocksRole = BeeRole.Worker } },
            { MutationId.DurableWings, new MutationDef { id = MutationId.DurableWings, branch = MutationBranch.Flight, tier = 2, prerequisite = MutationId.WindWings, markCost = 2, minChapter = 4, nameVi = "Cánh Bền", benefitVi = "Vượt 1 xung gió mỗi chuyến không bị chậm.", tradeoffVi = "Đổi hướng 1 lần sẽ mất hiệu ứng cho phần chuyến còn lại.", assetKey = "DurableWings", unlocksRole = BeeRole.Worker } },

            { MutationId.WaxArmor, new MutationDef { id = MutationId.WaxArmor, branch = MutationBranch.Defense, tier = 1, markCost = 1, minChapter = 1, nameVi = "Giáp Sáp", benefitVi = "Vệ Binh giảm 25% sát thương + MỞ KHÓA [Ong Thiết Giáp] (46 HP phản đòn)!", tradeoffVi = "Tốc độ Vệ Binh giảm từ 3.2 xuống 2.6 m/s.", assetKey = "WaxArmor", unlocksRole = BeeRole.ArmorTank } },
            { MutationId.VibrationWings, new MutationDef { id = MutationId.VibrationWings, branch = MutationBranch.Defense, tier = 1, markCost = 1, minChapter = 2, nameVi = "Cánh Rung", benefitVi = "Khi Che đàn, làm chậm nhịp đánh kế của địch 1s (Boss 0.5s).", tradeoffVi = "Hồi Che đàn tăng từ 18s lên 24s.", assetKey = "VibrationWings", unlocksRole = BeeRole.Worker } },
            { MutationId.PollenShield, new MutationDef { id = MutationId.PollenShield, branch = MutationBranch.Defense, tier = 2, prerequisite = MutationId.WaxArmor, markCost = 2, minChapter = 4, nameVi = "Khiên Phấn", benefitVi = "Lần đầu HP đội <50%, nhận lá chắn 8 HP trong 4s.", tradeoffVi = "1 lần mỗi giao tranh. Chỉ hồi lại sau khi về tổ.", assetKey = "PollenShield", unlocksRole = BeeRole.Worker } }
        };

        public static readonly Dictionary<NodeId, NodeDef> Nodes = new Dictionary<NodeId, NodeDef>
        {
            { NodeId.MotherHive, new NodeDef { id = NodeId.MotherHive, type = NodeType.PlayerHive, nameVi = "Hốc Nhãn Mẹ", descVi = "Tổ mẹ 1 tầng tinh gọn trung tâm vương quốc trong thân nhãn cổ thụ — tập trung nâng chất lượng & phòng thủ đa hướng!", worldPos = Vector3.zero, minChapter = 1, chapterRegion = 1 } },
            { NodeId.Wildflower, new NodeDef { id = NodeId.Wildflower, type = NodeType.FlowerPatch, nameVi = "Bãi Hoa Tinh Khiết", descVi = "Loài hoa quý có phấn vàng khôi phục ý thức cho đàn ong, hồi đều >=6 Mật & 3 Phấn mỗi 80s.", worldPos = new Vector3(8.5f, 0f, -3.5f), maxNectar = 20, maxPollen = 10, bloomDuration = 180f, cycleOffset = 0f, minChapter = 1, flowerPrefabBase = "Wildflower", chapterRegion = 1 } },
            { NodeId.AntOutpost, new NodeDef { id = NodeId.AntOutpost, type = NodeType.EnemyOutpost, nameVi = "Ổ Kiến Lửa", descVi = "Căn cứ của đàn Kiến Lửa (chuyên sinh Kiến Lửa & Kiến Chúa Đại Đàn).", worldPos = new Vector3(9.5f, 0f, 4.8f), minChapter = 1, chapterRegion = 1, hasStronghold = true, strongholdNameVi = "Ổ Kiến Lửa Gốc Nhãn", strongholdHp = 155, rewardNectar = 9, rewardPollen = 6, rewardWax = 4, rewardMarks = 1, hasBossGuardian = true, bossGuardianType = ThreatType.AntQueenBoss, garrisonEnemyType = ThreatType.AntRaider } },

            { NodeId.PumpkinTrellis, new NodeDef { id = NodeId.PumpkinTrellis, type = NodeType.FlowerPatch, nameVi = "Giàn Bí Vàng", descVi = "Giàu Phấn (26 Phấn, 8 Mật) trong 120s mỗi chu kỳ.", worldPos = new Vector3(-4.5f, 0f, 11.2f), maxNectar = 8, maxPollen = 26, bloomDuration = 120f, cycleOffset = 0f, minChapter = 2, flowerPrefabBase = "Pumpkin", chapterRegion = 2 } },
            { NodeId.CrossroadsHollow, new NodeDef { id = NodeId.CrossroadsHollow, type = NodeType.EmptyHollow, nameVi = "Sào Huyệt Nhện Ngã Ba", descVi = "Hốc chiến lược bị đàn Nhện Rừng Tơ Độc chiếm giữ (chuyên sinh Nhện & Nhện Chúa).", worldPos = new Vector3(13.8f, 0f, 8.8f), minChapter = 2, chapterRegion = 2, hasStronghold = true, strongholdNameVi = "Sào Huyệt Nhện Ngã Ba", strongholdHp = 215, rewardNectar = 11, rewardPollen = 8, rewardWax = 5, rewardMarks = 1, hasBossGuardian = true, bossGuardianType = ThreatType.SpiderQueenBoss, garrisonEnemyType = ThreatType.SpiderAmbusher } },
            { NodeId.LonganGrove, new NodeDef { id = NodeId.LonganGrove, type = NodeType.FlowerPatch, nameVi = "Đồn Vò Vẽ Vườn Nhãn", descVi = "38 Mật và 14 Phấn mỗi đợt nở 90s. Đàn Vò Vẽ Thợ Săn canh giữ!", worldPos = new Vector3(16.5f, 0f, -5.2f), maxNectar = 38, maxPollen = 14, bloomDuration = 90f, cycleOffset = 0f, minChapter = 3, flowerPrefabBase = "Longan", chapterRegion = 3, hasStronghold = true, strongholdNameVi = "Đồn Vò Vẽ Vườn Nhãn", strongholdHp = 230, rewardNectar = 12, rewardPollen = 9, rewardWax = 6, rewardMarks = 1, hasBossGuardian = true, bossGuardianType = ThreatType.OrchidMantisMiniBoss, garrisonEnemyType = ThreatType.HornetHunter } },

            { NodeId.DitchHollow, new NodeDef { id = NodeId.DitchHollow, type = NodeType.EmptyHollow, nameVi = "Hốc Ven Mương", descVi = "Hốc cây mát bên dòng suối nhỏ đang bị Kiến Mương chiếm đóng — đánh chiếm để lập Tổ Con!", worldPos = new Vector3(-13.0f, 0f, -6.5f), minChapter = 3, chapterRegion = 3, hasStronghold = true, strongholdNameVi = "Ổ Kiến Mương Sâu", strongholdHp = 185, rewardNectar = 10, rewardPollen = 7, rewardWax = 5, rewardMarks = 1, garrisonEnemyType = ThreatType.AntRaider } },
            { NodeId.PomeloOrchard, new NodeDef { id = NodeId.PomeloOrchard, type = NodeType.FlowerPatch, nameVi = "Vườn Bưởi Sương", descVi = "30 Mật và 20 Phấn mỗi đợt 90s, nở lệch Vườn Nhãn 60s.", worldPos = new Vector3(-4.5f, 0f, -12.8f), maxNectar = 30, maxPollen = 20, bloomDuration = 90f, cycleOffset = 60f, minChapter = 4, flowerPrefabBase = "Pomelo", chapterRegion = 4 } },
            { NodeId.RivalHive, new NodeDef { id = NodeId.RivalHive, type = NodeType.RivalHive, nameVi = "Thành Trì Ong Rừng", descVi = "Đàn Chiến Binh Ong Rừng hung dữ thường mở tập kích đa hướng!", worldPos = new Vector3(-14.5f, 0f, 9.5f), minChapter = 4, chapterRegion = 4, hasStronghold = true, strongholdNameVi = "Thành Trì Ong Rừng", strongholdHp = 275, rewardNectar = 14, rewardPollen = 10, rewardWax = 7, rewardMarks = 2, hasBossGuardian = true, bossGuardianType = ThreatType.DragonflyMiniBoss, garrisonEnemyType = ThreatType.RivalColony } },

            { NodeId.BeetleFortress, new NodeDef { id = NodeId.BeetleFortress, type = NodeType.EnemyOutpost, nameVi = "Pháo Đài Bọ Cánh Cứng", descVi = "Pháo đài của đội quân Bọ Cánh Cứng & Đại Tướng Bọ Sừng Thép!", worldPos = new Vector3(14.5f, 0f, -13.5f), minChapter = 5, chapterRegion = 5, hasStronghold = true, strongholdNameVi = "Pháo Đài Bọ Cánh Cứng", strongholdHp = 315, rewardNectar = 16, rewardPollen = 12, rewardWax = 8, rewardMarks = 2, hasBossGuardian = true, bossGuardianType = ThreatType.StagBeetleMiniBoss, garrisonEnemyType = ThreatType.BeetleSoldier } },
            { NodeId.AllyHive, new NodeDef { id = NodeId.AllyHive, type = NodeType.AllyHive, nameVi = "Tổ Bạn Đồng Minh", descVi = "Tổ ong đồng minh bên kia mương. Nhận kiện phấn C5 và tiếp viện C6.", worldPos = new Vector3(-18.0f, 0f, -11.5f), minChapter = 5, chapterRegion = 5 } },

            { NodeId.LycheeGarden, new NodeDef { id = NodeId.LycheeGarden, type = NodeType.FlowerPatch, nameVi = "Cây Cổ Thụ Rừng Già", descVi = "64 Mật và 20 Phấn. Trái tim của khu rừng đang bị Chúa Vò Vẽ nhiễm độc chiếm giữ!", worldPos = new Vector3(21.5f, 0f, 1.5f), maxNectar = 64, maxPollen = 20, bloomDuration = 180f, cycleOffset = 0f, minChapter = 6, flowerPrefabBase = "Lychee", chapterRegion = 6, hasStronghold = true, strongholdNameVi = "Lõi Cây Cổ Thụ Rừng Già", strongholdHp = 380, rewardNectar = 22, rewardPollen = 15, rewardWax = 10, rewardMarks = 3, hasBossGuardian = true, bossGuardianType = ThreatType.HornetBoss, garrisonEnemyType = ThreatType.HornetHunter } },
            { NodeId.SharedDepot, new NodeDef { id = NodeId.SharedDepot, type = NodeType.SharedDepot, nameVi = "Lõi Mật Tái Sinh", descVi = "Nơi dâng Giọt Mật Tinh Khiết giúp Cây Cổ Thụ đơm hoa tỏa phấn cứu cả khu rừng.", worldPos = new Vector3(25.0f, 0f, -4.5f), minChapter = 6, chapterRegion = 6 } },

            // HUGE SANDBOX ("Sa Bàn Khởi Nguyên") EXTRA EXPANSION & MULTI-BOSS DOMAINS!
            { NodeId.SunlitOrchard, new NodeDef { id = NodeId.SunlitOrchard, type = NodeType.FlowerPatch, nameVi = "Thung Lũng Hoa Cúc", descVi = "Vườn hoa hoang rộng lớn nhiều Mật & Phấn ở Sa Bàn Khởi Nguyên.", worldPos = new Vector3(-14f, 0f, 10f), maxNectar = 34, maxPollen = 24, bloomDuration = 160f, cycleOffset = 20f, minChapter = 1, flowerPrefabBase = "Wildflower", chapterRegion = 2, sandboxOnly = true } },
            { NodeId.DeepHollow, new NodeDef { id = NodeId.DeepHollow, type = NodeType.EmptyHollow, nameVi = "Hốc Cổ Thụ Rừng Sâu", descVi = "Hốc cây cổ thụ bị bọ cánh cứng chiếm giữ — đánh chiếm để lập Tổ Con!", worldPos = new Vector3(-16f, 0f, -14f), minChapter = 1, chapterRegion = 3, sandboxOnly = true, hasStronghold = true, strongholdNameVi = "Ổ Bọ Rừng Sâu", strongholdHp = 240, rewardNectar = 18, rewardPollen = 12, rewardWax = 9, rewardMarks = 1, garrisonEnemyType = ThreatType.BeetleSoldier } },
            { NodeId.MantisSanctum, new NodeDef { id = NodeId.MantisSanctum, type = NodeType.EnemyOutpost, nameVi = "Thánh Địa Bọ Ngựa Cổ Đại", descVi = "Sào huyệt đàn Bọ Ngựa Săn Mồi & Boss Bọ Ngựa Phong Lan!", worldPos = new Vector3(32f, 0f, 12f), minChapter = 1, chapterRegion = 4, hasStronghold = true, strongholdNameVi = "Thánh Địa Bọ Ngựa Cổ Đại", strongholdHp = 350, rewardNectar = 28, rewardPollen = 22, rewardWax = 14, rewardMarks = 3, sandboxOnly = true, hasBossGuardian = true, bossGuardianType = ThreatType.OrchidMantisMiniBoss, garrisonEnemyType = ThreatType.MantisSoldier } },
            { NodeId.StagCanyon, new NodeDef { id = NodeId.StagCanyon, type = NodeType.EnemyOutpost, nameVi = "Hẻm Núi Bọ Sừng Thép", descVi = "Pháo đài đá của đàn Bọ Cánh Cứng & Boss Bọ Sừng Thép!", worldPos = new Vector3(-28f, 0f, 18f), minChapter = 1, chapterRegion = 5, hasStronghold = true, strongholdNameVi = "Hẻm Núi Bọ Sừng Thép", strongholdHp = 400, rewardNectar = 32, rewardPollen = 24, rewardWax = 16, rewardMarks = 3, sandboxOnly = true, hasBossGuardian = true, bossGuardianType = ThreatType.StagBeetleMiniBoss, garrisonEnemyType = ThreatType.BeetleSoldier } },
            { NodeId.DragonflyMarsh, new NodeDef { id = NodeId.DragonflyMarsh, type = NodeType.EnemyOutpost, nameVi = "Đầm Lầy Chuồn Chuồn Bão", descVi = "Lãnh địa Boss Chuồn Chuồn Bão Ngọc & đội Vò Vẽ không chiến!", worldPos = new Vector3(-30f, 0f, -16f), minChapter = 1, chapterRegion = 5, hasStronghold = true, strongholdNameVi = "Đầm Lầy Chuồn Chuồn Bão", strongholdHp = 370, rewardNectar = 30, rewardPollen = 24, rewardWax = 15, rewardMarks = 3, sandboxOnly = true, hasBossGuardian = true, bossGuardianType = ThreatType.DragonflyMiniBoss, garrisonEnemyType = ThreatType.HornetHunter } },
            { NodeId.ElderHornetCitadel, new NodeDef { id = NodeId.ElderHornetCitadel, type = NodeType.EnemyOutpost, nameVi = "Hoàng Thành Đại Chúa Bắp Cày", descVi = "Đại sào huyệt tối thượng của đàn Ong Bắp Cày & Chúa Bắp Cày Hoàng Kim!", worldPos = new Vector3(28f, 0f, -20f), minChapter = 1, chapterRegion = 6, hasStronghold = true, strongholdNameVi = "Hoàng Thành Chúa Bắp Cày", strongholdHp = 510, rewardNectar = 45, rewardPollen = 34, rewardWax = 20, rewardMarks = 5, sandboxOnly = true, hasBossGuardian = true, bossGuardianType = ThreatType.HornetBoss, garrisonEnemyType = ThreatType.HornetHunter } }
        };

        public static readonly EdgeDef[] Edges =
        {
            new EdgeDef { from = NodeId.MotherHive, to = NodeId.Wildflower, distanceMeters = 12f },
            new EdgeDef { from = NodeId.MotherHive, to = NodeId.AntOutpost, distanceMeters = 14f },
            new EdgeDef { from = NodeId.MotherHive, to = NodeId.PumpkinTrellis, distanceMeters = 18f },
            new EdgeDef { from = NodeId.MotherHive, to = NodeId.DitchHollow, distanceMeters = 18f, hasWindRisk = true },
            new EdgeDef { from = NodeId.AntOutpost, to = NodeId.PumpkinTrellis, distanceMeters = 12f },
            new EdgeDef { from = NodeId.Wildflower, to = NodeId.DitchHollow, distanceMeters = 16f, hasWindRisk = true },
            new EdgeDef { from = NodeId.DitchHollow, to = NodeId.PomeloOrchard, distanceMeters = 12f },
            new EdgeDef { from = NodeId.PomeloOrchard, to = NodeId.BeetleFortress, distanceMeters = 12f },
            new EdgeDef { from = NodeId.BeetleFortress, to = NodeId.AllyHive, distanceMeters = 14f },
            new EdgeDef { from = NodeId.DitchHollow, to = NodeId.AllyHive, distanceMeters = 18f },
            new EdgeDef { from = NodeId.PumpkinTrellis, to = NodeId.CrossroadsHollow, distanceMeters = 16f, hasSilkRisk = true },
            new EdgeDef { from = NodeId.PumpkinTrellis, to = NodeId.CrossroadsHollow, distanceMeters = 22f, isDetourRoute = true },
            new EdgeDef { from = NodeId.CrossroadsHollow, to = NodeId.LonganGrove, distanceMeters = 12f },
            new EdgeDef { from = NodeId.CrossroadsHollow, to = NodeId.RivalHive, distanceMeters = 14f },
            new EdgeDef { from = NodeId.LonganGrove, to = NodeId.LycheeGarden, distanceMeters = 18f },
            new EdgeDef { from = NodeId.BeetleFortress, to = NodeId.LycheeGarden, distanceMeters = 18f },
            new EdgeDef { from = NodeId.LycheeGarden, to = NodeId.SharedDepot, distanceMeters = 12f, isBossEastRoute = true },
            new EdgeDef { from = NodeId.LycheeGarden, to = NodeId.SharedDepot, distanceMeters = 20f, isWestBypassRoute = true },
            // Sandbox radial ring connections
            new EdgeDef { from = NodeId.MotherHive, to = NodeId.SunlitOrchard, distanceMeters = 16f },
            new EdgeDef { from = NodeId.SunlitOrchard, to = NodeId.DeepHollow, distanceMeters = 16f },
            new EdgeDef { from = NodeId.SunlitOrchard, to = NodeId.StagCanyon, distanceMeters = 20f },
            new EdgeDef { from = NodeId.CrossroadsHollow, to = NodeId.MantisSanctum, distanceMeters = 18f },
            new EdgeDef { from = NodeId.LonganGrove, to = NodeId.MantisSanctum, distanceMeters = 18f },
            new EdgeDef { from = NodeId.RivalHive, to = NodeId.StagCanyon, distanceMeters = 18f },
            new EdgeDef { from = NodeId.DeepHollow, to = NodeId.DragonflyMarsh, distanceMeters = 18f },
            new EdgeDef { from = NodeId.AllyHive, to = NodeId.DragonflyMarsh, distanceMeters = 18f },
            new EdgeDef { from = NodeId.BeetleFortress, to = NodeId.ElderHornetCitadel, distanceMeters = 20f },
            new EdgeDef { from = NodeId.LycheeGarden, to = NodeId.ElderHornetCitadel, distanceMeters = 20f }
        };

        public static string SpecialistName(SpecialistId id) => id switch
        {
            SpecialistId.Lua => "Lụa · Dẫn Đường",
            SpecialistId.HoPhach => "Hổ Phách · Hộ Vệ",
            SpecialistId.Mam => "Mầm · Dưỡng Chúa",
            _ => "Không"
        };

        public static string SpecialistDesc(SpecialistId id) => id switch
        {
            SpecialistId.Lua => "Thêm tuyến vòng qua bẫy tơ nhện.",
            SpecialistId.HoPhach => "Kéo dài Che đàn từ 4s lên 6s.",
            SpecialistId.Mam => "Rút 25% thời gian một hàng ấp được giao.",
            _ => ""
        };

        public static float VisualTimeOverride = -1f;
        public static float VisualDeltaOverride = -1f;
        public static float VisualTime => VisualTimeOverride >= 0f ? VisualTimeOverride : (Application.isPlaying ? Time.time : 0.45f);
        public static float VisualDeltaTime => VisualDeltaOverride >= 0f ? VisualDeltaOverride : (Application.isPlaying ? Time.deltaTime : 0.033f);

        public static void SafeDestroy(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
