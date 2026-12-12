using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BeeKing.Data;

namespace BeeKing.Simulation
{
    public enum CombatVfxKind
    {
        BossSlashRing = 0,
        BeetleShockwave = 1,
        WindVortex = 2,
        StrongholdAlarm = 3,
        AcidMortarTelegraph = 4,
        AcidMortarBlast = 5,
        PollenHealBurst = 6,
        ReinforceArrival = 7,
        CritSpark = 8,
        VenomBeam = 9,
        PollenCloud = 10,
        BleedDrip = 11,
        GlobalStunTelegraph = 12,
        GlobalStunStorm = 13,
        BossImpactPillar = 14,
        StunHalo = 15,
        SpiderWebSnare = 16,
        BossGroundRing = 17,
        AntPheromoneRoar = 18,
        HornetImperialDive = 19
    }

    public sealed class CombatVfxEvent
    {
        public string vfxId;
        public CombatVfxKind kind;
        public Vector2 startPos;
        public Vector2 worldPos;
        public float radius = 2.0f;
        public float age;
        public float duration = 1.0f;
        public Color color = Color.red;
    }

    public sealed class CombatUnitState
    {
        public string unitId;
        public bool isPlayer;
        public bool isStructure;
        public bool isHiveCore;
        public bool startedWounded;
        public bool isRangedEnemy;
        public NodeId sourceColony = NodeId.MotherHive;
        public bool isLentReinforcement;
        public string labelVi;
        public BeeRole beeRole;
        public ThreatType enemyType;
        public Vector2 pos;
        public Vector2 facing = Vector2.right;
        public int hp;
        public int maxHp;
        public int attack;
        public float speed;
        public float attackRange;
        public float attackInterval = 1.95f;
        public float attackCooldown;
        public float hitFlashLeft;
        public float attackAnimLeft;
        public float slowedLeft;
        public float stunLeft;
        public float armorBuffLeft;
        public float bleedLeft;
        public float bleedTickAccum;
        public float fervorLeft;
        public float waxShieldLeft;
        public bool royalFrenzyTriggered;
        public bool isMutated;
        public float mutationRegenAccum;
        public bool carryingLarva;
        public bool isDying;
        public float deathProgress;
        public string targetUnitId;
        public int slotIndex;
        public float strikePhaseTimer;
        public bool strikeDamageApplied;
        public Vector2 strikeStartPos;

        // Active Boss / Stronghold Skill state
        public float skillCooldown = 5.5f;
        public float skillTelegraphLeft;
        public Vector2 skillTargetPos;
        public bool skillTelegraphActive;
        public int garrisonSummonsDone;
        public int bossSkillCycle;
        public int meleeStrikeCount;
        public int bossBaseMaxHp;
        public int bossBaseAttack;
        public int appliedSwarmScaleBees;
    }

    public sealed class CombatProjectileState
    {
        public string projId;
        public bool fromPlayer;
        public bool isVenom;
        public bool isPollenHeal;
        public bool isWindDart;
        public bool isEnemyAcid;
        public Vector2 startPos;
        public Vector2 endPos;
        public float progress;
        public float duration = 0.42f;
        public string targetUnitId;
        public int damage;
    }

    public sealed class DamagePopupEvent
    {
        public Vector2 worldPos;
        public int amount;
        public bool isVenom;
        public bool isBleed;
        public bool isHeal;
        public bool isCrit;
        public string labelOverride;
        public float age;
        public float lifetime = 1.05f;
    }

    public sealed class SwarmBattle
    {
        public string battleId;
        public BattleKind kind;
        public NodeId mapNode;
        public NodeId homeColony;
        public string squadId;
        public string threatId;
        public string titleVi;
        public bool isFinished;
        public bool playerWon;
        public bool wasRetreat;
        public bool silentEmergencyRecall;
        public bool hiveDestroyed;
        public bool larvaeStolenDefeat;
        public bool lootClaimed;
        public bool wasMiniBossVictory;
        public bool grantsBlessingDraft;
        public int rewardNectar, rewardPollen, rewardWax, rewardMarks;
        public int totalFallen, totalSurvivors, totalWoundedSurvivors;
        public readonly Dictionary<BeeRole, int> fallenByRole = new Dictionary<BeeRole, int>();
        public readonly Dictionary<NodeId, Dictionary<BeeRole, int>> fallenByColony = new Dictionary<NodeId, Dictionary<BeeRole, int>>();
        public readonly Dictionary<NodeId, Dictionary<BeeRole, int>> lentByColony = new Dictionary<NodeId, Dictionary<BeeRole, int>>();

        public int GetLentCount(NodeId colonyId, BeeRole role)
        {
            if (isFinished || !lentByColony.TryGetValue(colonyId, out var map) || map == null) return 0;
            return map.TryGetValue(role, out int c) ? c : 0;
        }

        public void AddLentCount(NodeId colonyId, BeeRole role, int count)
        {
            if (count <= 0) return;
            if (!lentByColony.TryGetValue(colonyId, out var map) || map == null)
                lentByColony[colonyId] = map = new Dictionary<BeeRole, int>();
            map[role] = (map.TryGetValue(role, out int cur) ? cur : 0) + count;
        }

        public void RecordFallen(NodeId colonyId, BeeRole role)
        {
            if (!fallenByColony.TryGetValue(colonyId, out var map) || map == null)
                fallenByColony[colonyId] = map = new Dictionary<BeeRole, int>();
            map[role] = (map.TryGetValue(role, out int cur) ? cur : 0) + 1;
        }
        public int stolenLarvaePending;
        public int rescuedLarvae;
        public int larvaeLostEscaped;
        public float elapsedTime;
        public int chapter = 1;
        public float defenseDepthDamageMul = 1f;
        public int defenseDepthTier = 1;

        // Military Institute ("Viện Quân Sự") live combat quality snapshot
        public float playerArmorDmgMul = 1f;
        public float playerCritChanceBonus;
        public int playerPollenHealBonus;
        public float playerFervorDurationBonus;
        public int playerBleedDmgBonus;
        public int playerKillSustainHeal;
        public float playerShieldCdReduction;

        // Roguelike Pollen Blessing live combat flags
        public bool hasVenomChainBurst;
        public bool hasWaxShieldPollen;
        public bool hasAssassinCritReset;
        public bool hasThornCarapace;
        public bool hasRoyalFrenzy;
        public bool hasHiveFortress;
        public bool hasTwinVenomBolt;
        public bool hasVenomSynergy;
        public bool hasFortressSynergy;
        public float fortressRegenAccum;

        // Endless Survival Wave Defense state & Wave Hazard debuff
        public bool isEndlessWave;
        public int endlessWaveNumber;
        public WaveHazardType waveHazard = WaveHazardType.None;
        public float acidRainAccum;

        public float shieldActiveLeft;
        public float shieldCooldown;
        public float venomVolleyCooldown;
        public float retreatTimer = -1f;
        public string activeBossSkillBanner = "";
        public float bossBannerLeft;

        // Track initial home defenders + live reinforcements sent mid-battle so they are NEVER double-counted or cloned!
        public int initialHomeWorkers, initialHomeGuards, initialHomeSpitters, initialHomeTanks, initialHomeAssassins, initialHomeMages;
        public int reinforcedGuards, reinforcedSpitters, reinforcedTanks, reinforcedAssassins, reinforcedMages;

        public readonly List<CombatUnitState> units = new List<CombatUnitState>();
        public readonly List<CombatProjectileState> projectiles = new List<CombatProjectileState>();
        public readonly List<DamagePopupEvent> popups = new List<DamagePopupEvent>();
        public readonly List<CombatVfxEvent> vfxEvents = new List<CombatVfxEvent>();

        public Vector2 targetChamberPos = Vector2.zero;
        public Vector2 queenCorePos = Vector2.zero;
        public Vector2 broodChamberPos = Vector2.zero;
        public Vector2 tunnelExitPos = new Vector2(-3.8f, -3.1f);

        int uid = 1;
        public string NextUid(string p) => $"{battleId}_{p}_{uid++}";

        // Returns the live centroid of active combatants (weighted toward invaders & fighting soldiers) so the camera pans straight to the fight!
        public Vector2 GetCombatFocusPos()
        {
            float wSum = 0f;
            Vector2 wPos = Vector2.zero;
            foreach (var u in units)
            {
                if (u.isDying || u.hp <= 0 || u.isStructure) continue;
                float w = !u.isPlayer ? 1.6f : (BeeKingDefs.Roles[u.beeRole].isCombatUnit ? 1.1f : 0.35f);
                wPos += u.pos * w;
                wSum += w;
            }
            return wSum > 0.01f ? (wPos / wSum) : tunnelExitPos;
        }
    }

    public struct HomeDefenderCounts
    {
        public int workers, guards, spitters, tanks, assassins, mages;
    }

    public sealed class SwarmCombatEngine
    {
        public struct RecalledUnitSpec
        {
            public BeeRole role;
            public int currentHp;
            public int maxHp;
        }

        public readonly List<SwarmBattle> ActiveBattles = new List<SwarmBattle>();
        public event Action<string> OnAudioEvent;
        public event Action<int> OnCombatJuiceEvent; // 0=LightHit, 1=CritHit, 2=BossImpact, 3=VictoryBurst
        public event Action<SwarmBattle> OnBattleEnded;

        int battleCounter = 1;
        float combatHitSfxCooldown;

        public static bool IsBossType(ThreatType t) =>
            t == ThreatType.OrchidMantisMiniBoss || t == ThreatType.StagBeetleMiniBoss ||
            t == ThreatType.DragonflyMiniBoss || t == ThreatType.HornetBoss ||
            t == ThreatType.AntQueenBoss || t == ThreatType.SpiderQueenBoss;

        public SwarmBattle StartBattle(BattleKind kind, NodeId mapNode, NodeId homeColony, SquadData sq, ThreatData threat, ColonyData col, bool isStrongholdSiege, bool isSandbox = false, int chapter = 1, bool spawnBossGuardian = false, ThreatType bossGuardianType = ThreatType.AntQueenBoss, HomeDefenderCounts? availableHome = null, int strongholdTierIndex = 0, int strongholdGrownGarrison = 0, bool isEndlessWave = false, int endlessWaveNumber = 0, WaveHazardType waveHazard = WaveHazardType.None)
        {
            var existing = ActiveBattles.Find(b => !b.isFinished && b.kind == kind && b.mapNode == mapNode);
            if (existing != null)
            {
                if (sq != null) AddSquadUnits(existing, sq, col, false);
                return existing;
            }

            string title = isEndlessWave
                ? $"Sinh Tồn Wave {endlessWaveNumber}{(endlessWaveNumber % 5 == 0 ? " · BOSS!" : "")}{(waveHazard != WaveHazardType.None ? $" · {BeeKingDefs.WaveHazards[waveHazard].nameVi}" : "")}"
                : kind == BattleKind.InsideHiveDefense ? "Phòng Thủ Trong Tổ — Ngăn Trộm Ấu Trùng"
                : kind == BattleKind.TerritorySiege ? $"Công Thành: {BeeKingDefs.Nodes[mapNode].strongholdNameVi}"
                : $"Giao Tranh Rừng: {BeeKingDefs.Nodes[mapNode].nameVi}";

            var battle = new SwarmBattle
            {
                battleId = $"bat_{battleCounter++}",
                kind = kind,
                chapter = Mathf.Clamp(chapter, 1, 6),
                mapNode = mapNode,
                homeColony = homeColony,
                squadId = sq?.squadId,
                threatId = threat?.threatId,
                titleVi = title,
                isEndlessWave = isEndlessWave,
                endlessWaveNumber = endlessWaveNumber,
                waveHazard = waveHazard,
                defenseDepthDamageMul = col != null ? col.GetDefenseDepthDamageMultiplier() : 1f,
                defenseDepthTier = col != null ? Mathf.Max(col.GetQueenTier(), col.GetBroodDeepestTier()) : 1,
                playerArmorDmgMul = col != null ? col.CombatArmorDamageMultiplier : 1f,
                playerCritChanceBonus = col != null ? col.CombatCritChanceBonus : 0f,
                playerPollenHealBonus = col != null ? col.CombatPollenHealBonus : 0,
                playerFervorDurationBonus = col != null ? col.combatSupportTechLevel * 0.4f : 0f,
                playerBleedDmgBonus = col != null ? col.CombatBleedDmgBonus : 0,
                playerKillSustainHeal = col != null ? col.CombatKillSustainHeal : 0,
                playerShieldCdReduction = col != null ? col.CombatShieldCooldownReduction : 0f
            };

            if (col != null)
            {
                // Hive Core HP ALWAYS attaches to the Queen (Buồng Chúa), while raiders separately target BroodChamber to steal larvae!
                battle.queenCorePos = (col.TryFindRoomLocation(RoomType.QueenChamber, out int qt, out int qc) && qt == 1)
                    ? BeeKingDefs.HexWorldPos(qc)
                    : Vector2.zero;
                battle.broodChamberPos = (col.TryFindRoomLocation(RoomType.BroodChamber, out int bt, out int bc) && bt == 1)
                    ? BeeKingDefs.HexWorldPos(bc)
                    : battle.queenCorePos;
                battle.targetChamberPos = battle.queenCorePos;
            }

            if (sq != null)
            {
                AddSquadUnits(battle, sq, col, false);
            }
            else if (kind == BattleKind.InsideHiveDefense && col != null)
            {
                // Spawn our Player Hive Core DIRECTLY ON THE QUEEN (Buồng Chúa) with REAL destructible HP!
                int coreHp = Mathf.Clamp(col.hiveHp > 0 ? col.hiveHp : col.HiveMaxHp, 1, col.HiveMaxHp);
                battle.units.Add(new CombatUnitState
                {
                    unitId = battle.NextUid("hivecore"),
                    isPlayer = true,
                    isStructure = true,
                    isHiveCore = true,
                    labelVi = $"Ong Chúa · {col.nameVi}",
                    pos = ClampPos(kind, battle.queenCorePos),
                    facing = Vector2.left,
                    hp = coreHp,
                    maxHp = col.HiveMaxHp,
                    attack = 0,
                    speed = 0f,
                    attackRange = 0f
                });

                // Spawn ONLY REAL available home soldiers (NEVER phantom clones of bees already marched out on away squads!)
                int hTanks = availableHome.HasValue ? availableHome.Value.tanks : Mathf.Max(0, col.armorTanks - col.CountWounded(BeeRole.ArmorTank));
                int hGuards = availableHome.HasValue ? availableHome.Value.guards : Mathf.Max(0, col.guards - col.CountWounded(BeeRole.Guard));
                int hAssassins = availableHome.HasValue ? availableHome.Value.assassins : Mathf.Max(0, col.windAssassins - col.CountWounded(BeeRole.WindAssassin));
                int hSpitters = availableHome.HasValue ? availableHome.Value.spitters : Mathf.Max(0, col.venomSpitters - col.CountWounded(BeeRole.VenomSpitter));
                int hMages = availableHome.HasValue ? availableHome.Value.mages : Mathf.Max(0, col.pollenMages - col.CountWounded(BeeRole.PollenMage));
                int hWorkers = availableHome.HasValue ? availableHome.Value.workers : col.workers;
                int residentWorkers = Mathf.Clamp(hWorkers, 0, 4);

                // Record exact home defenders committed to InsideHiveDefense so FreeByRole NEVER clones or re-spawns them!
                battle.initialHomeTanks = hTanks;
                battle.initialHomeGuards = hGuards;
                battle.initialHomeAssassins = hAssassins;
                battle.initialHomeSpitters = hSpitters;
                battle.initialHomeMages = hMages;
                battle.initialHomeWorkers = residentWorkers;

                SpawnHiveDefenders(battle, BeeRole.ArmorTank, hTanks, col);
                SpawnHiveDefenders(battle, BeeRole.Guard, hGuards, col);
                SpawnHiveDefenders(battle, BeeRole.WindAssassin, hAssassins, col);
                SpawnHiveDefenders(battle, BeeRole.VenomSpitter, hSpitters, col);
                SpawnHiveDefenders(battle, BeeRole.PollenMage, hMages, col);

                // Wounded soldiers resting in HealingChamber CAN heroically defend the Hive at their current wounded HP!
                if (col.woundedBees != null && col.woundedBees.Count > 0)
                {
                    int wIdx = battle.units.Count;
                    foreach (var wb in col.woundedBees)
                    {
                        var st = BeeKingDefs.Roles[wb.role];
                        int curWoundHp = Mathf.Clamp(Mathf.RoundToInt(wb.hp), 2, Mathf.Max(2, Mathf.RoundToInt(wb.maxHp)));
                        int wAtk = Mathf.Max(1, Mathf.RoundToInt(st.attack * col.CombatAttackMultiplier) + (st.isCombatUnit ? col.CombatFlatAttackBonus : 0));
                        float wInt = Mathf.Max(0.75f, st.attackInterval * col.CombatAttackIntervalMultiplier);
                        float ang = (wIdx * 0.85f) % (Mathf.PI * 2f);
                        battle.units.Add(new CombatUnitState
                        {
                            unitId = battle.NextUid("p_w"),
                            isPlayer = true,
                            startedWounded = true,
                            sourceColony = battle.homeColony,
                            beeRole = wb.role,
                            labelVi = $"{st.shortNameVi} (Bị thương)",
                            pos = ClampPos(kind, battle.targetChamberPos + new Vector2(Mathf.Cos(ang) * 1.1f, Mathf.Sin(ang) * 1.1f)),
                            facing = Vector2.left,
                            hp = curWoundHp,
                            maxHp = Mathf.Max(curWoundHp, Mathf.RoundToInt(wb.maxHp)),
                            attack = wAtk,
                            speed = st.speedMps * 0.9f,
                            attackRange = st.attackRange,
                            attackInterval = wInt,
                            attackCooldown = 0.4f,
                            slotIndex = wIdx++
                        });
                    }
                }

                // Real available home Workers (if ALL combat bees marched away, ONLY these Workers remain to defend!)
                if (residentWorkers > 0)
                    SpawnHiveDefenders(battle, BeeRole.Worker, residentWorkers, col);
            }

            SpawnEnemiesForBattle(battle, threat, isStrongholdSiege, BeeKingDefs.Nodes[mapNode], isSandbox, spawnBossGuardian, bossGuardianType, strongholdTierIndex, strongholdGrownGarrison);

            // Apply Chapter Special Mutation buff (+15% HP & gentle regen on Mutated chapters Ch3, Ch4, Ch6)
            var chDef = BeeKingDefs.GetChapterDef(battle.chapter);
            if (chDef.hasMutatedEnemies && !isSandbox)
            {
                foreach (var eu in battle.units)
                {
                    if (eu.isPlayer || eu.isStructure) continue;
                    eu.isMutated = true;
                    eu.maxHp = Mathf.RoundToInt(eu.maxHp * 1.15f);
                    eu.hp = eu.maxHp;
                    eu.labelVi = eu.labelVi + " (Đột Biến)";
                }
            }

            // Apply Final Boss anti-swarm scaling ("Uy Áp Đế Vương": larger player swarm -> stronger & tankier Final Boss!)
            ApplyFinalBossSwarmScaling(battle);

            ActiveBattles.Add(battle);
            OnAudioEvent?.Invoke(kind == BattleKind.InsideHiveDefense ? "AntTrail" : "GuardStrike");
            return battle;
        }

        public void ApplyFinalBossSwarmScaling(SwarmBattle b)
        {
            if (b == null || b.isFinished) return;
            int swarmSize = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0);
            foreach (var boss in b.units)
            {
                if (boss.isPlayer || boss.isStructure || boss.isDying || boss.hp <= 0) continue;
                if (boss.enemyType != ThreatType.HornetBoss) continue;
                if (boss.bossBaseMaxHp <= 0)
                {
                    boss.bossBaseMaxHp = boss.maxHp;
                    boss.bossBaseAttack = boss.attack;
                }
                if (swarmSize <= boss.appliedSwarmScaleBees) continue;
                boss.appliedSwarmScaleBees = swarmSize;

                int excess = Mathf.Max(0, swarmSize - 6);
                float hpMul = 1f + Mathf.Min(1.10f, excess * 0.065f);
                float atkMul = 1f + Mathf.Min(0.48f, excess * 0.030f);

                int newMaxHp = Mathf.Max(boss.bossBaseMaxHp, Mathf.RoundToInt(boss.bossBaseMaxHp * hpMul));
                int hpDelta = Mathf.Max(0, newMaxHp - boss.maxHp);
                boss.maxHp = newMaxHp;
                boss.hp = Mathf.Min(boss.maxHp, boss.hp + hpDelta);
                boss.attack = Mathf.Max(boss.bossBaseAttack, Mathf.RoundToInt(boss.bossBaseAttack * atkMul));

                int pctHp = Mathf.RoundToInt((hpMul - 1f) * 100f);
                var baseCat = BeeKingDefs.Enemies[ThreatType.HornetBoss];
                boss.labelVi = pctHp > 0 ? $"{baseCat.nameVi} (+{pctHp}% Uy Áp)" : baseCat.nameVi;

                if (excess > 0)
                {
                    b.activeBossSkillBanner = $"UY ÁP ĐẾ VƯƠNG! Quân đông ({swarmSize} ong) -> Đại Boss +{pctHp}% Máu & Mạnh hơn!";
                    b.bossBannerLeft = 3.0f;
                    b.vfxEvents.Add(new CombatVfxEvent
                    {
                        vfxId = b.NextUid("scale"),
                        kind = CombatVfxKind.BossImpactPillar,
                        worldPos = boss.pos,
                        radius = 2.8f,
                        duration = 0.95f,
                        color = new Color(1f, 0.68f, 0.12f, 0.95f)
                    });
                    b.popups.Add(new DamagePopupEvent
                    {
                        worldPos = boss.pos + Vector2.up * 0.65f,
                        labelOverride = $"UY ÁP +{pctHp}% HP/ST!",
                        lifetime = 1.45f
                    });
                }
            }
        }

        public void AddLiveReinforcements(SwarmBattle b, ColonyData col, BeeRole role, int count)
        {
            if (b == null || b.isFinished || count <= 0) return;
            var st = BeeKingDefs.Roles[role];
            float atkMul = col != null ? col.CombatAttackMultiplier : 1f;
            int flatAtk = (col != null && st.isCombatUnit) ? col.CombatFlatAttackBonus : 0;
            float hpMul = col != null ? col.CombatHpMultiplier : 1f;
            float intMul = col != null ? col.CombatAttackIntervalMultiplier : 1f;
            int maxHp = Mathf.RoundToInt(st.maxHp * hpMul);
            int atk = Mathf.Max(1, Mathf.RoundToInt(st.attack * atkMul) + flatAtk);
            float atkInt = Mathf.Max(0.75f, st.attackInterval * intMul);
            bool inside = b.kind == BattleKind.InsideHiveDefense;

            Vector2 arrivalCenter = inside ? new Vector2(3.1f, 0.2f) : new Vector2(-6.1f, 0f);
            int baseIdx = b.units.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = new Vector2((i % 2) * 0.45f, ((i % 5) - 2) * 0.65f);
                Vector2 spawnPos = ClampPos(b.kind, arrivalCenter + offset);
                b.units.Add(new CombatUnitState
                {
                    unitId = b.NextUid("reinf"),
                    isPlayer = true,
                    sourceColony = b.homeColony,
                    beeRole = role,
                    labelVi = st.nameVi,
                    pos = spawnPos,
                    facing = inside ? Vector2.left : Vector2.right,
                    hp = maxHp,
                    maxHp = maxHp,
                    attack = atk,
                    speed = st.speedMps,
                    attackRange = st.attackRange,
                    attackInterval = atkInt,
                    attackCooldown = 0.25f + (i % 4) * 0.25f,
                    slotIndex = baseIdx + i
                });
            }

            switch (role)
            {
                case BeeRole.Guard: b.reinforcedGuards += count; break;
                case BeeRole.VenomSpitter: b.reinforcedSpitters += count; break;
                case BeeRole.ArmorTank: b.reinforcedTanks += count; break;
                case BeeRole.WindAssassin: b.reinforcedAssassins += count; break;
                case BeeRole.PollenMage: b.reinforcedMages += count; break;
            }

            b.vfxEvents.Add(new CombatVfxEvent
            {
                vfxId = b.NextUid("vfx"),
                kind = CombatVfxKind.ReinforceArrival,
                worldPos = arrivalCenter,
                radius = 2.4f,
                duration = 1.2f,
                color = new Color(0.28f, 1f, 0.55f, 0.92f)
            });
            b.popups.Add(new DamagePopupEvent
            {
                worldPos = arrivalCenter + Vector2.up * 0.4f,
                labelOverride = $"TIẾP VIỆN +{count} {st.shortNameVi.ToUpper()}!",
                isHeal = true,
                lifetime = 1.4f
            });
            ApplyFinalBossSwarmScaling(b);
            OnAudioEvent?.Invoke("Reinforce");
        }

        /// <summary>
        /// Injects ONLY living recalled or lent defense bees into a battle while strictly preserving each bee's EXACT mid-battle HP!
        /// Dead bees never return, wounded bees NEVER get healed back to full HP, and lent Sub-Colony defenders carry sourceColony so survivors auto-return home after battle!
        /// </summary>
        public int AddLiveReinforcementsWithExactHp(SwarmBattle b, ColonyData col, List<RecalledUnitSpec> specs, NodeId? lentFromColony = null, string customBanner = null)
        {
            if (b == null || b.isFinished || specs == null || specs.Count == 0) return 0;
            bool isLent = lentFromColony.HasValue && lentFromColony.Value != b.homeColony;
            NodeId ownerColony = isLent ? lentFromColony.Value : b.homeColony;
            float depthAtk = b.kind == BattleKind.InsideHiveDefense
                ? (b.defenseDepthTier >= 2 ? 1.18f : 1.0f)
                : 1.0f;
            float atkMul = (col != null ? col.CombatAttackMultiplier : 1f) * depthAtk;
            int flatAtk = col != null ? col.CombatFlatAttackBonus : 0;
            float hpMul = col != null ? col.CombatHpMultiplier : 1f;
            float intMul = col != null ? col.CombatAttackIntervalMultiplier : 1f;
            bool inside = b.kind == BattleKind.InsideHiveDefense;

            Vector2 arrivalCenter = inside ? new Vector2(3.1f, 0.2f) : new Vector2(-6.1f, 0f);
            int baseIdx = b.units.Count;
            int added = 0;
            for (int i = 0; i < specs.Count; i++)
            {
                var spec = specs[i];
                if (spec.currentHp <= 0) continue;
                var st = BeeKingDefs.Roles[spec.role];
                int maxHp = Mathf.Max(1, spec.maxHp > 0 ? spec.maxHp : Mathf.RoundToInt(st.maxHp * hpMul));
                int curHp = Mathf.Clamp(spec.currentHp, 1, maxHp);
                int atk = Mathf.Max(1, Mathf.RoundToInt(st.attack * atkMul) + (st.isCombatUnit ? flatAtk : 0));
                float atkInt = Mathf.Max(0.75f, st.attackInterval * intMul);
                bool isWounded = curHp < maxHp;

                Vector2 offset = new Vector2((added % 2) * 0.45f, ((added % 5) - 2) * 0.65f);
                Vector2 spawnPos = ClampPos(b.kind, arrivalCenter + offset);
                b.units.Add(new CombatUnitState
                {
                    unitId = b.NextUid(isLent ? "lent_def" : "reinf_rec"),
                    isPlayer = true,
                    startedWounded = isWounded,
                    sourceColony = ownerColony,
                    isLentReinforcement = isLent,
                    beeRole = spec.role,
                    labelVi = isLent ? $"{st.shortNameVi} (Chi viện)" : (isWounded ? $"{st.shortNameVi} ({curHp}/{maxHp} HP)" : st.nameVi),
                    pos = spawnPos,
                    facing = inside ? Vector2.left : Vector2.right,
                    hp = curHp,
                    maxHp = maxHp,
                    attack = atk,
                    speed = isWounded ? st.speedMps * 0.92f : st.speedMps,
                    attackRange = st.attackRange,
                    attackInterval = atkInt,
                    attackCooldown = 0.25f + (added % 4) * 0.22f,
                    slotIndex = baseIdx + added
                });

                if (isLent)
                {
                    b.AddLentCount(ownerColony, spec.role, 1);
                }
                else
                {
                    switch (spec.role)
                    {
                        case BeeRole.Guard: b.reinforcedGuards++; break;
                        case BeeRole.VenomSpitter: b.reinforcedSpitters++; break;
                        case BeeRole.ArmorTank: b.reinforcedTanks++; break;
                        case BeeRole.WindAssassin: b.reinforcedAssassins++; break;
                        case BeeRole.PollenMage: b.reinforcedMages++; break;
                    }
                }
                added++;
            }

            if (added > 0)
            {
                b.vfxEvents.Add(new CombatVfxEvent
                {
                    vfxId = b.NextUid("vfx"),
                    kind = CombatVfxKind.ReinforceArrival,
                    worldPos = arrivalCenter,
                    radius = 2.4f,
                    duration = 1.2f,
                    color = new Color(0.28f, 1f, 0.55f, 0.92f)
                });
                b.popups.Add(new DamagePopupEvent
                {
                    worldPos = arrivalCenter + Vector2.up * 0.4f,
                    labelOverride = !string.IsNullOrEmpty(customBanner) ? customBanner : (isLent ? $"CHI VIỆN THỦ TỔ +{added}!" : $"HỘ GIÁ +{added} QUÂN SỐNG SÓT!"),
                    isHeal = true,
                    lifetime = 1.5f
                });
                ApplyFinalBossSwarmScaling(b);
                OnAudioEvent?.Invoke("Reinforce");
            }
            return added;
        }

        void SpawnHiveDefenders(SwarmBattle b, BeeRole role, int count, ColonyData col)
        {
            if (count <= 0) return;
            var stats = BeeKingDefs.Roles[role];
            float depthAtk = b.defenseDepthTier >= 2 ? 1.18f : 1.0f;
            float atkMul = (col != null ? col.CombatAttackMultiplier : 1f) * depthAtk;
            int flatAtk = (col != null && stats.isCombatUnit) ? col.CombatFlatAttackBonus : 0;
            float hpMul = col != null ? col.CombatHpMultiplier : 1f;
            float intMul = col != null ? col.CombatAttackIntervalMultiplier : 1f;
            int maxHp = Mathf.RoundToInt(stats.maxHp * hpMul);
            int atk = Mathf.Max(1, Mathf.RoundToInt(stats.attack * atkMul) + flatAtk);
            float atkInt = Mathf.Max(0.75f, stats.attackInterval * intMul);

            int baseIdx = b.units.Count;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / Mathf.Max(1f, count)) * Mathf.PI * 1.3f - 0.65f;
                Vector2 sp = ClampPos(b.kind, new Vector2(1.4f + Mathf.Cos(ang) * 1.1f, 0.4f + Mathf.Sin(ang) * 1.5f));
                b.units.Add(new CombatUnitState
                {
                    unitId = b.NextUid("p"),
                    isPlayer = true,
                    sourceColony = b.homeColony,
                    beeRole = role,
                    labelVi = stats.nameVi,
                    pos = sp,
                    facing = Vector2.left,
                    hp = maxHp,
                    maxHp = maxHp,
                    attack = atk,
                    speed = stats.speedMps,
                    attackRange = stats.attackRange,
                    attackInterval = atkInt,
                    attackCooldown = 0.35f + (i % 4) * 0.32f,
                    slotIndex = baseIdx + i
                });
            }
        }

        public void JoinExistingBattle(SwarmBattle existing, SquadData sq, ColonyData col)
        {
            if (existing == null || existing.isFinished || sq == null) return;
            AddSquadUnits(existing, sq, col, true);
            Vector2 arrivalCenter = new Vector2(-4.4f, 0f);
            existing.vfxEvents.Add(new CombatVfxEvent
            {
                vfxId = existing.NextUid("vfx"),
                kind = CombatVfxKind.ReinforceArrival,
                worldPos = arrivalCenter,
                radius = 2.4f,
                duration = 1.2f,
                color = new Color(0.28f, 1f, 0.55f, 0.92f)
            });
            existing.popups.Add(new DamagePopupEvent
            {
                worldPos = arrivalCenter + Vector2.up * 0.4f,
                labelOverride = $"TIẾP VIỆN ĐÃ TỚI +{sq.TotalCombatCount} QUÂN!",
                isHeal = true
            });
            ApplyFinalBossSwarmScaling(existing);
        }

        void AddSquadUnits(SwarmBattle b, SquadData sq, ColonyData col, bool isReinforce)
        {
            float atkMul = col != null ? col.CombatAttackMultiplier : 1f;
            int flatAtk = col != null ? col.CombatFlatAttackBonus : 0;
            float hpMul = col != null ? col.CombatHpMultiplier : 1f;
            float intMul = col != null ? col.CombatAttackIntervalMultiplier : 1f;
            bool inside = b.kind == BattleKind.InsideHiveDefense;

            int idx = b.units.Count;
            void SpawnRole(BeeRole r, int count, int poolHp)
            {
                if (count <= 0) return;
                var st = BeeKingDefs.Roles[r];
                int perMax = Mathf.RoundToInt(st.maxHp * hpMul);
                int baseAvg = poolHp > 0 ? Mathf.RoundToInt((float)poolHp / count) : st.maxHp;
                int avgHp = (poolHp > 0 && baseAvg < st.maxHp) ? Mathf.Clamp(Mathf.RoundToInt(baseAvg * hpMul), 1, perMax) : perMax;
                int atk = Mathf.Max(1, Mathf.RoundToInt(st.attack * atkMul) + (st.isCombatUnit ? flatAtk : 0));
                float atkInt = Mathf.Max(0.75f, st.attackInterval * intMul);
                bool isRanged = r == BeeRole.VenomSpitter || r == BeeRole.PollenMage;
                for (int i = 0; i < count; i++)
                {
                    Vector2 rawPos = inside
                        ? new Vector2(1.8f + (idx % 3) * 0.7f, 1.6f - ((idx / 3) % 5) * 0.78f)
                        : new Vector2((isRanged ? -5.4f : -3.9f) - (idx % 3) * 0.55f, -2.2f + ((idx % 6) * 0.88f));
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid(isReinforce ? "reinf" : "p"),
                        isPlayer = true,
                        sourceColony = b.homeColony,
                        beeRole = r,
                        labelVi = st.nameVi,
                        pos = ClampPos(b.kind, rawPos),
                        facing = inside ? Vector2.left : Vector2.right,
                        hp = avgHp,
                        maxHp = perMax,
                        attack = atk,
                        speed = st.speedMps,
                        attackRange = st.attackRange,
                        attackInterval = atkInt,
                        attackCooldown = 0.25f + (idx % 5) * 0.28f,
                        slotIndex = idx
                    });
                    idx++;
                }
            }

            SpawnRole(BeeRole.ArmorTank, sq.armorTanks, sq.armorTanksHp);
            SpawnRole(BeeRole.Guard, sq.guards, sq.guardsHp);
            SpawnRole(BeeRole.WindAssassin, sq.windAssassins, sq.windAssassinsHp);
            SpawnRole(BeeRole.VenomSpitter, sq.venomSpitters, sq.venomSpittersHp);
            SpawnRole(BeeRole.PollenMage, sq.pollenMages, sq.pollenMagesHp);
            SpawnRole(BeeRole.Scout, sq.scouts, sq.scoutsHp);
            // Workers only join if explicitly present in a non-siege escort ambush
            if (sq.workers > 0 && b.kind == BattleKind.WildForestSkirmish)
                SpawnRole(BeeRole.Worker, sq.workers, sq.workersHp);
        }

        void SpawnEnemiesForBattle(SwarmBattle b, ThreatData threat, bool isStrongholdSiege, NodeDef nodeDef, bool isSandbox, bool spawnBossGuardian, ThreatType bossGuardianType, int strongholdTierIndex = 0, int strongholdGrownGarrison = 0)
        {
            float bossHpMul = (isSandbox ? 1.25f : 1.0f) * (spawnBossGuardian ? 1.12f : 1.0f);
            float bossAtkMul = (isSandbox ? 1.12f : 1.0f) * (spawnBossGuardian ? 1.05f : 1.0f);

            if (b.kind == BattleKind.InsideHiveDefense)
            {
                if (b.isEndlessWave)
                {
                    int w = Mathf.Max(1, b.endlessWaveNumber);
                    bool isBossWave = w % 5 == 0;
                    int bossTier = Mathf.Max(0, (w / 5) - 1);
                    int raiders = Mathf.Clamp(3 + (w + 1) / 2, 4, 12);
                    float hpScale = (1f + (w - 1) * 0.13f) * (b.waveHazard == WaveHazardType.ToxicFog ? 1.15f : 1f);
                    float atkScale = 1f + (w - 1) * 0.14f;
                    int atkFlat = (w - 1) / 2;
                    ThreatType[] waveSpecies = { ThreatType.AntRaider, ThreatType.SpiderAmbusher, ThreatType.BeetleSoldier, ThreatType.MantisSoldier, ThreatType.HornetHunter, ThreatType.RivalColony };
                    ThreatType t = waveSpecies[(w - 1) % waveSpecies.Length];
                    var cat = BeeKingDefs.Enemies.TryGetValue(t, out var ce) ? ce : BeeKingDefs.Enemies[ThreatType.AntRaider];
                    for (int i = 0; i < raiders; i++)
                    {
                        int hp = Mathf.RoundToInt(cat.baseHp * hpScale * (i == 0 ? 1.15f : 0.90f));
                        int baseWaveAtk = Mathf.Clamp(cat.baseAttack, 4, 8);
                        int atk = Mathf.Max(2, Mathf.RoundToInt(baseWaveAtk * atkScale) + atkFlat + (i == 0 && w >= 3 ? 1 : 0));
                        bool ranged = (i >= raiders - 1 - (w >= 6 ? 1 : 0)) && t != ThreatType.BeetleSoldier;
                        b.units.Add(new CombatUnitState
                        {
                            unitId = b.NextUid("ew"),
                            isPlayer = false,
                            enemyType = t,
                            isRangedEnemy = ranged,
                            isMutated = b.waveHazard == WaveHazardType.ToxicFog || w >= 8,
                            labelVi = i == 0 ? $"Tướng W{w} {cat.nameVi}" : cat.nameVi,
                            pos = ClampPos(b.kind, b.tunnelExitPos + new Vector2((i % 2) * 0.65f, ((i / 2) % 4) * 0.68f - 0.55f)),
                            facing = Vector2.right,
                            hp = hp,
                            maxHp = hp,
                            attack = atk,
                            speed = cat.speedMps * 0.88f,
                            attackRange = ranged ? 2.65f : cat.attackRange,
                            attackInterval = cat.attackInterval,
                            attackCooldown = 0.45f + (i % 5) * 0.25f,
                            slotIndex = i
                        });
                    }
                    if (isBossWave)
                    {
                        ThreatType[] bossCycle = { ThreatType.AntQueenBoss, ThreatType.SpiderQueenBoss, ThreatType.OrchidMantisMiniBoss, ThreatType.DragonflyMiniBoss, ThreatType.StagBeetleMiniBoss, ThreatType.HornetBoss };
                        ThreatType bType = bossCycle[bossTier % bossCycle.Length];
                        var bCat = BeeKingDefs.Enemies.TryGetValue(bType, out var bc) ? bc : BeeKingDefs.Enemies[ThreatType.AntQueenBoss];
                        int bHp = Mathf.RoundToInt(bCat.baseHp * (0.68f + bossTier * 0.24f) * (b.waveHazard == WaveHazardType.ToxicFog ? 1.15f : 1f));
                        int bAtk = Mathf.RoundToInt(bCat.baseAttack * (0.95f + (w - 1) * 0.10f) + bossTier * 2);
                        b.units.Add(new CombatUnitState
                        {
                            unitId = b.NextUid("eboss"),
                            isPlayer = false,
                            enemyType = bType,
                            isMutated = b.waveHazard == WaveHazardType.ToxicFog || w >= 10,
                            labelVi = $"BOSS W{w} · {bCat.nameVi}",
                            pos = ClampPos(b.kind, b.tunnelExitPos + new Vector2(0.45f, 0.35f)),
                            facing = Vector2.right,
                            hp = bHp,
                            maxHp = bHp,
                            attack = bAtk,
                            speed = bCat.speedMps * 0.85f,
                            attackRange = bCat.attackRange,
                            attackInterval = Mathf.Max(1.15f, bCat.attackInterval - bossTier * 0.08f),
                            attackCooldown = 0.85f,
                            skillCooldown = Mathf.Max(2.6f, 4.8f - bossTier * 0.45f),
                            slotIndex = raiders
                        });
                    }
                    return;
                }

                int raidersStd = threat != null && threat.type == ThreatType.WaxBorer
                    ? (3 + b.chapter / 4)
                    : Mathf.Clamp(4 + (b.chapter * 3 + 1) / 4, 5, 9);
                ThreatType tStd = threat != null ? threat.type : ThreatType.AntRaider;
                var catStd = BeeKingDefs.Enemies.TryGetValue(tStd, out var ceStd) ? ceStd : BeeKingDefs.Enemies[ThreatType.AntRaider];
                for (int i = 0; i < raidersStd; i++)
                {
                    int hp = Mathf.RoundToInt(catStd.baseHp * (i == 0 ? 1.15f : 0.92f));
                    int atk = catStd.baseAttack;
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid("e"),
                        isPlayer = false,
                        enemyType = tStd,
                        isRangedEnemy = (i >= raidersStd - 1 - (b.chapter >= 4 ? 1 : 0) && tStd != ThreatType.WaxBorer),
                        labelVi = tStd == ThreatType.WaxBorer ? "Bọ Phá Sáp" : (i == 0 ? $"Tướng {catStd.nameVi}" : catStd.nameVi),
                        pos = ClampPos(b.kind, b.tunnelExitPos + new Vector2((i % 2) * 0.65f, ((i / 2) % 4) * 0.70f - 0.55f)),
                        facing = Vector2.right,
                        hp = hp,
                        maxHp = hp,
                        attack = atk,
                        speed = catStd.speedMps * 0.85f,
                        attackRange = (i >= raidersStd - 1 - (b.chapter >= 4 ? 1 : 0) && tStd != ThreatType.WaxBorer) ? 2.6f : catStd.attackRange,
                        attackInterval = catStd.attackInterval,
                        attackCooldown = 0.45f + (i % 5) * 0.28f,
                        slotIndex = i
                    });
                }
                return;
            }

            if (isStrongholdSiege)
            {
                // STRICT SPECIES MATCHING + Progressive Tier Difficulty (Ổ #1 < Ổ #2 < Ổ #3...) + Time-Growth Garrison + 10-15 Boss Lair Army!
                int reg = isSandbox ? Mathf.Max(1, nodeDef.chapterRegion) : Mathf.Clamp(b.chapter, 1, 6);
                int tier = Mathf.Max(0, strongholdTierIndex);
                int grown = Mathf.Max(0, strongholdGrownGarrison);
                int guardsCount = spawnBossGuardian
                    ? Mathf.Clamp(10 + (reg - 1) + Mathf.Min(3, grown), 10, 15)
                    : Mathf.Clamp(4 + (reg - 1) + tier * 2 + grown, 4, 18);
                ThreatType gType = nodeDef.garrisonEnemyType;
                if (spawnBossGuardian)
                {
                    if (bossGuardianType == ThreatType.AntQueenBoss) gType = ThreatType.AntRaider;
                    else if (bossGuardianType == ThreatType.SpiderQueenBoss) gType = ThreatType.SpiderAmbusher;
                    else if (bossGuardianType == ThreatType.StagBeetleMiniBoss) gType = ThreatType.BeetleSoldier;
                    else if (bossGuardianType == ThreatType.OrchidMantisMiniBoss) gType = ThreatType.MantisSoldier;
                    else if (bossGuardianType == ThreatType.HornetBoss) gType = ThreatType.HornetHunter;
                }
                var gCat = BeeKingDefs.Enemies.TryGetValue(gType, out var gc) ? gc : BeeKingDefs.Enemies[ThreatType.AntRaider];
                float tierHpMul = 1f + Mathf.Min(tier, 4) * 0.08f;
                int gHp = Mathf.RoundToInt((28 + reg * 7) * tierHpMul * (isSandbox ? 1.06f : 1.0f));
                int gAtk = gType == ThreatType.MantisSoldier ? gCat.baseAttack : (3 + Mathf.RoundToInt(reg * 0.50f) + tier / 2);
                for (int i = 0; i < guardsCount; i++)
                {
                    bool ranged = (i % 3 == 2) && (gType == ThreatType.SpiderAmbusher || gType == ThreatType.HornetHunter || gType == ThreatType.RivalColony);
                    int colRow = i % 3;
                    int laneRow = (i / 3) % 5;
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid("e"),
                        isPlayer = false,
                        isRangedEnemy = ranged,
                        enemyType = gType,
                        labelVi = tier >= 2 ? $"{gCat.nameVi} (Tinh Nhuệ)" : gCat.nameVi,
                        pos = ClampPos(b.kind, new Vector2(1.5f + colRow * 0.85f, -2.4f + laneRow * 1.15f)),
                        facing = Vector2.left,
                        hp = gHp,
                        maxHp = gHp,
                        attack = gAtk,
                        speed = gCat.speedMps,
                        attackRange = ranged ? 3.1f : gCat.attackRange,
                        attackInterval = gCat.attackInterval,
                        attackCooldown = 0.4f + (i % 5) * 0.28f,
                        slotIndex = i
                    });
                }

                // Spawn Chapter Final Boss ONLY on the Final Boss Lair (with 10-15 guards + towering Boss!) or in Sandbox Boss Domains!
                if (spawnBossGuardian)
                {
                    var bCat = BeeKingDefs.Enemies.TryGetValue(bossGuardianType, out var bc) ? bc : BeeKingDefs.Enemies[ThreatType.AntQueenBoss];
                    int bHp = Mathf.RoundToInt(bCat.baseHp * bossHpMul);
                    int bAtk = Mathf.RoundToInt(bCat.baseAttack * bossAtkMul);
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid("boss"),
                        isPlayer = false,
                        enemyType = bossGuardianType,
                        labelVi = bCat.nameVi,
                        pos = new Vector2(3.4f, 0f),
                        facing = Vector2.left,
                        hp = bHp,
                        maxHp = bHp,
                        attack = bAtk,
                        speed = bCat.speedMps,
                        attackRange = bCat.attackRange,
                        attackInterval = bCat.attackInterval,
                        skillCooldown = 4.6f,
                        slotIndex = guardsCount + 1
                    });
                }

                // Active Enemy Stronghold Core scaling by Tier & Growth (gentle stacking so late chapters remain beatable!)
                int baseCore = isSandbox ? Mathf.Max(130, nodeDef.strongholdHp) : Mathf.RoundToInt((100 + reg * 22) * (1f + Mathf.Min(tier, 4) * 0.10f) + (spawnBossGuardian ? 40 : 0));
                int coreHp = Mathf.RoundToInt((baseCore + grown * 6) * (isSandbox ? 1.12f : 1.0f));
                b.units.Add(new CombatUnitState
                {
                    unitId = b.NextUid("core"),
                    isPlayer = false,
                    isStructure = true,
                    enemyType = ThreatType.EnemyStrongholdGarrison,
                    labelVi = string.IsNullOrEmpty(nodeDef.strongholdNameVi) ? "Lõi Ổ Địch" : nodeDef.strongholdNameVi,
                    pos = new Vector2(4.6f, 0.0f),
                    facing = Vector2.left,
                    hp = coreHp,
                    maxHp = coreHp,
                    attack = 4 + Mathf.CeilToInt(reg * 0.55f),
                    speed = 0f,
                    attackRange = 0f,
                    skillCooldown = 8.2f
                });
                return;
            }

            // Wild Forest Skirmish / Mini-Boss (with escorted adds + Boss Active Skill!)
            ThreatType wildType = threat != null ? threat.type : ThreatType.HornetHunter;
            bool isBoss = IsBossType(wildType);
            var eCat = BeeKingDefs.Enemies.TryGetValue(wildType, out var cEntry) ? cEntry : BeeKingDefs.Enemies[ThreatType.HornetHunter];
            // Chapter 1 roaming Mini-Bosses scale gently so early-game players can defeat one to earn their very first Adaptation Mark!
            float earlyMiniBossHpScale = (!isSandbox && isBoss && b.chapter == 1) ? 0.72f : 1.0f;
            float earlyMiniBossAtkScale = (!isSandbox && isBoss && b.chapter == 1) ? 0.78f : 1.0f;
            int mainHp = Mathf.RoundToInt((threat != null && threat.hp > 0 ? Mathf.Max(threat.hp, eCat.baseHp) : eCat.baseHp) * (isBoss ? bossHpMul : 1.0f) * earlyMiniBossHpScale);
            int mainAtk = Mathf.Max(1, Mathf.RoundToInt((threat != null && threat.attack > 0 ? Mathf.Max(threat.attack, eCat.baseAttack) : eCat.baseAttack) * (isBoss ? bossAtkMul : 1.0f) * earlyMiniBossAtkScale));

            if (isBoss)
            {
                // Spawn Powerful Boss + escort soldiers (1 escort in Ch1 roaming intro, 2..4 in later chapters/Sandbox)
                b.units.Add(new CombatUnitState
                {
                    unitId = b.NextUid("boss"),
                    isPlayer = false,
                    enemyType = wildType,
                    labelVi = eCat.nameVi,
                    pos = new Vector2(3.8f, 0f),
                    facing = Vector2.left,
                    hp = mainHp,
                    maxHp = mainHp,
                    attack = mainAtk,
                    speed = eCat.speedMps,
                    attackRange = eCat.attackRange,
                    attackInterval = eCat.attackInterval,
                    skillCooldown = (!isSandbox && b.chapter == 1) ? 6.0f : 4.6f,
                    slotIndex = 0
                });
                int escortCount = (!isSandbox && b.chapter == 1) ? 1 : Mathf.Clamp((isSandbox ? 3 : 2) + b.chapter / 3, 2, 4);
                for (int i = 0; i < escortCount; i++)
                {
                    ThreatType addType = wildType == ThreatType.DragonflyMiniBoss || wildType == ThreatType.HornetBoss ? ThreatType.HornetHunter
                        : wildType == ThreatType.OrchidMantisMiniBoss ? ThreatType.MantisSoldier
                        : wildType == ThreatType.StagBeetleMiniBoss ? ThreatType.BeetleSoldier
                        : wildType == ThreatType.SpiderQueenBoss ? ThreatType.SpiderAmbusher
                        : ThreatType.AntRaider;
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid("escort"),
                        isPlayer = false,
                        enemyType = addType,
                        labelVi = "Hộ Tống Boss",
                        pos = ClampPos(b.kind, new Vector2(2.4f + (i % 2) * 0.6f, -1.8f + i * 0.95f)),
                        facing = Vector2.left,
                        hp = isSandbox ? 54 : 42,
                        maxHp = isSandbox ? 54 : 42,
                        attack = isSandbox ? 6 : 5,
                        speed = 2.0f,
                        attackRange = 1.1f,
                        attackInterval = 2.15f,
                        slotIndex = i + 1
                    });
                }
            }
            else
            {
                int enemyCount = Mathf.Clamp((wildType == ThreatType.AntRaider ? 4 : 3) + (b.chapter - 1) / 2, 3, 6);
                for (int i = 0; i < enemyCount; i++)
                {
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid("e"),
                        isPlayer = false,
                        enemyType = wildType,
                        labelVi = eCat.nameVi,
                        pos = ClampPos(b.kind, new Vector2(3.1f + (i % 2) * 0.9f, -1.9f + (i % 5) * 0.95f)),
                        facing = Vector2.left,
                        hp = mainHp,
                        maxHp = mainHp,
                        attack = mainAtk,
                        speed = eCat.speedMps,
                        attackRange = eCat.attackRange,
                        attackInterval = eCat.attackInterval,
                        slotIndex = i
                    });
                }
            }
        }

        public static Vector2 ClampPos(BattleKind kind, Vector2 p)
        {
            if (kind == BattleKind.InsideHiveDefense)
                return new Vector2(Mathf.Clamp(p.x, -4.0f, 4.0f), Mathf.Clamp(p.y, -3.7f, 3.7f));
            return new Vector2(Mathf.Clamp(p.x, -6.4f, 5.4f), Mathf.Clamp(p.y, -3.0f, 3.0f));
        }

        public bool TriggerBattleShield(string battleId, bool prolonged = false)
        {
            var b = ActiveBattles.Find(x => x.battleId == battleId && !x.isFinished);
            if (b == null || b.shieldCooldown > 0f) return false;
            b.shieldActiveLeft = prolonged ? 6.5f : 5.0f;
            float hazardExtraCd = b.waveHazard == WaveHazardType.WebStorm ? 3.0f : 0f;
            b.shieldCooldown = Mathf.Max(9.0f, 16f - b.playerShieldCdReduction + hazardExtraCd);
            b.popups.Add(new DamagePopupEvent { worldPos = Vector2.zero, amount = 0, labelOverride = "KHIÊN CHE ĐÀN (-60% ST)!", isHeal = true });
            OnAudioEvent?.Invoke("ShieldOn");
            return true;
        }

        public bool TriggerVenomVolley(string battleId)
        {
            var b = ActiveBattles.Find(x => x.battleId == battleId && !x.isFinished);
            if (b == null || b.venomVolleyCooldown > 0f) return false;
            var enemies = b.units.Where(u => !u.isPlayer && !u.isDying && u.hp > 0).ToList();
            if (enemies.Count == 0) return false;

            b.venomVolleyCooldown = 12f;
            // Only VenomSpitter & PollenMage (or ranged bees) emit VenomBeam during Volley — never melee Guards!
            var shooters = b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && (u.beeRole == BeeRole.VenomSpitter || u.beeRole == BeeRole.PollenMage)).Take(6).ToList();
            if (shooters.Count == 0) shooters = b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0).Take(4).ToList();
            if (shooters.Count == 0) return false;

            int idx = 0;
            foreach (var p in shooters)
            {
                var target = enemies[idx % enemies.Count];
                idx++;
                Vector2 dir = (target.pos - p.pos);
                if (dir.sqrMagnitude > 0.001f) p.facing = dir.normalized;
                Vector2 perp = new Vector2(-p.facing.y, p.facing.x);
                b.projectiles.Add(new CombatProjectileState
                {
                    projId = b.NextUid("pj"),
                    fromPlayer = true,
                    isVenom = true,
                    startPos = p.pos + p.facing * 0.28f,
                    endPos = target.pos,
                    targetUnitId = target.unitId,
                    damage = Mathf.Max(6, p.attack + 3),
                    duration = 0.42f
                });
                if (p.beeRole == BeeRole.VenomSpitter)
                {
                    // Clean liquid poison droplets ONLY (no green flower splash clutter; splash VFX is reserved for Blessing Card death explosions!)
                    b.projectiles.Add(new CombatProjectileState
                    {
                        projId = b.NextUid("pjs"),
                        fromPlayer = true,
                        isVenom = true,
                        startPos = p.pos + p.facing * 0.24f + perp * 0.14f,
                        endPos = target.pos + perp * 0.22f,
                        targetUnitId = target.unitId,
                        damage = 0,
                        duration = 0.46f
                    });
                }
                p.attackAnimLeft = 0.45f;
            }
            OnAudioEvent?.Invoke("WingPulse");
            return true;
        }

        public void TriggerRetreat(string battleId)
        {
            var b = ActiveBattles.Find(x => x.battleId == battleId && !x.isFinished);
            if (b == null || b.retreatTimer >= 0f) return;
            b.wasRetreat = true;
            b.retreatTimer = 1.2f;
            b.popups.Add(new DamagePopupEvent { worldPos = Vector2.zero, labelOverride = "RÚT LUI BẢO TOÀN QUÂN!", isHeal = true });
            OnAudioEvent?.Invoke("Recall");
        }

        /// <summary>
        /// Immediately ends an active away battle as a retreat (used by Emergency Recall to Defend Hive),
        /// synchronously deducting all fallen bees and returning ONLY living survivors with their exact mid-battle HP!
        /// </summary>
        public List<RecalledUnitSpec> FinishRetreatImmediate(string battleId, bool silentModal = true)
        {
            var survivors = new List<RecalledUnitSpec>();
            var b = ActiveBattles.Find(x => x.battleId == battleId && !x.isFinished);
            if (b == null) return survivors;

            // Ensure any unit already at <= 0 HP that hadn't gone through HandleUnitDeath is counted as fallen!
            foreach (var u in b.units)
            {
                if (!u.isPlayer || u.isStructure) continue;
                if (u.hp <= 0 && !u.isDying)
                    HandleUnitDeath(b, u);
            }

            foreach (var u in b.units)
            {
                if (!u.isPlayer || u.isStructure || u.isDying || u.hp <= 0) continue;
                survivors.Add(new RecalledUnitSpec
                {
                    role = u.beeRole,
                    currentHp = Mathf.Clamp(u.hp, 1, Mathf.Max(1, u.maxHp)),
                    maxHp = Mathf.Max(1, u.maxHp)
                });
            }

            b.wasRetreat = true;
            b.silentEmergencyRecall = silentModal;
            b.retreatTimer = 0f;
            FinishBattle(b, false);
            return survivors;
        }

        public void Tick(float dt, Func<NodeId, ColonyData> colonyResolver)
        {
            if (combatHitSfxCooldown > 0f) combatHitSfxCooldown = Mathf.Max(0f, combatHitSfxCooldown - dt);
            for (int bi = ActiveBattles.Count - 1; bi >= 0; bi--)
            {
                var b = ActiveBattles[bi];
                if (b.isFinished) continue;

                b.elapsedTime += dt;
                if (b.shieldActiveLeft > 0f) b.shieldActiveLeft = Mathf.Max(0f, b.shieldActiveLeft - dt);
                if (b.shieldCooldown > 0f) b.shieldCooldown = Mathf.Max(0f, b.shieldCooldown - dt);
                if (b.venomVolleyCooldown > 0f) b.venomVolleyCooldown = Mathf.Max(0f, b.venomVolleyCooldown - dt);
                if (b.bossBannerLeft > 0f)
                {
                    b.bossBannerLeft = Mathf.Max(0f, b.bossBannerLeft - dt);
                    if (b.bossBannerLeft <= 0f) b.activeBossSkillBanner = "";
                }

                if (b.retreatTimer > 0f)
                {
                    b.retreatTimer -= dt;
                    if (b.retreatTimer <= 0f)
                    {
                        FinishBattle(b, false);
                        continue;
                    }
                }

                for (int pi = b.popups.Count - 1; pi >= 0; pi--)
                {
                    b.popups[pi].age += dt;
                    if (b.popups[pi].age >= b.popups[pi].lifetime) b.popups.RemoveAt(pi);
                }

                for (int vi = b.vfxEvents.Count - 1; vi >= 0; vi--)
                {
                    b.vfxEvents[vi].age += dt;
                    if (b.vfxEvents[vi].age >= b.vfxEvents[vi].duration) b.vfxEvents.RemoveAt(vi);
                }

                for (int ui = b.units.Count - 1; ui >= 0; ui--)
                {
                    var u = b.units[ui];
                    if (u.hitFlashLeft > 0f) u.hitFlashLeft = Mathf.Max(0f, u.hitFlashLeft - dt);
                    if (u.attackAnimLeft > 0f) u.attackAnimLeft = Mathf.Max(0f, u.attackAnimLeft - dt);
                    if (u.slowedLeft > 0f) u.slowedLeft = Mathf.Max(0f, u.slowedLeft - dt);
                    if (u.stunLeft > 0f) u.stunLeft = Mathf.Max(0f, u.stunLeft - dt);
                    if (u.armorBuffLeft > 0f) u.armorBuffLeft = Mathf.Max(0f, u.armorBuffLeft - dt);
                    if (u.fervorLeft > 0f) u.fervorLeft = Mathf.Max(0f, u.fervorLeft - dt);
                    if (u.waxShieldLeft > 0f) u.waxShieldLeft = Mathf.Max(0f, u.waxShieldLeft - dt);

                    // Bleeding DoT from Ong Nhổ Độc (VenomSpitter)!
                    if (!u.isDying && u.hp > 0 && u.bleedLeft > 0f)
                    {
                        u.bleedLeft = Mathf.Max(0f, u.bleedLeft - dt);
                        u.bleedTickAccum += dt;
                        if (u.bleedTickAccum >= 1.0f)
                        {
                            u.bleedTickAccum -= 1.0f;
                            ApplyBleedDamage(b, u, 2 + b.playerBleedDmgBonus);
                        }
                    }

                    // Chapter Mutated Enemy passive regen (suppressed while Bleeding!)
                    if (!u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && u.isMutated && u.bleedLeft <= 0f && u.hp < u.maxHp)
                    {
                        u.mutationRegenAccum += dt;
                        if (u.mutationRegenAccum >= 3.8f)
                        {
                            u.mutationRegenAccum = 0f;
                            u.hp = Mathf.Min(u.maxHp, u.hp + 1);
                        }
                    }

                    if (u.isDying)
                    {
                        u.deathProgress += dt / 1.25f;
                        if (u.deathProgress >= 1f) b.units.RemoveAt(ui);
                    }
                }

                for (int ji = b.projectiles.Count - 1; ji >= 0; ji--)
                {
                    var pj = b.projectiles[ji];
                    var target = b.units.Find(u => u.unitId == pj.targetUnitId && !u.isDying && u.hp > 0);
                    if (target != null && !pj.isPollenHeal) pj.endPos = target.pos;
                    pj.progress += dt / Mathf.Max(0.12f, pj.duration);
                    if (pj.progress >= 1f)
                    {
                        if (pj.isPollenHeal)
                        {
                            // Compact circular pollen-dust puff: deals light AoE damage to enemies AND buffs nearby allies!
                            Vector2 impactPos = pj.endPos;
                            b.vfxEvents.Add(new CombatVfxEvent
                            {
                                vfxId = b.NextUid("pcloud"),
                                kind = CombatVfxKind.PollenCloud,
                                worldPos = impactPos,
                                radius = 1.32f,
                                duration = 1.15f,
                                color = new Color(0.95f, 0.86f, 0.46f, 0.56f)
                            });

                            foreach (var foe in b.units)
                            {
                                if (foe.isPlayer || foe.isDying || foe.hp <= 0) continue;
                                if (Vector2.Distance(foe.pos, impactPos) <= 1.85f)
                                    ApplyHitToUnit(b, foe, foe.unitId == pj.targetUnitId ? Mathf.Max(2, pj.damage) : 2, false, false);
                            }

                            int buffed = 0;
                            foreach (var ally in b.units)
                            {
                                if (!ally.isPlayer || ally.isStructure || ally.isDying || ally.hp <= 0) continue;
                                if (Vector2.Distance(ally.pos, impactPos) <= 2.15f)
                                {
                                    ApplyFervorBuff(b, ally, buffed == 0);
                                    buffed++;
                                }
                            }
                            if (buffed == 0)
                            {
                                var frontAlly = b.units
                                    .Where(a => a.isPlayer && !a.isStructure && !a.isDying && a.hp > 0)
                                    .OrderBy(a => Vector2.SqrMagnitude(a.pos - impactPos))
                                    .FirstOrDefault();
                                if (frontAlly != null) ApplyFervorBuff(b, frontAlly, true);
                            }
                        }
                        else if (target != null)
                        {
                            bool projCrit = pj.fromPlayer && b.playerCritChanceBonus > 0f && UnityEngine.Random.value < b.playerCritChanceBonus;
                            int projDmg = projCrit ? Mathf.RoundToInt(pj.damage * 1.55f) : pj.damage;
                            ApplyHitToUnit(b, target, projDmg, pj.isVenom, projCrit);
                        }
                        b.projectiles.RemoveAt(ji);
                    }
                }

                var playerAlive = b.units.Where(u => u.isPlayer && !u.isDying && u.hp > 0).ToList();
                var playerMobileAlive = playerAlive.Where(u => !u.isStructure).ToList();
                var enemyAlive = b.units.Where(u => !u.isPlayer && !u.isDying && u.hp > 0).ToList();

                // Sync real-time Hive Core HP back to colony!
                if (b.kind == BattleKind.InsideHiveDefense)
                {
                    var coreUnit = b.units.Find(u => u.isHiveCore);
                    var homeCol = colonyResolver?.Invoke(b.homeColony);
                    if (coreUnit != null && homeCol != null)
                    {
                        if (b.hasFortressSynergy && coreUnit.hp > 0 && coreUnit.hp < coreUnit.maxHp)
                        {
                            b.fortressRegenAccum += dt;
                            if (b.fortressRegenAccum >= 8.0f)
                            {
                                b.fortressRegenAccum -= 8.0f;
                                coreUnit.hp = Mathf.Min(coreUnit.maxHp, coreUnit.hp + 1);
                                b.popups.Add(new DamagePopupEvent { worldPos = coreUnit.pos + Vector2.up * 0.45f, amount = 1, isHeal = true, labelOverride = "BỘ SÁP +1 HP", lifetime = 0.95f });
                            }
                        }
                        homeCol.hiveHp = Mathf.Max(0, coreUnit.hp);
                    }
                    if (coreUnit != null && coreUnit.hp <= 0)
                    {
                        b.hiveDestroyed = true;
                        FinishBattle(b, false);
                        continue;
                    }
                }

                if (enemyAlive.Count == 0 && b.units.All(u => u.isPlayer || !u.isDying))
                {
                    // If ANY larva was stolen & escaped during Inside-Hive defense -> DEFEAT (NO victory loot!)
                    bool lostLarvae = b.kind == BattleKind.InsideHiveDefense && (b.larvaeLostEscaped > 0 || b.stolenLarvaePending > b.rescuedLarvae);
                    if (lostLarvae) b.larvaeStolenDefeat = true;
                    FinishBattle(b, !lostLarvae);
                    continue;
                }
                if (playerMobileAlive.Count == 0 && b.kind != BattleKind.InsideHiveDefense)
                {
                    FinishBattle(b, false);
                    continue;
                }
                if (playerAlive.Count == 0 && b.kind == BattleKind.InsideHiveDefense)
                {
                    b.hiveDestroyed = true;
                    FinishBattle(b, false);
                    continue;
                }

                // Gentle, strictly bounded separation so units NEVER scatter or fling inside the Hive or Arena!
                bool insideHive = b.kind == BattleKind.InsideHiveDefense;
                ApplySideSeparation(b.kind, playerAlive, insideHive ? 0.50f : 0.62f, dt);
                ApplySideSeparation(b.kind, enemyAlive, insideHive ? 0.52f : 0.68f, dt);

                // AcidRain Wave Hazard: every 4.5s chips 1 HP from living player mobile defenders (PollenMage & Shield counter!)
                if (b.waveHazard == WaveHazardType.AcidRain && b.shieldActiveLeft <= 0f)
                {
                    b.acidRainAccum += dt;
                    if (b.acidRainAccum >= 4.5f)
                    {
                        b.acidRainAccum -= 4.5f;
                        bool showedPopup = false;
                        foreach (var pu in playerMobileAlive)
                        {
                            if (pu.hp <= 1) continue; // chip hazard leaves at least 1 HP so fights stay fair
                            pu.hp--;
                            if (!showedPopup)
                            {
                                showedPopup = true;
                                b.popups.Add(new DamagePopupEvent { worldPos = pu.pos + Vector2.up * 0.4f, amount = 1, isVenom = true, labelOverride = "MƯA AXIT -1", lifetime = 0.85f });
                            }
                        }
                    }
                }

                // Tick Boss & Stronghold Active Signature Skills!
                for (int ui = 0; ui < b.units.Count; ui++)
                {
                    var u = b.units[ui];
                    if (u.isPlayer || u.isDying || u.hp <= 0) continue;
                    TickBossOrStrongholdSkills(b, u, playerAlive, dt);
                }

                // Split player mobile defenders into Combat Soldiers vs Workers for strict Inside-Hive priority!
                var playerSoldiersAlive = insideHive ? playerMobileAlive.Where(u => BeeKingDefs.Roles[u.beeRole].isCombatUnit).ToList() : null;
                var playerWorkersAlive = insideHive ? playerMobileAlive.Where(u => !BeeKingDefs.Roles[u.beeRole].isCombatUnit).ToList() : null;

                foreach (var u in b.units)
                {
                    if (u.isDying || u.hp <= 0 || u.isStructure) continue;
                    if (u.stunLeft > 0f)
                    {
                        u.strikePhaseTimer = 0f;
                        u.pos = ClampPos(b.kind, u.pos);
                        continue;
                    }
                    if (u.attackCooldown > 0f && u.strikePhaseTimer <= 0f)
                    {
                        var chDefTick = BeeKingDefs.GetChapterDef(b.chapter);
                        bool enemyBerserk = !u.isPlayer && !u.isStructure && (chDefTick.hasBerserkEnemies || b.waveHazard == WaveHazardType.BloodMoon) && u.hp * 2 <= u.maxHp;
                        float toxicSlow = (u.isPlayer && b.waveHazard == WaveHazardType.ToxicFog) ? 0.90f : 1f;
                        float rate = (u.slowedLeft > 0f ? 0.65f : 1f) * (u.fervorLeft > 0f ? 1.28f : 1f) * (enemyBerserk ? 1.22f : 1f) * toxicSlow;
                        u.attackCooldown = Mathf.Max(0f, u.attackCooldown - dt * rate);
                    }

                    // STRICT Inside-Hive Priority AI:
                    // 1) If ANY Combat Soldier is alive: soldiers fly out to intercept AND enemies MUST engage soldiers (CANNOT bypass!).
                    // 2) If NO Combat Soldiers remain: enemies MUST attack Workers first!
                    // 3) Only when BOTH Soldiers & Workers are eliminated do enemies destroy the Hive Core & steal larvae!
                    if (insideHive)
                    {
                        if (!u.isPlayer)
                        {
                            if (u.carryingLarva && playerSoldiersAlive.Count == 0)
                            {
                                Vector2 dir = (b.tunnelExitPos - u.pos);
                                float distExit = dir.magnitude;
                                if (distExit <= 0.35f)
                                {
                                    b.larvaeLostEscaped++;
                                    u.carryingLarva = false;
                                    u.hp = 0; u.isDying = true; u.deathProgress = 0.99f;
                                    b.popups.Add(new DamagePopupEvent { worldPos = b.tunnelExitPos, labelOverride = "MẤT 1 ẤU TRÙNG!", isBleed = true, lifetime = 1.5f });
                                    continue;
                                }
                                SmoothFace(u, dir.normalized, dt);
                                u.pos = ClampPos(b.kind, u.pos + u.facing * u.speed * dt);
                                continue;
                            }

                            if (playerSoldiersAlive.Count > 0)
                            {
                                var soldierTgt = FindNearest(u.pos, playerSoldiersAlive, true);
                                if (soldierTgt != null) StepCombatActor(b, u, soldierTgt, dt);
                                u.pos = ClampPos(b.kind, u.pos);
                                continue;
                            }

                            if (playerWorkersAlive.Count > 0)
                            {
                                var workerTgt = FindNearest(u.pos, playerWorkersAlive, false);
                                if (workerTgt != null) StepCombatActor(b, u, workerTgt, dt);
                                u.pos = ClampPos(b.kind, u.pos);
                                continue;
                            }

                            var hiveCore = b.units.Find(c => c.isHiveCore && !c.isDying && c.hp > 0);
                            var col = colonyResolver?.Invoke(b.homeColony);
                            // Half the raiders rush Buồng Ấu Trùng to steal larvae (when larvae exist); others assault Ong Chúa (Lõi Tổ) directly!
                            bool goStealLarva = col != null && col.pendingLarvae > 0 && (u.slotIndex % 2 == 1);
                            if (goStealLarva)
                            {
                                Vector2 toBrood = b.broodChamberPos - u.pos;
                                if (toBrood.magnitude <= 1.15f)
                                {
                                    col.pendingLarvae--;
                                    b.stolenLarvaePending++;
                                    u.carryingLarva = true;
                                    SmoothFace(u, (b.tunnelExitPos - u.pos).normalized, dt * 3f);
                                    b.popups.Add(new DamagePopupEvent { worldPos = u.pos, amount = 0, labelOverride = "BỊ TRỘM ẤU TRÙNG!" });
                                }
                                else
                                {
                                    SmoothFace(u, toBrood.normalized, dt);
                                    u.pos = ClampPos(b.kind, u.pos + u.facing * u.speed * dt);
                                }
                            }
                            else if (hiveCore != null)
                            {
                                Vector2 toQueen = hiveCore.pos - u.pos;
                                if (toQueen.magnitude <= (u.isRangedEnemy ? 2.6f : 1.15f))
                                    StepCombatActor(b, u, hiveCore, dt);
                                else
                                {
                                    SmoothFace(u, toQueen.normalized, dt);
                                    u.pos = ClampPos(b.kind, u.pos + u.facing * u.speed * dt);
                                }
                            }
                            u.pos = ClampPos(b.kind, u.pos);
                            continue;
                        }
                        else
                        {
                            // Friendly units inside hive: Combat soldiers aggressively intercept enemies; Workers hold near Hive Core unless engaged!
                            bool isSoldier = BeeKingDefs.Roles[u.beeRole].isCombatUnit;
                            var eTgt = FindNearest(u.pos, enemyAlive, false);
                            if (isSoldier && eTgt != null)
                            {
                                StepCombatActor(b, u, eTgt, dt);
                            }
                            else if (!isSoldier && eTgt != null)
                            {
                                if (playerSoldiersAlive.Count == 0 || Vector2.Distance(u.pos, eTgt.pos) <= 1.85f)
                                {
                                    StepCombatActor(b, u, eTgt, dt);
                                }
                                else
                                {
                                    // Workers stay calmly tucked behind the Hive Core while soldiers fight!
                                    float wAng = (u.slotIndex % 6) * 1.05f;
                                    Vector2 safePos = ClampPos(b.kind, b.targetChamberPos + new Vector2(Mathf.Cos(wAng) * 0.9f, Mathf.Sin(wAng) * 0.9f));
                                    Vector2 toSafe = safePos - u.pos;
                                    if (toSafe.magnitude > 0.15f)
                                    {
                                        SmoothFace(u, toSafe.normalized, dt);
                                        u.pos = ClampPos(b.kind, u.pos + toSafe.normalized * Mathf.Min(toSafe.magnitude, u.speed * 0.7f * dt));
                                    }
                                }
                            }
                            u.pos = ClampPos(b.kind, u.pos);
                            continue;
                        }
                    }

                    var oppList = u.isPlayer ? enemyAlive : playerAlive;
                    var tgt = FindNearest(u.pos, oppList, !u.isPlayer);
                    if (tgt != null) StepCombatActor(b, u, tgt, dt);
                    u.pos = ClampPos(b.kind, u.pos);
                }

                if (b.kind == BattleKind.InsideHiveDefense && b.units.Count(u => !u.isPlayer) == 0)
                {
                    bool lostLarvae = b.larvaeLostEscaped > 0 || b.stolenLarvaePending > b.rescuedLarvae;
                    if (lostLarvae) b.larvaeStolenDefeat = true;
                    FinishBattle(b, !lostLarvae);
                }
            }
        }

        void TickBossOrStrongholdSkills(SwarmBattle b, CombatUnitState actor, List<CombatUnitState> players, float dt)
        {
            if (players.Count == 0) return;
            bool isBoss = IsBossType(actor.enemyType);
            if (!isBoss && !actor.isStructure) return;

            if (actor.skillTelegraphActive)
            {
                actor.skillTelegraphLeft -= dt;
                if (actor.skillTelegraphLeft <= 0f)
                {
                    actor.skillTelegraphActive = false;
                    ExecuteBossOrStrongholdSkill(b, actor, players);
                }
                return;
            }

            bool hornetEnraged = actor.enemyType == ThreatType.HornetBoss && actor.hp * 2 <= actor.maxHp;
            actor.skillCooldown -= dt * (hornetEnraged ? 1.18f : 1f);
            if (actor.skillCooldown > 0f) return;

            bool isHornetGlobalStun = !actor.isStructure && actor.enemyType == ThreatType.HornetBoss && (actor.bossSkillCycle % 3 == 0);
            bool altSkill = !actor.isStructure && (actor.enemyType == ThreatType.HornetBoss ? (actor.bossSkillCycle % 3 == 1) : (actor.bossSkillCycle % 2 == 1));
            // Orchid Mantis Assassin ALWAYS prioritizes backline healers/ranged (PollenMage -> VenomSpitter -> furthest back bee)!
            var backlineFocus = players
                .OrderByDescending(p => p.beeRole == BeeRole.PollenMage ? 3 : (p.beeRole == BeeRole.VenomSpitter ? 2 : (p.beeRole == BeeRole.WindAssassin ? 1 : 0)))
                .ThenBy(p => p.pos.x)
                .First();
            var frontFocus = players.OrderByDescending(p => p.pos.x).First();
            var focus = actor.enemyType == ThreatType.OrchidMantisMiniBoss ? backlineFocus
                      : actor.enemyType == ThreatType.StagBeetleMiniBoss ? frontFocus
                      : (altSkill ? backlineFocus : players[UnityEngine.Random.Range(0, players.Count)]);
            bool usesTargetPoint = actor.isStructure || altSkill
                || actor.enemyType == ThreatType.HornetBoss
                || actor.enemyType == ThreatType.SpiderQueenBoss
                || actor.enemyType == ThreatType.OrchidMantisMiniBoss
                || actor.enemyType == ThreatType.StagBeetleMiniBoss
                || actor.enemyType == ThreatType.DragonflyMiniBoss;
            actor.skillTargetPos = isHornetGlobalStun ? Vector2.zero : (usesTargetPoint ? focus.pos : actor.pos);
            actor.skillTelegraphActive = true;
            actor.skillTelegraphLeft = isHornetGlobalStun ? 1.55f : (actor.enemyType == ThreatType.OrchidMantisMiniBoss ? 1.15f : 1.35f);
            actor.skillCooldown = actor.isStructure ? 10.5f
                : actor.enemyType == ThreatType.AntQueenBoss ? 6.0f
                : (isHornetGlobalStun ? (hornetEnraged ? 9.2f : 10.5f) : (hornetEnraged ? 6.6f : 7.8f));

            string warn = actor.isStructure ? "Ổ ĐỊCH: BÁO ĐỘNG & PHÁO AXIT!"
                : actor.enemyType == ThreatType.AntQueenBoss ? "KIẾN CHÚA: GỌI QUÂN ĐẠI ĐÀN LIÊN TỤC!"
                : actor.enemyType == ThreatType.SpiderQueenBoss ? (altSkill ? "NHỆN CHÚA: PHUN NỌC ĐỘC & GIĂNG TƠ!" : "NHỆN CHÚA: BẮN LƯỚI TƠ ĐỘC TRÓI ĐÀN!")
                : actor.enemyType == ThreatType.OrchidMantisMiniBoss ? "BOSS BỌ NGỰA: ÁM SÁT LẺN RA HÀNG SAU!"
                : actor.enemyType == ThreatType.StagBeetleMiniBoss ? "BOSS BỌ SỪNG: XUNG PHONG ĐẨY LÙI & DẬM ĐẤT CHOÁNG!"
                : actor.enemyType == ThreatType.DragonflyMiniBoss ? "BOSS CHUỒN CHUỒN: LOẠN VŨ CHÉM XOÁY!"
                : isHornetGlobalStun ? "ĐẠI BOSS: LÔI ĐÌNH ĐẾ VƯƠNG — SÁT THƯƠNG & CHOÁNG TOÀN SÂN 1.5s!"
                : (altSkill ? "ĐẠI BOSS: BÃO ĐỘC HOÀNG KIM CÀN QUÉT!" : (hornetEnraged ? "ĐẠI BOSS: CUỒNG NỘ ĐỘC CHÂM THIÊN GIÁNG!" : "ĐẠI BOSS: ĐỘC CHÂM THIÊN GIÁNG!"));
            b.activeBossSkillBanner = warn;
            b.bossBannerLeft = isHornetGlobalStun ? 3.2f : 2.5f;

            b.vfxEvents.Add(new CombatVfxEvent
            {
                vfxId = b.NextUid("tele"),
                kind = isHornetGlobalStun ? CombatVfxKind.GlobalStunTelegraph : CombatVfxKind.AcidMortarTelegraph,
                worldPos = actor.skillTargetPos,
                radius = isHornetGlobalStun ? 8.8f : (actor.enemyType == ThreatType.HornetBoss ? 3.6f : (actor.enemyType == ThreatType.OrchidMantisMiniBoss ? 2.65f : 3.4f)),
                duration = isHornetGlobalStun ? 1.50f : (actor.enemyType == ThreatType.OrchidMantisMiniBoss ? 1.10f : 1.30f),
                color = isHornetGlobalStun ? new Color(1f, 0.24f, 0.14f, 0.94f)
                      : actor.enemyType == ThreatType.DragonflyMiniBoss ? new Color(0.22f, 0.95f, 0.72f, 0.88f)
                      : actor.enemyType == ThreatType.SpiderQueenBoss ? new Color(0.75f, 0.28f, 0.95f, 0.88f)
                      : actor.enemyType == ThreatType.AntQueenBoss ? new Color(1f, 0.42f, 0.16f, 0.88f)
                      : actor.enemyType == ThreatType.StagBeetleMiniBoss ? new Color(1f, 0.72f, 0.20f, 0.88f)
                      : new Color(1f, 0.20f, 0.36f, 0.90f)
            });
            b.popups.Add(new DamagePopupEvent { worldPos = actor.pos + Vector2.up * 0.5f, labelOverride = warn, lifetime = 1.45f });
            OnAudioEvent?.Invoke("BossTelegraph");
        }

        // Sweeping Charge ("Càn Lướt") helper: boss lunges across the battlefield slashing/trampling EVERY bee along the charge corridor!
        void ExecuteBossChargeSweep(SwarmBattle b, CombatUnitState actor, List<CombatUnitState> players, Vector2 targetPos, float maxChargeDist, float corridorRadius, int dmg, bool isVenom, bool applySlow, Color vfxColor, CombatVfxKind vfxKind, string bannerText)
        {
            Vector2 start = actor.pos;
            Vector2 delta = targetPos - start;
            float dist = delta.magnitude;
            Vector2 dir = dist > 0.05f ? delta / dist : Vector2.left;
            Vector2 end = ClampPos(b.kind, start + dir * Mathf.Min(Mathf.Max(2.4f, dist + 0.8f), maxChargeDist));
            actor.facing = dir;
            actor.pos = end;
            actor.attackAnimLeft = 0.65f;

            // Spawn 1 clean subtle trail streak at midpoint + 1 weighty full impact at landing (clean, no visual spam!)
            Vector2 midPt = Vector2.Lerp(start, end, 0.45f);
            b.vfxEvents.Add(new CombatVfxEvent
            {
                vfxId = b.NextUid("swpt"),
                kind = vfxKind,
                worldPos = midPt,
                radius = corridorRadius * 0.58f,
                duration = 0.42f,
                color = new Color(vfxColor.r, vfxColor.g, vfxColor.b, 0.65f)
            });
            b.vfxEvents.Add(new CombatVfxEvent
            {
                vfxId = b.NextUid("swp"),
                kind = vfxKind,
                worldPos = end,
                radius = corridorRadius * 1.05f,
                duration = 0.62f,
                color = vfxColor
            });

            Vector2 ab = end - start;
            float abLenSq = Mathf.Max(0.001f, ab.sqrMagnitude);
            foreach (var p in players)
            {
                if (p.isDying || p.hp <= 0) continue;
                float proj = Mathf.Clamp01(Vector2.Dot(p.pos - start, ab) / abLenSq);
                Vector2 closest = start + ab * proj;
                if (Vector2.Distance(p.pos, closest) <= corridorRadius)
                {
                    ApplyHitToUnit(b, p, dmg, isVenom, false);
                    if (applySlow) p.slowedLeft = Mathf.Max(p.slowedLeft, 2.4f);
                    // Slight bounded knock-aside so the charge visibly parts the line without flinging anyone
                    Vector2 sidePush = p.pos - closest;
                    if (sidePush.sqrMagnitude < 0.01f) sidePush = new Vector2(-dir.y, dir.x);
                    p.pos = ClampPos(b.kind, p.pos + sidePush.normalized * 0.55f);
                }
            }
            b.popups.Add(new DamagePopupEvent { worldPos = end + Vector2.up * 0.45f, labelOverride = bannerText, lifetime = 1.3f });
        }

        void ExecuteBossOrStrongholdSkill(SwarmBattle b, CombatUnitState actor, List<CombatUnitState> players)
        {
            if (actor.isStructure)
            {
                // 1) Acid Mortar Blast at telegraphed circle
                b.vfxEvents.Add(new CombatVfxEvent
                {
                    vfxId = b.NextUid("blast"),
                    kind = CombatVfxKind.AcidMortarBlast,
                    worldPos = actor.skillTargetPos,
                    radius = 2.6f,
                    duration = 0.85f,
                    color = new Color(0.70f, 1f, 0.20f, 0.92f)
                });
                foreach (var p in players)
                {
                    if (Vector2.Distance(p.pos, actor.skillTargetPos) <= 2.6f)
                        ApplyHitToUnit(b, p, Mathf.Max(5, actor.attack), true, false);
                }

                // 2) Alarm Wave: gentle reinforcement cap (1..2 per wave, max 3 waves)
                int maxActiveEnemies = 6 + (b.chapter + 1) / 2;
                int waveAdd = b.chapter >= 4 ? 2 : 1;
                if (actor.garrisonSummonsDone < 3 && b.units.Count(u => !u.isPlayer && !u.isDying && !u.isStructure) < maxActiveEnemies)
                {
                    actor.garrisonSummonsDone++;
                    b.vfxEvents.Add(new CombatVfxEvent
                    {
                        vfxId = b.NextUid("alarm"),
                        kind = CombatVfxKind.StrongholdAlarm,
                        worldPos = actor.pos,
                        radius = 3.0f,
                        duration = 1.0f,
                        color = new Color(1f, 0.30f, 0.18f, 0.90f)
                    });
                    var shDef = BeeKingDefs.Nodes[b.mapNode];
                    ThreatType gType = shDef.garrisonEnemyType;
                    var gCat = BeeKingDefs.Enemies.TryGetValue(gType, out var gce) ? gce : BeeKingDefs.Enemies[ThreatType.AntRaider];
                    int reg = Mathf.Max(1, b.chapter);
                    for (int k = 0; k < waveAdd; k++)
                    {
                        b.units.Add(new CombatUnitState
                        {
                            unitId = b.NextUid("gar"),
                            isPlayer = false,
                            enemyType = gType,
                            labelVi = $"Tiếp Viện {gCat.nameVi}",
                            pos = ClampPos(b.kind, actor.pos + new Vector2(-1.1f - (k / 2) * 0.5f, (k % 2 == 0 ? -0.95f : 0.95f))),
                            facing = Vector2.left,
                            hp = 22 + reg * 4,
                            maxHp = 22 + reg * 4,
                            attack = 3 + reg / 3,
                            speed = gCat.speedMps,
                            attackRange = gCat.attackRange,
                            attackInterval = gCat.attackInterval,
                            slotIndex = b.units.Count
                        });
                    }
                    b.popups.Add(new DamagePopupEvent { worldPos = actor.pos, labelOverride = $"+{waveAdd} HỘ VỆ Ổ ĐỊCH!", lifetime = 1.3f });
                }
                OnAudioEvent?.Invoke("BossDive");
                return;
            }

            int hornetCycle = actor.bossSkillCycle % 3;
            bool altSkill = (actor.bossSkillCycle % 2 == 1);
            actor.bossSkillCycle++;

            if (actor.enemyType == ThreatType.AntQueenBoss)
            {
                // KIẾN CHÚA: GỌI QUÂN LÊN LIÊN TỤC MỖI CHU KỲ (+3..4 Kiến Lửa cuồng nhiệt) + Sóng Pheromone (& hỗ trợ phun axit xen kẽ)!
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("antsw"), kind = CombatVfxKind.AntPheromoneRoar, worldPos = actor.pos, radius = 3.5f, duration = 0.65f, color = new Color(0.98f, 0.34f, 0.12f, 0.94f) });
                foreach (var allyEnemy in b.units)
                    if (!allyEnemy.isPlayer && !allyEnemy.isDying && !allyEnemy.isStructure) allyEnemy.fervorLeft = Mathf.Max(allyEnemy.fervorLeft, 4.0f);
                int curMinions = b.units.Count(u => !u.isPlayer && !u.isDying && !u.isStructure);
                int toSpawn = Mathf.Clamp(14 - curMinions, 0, altSkill ? 3 : 4);
                for (int k = 0; k < toSpawn; k++)
                {
                    b.units.Add(new CombatUnitState
                    {
                        unitId = b.NextUid("antm"),
                        isPlayer = false,
                        enemyType = ThreatType.AntRaider,
                        labelVi = "Kiến Lính Đàn Đông",
                        pos = ClampPos(b.kind, actor.pos + new Vector2(-0.8f - (k % 2) * 0.55f, -1.35f + k * 0.75f)),
                        facing = Vector2.left,
                        hp = 24 + b.chapter * 2,
                        maxHp = 24 + b.chapter * 2,
                        attack = 3 + b.chapter / 3,
                        speed = 2.55f,
                        attackRange = 1.0f,
                        attackInterval = 1.80f,
                        fervorLeft = 4.0f,
                        slotIndex = b.units.Count
                    });
                }
                if (altSkill)
                {
                    b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("anta"), kind = CombatVfxKind.AcidMortarBlast, worldPos = actor.skillTargetPos, radius = 2.8f, duration = 0.70f, color = new Color(0.96f, 0.44f, 0.10f, 0.94f) });
                    foreach (var p in players)
                        if (Vector2.Distance(p.pos, actor.skillTargetPos) <= 2.8f) ApplyHitToUnit(b, p, actor.attack, true, false);
                }
                b.popups.Add(new DamagePopupEvent { worldPos = actor.pos + Vector2.up * 0.4f, labelOverride = toSpawn > 0 ? $"+{toSpawn} BẦY KIẾN ĐẠI ĐÀN!" : "HIỆU LỆNH CUỒNG NHIỆT!", lifetime = 1.35f });
                OnAudioEvent?.Invoke("AntTrail");
                OnCombatJuiceEvent?.Invoke(2);
            }
            else if (actor.enemyType == ThreatType.SpiderQueenBoss)
            {
                // NHỆN CHÚA: NHẢ ĐỘC & BẮN TƠ TẦM XA (Bắn mạng nhện trói đàn + phun loạt cầu nọc độc ăn mòn!)
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("web"), kind = CombatVfxKind.SpiderWebSnare, worldPos = actor.skillTargetPos, radius = 3.6f, duration = 1.15f, color = new Color(0.84f, 0.68f, 0.98f, 0.94f) });
                foreach (var p in players)
                {
                    if (Vector2.Distance(p.pos, actor.skillTargetPos) <= 3.6f)
                    {
                        ApplyHitToUnit(b, p, actor.attack, true, false);
                        p.slowedLeft = Mathf.Max(p.slowedLeft, 4.2f);
                    }
                }
                if (altSkill)
                {
                    // Nhả độc diện rộng nổ ngay tại cụm ong bị trói!
                    b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("spven"), kind = CombatVfxKind.AcidMortarBlast, worldPos = actor.skillTargetPos, radius = 3.0f, duration = 0.75f, color = new Color(0.56f, 0.96f, 0.22f, 0.92f) });
                    foreach (var p in players)
                        if (Vector2.Distance(p.pos, actor.skillTargetPos) <= 3.0f) ApplyHitToUnit(b, p, Mathf.Max(3, actor.attack - 1), true, false);
                }
                int bolts = Mathf.Min(altSkill ? 5 : 4, players.Count);
                for (int i = 0; i < bolts; i++)
                {
                    var t = players[i % players.Count];
                    b.projectiles.Add(new CombatProjectileState
                    {
                        projId = b.NextUid("spb"),
                        fromPlayer = false,
                        isEnemyAcid = true,
                        startPos = actor.pos,
                        endPos = t.pos,
                        targetUnitId = t.unitId,
                        damage = Mathf.Max(3, actor.attack - 1),
                        duration = 0.38f
                    });
                }
                b.popups.Add(new DamagePopupEvent { worldPos = actor.skillTargetPos, labelOverride = altSkill ? "PHUN NỌC & GIĂNG TƠ ĐỘC!" : "BẮN LƯỚI TƠ TRÓI ĐÀN!", lifetime = 1.25f });
                OnAudioEvent?.Invoke("SilkSnare");
                OnCombatJuiceEvent?.Invoke(2);
            }
            else if (actor.enemyType == ThreatType.OrchidMantisMiniBoss)
            {
                // BỌ NGỰA PHONG LAN: SÁT THỦ LẺN RA HÀNG PHÍA SAU ("Ám Sát Hậu Tuyến") -> Tốc biến sau lưng hậu tuyến & song trảm chữ X!
                Vector2 assassinPos = ClampPos(b.kind, actor.skillTargetPos + new Vector2(-1.05f, altSkill ? 0.55f : -0.55f));
                actor.pos = assassinPos;
                actor.facing = Vector2.right;
                actor.attackAnimLeft = 0.65f;
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("slash1"), kind = CombatVfxKind.BossSlashRing, worldPos = actor.skillTargetPos, radius = 2.75f, duration = 0.46f, color = new Color(0.98f, 0.16f, 0.44f, 0.96f) });
                foreach (var p in players)
                {
                    if (Vector2.Distance(p.pos, actor.skillTargetPos) <= 2.75f || Vector2.Distance(p.pos, actor.pos) <= 2.1f)
                        ApplyHitToUnit(b, p, actor.attack + 3, false, true);
                }
                b.popups.Add(new DamagePopupEvent { worldPos = actor.skillTargetPos + Vector2.up * 0.45f, labelOverride = "ÁM SÁT HẬU TUYẾN!", lifetime = 1.30f });
                if (actor.isMutated) actor.hp = Mathf.Min(actor.maxHp, actor.hp + 10);
                OnAudioEvent?.Invoke("BossDive");
                OnCombatJuiceEvent?.Invoke(2);
            }
            else if (actor.enemyType == ThreatType.StagBeetleMiniBoss)
            {
                // BỌ SỪNG THÉP: LAO VỀ PHÍA TRƯỚC ĐẨY LÙI MỌI THỨ -> DẬM ĐẤT ĐỊA CHẤN LÀM CHOÁNG!
                actor.armorBuffLeft = 3.0f;
                Vector2 start = actor.pos;
                Vector2 delta = actor.skillTargetPos - start;
                Vector2 dir = delta.sqrMagnitude > 0.05f ? delta.normalized : Vector2.left;
                Vector2 end = ClampPos(b.kind, start + dir * Mathf.Min(Mathf.Max(3.0f, delta.magnitude + 1.0f), 4.8f));
                actor.facing = dir;
                actor.pos = end;
                actor.attackAnimLeft = 0.70f;

                // Phase 1: Plow straight through every bee in path & KNOCK EVERYTHING BACK!
                Vector2 ab = end - start;
                float abLenSq = Mathf.Max(0.001f, ab.sqrMagnitude);
                foreach (var p in players)
                {
                    if (p.isDying || p.hp <= 0) continue;
                    float proj = Mathf.Clamp01(Vector2.Dot(p.pos - start, ab) / abLenSq);
                    Vector2 closest = start + ab * proj;
                    if (Vector2.Distance(p.pos, closest) <= 2.45f)
                    {
                        ApplyHitToUnit(b, p, actor.attack + 1, false, false);
                        Vector2 pushDir = (p.pos - closest).sqrMagnitude > 0.02f ? ((p.pos - closest).normalized * 0.55f + dir * 0.85f).normalized : dir;
                        p.pos = ClampPos(b.kind, p.pos + pushDir * 1.75f);
                    }
                }

                // Phase 2: Heavy Ground Stomp at landing -> Seismic Crater + 1.25s Stun!
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("shock"), kind = CombatVfxKind.BeetleShockwave, worldPos = end, radius = 3.55f, duration = 0.78f, color = new Color(0.98f, 0.68f, 0.18f, 0.96f) });
                foreach (var p in players)
                {
                    if (p.isDying || p.hp <= 0) continue;
                    if (Vector2.Distance(p.pos, end) <= 3.55f)
                    {
                        ApplyHitToUnit(b, p, actor.attack + 1, false, false);
                        p.stunLeft = Mathf.Max(p.stunLeft, 1.25f);
                        p.slowedLeft = Mathf.Max(p.slowedLeft, 2.2f);
                    }
                }
                b.popups.Add(new DamagePopupEvent { worldPos = end + Vector2.up * 0.45f, labelOverride = "XUNG PHONG · DẬM ĐẤT CHOÁNG 1.25s!", lifetime = 1.35f });
                OnAudioEvent?.Invoke("ShieldOn");
                OnCombatJuiceEvent?.Invoke(2);
            }
            else if (actor.enemyType == ThreatType.DragonflyMiniBoss)
            {
                // CHUỒN CHUỒN BÃO NGỌC: CHÉM XOÁY ("Loạn Vũ Chém Xoáy") -> Lướt vào đội hình chém xoáy 360° + phóng phi tiêu gió!
                Vector2 sweepEnd = ClampPos(b.kind, Vector2.Lerp(actor.pos, actor.skillTargetPos, 0.68f));
                actor.pos = sweepEnd;
                actor.attackAnimLeft = 0.62f;
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("vort"), kind = CombatVfxKind.WindVortex, worldPos = sweepEnd, radius = 3.55f, duration = 0.60f, color = new Color(0.24f, 0.94f, 0.80f, 0.95f) });
                foreach (var p in players)
                {
                    if (p.isDying || p.hp <= 0) continue;
                    if (Vector2.Distance(p.pos, sweepEnd) <= 3.55f)
                    {
                        ApplyHitToUnit(b, p, actor.attack + 2, false, false);
                        Vector2 outDir = (p.pos - sweepEnd).sqrMagnitude > 0.01f ? (p.pos - sweepEnd).normalized : Vector2.left;
                        p.pos = ClampPos(b.kind, p.pos + outDir * 0.65f);
                    }
                }
                int darts = Mathf.Min(5, players.Count);
                for (int i = 0; i < darts; i++)
                {
                    var t = players[i % players.Count];
                    Vector2 d = t.pos - actor.pos;
                    if (d.sqrMagnitude > 0.001f) actor.facing = d.normalized;
                    b.projectiles.Add(new CombatProjectileState
                    {
                        projId = b.NextUid("wd"),
                        fromPlayer = false,
                        isWindDart = true,
                        startPos = actor.pos,
                        endPos = t.pos,
                        targetUnitId = t.unitId,
                        damage = Mathf.Max(3, actor.attack - 1),
                        duration = 0.34f
                    });
                }
                b.popups.Add(new DamagePopupEvent { worldPos = sweepEnd + Vector2.up * 0.45f, labelOverride = "LOẠN VŨ CHÉM XOÁY!", lifetime = 1.25f });
                OnAudioEvent?.Invoke("WindPulse");
                OnCombatJuiceEvent?.Invoke(2);
            }
            else if (actor.enemyType == ThreatType.HornetBoss)
            {
                if (hornetCycle == 0)
                {
                    // SIGNATURE FINAL BOSS SKILL: LÔI ĐÌNH ĐẾ VƯƠNG — Map-Wide Damage + 1.5s Arena-Wide Stun!
                    b.vfxEvents.Add(new CombatVfxEvent
                    {
                        vfxId = b.NextUid("gstorm"),
                        kind = CombatVfxKind.GlobalStunStorm,
                        worldPos = actor.pos,
                        radius = 8.6f,
                        duration = 0.88f,
                        color = new Color(1f, 0.78f, 0.18f, 0.98f)
                    });
                    int globalDmg = Mathf.Max(5, Mathf.RoundToInt(actor.attack * 0.62f));
                    foreach (var p in players)
                    {
                        if (p.isDying || p.hp <= 0 || p.isStructure) continue;
                        ApplyHitToUnit(b, p, globalDmg, false, false);
                        if (!p.isDying && p.hp > 0)
                        {
                            p.stunLeft = Mathf.Max(p.stunLeft, 1.5f);
                            p.strikePhaseTimer = 0f;
                        }
                    }
                    b.popups.Add(new DamagePopupEvent { worldPos = new Vector2(-1.2f, 0.6f), labelOverride = "LÔI ĐÌNH ĐẾ VƯƠNG · CHOÁNG TOÀN SÂN 1.5s!", lifetime = 1.65f });
                }
                else if (hornetCycle == 1)
                {
                    ExecuteBossChargeSweep(b, actor, players, actor.skillTargetPos, 4.6f, 2.55f, actor.attack + 2, true, true,
                        new Color(1f, 0.64f, 0.12f, 0.96f), CombatVfxKind.HornetImperialDive, "BÃO ĐỘC HOÀNG KIM!");
                }
                else
                {
                    actor.pos = ClampPos(b.kind, Vector2.Lerp(actor.pos, actor.skillTargetPos, 0.55f));
                    b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("dive"), kind = CombatVfxKind.HornetImperialDive, worldPos = actor.skillTargetPos, radius = 3.8f, duration = 0.68f, color = new Color(1f, 0.54f, 0.12f, 0.96f) });
                    foreach (var p in players)
                        if (Vector2.Distance(p.pos, actor.skillTargetPos) <= 3.6f) ApplyHitToUnit(b, p, actor.attack + 3, true, false);
                    if (b.units.Count(u => !u.isPlayer && !u.isDying && !u.isStructure) < 8)
                    {
                        int guardAdd = 2;
                        for (int k = 0; k < guardAdd; k++)
                        {
                            b.units.Add(new CombatUnitState
                            {
                                unitId = b.NextUid("hg"),
                                isPlayer = false,
                                enemyType = ThreatType.HornetHunter,
                                labelVi = "Hộ Vệ Bắp Cày",
                                pos = ClampPos(b.kind, actor.pos + new Vector2(0.8f, -1.1f + k * 1.1f)),
                                facing = Vector2.left,
                                hp = 46,
                                maxHp = 46,
                                attack = 5,
                                speed = 2.6f,
                                attackRange = 1.25f,
                                attackInterval = 2.05f,
                                slotIndex = b.units.Count
                            });
                        }
                        b.popups.Add(new DamagePopupEvent { worldPos = actor.pos, labelOverride = $"+{guardAdd} HỘ VỆ BẮP CÀY!", lifetime = 1.3f });
                    }
                }
                OnAudioEvent?.Invoke("BossDive");
                OnCombatJuiceEvent?.Invoke(2);
            }
        }

        void SmoothFace(CombatUnitState u, Vector2 targetDir, float dt)
        {
            if (targetDir.sqrMagnitude < 0.0001f) return;
            targetDir.Normalize();
            if (u.facing.sqrMagnitude < 0.0001f) { u.facing = targetDir; return; }
            float curAng = Mathf.Atan2(u.facing.y, u.facing.x) * Mathf.Rad2Deg;
            float dstAng = Mathf.Atan2(targetDir.y, targetDir.x) * Mathf.Rad2Deg;
            float nextAng = Mathf.MoveTowardsAngle(curAng, dstAng, 420f * dt);
            float rad = nextAng * Mathf.Deg2Rad;
            u.facing = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        void ApplySideSeparation(BattleKind kind, List<CombatUnitState> side, float minSep, float dt)
        {
            float maxPush = kind == BattleKind.InsideHiveDefense ? 0.022f : 0.055f;
            for (int i = 0; i < side.Count; i++)
            {
                var a = side[i];
                if (a.isStructure || a.strikePhaseTimer > 0f) continue;
                for (int j = i + 1; j < side.Count; j++)
                {
                    var bUnit = side[j];
                    if (bUnit.isStructure || bUnit.strikePhaseTimer > 0f) continue;
                    Vector2 d = a.pos - bUnit.pos;
                    float dist = d.magnitude;
                    if (dist < minSep && dist > 0.001f)
                    {
                        float mag = Mathf.Min(maxPush, (minSep - dist) * 1.35f * dt);
                        Vector2 push = (d / dist) * mag;
                        a.pos = ClampPos(kind, a.pos + push);
                        bUnit.pos = ClampPos(kind, bUnit.pos - push);
                    }
                }
            }
        }

        void StepCombatActor(SwarmBattle b, CombatUnitState u, CombatUnitState target, float dt)
        {
            Vector2 diff = target.pos - u.pos;
            float dist = diff.magnitude;
            Vector2 dir = dist > 0.01f ? diff / dist : u.facing;
            SmoothFace(u, dir, dt);

            bool insideHive = b.kind == BattleKind.InsideHiveDefense;
            bool isRanged = (u.isPlayer && (u.beeRole == BeeRole.VenomSpitter || u.beeRole == BeeRole.PollenMage)) || (!u.isPlayer && u.isRangedEnemy);

            // Stable deterministic angular standoff slot (NEVER oscillates frame-to-frame inside the hive!)
            float spreadAngle = (u.slotIndex % 7 - 3f) * 0.30f;
            float targetAngle = insideHive
                ? (u.isPlayer ? 0.35f + spreadAngle : Mathf.PI + 0.35f + spreadAngle)
                : (u.isPlayer ? Mathf.PI + spreadAngle : spreadAngle);

            // Role-calibrated combat line geometry:
            // ArmorTank (1.0m frontline!) -> Guard (1.12m) -> WindAssassin (1.65m safe behind tank!) -> VenomSpitter (4.65m) -> PollenMage (6.15m artillery!)
            float standoffRadius;
            if (isRanged)
            {
                if (u.isPlayer && u.beeRole == BeeRole.PollenMage) standoffRadius = insideHive ? 3.35f : 6.15f;
                else if (u.isPlayer && u.beeRole == BeeRole.VenomSpitter) standoffRadius = insideHive ? 2.90f : 4.65f;
                else standoffRadius = insideHive ? 2.40f : 3.05f;
            }
            else if (u.isPlayer && u.beeRole == BeeRole.ArmorTank)
            {
                standoffRadius = target.isStructure ? 1.15f : (insideHive ? 0.88f : 0.92f);
            }
            else if (u.isPlayer && u.beeRole == BeeRole.WindAssassin)
            {
                standoffRadius = target.isStructure ? 1.55f : (insideHive ? 1.42f : 1.65f);
            }
            else
            {
                standoffRadius = target.isStructure ? 1.40f : (insideHive ? 1.00f : 1.16f);
            }

            Vector2 standoffPos = ClampPos(b.kind, target.pos + new Vector2(Mathf.Cos(targetAngle), Mathf.Sin(targetAngle)) * standoffRadius);

            const float StrikeDuration = 0.62f;
            if (u.strikePhaseTimer > 0f)
            {
                u.strikePhaseTimer = Mathf.Max(0f, u.strikePhaseTimer - dt);
                float t = 1f - (u.strikePhaseTimer / StrikeDuration);

                // Keep nose strictly locked onto target during the whole attack animation!
                u.facing = dir;

                if (isRanged)
                {
                    float offset = t < 0.30f ? Mathf.Lerp(0f, -0.14f, t / 0.30f) : Mathf.Lerp(-0.14f, 0.06f, Mathf.Sin((t - 0.30f) / 0.70f * Mathf.PI));
                    u.pos = ClampPos(b.kind, Vector2.MoveTowards(u.pos, u.strikeStartPos + dir * offset, u.speed * 0.6f * dt));
                    if (t >= 0.34f && !u.strikeDamageApplied)
                    {
                        u.strikeDamageApplied = true;
                        bool isPollen = u.isPlayer && u.beeRole == BeeRole.PollenMage;
                        Vector2 fireOrigin = u.pos + dir * 0.28f;
                        Vector2 bombEndPos = target.pos;
                        string bombTargetId = target.unitId;
                        if (isPollen)
                        {
                            // SMART TRIAGE: PollenMage ALWAYS prioritizes lobbing the Pollen Bomb onto the LOWEST-HP injured ally!
                            var lowestAlly = b.units
                                .Where(a => a.isPlayer && !a.isStructure && !a.isDying && a.hp > 0 && a.hp < a.maxHp)
                                .OrderBy(a => a.hp / (float)Mathf.Max(1, a.maxHp))
                                .ThenBy(a => a.hp)
                                .FirstOrDefault();
                            if (lowestAlly != null)
                            {
                                bombEndPos = lowestAlly.pos;
                                bombTargetId = lowestAlly.unitId;
                                Vector2 toAlly = lowestAlly.pos - u.pos;
                                if (toAlly.sqrMagnitude > 0.01f) u.facing = toAlly.normalized;
                            }
                        }
                        b.projectiles.Add(new CombatProjectileState
                        {
                            projId = b.NextUid("pj"),
                            fromPlayer = u.isPlayer,
                            isVenom = u.isPlayer && !isPollen,
                            isPollenHeal = isPollen,
                            isEnemyAcid = !u.isPlayer,
                            startPos = fireOrigin,
                            endPos = bombEndPos,
                            targetUnitId = bombTargetId,
                            damage = u.attack,
                            duration = isPollen ? 0.64f : (u.isPlayer ? 0.42f : 0.38f)
                        });
                        // Organic twin liquid venom spray droplets arcing alongside main globule (NO laser!)
                        if (u.isPlayer && !isPollen)
                        {
                            Vector2 perp = new Vector2(-dir.y, dir.x);
                            bool twinTriggered = b.hasTwinVenomBolt && UnityEngine.Random.value < 0.25f;
                            CombatUnitState secTarget = target;
                            if (twinTriggered)
                            {
                                var altEnemy = b.units.FirstOrDefault(e => !e.isPlayer && !e.isDying && e.hp > 0 && e != target && Vector2.Distance(e.pos, target.pos) <= 3.6f);
                                if (altEnemy != null) secTarget = altEnemy;
                            }
                            b.projectiles.Add(new CombatProjectileState
                            {
                                projId = b.NextUid("pjd"),
                                fromPlayer = true,
                                isVenom = true,
                                startPos = fireOrigin + perp * 0.12f,
                                endPos = secTarget.pos + (twinTriggered ? Vector2.zero : perp * 0.18f),
                                targetUnitId = secTarget.unitId,
                                damage = twinTriggered ? Mathf.Max(1, Mathf.RoundToInt(u.attack * 0.75f)) : 0,
                                duration = twinTriggered ? 0.44f : 0.48f
                            });
                            if (twinTriggered)
                                b.popups.Add(new DamagePopupEvent { worldPos = u.pos + Vector2.up * 0.42f, amount = 0, isVenom = true, labelOverride = "SONG TIỄN!", lifetime = 0.72f });
                        }
                    }
                    return;
                }

                // Calm, tightly bounded rhythmic melee strike: Short forward jab (0..0.38) -> Impact -> Smooth return to strikeStartPos (NEVER flings!)
                float jabDist = (u.isPlayer && u.beeRole == BeeRole.WindAssassin) ? 0.42f : 0.30f;
                Vector2 hitPoint = ClampPos(b.kind, u.strikeStartPos + dir * Mathf.Min(jabDist, Mathf.Max(0.12f, dist - 0.55f)));
                if (t < 0.38f)
                {
                    float uDash = Mathf.SmoothStep(0f, 1f, t / 0.38f);
                    u.pos = ClampPos(b.kind, Vector2.Lerp(u.strikeStartPos, hitPoint, uDash));
                }
                else
                {
                    if (!u.strikeDamageApplied)
                    {
                        u.strikeDamageApplied = true;
                        u.attackAnimLeft = 0.35f;
                        float critChance = u.isPlayer
                            ? (u.beeRole == BeeRole.WindAssassin ? 0.35f + b.playerCritChanceBonus : b.playerCritChanceBonus)
                            : 0f;
                        bool isCrit = critChance > 0f && UnityEngine.Random.value < critChance;
                        float critMul = (u.isPlayer && u.beeRole == BeeRole.WindAssassin) ? 1.8f : 1.55f;
                        int dmg = isCrit ? Mathf.RoundToInt(u.attack * critMul) : u.attack;
                        if (u.isPlayer && b.kind == BattleKind.InsideHiveDefense && b.hasHiveFortress)
                            dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 1.12f));
                        if (isCrit && u.isPlayer && b.hasAssassinCritReset)
                            u.attackCooldown *= 0.75f;
                        bool enemyExecuteStrike = false;
                        if (!u.isPlayer && !u.isStructure)
                        {
                            u.meleeStrikeCount++;
                            // DEADLY SINGLE-TARGET EXECUTION STRIKES (>=20 dmg to ONE bee — enough to 1-shot a 20-HP Guard unless tanked by ArmorTank or Shield!)
                            if (u.enemyType == ThreatType.MantisSoldier)
                            {
                                dmg = Mathf.Max(20, u.attack);
                                enemyExecuteStrike = true;
                            }
                            else if ((u.enemyType == ThreatType.OrchidMantisMiniBoss || u.enemyType == ThreatType.StagBeetleMiniBoss || u.enemyType == ThreatType.HornetBoss) && u.meleeStrikeCount % 4 == 0)
                            {
                                dmg = u.enemyType == ThreatType.HornetBoss ? 22 : 20;
                                enemyExecuteStrike = true;
                            }
                            else if ((u.enemyType == ThreatType.HornetHunter || u.enemyType == ThreatType.RivalColony) && u.meleeStrikeCount % 5 == 0)
                            {
                                dmg = 18;
                                enemyExecuteStrike = true;
                            }
                        }
                        ApplyHitToUnit(b, target, dmg, false, isCrit || enemyExecuteStrike);
                        if (enemyExecuteStrike)
                            b.popups.Add(new DamagePopupEvent { worldPos = target.pos + Vector2.up * 0.55f, amount = dmg, isBleed = true, labelOverride = $"KẾT LIỄU -{dmg}!", lifetime = 1.15f });

                        // ArmorTank reflective Wax Armor passive + ThornCarapace Roguelike Blessing
                        if (target.isPlayer && !u.isPlayer && !u.isStructure)
                        {
                            int thornDmg = (target.beeRole == BeeRole.ArmorTank ? 1 : 0)
                                         + (b.hasThornCarapace && (target.beeRole == BeeRole.ArmorTank || target.beeRole == BeeRole.Guard) ? 2 : 0);
                            if (thornDmg > 0) ApplyHitToUnit(b, u, thornDmg, false, false);
                        }

                        // Zero knockback flinch inside hive so defenders & raiders hold clean formation!
                        if (!insideHive && !target.isStructure && !target.isDying)
                            target.pos = ClampPos(b.kind, target.pos + dir * 0.04f);
                        if (combatHitSfxCooldown <= 0f)
                        {
                            combatHitSfxCooldown = 0.55f;
                            OnAudioEvent?.Invoke(u.isPlayer ? "GuardStrike" : "Hit");
                        }
                    }
                    float uRecoil = Mathf.SmoothStep(0f, 1f, (t - 0.38f) / 0.62f);
                    u.pos = ClampPos(b.kind, Vector2.Lerp(hitPoint, u.strikeStartPos, uRecoil));
                }
                return;
            }

            // Smooth manoeuvring into standoff ring
            Vector2 toSlot = standoffPos - u.pos;
            float distSlot = toSlot.magnitude;
            if (distSlot > 0.22f)
            {
                u.pos = ClampPos(b.kind, u.pos + toSlot.normalized * Mathf.Min(distSlot, u.speed * dt));
            }

            // Require proper nose alignment toward target before attacking/shooting!
            bool facingAligned = Vector2.Dot(u.facing, dir) >= 0.85f;
            if (u.attackCooldown <= 0f && facingAligned && (distSlot <= 0.85f || dist <= u.attackRange + 0.45f))
            {
                u.facing = dir;
                u.strikePhaseTimer = StrikeDuration;
                u.strikeDamageApplied = false;
                u.strikeStartPos = u.pos;
                u.attackAnimLeft = StrikeDuration;
                u.attackCooldown = u.attackInterval;
            }
        }

        void ApplyFervorBuff(SwarmBattle b, CombatUnitState ally, bool showBanner)
        {
            ally.fervorLeft = 4.0f + b.playerFervorDurationBonus;
            if (b.hasWaxShieldPollen) ally.waxShieldLeft = Mathf.Max(ally.waxShieldLeft, 3.0f);
            int healAmt = 5 + b.playerPollenHealBonus;
            ally.hp = Mathf.Min(ally.maxHp, ally.hp + healAmt);
            if (showBanner)
            {
                b.popups.Add(new DamagePopupEvent
                {
                    worldPos = ally.pos + Vector2.up * 0.35f,
                    amount = healAmt,
                    labelOverride = b.hasWaxShieldPollen ? $"KHIÊN SÁP! +{healAmt} HP" : $"NHIỆT HUYẾT! +{healAmt} HP",
                    isHeal = true
                });
            }
            b.vfxEvents.Add(new CombatVfxEvent
            {
                vfxId = b.NextUid("ferv"),
                kind = CombatVfxKind.PollenHealBurst,
                worldPos = ally.pos,
                radius = 0.62f,
                duration = 0.50f,
                color = new Color(0.95f, 0.86f, 0.48f, 0.45f)
            });
        }

        void ApplyBleedDamage(SwarmBattle b, CombatUnitState target, int bleedDmg)
        {
            if (target.isDying || target.hp <= 0) return;
            target.hp = Mathf.Max(0, target.hp - bleedDmg);
            target.hitFlashLeft = 0.16f;
            b.popups.Add(new DamagePopupEvent
            {
                worldPos = target.pos + new Vector2(UnityEngine.Random.Range(-0.18f, 0.18f), 0.42f),
                amount = bleedDmg,
                isBleed = true,
                labelOverride = $"-{bleedDmg} CHẢY MÁU",
                lifetime = 0.90f
            });
            if (target.hp <= 0) HandleUnitDeath(b, target);
        }

        void ApplyHitToUnit(SwarmBattle b, CombatUnitState target, int rawDamage, bool isVenom, bool isCrit)
        {
            if (target.isDying || target.hp <= 0) return;
            float mult = 1f;
            var chDefHit = BeeKingDefs.GetChapterDef(b.chapter);
            if (target.isPlayer)
            {
                if (b.shieldActiveLeft > 0f) mult *= 0.40f;
                if (target.waxShieldLeft > 0f) mult *= 0.75f;
                if (target.beeRole == BeeRole.ArmorTank) mult *= 0.65f;
                if (!target.isStructure) mult *= b.playerArmorDmgMul;
                if (b.hasFortressSynergy) mult *= 0.92f;
                if (b.kind == BattleKind.InsideHiveDefense) mult *= b.defenseDepthDamageMul;
                if (chDefHit.hasToxicWebbing || b.waveHazard == WaveHazardType.WebStorm) target.slowedLeft = Mathf.Max(target.slowedLeft, 1.8f);
            }
            else
            {
                if (target.armorBuffLeft > 0f) mult *= 0.50f;
                if ((chDefHit.hasHardenedCarapace || b.waveHazard == WaveHazardType.IronCarapace) && !isCrit && !isVenom)
                    mult *= (b.waveHazard == WaveHazardType.IronCarapace ? 0.82f : 0.86f);
                // Final Boss "Uy Áp Đế Vương" anti-spam carapace when player fields a huge swarm (bypassed by Crit & Venom/Bleed!)
                if (target.enemyType == ThreatType.HornetBoss && target.appliedSwarmScaleBees >= 12 && !isCrit && !isVenom)
                {
                    float antiSpamRed = Mathf.Clamp((target.appliedSwarmScaleBees - 10) * 0.02f, 0.08f, 0.22f);
                    mult *= (1f - antiSpamRed);
                }
            }
            int dmg = Mathf.Max(1, Mathf.RoundToInt(rawDamage * mult));
            target.hp = Mathf.Max(0, target.hp - dmg);
            target.hitFlashLeft = 0.24f;
            if (isVenom)
            {
                target.slowedLeft = 2.8f;
                if (!target.isStructure) target.bleedLeft = Mathf.Max(target.bleedLeft, 4.2f);
            }

            b.popups.Add(new DamagePopupEvent
            {
                worldPos = target.pos + new Vector2(UnityEngine.Random.Range(-0.22f, 0.22f), 0.35f),
                amount = dmg,
                isVenom = isVenom,
                isCrit = isCrit,
                labelOverride = isCrit ? $"CHÍ MẠNG -{dmg}!" : null,
                lifetime = isCrit ? 1.25f : 1.0f
            });
            if (isCrit) OnCombatJuiceEvent?.Invoke(1);
            else if (target.isStructure || IsBossType(target.enemyType)) OnCombatJuiceEvent?.Invoke(0);
            if (isCrit && !target.isPlayer)
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("crit"), kind = CombatVfxKind.CritSpark, worldPos = target.pos, radius = 0.95f, duration = 0.45f, color = new Color(0.32f, 0.92f, 1f, 0.95f) });

            if (target.hp <= 0)
            {
                HandleUnitDeath(b, target);
            }
            else if (target.isPlayer && !target.isStructure && b.hasRoyalFrenzy && !target.royalFrenzyTriggered && target.hp * 100 <= target.maxHp * 40)
            {
                target.royalFrenzyTriggered = true;
                target.hp = Mathf.Min(target.maxHp, target.hp + 2);
                target.fervorLeft = Mathf.Max(target.fervorLeft, 3.5f);
                b.popups.Add(new DamagePopupEvent { worldPos = target.pos + Vector2.up * 0.45f, amount = 2, isHeal = true, labelOverride = "CUỒNG NHIỆT +2 HP!", lifetime = 1.05f });
            }
        }

        void HandleUnitDeath(SwarmBattle b, CombatUnitState target)
        {
            target.isDying = true;
            target.deathProgress = 0f;
            if (!target.isPlayer && !target.isStructure && b.hasVenomChainBurst && (target.bleedLeft > 0f || target.slowedLeft > 0f))
            {
                int splashed = 0;
                foreach (var other in b.units)
                {
                    if (other.isPlayer || other.isDying || other.hp <= 0 || other == target) continue;
                    if (Vector2.Distance(other.pos, target.pos) > 2.25f) continue;
                    other.bleedLeft = Mathf.Max(other.bleedLeft, 2.5f);
                    other.hp = Mathf.Max(0, other.hp - 4);
                    other.hitFlashLeft = 0.25f;
                    b.popups.Add(new DamagePopupEvent { worldPos = other.pos + Vector2.up * 0.35f, amount = 4, isVenom = true, labelOverride = "NỌC NỔ -4!", lifetime = 0.95f });
                    if (other.hp <= 0) { other.isDying = true; other.deathProgress = 0f; }
                    if (++splashed >= 2) break;
                }
                // Crisp Blessing Card death-explosion burst VFX spreading out from the defeated enemy!
                b.vfxEvents.Add(new CombatVfxEvent { vfxId = b.NextUid("vchain"), kind = CombatVfxKind.AcidMortarBlast, worldPos = target.pos, radius = 2.4f, duration = 0.65f, color = new Color(0.24f, 0.98f, 0.46f, 0.88f) });
            }
            if (target.isPlayer && !target.isStructure)
            {
                b.totalFallen++;
                if (!b.fallenByRole.ContainsKey(target.beeRole)) b.fallenByRole[target.beeRole] = 0;
                b.fallenByRole[target.beeRole]++;
                b.RecordFallen(target.isLentReinforcement ? target.sourceColony : b.homeColony, target.beeRole);
            }
            if (target.isHiveCore)
            {
                b.hiveDestroyed = true;
                b.popups.Add(new DamagePopupEvent { worldPos = target.pos, labelOverride = "LÕI TỔ ĐÃ BỊ PHÁ HỦY!", lifetime = 2.0f });
            }
            if (!target.isPlayer && !target.isStructure && b.playerKillSustainHeal > 0)
            {
                var injuredAlly = b.units
                    .Where(a => a.isPlayer && !a.isStructure && !a.isDying && a.hp > 0 && a.hp < a.maxHp)
                    .OrderBy(a => a.hp / (float)Mathf.Max(1, a.maxHp))
                    .FirstOrDefault();
                if (injuredAlly != null)
                {
                    injuredAlly.hp = Mathf.Min(injuredAlly.maxHp, injuredAlly.hp + b.playerKillSustainHeal);
                    b.popups.Add(new DamagePopupEvent { worldPos = injuredAlly.pos + Vector2.up * 0.35f, amount = b.playerKillSustainHeal, labelOverride = $"+{b.playerKillSustainHeal} HP", isHeal = true, lifetime = 0.85f });
                }
            }
            if (target.carryingLarva)
            {
                target.carryingLarva = false;
                b.rescuedLarvae++;
                b.popups.Add(new DamagePopupEvent { worldPos = target.pos, amount = 0, labelOverride = "GIẢI CỨU ẤU TRÙNG!", isHeal = true });
            }
        }

        CombatUnitState FindNearest(Vector2 origin, List<CombatUnitState> candidates, bool applyTankTaunt = false)
        {
            CombatUnitState best = null;
            float bestScore = float.MaxValue;
            bool hasNonStructure = candidates.Any(x => !x.isStructure && !x.isDying && x.hp > 0);
            foreach (var c in candidates)
            {
                if (c.isDying || c.hp <= 0) continue;
                float d = Vector2.SqrMagnitude(c.pos - origin);
                if (c.isStructure && hasNonStructure) d += 14f;
                // Frontline ArmorTank (1.0m) actively draws enemy aggro to shield glass-cannon WindAssassins (1.8m) & ranged bees!
                if (applyTankTaunt && c.isPlayer && !c.isStructure)
                {
                    if (c.beeRole == BeeRole.ArmorTank) d -= 5.0f;
                    else if (c.beeRole == BeeRole.Guard) d -= 1.6f;
                    else if (c.beeRole == BeeRole.WindAssassin) d += 2.2f;
                    else if (c.beeRole == BeeRole.VenomSpitter || c.beeRole == BeeRole.PollenMage) d += 3.5f;
                }
                if (d < bestScore) { bestScore = d; best = c; }
            }
            return best;
        }

        void FinishBattle(SwarmBattle b, bool playerWon)
        {
            if (b.isFinished) return;
            b.isFinished = true;
            b.playerWon = playerWon;
            b.totalSurvivors = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0);
            b.totalWoundedSurvivors = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && u.hp < u.maxHp);
            OnBattleEnded?.Invoke(b);
        }
    }
}
