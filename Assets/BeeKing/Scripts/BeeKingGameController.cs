using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Video;
using BeeKing.Data;
using BeeKing.Simulation;
using BeeKing.Presentation;
using BeeKing.UI;

namespace BeeKing
{
    public enum ViewMode { Hive = 0, WorldMap = 1, BattleArena = 2 }

    public sealed class BeeKingGameController : MonoBehaviour
    {
        public BeeKingAssetRegistry Registry;
        public HiveCutawayWorldView HiveView;
        public TerritoryValleyWorldView ValleyView;
        public CombatArenaWorldView ArenaView;
        public MacroBeeTurntableView Turntable;
        public BeeKingAudioBridge Audio;
        public BeeKingJuiceSystem Juice;
        public BeeKingHUDController Hud;
        public BeeKingIntroPlayer IntroPlayer;
        public Texture2D[] IntroArtworks;
        public AudioClip IntroAudioClip;
        public Canvas UiCanvas;
        public Camera HiveCamera;
        public Camera ValleyCamera;
        public Camera BattleCamera;

        public BeeKingSimulation Sim { get; private set; }
        public CampaignDirector Campaign { get; private set; }
        public GameSettingsData Settings { get; private set; }
        public ViewMode CurrentView { get; private set; } = ViewMode.Hive;
        public bool InHiveView => CurrentView == ViewMode.Hive;
        public NodeId ActiveColonyId { get; private set; } = NodeId.MotherHive;
        public float SimSpeed { get; private set; } = 1f;
        public bool IsPaused { get; private set; }
        public string ActiveBattleId { get; set; }
        public RenderTexture HivePipTexture { get; private set; }

        public ColonyData ActiveColony => Sim?.GetColony(ActiveColonyId) ?? Sim?.MotherColony;
        public SwarmBattle GetActiveHiveDefenseBattle() => Sim?.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
        public SwarmBattle GetActiveAwayBattle() => Sim?.ActiveBattles.Find(b => !b.isFinished && b.kind != BattleKind.InsideHiveDefense);

        bool isDraggingPointer;
        Vector2 dragStartPos;
        Vector2 lastDragPos;
        bool dragMoved;
        float lastRefreshTimer;

        void Awake()
        {
            if (!Juice) Juice = GetComponent<BeeKingJuiceSystem>() ?? gameObject.AddComponent<BeeKingJuiceSystem>();
            Settings = AtomicSaveManager.LoadSettings();
            var loaded = AtomicSaveManager.LoadSave();
            InitSimulation(loaded ?? BeeKingSimulation.CreateNewKingdom(GameMode.Campaign));

            EnsureHivePipTexture();
            HiveView.Initialize(Registry, HiveCamera);
            ValleyView.Initialize(Registry, ValleyCamera);
            if (ArenaView) ArenaView.Initialize(Registry, BattleCamera);
            Turntable.Initialize(Registry);
            Hud.Bind(this);

            Hud.ShowTitleModal(true);
            SetViewMode(ViewMode.Hive);
            Hud.RebuildContextSheet();
        }

        public RenderTexture EnsureHivePipTexture()
        {
            if (HivePipTexture == null || !HivePipTexture.IsCreated())
            {
                HivePipTexture = new RenderTexture(512, 320, 16, RenderTextureFormat.ARGB32) { name = "DualBattleHivePiP" };
                HivePipTexture.Create();
            }
            return HivePipTexture;
        }

        void Start()
        {
            SaveAndApplySettings();
            bool shouldPlayFirstLaunchIntro = Application.isPlaying
                && !BeeKingIntroPlayer.SkipInTests
                && (Settings == null || !Settings.hasSeenIntroCutscene);
            if (shouldPlayFirstLaunchIntro)
            {
                if (!IntroPlayer)
                {
                    IntroPlayer = GetComponent<BeeKingIntroPlayer>();
                    if (!IntroPlayer) IntroPlayer = gameObject.AddComponent<BeeKingIntroPlayer>();
                }
                // Pause menu music & hide Title Menu during first-launch intro cutscene, then reveal Title Menu & resume music cleanly on finish/skip!
                if (Audio) Audio.ApplySettings(new GameSettingsData { musicVolume = 0f, sfxVolume = 0f, muted = true });
                float introVol = (Settings != null && !Settings.muted) ? Mathf.Clamp01(Mathf.Max(Settings.musicVolume, Settings.sfxVolume)) : 0f;
                bool started = IntroPlayer.PlayIntroIfAvailable(UiCanvas, Hud ? Hud.icons : null, IntroArtworks, IntroAudioClip, introVol, Settings != null && Settings.muted, () =>
                {
                    if (Settings != null) Settings.hasSeenIntroCutscene = true;
                    SaveAndApplySettings();
                    if (Hud)
                    {
                        Hud.ClearDialogueSilent();
                        Hud.ShowTitleModal(true);
                    }
                });
                if (started)
                {
                    if (Settings != null)
                    {
                        Settings.hasSeenIntroCutscene = true;
                        AtomicSaveManager.SaveSettings(Settings);
                    }
                    if (Hud && Hud.titleModal) Hud.titleModal.SetActive(false);
                }
            }
        }

        public void InitSimulation(KingdomSaveData data)
        {
            if (Settings == null) Settings = AtomicSaveManager.LoadSettings();
            Sim = new BeeKingSimulation(data);
            Campaign = new CampaignDirector(Sim);

            Sim.OnAudioEvent += id => Audio?.PlayCue(id);
            Sim.Combat.OnCombatJuiceEvent += tierIdx =>
            {
                if (!Juice) Juice = GetComponent<BeeKingJuiceSystem>() ?? gameObject.AddComponent<BeeKingJuiceSystem>();
                Juice.TriggerFeedback((FeedbackTier)Mathf.Clamp(tierIdx, 0, 3), Audio);
            };
            Sim.OnNotice += msg => Hud?.ShowToast(msg);
            Sim.OnUnitHatched += (colId, cellIdx, ord) => HiveView?.SpawnHatchVisual(colId, cellIdx, ord);
            Sim.OnNodePurified += nid => ValleyView?.TriggerPurificationBloom(nid);
            Sim.OnBattleStarted += bat =>
            {
                if (bat.kind == BattleKind.InsideHiveDefense)
                {
                    // If already in an away BattleArena, keep Arena active & show LIVE Dual-Battle 2nd Screen PiP!
                    if (CurrentView != ViewMode.BattleArena)
                    {
                        ActiveBattleId = bat.battleId;
                        if (CurrentView != ViewMode.Hive) SetViewMode(ViewMode.Hive);
                        HiveView.FocusOnHiveBattle(bat);
                    }
                    else
                    {
                        Hud?.ShowToast("CẢNH BÁO KHẨN: TỔ ONG ĐANG BỊ TẤN CÔNG! Xem màn hình phụ góc trái để điều quân về cứu tổ!");
                    }
                }
                else
                {
                    ActiveBattleId = bat.battleId;
                    SetViewMode(ViewMode.BattleArena);
                }
                Hud?.RebuildContextSheet();
                Hud?.RefreshTopAndOverlays();
            };
            Sim.OnBattleResolved += bat =>
            {
                if (bat.battleId == ActiveBattleId) ActiveBattleId = null;
                if (bat.playerWon && Juice) Juice.TriggerFeedback(FeedbackTier.VictoryBurst, Audio);
                if (!bat.silentEmergencyRecall)
                    Hud?.ShowBattleResultModal(bat);
                // Immediately evaluate Chapter Final Boss defeat so Chapter Summary is queued BEFORE BattleResultModal pauses Update()!
                if (bat.playerWon)
                    Campaign?.Tick(0f);
                Hud?.RebuildContextSheet();
                Hud?.RefreshTopAndOverlays();
            };
            Sim.OnNewSpeciesUnlocked += role => Hud?.ShowNewSpeciesQuartersGuide(role);
            Sim.OnEndlessGameOver += () => Hud?.ShowEndlessGameOverSummary(Sim.State);

            Campaign.OnAudioEvent += id => Audio?.PlayCue(id);
            Campaign.OnDialogue += line => Hud?.ShowDialogue(line);
            Campaign.OnDialogueSequence += seq => Hud?.EnqueueDialogueSequence(seq);
            Campaign.OnEndlessTurn1Blessing += () =>
            {
                var picks = Sim.DrawBlessingChoices(3);
                if (picks != null && picks.Count > 0) Hud?.ShowBlessingDraftModal(picks);
            };
            Campaign.OnChapterCompleted += ch =>
            {
                int nextUnlock = Mathf.Min(6, ch + 1);
                if (Settings != null && nextUnlock > Settings.highestUnlockedChapter)
                {
                    Settings.highestUnlockedChapter = nextUnlock;
                    SaveAndApplySettings();
                }
                if (Sim?.State != null)
                    Sim.State.highestUnlockedChapter = Mathf.Max(Sim.State.highestUnlockedChapter, nextUnlock);
                Hud?.QueueOrShowChapterSummary(ch, Sim.State);
                Hud?.RebuildContextSheet();
                Hud?.RefreshTopAndOverlays();
            };
        }

        public int GetHighestUnlockedChapter()
        {
            int fromSet = Settings != null ? Mathf.Max(1, Settings.highestUnlockedChapter) : 1;
            int fromState = Sim?.State != null ? Mathf.Max(1, Sim.State.highestUnlockedChapter) : 1;
            return Mathf.Clamp(Mathf.Max(fromSet, fromState), 1, 6);
        }

        public void AdvanceToNextUnlockedChapter()
        {
            Campaign?.AdvanceToNextChapterAfterSummary();
            ActiveColonyId = NodeId.MotherHive;
            HiveView?.SetActiveColony(ActiveColonyId);
            SetViewMode(ViewMode.Hive);
            HiveView?.SelectTierAndCell(1, 0);
            Hud?.RebuildContextSheet();
            Hud?.RefreshTopAndOverlays();
        }

        public void StartNewGame(GameMode mode)
        {
            IsPaused = false;
            ValleyView?.StopAncientTreeBloomFinale();
            var data = BeeKingSimulation.CreateNewKingdom(mode);
            data.highestUnlockedChapter = GetHighestUnlockedChapter();
            InitSimulation(data);
            Hud?.ClearDialogueSilent();
            Hud.ShowTitleModal(false);
            if (mode == GameMode.Campaign)
            {
                Campaign.StartChapter(1);
            }
            SetViewMode(mode == GameMode.Campaign || mode == GameMode.SandboxFounder || mode == GameMode.EndlessSurvival ? ViewMode.Hive : ViewMode.WorldMap);
            ActiveColonyId = NodeId.MotherHive;
            HiveView.SetActiveColony(ActiveColonyId);
            Hud.RebuildContextSheet();
            if (mode == GameMode.EndlessSurvival)
                Hud.ShowToast("SINH TỒN VÔ TẬN: Chọn thẻ khởi đầu · Thủ mỗi 5 Wave nhận thêm thẻ & tách đàn chi viện lẫn nhau!");
        }

        public void StartDailyChallenge()
        {
            IsPaused = false;
            ValleyView?.StopAncientTreeBloomFinale();
            int dailySeed = BeeKingDefs.GetTodayDailySeed(out string dateKey);
            var data = BeeKingSimulation.CreateNewKingdom(GameMode.EndlessSurvival);
            data.highestUnlockedChapter = GetHighestUnlockedChapter();
            data.isDailyRun = true;
            data.dailyDateKey = dateKey;
            data.dailySeed = dailySeed;
            data.mapLayoutSeed = dailySeed;
            InitSimulation(data);
            Hud?.ClearDialogueSilent();
            Hud.ShowTitleModal(false);
            SetViewMode(ViewMode.Hive);
            ActiveColonyId = NodeId.MotherHive;
            HiveView.SetActiveColony(ActiveColonyId);
            Hud.RebuildContextSheet();
            Hud.ShowToast($"THỬ THÁCH NGÀY {dateKey} (Seed #{dailySeed}): Chung bản đồ & thẻ bốc toàn cầu!");
        }

        public void StartChapter6AncientTreeFinale()
        {
            if (ValleyView == null || Sim == null)
            {
                Hud?.ShowChapterSummary(6, Sim?.State);
                return;
            }
            if (Sim.State != null) Sim.State.c6Completed = true;
            IsPaused = false;
            SetViewMode(ViewMode.WorldMap);
            ValleyView.StartAncientTreeBloomFinale(Sim);
            Audio?.PlayCue("ChapterClear");
            Hud?.SetFinaleOverlayVisible(true);
        }

        public void FinishAncientTreeFinale()
        {
            ValleyView?.StopAncientTreeBloomFinale();
            Hud?.SetFinaleOverlayVisible(false);
            if (Sim?.State != null)
                Hud?.ShowChapterSummary(6, Sim.State);
        }

        public bool RecordEndlessBest(int wave, int score, string rank)
        {
            if (Settings == null) Settings = AtomicSaveManager.LoadSettings();
            bool isDaily = Sim?.State != null && Sim.State.isDailyRun;
            if (isDaily)
            {
                string key = Sim.State.dailyDateKey;
                bool beatDaily = Settings.bestDailyDateKey != key || wave > Settings.bestDailyWave || (wave == Settings.bestDailyWave && score > Settings.bestDailyScore);
                if (beatDaily)
                {
                    Settings.bestDailyDateKey = key;
                    Settings.bestDailyWave = wave;
                    Settings.bestDailyScore = score;
                    SaveAndApplySettings();
                }
            }
            if (wave > Settings.bestEndlessWave || (wave == Settings.bestEndlessWave && score > Settings.bestEndlessScore))
            {
                Settings.bestEndlessWave = wave;
                Settings.bestEndlessScore = score;
                Settings.bestEndlessRank = rank;
                SaveAndApplySettings();
                return true;
            }
            return false;
        }

        public void StartAtChapter(int chapter, bool bypassUnlock = false)
        {
            int maxUnl = Mathf.Max(6, GetHighestUnlockedChapter());
            var data = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            data.highestUnlockedChapter = maxUnl;
            data.tutorialCompleted = true;
            InitSimulation(data);
            Hud?.ClearDialogueSilent();
            Hud.ShowTitleModal(false);
            Campaign.JumpToChapterForTestOrSelect(chapter);
            SetViewMode(ViewMode.Hive);
            ActiveColonyId = NodeId.MotherHive;
            HiveView.SetActiveColony(ActiveColonyId);
            Hud.RebuildContextSheet();
        }

        public void SetView(bool inHive) => SetViewMode(inHive ? ViewMode.Hive : ViewMode.WorldMap);

        public void SetViewMode(ViewMode mode)
        {
            CurrentView = mode;
            if (HiveCamera) HiveCamera.enabled = mode == ViewMode.Hive;
            if (ValleyCamera) ValleyCamera.enabled = mode == ViewMode.WorldMap;
            if (BattleCamera) BattleCamera.enabled = mode == ViewMode.BattleArena;

            if (HiveView && HiveView.worldRoot) HiveView.worldRoot.gameObject.SetActive(mode == ViewMode.Hive);
            if (ValleyView && ValleyView.worldRoot) ValleyView.worldRoot.gameObject.SetActive(mode == ViewMode.WorldMap);
            if (ArenaView && ArenaView.worldRoot) ArenaView.worldRoot.gameObject.SetActive(mode == ViewMode.BattleArena);

            SyncWorldLightingTheme();
            Audio?.SyncContext(Sim, mode);
            Hud?.RefreshTopAndOverlays();
        }

        public void SyncWorldLightingTheme()
        {
            bool nightActive = Sim?.State != null
                && CurrentView != ViewMode.Hive
                && !BeeKingDefs.IsSandboxMode(Sim.State.mode)
                && BeeKingDefs.IsNightChapter(Sim.State.chapter);
            float dawn01 = 0f;
            if (nightActive && Sim.State.chapter == 6)
            {
                if (ValleyView != null && ValleyView.IsAncientTreeFinaleActive) dawn01 = ValleyView.CurrentSunrise01;
                else if (Sim.State.c6Completed) dawn01 = 1f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            Color nightSky = new Color(0.22f, 0.31f, 0.52f);
            Color nightEq = new Color(0.16f, 0.22f, 0.36f);
            Color nightGr = new Color(0.09f, 0.11f, 0.18f);
            Color daySky = new Color(0.75f, 0.72f, 0.56f);
            Color dayEq = new Color(0.50f, 0.45f, 0.34f);
            Color dayGr = new Color(0.24f, 0.19f, 0.13f);
            if (nightActive)
            {
                // Phong Cách A (Đêm Cổ Tích) -> blends smoothly into Golden Dawn Sunrise at end of Ch6!
                RenderSettings.ambientSkyColor = Color.Lerp(nightSky, daySky, dawn01);
                RenderSettings.ambientEquatorColor = Color.Lerp(nightEq, dayEq, dawn01);
                RenderSettings.ambientGroundColor = Color.Lerp(nightGr, dayGr, dawn01);
            }
            else
            {
                // Phong Cách A (Ngày Cổ Tích Gốm Sáp): Warm honey-sun sky + soft moss equator + carved walnut earth
                RenderSettings.ambientSkyColor = daySky;
                RenderSettings.ambientEquatorColor = dayEq;
                RenderSettings.ambientGroundColor = dayGr;
            }
        }

        public void SelectColony(NodeId id)
        {
            ActiveColonyId = id;
            HiveView?.SetActiveColony(id);
            ValleyView?.SnapHome(id);
            Hud?.RefreshTopAndOverlays();
        }

        public void SnapHome()
        {
            Audio?.PlayCue("UI_Home");
            if (CurrentView == ViewMode.Hive) HiveView.SetZoom(false);
            else if (CurrentView == ViewMode.WorldMap) ValleyView.SnapHome(ActiveColonyId);
            else SetViewMode(ViewMode.WorldMap);
        }

        public void ToggleSpeed()
        {
            if (IsPaused) IsPaused = false;
            SimSpeed = SimSpeed < 1.5f ? 2f : (SimSpeed < 2.5f ? 3f : 1f);
            Hud?.RefreshTopAndOverlays();
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            Audio?.PlayCue(IsPaused ? "UI_Back" : "UI_Confirm");
            Hud?.ShowToast(IsPaused ? "ĐÃ TẠM DỪNG · Chạm ▶ để tiếp tục!" : $"Tiếp tục trận đấu ({Mathf.RoundToInt(SimSpeed)}×)!");
            Hud?.RefreshTopAndOverlays();
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Hud?.RefreshTopAndOverlays();
        }

        public bool ContinueSavedGame()
        {
            var saved = AtomicSaveManager.LoadSave();
            if (saved == null || saved.colonies == null || saved.colonies.Count == 0)
            {
                Hud?.ShowToast("Chưa có dữ liệu lưu cũ!");
                return false;
            }
            IsPaused = false;
            InitSimulation(saved);
            Hud.ShowTitleModal(false);
            ActiveColonyId = Sim.MotherColony != null ? Sim.MotherColony.colonyId : NodeId.MotherHive;
            HiveView.SetActiveColony(ActiveColonyId);
            SetViewMode(ViewMode.Hive);
            Hud.RebuildContextSheet();
            Hud.RefreshTopAndOverlays();
            if (saved.mode == GameMode.Campaign && saved.chapterClearSummaryPending)
            {
                int clearedCh = saved.lastClearedChapter > 0 ? saved.lastClearedChapter : saved.chapter;
                Hud.ShowChapterSummary(clearedCh, saved);
            }
            else
            {
                Hud.ShowToast($"Đã tiếp tục hành trình Chương {saved.chapter}!");
            }
            return true;
        }

        public void ResetAllProgress()
        {
            AtomicSaveManager.DeleteSave();
            if (Settings == null) Settings = new GameSettingsData();
            Settings.highestUnlockedChapter = 1;
            SaveAndApplySettings();
            IsPaused = false;
            SimSpeed = 1f;
            var fresh = BeeKingSimulation.CreateNewKingdom(GameMode.Campaign);
            InitSimulation(fresh);
            ActiveColonyId = NodeId.MotherHive;
            HiveView.SetActiveColony(ActiveColonyId);
            SetViewMode(ViewMode.Hive);
            if (Hud.settingsModal) Hud.settingsModal.SetActive(false);
            Hud.ShowTitleModal(true);
            Hud.ShowToast("Đã xóa toàn bộ tiến độ — sẵn sàng bắt đầu lại từ Chương 1!");
        }

        public void RetryCheckpoint()
        {
            Sim.RestoreCheckpointPreservingMarks();
            Campaign.RefreshObjectiveText();
            Hud.RebuildContextSheet();
        }

        public void RestartCurrentStage()
        {
            if (Sim == null) return;
            GameMode curMode = Sim.State.mode;
            int curCh = Mathf.Clamp(Sim.State.chapter, 1, 6);
            if (curMode == GameMode.Campaign)
            {
                if (curCh <= 1) StartNewGame(GameMode.Campaign);
                else StartAtChapter(curCh, true);
                Hud?.ShowToast($"Đã khởi động lại Chương {curCh} từ đầu!");
            }
            else
            {
                StartNewGame(curMode);
                Hud?.ShowToast("Đã khởi động lại màn Sa Bàn từ đầu!");
            }
        }

        public void SaveAndApplySettings()
        {
            AtomicSaveManager.SaveSettings(Settings);
            Audio?.ApplySettings(Settings);
            if (!Juice) Juice = GetComponent<BeeKingJuiceSystem>() ?? gameObject.AddComponent<BeeKingJuiceSystem>();
            Juice.ApplySettings(Settings);
            ApplyMobileGraphicsSettings();
        }

        public void ApplyMobileGraphicsSettings()
        {
            if (Settings == null) return;
            int tier = Mathf.Clamp(Settings.graphicsTier, 0, 2);
            int fps = Settings.targetFps <= 35 ? 30 : 60;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = fps;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = tier == 0 ? 0.75f : (tier == 1 ? 0.88f : 1.0f);
                urp.shadowDistance = tier == 0 ? 0f : (tier == 1 ? 26f : 52f);
                urp.msaaSampleCount = tier == 2 ? 4 : (tier == 1 ? 2 : 1);
            }
        }

        public SwarmBattle GetCurrentActiveBattle()
        {
            if (Sim == null) return null;
            if (!string.IsNullOrEmpty(ActiveBattleId))
            {
                var found = Sim.ActiveBattles.Find(b => !b.isFinished && b.battleId == ActiveBattleId);
                if (found != null) return found;
            }
            return Sim.ActiveBattles.Find(b => !b.isFinished);
        }

        void Update()
        {
            if (Sim == null) return;
            bool inFinale = ValleyView != null && ValleyView.IsAncientTreeFinaleActive;
            bool introPlaying = IntroPlayer != null && IntroPlayer.IsPlaying;
            bool dlgOpen = Hud.dialogueModal && Hud.dialogueModal.activeSelf;
            Audio?.SetDialogueDuck(dlgOpen);
            Sim.PauseEnemyAttackTimers = introPlaying || dlgOpen || (Campaign != null && Campaign.ShouldPauseEnemyRaids());
            bool pausedByModal = IsPaused || inFinale || introPlaying ||
                                 (Hud.titleModal && Hud.titleModal.activeSelf) ||
                                 (Hud.settingsModal && Hud.settingsModal.activeSelf) ||
                                 (Hud.resourceGuideModal && Hud.resourceGuideModal.activeSelf) ||
                                 (Hud.larvaChoiceModal && Hud.larvaChoiceModal.activeSelf) ||
                                 (Hud.mutationModal && Hud.mutationModal.activeSelf) ||
                                 (Hud.libraryModal && Hud.libraryModal.activeSelf) ||
                                 (Hud.battleResultModal && Hud.battleResultModal.activeSelf) ||
                                 (Hud.blessingModal && Hud.blessingModal.activeSelf) ||
                                 (Hud.blessingOverviewModal && Hud.blessingOverviewModal.activeSelf) ||
                                 dlgOpen;
            if (!pausedByModal)
            {
                float rawDt = Time.deltaTime * SimSpeed;
                float dt = Juice ? Juice.FilterSimDelta(rawDt) : rawDt;
                Sim.Tick(dt);
                Campaign.Tick(dt);
            }
            if (inFinale && ValleyView.FinaleProgress01 >= 1f)
            {
                FinishAncientTreeFinale();
            }

            if (!introPlaying) HandlePointerInput();

            bool isShowcase = Sim.State.mode == GameMode.MacroShowcase;
            var activeAwayBat = GetActiveAwayBattle();
            var activeHiveBat = GetActiveHiveDefenseBattle();
            var activeBat = CurrentView == ViewMode.BattleArena ? (activeAwayBat ?? GetCurrentActiveBattle()) : GetCurrentActiveBattle();
            bool resultOpen = Hud.battleResultModal && Hud.battleResultModal.activeSelf;
            if (CurrentView == ViewMode.BattleArena && activeAwayBat == null && !resultOpen)
                SetViewMode(ViewMode.WorldMap);

            var quest = Campaign.GetCurrentQuestTarget();
            HiveView.SetQuestBeacon(quest.inHiveView && !quest.canClaim ? quest.targetTier : -1, quest.targetCell);
            ValleyView.SetQuestTargetNode(quest.targetNode);

            // Keep live sunlit 3D Hive animated behind Title Menu AND when Dual-Battle 2nd Screen PiP is active!
            bool titleOpen = introPlaying || (Hud.titleModal && Hud.titleModal.activeSelf);
            bool dualBattlePip = !titleOpen && CurrentView == ViewMode.BattleArena && activeHiveBat != null;
            HiveView.SyncView(Sim, (CurrentView == ViewMode.Hive || titleOpen || dualBattlePip) && !isShowcase, Settings.reducedMotion);
            if (dualBattlePip)
                HiveView.RenderPiPFeed(EnsureHivePipTexture(), activeHiveBat.GetCombatFocusPos());
            SyncWorldLightingTheme();
            ValleyView.SyncView(Sim, !titleOpen && (CurrentView == ViewMode.WorldMap || isShowcase), Settings.highContrastTrails, isShowcase);
            if (ArenaView) ArenaView.SyncView(activeAwayBat ?? activeBat, !titleOpen && CurrentView == ViewMode.BattleArena && (activeAwayBat != null || resultOpen));
            Camera activeCam = CurrentView == ViewMode.BattleArena ? BattleCamera : (CurrentView == ViewMode.WorldMap ? ValleyCamera : HiveCamera);
            Juice?.TickCameraShake(activeCam, Time.unscaledDeltaTime);
            Audio?.SyncContext(Sim, CurrentView);

            // Sync world-space floating labels & HP bars EVERY SINGLE FRAME right after cameras finalize -> 0 lag, 0 drift when panning!
            Hud.RefreshWorldOverlaysEveryFrame();

            lastRefreshTimer += Time.unscaledDeltaTime;
            if (lastRefreshTimer >= 0.08f)
            {
                lastRefreshTimer = 0f;
                Hud.RefreshTopAndOverlays();
            }
        }

        void HandlePointerInput()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            bool pressed = pointer.press.wasPressedThisFrame;
            bool held = pointer.press.isPressed;
            bool released = pointer.press.wasReleasedThisFrame;
            Vector2 pos = pointer.position.ReadValue();

            bool turntableModalOpen = (Hud.mutationModal && Hud.mutationModal.activeSelf) || (Hud.libraryModal && Hud.libraryModal.activeSelf);

            if (pressed && !turntableModalOpen && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (pressed) { isDraggingPointer = true; dragStartPos = pos; lastDragPos = pos; dragMoved = false; }
            else if (held && isDraggingPointer)
            {
                Vector2 delta = pos - lastDragPos;
                lastDragPos = pos;
                if ((pos - dragStartPos).magnitude > 10f) dragMoved = true;

                if (turntableModalOpen) Turntable.RotateByDrag(delta.x);
                else if (CurrentView == ViewMode.Hive) HiveView.PanByScreenDelta(delta);
                else if (CurrentView == ViewMode.WorldMap) ValleyView.PanByScreenDelta(delta);
                else if (CurrentView == ViewMode.BattleArena && ArenaView) ArenaView.PanByScreenDelta(delta);
            }
            else if (released && isDraggingPointer)
            {
                isDraggingPointer = false;
                if (!dragMoved && !turntableModalOpen) HandleWorldTap(pos);
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    if (CurrentView == ViewMode.WorldMap) ValleyView.ZoomByDelta(scroll * 0.005f);
                    else if (CurrentView == ViewMode.BattleArena && ArenaView) ArenaView.ZoomByDelta(scroll * 0.0012f);
                }
            }
        }

        void HandleWorldTap(Vector2 screenPos)
        {
            Camera cam = CurrentView == ViewMode.Hive ? HiveCamera : (CurrentView == ViewMode.WorldMap ? ValleyCamera : null);
            if (!cam) return;
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out var hit, 150f)) return;

            string hitName = hit.collider.gameObject.name;
            if (CurrentView == ViewMode.Hive && hitName.StartsWith("CombCell_"))
            {
                var parts = hitName.Split('_');
                if (parts.Length == 3 && int.TryParse(parts[1], out int tier) && int.TryParse(parts[2], out int idx))
                {
                    Audio?.PlayCue("UI_Tap");
                    Hud.HandleHiveCellSelected(tier, idx);
                }
            }
            else if (CurrentView == ViewMode.WorldMap && hitName.StartsWith("Node_"))
            {
                if (Enum.TryParse<NodeId>(hitName.Substring("Node_".Length), out var nid))
                {
                    Audio?.PlayCue("UI_Tap");
                    ValleyView.SelectNode(nid);
                    Hud.RebuildContextSheet();
                }
            }
        }

        void OnApplicationPause(bool paused) { if (paused && Sim != null && Sim.AutoSaveEnabled && !(Hud && Hud.titleModal && Hud.titleModal.activeSelf)) AtomicSaveManager.WriteSave(Sim.State); }
        void OnDestroy() { if (Sim != null && Sim.AutoSaveEnabled && !(Hud && Hud.titleModal && Hud.titleModal.activeSelf)) AtomicSaveManager.WriteSave(Sim.State); }
    }
}
