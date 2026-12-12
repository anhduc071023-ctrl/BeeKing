using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BeeKing.Data;
using BeeKing.Simulation;
using BeeKing.Presentation;

namespace BeeKing.UI
{
    public sealed class BeeKingHUDController : MonoBehaviour
    {
        public BeeKingIcons icons;
        public RectTransform safeRoot;
        public RectTransform worldOverlayLayer;
        public RectTransform worldHpBarLayer;

        // Top HUD
        public RectTransform topBar;
        public UnityEngine.UI.Button[] colonyTabs = new UnityEngine.UI.Button[3];
        public TextMeshProUGUI[] colonyTabLabels = new TextMeshProUGUI[3];
        public UnityEngine.UI.Button btnResNectar, btnResPollen, btnResWax, btnResMarks, btnPendingLarvae, btnHelpGuide;
        public TextMeshProUGUI txtNectar, txtPollen, txtWax, txtMarks, txtPopulation, txtPendingLarvae;
        public UnityEngine.UI.Button btnNavPause, btnNavSpeed, btnNavSettings;
        public TextMeshProUGUI txtNavPause, txtNavSpeed;

        // Left Quest & Threat Tracker
        public RectTransform leftQuestPanel;
        public UnityEngine.UI.Button btnQuestAction, btnQuestSkip;
        public TextMeshProUGUI txtQuestTitle, txtQuestDetail, txtQuestRewardBtn;
        public UnityEngine.UI.Image imgQuestFill;
        public UnityEngine.UI.Button btnQuickAutoForage, btnQuickScout;
        public TextMeshProUGUI txtQuickAutoForage;
        public GameObject threatBannerObj;
        public UnityEngine.UI.Image imgThreatIcon;
        public TextMeshProUGUI txtThreatMsg;
        public UnityEngine.UI.Button btnThreatJump;

        // Dual-Battle Live 2nd Screen PiP (Inside-Hive Attack during Away Arena Battle!)
        public GameObject dualBattlePipObj;
        public UnityEngine.UI.RawImage imgDualHiveFeed;
        public UnityEngine.UI.Image imgDualHiveHpFill;
        public TextMeshProUGUI txtDualHiveAlert;
        public UnityEngine.UI.Button btnDualRecallDefend, btnDualViewHive;

        // Quest Guide / Relocate Pointer Banner
        public GameObject questPointerBanner;
        public TextMeshProUGUI txtQuestPointer;

        // Right Inspector Drawer
        public RectTransform rightDrawer;
        public UnityEngine.UI.Image imgSheetIcon;
        public TextMeshProUGUI txtSheetTitle, txtSheetBadge, txtSheetSubtitle, txtToast;
        public RectTransform sheetContent;

        // Bottom-Left View & Tier Dock
        public RectTransform bottomNavBar;
        public UnityEngine.UI.Button btnNavHive, btnNavValley, btnNavBattle, btnNavMutation, btnNavLibrary, btnNavHome;
        public UnityEngine.UI.Button btnTier1, btnTier2, btnTier3, btnTierAll;

        // Modals
        public GameObject titleModal;
        public UnityEngine.UI.Button btnContinueSave;
        public TextMeshProUGUI txtContinueSaveDesc;
        public UnityEngine.UI.Button btnStartCampaign, btnStartEndless, btnStartDaily, btnStartDeveloped, btnStartFounder, btnStartShowcase, btnTitleLibrary, btnTitleSettings, btnTitleExit;
        public TextMeshProUGUI txtEndlessRecordDesc, txtDailyRecordDesc;
        public UnityEngine.UI.Button[] btnJumpChapter = new UnityEngine.UI.Button[6];

        // 3D Bestiary / Library Modal
        public GameObject libraryModal;
        public UnityEngine.UI.Button btnLibTabBees, btnLibTabEnemies, btnLibClose;
        public RectTransform libraryListRoot;
        public UnityEngine.UI.RawImage imgLibraryTurntable;
        public TextMeshProUGUI txtLibUnitName, txtLibUnitTier, txtLibSkillDesc, txtLibCounterDesc;
        public UnityEngine.UI.Image[] libStatBarFills = new UnityEngine.UI.Image[5];
        public TextMeshProUGUI[] libStatLabels = new TextMeshProUGUI[5];

        public GameObject larvaChoiceModal;
        public RectTransform larvaCardsRoot;
        public TextMeshProUGUI txtLarvaCount, txtLarvaHint;
        public UnityEngine.UI.Button btnHatchClose;
        public UnityEngine.UI.Toggle toggleAutoHatch;

        public GameObject resourceGuideModal;
        public TextMeshProUGUI txtResGuideTitle, txtResGuideBody;
        public UnityEngine.UI.Button btnResGuidePrev, btnResGuideNext, btnResGuideClose;
        int resGuidePage;

        public GameObject mutationModal;
        public UnityEngine.UI.RawImage imgTurntable;
        public RectTransform mutationListRoot;
        public TextMeshProUGUI txtMutCompareTitle, txtMutCompareBenefit, txtMutCompareTradeoff, txtMutMarksBadge;
        public UnityEngine.UI.Button btnMutUnlock, btnMutClose;
        public UnityEngine.UI.Button btnMutTabMilitary, btnMutTabDevelopment;
        public UnityEngine.UI.Button[] btnTurntableRoles = new UnityEngine.UI.Button[5];
        bool mutTabDevelopment;

        public GameObject dialogueModal;
        public UnityEngine.UI.Image imgDialoguePortrait, imgDialoguePortraitFrame;
        public TextMeshProUGUI txtDialogueSpeaker, txtDialogueSubtitle, txtDialogueProgress, txtDialogueBody;
        public UnityEngine.UI.Button btnDialogueNext, btnDialogueSkip;

        readonly Queue<DialogueLine> dialogueQueue = new Queue<DialogueLine>();
        DialogueLine activeDialogueLine;
        int dialogueSeqTotal, dialogueSeqIndex;
        float dialogueTypeChars;
        bool dialogueTyping;
        bool dialogueBarEnhanced;
        readonly Dictionary<DialogueMood, Sprite> queenPortraitCache = new Dictionary<DialogueMood, Sprite>();

        public GameObject settingsModal;
        public UnityEngine.UI.Slider sliderMusic, sliderSfx;
        public UnityEngine.UI.Toggle toggleMute, toggleVibration, toggleReducedMotion, toggleHighContrast, toggleShake;
        public UnityEngine.UI.Button btnGfxLow, btnGfxMed, btnGfxHigh, btnFps30, btnFps60;
        public UnityEngine.UI.Button btnRestartStage, btnRetryCheckpoint, btnResetProgress, btnBackToTitle, btnSettingsClose;
        bool resetConfirmArmed;

        // Roguelike 1/3 Pollen Blessing Draft Modal + Active Blessings & Upgrades Overview Modal
        public GameObject blessingModal;
        public UnityEngine.UI.Button[] btnBlessingCards = new UnityEngine.UI.Button[3];
        public UnityEngine.UI.Image[] imgBlessingAccents = new UnityEngine.UI.Image[3];
        public UnityEngine.UI.Image[] imgBlessingIcons = new UnityEngine.UI.Image[3];
        public TextMeshProUGUI[] txtBlessingTags = new TextMeshProUGUI[3];
        public TextMeshProUGUI[] txtBlessingTitles = new TextMeshProUGUI[3];
        public TextMeshProUGUI[] txtBlessingDescs = new TextMeshProUGUI[3];
        readonly List<BlessingId> currentBlessingChoices = new List<BlessingId>();

        public GameObject blessingOverviewModal;
        public RectTransform blessingOverviewListRoot;
        public TextMeshProUGUI txtBlessingOverviewSummary;
        public UnityEngine.UI.Button btnBlessingOverviewClose;
        public GameObject blessingDetailPanel;
        public UnityEngine.UI.Image imgBlessingDetailIcon;
        public TextMeshProUGUI txtBlessingDetailTitle, txtBlessingDetailDesc;
        readonly List<UnityEngine.UI.Image> blessingGalleryCardBgs = new List<UnityEngine.UI.Image>();

        public GameObject victoryModal;
        public UnityEngine.UI.Image imgVictoryRankBadge;
        public TextMeshProUGUI txtVictoryRankGrade, txtVictoryHeader, txtVictoryScore, txtVictoryVerdict;
        public TextMeshProUGUI txtVictoryStats;
        public GameObject victoryBuildStrip;
        public UnityEngine.UI.Image[] victoryBlessingIcons = new UnityEngine.UI.Image[6];
        public TextMeshProUGUI txtVictoryBuildEmpty;
        public UnityEngine.UI.Button btnVictoryEndless, btnVictoryTitle;
        public GameObject finaleBannerObj;
        public UnityEngine.UI.Button btnSkipFinale;
        bool isShowingEndlessGameOver;

        // Battle Result Modal (Victory Loot Claim / Defeat / Retreat / Hive Destroyed)
        public GameObject battleResultModal;
        public GameObject battleResultLootBox;
        public UnityEngine.UI.Image imgBattleResultIcon;
        public TextMeshProUGUI txtBattleResultTitle, txtBattleResultSubtitle, txtBattleResultSummary, txtBattleResultLoot;
        public UnityEngine.UI.Button btnBattleResultClaim, btnBattleResultRetry;
        SwarmBattle pendingResultBattle;

        // Runtime
        BeeKingGameController game;
        sealed class WorldMarkerSlot
        {
            public GameObject go;
            public RectTransform rt;
            public UnityEngine.UI.Image bg;
            public TextMeshProUGUI lbl;
            public UnityEngine.UI.Button btn;
            public Action onClick;
        }
        readonly List<GameObject> dynamicControls = new List<GameObject>();
        readonly List<WorldMarkerSlot> worldMarkerPool = new List<WorldMarkerSlot>();
        readonly List<GameObject> hpBarPool = new List<GameObject>();
        readonly List<UnityEngine.UI.Image> activeGuideGlowImages = new List<UnityEngine.UI.Image>();
        float toastUntil, questPointerUntil;
        string toastText = "", questPointerText = "";
        float pulseScale = 1f;

        // Uncapped combat dispatch state (Workers excluded from combat!)
        int dispWorkers = 2, dispGuards = 3, dispSpitters = 2, dispTanks = 0, dispAssassins = 0, dispMages = 0;
        bool dispWestBypass;
        ResourceType dispCargo = ResourceType.Nectar;
        SpecialistId dispSpecialist = SpecialistId.None;
        MutationId dispMutation = MutationId.None;

        MutationId selectedMutation = MutationId.LargePollenBasket;
        BeeRole turntableRole = BeeRole.VenomSpitter;

        // Bestiary Library state
        bool libraryShowingEnemies;
        BeeRole libSelectedBee = BeeRole.Guard;
        ThreatType libSelectedEnemy = ThreatType.OrchidMantisMiniBoss;

        // Cross-tier Room Relocation state
        bool relocateMode;
        int relocateFromCell = -1, relocateFromTier = 1;
        string relocateRoomName = "";

        public void Bind(BeeKingGameController controller)
        {
            game = controller;
            if (safeRoot)
            {
                var saf = safeRoot.GetComponent<SafeAreaFitter>() ?? safeRoot.gameObject.AddComponent<SafeAreaFitter>();
                saf.Apply();
                ButtonJuicePop.AttachToAllButtons(safeRoot);
            }

            for (int i = 0; i < colonyTabs.Length; i++)
            {
                int idx = i;
                if (colonyTabs[i]) colonyTabs[i].onClick.AddListener(() => OnColonyTabClicked(idx));
            }

            if (btnResNectar) btnResNectar.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal(0); });
            if (btnResPollen) btnResPollen.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal(1); });
            if (btnResWax) btnResWax.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal(2); });
            if (btnResMarks) btnResMarks.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal(3); });
            if (btnHelpGuide) btnHelpGuide.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal(0); });
            if (btnPendingLarvae) btnPendingLarvae.onClick.AddListener(() => { PlayTap(); OpenLarvaChoiceModal(); });

            if (btnQuestAction) btnQuestAction.onClick.AddListener(OnQuestCardClicked);
            if (btnQuestSkip) btnQuestSkip.onClick.AddListener(() =>
            {
                PlayTap();
                if (game?.Campaign != null) game.Campaign.SkipOrCycleCurrentQuest();
                RefreshTopAndOverlays();
                RebuildContextSheet();
            });
            if (btnDualRecallDefend) btnDualRecallDefend.onClick.AddListener(() =>
            {
                var hb = game?.GetActiveHiveDefenseBattle();
                var c = game?.ActiveColony;
                NodeId defColId = hb != null ? hb.homeColony : (c != null ? c.colonyId : NodeId.MotherHive);
                if (game?.Sim != null)
                {
                    string err = game.Sim.EmergencyRecallToDefendHive(defColId);
                    if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                    game.SetViewMode(ViewMode.Hive);
                    hb = game.GetActiveHiveDefenseBattle();
                    if (hb != null) game.HiveView.FocusOnHiveBattle(hb);
                    else game.HiveView.SelectTierAndCell(1, 0);
                }
                RebuildContextSheet();
                RefreshTopAndOverlays();
            });
            if (btnDualViewHive) btnDualViewHive.onClick.AddListener(() =>
            {
                PlayTap();
                game.SetViewMode(ViewMode.Hive);
                var hb = game.GetActiveHiveDefenseBattle();
                if (hb != null) game.HiveView.FocusOnHiveBattle(hb);
                else game.HiveView.SelectTierAndCell(1, 0);
                RebuildContextSheet();
                RefreshTopAndOverlays();
            });
            if (btnBattleResultClaim) btnBattleResultClaim.onClick.AddListener(OnBattleResultConfirmClicked);
            if (btnBattleResultRetry) btnBattleResultRetry.onClick.AddListener(() =>
            {
                PlayConfirm();
                if (battleResultModal) battleResultModal.SetActive(false);
                pendingResultBattle = null;
                game?.RetryCheckpoint();
                game?.SetViewMode(ViewMode.Hive);
                RebuildContextSheet();
                RefreshTopAndOverlays();
            });
            if (btnThreatJump) btnThreatJump.onClick.AddListener(OnThreatBannerClicked);
            // Auto-Forage is managed exclusively inside Kho Lương (hide any legacy quick button if present)
            if (btnQuickAutoForage) btnQuickAutoForage.gameObject.SetActive(false);
            if (btnQuickScout) btnQuickScout.onClick.AddListener(() =>
            {
                var c = game?.ActiveColony;
                if (c == null) return;
                string err = game.Sim.DispatchScoutNearestFog(c.colonyId);
                if (err != null) { PlayInvalid(); ShowToast(err); }
                else { PlayConfirm(); game.SetViewMode(ViewMode.WorldMap); }
                RebuildContextSheet();
            });

            if (btnNavHive) btnNavHive.onClick.AddListener(() => { PlayTap(); game.SetViewMode(ViewMode.Hive); RebuildContextSheet(); });
            if (btnNavValley) btnNavValley.onClick.AddListener(() => { PlayTap(); CancelRelocateMode(); game.SetViewMode(ViewMode.WorldMap); RebuildContextSheet(); });
            if (btnNavBattle) btnNavBattle.onClick.AddListener(() => { PlayTap(); CancelRelocateMode(); EnterActiveBattleOrBestSkirmish(); });
            if (btnNavMutation) btnNavMutation.onClick.AddListener(() => { PlayTap(); OpenMutationModal(); });
            if (btnNavLibrary) btnNavLibrary.onClick.AddListener(() => { PlayTap(); OpenLibraryModal(false); });
            if (btnNavHome) btnNavHome.onClick.AddListener(() => { PlayTap(); OpenBlessingOverviewModal(); });
            if (btnBlessingOverviewClose) btnBlessingOverviewClose.onClick.AddListener(() => { PlayBack(); if (blessingOverviewModal) blessingOverviewModal.SetActive(false); RefreshWorldOverlayMarkers(); });
            if (btnNavSpeed) btnNavSpeed.onClick.AddListener(() => { PlayTap(); game.ToggleSpeed(); });
            if (btnNavSettings) btnNavSettings.onClick.AddListener(() => { PlayTap(); OpenSettingsModal(); });

            if (btnTier1) btnTier1.onClick.AddListener(() => SelectTier(1));
            if (btnTier2) btnTier2.onClick.AddListener(() => SelectTier(2));
            if (btnTier3) btnTier3.gameObject.SetActive(false);
            if (btnTierAll)
            {
                var lblAll = btnTierAll.GetComponentInChildren<TextMeshProUGUI>();
                if (lblAll) lblAll.text = "2 Tầng";
                btnTierAll.onClick.AddListener(() => { PlayTap(); game.SetViewMode(ViewMode.Hive); game.HiveView.SetOverviewAllTiers(true); RebuildContextSheet(); });
            }

            if (btnNavPause) btnNavPause.onClick.AddListener(() => { game.TogglePause(); });
            if (btnContinueSave) btnContinueSave.onClick.AddListener(() => { PlayConfirm(); game.ContinueSavedGame(); });
            if (btnStartCampaign) btnStartCampaign.onClick.AddListener(() => { PlayConfirm(); game.StartNewGame(GameMode.Campaign); });
            if (btnStartEndless) btnStartEndless.onClick.AddListener(() => { PlayConfirm(); game.StartNewGame(GameMode.EndlessSurvival); });
            if (btnStartDaily) btnStartDaily.onClick.AddListener(() => { PlayConfirm(); game.StartDailyChallenge(); });
            if (btnStartDeveloped) btnStartDeveloped.onClick.AddListener(() => { PlayConfirm(); game.StartNewGame(GameMode.SandboxDeveloped); });
            if (btnStartFounder) btnStartFounder.onClick.AddListener(() => { PlayConfirm(); game.StartNewGame(GameMode.SandboxFounder); });
            if (btnStartShowcase) btnStartShowcase.onClick.AddListener(() => { PlayConfirm(); game.StartNewGame(GameMode.MacroShowcase); });
            if (btnTitleLibrary) btnTitleLibrary.onClick.AddListener(() => { PlayTap(); OpenLibraryModal(false); });
            if (btnTitleSettings) btnTitleSettings.onClick.AddListener(() =>
            {
                PlayTap();
                if (settingsModal)
                {
                    settingsModal.SetActive(true);
                    settingsModal.transform.SetAsLastSibling();
                    RefreshMobileSettingsButtons();
                }
            });
            if (btnTitleExit) btnTitleExit.onClick.AddListener(() =>
            {
                PlayBack();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            if (btnSkipFinale) btnSkipFinale.onClick.AddListener(() => { PlayTap(); game.FinishAncientTreeFinale(); });

            for (int i = 0; i < btnJumpChapter.Length; i++)
            {
                int ch = i + 1;
                if (btnJumpChapter[i]) btnJumpChapter[i].onClick.AddListener(() => { PlayConfirm(); game.StartAtChapter(ch); });
            }

            if (btnLibTabBees) btnLibTabBees.onClick.AddListener(() => { PlayTap(); libraryShowingEnemies = false; RebuildLibraryUI(); });
            if (btnLibTabEnemies) btnLibTabEnemies.onClick.AddListener(() => { PlayTap(); libraryShowingEnemies = true; RebuildLibraryUI(); });
            if (btnLibClose) btnLibClose.onClick.AddListener(() => { PlayBack(); libraryModal.SetActive(false); });

            if (btnHatchClose) btnHatchClose.onClick.AddListener(() => { PlayBack(); larvaChoiceModal.SetActive(false); });
            if (toggleAutoHatch) toggleAutoHatch.onValueChanged.AddListener(v => { if (game?.ActiveColony != null) game.ActiveColony.autoRecruitLarvae = v; });

            if (btnResGuidePrev) btnResGuidePrev.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal((resGuidePage + 4) % 5); });
            if (btnResGuideNext) btnResGuideNext.onClick.AddListener(() => { PlayTap(); OpenResourceTutorialModal((resGuidePage + 1) % 5); });
            if (btnResGuideClose) btnResGuideClose.onClick.AddListener(() => { PlayBack(); if (game?.Sim != null) game.Sim.State.tutorialCompleted = true; resourceGuideModal.SetActive(false); });

            if (btnMutClose) btnMutClose.onClick.AddListener(() => { PlayBack(); mutationModal.SetActive(false); });
            if (btnMutUnlock) btnMutUnlock.onClick.AddListener(OnUnlockSelectedMutation);
            if (btnMutTabMilitary) btnMutTabMilitary.onClick.AddListener(() => { PlayTap(); SetMutationCategoryTab(false); });
            if (btnMutTabDevelopment) btnMutTabDevelopment.onClick.AddListener(() => { PlayTap(); SetMutationCategoryTab(true); });
            for (int i = 0; i < btnTurntableRoles.Length; i++)
            {
                BeeRole r = (BeeRole)i;
                if (btnTurntableRoles[i]) btnTurntableRoles[i].onClick.AddListener(() => { PlayTap(); turntableRole = r; RefreshTurntable(); });
            }

            EnsureEnhancedDialogueBar();
            if (btnDialogueNext) { btnDialogueNext.onClick.RemoveAllListeners(); btnDialogueNext.onClick.AddListener(OnDialogueNextClicked); }
            if (btnDialogueSkip) { btnDialogueSkip.onClick.RemoveAllListeners(); btnDialogueSkip.onClick.AddListener(SkipDialogueSequence); }

            if (btnSettingsClose) btnSettingsClose.onClick.AddListener(() => { PlayBack(); resetConfirmArmed = false; settingsModal.SetActive(false); });
            if (btnRestartStage) btnRestartStage.onClick.AddListener(() => { PlayConfirm(); resetConfirmArmed = false; settingsModal.SetActive(false); game.RestartCurrentStage(); });
            if (btnRetryCheckpoint) btnRetryCheckpoint.onClick.AddListener(() => { PlayConfirm(); resetConfirmArmed = false; game.RetryCheckpoint(); settingsModal.SetActive(false); });
            if (btnBackToTitle) btnBackToTitle.onClick.AddListener(() => { PlayBack(); resetConfirmArmed = false; settingsModal.SetActive(false); ShowTitleModal(true); });
            if (btnResetProgress) btnResetProgress.onClick.AddListener(() =>
            {
                if (!resetConfirmArmed)
                {
                    resetConfirmArmed = true;
                    PlayInvalid();
                    var lbl = btnResetProgress.GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl) lbl.text = "Chạm Lại Xóa!";
                    ShowToast("Chạm thêm 1 lần nữa để xác nhận xóa toàn bộ dữ liệu & chơi lại từ Chương 1!");
                    return;
                }
                resetConfirmArmed = false;
                PlayConfirm();
                game.ResetAllProgress();
            });
            if (btnGfxLow) btnGfxLow.onClick.AddListener(() => { PlayTap(); SetMobileGraphicsTier(0); });
            if (btnGfxMed) btnGfxMed.onClick.AddListener(() => { PlayTap(); SetMobileGraphicsTier(1); });
            if (btnGfxHigh) btnGfxHigh.onClick.AddListener(() => { PlayTap(); SetMobileGraphicsTier(2); });
            if (btnFps30) btnFps30.onClick.AddListener(() => { PlayTap(); SetMobileTargetFps(30); });
            if (btnFps60) btnFps60.onClick.AddListener(() => { PlayTap(); SetMobileTargetFps(60); });

            for (int i = 0; i < btnBlessingCards.Length; i++)
            {
                int idx = i;
                if (btnBlessingCards[i]) btnBlessingCards[i].onClick.AddListener(() => OnBlessingCardPicked(idx));
            }

            if (sliderMusic) sliderMusic.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.musicVolume = v; game.SaveAndApplySettings(); });
            if (sliderSfx) sliderSfx.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.sfxVolume = v; game.SaveAndApplySettings(); });
            if (toggleMute) toggleMute.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.muted = v; game.SaveAndApplySettings(); });
            if (toggleVibration) toggleVibration.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.vibrationEnabled = v; game.SaveAndApplySettings(); });
            if (toggleReducedMotion) toggleReducedMotion.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.reducedMotion = v; game.SaveAndApplySettings(); });
            if (toggleHighContrast) toggleHighContrast.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.highContrastTrails = v; game.SaveAndApplySettings(); });
            if (toggleShake) toggleShake.onValueChanged.AddListener(v => { if (game?.Settings == null) return; game.Settings.cameraShake = v; game.SaveAndApplySettings(); });

            if (btnVictoryEndless) btnVictoryEndless.onClick.AddListener(() =>
            {
                PlayConfirm();
                victoryModal.SetActive(false);
                int sumCh = pendingSummaryChapter > 0
                    ? pendingSummaryChapter
                    : (game?.Sim?.State != null ? (game.Sim.State.lastClearedChapter > 0 ? game.Sim.State.lastClearedChapter : game.Sim.State.chapter) : 0);
                if (isShowingEndlessGameOver || (game?.Sim?.State != null && BeeKingDefs.IsEndlessMode(game.Sim.State.mode)))
                {
                    isShowingEndlessGameOver = false;
                    pendingSummaryChapter = 0;
                    game.StartNewGame(GameMode.EndlessSurvival);
                }
                else if (sumCh > 0 && sumCh < 6 && game?.Sim?.State?.mode == GameMode.Campaign)
                {
                    pendingSummaryChapter = 0;
                    game.AdvanceToNextUnlockedChapter();
                }
                else
                {
                    pendingSummaryChapter = 0;
                    if (game?.Sim?.State != null) game.Sim.State.chapterClearSummaryPending = false;
                }
            });
            if (btnVictoryTitle) btnVictoryTitle.onClick.AddListener(() => { PlayBack(); isShowingEndlessGameOver = false; pendingSummaryChapter = 0; victoryModal.SetActive(false); ShowTitleModal(true); });
        }

        void PlayTap() => game?.Audio?.PlayCue("UI_Tap");
        void PlayConfirm() => game?.Audio?.PlayCue("UI_Confirm");
        void PlayBack() => game?.Audio?.PlayCue("UI_Back");
        void PlayAdjust() => game?.Audio?.PlayCue("UI_Adjust");
        void PlayInvalid() => game?.Audio?.PlayCue("UI_Invalid");

        public void CancelRelocateMode()
        {
            relocateMode = false;
            relocateFromCell = -1;
            relocateRoomName = "";
        }

        // Direct 3D Empty-Cell Tap AND Cross-Tier Relocation handler!
        public void HandleHiveCellSelected(int tier, int cellIdx)
        {
            var col = game?.ActiveColony;
            if (col == null) return;
            if (relocateMode && relocateFromCell >= 0)
            {
                string err = game.Sim.RelocateRoom(col.colonyId, relocateFromTier, relocateFromCell, tier, cellIdx);
                CancelRelocateMode();
                if (err != null) { PlayInvalid(); ShowToast(err); }
                else PlayConfirm();
            }
            game.HiveView.SelectTierAndCell(tier, cellIdx);
            RebuildContextSheet();
            RefreshTopAndOverlays();
        }

        void SelectTier(int tier)
        {
            var col = game.ActiveColony;
            if (col == null) return;
            if (!col.isMotherHive && tier > 1)
            {
                PlayInvalid();
                ShowToast("Tổ Con chỉ có 1 tầng — chuyên cung cấp tài nguyên & hỗ trợ thủ nhà!");
                return;
            }
            tier = Mathf.Clamp(tier, 1, BeeKingDefs.MaxHiveTiers);
            if (tier > col.MaxUnlockedTier)
            {
                string err = game.Sim.UnlockNextHiveTier(col.colonyId);
                if (err != null) { PlayInvalid(); ShowToast(err); return; }
            }
            PlayTap();
            game.SetViewMode(ViewMode.Hive);
            game.HiveView.SelectTierAndCell(tier, 0);
            RebuildContextSheet();
        }

        void EnterActiveBattleOrBestSkirmish()
        {
            var bat = game.GetCurrentActiveBattle();
            if (bat != null)
            {
                if (bat.kind == BattleKind.InsideHiveDefense) { game.SetViewMode(ViewMode.Hive); game.HiveView.FocusOnHiveBattle(bat); }
                else game.SetViewMode(ViewMode.BattleArena);
                RebuildContextSheet();
                return;
            }
            ShowToast("Hiện chưa có trận chiến đang diễn ra. Hãy cử quân đánh Ổ Địch trên Bản Đồ!");
        }

        void OnThreatBannerClicked()
        {
            PlayTap();
            var bat = game.GetCurrentActiveBattle();
            if (bat != null) { EnterActiveBattleOrBestSkirmish(); return; }
            var th = game.Sim.State.threats.FirstOrDefault(t => t.isActive);
            if (th != null)
            {
                game.SetViewMode(ViewMode.WorldMap);
                if (th.isProactiveRaid)
                {
                    Vector3 a = game.ValleyView.GetNodeWorldPosition(th.originStronghold);
                    Vector3 b = game.ValleyView.GetNodeWorldPosition(th.targetColony);
                    Vector3 curPos = Vector3.Lerp(a, b, Mathf.Clamp01(th.pathProgress));
                    game.ValleyView.FocusOnWorldPosition(curPos);
                }
                else
                {
                    game.ValleyView.FocusNode(th.node);
                }
                RebuildContextSheet();
            }
        }

        public void OnQuestCardClicked()
        {
            if (game?.Campaign == null) return;
            if (game.Sim?.State != null && game.Sim.State.mode == GameMode.Campaign && game.Sim.State.chapterClearSummaryPending)
            {
                PlayConfirm();
                int clearedCh = game.Sim.State.lastClearedChapter > 0 ? game.Sim.State.lastClearedChapter : game.Sim.State.chapter;
                ShowChapterSummary(clearedCh, game.Sim.State);
                return;
            }
            var q = game.Campaign.GetCurrentQuestTarget();
            if (q.questId == "FREE_ENDLESS_WAVE" && game.Sim?.State != null)
            {
                if (!game.Sim.State.endlessWaveActive)
                {
                    PlayConfirm();
                    var bat = game.Sim.LaunchEndlessWave(true);
                    if (bat != null)
                    {
                        game.SelectColony(bat.homeColony);
                        game.SetViewMode(ViewMode.Hive);
                        game.HiveView.FocusOnHiveBattle(bat);
                    }
                }
                else
                {
                    PlayTap();
                    var hb = game.GetActiveHiveDefenseBattle();
                    if (hb != null)
                    {
                        game.SelectColony(hb.homeColony);
                        game.SetViewMode(ViewMode.Hive);
                        game.HiveView.FocusOnHiveBattle(hb);
                    }
                    else
                    {
                        game.SetViewMode(ViewMode.Hive);
                    }
                }
                RebuildContextSheet();
                RefreshTopAndOverlays();
                return;
            }
            if (q.canClaim)
            {
                PlayConfirm();
                game.Campaign.ClaimCurrentQuestReward();
                RebuildContextSheet();
                RefreshTopAndOverlays();
                return;
            }

            PlayTap();
            if (q.openMutationModal)
            {
                OpenMutationModal();
            }
            else if (q.inHiveView)
            {
                if (q.questId == "C2_Q5_MANAGE_SUBCOLONY")
                {
                    var subCol = game.Sim?.State?.colonies?.FirstOrDefault(c => c.isOwned && !c.isMotherHive);
                    if (subCol != null) game.SelectColony(subCol.colonyId);
                }
                if (q.targetTier > game.ActiveColony.MaxUnlockedTier) game.HiveView.SelectTierAndCell(1, 0);
                else game.HiveView.SelectTierAndCell(q.targetTier, q.targetCell);
                game.SetViewMode(ViewMode.Hive);
            }
            else
            {
                game.SetViewMode(ViewMode.WorldMap);
                game.ValleyView.FocusNode(q.targetNode);
            }
            questPointerText = q.guideHintVi;
            questPointerUntil = Time.unscaledTime + 7f;
            RebuildContextSheet();
            RefreshTopAndOverlays();
        }

        // 3D Bestiary / Library Modal
        public void OpenLibraryModal(bool showEnemies, BeeRole initialBee = BeeRole.Guard, ThreatType initialEnemy = ThreatType.OrchidMantisMiniBoss)
        {
            if (!libraryModal) return;
            libraryShowingEnemies = showEnemies;
            if (!showEnemies) libSelectedBee = initialBee;
            else libSelectedEnemy = initialEnemy;
            libraryModal.SetActive(true);
            RebuildLibraryUI();
        }

        void RebuildLibraryUI()
        {
            if (!libraryModal || !libraryListRoot) return;
            if (btnLibTabBees)
            {
                btnLibTabBees.GetComponent<UnityEngine.UI.Image>().color = !libraryShowingEnemies ? BeeKingTheme.AccentAmber : BeeKingTheme.CardSurface;
                var l = btnLibTabBees.GetComponentInChildren<TextMeshProUGUI>();
                if (l) l.color = !libraryShowingEnemies ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            }
            if (btnLibTabEnemies)
            {
                btnLibTabEnemies.GetComponent<UnityEngine.UI.Image>().color = libraryShowingEnemies ? BeeKingTheme.HazardCrimson : BeeKingTheme.CardSurface;
                var l = btnLibTabEnemies.GetComponentInChildren<TextMeshProUGUI>();
                if (l) l.color = BeeKingTheme.TextPrimary;
            }

            for (int i = libraryListRoot.childCount - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(libraryListRoot.GetChild(i).gameObject);

            if (!libraryShowingEnemies)
            {
                BeeRole[] libBees = { BeeRole.Guard, BeeRole.VenomSpitter, BeeRole.ArmorTank, BeeRole.WindAssassin, BeeRole.PollenMage, BeeRole.Scout, BeeRole.Worker };
                foreach (var role in libBees)
                {
                    var st = BeeKingDefs.Roles[role];
                    bool unlocked = game?.Sim == null || game.Sim.IsRoleUnlocked(role);
                    bool sel = libSelectedBee == role;
                    string tag = unlocked ? (st.isCombatUnit ? $"HP {st.maxHp} · ATK {st.attack}" : "Kinh tế / Trinh sát") : $"Khóa ({BeeKingDefs.Mutations[st.requiredMutation].nameVi})";
                    Color bg = sel ? BeeKingTheme.AccentAmber : (unlocked ? BeeKingTheme.CardSurface : new Color(0.16f, 0.12f, 0.10f, 1f));
                    CreateRichActionCard(libraryListRoot, st.nameVi, st.roleSummaryVi, tag, GetRoleIcon(role), bg, () =>
                    {
                        PlayTap(); libSelectedBee = role; RebuildLibraryUI();
                    });
                }

                var cur = BeeKingDefs.Roles[libSelectedBee];
                bool curUnlocked = game?.Sim == null || game.Sim.IsRoleUnlocked(libSelectedBee);
                if (txtLibUnitName) txtLibUnitName.text = cur.nameVi;
                if (txtLibUnitTier) txtLibUnitTier.text = cur.isCombatUnit
                    ? (curUnlocked ? "QUÂN CHIẾN ĐẤU · SẴN SÀNG" : $"MỞ KHÓA BẰNG ĐỘT BIẾN [{BeeKingDefs.Mutations[cur.requiredMutation].nameVi}]")
                    : "QUÂN HỖ TRỢ / THU HOẠCH";

                float atkSpeed = 1f / Mathf.Max(0.4f, cur.attackInterval);
                SetLibStat(0, $"Máu (HP): {cur.maxHp}", cur.maxHp / 50f);
                SetLibStat(1, $"Sát Thương (ATK): {cur.attack}", cur.attack / 12f);
                SetLibStat(2, $"Tốc Đánh: {atkSpeed:0.00} đòn/giây (hồi {cur.attackInterval:0.00}s)", atkSpeed / 1.0f);
                SetLibStat(3, $"Tầm Đánh: {cur.attackRange:0.0} m ({(cur.attackRange >= 2.5f ? "Tầm Xa" : "Cận Chiến")})", cur.attackRange / 4.5f);
                SetLibStat(4, $"Tốc Bay: {cur.speedMps:0.0} m/s", cur.speedMps / 6.0f);

                if (txtLibSkillDesc) txtLibSkillDesc.text = $"• Kỹ năng: {cur.specialSkillVi}\n• Chi phí huấn luyện: {cur.nectarCost} Mật + {cur.pollenCost} Phấn ({cur.batchCount} con/mẻ)";
                if (txtLibCounterDesc) txtLibCounterDesc.text = cur.requiredMutation == MutationId.None
                    ? "Cách có: Tuyển ngay từ Ấu Trùng Nở hoặc Buồng Ấu Trùng!"
                    : $"Mở khóa: Nghiên cứu Đột Biến [{BeeKingDefs.Mutations[cur.requiredMutation].nameVi}] trong Viện Chuyển Dạng!";

                game?.Turntable?.Show(libSelectedBee, cur.requiredMutation);
                if (imgLibraryTurntable && game?.Turntable?.targetTexture) imgLibraryTurntable.texture = game.Turntable.targetTexture;
            }
            else
            {
                foreach (var kv in BeeKingDefs.Enemies)
                {
                    var en = kv.Value;
                    bool sel = libSelectedEnemy == en.type;
                    Color bg = sel ? BeeKingTheme.HazardCrimson : (en.isBoss ? new Color(0.28f, 0.14f, 0.14f, 1f) : BeeKingTheme.CardSurface);
                    CreateRichActionCard(libraryListRoot, en.nameVi, en.tierLabelVi, $"HP {en.baseHp} · ATK {en.baseAttack}", icons.GetThreatIcon(en.type), bg, () =>
                    {
                        PlayTap(); libSelectedEnemy = en.type; RebuildLibraryUI();
                    });
                }

                if (!BeeKingDefs.Enemies.TryGetValue(libSelectedEnemy, out var curE)) curE = BeeKingDefs.Enemies[ThreatType.AntRaider];
                if (txtLibUnitName) txtLibUnitName.text = curE.nameVi;
                if (txtLibUnitTier) txtLibUnitTier.text = curE.tierLabelVi;

                float eAtkSpeed = 1f / Mathf.Max(0.4f, curE.attackInterval);
                SetLibStat(0, $"Máu (HP): {curE.baseHp}", curE.baseHp / 240f);
                SetLibStat(1, $"Sát Thương (ATK): {curE.baseAttack}", curE.baseAttack / 12f);
                SetLibStat(2, $"Tốc Đánh: {eAtkSpeed:0.00} đòn/giây (hồi {curE.attackInterval:0.00}s)", eAtkSpeed / 1.0f);
                SetLibStat(3, $"Tầm Đánh: {curE.attackRange:0.0} m ({(curE.attackRange >= 2.5f ? "Tầm Xa / Pháo" : "Cận Chiến")})", curE.attackRange / 6.0f);
                SetLibStat(4, $"Tốc Di Chuyển: {curE.speedMps:0.0} m/s", curE.speedMps / 4.0f);

                if (txtLibSkillDesc) txtLibSkillDesc.text = $"• Kỹ năng đặc biệt: {curE.specialSkillVi}";
                if (txtLibCounterDesc) txtLibCounterDesc.text = $"• Mẹo khắc chế: {curE.counterTipVi}";

                game?.Turntable?.ShowEnemy(curE.type);
                if (imgLibraryTurntable && game?.Turntable?.targetTexture) imgLibraryTurntable.texture = game.Turntable.targetTexture;
            }
        }

        void SetLibStat(int idx, string text, float fill01)
        {
            if (libStatLabels != null && idx < libStatLabels.Length && libStatLabels[idx]) libStatLabels[idx].text = text;
            if (libStatBarFills != null && idx < libStatBarFills.Length && libStatBarFills[idx]) libStatBarFills[idx].fillAmount = Mathf.Clamp01(fill01);
        }

        public void OpenLarvaChoiceModal()
        {
            if (!larvaChoiceModal || game?.ActiveColony == null) return;
            var col = game.ActiveColony;
            if (txtLarvaCount) txtLarvaCount.text = $"Ấu Trùng Sẵn Sàng Tuyển: {col.pendingLarvae}";
            if (txtLarvaHint) txtLarvaHint.text = $"Quân hiện tại {col.TotalPopulation}/{col.PopCap} · Mở Đột Biến để mở thêm Ong Thiết Giáp, Sát Thủ Gió & Pháp Sư Phấn!";
            if (toggleAutoHatch) toggleAutoHatch.SetIsOnWithoutNotify(col.autoRecruitLarvae);

            if (larvaCardsRoot)
            {
                for (int i = larvaCardsRoot.childCount - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(larvaCardsRoot.GetChild(i).gameObject);
                BeeRole[] hatchable = { BeeRole.Worker, BeeRole.Scout, BeeRole.Guard, BeeRole.VenomSpitter, BeeRole.ArmorTank, BeeRole.WindAssassin, BeeRole.PollenMage };
                foreach (var role in hatchable)
                {
                    var st = BeeKingDefs.Roles[role];
                    bool unlocked = game.Sim.IsRoleUnlocked(role);
                    int cap = col.GetRoleHousingCap(role);
                    bool needsQuarters = unlocked && cap <= 0;
                    int nec = role == BeeRole.Worker ? 1 : role == BeeRole.Scout ? 2 : role == BeeRole.Guard ? 2 : 3;
                    int pol = role == BeeRole.Worker ? 0 : role == BeeRole.Scout ? 1 : role == BeeRole.Guard ? 2 : 3;
                    string costStr = !unlocked ? $"Cần [{BeeKingDefs.Mutations[st.requiredMutation].nameVi}]"
                        : needsQuarters ? "Cần xây Ô Ở!"
                        : $"{nec}M{(pol > 0 ? $" + {pol}P" : "")}";
                    string detailStr = needsQuarters
                        ? "Hãy xây [Ô Ở Đàn Ong]\n& phân loài này trước!"
                        : $"HP {st.maxHp} · ATK {st.attack}\n{col.GetRoleTotalCount(role)}/{cap} chỗ";
                    Color bg = (!unlocked || needsQuarters) ? new Color(0.14f, 0.11f, 0.09f, 1f) : (st.isCombatUnit ? new Color(0.20f, 0.16f, 0.11f, 1f) : BeeKingTheme.CardSurface);
                    CreateDynamicLarvaCard(larvaCardsRoot, GetRoleIcon(role), $"{st.shortNameVi} (+{st.batchCount})", costStr, detailStr, bg, unlocked && !needsQuarters, () => OnRecruitFromLarva(role));
                }
            }
            larvaChoiceModal.SetActive(true);
        }

        void CreateDynamicLarvaCard(Transform parent, Sprite ic, string title, string cost, string desc, Color bg, bool interactable, Action onClick)
        {
            var go = new GameObject("LarvaCard_" + title, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = icons.frameAmberCard; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = bg;
            var btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.interactable = interactable;
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.08f, 1.08f, 1.08f, 1f), new Color(0.85f, 0.85f, 0.85f, 1f), BeeKingTheme.AccentDisabled);
            btn.onClick.AddListener(() => onClick?.Invoke());
            var vl = go.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(8, 8, 12, 10); vl.spacing = 6f; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            var icGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
            icGo.transform.SetParent(go.transform, false);
            icGo.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 64f;
            var icImg = icGo.GetComponent<UnityEngine.UI.Image>(); icImg.sprite = ic; icImg.preserveAspect = true; icImg.raycastTarget = false;

            var tLbl = CreateLabel(go.transform, title, 16, FontStyles.Bold, interactable ? BeeKingTheme.NectarGold : BeeKingTheme.TextSecondary, TextAlignmentOptions.Center);
            tLbl.raycastTarget = false; tLbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 26f;
            if (!TryBuildInlineCostRow(go.transform, cost, 24f))
            {
                var cLbl = CreateLabel(go.transform, cost, 13, FontStyles.Bold, interactable ? BeeKingTheme.PollenSaffron : BeeKingTheme.HazardCrimson, TextAlignmentOptions.Center);
                cLbl.raycastTarget = false; cLbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 24f;
            }
            var dLbl = CreateLabel(go.transform, desc, 13, FontStyles.Normal, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
            dLbl.raycastTarget = false; dLbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;
        }

        void OnRecruitFromLarva(BeeRole role)
        {
            if (game?.ActiveColony == null) return;
            string err = game.Sim.HatchLarvaAs(game.ActiveColony.colonyId, role, false);
            if (err != null) { PlayInvalid(); ShowToast(err); return; }
            PlayConfirm();
            game.ActiveColony.autoRecruitRole = role;
            if (game.ActiveColony.pendingLarvae <= 0) larvaChoiceModal.SetActive(false);
            else OpenLarvaChoiceModal();
            RebuildContextSheet();
            RefreshTopAndOverlays();
        }

        public void OpenResourceTutorialModal(int page)
        {
            if (!resourceGuideModal) return;
            resGuidePage = Mathf.Clamp(page, 0, 4);
            resourceGuideModal.SetActive(true);
            if (resGuidePage == 4)
            {
                txtResGuideTitle.text = "HƯỚNG DẪN NHANH: KHO LƯƠNG · TỔ 1 TẦNG & ĐẠI BOSS";
                txtResGuideBody.text =
                    "1. CÀI SỐ ONG THỢ ĐI KIẾM ĐỒ TRONG [KHO LƯƠNG]:\n" +
                    "   • Chạm vào buồng [Kho Lương] trong tổ để Bật/Tắt Tự Động Thu Hoạch và chỉnh số lượng Ong Thợ đi lấy Mật / Phấn theo ý muốn!\n" +
                    "   • Tổng số Thợ Mật + Thợ Phấn luôn bám sát số Ong Thợ thật đang có trong tổ.\n\n" +
                    "2. TỔ 1 TẦNG TINH GỌN · ĐƯỜNG BAY NGẮN NHẤT & PHÒNG THỦ:\n" +
                    "   • Nâng chất lượng đàn ong qua [Viện Chuyển Dạng], [Viện Quân Sự] (C1–C5) và Thẻ Phước Lành; Chương 2 mở Buồng Chúa Non lập Tổ Con!\n" +
                    "   • Khi địch kéo quân tập kích tổ, chạm vào cảnh báo đỏ để xem đường đi & vị trí địch đang tới trên Bản Đồ!\n\n" +
                    "3. ĐẠI BOSS CHƯƠNG 6 · UY ÁP ĐẾ VƯƠNG:\n" +
                    "   • Chúa Vò Vẽ càng đông quân ta càng nhiều máu & mạnh hơn, có tuyệt kỹ Lôi Đình CHOÁNG TOÀN SÂN 1.5s — hãy bật Che Đàn đúng nhịp!";
                return;
            }

            ResourceType rt = (ResourceType)resGuidePage;
            var info = BeeKingDefs.ResourceGuide[rt];
            txtResGuideTitle.text = $"TÀI NGUYÊN ({resGuidePage + 1}/4): {info.nameVi}";
            txtResGuideBody.text =
                $"• CÔNG DỤNG:\n{info.roleDescVi}\n\n" +
                $"• CÁCH KIẾM:\n{info.sourceDescVi}\n\n" +
                $"Mẹo: Chạm vào ô Nhiệm Vụ ở góc trái bất cứ lúc nào để được chỉ đường & nhận thưởng!";
        }

        public void ShowToast(string msg) { if (string.IsNullOrEmpty(msg)) return; toastText = msg; toastUntil = Time.unscaledTime + 3.4f; pulseScale = 1.12f; }
        int pendingSummaryChapter;
        bool chapterSummaryQueued;

        public void ShowTitleModal(bool show)
        {
            if (show) ClearDialogueSilent();
            if (titleModal) titleModal.SetActive(show);
            // Hide gameplay HUD panels when Title Menu is open so ONLY the clean live 3D sunlit Hive shines behind!
            bool showGameplayHud = !show;
            if (topBar) topBar.gameObject.SetActive(showGameplayHud);
            if (leftQuestPanel) leftQuestPanel.gameObject.SetActive(showGameplayHud);
            if (btnQuickScout && btnQuickScout.transform.parent && btnQuickScout.transform.parent != safeRoot)
                btnQuickScout.transform.parent.gameObject.SetActive(showGameplayHud);
            if (btnQuickAutoForage) btnQuickAutoForage.gameObject.SetActive(false);
            if (rightDrawer) rightDrawer.gameObject.SetActive(showGameplayHud);
            if (bottomNavBar) bottomNavBar.gameObject.SetActive(showGameplayHud);
            if (dualBattlePipObj && show) dualBattlePipObj.SetActive(false);
            if (finaleBannerObj && show) finaleBannerObj.SetActive(false);
            if (blessingOverviewModal && show) blessingOverviewModal.SetActive(false);

            // Sync outer Title Screen texts dynamically with the Ancient Tree story & 2-tier hive (even on pre-saved scenes!)
            if (show && titleModal)
            {
                SyncOuterTitleStoryTexts();
                if (btnContinueSave)
                {
                    bool hasSave = AtomicSaveManager.HasValidSave(out var prev);
                    btnContinueSave.gameObject.SetActive(hasSave);
                    if (hasSave && txtContinueSaveDesc)
                    {
                        int pop = prev.colonies != null ? prev.colonies.Sum(c => c.TotalPopulation) : 0;
                        int mins = Mathf.FloorToInt(prev.playTimeSeconds / 60f);
                        int secs = Mathf.FloorToInt(prev.playTimeSeconds % 60f);
                        string modeTxt = BeeKingDefs.IsEndlessMode(prev.mode) ? $"Sinh Tồn · W{prev.endlessWave}"
                            : (BeeKingDefs.IsSandboxMode(prev.mode) ? "Sa Bàn" : $"Chương {prev.chapter}");
                        txtContinueSaveDesc.text = $"{modeTxt} · {pop} Ong · Dấu: {prev.adaptationMarks} · Thời gian {mins:00}:{secs:00}";
                    }
                }
                if (txtEndlessRecordDesc)
                {
                    var s = game?.Settings;
                    if (s != null && s.bestEndlessWave > 0)
                        txtEndlessRecordDesc.text = $"Kỷ lục: Wave {s.bestEndlessWave} · Hạng {s.bestEndlessRank} ({s.bestEndlessScore:N0}đ)";
                    else
                        txtEndlessRecordDesc.text = "Thủ Wave · Thẻ Phước Lành · Chi viện liên tổ.";
                }
                if (txtDailyRecordDesc)
                {
                    int todaySeed = BeeKingDefs.GetTodayDailySeed(out string todayKey);
                    var s = game?.Settings;
                    if (s != null && s.bestDailyDateKey == todayKey && s.bestDailyWave > 0)
                        txtDailyRecordDesc.text = $"Hôm nay ({todayKey}): Wave {s.bestDailyWave} · {s.bestDailyScore:N0}đ";
                    else
                        txtDailyRecordDesc.text = $"Ngày {todayKey} · Seed #{todaySeed}";
                }
            }

            // All Chapters (C1-C6) are directly selectable on Title Screen!
            if (show && btnJumpChapter != null && game != null)
            {
                string[] shortChapNames = { "C1 · Thức Tỉnh", "C2 · Tách Đàn", "C3 · Đồi Độc", "C4 · Cuồng Nộ", "C5 · Đêm Giáp", "C6 · Cổ Thụ" };
                for (int i = 0; i < btnJumpChapter.Length; i++)
                {
                    if (!btnJumpChapter[i]) continue;
                    var img = btnJumpChapter[i].GetComponent<UnityEngine.UI.Image>();
                    if (img) img.color = BeeKingTheme.CardSurface;
                    var lbl = btnJumpChapter[i].GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl)
                    {
                        lbl.text = shortChapNames[i];
                        lbl.color = BeeKingTheme.TextPrimary;
                    }
                }
            }
        }

        void SyncOuterTitleStoryTexts()
        {
            if (!titleModal) return;
            var tEdition = titleModal.transform.Find("HeroCrestCard/EditionPill")?.GetComponent<TextMeshProUGUI>();
            if (tEdition) tEdition.text = "CHIẾN THUẬT TỔ ONG 3D";
            var tSub = titleModal.transform.Find("HeroCrestCard/GameSub")?.GetComponent<TextMeshProUGUI>();
            if (tSub) tSub.text = "Nguồn nước ô nhiễm khiến côn trùng rừng già đột biến mất trí. Nhờ phấn Hoa Tinh Khiết thức tỉnh ý thức, hãy dẫn đàn ong tìm đường về Cây Cổ Thụ thanh tẩy khu rừng!";
            var featRow = titleModal.transform.Find("HeroCrestCard/FeatureBadges");
            if (featRow)
            {
                var fLe = featRow.GetComponent<UnityEngine.UI.LayoutElement>();
                if (fLe) { fLe.minHeight = 62f; fLe.preferredHeight = 64f; }
                string[] feats =
                {
                    "<b>XÂY DỰNG</b>\n<size=11><color=#EDE2CE>Đế chế trong tổ</color></size>",
                    "<b>CHỈ HUY</b>\n<size=11><color=#EDE2CE>Quân đoàn ong</color></size>",
                    "<b>TIẾN HÓA</b>\n<size=11><color=#EDE2CE>Giống loài mới</color></size>"
                };
                for (int i = 0; i < Mathf.Min(feats.Length, featRow.childCount); i++)
                {
                    var lbl = featRow.GetChild(i).GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl)
                    {
                        lbl.richText = true;
                        lbl.lineSpacing = 4f;
                        lbl.text = feats[i];
                    }
                }
            }
            if (btnStartCampaign)
            {
                var d = btnStartCampaign.transform.Find("TextCol/Desc")?.GetComponent<TextMeshProUGUI>();
                if (d) d.text = "6 chương mở tự do · C1 Đột Biến & Quân Sự · C2 Tách Đàn Tổ Con · C6 Đại Boss.";
            }
            if (txtEndlessRecordDesc && (game?.Settings == null || game.Settings.bestEndlessWave <= 0))
                txtEndlessRecordDesc.text = "Thủ Wave · Thẻ Phước Lành · Chi viện bay liên tổ.";
        }

        public void ShowBattleResultModal(SwarmBattle b)
        {
            if (!battleResultModal || b == null) return;
            pendingResultBattle = b;
            var col = game?.Sim?.GetColony(b.homeColony) ?? game?.ActiveColony;

            string fallenDetail = "";
            if (b.fallenByRole != null && b.totalFallen > 0)
            {
                var parts = new List<string>();
                foreach (var kv in b.fallenByRole)
                    if (kv.Value > 0 && BeeKingDefs.Roles.TryGetValue(kv.Key, out var r))
                        parts.Add($"{kv.Value} {r.shortNameVi}");
                fallenDetail = string.Join(", ", parts);
            }

            if (b.playerWon)
            {
                if (imgBattleResultIcon) imgBattleResultIcon.sprite = icons.iconQuest ? icons.iconQuest : icons.iconBattle;
                if (txtBattleResultTitle) { txtBattleResultTitle.text = "CHIẾN THẮNG RỰC RỠ!"; txtBattleResultTitle.color = BeeKingTheme.PollenSaffron; }
                if (txtBattleResultSubtitle) txtBattleResultSubtitle.text = $"{b.titleVi} · Toàn thắng!";
                if (txtBattleResultSummary)
                {
                    string lossLine = b.totalFallen > 0
                        ? $"• Hy sinh vĩnh viễn: {b.totalFallen} ong ({fallenDetail}) — cần tuyển thêm quân mới."
                        : "• Tổn thất: 0 ong hy sinh — bảo toàn lực lượng tuyệt đối!";
                    string woundLine = b.totalWoundedSurvivors > 0
                        ? $"• Bị thương trở về: {b.totalWoundedSurvivors} ong đã vào Buồng Trị Thương (chỉ phòng thủ được cho tới khi hồi máu)."
                        : "• Sức khỏe quân: Toàn bộ quân sống sót đều sung mãn!";
                    string hiveLine = col != null ? $"• Độ bền Lõi Tổ {col.nameVi}: {col.hiveHp}/{col.HiveMaxHp} HP" : "";
                    txtBattleResultSummary.text = $"{lossLine}\n\n{woundLine}\n\n{hiveLine}";
                }
                if (battleResultLootBox) battleResultLootBox.SetActive(true);
                if (txtBattleResultLoot)
                {
                    string marksTxt = b.rewardMarks > 0 ? $"  ·  +{b.rewardMarks} Dấu Thích Nghi" : "";
                    string larvaTxt = b.rescuedLarvae > 0 ? $"  ·  Cứu {b.rescuedLarvae} Ấu Trùng" : "";
                    txtBattleResultLoot.text = $"+{b.rewardNectar} Mật  ·  +{b.rewardPollen} Phấn  ·  +{b.rewardWax} Sáp{marksTxt}{larvaTxt}";
                }
                if (btnBattleResultClaim)
                {
                    btnBattleResultClaim.GetComponent<UnityEngine.UI.Image>().color = BeeKingTheme.MossSafe;
                    var lbl = btnBattleResultClaim.GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl) { lbl.text = "NHẬN CHIẾN LỢI PHẨM"; lbl.color = BeeKingTheme.TextPrimary; }
                }
                if (btnBattleResultRetry) btnBattleResultRetry.gameObject.SetActive(false);
            }
            else if (b.hiveDestroyed)
            {
                if (imgBattleResultIcon) imgBattleResultIcon.sprite = icons.iconHazardBoss ? icons.iconHazardBoss : icons.iconBattle;
                if (txtBattleResultTitle) { txtBattleResultTitle.text = "TỔ ONG ĐÃ BỊ PHÁ HỦY!"; txtBattleResultTitle.color = BeeKingTheme.HazardCrimson; }
                if (txtBattleResultSubtitle) txtBattleResultSubtitle.text = $"{b.titleVi} · Lõi Tổ cạn 0 HP!";
                if (txtBattleResultSummary)
                    txtBattleResultSummary.text = $"• Kẻ địch đã phá hủy hoàn toàn Lõi Tổ {col?.nameVi}!\n• Số ong hy sinh: {b.totalFallen}{(string.IsNullOrEmpty(fallenDetail) ? "" : $" ({fallenDetail})")}.\n• Hãy thử lại từ Checkpoint gần nhất (vẫn giữ nguyên Dấu Thích Nghi & Đột Biến)!";
                if (battleResultLootBox) battleResultLootBox.SetActive(false);
                if (btnBattleResultClaim)
                {
                    btnBattleResultClaim.GetComponent<UnityEngine.UI.Image>().color = BeeKingTheme.ElevatedSlot;
                    var lbl = btnBattleResultClaim.GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl) { lbl.text = "Đóng Thông Báo"; lbl.color = BeeKingTheme.TextPrimary; }
                }
                if (btnBattleResultRetry) btnBattleResultRetry.gameObject.SetActive(true);
            }
            else if (b.larvaeStolenDefeat)
            {
                int lostLarvae = Mathf.Max(b.larvaeLostEscaped, b.stolenLarvaePending - b.rescuedLarvae);
                if (imgBattleResultIcon) imgBattleResultIcon.sprite = icons.iconHazardAnt ? icons.iconHazardAnt : icons.iconBattle;
                if (txtBattleResultTitle) { txtBattleResultTitle.text = "THẤT BẠI — BỊ TRỘM ẤU TRÙNG!"; txtBattleResultTitle.color = BeeKingTheme.HazardCrimson; }
                if (txtBattleResultSubtitle) txtBattleResultSubtitle.text = $"{b.titleVi} · Tổng kết thiệt hại (KHÔNG có thưởng!)";
                if (txtBattleResultSummary)
                    txtBattleResultSummary.text =
                        $"• Ấu trùng bị cướp mất: -{lostLarvae} ấu trùng!\n" +
                        $"• Ong hy sinh vĩnh viễn: {b.totalFallen} ong{(string.IsNullOrEmpty(fallenDetail) ? "" : $" ({fallenDetail})")}.\n" +
                        $"• Ong bị thương vào Buồng Trị Thương: {b.totalWoundedSurvivors} ong.\n" +
                        $"• Độ bền Lõi Tổ còn lại: {col?.hiveHp}/{col?.HiveMaxHp} HP.\n\n" +
                        $"Mẹo: Giữ lại Vệ Binh / Thiết Giáp trong tổ hoặc đưa Buồng Ấu Trùng xuống Tầng 2 để bảo vệ!";
                if (battleResultLootBox) battleResultLootBox.SetActive(false);
                if (btnBattleResultClaim)
                {
                    btnBattleResultClaim.GetComponent<UnityEngine.UI.Image>().color = BeeKingTheme.HazardCrimson;
                    var lbl = btnBattleResultClaim.GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl) { lbl.text = "XÁC NHẬN THIỆT HẠI"; lbl.color = BeeKingTheme.TextPrimary; }
                }
                if (btnBattleResultRetry) btnBattleResultRetry.gameObject.SetActive(false);
            }
            else if (b.wasRetreat)
            {
                if (imgBattleResultIcon) imgBattleResultIcon.sprite = icons.iconCmdRetreat ? icons.iconCmdRetreat : icons.iconBattle;
                if (txtBattleResultTitle) { txtBattleResultTitle.text = "RÚT LUI BẢO TOÀN QUÂN"; txtBattleResultTitle.color = BeeKingTheme.AccentAmber; }
                if (txtBattleResultSubtitle) txtBattleResultSubtitle.text = $"{b.titleVi} · Đã rút khỏi chiến trường";
                if (txtBattleResultSummary)
                    txtBattleResultSummary.text =
                        $"• Quân sống sót bay về tổ: {b.totalSurvivors} ong.\n" +
                        $"• Ong bị thương vào Buồng Trị Thương: {b.totalWoundedSurvivors} ong.\n" +
                        $"  (Ong bị thương KHÔNG thể điều đi tấn công cho tới khi chữa lành, nhưng vẫn có thể phòng thủ khi tổ bị tập kích!)\n" +
                        $"• Đã hy sinh vĩnh viễn: {b.totalFallen} ong{(string.IsNullOrEmpty(fallenDetail) ? "" : $" ({fallenDetail})")}.";
                if (battleResultLootBox) battleResultLootBox.SetActive(false);
                if (btnBattleResultClaim)
                {
                    btnBattleResultClaim.GetComponent<UnityEngine.UI.Image>().color = BeeKingTheme.AccentAmber;
                    var lbl = btnBattleResultClaim.GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl) { lbl.text = "XÁC NHẬN & VỀ BẢN ĐỒ"; lbl.color = BeeKingTheme.PanelChitin; }
                }
                if (btnBattleResultRetry) btnBattleResultRetry.gameObject.SetActive(false);
            }
            else
            {
                if (imgBattleResultIcon) imgBattleResultIcon.sprite = icons.iconHazardHornet ? icons.iconHazardHornet : icons.iconBattle;
                if (txtBattleResultTitle) { txtBattleResultTitle.text = "TRẬN ĐÁNH THẤT BẠI!"; txtBattleResultTitle.color = BeeKingTheme.HazardCrimson; }
                if (txtBattleResultSubtitle) txtBattleResultSubtitle.text = $"{b.titleVi} · Đội quân đã bị đánh bại";
                if (txtBattleResultSummary)
                    txtBattleResultSummary.text =
                        $"• Toàn bộ quân xuất trận đã bị tiêu diệt ({b.totalFallen} ong hy sinh vĩnh viễn{(string.IsNullOrEmpty(fallenDetail) ? "" : $": {fallenDetail}")}).\n\n" +
                        $"• Các ong đã hy sinh đã biến mất khỏi đàn — hãy về Buồng Ấu Trùng tuyển thêm quân mới và nâng cấp Đột Biến trước khi tái chiến!";
                if (battleResultLootBox) battleResultLootBox.SetActive(false);
                if (btnBattleResultClaim)
                {
                    btnBattleResultClaim.GetComponent<UnityEngine.UI.Image>().color = BeeKingTheme.HazardCrimson;
                    var lbl = btnBattleResultClaim.GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl) { lbl.text = "XÁC NHẬN"; lbl.color = BeeKingTheme.TextPrimary; }
                }
                if (btnBattleResultRetry) btnBattleResultRetry.gameObject.SetActive(false);
            }

            battleResultModal.SetActive(true);
        }

        void OnBattleResultConfirmClicked()
        {
            if (pendingResultBattle != null && pendingResultBattle.playerWon && !pendingResultBattle.lootClaimed)
            {
                PlayConfirm();
                game?.Sim?.ClaimBattleLoot(pendingResultBattle);
            }
            else
            {
                PlayBack();
            }

            bool wasAway = pendingResultBattle != null && pendingResultBattle.kind != BattleKind.InsideHiveDefense;
            bool wasSiegeWin = pendingResultBattle != null && pendingResultBattle.playerWon && pendingResultBattle.kind == BattleKind.TerritorySiege;
            bool eligibleForBlessing = pendingResultBattle != null && pendingResultBattle.playerWon && pendingResultBattle.grantsBlessingDraft;
            NodeId clearedNodeId = pendingResultBattle != null ? pendingResultBattle.mapNode : NodeId.MotherHive;
            pendingResultBattle = null;
            if (battleResultModal) battleResultModal.SetActive(false);

            if (wasAway && game != null && game.CurrentView == ViewMode.BattleArena && game.GetActiveAwayBattle() == null)
                game.SetViewMode(ViewMode.WorldMap);

            if (wasSiegeWin && game?.ValleyView != null)
            {
                game.ValleyView.FocusNode(clearedNodeId);
                game.ValleyView.TriggerPurificationBloom(clearedNodeId);
            }

            // Ensure Campaign evaluates Chapter Boss defeat synchronously before branching to Summary vs Blessing!
            game?.Campaign?.Tick(0f);

            // If this battle cleared the current Chapter, play Ch6 Ancient Tree Bloom Finale or show Rank Card IMMEDIATELY!
            bool chapterClearedNow = chapterSummaryQueued
                || (game?.Sim?.State != null && game.Sim.State.mode == GameMode.Campaign && game.Sim.State.chapterClearSummaryPending);
            if (chapterClearedNow && game?.Sim?.State != null)
            {
                chapterSummaryQueued = false;
                int chCleared = pendingSummaryChapter > 0
                    ? pendingSummaryChapter
                    : (game.Sim.State.lastClearedChapter > 0 ? game.Sim.State.lastClearedChapter : game.Sim.State.chapter);
                if (chCleared >= 6 && game.Sim.State.mode == GameMode.Campaign)
                    game.StartChapter6AncientTreeFinale();
                else
                    ShowChapterSummary(chCleared, game.Sim.State);
            }
            else if (eligibleForBlessing && game?.Sim != null)
            {
                // Offer 1-of-3 Roguelike Pollen Blessing card draft after conquering a Stronghold, defeating 1st Mini-Boss, or clearing Endless Boss Wave!
                var choices = game.Sim.DrawBlessingChoices(3);
                if (choices != null && choices.Count > 0)
                    ShowBlessingDraftModal(choices);
            }

            RebuildContextSheet();
            RefreshTopAndOverlays();
        }

        public void ShowBlessingDraftModal(List<BlessingId> choices)
        {
            if (!blessingModal || choices == null || choices.Count == 0) return;
            currentBlessingChoices.Clear();
            currentBlessingChoices.AddRange(choices);
            var ownedList = game?.Sim?.State?.activeBlessings;
            for (int i = 0; i < btnBlessingCards.Length; i++)
            {
                bool active = i < choices.Count;
                if (btnBlessingCards[i]) btnBlessingCards[i].gameObject.SetActive(active);
                if (!active) continue;
                var bid = choices[i];
                var def = BeeKingDefs.Blessings[bid];
                var synSet = BeeKingDefs.GetBlessingSynergy(bid);
                int synOwned = BeeKingDefs.CountSynergyOwned(ownedList, synSet);
                string synLine = "";
                if (synSet != BlessingSynergySet.None && BeeKingDefs.BlessingSynergies.TryGetValue(synSet, out var synDef))
                {
                    synLine = synOwned >= 1
                        ? $"\n\n<color=#5BFF99>[COMBO] {synDef.nameVi} ({synOwned + 1}/2 · KÍCH HOẠT!)</color>\n{synDef.bonusDescVi}"
                        : $"\n\n<color=#F2C96B>[BỘ] {synDef.nameVi} (0/2)</color> · {synDef.bonusDescVi}";
                }
                if (imgBlessingAccents[i]) imgBlessingAccents[i].color = def.accentColor;
                if (imgBlessingIcons != null && i < imgBlessingIcons.Length && imgBlessingIcons[i] && icons)
                    imgBlessingIcons[i].sprite = icons.GetBlessingIcon(bid);
                if (txtBlessingTags[i]) { txtBlessingTags[i].text = def.tagVi; txtBlessingTags[i].color = def.accentColor; }
                if (txtBlessingTitles[i]) txtBlessingTitles[i].text = def.nameVi;
                if (txtBlessingDescs[i]) txtBlessingDescs[i].text = def.descVi + synLine;
            }
            blessingModal.SetActive(true);
            var hintTmp = blessingModal.transform.Find("Card/BlessingHint")?.GetComponent<TextMeshProUGUI>();
            if (hintTmp && game?.Sim != null)
            {
                int curCnt = game.Sim.State.activeBlessings != null ? game.Sim.State.activeBlessings.Count : 0;
                int maxCnt = game.Sim.MaxBlessingsCurrentMap;
                hintTmp.text = BeeKingDefs.IsEndlessMode(game.Sim.State.mode)
                    ? $"SINH TỒN VÔ TẬN: Thẻ thứ {Mathf.Min(maxCnt, curCnt + 1)}/{maxCnt} · Nhận thẻ mới ở Turn 1 & mỗi mốc 5 Wave!"
                    : $"Thẻ thứ {Mathf.Min(maxCnt, curCnt + 1)}/{maxCnt} tối đa của bản đồ này · Hiệu lực suốt chương hiện tại!";
            }
            blessingModal.transform.SetAsLastSibling();
            PlayConfirm();
        }

        void OnBlessingCardPicked(int idx)
        {
            if (idx < 0 || idx >= currentBlessingChoices.Count || game?.Sim == null) return;
            var picked = currentBlessingChoices[idx];
            string err = game.Sim.SelectBlessing(picked);
            if (err != null) { PlayInvalid(); ShowToast(err); return; }
            PlayConfirm();
            if (blessingModal) blessingModal.SetActive(false);
            currentBlessingChoices.Clear();
            RebuildContextSheet();
            RefreshTopAndOverlays();
        }

        public void OpenBlessingOverviewModal()
        {
            if (!blessingOverviewModal || !blessingOverviewListRoot || game?.Sim == null) return;
            var st = game.Sim.State;
            for (int i = blessingOverviewListRoot.childCount - 1; i >= 0; i--)
                BeeKingDefs.SafeDestroy(blessingOverviewListRoot.GetChild(i).gameObject);
            blessingGalleryCardBgs.Clear();

            int blessCnt = st.activeBlessings != null ? st.activeBlessings.Count : 0;
            int blessMax = game.Sim.MaxBlessingsCurrentMap;
            int synActive = BeeKingDefs.CountActiveSynergies(st.activeBlessings);
            if (txtBlessingOverviewSummary)
                txtBlessingOverviewSummary.text = synActive > 0 ? $"{blessCnt}/{blessMax} Thẻ · {synActive} Combo" : $"{blessCnt}/{blessMax} Thẻ";

            void ShowCardDetail(BlessingId bid, int selIdx)
            {
                if (!BeeKingDefs.Blessings.TryGetValue(bid, out var def)) return;
                var synSet = BeeKingDefs.GetBlessingSynergy(bid);
                string synTxt = "";
                if (synSet != BlessingSynergySet.None && BeeKingDefs.BlessingSynergies.TryGetValue(synSet, out var synDef))
                {
                    int cnt = BeeKingDefs.CountSynergyOwned(st.activeBlessings, synSet);
                    synTxt = cnt >= 2 ? $" | [COMBO] {synDef.nameVi.ToUpper()} ({cnt}/2)" : $" | {synDef.nameVi} ({cnt}/2)";
                }
                if (blessingDetailPanel) blessingDetailPanel.SetActive(true);
                if (imgBlessingDetailIcon) { imgBlessingDetailIcon.gameObject.SetActive(true); imgBlessingDetailIcon.sprite = icons ? icons.GetBlessingIcon(bid) : null; }
                if (txtBlessingDetailTitle) txtBlessingDetailTitle.text = $"{def.nameVi}  ·  [{def.tagVi}]{synTxt}";
                if (txtBlessingDetailDesc) txtBlessingDetailDesc.text = def.descVi;
                for (int j = 0; j < blessingGalleryCardBgs.Count; j++)
                    if (blessingGalleryCardBgs[j])
                        blessingGalleryCardBgs[j].color = j == selIdx ? new Color(0.32f, 0.24f, 0.11f, 1f) : BeeKingTheme.CardSurface;
            }

            if (blessCnt == 0)
            {
                var emptyCard = new GameObject("EmptyBlessingCard", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.VerticalLayoutGroup));
                emptyCard.transform.SetParent(blessingOverviewListRoot, false);
                var bg = emptyCard.GetComponent<UnityEngine.UI.Image>();
                bg.sprite = icons.frameAmberCard; bg.type = UnityEngine.UI.Image.Type.Sliced; bg.color = BeeKingTheme.CardSurface;
                var vl = emptyCard.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                vl.padding = new RectOffset(14, 14, 24, 18); vl.spacing = 12f; vl.childAlignment = TextAnchor.MiddleCenter;
                vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;
                var icGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                icGo.transform.SetParent(emptyCard.transform, false);
                var ile = icGo.GetComponent<UnityEngine.UI.LayoutElement>(); ile.minHeight = 120f; ile.preferredHeight = 120f;
                var icImg = icGo.GetComponent<UnityEngine.UI.Image>();
                icImg.sprite = icons.iconPollen; icImg.preserveAspect = true; icImg.color = new Color(1f, 1f, 1f, 0.35f);
                var lbl = CreateLabel(emptyCard.transform, "Chưa chọn thẻ nào", 16, FontStyles.Bold, BeeKingTheme.TextSecondary, TextAlignmentOptions.Center);
                lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 32f;

                if (blessingDetailPanel) blessingDetailPanel.SetActive(true);
                if (imgBlessingDetailIcon) imgBlessingDetailIcon.gameObject.SetActive(false);
                if (txtBlessingDetailTitle) txtBlessingDetailTitle.text = "Chưa sở hữu Thẻ Phước Lành";
                if (txtBlessingDetailDesc) txtBlessingDetailDesc.text = "Phá Ổ Địch, hạ Boss Phụ đầu tiên hoặc thủ các mốc Wave Sinh Tồn để nhận Thẻ Phước Lành!";
            }
            else
            {
                for (int ci = 0; ci < st.activeBlessings.Count; ci++)
                {
                    var bid = st.activeBlessings[ci];
                    if (!BeeKingDefs.Blessings.TryGetValue(bid, out var bdef)) continue;
                    int cardIdx = blessingGalleryCardBgs.Count;
                    var card = new GameObject("PickedBlessing_" + bid, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.VerticalLayoutGroup));
                    card.transform.SetParent(blessingOverviewListRoot, false);
                    var bg = card.GetComponent<UnityEngine.UI.Image>();
                    bg.sprite = icons.frameAmberCard; bg.type = UnityEngine.UI.Image.Type.Sliced; bg.color = BeeKingTheme.CardSurface;
                    blessingGalleryCardBgs.Add(bg);

                    var btn = card.GetComponent<UnityEngine.UI.Button>();
                    BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.10f, 1.10f, 1.10f, 1f), new Color(0.88f, 0.88f, 0.88f, 1f), BeeKingTheme.AccentDisabled);
                    BlessingId capturedId = bid;
                    btn.onClick.AddListener(() => { PlayTap(); ShowCardDetail(capturedId, cardIdx); });

                    var vl = card.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                    vl.padding = new RectOffset(14, 14, 12, 12); vl.spacing = 8f; vl.childAlignment = TextAnchor.UpperCenter;
                    vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

                    var bar = new GameObject("Accent", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                    bar.transform.SetParent(card.transform, false);
                    var ble = bar.GetComponent<UnityEngine.UI.LayoutElement>(); ble.minHeight = 6f; ble.preferredHeight = 6f; ble.flexibleHeight = 0f;
                    var barImg = bar.GetComponent<UnityEngine.UI.Image>();
                    barImg.color = bdef.accentColor; barImg.raycastTarget = false;

                    var icWrap = new GameObject("Artwork", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                    icWrap.transform.SetParent(card.transform, false);
                    var iwLe = icWrap.GetComponent<UnityEngine.UI.LayoutElement>(); iwLe.minHeight = 166f; iwLe.preferredHeight = 166f; iwLe.flexibleHeight = 1f;
                    var icImg = icWrap.GetComponent<UnityEngine.UI.Image>();
                    icImg.sprite = icons ? icons.GetBlessingIcon(bid) : null;
                    icImg.preserveAspect = true;
                    icImg.raycastTarget = false;

                    var nameLbl = CreateLabel(card.transform, bdef.nameVi, 16, FontStyles.Bold, BeeKingTheme.NectarGold, TextAlignmentOptions.Center);
                    nameLbl.enableAutoSizing = true; nameLbl.fontSizeMin = 12; nameLbl.fontSizeMax = 16;
                    nameLbl.raycastTarget = false;
                    nameLbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 28f;
                }
                // Show subtle prompt until player taps a card (or auto-show 1st card cleanly on tap)
                if (blessingDetailPanel) blessingDetailPanel.SetActive(true);
                if (imgBlessingDetailIcon) imgBlessingDetailIcon.gameObject.SetActive(false);
                if (txtBlessingDetailTitle) txtBlessingDetailTitle.text = "Chạm vào thẻ phía trên để xem thông tin";
                if (txtBlessingDetailDesc) txtBlessingDetailDesc.text = "Mỗi Thẻ Phước Lành đang tự động cường hóa toàn bộ đàn ong trong ván này.";
            }

            blessingOverviewModal.SetActive(true);
            blessingOverviewModal.transform.SetAsLastSibling();
            RefreshWorldOverlayMarkers();
            RefreshWorldHpBars();
        }
        Sprite LoadQueenPortrait(DialogueMood mood)
        {
            if (queenPortraitCache.TryGetValue(mood, out var cached) && cached) return cached;
            string resPath = mood == DialogueMood.Alert ? "Portraits/QueenPortrait_Alert"
                           : mood == DialogueMood.Victory ? "Portraits/QueenPortrait_Victory"
                           : "Portraits/QueenPortrait_Regal";
            var sp = Resources.Load<Sprite>(resPath);
            if (!sp)
            {
                var tex = Resources.Load<Texture2D>(resPath);
                if (tex) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (!sp && icons != null) sp = icons.iconQueen;
            queenPortraitCache[mood] = sp;
            return sp;
        }

        void EnsureEnhancedDialogueBar()
        {
            if (dialogueBarEnhanced || !dialogueModal) return;
            dialogueBarEnhanced = true;

            // Upgrade legacy text-only DialogueModal into sleek Phong Cách A bottom-docked Queen Portrait Bar!
            var mrt = dialogueModal.GetComponent<RectTransform>();
            if (mrt)
            {
                mrt.anchorMin = new Vector2(0.03f, 0.115f);
                mrt.anchorMax = new Vector2(0.680f, 0.315f);
                mrt.offsetMin = Vector2.zero;
                mrt.offsetMax = Vector2.zero;
            }
            if (imgDialoguePortrait != null && txtDialogueSubtitle != null && txtDialogueProgress != null) return;

            for (int i = dialogueModal.transform.childCount - 1; i >= 0; i--)
            {
                var ch = dialogueModal.transform.GetChild(i);
                ch.gameObject.SetActive(false);
                ch.SetParent(null, false);
                BeeKingDefs.SafeDestroy(ch.gameObject);
            }

            // Disable any legacy LayoutGroup on dialogueModal (never AddComponent a second LayoutGroup on the same GO during Play Mode!)
            var oldVl = dialogueModal.GetComponent<VerticalLayoutGroup>();
            if (oldVl) { oldVl.enabled = false; BeeKingDefs.SafeDestroy(oldVl); }
            var oldHl = dialogueModal.GetComponent<HorizontalLayoutGroup>();
            if (oldHl) { oldHl.enabled = false; BeeKingDefs.SafeDestroy(oldHl); }

            var bgImg = dialogueModal.GetComponent<UnityEngine.UI.Image>();
            if (bgImg) bgImg.color = new Color(0.095f, 0.068f, 0.044f, 0.98f);

            // Fresh inner HorizontalLayoutGroup container -> 100% immune to Play Mode deferred Destroy!
            var rowRoot = new GameObject("DialogueRowRoot", typeof(RectTransform));
            rowRoot.transform.SetParent(dialogueModal.transform, false);
            var rrRt = rowRoot.GetComponent<RectTransform>();
            rrRt.anchorMin = Vector2.zero; rrRt.anchorMax = Vector2.one;
            rrRt.offsetMin = Vector2.zero; rrRt.offsetMax = Vector2.zero;
            var hl = rowRoot.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(14, 18, 12, 12);
            hl.spacing = 16f;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;

            // Left Framed Square Medallion Portrait (3D Model Nữ Hoàng Mật Vàng — crisp flush 1:1!)
            var frameGo = new GameObject("QueenPortraitFrame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            frameGo.transform.SetParent(rowRoot.transform, false);
            var fLe = frameGo.AddComponent<LayoutElement>();
            fLe.minWidth = 176f; fLe.preferredWidth = 176f; fLe.minHeight = 176f; fLe.preferredHeight = 176f; fLe.flexibleWidth = 0f; fLe.flexibleHeight = 0f;
            imgDialoguePortraitFrame = frameGo.GetComponent<UnityEngine.UI.Image>();
            if (icons && icons.frameAmberCard) { imgDialoguePortraitFrame.sprite = icons.frameAmberCard; imgDialoguePortraitFrame.type = UnityEngine.UI.Image.Type.Sliced; }
            imgDialoguePortraitFrame.color = BeeKingTheme.QueenGoldGlow;

            var pMask = new GameObject("QueenPortraitImg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pMask.transform.SetParent(frameGo.transform, false);
            var pRt = pMask.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero; pRt.anchorMax = Vector2.one;
            pRt.offsetMin = new Vector2(5f, 5f); pRt.offsetMax = new Vector2(-5f, -5f);
            imgDialoguePortrait = pMask.GetComponent<UnityEngine.UI.Image>();
            imgDialoguePortrait.preserveAspect = true;
            imgDialoguePortrait.sprite = LoadQueenPortrait(DialogueMood.Regal);

            // Right Content Column
            var rightGo = new GameObject("DialogueContentCol", typeof(RectTransform));
            rightGo.transform.SetParent(rowRoot.transform, false);
            var rcLe = rightGo.AddComponent<LayoutElement>(); rcLe.flexibleWidth = 1f; rcLe.minHeight = 176f; rcLe.preferredHeight = 176f;
            var rvl = rightGo.AddComponent<VerticalLayoutGroup>();
            rvl.spacing = 6f; rvl.childControlWidth = true; rvl.childControlHeight = true; rvl.childForceExpandHeight = false;

            // Header Row: Speaker + Subtitle Badge + Beat Progress
            var hdrRow = new GameObject("DlgHeader", typeof(RectTransform));
            hdrRow.transform.SetParent(rightGo.transform, false);
            var hLe = hdrRow.AddComponent<LayoutElement>(); hLe.minHeight = 30f; hLe.preferredHeight = 30f; hLe.flexibleHeight = 0f;
            var hhl = hdrRow.AddComponent<HorizontalLayoutGroup>();
            hhl.spacing = 10f; hhl.childAlignment = TextAnchor.MiddleLeft;
            hhl.childControlWidth = true; hhl.childControlHeight = true; hhl.childForceExpandWidth = false;

            var spGo = new GameObject("Speaker", typeof(RectTransform), typeof(TextMeshProUGUI));
            spGo.transform.SetParent(hdrRow.transform, false);
            txtDialogueSpeaker = spGo.GetComponent<TextMeshProUGUI>();
            if (icons && icons.fontBold) txtDialogueSpeaker.font = icons.fontBold;
            txtDialogueSpeaker.fontSize = 21; txtDialogueSpeaker.color = BeeKingTheme.QueenGoldGlow;
            txtDialogueSpeaker.alignment = TextAlignmentOptions.Left;
            txtDialogueSpeaker.text = CampaignDirector.QueenSpeakerName;
            spGo.AddComponent<LayoutElement>().minWidth = 190f;

            var subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(hdrRow.transform, false);
            txtDialogueSubtitle = subGo.GetComponent<TextMeshProUGUI>();
            if (icons && icons.fontBold) txtDialogueSubtitle.font = icons.fontBold;
            txtDialogueSubtitle.fontSize = 15; txtDialogueSubtitle.color = BeeKingTheme.TextSecondary;
            txtDialogueSubtitle.alignment = TextAlignmentOptions.Left;
            subGo.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var prgGo = new GameObject("Progress", typeof(RectTransform), typeof(TextMeshProUGUI));
            prgGo.transform.SetParent(hdrRow.transform, false);
            txtDialogueProgress = prgGo.GetComponent<TextMeshProUGUI>();
            if (icons && icons.fontBold) txtDialogueProgress.font = icons.fontBold;
            txtDialogueProgress.fontSize = 15; txtDialogueProgress.color = BeeKingTheme.PollenSaffron;
            txtDialogueProgress.alignment = TextAlignmentOptions.Right;
            prgGo.AddComponent<LayoutElement>().minWidth = 56f;

            var div = new GameObject("DlgDivider", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            div.transform.SetParent(rightGo.transform, false);
            var dLe = div.AddComponent<LayoutElement>(); dLe.minHeight = 2f; dLe.preferredHeight = 2f; dLe.flexibleHeight = 0f;
            div.GetComponent<UnityEngine.UI.Image>().color = BeeKingTheme.WoodDivider;

            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI));
            bodyGo.transform.SetParent(rightGo.transform, false);
            txtDialogueBody = bodyGo.GetComponent<TextMeshProUGUI>();
            if (icons && icons.fontRegular) txtDialogueBody.font = icons.fontRegular;
            txtDialogueBody.fontSize = 18; txtDialogueBody.color = BeeKingTheme.TextPrimary;
            txtDialogueBody.alignment = TextAlignmentOptions.TopLeft;
            txtDialogueBody.textWrappingMode = TextWrappingModes.Normal;
            txtDialogueBody.lineSpacing = 4f;
            bodyGo.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // Footer Action Row
            var row = new GameObject("DlgBtns", typeof(RectTransform));
            row.transform.SetParent(rightGo.transform, false);
            var rLe = row.AddComponent<LayoutElement>(); rLe.minHeight = 40f; rLe.preferredHeight = 40f; rLe.flexibleHeight = 0f;
            var bhl = row.AddComponent<HorizontalLayoutGroup>();
            bhl.spacing = 10f; bhl.childAlignment = TextAnchor.MiddleRight;
            bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = false;

            var hintGo = new GameObject("DlgHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintGo.transform.SetParent(row.transform, false);
            var hintTmp = hintGo.GetComponent<TextMeshProUGUI>();
            if (icons && icons.fontRegular) hintTmp.font = icons.fontRegular;
            hintTmp.fontSize = 13; hintTmp.color = BeeKingTheme.TextMuted;
            hintTmp.alignment = TextAlignmentOptions.Left;
            hintTmp.text = "Bấm Tiếp để nghe lời chỉ dẫn của Nữ Hoàng";
            hintGo.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UnityEngine.UI.Button MakeDlgBtn(string name, string label, Color bg, Color txtCol, float minW)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                go.transform.SetParent(row.transform, false);
                var img = go.GetComponent<UnityEngine.UI.Image>();
                if (icons && icons.frameGoldButton) { img.sprite = icons.frameGoldButton; img.type = UnityEngine.UI.Image.Type.Sliced; }
                img.color = bg;
                var le = go.AddComponent<LayoutElement>(); le.minWidth = minW; le.preferredWidth = minW; le.minHeight = 38f;
                var tg = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                tg.transform.SetParent(go.transform, false);
                var trt = tg.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                var tmp = tg.GetComponent<TextMeshProUGUI>();
                if (icons && icons.fontBold) tmp.font = icons.fontBold;
                tmp.fontSize = 16; tmp.color = txtCol; tmp.alignment = TextAlignmentOptions.Center; tmp.text = label;
                return go.GetComponent<UnityEngine.UI.Button>();
            }

            btnDialogueSkip = MakeDlgBtn("BtnSkip", "Bỏ Qua", BeeKingTheme.ElevatedSlot, BeeKingTheme.TextPrimary, 110f);
            btnDialogueNext = MakeDlgBtn("BtnNext", "Tiếp Tục >", BeeKingTheme.AccentAmber, BeeKingTheme.PanelChitin, 162f);
        }

        public void ShowDialogue(DialogueLine line)
        {
            if (line == null) return;
            EnqueueDialogueSequence(new List<DialogueLine> { line });
        }

        public void EnqueueDialogueSequence(List<DialogueLine> lines)
        {
            if (!dialogueModal || lines == null || lines.Count == 0) return;
            EnsureEnhancedDialogueBar();

            bool wasEmpty = activeDialogueLine == null && dialogueQueue.Count == 0;
            if (wasEmpty)
            {
                dialogueSeqTotal = lines.Count;
                dialogueSeqIndex = 0;
            }
            else
            {
                dialogueSeqTotal += lines.Count;
            }
            foreach (var l in lines)
                if (l != null && !string.IsNullOrEmpty(l.text)) dialogueQueue.Enqueue(l);

            if (wasEmpty)
            {
                bool firstAlert = lines[0].mood == DialogueMood.Alert;
                game?.Audio?.PlayCue(firstAlert ? "UI_DialogueAlert" : "UI_DialogueOpen");
                ShowNextDialogueBeat(false);
            }
            else
            {
                RefreshDialogueButtonsAndCounter();
            }
        }

        void OnDialogueNextClicked()
        {
            if (activeDialogueLine != null && dialogueTyping)
            {
                dialogueTyping = false;
                if (txtDialogueBody) txtDialogueBody.text = activeDialogueLine.text;
                game?.Audio?.PlayCue("UI_DialogueStep");
                return;
            }
            ShowNextDialogueBeat(true);
        }

        void ShowNextDialogueBeat(bool playStepCue)
        {
            if (dialogueQueue.Count == 0)
            {
                activeDialogueLine = null;
                dialogueTyping = false;
                dialogueSeqTotal = 0;
                dialogueSeqIndex = 0;
                if (dialogueModal) dialogueModal.SetActive(false);
                if (playStepCue) PlayConfirm();
                return;
            }

            activeDialogueLine = dialogueQueue.Dequeue();
            dialogueSeqIndex++;
            if (playStepCue)
                game?.Audio?.PlayCue(activeDialogueLine.mood == DialogueMood.Alert ? "UI_DialogueAlert" : "UI_DialogueStep");

            if (txtDialogueSpeaker)
                txtDialogueSpeaker.text = string.IsNullOrEmpty(activeDialogueLine.speaker) ? CampaignDirector.QueenSpeakerName : activeDialogueLine.speaker;
            if (txtDialogueSubtitle)
            {
                txtDialogueSubtitle.text = string.IsNullOrEmpty(activeDialogueLine.subtitle) ? "" : $"· {activeDialogueLine.subtitle}";
                txtDialogueSubtitle.color = activeDialogueLine.mood == DialogueMood.Alert ? BeeKingTheme.AlertAmberCrimson
                    : activeDialogueLine.mood == DialogueMood.Victory ? BeeKingTheme.VictoryHoneySun
                    : BeeKingTheme.TextSecondary;
            }
            if (imgDialoguePortrait) imgDialoguePortrait.sprite = LoadQueenPortrait(activeDialogueLine.mood);
            if (imgDialoguePortraitFrame)
            {
                imgDialoguePortraitFrame.color = activeDialogueLine.mood == DialogueMood.Alert ? BeeKingTheme.AlertAmberCrimson
                    : activeDialogueLine.mood == DialogueMood.Victory ? BeeKingTheme.VictoryHoneySun
                    : BeeKingTheme.QueenGoldGlow;
            }

            dialogueModal.SetActive(true);
            if (worldOverlayLayer) worldOverlayLayer.SetAsFirstSibling();
            dialogueModal.transform.SetAsLastSibling();
            if (Application.isPlaying)
            {
                dialogueTyping = true;
                dialogueTypeChars = 0f;
                if (txtDialogueBody) txtDialogueBody.text = "";
            }
            else
            {
                dialogueTyping = false;
                if (txtDialogueBody) txtDialogueBody.text = activeDialogueLine.text;
            }
            RefreshDialogueButtonsAndCounter();
        }

        void RefreshDialogueButtonsAndCounter()
        {
            if (txtDialogueProgress)
                txtDialogueProgress.text = dialogueSeqTotal > 1 ? $"{Mathf.Clamp(dialogueSeqIndex, 1, dialogueSeqTotal)} / {dialogueSeqTotal}" : "";
            if (btnDialogueNext)
            {
                var lbl = btnDialogueNext.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.text = dialogueQueue.Count > 0 ? "Tiếp Tục >" : "Rõ, Nữ Hoàng!";
            }
            if (btnDialogueSkip)
                btnDialogueSkip.gameObject.SetActive(dialogueQueue.Count > 0);
        }

        public void ClearDialogueSilent()
        {
            dialogueQueue.Clear();
            activeDialogueLine = null;
            dialogueTyping = false;
            dialogueSeqTotal = 0;
            dialogueSeqIndex = 0;
            if (dialogueModal) dialogueModal.SetActive(false);
        }

        public void SkipDialogueSequence()
        {
            PlayBack();
            ClearDialogueSilent();
        }

        void Update()
        {
            if (dialogueTyping && activeDialogueLine != null && dialogueModal && dialogueModal.activeSelf)
            {
                dialogueTypeChars += Time.unscaledDeltaTime * 54f;
                int count = Mathf.FloorToInt(dialogueTypeChars);
                if (count >= activeDialogueLine.text.Length)
                {
                    dialogueTyping = false;
                    if (txtDialogueBody) txtDialogueBody.text = activeDialogueLine.text;
                }
                else if (txtDialogueBody)
                {
                    txtDialogueBody.text = activeDialogueLine.text.Substring(0, count);
                }
            }

            // Smooth neon-emerald pulsing animation on all active onboarding GuideGlow frames!
            if (activeGuideGlowImages.Count > 0)
            {
                float alpha = 0.58f + 0.42f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f));
                Color glowCol = new Color(0.16f, 1.0f, 0.45f, alpha);
                for (int i = activeGuideGlowImages.Count - 1; i >= 0; i--)
                {
                    var img = activeGuideGlowImages[i];
                    if (!img) { activeGuideGlowImages.RemoveAt(i); continue; }
                    if (img.gameObject.activeInHierarchy) img.color = glowCol;
                }
            }
        }

        public void SetFinaleOverlayVisible(bool visible)
        {
            if (finaleBannerObj)
            {
                finaleBannerObj.SetActive(visible);
                if (visible) finaleBannerObj.transform.SetAsLastSibling();
            }
            bool showGameplayHud = !visible && !(titleModal && titleModal.activeSelf);
            if (topBar) topBar.gameObject.SetActive(showGameplayHud);
            if (leftQuestPanel) leftQuestPanel.gameObject.SetActive(showGameplayHud);
            if (btnQuickScout && btnQuickScout.transform.parent && btnQuickScout.transform.parent != safeRoot)
                btnQuickScout.transform.parent.gameObject.SetActive(showGameplayHud);
            if (btnQuickAutoForage) btnQuickAutoForage.gameObject.SetActive(false);
            if (rightDrawer) rightDrawer.gameObject.SetActive(showGameplayHud);
            if (bottomNavBar) bottomNavBar.gameObject.SetActive(showGameplayHud);
            if (dualBattlePipObj && visible) dualBattlePipObj.SetActive(false);
            if (visible && dialogueModal) dialogueModal.SetActive(false);
            RefreshWorldOverlayMarkers();
            RefreshWorldHpBars();
        }

        public void QueueOrShowChapterSummary(int clearedChapter, KingdomSaveData st)
        {
            pendingSummaryChapter = clearedChapter;
            if (battleResultModal && battleResultModal.activeSelf)
            {
                chapterSummaryQueued = true;
                return;
            }
            if (clearedChapter >= 6 && st != null && st.mode == GameMode.Campaign && game != null)
            {
                game.StartChapter6AncientTreeFinale();
                return;
            }
            ShowChapterSummary(clearedChapter, st);
        }

        void PopulateRankCardBuildIcons(KingdomSaveData st)
        {
            var list = st?.activeBlessings;
            int cnt = list != null ? list.Count : 0;
            if (victoryBlessingIcons != null)
            {
                for (int i = 0; i < victoryBlessingIcons.Length; i++)
                {
                    if (!victoryBlessingIcons[i]) continue;
                    bool active = i < cnt;
                    victoryBlessingIcons[i].gameObject.SetActive(active);
                    if (active && icons)
                        victoryBlessingIcons[i].sprite = icons.GetBlessingIcon(list[i]);
                }
            }
            if (txtVictoryBuildEmpty)
            {
                txtVictoryBuildEmpty.gameObject.SetActive(cnt == 0 || cnt > 6);
                if (cnt > 6) txtVictoryBuildEmpty.text = $"+{cnt - 6} thẻ nữa!";
                else if (cnt == 0) txtVictoryBuildEmpty.text = "Chưa trang bị thẻ Phước Lành";
            }
        }

        public void ShowChapterSummary(int clearedChapter, KingdomSaveData st)
        {
            if (!victoryModal || st == null) return;
            isShowingEndlessGameOver = false;
            pendingSummaryChapter = clearedChapter;
            var chDef = BeeKingDefs.GetChapterDef(clearedChapter);
            string bossName = BeeKingDefs.Enemies.TryGetValue(chDef.finalBossType, out var be) ? be.nameVi : "Trùm Chương";
            string nextPreview = clearedChapter < 6
                ? $"\n• ĐÃ MỞ KHÓA: {BeeKingDefs.GetChapterDef(clearedChapter + 1).titleVi} ({BeeKingDefs.GetChapterDef(clearedChapter + 1).specialMechanicNameVi})"
                : "\n• CÂY CỔ THỤ ĐÃ BỪNG NỞ MÙA HOA MỚI — CHỤP THẺ XẾP HẠNG ĐỂ KHOE CHIẾN TÍCH!";

            int pop = st.colonies.Sum(c => c.TotalPopulation);
            int hiveHpSum = st.colonies.Where(c => c.isOwned).Sum(c => c.hiveHp);
            int blessCnt = st.activeBlessings != null ? st.activeBlessings.Count : 0;
            int score = Mathf.Max(800,
                clearedChapter * 500
                + st.telemetry.battlesWon * 180
                + st.telemetry.strongholdsConquered * 260
                + pop * 18
                + st.unlockedMutations.Count * 150
                + blessCnt * 140
                + hiveHpSum * 4
                - Mathf.Min(900, Mathf.FloorToInt(st.playTimeSeconds * 0.45f)));

            BeeKingDefs.ComputePerformanceRank(false, clearedChapter, score, out string grade, out Color gradeColor, out string verdictVi);
            if (imgVictoryRankBadge) imgVictoryRankBadge.color = gradeColor;
            if (txtVictoryRankGrade) { txtVictoryRankGrade.text = grade; txtVictoryRankGrade.color = gradeColor; }
            if (txtVictoryHeader) txtVictoryHeader.text = clearedChapter < 6 ? $"CHIẾN THẮNG CHƯƠNG {clearedChapter}!" : "ĐẠI THẮNG VƯƠNG QUỐC MÙA HOA!";
            if (txtVictoryScore) txtVictoryScore.text = $"ĐIỂM: {score:N0} · HẠNG {grade} · THẺ THÀNH TÍCH CHIẾN DỊCH";
            if (txtVictoryVerdict) txtVictoryVerdict.text = verdictVi;

            int mins = Mathf.FloorToInt(st.playTimeSeconds / 60f);
            int secs = Mathf.FloorToInt(st.playTimeSeconds % 60f);
            txtVictoryStats.text =
                $"<b>{chDef.titleVi.ToUpper()}</b> — {chDef.epilogueVi}\n\n" +
                $"• Trùm cuối đã hạ: {bossName} · Thời gian: {mins:00}:{secs:00}\n" +
                $"• Trận thắng: {st.telemetry.battlesWon} · Ổ độc đã thanh tẩy: {st.telemetry.strongholdsConquered} · Tổng quân: {pop}\n" +
                $"• Đột biến: {st.unlockedMutations.Count}/9 · Thẻ Phước Lành: {blessCnt} · Dấu Thích Nghi: {st.adaptationMarks}" +
                nextPreview;

            PopulateRankCardBuildIcons(st);

            if (btnVictoryEndless)
            {
                btnVictoryEndless.gameObject.SetActive(true);
                var lbl = btnVictoryEndless.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.text = clearedChapter < 6 ? $"MỞ KHÓA & SANG CHƯƠNG {clearedChapter + 1}" : "TIẾP TỤC CHƠI TỰ DO";
            }
            if (btnVictoryTitle)
            {
                btnVictoryTitle.gameObject.SetActive(true);
                var tLbl = btnVictoryTitle.GetComponentInChildren<TextMeshProUGUI>();
                if (tLbl) tLbl.text = "VỀ MENU CHÍNH";
            }
            victoryModal.SetActive(true);
            victoryModal.transform.SetAsLastSibling();
        }

        public void ShowEndlessGameOverSummary(KingdomSaveData st)
        {
            if (!victoryModal || st == null) return;
            isShowingEndlessGameOver = true;
            pendingSummaryChapter = 0;

            int wavesCleared = Mathf.Max(0, st.endlessWave - (st.endlessWaveActive ? 1 : 0));
            int blessCnt = st.activeBlessings != null ? st.activeBlessings.Count : 0;
            int ownedCols = st.colonies != null ? st.colonies.Count(c => c.isOwned) : 1;
            int score = Mathf.Max(200,
                wavesCleared * 340
                + st.endlessBossesDefeated * 680
                + st.endlessEnemiesDefeated * 18
                + blessCnt * 220
                + ownedCols * 250);

            BeeKingDefs.ComputePerformanceRank(true, wavesCleared, score, out string grade, out Color gradeColor, out string verdictVi);
            bool isNewBest = game != null && game.RecordEndlessBest(wavesCleared, score, grade);

            if (imgVictoryRankBadge) imgVictoryRankBadge.color = gradeColor;
            if (txtVictoryRankGrade) { txtVictoryRankGrade.text = grade; txtVictoryRankGrade.color = gradeColor; }
            if (txtVictoryHeader) txtVictoryHeader.text = st.isDailyRun ? $"THỬ THÁCH NGÀY {st.dailyDateKey}" : "TỔNG KẾT SINH TỒN VÔ TẬN";
            if (txtVictoryScore) txtVictoryScore.text = st.isDailyRun
                ? $"SEED #{st.dailySeed} · ĐIỂM: {score:N0} · WAVE {wavesCleared}{(isNewBest ? " · KỶ LỤC!" : "")}"
                : $"ĐIỂM: {score:N0} · VƯỢT WAVE {wavesCleared}{(isNewBest ? " · KỶ LỤC MỚI!" : "")}";
            if (txtVictoryVerdict) txtVictoryVerdict.text = verdictVi;

            int mins = Mathf.FloorToInt(st.playTimeSeconds / 60f);
            int secs = Mathf.FloorToInt(st.playTimeSeconds % 60f);
            string bestLine = game?.Settings != null && game.Settings.bestEndlessWave > 0
                ? $"Wave {game.Settings.bestEndlessWave} · Hạng {game.Settings.bestEndlessRank} ({game.Settings.bestEndlessScore:N0}đ)"
                : $"Wave {wavesCleared} · Hạng {grade}";
            txtVictoryStats.text =
                $"<b>THẺ THÀNH TÍCH SINH TỒN VÔ TẬN · VƯƠNG QUỐC MÙA HOA</b>\n\n" +
                $"• Số Wave đã thủ thành công: {wavesCleared} (Dừng chân ở Wave {Mathf.Max(1, st.endlessWave)})\n" +
                $"• Boss đã hạ: {st.endlessBossesDefeated} · Quái đã tiêu diệt: {st.endlessEnemiesDefeated} · Thời gian: {mins:00}:{secs:00}\n" +
                $"• Số Tổ đã lập: {ownedCols}/3 · Thẻ Phước Lành: {blessCnt}/9 · Đột biến: {st.unlockedMutations.Count}/9\n" +
                $"• Kỷ lục cá nhân cao nhất: {bestLine}\n\n" +
                $"Mẹo: Hãy tách đàn lập Tổ Con sớm để chia lửa & bấm [CHI VIỆN LIÊN TỔ] khi Boss xuất hiện!";

            PopulateRankCardBuildIcons(st);

            if (btnVictoryEndless)
            {
                var lbl = btnVictoryEndless.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.text = "CHƠI LẠI SINH TỒN";
            }
            victoryModal.SetActive(true);
            victoryModal.transform.SetAsLastSibling();
        }

        public void ShowVictory(KingdomSaveData st) => ShowChapterSummary(st != null ? st.chapter : 6, st);

        public void OpenMutationModal()
        {
            if (!mutationModal) return;
            mutationModal.SetActive(true);
            RebuildMutationList();
            RefreshTurntable();
        }

        public void OpenSettingsModal()
        {
            if (!settingsModal || game == null) return;
            resetConfirmArmed = false;
            if (btnResetProgress)
            {
                var lbl = btnResetProgress.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.text = "Xóa Tiến Độ C1";
            }
            var s = game.Settings;
            if (sliderMusic) sliderMusic.SetValueWithoutNotify(s.musicVolume);
            if (sliderSfx) sliderSfx.SetValueWithoutNotify(s.sfxVolume);
            if (toggleMute) toggleMute.SetIsOnWithoutNotify(s.muted);
            if (toggleVibration) toggleVibration.SetIsOnWithoutNotify(s.vibrationEnabled);
            if (toggleReducedMotion) toggleReducedMotion.SetIsOnWithoutNotify(s.reducedMotion);
            if (toggleHighContrast) toggleHighContrast.SetIsOnWithoutNotify(s.highContrastTrails);
            if (toggleShake) toggleShake.SetIsOnWithoutNotify(s.cameraShake);
            RefreshMobileSettingsButtons();
            settingsModal.SetActive(true);
        }

        void SetMobileGraphicsTier(int tier)
        {
            if (game?.Settings == null) return;
            game.Settings.graphicsTier = Mathf.Clamp(tier, 0, 2);
            game.SaveAndApplySettings();
            RefreshMobileSettingsButtons();
            string label = tier == 0 ? "Thấp (Mượt cho máy yếu)" : (tier == 1 ? "Trung Bình (Cân bằng)" : "Cao (Sắc nét)");
            ShowToast($"Đồ họa di động: {label}!");
        }

        void SetMobileTargetFps(int fps)
        {
            if (game?.Settings == null) return;
            game.Settings.targetFps = fps <= 35 ? 30 : 60;
            game.SaveAndApplySettings();
            RefreshMobileSettingsButtons();
            ShowToast(fps <= 35 ? "Chế độ 30 FPS · Tiết kiệm pin!" : "Chế độ 60 FPS · Siêu mượt!");
        }

        void RefreshMobileSettingsButtons()
        {
            if (game?.Settings == null) return;
            int t = Mathf.Clamp(game.Settings.graphicsTier, 0, 2);
            bool is30 = game.Settings.targetFps <= 35;
            void StyleSeg(UnityEngine.UI.Button b, bool active)
            {
                if (!b) return;
                var img = b.GetComponent<UnityEngine.UI.Image>();
                if (img) img.color = active ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot;
                var lbl = b.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.color = active ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            }
            StyleSeg(btnGfxLow, t == 0);
            StyleSeg(btnGfxMed, t == 1);
            StyleSeg(btnGfxHigh, t == 2);
            StyleSeg(btnFps30, is30);
            StyleSeg(btnFps60, !is30);
        }

        void OnColonyTabClicked(int idx)
        {
            var owned = game.Sim.State.colonies.Where(c => c.isOwned).ToList();
            if (idx < owned.Count) { PlayTap(); CancelRelocateMode(); game.SelectColony(owned[idx].colonyId); RebuildContextSheet(); }
        }

        void OnUnlockSelectedMutation()
        {
            string err = game.Sim.UnlockMutation(selectedMutation);
            if (err != null) { PlayInvalid(); ShowToast(err); }
            else PlayConfirm();
            RebuildMutationList(); RefreshTurntable();
        }

        public void ShowNewSpeciesQuartersGuide(BeeRole newRole)
        {
            var col = game?.ActiveColony ?? game?.Sim?.MotherColony;
            if (col == null || !BeeKingDefs.Roles.TryGetValue(newRole, out var rInfo)) return;
            if (col.GetRoleHousingCap(newRole) > 0) return;

            // Find an empty cell to highlight for building Quarters
            int emptyCell = -1, emptyTier = 1;
            for (int t = 1; t <= col.unlockedTiers && emptyCell < 0; t++)
            {
                var arr = col.GetCellsForTier(t);
                int max = col.GetCellCountForTier(t);
                for (int i = 0; i < max; i++)
                    if (arr[i] != null && arr[i].room == RoomType.Empty) { emptyCell = i; emptyTier = t; break; }
            }
            if (mutationModal) mutationModal.SetActive(false);
            game.SetViewMode(ViewMode.Hive);
            if (emptyCell >= 0) game.HiveView.SelectTierAndCell(emptyTier, emptyCell);
            EnqueueDialogueSequence(new List<DialogueLine>
            {
                new DialogueLine
                {
                    speaker = CampaignDirector.QueenSpeakerName,
                    subtitle = $"Thức Tỉnh Loài Mới · {rInfo.nameVi}",
                    text = $"Tuyệt vời! Gen đột biến đã được thuần hóa — đàn ta vừa mở khóa [{rInfo.nameVi}]!",
                    mood = DialogueMood.Victory,
                    inHive = true
                },
                new DialogueLine
                {
                    speaker = CampaignDirector.QueenSpeakerName,
                    subtitle = "Hướng Dẫn Xây Ô Ở",
                    text = $"Trước khi tuyển [{rInfo.nameVi}], hãy xây [Ô Ở Đàn Ong] (2 Sáp) vào ô đã chọn sẵn rồi phân loài cho chúng nhé!",
                    mood = DialogueMood.Regal,
                    inHive = true
                }
            });
            RebuildContextSheet();
            RefreshTopAndOverlays();
        }

        static bool IsMilitaryMutation(MutationId id) =>
            id == MutationId.WaxArmor || id == MutationId.WindWings || id == MutationId.LargePollenBasket ||
            id == MutationId.VibrationWings || id == MutationId.PollenShield;

        void SetMutationCategoryTab(bool showDevelopment)
        {
            mutTabDevelopment = showDevelopment;
            if (IsMilitaryMutation(selectedMutation) == showDevelopment)
            {
                foreach (var kv in BeeKingDefs.Mutations)
                {
                    if (IsMilitaryMutation(kv.Key) != showDevelopment)
                    {
                        selectedMutation = kv.Key;
                        if (kv.Value.unlocksRole != BeeRole.Worker) turntableRole = kv.Value.unlocksRole;
                        break;
                    }
                }
            }
            RebuildMutationList();
            RefreshTurntable();
        }

        void RebuildMutationList()
        {
            if (!mutationListRoot || game?.Sim == null) return;
            for (int i = mutationListRoot.childCount - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(mutationListRoot.GetChild(i).gameObject);
            if (txtMutMarksBadge) txtMutMarksBadge.text = $"Dấu: {game.Sim.State.adaptationMarks}";

            if (btnMutTabMilitary)
            {
                var img = btnMutTabMilitary.GetComponent<UnityEngine.UI.Image>();
                if (img) img.color = !mutTabDevelopment ? BeeKingTheme.AccentAmber : BeeKingTheme.CardSurface;
                var lbl = btnMutTabMilitary.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.color = !mutTabDevelopment ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            }
            if (btnMutTabDevelopment)
            {
                var img = btnMutTabDevelopment.GetComponent<UnityEngine.UI.Image>();
                if (img) img.color = mutTabDevelopment ? BeeKingTheme.AccentAmber : BeeKingTheme.CardSurface;
                var lbl = btnMutTabDevelopment.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl) lbl.color = mutTabDevelopment ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            }

            bool hasInstitute = game.Sim.State.colonies.Any(c => c.isOwned && c.CountReadyRooms(RoomType.MutationInstitute) > 0);
            bool isCampMut = game.Sim.State.mode == GameMode.Campaign;
            foreach (var kv in BeeKingDefs.Mutations)
            {
                var def = kv.Value;
                if (IsMilitaryMutation(def.id) == mutTabDevelopment) continue;
                bool unlocked = game.Sim.State.unlockedMutations.Contains(def.id);
                bool selected = selectedMutation == def.id;
                bool spawnsSpecies = def.unlocksRole != BeeRole.Worker;
                bool chLocked = isCampMut && game.Sim.State.chapter < def.minChapter;
                Sprite ic = icons.GetMutationIcon(def.id);
                string badge = unlocked ? "ĐÃ MỞ" : chLocked ? $"Mở C{def.minChapter}" : $"{def.markCost} Dấu";
                string sub = def.benefitVi;
                Color bg = selected ? BeeKingTheme.AccentAmber : unlocked ? new Color(0.16f, 0.32f, 0.22f, 1f) : ((chLocked || (spawnsSpecies && !hasInstitute)) ? new Color(0.18f, 0.12f, 0.10f, 1f) : BeeKingTheme.CardSurface);
                CreateRichActionCard(mutationListRoot, $"{def.nameVi} (Bậc {def.tier})", sub, badge, ic, bg, () =>
                {
                    PlayTap();
                    selectedMutation = def.id;
                    if (def.unlocksRole != BeeRole.Worker) turntableRole = def.unlocksRole;
                    RebuildMutationList();
                    RefreshTurntable();
                });
            }
        }

        void RefreshTurntable()
        {
            if (game?.Sim == null || !BeeKingDefs.Mutations.TryGetValue(selectedMutation, out var def)) return;
            if (txtMutMarksBadge) txtMutMarksBadge.text = $"Dấu: {game.Sim.State.adaptationMarks}";
            bool unlocked = game.Sim.State.unlockedMutations.Contains(def.id);
            bool spawnsSpecies = def.unlocksRole != BeeRole.Worker;
            bool hasInstitute = game.Sim.State.colonies.Any(c => c.isOwned && c.CountReadyRooms(RoomType.MutationInstitute) > 0);
            bool chLocked = game.Sim.State.mode == GameMode.Campaign && game.Sim.State.chapter < def.minChapter;
            if (txtMutCompareTitle) txtMutCompareTitle.text = $"{def.nameVi}  ·  Bậc {def.tier} ({(spawnsSpecies ? "Sinh loài mới · Cần Viện Chuyển Dạng" : "Nâng 3 loài cơ bản")})";
            if (txtMutCompareBenefit) txtMutCompareBenefit.text = $"• Lợi ích: {def.benefitVi}";
            if (txtMutCompareTradeoff) txtMutCompareTradeoff.text = $"• Đánh đổi: {def.tradeoffVi}";
            if (btnMutUnlock)
            {
                btnMutUnlock.interactable = !unlocked && !chLocked;
                var img = btnMutUnlock.GetComponent<UnityEngine.UI.Image>();
                if (img) img.color = unlocked ? BeeKingTheme.MossSafe : ((chLocked || (spawnsSpecies && !hasInstitute)) ? BeeKingTheme.HazardCrimson : BeeKingTheme.AccentAmber);
                var lbl = btnMutUnlock.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl)
                {
                    lbl.text = unlocked ? "ĐÃ MỞ KHÓA" : chLocked ? $"Mở từ Chương {def.minChapter}" : (spawnsSpecies && !hasInstitute ? "Cần Viện Chuyển Dạng" : $"Mở Khóa ({def.markCost} Dấu)");
                    lbl.color = (unlocked || chLocked || (spawnsSpecies && !hasInstitute)) ? BeeKingTheme.TextPrimary : BeeKingTheme.PanelChitin;
                }
            }
            if (btnTurntableRoles != null)
            {
                for (int i = 0; i < btnTurntableRoles.Length; i++)
                {
                    if (!btnTurntableRoles[i]) continue;
                    bool activeRole = (int)turntableRole == i;
                    btnTurntableRoles[i].GetComponent<UnityEngine.UI.Image>().color = activeRole ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot;
                    var rl = btnTurntableRoles[i].GetComponentInChildren<TextMeshProUGUI>();
                    if (rl) rl.color = activeRole ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
                }
            }
            BeeRole showRole = (spawnsSpecies && turntableRole == def.unlocksRole) ? def.unlocksRole : turntableRole;
            game?.Turntable?.Show(showRole, selectedMutation);
            if (imgTurntable && game?.Turntable?.targetTexture) imgTurntable.texture = game.Turntable.targetTexture;
        }

        public void RefreshTopAndOverlays()
        {
            if (game == null || game.Sim == null) return;
            var st = game.Sim.State;
            var col = game.ActiveColony;
            if (col == null) return;

            pulseScale = Mathf.Lerp(pulseScale, 1f, Time.unscaledDeltaTime * 8f);

            var owned = st.colonies.Where(c => c.isOwned).ToList();
            for (int i = 0; i < colonyTabs.Length; i++)
            {
                bool show = i < owned.Count;
                if (colonyTabs[i]) colonyTabs[i].gameObject.SetActive(show);
                if (show && colonyTabLabels[i])
                {
                    colonyTabLabels[i].text = owned[i].colonyId == NodeId.MotherHive ? "Tổ Mẹ" : owned[i].colonyId == NodeId.CrossroadsHollow ? "Ngã Ba" : "Ven Mương";
                    var img = colonyTabs[i].GetComponent<UnityEngine.UI.Image>();
                    if (img) img.color = owned[i].colonyId == col.colonyId ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot;
                }
            }

            if (txtNectar) { txtNectar.text = $"{col.nectar}/{col.NectarCap}"; txtNectar.transform.localScale = Vector3.one * pulseScale; }
            if (txtPollen) txtPollen.text = $"{col.pollen}/{col.PollenCap}";
            if (txtWax) txtWax.text = $"{col.wax}/{col.WaxCap}";
            if (txtMarks) txtMarks.text = $"{st.adaptationMarks}";
            if (txtPendingLarvae) txtPendingLarvae.text = col.pendingLarvae > 0 ? $"Ấu Trùng ({col.pendingLarvae})" : "Ấu Trùng (0)";
            if (btnPendingLarvae) btnPendingLarvae.GetComponent<UnityEngine.UI.Image>().color = col.pendingLarvae > 0 ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot;

            if (txtPopulation)
            {
                string hazardText;
                Color hazardColor;
                if (BeeKingDefs.IsEndlessMode(st.mode))
                {
                    if (st.endlessWaveActive && st.activeWaveHazard != WaveHazardType.None && BeeKingDefs.WaveHazards.TryGetValue(st.activeWaveHazard, out var hz))
                    {
                        hazardText = $"BẤT LỢI W{st.endlessWave}: {hz.nameVi}";
                        hazardColor = hz.badgeColor;
                    }
                    else if (!st.endlessWaveActive && st.nextWaveHazard != WaveHazardType.None && BeeKingDefs.WaveHazards.TryGetValue(st.nextWaveHazard, out var nhz))
                    {
                        hazardText = $"W{st.endlessWave + 1} · Dự báo: {nhz.nameVi}";
                        hazardColor = BeeKingTheme.PollenSaffron;
                    }
                    else
                    {
                        hazardText = st.endlessWave > 0 ? $"Wave {st.endlessWave} · Trời Quang (Không bất lợi)" : "Sinh Tồn · Trời Quang (Không bất lợi)";
                        hazardColor = BeeKingTheme.AdaptationJade;
                    }
                }
                else if (BeeKingDefs.IsSandboxMode(st.mode))
                {
                    hazardText = st.windActiveLeft > 0f
                        ? $"BẤT LỢI: Xung Gió Mương ({Mathf.CeilToInt(st.windActiveLeft)}s)"
                        : "Sa Bàn · Không có bất lợi map";
                    hazardColor = st.windActiveLeft > 0f ? BeeKingTheme.PollenSaffron : BeeKingTheme.AdaptationJade;
                }
                else
                {
                    if (st.windActiveLeft > 0f)
                    {
                        hazardText = $"BẤT LỢI: Xung Gió Mương ({Mathf.CeilToInt(st.windActiveLeft)}s)";
                        hazardColor = BeeKingTheme.PollenSaffron;
                    }
                    else
                    {
                        switch (Mathf.Clamp(st.chapter, 1, 6))
                        {
                            case 1:
                                hazardText = "C1 · Trời Quang (Không bất lợi)";
                                hazardColor = BeeKingTheme.AdaptationJade;
                                break;
                            case 2:
                                hazardText = "C2 · BẤT LỢI ĐÊM: Bẫy Tơ Nhện";
                                hazardColor = new Color(0.76f, 0.84f, 1.0f);
                                break;
                            case 3:
                                hazardText = "C3 · BẤT LỢI: Quái Đột Biến (+HP & hồi)";
                                hazardColor = new Color(0.78f, 0.52f, 1.0f);
                                break;
                            case 4:
                                hazardText = "C4 · BẤT LỢI: Cuồng Chiến (<50% HP)";
                                hazardColor = new Color(1.0f, 0.45f, 0.36f);
                                break;
                            case 5:
                                hazardText = "C5 · BẤT LỢI ĐÊM: Giáp Chitin (-14% ST)";
                                hazardColor = new Color(0.96f, 0.72f, 0.32f);
                                break;
                            default:
                                hazardText = st.c6Completed
                                    ? "C6 · BÌNH MINH TÁI SINH · Rừng Già Hồi Sinh!"
                                    : "C6 · BẤT LỢI ĐÊM: Đột Biến + Cuồng + Giáp";
                                hazardColor = st.c6Completed ? BeeKingTheme.AdaptationJade : new Color(1.0f, 0.36f, 0.32f);
                                break;
                        }
                    }
                }
                if (game.IsPaused) hazardText = "[TẠM DỪNG] " + hazardText;
                txtPopulation.text = hazardText;
                txtPopulation.color = hazardColor;
            }
            if (btnNavHome)
            {
                int blessCount = st.activeBlessings != null ? st.activeBlessings.Count : 0;
                var hLbl = btnNavHome.GetComponentInChildren<TextMeshProUGUI>();
                if (hLbl) hLbl.text = blessCount > 0 ? $"Phước ({blessCount})" : "Phước Lành";
                var hImg = btnNavHome.GetComponent<UnityEngine.UI.Image>();
                if (hImg) hImg.color = (blessingOverviewModal && blessingOverviewModal.activeSelf) ? BeeKingTheme.AccentAmber : (blessCount > 0 ? new Color(0.16f, 0.36f, 0.22f, 1f) : BeeKingTheme.ElevatedSlot);
            }
            if (txtNavPause)
            {
                txtNavPause.text = game.IsPaused ? ">" : "II";
                txtNavPause.color = game.IsPaused ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            }
            if (btnNavPause)
            {
                var pImg = btnNavPause.GetComponent<UnityEngine.UI.Image>();
                if (pImg) pImg.color = game.IsPaused ? BeeKingTheme.MossSafe : BeeKingTheme.CardSurface;
            }
            if (txtNavSpeed)
            {
                int spdInt = game.SimSpeed >= 2.5f ? 3 : (game.SimSpeed >= 1.5f ? 2 : 1);
                txtNavSpeed.text = $"{spdInt}×";
            }

            if (btnQuickAutoForage) btnQuickAutoForage.gameObject.SetActive(false);

            // Left Quest Card: Ch1 shows 5 basic tutorial steps, then switches to clean Free-Play Chapter Objective!
            var q = game.Campaign.GetCurrentQuestTarget();
            bool isFreeObj = q.questId != null && q.questId.StartsWith("FREE_");
            bool isEndlessQuest = q.questId == "FREE_ENDLESS_WAVE";
            if (txtQuestTitle) txtQuestTitle.text = q.titleVi;
            if (txtQuestDetail) txtQuestDetail.text = isFreeObj ? q.guideHintVi : $"{q.guideHintVi} ({q.currentVal}/{q.goalVal})";
            if (imgQuestFill) imgQuestFill.fillAmount = q.progress01;
            if (txtQuestRewardBtn)
            {
                if (isEndlessQuest)
                {
                    txtQuestRewardBtn.text = st.endlessWaveActive ? "XEM WAVE ĐANG ĐÁNH" : "GỌI WAVE NGAY (+6M)";
                    txtQuestRewardBtn.color = BeeKingTheme.TextPrimary;
                }
                else
                {
                    txtQuestRewardBtn.text = q.canClaim ? $"NHẬN THƯỞNG ({q.rewardLabelVi})!" : (isFreeObj ? $"Xem Mục Tiêu ({q.currentVal}/{q.goalVal})" : $"Chỉ Đường ({q.rewardLabelVi})");
                    txtQuestRewardBtn.color = q.canClaim ? BeeKingTheme.TextPrimary : BeeKingTheme.PanelChitin;
                }
            }
            if (btnQuestAction)
                btnQuestAction.GetComponent<UnityEngine.UI.Image>().color = isEndlessQuest
                    ? (st.endlessWaveActive ? BeeKingTheme.HazardCrimson : BeeKingTheme.MossSafe)
                    : (q.canClaim || (st.mode == GameMode.Campaign && st.chapterClearSummaryPending) ? BeeKingTheme.MossSafe : BeeKingTheme.AccentAmber);
            if (btnQuestSkip) btnQuestSkip.gameObject.SetActive(!isFreeObj);
            ApplyStaticGuideGlows(q);

            // Safety net: if a Campaign chapter was just cleared and no active battle or modal/finale is open, NEVER let the player get stuck — show Summary Modal!
            if (st.mode == GameMode.Campaign && st.chapterClearSummaryPending && victoryModal && !victoryModal.activeSelf
                && game.GetCurrentActiveBattle() == null
                && !(titleModal && titleModal.activeSelf)
                && !(battleResultModal && battleResultModal.activeSelf)
                && !(dialogueModal && dialogueModal.activeSelf)
                && !(settingsModal && settingsModal.activeSelf)
                && !(libraryModal && libraryModal.activeSelf)
                && !(mutationModal && mutationModal.activeSelf)
                && !(blessingModal && blessingModal.activeSelf)
                && !(game.ValleyView && game.ValleyView.IsAncientTreeFinaleActive))
            {
                int clearedCh = st.lastClearedChapter > 0 ? st.lastClearedChapter : st.chapter;
                if (clearedCh < 6)
                    ShowChapterSummary(clearedCh, st);
            }

            // Dual-Battle Live 2nd Screen PiP (visible when Hive is attacked during an away Arena battle!)
            if (dualBattlePipObj)
            {
                var hiveBat = game.GetActiveHiveDefenseBattle();
                bool showDualPip = game.CurrentView == ViewMode.BattleArena && hiveBat != null && !(titleModal && titleModal.activeSelf);
                dualBattlePipObj.SetActive(showDualPip);
                if (showDualPip)
                {
                    var hCol = game.Sim.GetColony(hiveBat.homeColony) ?? col;
                    if (imgDualHiveFeed && game.HivePipTexture) imgDualHiveFeed.texture = game.HivePipTexture;
                    if (imgDualHiveHpFill && hCol != null)
                    {
                        float hpPct = Mathf.Clamp01(hCol.hiveHp / (float)Mathf.Max(1, hCol.HiveMaxHp));
                        imgDualHiveHpFill.fillAmount = hpPct;
                        imgDualHiveHpFill.color = hpPct > 0.5f ? BeeKingTheme.MossSafe : hpPct > 0.25f ? BeeKingTheme.AccentAmber : BeeKingTheme.HazardCrimson;
                    }
                    if (txtDualHiveAlert && hCol != null)
                    {
                        int defAlive = hiveBat.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0f);
                        int eneAlive = hiveBat.units.Count(u => !u.isPlayer && !u.isDying && u.hp > 0f);
                        txtDualHiveAlert.text = $"TỔ BỊ ĐỘT NHẬP! HP Tổ: {hCol.hiveHp}/{hCol.HiveMaxHp} · Thủ:{defAlive} vs Địch:{eneAlive}";
                    }
                }
            }

            if (questPointerBanner)
            {
                var activeBatForBanner = game.GetCurrentActiveBattle();
                if (relocateMode)
                {
                    questPointerBanner.SetActive(true);
                    if (txtQuestPointer) txtQuestPointer.text = $"ĐANG CHUYỂN [{relocateRoomName}] · Chuyển Tầng 1–2 & chạm ô muốn đặt!";
                }
                else if (activeBatForBanner != null && activeBatForBanner.bossBannerLeft > 0f && !string.IsNullOrEmpty(activeBatForBanner.activeBossSkillBanner))
                {
                    questPointerBanner.SetActive(true);
                    if (txtQuestPointer) txtQuestPointer.text = activeBatForBanner.activeBossSkillBanner;
                }
                else
                {
                    bool showPtr = Time.unscaledTime < questPointerUntil && !string.IsNullOrEmpty(questPointerText);
                    questPointerBanner.SetActive(showPtr);
                    if (showPtr && txtQuestPointer) txtQuestPointer.text = questPointerText;
                }
            }

            if (btnNavHive) btnNavHive.GetComponent<UnityEngine.UI.Image>().color = game.CurrentView == ViewMode.Hive ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot;
            if (btnNavValley) btnNavValley.GetComponent<UnityEngine.UI.Image>().color = game.CurrentView == ViewMode.WorldMap ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot;
            var activeBat = game.GetCurrentActiveBattle();
            if (btnNavBattle)
            {
                btnNavBattle.gameObject.SetActive(activeBat != null || game.CurrentView == ViewMode.BattleArena);
                btnNavBattle.GetComponent<UnityEngine.UI.Image>().color = game.CurrentView == ViewMode.BattleArena ? BeeKingTheme.HazardCrimson : BeeKingTheme.AccentAmber;
            }
            // Single-Tier Hive design: hide all Tier-2/multi-tier switcher buttons!
            if (btnTier1 && btnTier1.gameObject.activeSelf) btnTier1.gameObject.SetActive(false);
            if (btnTier2 && btnTier2.gameObject.activeSelf) btnTier2.gameObject.SetActive(false);
            if (btnTier3 && btnTier3.gameObject.activeSelf) btnTier3.gameObject.SetActive(false);
            if (btnTierAll && btnTierAll.gameObject.activeSelf) btnTierAll.gameObject.SetActive(false);

            var activeThreat = st.threats.FirstOrDefault(t => t.isActive);
            if (threatBannerObj)
            {
                bool showAlert = activeBat != null || activeThreat != null || st.windActiveLeft > 0f || col.forageDepletedWaitingExplore;
                threatBannerObj.SetActive(showAlert);
                if (activeBat != null)
                {
                    if (imgThreatIcon) imgThreatIcon.sprite = icons.iconBattle ? icons.iconBattle : icons.iconHazardBoss;
                    if (txtThreatMsg) txtThreatMsg.text = $"ĐANG GIAO TRANH: {activeBat.titleVi} (Chạm xem)";
                }
                else if (activeThreat != null)
                {
                    if (imgThreatIcon) imgThreatIcon.sprite = icons.GetThreatIcon(activeThreat.type);
                    string tName;
                    if (activeThreat.isProactiveRaid)
                    {
                        int etaSec = Mathf.Max(1, Mathf.CeilToInt((1f - Mathf.Clamp01(activeThreat.pathProgress)) * Mathf.Max(5f, activeThreat.marchTotalSeconds)));
                        string dstName = game.Sim.GetColony(activeThreat.targetColony)?.nameVi ?? "Tổ Mẹ";
                        tName = $"ĐỊCH ĐANG TỚI {dstName.ToUpper()} ({etaSec}s) · Chạm xem đường đi!";
                    }
                    else if (activeThreat.type == ThreatType.HornetBoss)
                    {
                        tName = $"BOSS VÒ VẼ HP {activeThreat.hp}/{activeThreat.maxHp}";
                    }
                    else
                    {
                        tName = $"Hiểm họa tại {BeeKingDefs.Nodes[activeThreat.node].nameVi}";
                    }
                    if (txtThreatMsg) txtThreatMsg.text = tName;
                }
                else if (col.forageDepletedWaitingExplore && txtThreatMsg)
                {
                    if (imgThreatIcon) imgThreatIcon.sprite = icons.iconScout ? icons.iconScout : icons.iconNectar;
                    txtThreatMsg.text = !string.IsNullOrEmpty(col.forageDepletedMsg) ? col.forageDepletedMsg : "Hết hoa ở vùng đã mở! Cử Trinh Sát mở thêm vùng!";
                }
                else if (st.windActiveLeft > 0f && txtThreatMsg)
                {
                    if (imgThreatIcon) imgThreatIcon.sprite = icons.iconCmdHold;
                    txtThreatMsg.text = $"Xung gió mương · {Mathf.CeilToInt(st.windActiveLeft)}s";
                }
            }

            if (txtToast)
            {
                bool showToast = Time.unscaledTime < toastUntil && !string.IsNullOrEmpty(toastText);
                var toastObj = txtToast.transform.parent ? txtToast.transform.parent.gameObject : txtToast.gameObject;
                toastObj.SetActive(showToast);
                if (showToast) txtToast.text = toastText;
            }

            if ((mutationModal && mutationModal.activeSelf) || (libraryModal && libraryModal.activeSelf)) game.Turntable?.RenderNow();
            if (game.CurrentView == ViewMode.Hive)
            {
                var liveHiveBat = game.HiveView.ActiveHiveBattle ?? game.GetActiveHiveDefenseBattle();
                int liveStamp = liveHiveBat != null && !liveHiveBat.isFinished
                    ? (1000 + game.Sim.CountOutsideCombatBees(liveHiveBat.homeColony))
                    : 0;
                var selArr = col.GetCellsForTier(1);
                int selIdx = Mathf.Clamp(game.HiveView.SelectedCell, 0, selArr != null ? selArr.Length - 1 : 0);
                var selCell = (selArr != null && selIdx < selArr.Length) ? selArr[selIdx] : null;
                // Keep Hive Context Sheet LIVE-SYNCED whenever Wax/Nectar/Pollen changes (e.g. Wax Mill finishes!), orders complete, or worker counts change!
                unchecked
                {
                    int h = liveStamp * 397 ^ (int)col.colonyId;
                    h = h * 397 ^ selIdx;
                    h = h * 397 ^ col.nectar;
                    h = h * 397 ^ col.pollen;
                    h = h * 397 ^ col.wax;
                    h = h * 397 ^ col.youngQueens;
                    h = h * 397 ^ col.pendingLarvae;
                    h = h * 397 ^ col.queenLevel;
                    h = h * 397 ^ (col.royalJellyLeft > 0f ? 1 : 0);
                    if (selCell != null)
                    {
                        h = h * 397 ^ (int)selCell.room;
                        h = h * 397 ^ (selCell.buildLeft > 0f ? 1 : 0);
                        h = h * 397 ^ (selCell.queue != null ? selCell.queue.Count : 0);
                        h = h * 397 ^ (int)selCell.assignedCaste;
                        h = h * 397 ^ selCell.roomLevel;
                        if (selCell.room == RoomType.HoneyPollenStorage)
                        {
                            int bN = game.Sim.BusyForageWorkers(col.colonyId, ResourceType.Nectar);
                            int bP = game.Sim.BusyForageWorkers(col.colonyId, ResourceType.Pollen);
                            int fW = game.Sim.FreeWorkers(col);
                            h = h * 397 ^ (col.autoForageEnabled ? 1 : 0);
                            h = h * 397 ^ bN;
                            h = h * 397 ^ bP;
                            h = h * 397 ^ fW;
                            h = h * 397 ^ col.workers;
                        }
                    }
                    liveStamp = h;
                }
                if (liveStamp != lastHiveDefenseSheetStamp)
                {
                    lastHiveDefenseSheetStamp = liveStamp;
                    RebuildContextSheet();
                }
            }
            RefreshWorldOverlayMarkers();
            RefreshWorldHpBars();
        }

        int lastHiveDefenseSheetStamp = -1;

        public void RefreshWorldOverlaysEveryFrame()
        {
            RefreshWorldOverlayMarkers();
            RefreshWorldHpBars();
        }

        bool TryWorldToOverlayLocal(Camera cam, RectTransform targetLayer, Vector3 worldPos, out Vector2 localPt)
        {
            localPt = Vector2.zero;
            if (!cam || !targetLayer || !safeRoot) return false;
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            if (vp.z <= 0f || vp.x < -0.08f || vp.x > 1.08f || vp.y < -0.08f || vp.y > 1.08f) return false;
            var rootCanvas = safeRoot.GetComponentInParent<Canvas>();
            RectTransform canvasRt = rootCanvas ? rootCanvas.GetComponent<RectTransform>() : safeRoot;
            Rect cr = canvasRt.rect;
            Vector3 canvasLocal = new Vector3((vp.x - 0.5f) * cr.width, (vp.y - 0.5f) * cr.height, 0f);
            Vector3 worldUi = canvasRt.TransformPoint(canvasLocal);
            Vector3 lp = targetLayer.InverseTransformPoint(worldUi);
            localPt = new Vector2(lp.x, lp.y);
            return true;
        }

        void RefreshWorldHpBars()
        {
            if (!worldHpBarLayer || game == null) return;
            foreach (var g in hpBarPool) if (g) g.SetActive(false);
            if ((titleModal && titleModal.activeSelf) || (mutationModal && mutationModal.activeSelf) || (libraryModal && libraryModal.activeSelf) || (battleResultModal && battleResultModal.activeSelf) || (blessingModal && blessingModal.activeSelf) || (blessingOverviewModal && blessingOverviewModal.activeSelf) || (victoryModal && victoryModal.activeSelf) || (finaleBannerObj && finaleBannerObj.activeSelf)) return;

            List<VisibleCombatUnitInfo> visible = null;
            List<DamagePopupEvent> popups = null;
            Camera cam = null;

            if (game.CurrentView == ViewMode.BattleArena && game.ArenaView)
            {
                visible = game.ArenaView.VisibleUnits;
                popups = game.GetCurrentActiveBattle()?.popups;
                cam = game.BattleCamera;
            }
            else if (game.CurrentView == ViewMode.Hive && game.HiveView && game.HiveView.ActiveHiveBattle != null)
            {
                visible = game.HiveView.VisibleBattleUnits;
                popups = game.HiveView.ActiveHiveBattle.popups;
                cam = game.HiveCamera;
            }

            if (visible == null || cam == null) return;

            int poolIdx = 0;
            foreach (var info in visible)
            {
                if (!TryWorldToOverlayLocal(cam, worldHpBarLayer, info.worldHeadPos, out var lp)) continue;
                var bar = GetOrCreateHpBar(poolIdx++);
                bar.SetActive(true);
                var rt = bar.GetComponent<RectTransform>();
                rt.anchoredPosition = lp;
                float pct = Mathf.Clamp01(info.unit.hp / (float)Mathf.Max(1, info.unit.maxHp));
                bool isBossOrCore = info.unit.isStructure || SwarmCombatEngine.IsBossType(info.unit.enemyType);
                rt.sizeDelta = new Vector2(isBossOrCore ? 215f : 68f, isBossOrCore ? 22f : 11f);

                var fill = bar.transform.Find("Fill")?.GetComponent<UnityEngine.UI.Image>();
                if (fill)
                {
                    fill.fillAmount = pct;
                    fill.color = info.unit.isHiveCore ? BeeKingTheme.PollenSaffron : (info.unit.isPlayer ? BeeKingTheme.MossSafe : (info.unit.isStructure ? BeeKingTheme.PollenSaffron : BeeKingTheme.HazardCrimson));
                }
                var lbl = bar.transform.Find("Tag")?.GetComponent<TextMeshProUGUI>();
                if (lbl)
                {
                    if (isBossOrCore) { lbl.gameObject.SetActive(true); lbl.text = $"{info.unit.labelVi} ({Mathf.CeilToInt(info.unit.hp)}/{Mathf.CeilToInt(info.unit.maxHp)})"; }
                    else if (info.unit.carryingLarva) { lbl.gameObject.SetActive(true); lbl.text = "TRỘM ẤU TRÙNG!"; }
                    else lbl.gameObject.SetActive(false);
                }
            }

            if (popups != null)
            {
                Vector3 stageOrigin = game.CurrentView == ViewMode.BattleArena && game.ArenaView ? game.ArenaView.worldRoot.position : (game.HiveView.worldRoot ? game.HiveView.worldRoot.position : Vector3.zero);
                foreach (var pop in popups)
                {
                    Vector3 wp = game.CurrentView == ViewMode.BattleArena
                        ? stageOrigin + new Vector3(pop.worldPos.x, 1.45f + pop.age * 1.3f, pop.worldPos.y)
                        : stageOrigin + new Vector3(pop.worldPos.x, pop.worldPos.y + 0.5f + pop.age * 1.0f, -1.12f);
                    if (!TryWorldToOverlayLocal(cam, worldHpBarLayer, wp, out var lp)) continue;
                    var popGo = GetOrCreateHpBar(poolIdx++);
                    popGo.SetActive(true);
                    var rt = popGo.GetComponent<RectTransform>();
                    rt.anchoredPosition = lp;
                    rt.sizeDelta = new Vector2(pop.isCrit ? 260f : 220f, 28f);
                    // Eased back-overshoot pop-in scale & smooth end fade-out (game-feel skill!)
                    float life01 = Mathf.Clamp01(pop.age / Mathf.Max(0.15f, pop.lifetime));
                    float popScale = life01 < 0.18f
                        ? Mathf.Lerp(0.55f, pop.isCrit ? 1.38f : 1.18f, Mathf.Sin((life01 / 0.18f) * Mathf.PI * 0.5f))
                        : Mathf.Lerp(pop.isCrit ? 1.38f : 1.18f, 0.96f, Mathf.Clamp01((life01 - 0.18f) / 0.25f));
                    rt.localScale = Vector3.one * popScale;
                    float alpha = life01 > 0.72f ? Mathf.Clamp01(1f - (life01 - 0.72f) / 0.28f) : 1f;
                    var bg = popGo.GetComponent<UnityEngine.UI.Image>();
                    if (bg) bg.color = new Color(0, 0, 0, 0f);
                    var fill = popGo.transform.Find("Fill")?.gameObject;
                    if (fill) fill.SetActive(false);
                    var lbl = popGo.transform.Find("Tag")?.GetComponent<TextMeshProUGUI>();
                    if (lbl)
                    {
                        lbl.gameObject.SetActive(true);
                        lbl.fontSize = pop.isCrit ? 21 : (pop.isBleed || pop.isHeal ? 17 : 15);
                        lbl.text = !string.IsNullOrEmpty(pop.labelOverride) ? pop.labelOverride : $"-{pop.amount}";
                        Color baseCol = pop.isCrit ? new Color(0.32f, 0.96f, 1f) : pop.isBleed ? new Color(1f, 0.28f, 0.26f) : pop.isHeal ? BeeKingTheme.AdaptationJade : pop.isVenom ? new Color(0.32f, 1f, 0.5f) : BeeKingTheme.PollenSaffron;
                        baseCol.a = alpha;
                        lbl.color = baseCol;
                    }
                }
            }
        }

        GameObject GetOrCreateHpBar(int idx)
        {
            while (hpBarPool.Count <= idx)
            {
                var go = new GameObject("UnitHpBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(worldHpBarLayer, false);
                var bg = go.GetComponent<UnityEngine.UI.Image>();
                bg.color = new Color(0.08f, 0.06f, 0.05f, 0.88f); bg.raycastTarget = false;

                var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                fillGo.transform.SetParent(go.transform, false);
                var frt = fillGo.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
                frt.offsetMin = new Vector2(2, 2); frt.offsetMax = new Vector2(-2, -2);
                var fImg = fillGo.GetComponent<UnityEngine.UI.Image>();
                fImg.sprite = icons.frameGoldButton; fImg.type = UnityEngine.UI.Image.Type.Filled; fImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fImg.raycastTarget = false;

                var tag = CreateLabel(go.transform, "", 15, FontStyles.Bold, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
                tag.name = "Tag"; tag.raycastTarget = false;
                var trt = tag.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(-0.5f, 1f); trt.anchorMax = new Vector2(1.5f, 2.8f);
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                hpBarPool.Add(go);
            }
            var reuse = hpBarPool[idx];
            reuse.GetComponent<RectTransform>().localScale = Vector3.one;
            var rBg = reuse.GetComponent<UnityEngine.UI.Image>();
            if (rBg) rBg.color = new Color(0.08f, 0.06f, 0.05f, 0.88f);
            var rLbl = reuse.transform.Find("Tag")?.GetComponent<TextMeshProUGUI>();
            if (rLbl) { rLbl.fontSize = 15; rLbl.color = BeeKingTheme.TextPrimary; }
            var rFill = reuse.transform.Find("Fill")?.gameObject;
            if (rFill) rFill.SetActive(true);
            return reuse;
        }

        void RefreshWorldOverlayMarkers()
        {
            if (!worldOverlayLayer || game == null) return;
            for (int i = 0; i < worldMarkerPool.Count; i++)
                if (worldMarkerPool[i].go) worldMarkerPool[i].go.SetActive(false);

            if ((titleModal && titleModal.activeSelf) || (mutationModal && mutationModal.activeSelf) || (libraryModal && libraryModal.activeSelf) ||
                (larvaChoiceModal && larvaChoiceModal.activeSelf) || (resourceGuideModal && resourceGuideModal.activeSelf) ||
                (battleResultModal && battleResultModal.activeSelf) || (blessingModal && blessingModal.activeSelf) ||
                (blessingOverviewModal && blessingOverviewModal.activeSelf) ||
                (victoryModal && victoryModal.activeSelf) || (finaleBannerObj && finaleBannerObj.activeSelf) ||
                (settingsModal && settingsModal.activeSelf) || game.CurrentView == ViewMode.BattleArena) return;

            int markerIdx = 0;

            if (game.CurrentView == ViewMode.Hive)
            {
                var col = game.ActiveColony;
                var cam = game.HiveView.hiveCamera;
                if (col == null || !cam) return;

                var roleRemain = new Dictionary<BeeRole, int>();
                foreach (var r in BeeKingDefs.AllAssignableQuartersRoles) roleRemain[r] = col.GetRoleTotalCount(r);

                int minTier = game.HiveView.OverviewAllTiers ? 1 : game.HiveView.ActiveTier;
                int maxTier = game.HiveView.OverviewAllTiers ? col.MaxUnlockedTier : game.HiveView.ActiveTier;

                for (int tier = minTier; tier <= maxTier; tier++)
                {
                    var arr = col.GetCellsForTier(tier);
                    int max = col.GetCellCountForTier(tier);
                    if (arr == null) continue;

                    for (int i = 0; i < max; i++)
                    {
                        var cell = arr[i];
                        if (cell.room == RoomType.Empty) continue;
                        if (game.HiveView.ActiveHiveBattle != null && cell.room != RoomType.QueenChamber && cell.room != RoomType.BroodChamber) continue;

                        Vector3 wp = game.HiveView.GetCellWorldPosition(i, tier) + new Vector3(0f, -0.58f, -0.5f);
                        if (!TryWorldToOverlayLocal(cam, worldOverlayLayer, wp, out var localPt)) continue;

                        string label;
                        if (cell.room == RoomType.BeeQuarters)
                        {
                            int cap = BeeKingDefs.GetQuartersCapacity(cell.assignedCaste, cell.roomLevel);
                            int take = Mathf.Min(cap, roleRemain.TryGetValue(cell.assignedCaste, out int rem) ? rem : 0);
                            roleRemain[cell.assignedCaste] = Mathf.Max(0, rem - take);
                            label = $"{BeeKingDefs.Roles[cell.assignedCaste].shortNameVi} {take}/{cap}";
                        }
                        else if (cell.room == RoomType.HealingChamber)
                        {
                            label = $"Trị thương {col.TotalWounded}/{col.HealingBedCount}";
                        }
                        else
                        {
                            label = BeeKingDefs.Rooms.TryGetValue(cell.room, out var rd) ? rd.shortNameVi : cell.room.ToString();
                        }
                        if (cell.buildLeft > 0f) label += $" {Mathf.CeilToInt(cell.buildLeft)}s";
                        else if (cell.queue.Count > 0) label += $" ({Mathf.CeilToInt(cell.queue[0].timeLeft)}s)";
                        if (cell.hasWaxBorer) label = "! " + label;

                        int cellIdx = i;
                        int capturedTier = tier;
                        bool sel = !game.HiveView.OverviewAllTiers && game.HiveView.ActiveTier == tier && game.HiveView.SelectedCell == i;
                        Color c = cell.hasWaxBorer ? BeeKingTheme.HazardCrimson
                                : sel ? BeeKingTheme.AccentAmber
                                : cell.room == RoomType.HealingChamber ? new Color(0.14f, 0.34f, 0.22f, 0.96f)
                                : BeeKingTheme.PanelChitin;
                        SetPooledMarker(markerIdx++, localPt, label, c, () =>
                        {
                            PlayTap();
                            HandleHiveCellSelected(capturedTier, cellIdx);
                        });
                    }
                }
            }
            else if (game.CurrentView == ViewMode.WorldMap)
            {
                var cam = game.ValleyView.valleyCamera;
                if (!cam) return;
                foreach (var n in game.Sim.State.nodes)
                {
                    var def = BeeKingDefs.Nodes[n.id];
                    Vector3 nodeWorldPos = game.ValleyView.GetNodeWorldPosition(n.id);
                    if (!TryWorldToOverlayLocal(cam, worldOverlayLayer, nodeWorldPos + new Vector3(0f, 1.85f, 0f), out var localPt)) continue;

                    // Clean, concise map tags: undiscovered -> just "???"!
                    string tag;
                    Color bg;
                    if (!n.discovered)
                    {
                        tag = "???";
                        bg = game.ValleyView.SelectedNode == n.id ? BeeKingTheme.AccentAmber : new Color(0.14f, 0.20f, 0.25f, 0.92f);
                    }
                    else
                    {
                        int shLv = n.strongholdActive ? game.Sim.GetStrongholdDisplayLevel(n) : 0;
                        bool canSettleHollow = def.type == NodeType.EmptyHollow && !n.isOwned && !n.strongholdActive;
                        tag = n.isOwned ? (n.id == NodeId.MotherHive ? "Tổ Mẹ" : "Tổ Con")
                            : (n.strongholdActive && n.miniBossPresent && !n.isRoamingMiniBoss) ? $"[TRÙM C{shLv}] {def.nameVi}"
                            : n.strongholdActive ? $"C{shLv} · {def.strongholdNameVi}"
                            : canSettleHollow ? $"[TÁCH ĐÀN] {def.nameVi}"
                            : n.miniBossPresent ? "[BOSS PHỤ]"
                            : def.type == NodeType.FlowerPatch ? (n.isBlooming ? def.nameVi : $"{def.nameVi} (Hồi)")
                            : def.nameVi;
                        bg = n.strongholdActive ? BeeKingTheme.HazardCrimson
                           : n.miniBossPresent ? BeeKingTheme.RivalOrchid
                           : (n.isOwned || canSettleHollow) ? BeeKingTheme.MossSafe
                           : game.ValleyView.SelectedNode == n.id ? BeeKingTheme.AccentAmber : BeeKingTheme.PanelChitin;
                    }
                    NodeId nid = n.id;
                    SetPooledMarker(markerIdx++, localPt, tag, bg, () => { PlayTap(); game.ValleyView.SelectNode(nid); RebuildContextSheet(); });
                }

                // Compact 1-line flight badges over moving/returning squads!
                foreach (var sq in game.Sim.State.squads)
                {
                    if (sq.state != SquadState.MovingToTarget && sq.state != SquadState.ReturningHome) continue;
                    Vector3 sqPos2 = game.ValleyView.ComputeSquadWorldPos(sq) + new Vector3(0f, 2.0f, 0f);
                    if (!TryWorldToOverlayLocal(cam, worldOverlayLayer, sqPos2, out var localPt2)) continue;
                    string destName = sq.state == SquadState.ReturningHome ? "Tổ Mẹ"
                        : (game.Sim.GetNode(sq.targetNode)?.discovered == true ? BeeKingDefs.Nodes[sq.targetNode].nameVi : "???");
                    string lbl = $"{sq.TotalRegularCount} Ong -> {destName}";
                    Color colBg = sq.state == SquadState.ReturningHome ? new Color(0.15f, 0.42f, 0.24f, 0.94f)
                                : sq.task == SquadTask.Scout ? new Color(0.12f, 0.38f, 0.48f, 0.94f)
                                : sq.TotalCombatCount > 0 && sq.workers == 0 ? new Color(0.68f, 0.18f, 0.12f, 0.95f)
                                : new Color(0.45f, 0.30f, 0.08f, 0.94f);
                    NodeId focusTarget = sq.state == SquadState.ReturningHome ? sq.homeColony : sq.targetNode;
                    SetPooledMarker(markerIdx++, localPt2, lbl, colBg, () => { PlayTap(); game.ValleyView.SelectNode(focusTarget); RebuildContextSheet(); });
                }

                // Live Crimson Markers over Incoming Enemy Raid Forces on the World Map!
                foreach (var raid in game.ValleyView.VisibleActiveRaids)
                {
                    Vector3 rPos = raid.worldPos + new Vector3(0f, 2.35f, 0f);
                    if (!TryWorldToOverlayLocal(cam, worldOverlayLayer, rPos, out var localPtR)) continue;
                    string rLbl = $"ĐỊCH TẬP KÍCH ({raid.etaSeconds}s) -> {raid.targetNameVi}";
                    Vector3 focusW = raid.worldPos;
                    SetPooledMarker(markerIdx++, localPtR, rLbl, BeeKingTheme.HazardCrimson, () => { PlayTap(); game.ValleyView.FocusOnWorldPosition(focusW); });
                }
            }
        }

        void SetPooledMarker(int idx, Vector2 localPt, string text, Color bg, Action onClick)
        {
            while (worldMarkerPool.Count <= idx)
            {
                var go = new GameObject("WorldTag", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                go.transform.SetParent(worldOverlayLayer, false);
                var img = go.GetComponent<UnityEngine.UI.Image>();
                img.sprite = icons.frameGoldButton; img.type = UnityEngine.UI.Image.Type.Sliced;
                var btn = go.GetComponent<UnityEngine.UI.Button>();
                var lbl = CreateLabel(go.transform, "", 13, FontStyles.Bold, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                lbl.raycastTarget = false;
                var lrt = lbl.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(6, 1); lrt.offsetMax = new Vector2(-6, -1);

                var slot = new WorldMarkerSlot { go = go, rt = go.GetComponent<RectTransform>(), bg = img, lbl = lbl, btn = btn };
                btn.onClick.AddListener(() => slot.onClick?.Invoke());
                worldMarkerPool.Add(slot);
            }
            var s = worldMarkerPool[idx];
            s.go.SetActive(true);
            s.rt.anchoredPosition = localPt;
            float w = text == "???" ? 54f : Mathf.Clamp(text.Length * 8.6f + 22f, 64f, 200f);
            s.rt.sizeDelta = new Vector2(w, 28f);
            s.bg.color = bg;
            s.lbl.text = text;
            s.lbl.color = bg == BeeKingTheme.AccentAmber ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            s.onClick = onClick;
        }

        public void RebuildContextSheet()
        {
            if (game == null || game.Sim == null || !sheetContent) return;
            for (int i = dynamicControls.Count - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(dynamicControls[i]);
            dynamicControls.Clear();

            var col = game.ActiveColony;
            if (col == null) return;

            if (game.CurrentView == ViewMode.BattleArena) BuildBattleContextSheet(col);
            else if (game.CurrentView == ViewMode.Hive) BuildHiveContextSheet(col);
            else BuildValleyContextSheet(col);
        }

        void BuildBattleContextSheet(ColonyData col)
        {
            var bat = game.GetCurrentActiveBattle();
            if (bat == null) { txtSheetTitle.text = "Chiến Trường"; txtSheetSubtitle.text = "Trận chiến đã kết thúc."; return; }

            int pCount = bat.units.Count(u => u.isPlayer && !u.isDying && u.hp > 0);
            int eCount = bat.units.Count(u => !u.isPlayer && !u.isDying && u.hp > 0);
            int pHp = bat.units.Where(u => u.isPlayer && !u.isDying).Sum(u => u.hp);
            int eHp = bat.units.Where(u => !u.isPlayer && !u.isDying).Sum(u => u.hp);

            if (imgSheetIcon) imgSheetIcon.sprite = icons.iconBattle ? icons.iconBattle : icons.iconGuard;
            txtSheetTitle.text = bat.titleVi;
            if (txtSheetBadge) txtSheetBadge.text = $"Quân ta: {pCount} ({pHp} HP) · Địch: {eCount} ({eHp} HP)";
            if (txtSheetSubtitle) txtSheetSubtitle.gameObject.SetActive(true);
            txtSheetSubtitle.text = !string.IsNullOrEmpty(bat.activeBossSkillBanner)
                ? $"CẢNH BÁO: {bat.activeBossSkillBanner}"
                : "Dùng nút Phóng To/Thu Nhỏ để quan sát toàn trận & gửi Tiếp Viện trực tiếp từ tổ!";

            // Battle Camera Zoom & Overview Bar
            CreateCameraControlRow();

            // Active Combat Commands
            CreateRichActionCard(sheetContent,
                bat.shieldCooldown > 0f ? $"Che Đàn (Hồi {Mathf.CeilToInt(bat.shieldCooldown)}s)" : "LỆNH: CHE ĐÀN (-60% SÁT THƯƠNG)",
                "Giảm mạnh sát thương khi Boss / Pháo Axit ra chiêu!", bat.shieldCooldown > 0f ? "Đang hồi" : "Sẵn sàng",
                icons.iconCmdShield, BeeKingTheme.AccentAmber, () =>
            {
                if (!game.Sim.Combat.TriggerBattleShield(bat.battleId)) { PlayInvalid(); ShowToast("Che Đàn đang hồi chiêu!"); }
                else PlayConfirm();
                RebuildContextSheet();
            });
            CreateRichActionCard(sheetContent,
                bat.venomVolleyCooldown > 0f ? $"Loạt Kim Độc (Hồi {Mathf.CeilToInt(bat.venomVolleyCooldown)}s)" : "KỸ NĂNG: BẮN LOẠT KIM ĐỘC",
                "Phóng loạt kim độc tập trung làm chậm nhịp đánh địch", bat.venomVolleyCooldown > 0f ? "Đang hồi" : "Kích hoạt",
                icons.iconSpitter ? icons.iconSpitter : icons.iconGuard, BeeKingTheme.MossSafe, () =>
            {
                if (!game.Sim.Combat.TriggerVenomVolley(bat.battleId)) { PlayInvalid(); ShowToast("Đang hồi hoặc hết mục tiêu!"); }
                else PlayConfirm();
                RebuildContextSheet();
            });

            // LIVE REAL-TIME REINFORCEMENTS (flies along shortest path — NO instant teleport!)
            int freeAllCombat = game.Sim.FreeTotalCombatBees(col);
            int reinfEta = Mathf.CeilToInt(game.Sim.EstimateDirectFlightSeconds(col.colonyId, bat.mapNode));
            CreateInfoRow($"TIẾP VIỆN CHIẾN TRƯỜNG (Sẵn sàng tại {col.nameVi}: {freeAllCombat} quân · Bay ~{reinfEta}s)");
            CreateRichActionCard(sheetContent,
                $"GỬI TOÀN QUÂN TIẾP VIỆN (+{freeAllCombat})",
                $"Xuất toàn bộ quân dự bị bay thẳng theo đường ngắn nhất (~{reinfEta}s tới nơi)", freeAllCombat > 0 ? $"Bay ~{reinfEta}s" : "Hết quân",
                icons.iconCmdReinforce ? icons.iconCmdReinforce : icons.iconGuard, freeAllCombat > 0 ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
            {
                string err = game.Sim.SendAllCombatReinforcements(bat.battleId, col.colonyId);
                if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                RebuildContextSheet();
            });

            foreach (var r in BeeKingDefs.CombatRoles)
            {
                int avail = game.Sim.FreeByRole(col, r);
                if (avail <= 0 && !game.Sim.IsRoleUnlocked(r)) continue;
                var st = BeeKingDefs.Roles[r];
                int batch = Mathf.Min(2, avail);
                int rEta = Mathf.CeilToInt(game.Sim.EstimateDirectFlightSeconds(col.colonyId, bat.mapNode, st.speedMps));
                CreateRowButton(sheetContent, $"Tiếp viện +{Mathf.Max(1, batch)} {st.nameVi} (Rảnh: {avail} · Bay ~{rEta}s)", GetRoleIcon(r),
                    avail > 0 ? BeeKingTheme.CardSurface : BeeKingTheme.ElevatedSlot, () =>
                {
                    string err = game.Sim.SendBattleReinforcements(bat.battleId, col.colonyId, r, 2);
                    if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                    RebuildContextSheet();
                });
            }

            CreateRowButton(sheetContent, "Rút Lui Bảo Toàn Quân (Về Buồng Trị Thương)", icons.iconCmdRetreat, BeeKingTheme.HazardCrimson, () =>
            {
                game.Sim.Combat.TriggerRetreat(bat.battleId);
                RebuildContextSheet();
            });
            CreateRowButton(sheetContent, "Quay Lại Bản Đồ Lớn", icons.iconNavValley, BeeKingTheme.ElevatedSlot, () =>
            {
                PlayTap(); game.SetViewMode(ViewMode.WorldMap); RebuildContextSheet();
            });
        }

        void CreateCameraControlRow()
        {
            var row = new GameObject("BattleCamRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            row.transform.SetParent(sheetContent, false);
            var le = row.GetComponent<UnityEngine.UI.LayoutElement>(); le.minHeight = 46f; le.preferredHeight = 46f; le.flexibleHeight = 0f;
            var hl = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); hl.spacing = 6f; hl.childControlWidth = true; hl.childControlHeight = true;

            AddFlexBtn(row.transform, "Phóng To (+)", BeeKingTheme.ElevatedSlot, () => { PlayTap(); game.ArenaView?.ZoomByDelta(0.22f); });
            AddFlexBtn(row.transform, "Thu Nhỏ (−)", BeeKingTheme.ElevatedSlot, () => { PlayTap(); game.ArenaView?.ZoomByDelta(-0.22f); });
            AddFlexBtn(row.transform, "Toàn Cảnh", BeeKingTheme.CardSurface, () => { PlayTap(); game.ArenaView?.ResetBattleCamera(); });
            dynamicControls.Add(row);
        }

        void AddFlexBtn(Transform parent, string txt, Color bg, Action click)
        {
            var go = new GameObject("CamBtn_" + txt, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            var img = go.GetComponent<UnityEngine.UI.Image>(); img.sprite = icons.frameGoldButton; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = bg;
            go.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => click?.Invoke());
            var lbl = CreateLabel(go.transform, txt, 15, FontStyles.Bold, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
            lbl.raycastTarget = false;
            var rt = lbl.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        }

        void BuildHiveContextSheet(ColonyData col)
        {
            int tier = game.HiveView.ActiveTier;
            int idx = game.HiveView.SelectedCell;
            var arr = col.GetCellsForTier(tier);
            if (arr == null || idx < 0 || idx >= arr.Length) idx = 0;
            var cell = arr[idx];
            if (!BeeKingDefs.Rooms.TryGetValue(cell.room, out var def))
                def = BeeKingDefs.Rooms[RoomType.Empty];

            if (imgSheetIcon)
                imgSheetIcon.sprite = cell.room == RoomType.BeeQuarters ? GetRoleIcon(cell.assignedCaste) : icons.GetRoomIcon(cell.room);

            txtSheetTitle.text = $"{def.nameVi} (T{tier} · Ô #{idx + 1})";
            if (txtSheetBadge)
            {
                if (cell.room == RoomType.Empty) txtSheetBadge.text = "Ô sáp trống · Chọn buồng muốn xây ngay!";
                else if (cell.room == RoomType.BeeQuarters)
                {
                    int cap = BeeKingDefs.GetQuartersCapacity(cell.assignedCaste, cell.roomLevel);
                    txtSheetBadge.text = $"{BeeKingDefs.Roles[cell.assignedCaste].nameVi} ({col.GetRoleTotalCount(cell.assignedCaste)}/{col.GetRoleHousingCap(cell.assignedCaste)} toàn tổ · C{cell.roomLevel}: {cap}/ô)";
                }
                else if (cell.room == RoomType.HealingChamber) txtSheetBadge.text = $"Bệnh xá · Đang trị {col.TotalWounded}/{col.HealingBedCount} ong bị thương";
                else if (cell.room == RoomType.HoneyPollenStorage) txtSheetBadge.text = $"Kho: {col.nectar}/{col.NectarCap} Mật · {col.pollen}/{col.PollenCap} Phấn";
                else if (cell.room == RoomType.WaxWorkshop) txtSheetBadge.text = $"Sáp Ong hiện có: {col.wax}/{col.WaxCap}";
                else if (cell.room == RoomType.BroodChamber) txtSheetBadge.text = $"Ấu trùng chờ tuyển: {col.pendingLarvae}";
                else txtSheetBadge.text = col.isMotherHive
                    ? $"Buồng Chúa C{col.queenLevel} · Mở {col.OpenCellCount}/19 ô · Sức chứa tổ {col.PopCap}"
                    : $"Buồng Chúa Tổ Con C{col.queenLevel} · 1 Tầng · Tài nguyên & Hỗ trợ thủ nhà";
            }

            if (txtSheetSubtitle)
            {
                txtSheetSubtitle.gameObject.SetActive(relocateMode);
                if (relocateMode)
                    txtSheetSubtitle.text = $"Đang dời [{relocateRoomName}] · Chuyển tầng & chạm ô đích!";
            }

            if (relocateMode)
            {
                CreateRowButton(sheetContent, $"Hủy Di Chuyển [{relocateRoomName}]", icons.iconCmdRetreat, BeeKingTheme.HazardCrimson, () =>
                {
                    PlayBack(); CancelRelocateMode(); RebuildContextSheet(); RefreshTopAndOverlays();
                });
            }

            // Inside-Hive Live Battle controls: SEPARATE Shield, Outside-Only Recall & Inter-Colony Mutual Reinforcement!
            var hiveBat = game.HiveView.ActiveHiveBattle ?? game.GetActiveHiveDefenseBattle();
            if (hiveBat != null && !hiveBat.isFinished)
            {
                if (hiveBat.isEndlessWave && hiveBat.waveHazard != WaveHazardType.None && BeeKingDefs.WaveHazards.TryGetValue(hiveBat.waveHazard, out var hz))
                {
                    CreateInfoRow($"BIẾN SỐ WAVE {hiveBat.endlessWaveNumber}: [{hz.nameVi.ToUpper()}] — {hz.shortDescVi}");
                }

                CreateRichActionCard(sheetContent,
                    hiveBat.shieldCooldown > 0f ? $"Khiên Che Đàn (Hồi {Mathf.CeilToInt(hiveBat.shieldCooldown)}s)" : "PHÒNG THỦ: BẬT KHIÊN CHE ĐÀN (-60% ST)",
                    "Giảm 60% sát thương nhận vào cho đàn ong đang thủ tổ!",
                    hiveBat.shieldCooldown > 0f ? "Đang hồi" : "Kích hoạt",
                    icons.iconCmdShield, BeeKingTheme.AccentAmber, () =>
                {
                    if (!game.Sim.Combat.TriggerBattleShield(hiveBat.battleId)) { PlayInvalid(); ShowToast("Khiên Che Đàn đang hồi chiêu!"); }
                    else PlayConfirm();
                    RebuildContextSheet();
                });

                NodeId defColId = hiveBat.homeColony;
                int outsideCombat = game.Sim.CountOutsideCombatBees(defColId);
                CreateRichActionCard(sheetContent,
                    "PHÒNG HỘ: TRIỆU HỒI QUÂN BÊN NGOÀI VỀ TỔ",
                    "Lệnh toàn bộ quân chiến đấu bên ngoài quay đầu bay thẳng theo đường ngắn nhất về hộ giá (tự vào trận ngay khi bay tới)!",
                    outsideCombat > 0 ? $"Triệu Hồi ({outsideCombat})" : "0 quân ngoài",
                    icons.iconCmdRetreat ? icons.iconCmdRetreat : icons.iconGuard,
                    outsideCombat > 0 ? BeeKingTheme.HazardCrimson : BeeKingTheme.ElevatedSlot, () =>
                {
                    string err = game.Sim.EmergencyRecallToDefendHive(defColId);
                    if (err != null) { PlayInvalid(); ShowToast(err); }
                    else
                    {
                        PlayConfirm();
                        game.HiveView.FocusOnHiveBattle(hiveBat);
                    }
                    RebuildContextSheet();
                    RefreshTopAndOverlays();
                });

                // MUTUAL INTER-COLONY HOME DEFENSE: Lend ALL free living combat bees from sister colonies (flies shortest path, auto-returns after battle!)
                foreach (var sis in game.Sim.State.colonies)
                {
                    if (sis == null || !sis.isOwned || sis.colonyId == defColId || sis.hiveHp <= 0) continue;
                    int freeSis = game.Sim.FreeTotalCombatBees(sis);
                    int sisEta = Mathf.CeilToInt(game.Sim.EstimateDirectFlightSeconds(sis.colonyId, defColId));
                    NodeId fromId = sis.colonyId;
                    CreateRichActionCard(sheetContent,
                        $"CHI VIỆN TOÀN QUÂN TỪ {sis.nameVi.ToUpper()}",
                        freeSis > 0
                            ? $"Điều hết {freeSis} chiến binh bay thẳng sang thủ nhà (~{sisEta}s tới nơi, tự về {sis.nameVi} sau trận)!"
                            : $"{sis.nameVi} hiện chưa có quân chiến đấu rảnh để chi viện.",
                        freeSis > 0 ? $"Bay ~{sisEta}s (+{freeSis})" : "Hết quân",
                        icons.iconCmdReinforce ? icons.iconCmdReinforce : icons.iconGuard,
                        freeSis > 0 ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
                    {
                        string err = game.Sim.SendInterColonyReinforcements(fromId, defColId);
                        if (err != null) { PlayInvalid(); ShowToast(err); }
                        else
                        {
                            PlayConfirm();
                            game.HiveView.FocusOnHiveBattle(hiveBat);
                        }
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                }
            }

            if (cell.hasWaxBorer)
            {
                CreateRowButton(sheetContent, $"DIỆT BỌ PHÁ SÁP (2 Thợ) · Nứt {Mathf.CeilToInt(cell.borerCrackLeft)}s", icons.iconHazardBorer, BeeKingTheme.HazardCrimson, () =>
                {
                    string err = game.Sim.ClearWaxBorer(col.colonyId, idx, false, tier);
                    if (err != null) { PlayInvalid(); ShowToast(err); } else { PlayConfirm(); RebuildContextSheet(); }
                });
            }

            if (cell.buildLeft > 0f)
            {
                bool waiting = col.queuedBuildCell == idx && col.queuedBuildTier == tier;
                CreateInfoRow(waiting ? $"Đang chờ thợ xây ({Mathf.CeilToInt(cell.buildDuration)}s)" : $"Ong Thợ đang xây · còn {Mathf.CeilToInt(cell.buildLeft)}s");
                CreateRowButton(sheetContent, waiting ? "Hủy phòng chờ (Hoàn 100%)" : "Hủy đang xây (Hoàn 50%)", icons.iconCmdRetreat, BeeKingTheme.HazardCrimson, () =>
                {
                    game.Sim.CancelBuild(col.colonyId, idx, tier); RebuildContextSheet();
                });
                return;
            }

            // Progressive Tier 2 Cell Expansion Card (7 -> 12 -> 19 cells!)
            if (tier == 2 && col.MaxUnlockedTier >= 2)
            {
                int tLv = col.GetTierLevel(2);
                int curCells = col.GetCellCountForTier(2);
                if (tLv < 3)
                {
                    int nextCells = BeeKingDefs.OpenCellsForSubTierLevel(tLv + 1);
                    game.Sim.GetTierExpandCost(2, tLv, out int nec, out int pol, out int wax);
                    bool canAfford = col.nectar >= nec && col.pollen >= pol && col.wax >= wax;
                    CreateRichActionCard(sheetContent,
                        $"Mở Rộng Tầng 2 Cấp {tLv + 1} ({curCells} -> {nextCells} Ô)",
                        $"Đào thêm +{nextCells - curCells} ô xây dựng ở Tầng 2 & +10 Máu Tổ!",
                        $"{nec}M+{pol}P+{wax}S",
                        icons.iconTier ? icons.iconTier : icons.iconWax,
                        canAfford ? BeeKingTheme.AccentAmber : BeeKingTheme.CardSurface, () =>
                    {
                        string err = game.Sim.UpgradeHiveTierCells(col.colonyId, 2);
                        if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                }
                else
                {
                    CreateInfoRow("Tầng 2 đã mở rộng tối đa Cấp 3 (19/19 ô sáp).");
                }
            }

            // EMPTY CELL -> DIRECT BUILD MENU (Single source of truth driven by BeeKingDefs.Rooms[rt].minChapter!)
            if (cell.room == RoomType.Empty)
            {
                var curQ = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                string hk = curQ.canClaim ? "" : (curQ.highlightKey ?? "");
                bool unlockAllChapters = BeeKingDefs.IsSandboxMode(game.Sim.State.mode) || BeeKingDefs.IsEndlessMode(game.Sim.State.mode);
                int curCh = game.Sim.State.chapter;
                RoomType[] masterOrder = !col.isMotherHive
                    ? new[] { RoomType.BeeQuarters, RoomType.HealingChamber, RoomType.HoneyPollenStorage, RoomType.BroodChamber, RoomType.WaxWorkshop, RoomType.DanceFloor }
                    : new[] { RoomType.BeeQuarters, RoomType.HealingChamber, RoomType.GuardStation, RoomType.MutationInstitute, RoomType.HoneyPollenStorage, RoomType.BroodChamber, RoomType.WaxWorkshop, RoomType.YoungQueenChamber, RoomType.DanceFloor };
                foreach (var rt in masterOrder)
                {
                    var rdef = BeeKingDefs.Rooms[rt];
                    if (!unlockAllChapters && curCh < rdef.minChapter) continue;
                    bool lackWax = col.wax < rdef.waxCost;
                    bool lackPollen = col.pollen < rdef.pollenCost;
                    string costStr = $"{rdef.waxCost}S{(rdef.pollenCost > 0 ? $"+{rdef.pollenCost}P" : "")}";
                    Color bg = (lackWax || lackPollen) ? new Color(0.26f, 0.18f, 0.12f, 1f) : (rt == RoomType.BeeQuarters || rt == RoomType.HealingChamber ? new Color(0.16f, 0.30f, 0.19f, 1f) : BeeKingTheme.CardSurface);
                    bool glow = (hk == "BUILD_ROOM_BASIC" && (rt == RoomType.BeeQuarters || rt == RoomType.HealingChamber))
                             || (hk == "BUILD_INSTITUTE" && rt == RoomType.MutationInstitute)
                             || (hk == "BUILD_MILITARY" && rt == RoomType.GuardStation)
                             || (hk == "BUILD_YOUNG_QUEEN" && rt == RoomType.YoungQueenChamber);
                    CreateRichActionCard(sheetContent, rdef.nameVi, "", costStr, icons.GetRoomIcon(rt), bg, () =>
                    {
                        // ALWAYS evaluate live colony wax/pollen at click time (never a stale closure snapshot!)
                        var liveCol = game.Sim.GetColony(col.colonyId);
                        if (liveCol != null && liveCol.wax < rdef.waxCost) { PlayInvalid(); ShowToast("Thiếu Sáp! Chọn Xưởng Sáp để ép thêm."); return; }
                        string err = game.Sim.BuildRoom(col.colonyId, idx, rt, tier);
                        if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    }, glow);
                }
                return;
            }

            // Queued tasks inside THIS room
            for (int q = 0; q < cell.queue.Count; q++)
            {
                var b = cell.queue[q];
                int qIdx = q;
                CreateRowButton(sheetContent, $"{OrderTitle(b.order)} ({Mathf.CeilToInt(b.timeLeft)}s) · Bấm Hủy", icons.iconWax, BeeKingTheme.ElevatedSlot, () =>
                {
                    game.Sim.CancelOrder(col.colonyId, idx, qIdx, tier); RebuildContextSheet();
                });
            }

            // Room-specific Controls
            switch (cell.room)
            {
                case RoomType.QueenChamber:
                    var qQueenCard = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    string qQueenHk = qQueenCard.canClaim ? "" : (qQueenCard.highlightKey ?? "");
                    if (!col.isMotherHive)
                    {
                        var mother = game.Sim.MotherColony;
                        bool glowManageSub = qQueenHk == "MANAGE_SUBCOLONY";
                        CreateRichActionCard(sheetContent,
                            col.autoDevelopEnabled ? "Tự Phát Triển & Cống Nạp: BẬT" : "Tự Phát Triển & Cống Nạp: TẮT",
                            "", col.autoDevelopEnabled ? "Đang bật" : "Đang tắt",
                            icons.iconAutoForage ? icons.iconAutoForage : icons.iconQueen,
                            col.autoDevelopEnabled ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
                        {
                            col.autoDevelopEnabled = !col.autoDevelopEnabled;
                            if (game?.Sim?.State?.telemetry != null) game.Sim.State.telemetry.subColonyManaged++;
                            PlayTap();
                            ShowToast(col.autoDevelopEnabled ? $"{col.nameVi} tự phát triển & cống nạp tài nguyên về Tổ Mẹ!" : $"Đã tắt tự phát triển tại {col.nameVi}.");
                            RebuildContextSheet();
                            RefreshTopAndOverlays();
                        }, glowManageSub);
                        if (mother != null)
                        {
                            CreateRichActionCard(sheetContent, "Chia Sẻ Tài Nguyên -> Tổ Mẹ", "", "Gửi 50%", icons.iconNectar, BeeKingTheme.AccentAmber, () =>
                            {
                                string err = game.Sim.ShareResourcesBetweenColonies(col.colonyId, mother.colonyId);
                                if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                                RebuildContextSheet(); RefreshTopAndOverlays();
                            }, glowManageSub);
                            int subFree = game.Sim.FreeTotalCombatBees(col);
                            CreateRichActionCard(sheetContent, $"Điều Quân Sang Tổ Mẹ (+{Mathf.Min(8, subFree)})", "", subFree > 0 ? "Chi Viện" : "0 quân", icons.iconCmdReinforce ? icons.iconCmdReinforce : icons.iconGuard, subFree > 0 ? BeeKingTheme.CardSurface : BeeKingTheme.ElevatedSlot, () =>
                            {
                                string err = game.Sim.SendInterColonyReinforcements(col.colonyId, mother.colonyId, 8);
                                if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                                RebuildContextSheet(); RefreshTopAndOverlays();
                            });
                        }
                    }
                    if (col.hiveHp < col.HiveMaxHp)
                    {
                        CreateRichActionCard(sheetContent, $"Gia Cố Lõi Tổ ({col.hiveHp}/{col.HiveMaxHp} HP)",
                            "", "3S",
                            icons.iconWax, BeeKingTheme.MossSafe, () =>
                        {
                            string err = game.Sim.RepairHiveCore(col.colonyId);
                            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                            RebuildContextSheet();
                            RefreshTopAndOverlays();
                        });
                    }
                    bool glowBoostHatch = qQueenHk == "BOOST_HATCH";
                    CreateRichActionCard(sheetContent,
                        col.royalJellyLeft > 0f ? $"Sữa Chúa 2× ({Mathf.CeilToInt(col.royalJellyLeft)}s)" : "Bật Sữa Chúa 2× Tốc Ấp",
                        "Đẻ và ấp ấu trùng nhanh gấp đôi trong 45 giây!", "10M+6P",
                        icons.iconRoyalJelly ? icons.iconRoyalJelly : icons.iconNectar, BeeKingTheme.CardSurface, () =>
                    {
                        string err = game.Sim.ActivateRoyalJellyBoost(col.colonyId);
                        if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    }, glowBoostHatch);
                    if (col.queenLevel < 3)
                    {
                        bool glowQueenUp = qQueenHk == "UPGRADE_QUEEN";
                        game.Sim.GetOrderCost(col, OrderType.QueenUpgrade, out int nec, out _, out int wx, out float sec, out _);
                        CreateRichActionCard(sheetContent, $"Nâng Buồng Chúa C{col.queenLevel + 1}",
                            "Tăng độ bền Lõi Tổ, sức chứa & tốc độ phát triển đàn ong.", $"{nec}M+{wx}S",
                            icons.iconQueen, BeeKingTheme.AccentAmber, () => EnqueueAndRefresh(col.colonyId, idx, OrderType.QueenUpgrade, tier), glowQueenUp);
                    }
                    break;

                case RoomType.HoneyPollenStorage:
                {
                    game.Sim.ClampAutoForageWorkers(col);
                    int busyN = game.Sim.BusyForageWorkers(col.colonyId, ResourceType.Nectar);
                    int busyP = game.Sim.BusyForageWorkers(col.colonyId, ResourceType.Pollen);
                    int freeWorkersNow = game.Sim.FreeWorkers(col);
                    int assignedForage = col.autoNectarWorkers + col.autoPollenWorkers;
                    var qSto = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    bool glowAuto = !qSto.canClaim && qSto.highlightKey == "BTN_AUTO_FORAGE";
                    CreateInfoRow($"Tổng Ong Thợ: {col.workers} · Đang bay thu: {busyN} Mật + {busyP} Phấn · Rảnh tại tổ: {freeWorkersNow}");
                    CreateInfoRow($"Cài đặt tự thu: {col.autoNectarWorkers} Thợ Mật + {col.autoPollenWorkers} Thợ Phấn ({assignedForage}/{col.workers} Thợ)");
                    if (col.forageDepletedWaitingExplore)
                        CreateInfoRow($"CẢNH BÁO: {col.forageDepletedMsg}");
                    CreateRichActionCard(sheetContent,
                        col.autoForageEnabled ? "Tự Động Thu Hoạch: ĐANG BẬT" : "Tự Động Thu Hoạch: ĐANG TẮT",
                        "Chỉnh số Ong Thợ kiếm Mật/Phấn bên dưới rồi bật để thợ tự bay!", col.autoForageEnabled ? "Bấm Tắt" : "Bấm Bật",
                        icons.iconAutoForage ? icons.iconAutoForage : icons.iconNectar, col.autoForageEnabled ? BeeKingTheme.MossSafe : BeeKingTheme.AccentAmber, () =>
                    {
                        string err = game.Sim.SetAutoForageConfig(col.colonyId, !col.autoForageEnabled, col.autoNectarWorkers, col.autoPollenWorkers);
                        if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                        RefreshTopAndOverlays();
                        RebuildContextSheet();
                    }, glowAuto);
                    CreateStepperRow($"Thợ Kiếm Mật ({col.autoNectarWorkers}/{col.workers}):", col.workers, col.autoNectarWorkers, true, v =>
                    {
                        int nextP = Mathf.Min(col.autoPollenWorkers, Mathf.Max(0, col.workers - v));
                        game.Sim.SetAutoForageConfig(col.colonyId, col.autoForageEnabled, v, nextP);
                        RefreshTopAndOverlays();
                        RebuildContextSheet();
                    });
                    CreateStepperRow($"Thợ Kiếm Phấn ({col.autoPollenWorkers}/{col.workers}):", Mathf.Max(0, col.workers - col.autoNectarWorkers), col.autoPollenWorkers, true, v =>
                    {
                        game.Sim.SetAutoForageConfig(col.colonyId, col.autoForageEnabled, col.autoNectarWorkers, v);
                        RefreshTopAndOverlays();
                        RebuildContextSheet();
                    });
                    break;
                }

                case RoomType.WaxWorkshop:
                    CreateRichActionCard(sheetContent, "Ép 2 Sáp Ong", "Chuyển hóa Mật thành Sáp dùng xây buồng & nâng cấp tổ", "4 Mật · 10s",
                        icons.iconWax, BeeKingTheme.AccentAmber, () => EnqueueAndRefresh(col.colonyId, idx, OrderType.WaxPress, tier));
                    break;

                case RoomType.BroodChamber:
                {
                    var qBrood = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    bool glowBrood = !qBrood.canClaim && qBrood.highlightKey == "BTN_LARVAE";
                    CreateRichActionCard(sheetContent, $"Tuyển Quân Từ Ấu Trùng ({col.pendingLarvae} lứa)", "", "Mở Bảng Chọn",
                        icons.iconSpitter ? icons.iconSpitter : icons.iconWorker, BeeKingTheme.MossSafe, OpenLarvaChoiceModal, glowBrood);
                    break;
                }

                case RoomType.BeeQuarters:
                    var qQtr = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    bool glowReassign = !qQtr.canClaim && qQtr.highlightKey == "REASSIGN_QUARTERS";
                    int cellCap = BeeKingDefs.GetQuartersCapacity(cell.assignedCaste, cell.roomLevel);
                    CreateInfoRow($"Ô Ở: {BeeKingDefs.Roles[cell.assignedCaste].nameVi} · Tối đa {cellCap} con/ô (Toàn tổ: {col.GetRoleTotalCount(cell.assignedCaste)}/{col.GetRoleHousingCap(cell.assignedCaste)})");
                    foreach (var roleOpt in BeeKingDefs.AllAssignableQuartersRoles)
                    {
                        if (!game.Sim.IsRoleUnlocked(roleOpt)) continue;
                        bool isCur = cell.assignedCaste == roleOpt;
                        int newCap = BeeKingDefs.GetQuartersCapacity(roleOpt, cell.roomLevel);
                        string rTitle = isCur ? $"Đang ở: {BeeKingDefs.Roles[roleOpt].nameVi}" : $"Đổi sang: {BeeKingDefs.Roles[roleOpt].nameVi}";
                        CreateRichActionCard(sheetContent, rTitle, $"Sức chứa ô này: tối đa {newCap} con", isCur ? "Đang chọn" : "Chọn",
                            GetRoleIcon(roleOpt), isCur ? BeeKingTheme.MossSafe : BeeKingTheme.CardSurface, () =>
                        {
                            string err = game.Sim.SetQuartersCaste(col.colonyId, idx, tier, roleOpt);
                            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                            RebuildContextSheet();
                            RefreshTopAndOverlays();
                        }, glowReassign && !isCur);
                    }
                    if (cell.roomLevel < 2)
                    {
                        CreateRichActionCard(sheetContent, "Nâng Cấp Ô Ở Cấp 2", "Mở rộng thêm +2 chỗ ở cho loài đang nuôi", "4 Sáp",
                            icons.iconTier ? icons.iconTier : icons.iconWax, BeeKingTheme.AccentAmber, () =>
                        {
                            string err = game.Sim.UpgradeCellRoom(col.colonyId, idx, tier);
                            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                            RebuildContextSheet();
                        });
                    }
                    break;

                case RoomType.HealingChamber:
                    CreateInfoRow($"Bệnh Xá: Đang trị {col.TotalWounded}/{col.HealingBedCount} giường (hồi +1.6 HP/s)");
                    if (col.woundedBees == null || col.woundedBees.Count == 0)
                        CreateInfoRow("Tất cả ong chiến binh đang khỏe mạnh (0 ong bị thương).");
                    else
                    {
                        foreach (var wb in col.woundedBees.Take(6))
                            CreateInfoRow($"• {BeeKingDefs.Roles[wb.role].nameVi}: HP {wb.hp:0.0}/{wb.maxHp:0}");
                        CreateRichActionCard(sheetContent, "Đắp Sữa Mật Hồi Phục Ngay", $"Chữa lành toàn bộ {col.woundedBees.Count} ong bị thương ngay lập tức!", "3 Mật",
                            icons.iconHealing ? icons.iconHealing : icons.iconRoyalJelly, BeeKingTheme.MossSafe, () =>
                        {
                            string err = game.Sim.InstantHealWoundedBees(col.colonyId);
                            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                            RebuildContextSheet();
                        });
                    }
                    if (cell.roomLevel < 2)
                    {
                        CreateRichActionCard(sheetContent, "Nâng Cấp Bệnh Xá Cấp 2", "Thêm +2 giường trị thương", "4 Sáp",
                            icons.iconTier ? icons.iconTier : icons.iconWax, BeeKingTheme.AccentAmber, () =>
                        {
                            string err = game.Sim.UpgradeCellRoom(col.colonyId, idx, tier);
                            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                            RebuildContextSheet();
                        });
                    }
                    break;

                case RoomType.GuardStation:
                {
                    int maxTech = col.MaxMilitaryTechLevel;
                    var qMil = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    bool glowMil = !qMil.canClaim && qMil.highlightKey == "UPGRADE_MILITARY";

                    string TechCostStr(int lv)
                    {
                        if (lv >= 5) return "TỐI ĐA";
                        if (lv >= maxTech) return "Cần C2";
                        game.Sim.GetArmyTechUpgradeCost(lv, out int n, out int p, out int w, out int mk);
                        return $"{n}M+{p}P{(w > 0 ? $"+{w}S" : "")}+{mk}D";
                    }

                    CreateRichActionCard(sheetContent,
                        $"Kim Độc & Sát Thương [C{col.attackTechLevel}/{maxTech}]",
                        "",
                        TechCostStr(col.attackTechLevel),
                        icons.iconBattle ? icons.iconBattle : icons.iconGuard,
                        col.attackTechLevel < maxTech ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot,
                        () => UpgradeTechAndRefresh(col.colonyId, 1), glowMil && col.attackTechLevel < maxTech);

                    CreateRichActionCard(sheetContent,
                        $"Giáp Chitin & Máu [C{col.armorTechLevel}/{maxTech}]",
                        "",
                        TechCostStr(col.armorTechLevel),
                        icons.iconCmdShield,
                        col.armorTechLevel < maxTech ? BeeKingTheme.CardSurface : BeeKingTheme.ElevatedSlot,
                        () => UpgradeTechAndRefresh(col.colonyId, 2));

                    CreateRichActionCard(sheetContent,
                        $"Phản Xạ & Chí Mạng [C{col.hasteTechLevel}/{maxTech}]",
                        "",
                        TechCostStr(col.hasteTechLevel),
                        icons.iconScout,
                        col.hasteTechLevel < maxTech ? new Color(0.14f, 0.25f, 0.30f, 1f) : BeeKingTheme.ElevatedSlot,
                        () => UpgradeTechAndRefresh(col.colonyId, 3));

                    CreateRichActionCard(sheetContent,
                        $"Bụi Phấn & Hồi Máu [C{col.combatSupportTechLevel}/{maxTech}]",
                        "",
                        TechCostStr(col.combatSupportTechLevel),
                        icons.iconPollen ? icons.iconPollen : icons.iconHealing,
                        col.combatSupportTechLevel < maxTech ? new Color(0.24f, 0.22f, 0.10f, 1f) : BeeKingTheme.ElevatedSlot,
                        () => UpgradeTechAndRefresh(col.colonyId, 4));

                    if (cell.roomLevel < 2)
                    {
                        CreateRichActionCard(sheetContent,
                            "Nâng Viện Quân Sự Cấp 2",
                            "",
                            "6S+4P",
                            icons.iconTier ? icons.iconTier : icons.iconWax,
                            BeeKingTheme.MossSafe, () =>
                        {
                            string err = game.Sim.UpgradeCellRoom(col.colonyId, idx, tier);
                            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                            RebuildContextSheet();
                        });
                    }
                    break;
                }

                case RoomType.YoungQueenChamber:
                {
                    var qYq = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    bool glowYq = !qYq.canClaim && (qYq.highlightKey == "HATCH_YOUNG_QUEEN" || (qYq.highlightKey == "SETTLE_SUBCOLONY" && col.youngQueens <= 0));
                    CreateRichActionCard(sheetContent, $"Ấp 1 Chúa Non (Đang có: {col.youngQueens})", "Cần 1 Chúa Non để dẫn đoàn đi lập Tổ Con tại Hốc Trống", "10M+6P", icons.iconYoungQueen, BeeKingTheme.AccentAmber,
                        () => EnqueueAndRefresh(col.colonyId, idx, OrderType.YoungQueen, tier), glowYq);

                    int freeW = game.Sim.FreeWorkers(col);
                    int freeS = game.Sim.FreeScouts(col);
                    int freeC = game.Sim.FreeTotalCombatBees(col);
                    CreateInfoRow($"Chi phí gửi lập Tổ Con: 1 Chúa Non ({col.youngQueens}) + {BeeKingDefs.SettleMinWorkers} Thợ ({freeW}) + {BeeKingDefs.SettleMinScouts} Trinh Sát ({freeS}) + {BeeKingDefs.SettleMinGuards} Vệ Binh ({freeC})");
                    CreateInfoRow($"Tài nguyên khởi nghiệp gửi sang: {BeeKingDefs.SettleNectarCost}M + {BeeKingDefs.SettlePollenCost}P + {BeeKingDefs.SettleWaxCost}S");

                    foreach (var hn in game.Sim.State.nodes)
                    {
                        var hDef = BeeKingDefs.Nodes[hn.id];
                        if (hDef.type != NodeType.EmptyHollow) continue;
                        if (hDef.sandboxOnly && !BeeKingDefs.IsSandboxMode(game.Sim.State.mode)) continue;
                        if (game.Sim.State.mode == GameMode.Campaign && game.Sim.State.chapter < hDef.minChapter) continue;
                        NodeId hollowId = hn.id;
                        if (hn.isOwned)
                        {
                            CreateInfoRow($"• {hDef.nameVi}: Đã lập Tổ Con & đang tự phát triển!");
                        }
                        else if (!hn.discovered)
                        {
                            CreateRowButton(sheetContent, $"Hốc ??? (Cần Trinh Sát mở sương)", icons.iconScout, BeeKingTheme.ElevatedSlot, () =>
                            {
                                PlayTap();
                                game.SetViewMode(ViewMode.WorldMap);
                                game.ValleyView.SelectNode(hollowId);
                                RebuildContextSheet();
                            });
                        }
                        else if (hn.strongholdActive)
                        {
                            int lv = game.Sim.GetStrongholdDisplayLevel(hn);
                            CreateRichActionCard(sheetContent,
                                $"Hốc {hDef.nameVi} (Địch Cấp {lv} đang chiếm)",
                                "Phải đánh chiếm xong mới có thể gửi đoàn sang lập Tổ Con!", "Xem Bản Đồ",
                                icons.iconBattle ? icons.iconBattle : icons.iconHazardBoss, BeeKingTheme.HazardCrimson, () =>
                            {
                                PlayTap();
                                game.SetViewMode(ViewMode.WorldMap);
                                game.ValleyView.SelectNode(hollowId);
                                RebuildContextSheet();
                            });
                        }
                        else
                        {
                            bool canSend = col.youngQueens >= 1 && freeW >= BeeKingDefs.SettleMinWorkers && freeS >= BeeKingDefs.SettleMinScouts && freeC >= BeeKingDefs.SettleMinGuards
                                        && col.nectar >= BeeKingDefs.SettleNectarCost && col.pollen >= BeeKingDefs.SettlePollenCost && col.wax >= BeeKingDefs.SettleWaxCost;
                            CreateRichActionCard(sheetContent,
                                $"GỬI ĐOÀN LẬP TỔ CON -> {hDef.nameVi.ToUpper()}",
                                "1 Chúa Non + 2 Thợ + 1 Trinh Sát + 1 Vệ Binh + 10M + 6P + 6S",
                                canSend ? "Gửi Sang" : "Thiếu ĐK",
                                icons.iconYoungQueen, canSend ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
                            {
                                string err = game.Sim.QuickSettleSubColony(col.colonyId, hollowId);
                                if (err != null) { PlayInvalid(); ShowToast(err); }
                                else { PlayConfirm(); game.SetViewMode(ViewMode.WorldMap); game.ValleyView.SelectNode(hollowId); }
                                RebuildContextSheet();
                                RefreshTopAndOverlays();
                            }, !qYq.canClaim && qYq.highlightKey == "SETTLE_SUBCOLONY" && col.youngQueens > 0);
                        }
                    }
                    break;
                }

                case RoomType.DanceFloor:
                    CreateRichActionCard(sheetContent, "Ghim Tuyến Lặp: Bãi Hoa Dại", "Cử đội thợ cố định bay lặp lại tuyến Bãi Hoa Dại", "4 Thợ · Mật", icons.iconNectar, BeeKingTheme.MossSafe, () =>
                    {
                        string err = game.Sim.PinDanceRoute(col.colonyId, NodeId.Wildflower, ResourceType.Nectar, 4, 0);
                        ShowToast(err ?? "Đã ghim tuyến tự động!"); RebuildContextSheet();
                    });
                    break;

                case RoomType.MutationInstitute:
                    CreateRichActionCard(sheetContent, "Mở Viện Chuyển Dạng (Mở Loài Mới)", "Nghiên cứu đột biến & mở khóa Thiết Giáp / Sát Thủ / Pháp Sư", "Mở Viện", icons.iconNavMutation, BeeKingTheme.AccentAmber, OpenMutationModal);
                    break;
            }

            // FREE ROOM RELOCATION / SWAP (Single-tier hive layout)
            var qReloc = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
            bool glowReloc = !qReloc.canClaim && qReloc.highlightKey == "REASSIGN_QUARTERS";
            CreateRichActionCard(sheetContent,
                "Di Chuyển / Đổi Chỗ Buồng",
                "Sắp xếp lại vị trí các buồng trong tổ hoàn toàn miễn phí.",
                "Sắp Xếp", icons.iconTier ? icons.iconTier : icons.iconNavHive, new Color(0.18f, 0.24f, 0.30f, 1f), () =>
            {
                PlayTap();
                relocateMode = true;
                relocateFromTier = tier;
                relocateFromCell = idx;
                relocateRoomName = def.nameVi;
                ShowToast($"Đang chuyển [{def.nameVi}] — chạm ô đích để đổi chỗ!");
                RebuildContextSheet();
                RefreshTopAndOverlays();
            }, glowReloc);
        }

        Sprite GetRoleIcon(BeeRole role) => role switch
        {
            BeeRole.Worker => icons.iconWorker,
            BeeRole.Scout => icons.iconScout,
            BeeRole.Guard => icons.iconGuard,
            BeeRole.VenomSpitter => icons.iconSpitter ? icons.iconSpitter : icons.iconGuard,
            BeeRole.ArmorTank => icons.iconCmdShield ? icons.iconCmdShield : icons.iconGuard,
            BeeRole.WindAssassin => icons.iconScout ? icons.iconScout : icons.iconGuard,
            BeeRole.PollenMage => icons.iconPollen ? icons.iconPollen : icons.iconSpitter,
            BeeRole.YoungQueen => icons.iconYoungQueen,
            _ => icons.iconWorker
        };

        void EnqueueAndRefresh(NodeId colId, int cellIdx, OrderType order, int tier)
        {
            string err = game.Sim.EnqueueOrder(colId, cellIdx, order, tier);
            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
            RebuildContextSheet();
        }

        void UpgradeTechAndRefresh(NodeId colId, int kind)
        {
            string err = game.Sim.UpgradeArmyTech(colId, kind);
            if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
            RebuildContextSheet();
        }

        void BuildValleyContextSheet(ColonyData col)
        {
            var nodeId = game.ValleyView.SelectedNode;
            var node = game.Sim.GetNode(nodeId);
            var def = BeeKingDefs.Nodes[nodeId];
            BeeKingDefs.GetChapterMapTheme(game.Sim.State.chapter, out string mapTitle, out _, out _);

            if (txtSheetSubtitle) txtSheetSubtitle.gameObject.SetActive(true);
            // TRUE FOG-OF-WAR: Hide enemy identity, stronghold name, boss & resources until 1-use Scout clears fog!
            if (node != null && !node.discovered)
            {
                var qFog = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                bool glowSc = !qFog.canClaim && qFog.highlightKey == "SCOUT_FOG";
                txtSheetTitle.text = "???";
                if (imgSheetIcon) imgSheetIcon.sprite = icons.iconScout ? icons.iconScout : icons.iconNavValley;
                if (txtSheetBadge) txtSheetBadge.text = "Chưa khám phá";
                if (txtSheetSubtitle) txtSheetSubtitle.gameObject.SetActive(false);
                CreateRichActionCard(sheetContent, "Cử 1 Trinh Sát Soi Sáng",
                    "", "1 Trinh Sát",
                    icons.iconScout, BeeKingTheme.AccentAmber, () =>
                {
                    string err = game.Sim.DispatchSquad(col.colonyId, nodeId, SquadTask.Scout, ResourceType.Nectar, 0, 1, 0, false, dispSpecialist, dispMutation);
                    if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                    RebuildContextSheet();
                }, glowSc);
                return;
            }

            txtSheetTitle.text = def.nameVi;
            if (imgSheetIcon) imgSheetIcon.sprite = node != null && node.strongholdActive ? (icons.iconBattle ?? icons.iconHazardBoss) : icons.iconNavValley;
            int estGuards = node != null && node.strongholdActive ? game.Sim.EstimateStrongholdGarrisonCount(node) : 0;
            int shLv = node != null && node.strongholdActive ? game.Sim.GetStrongholdDisplayLevel(node) : 0;
            int shPow = node != null && node.strongholdActive ? game.Sim.EstimateStrongholdPower(node) : 0;
            string diffTag = node != null && node.strongholdActive ? game.Sim.GetStrongholdDifficultyTag(node, col) : "";
            bool isBossSite = node != null && node.miniBossPresent && !node.isRoamingMiniBoss;
            string tierTag = isBossSite ? $"TRÙM C{shLv}" : $"Cấp {shLv} ({diffTag})";
            if (txtSheetBadge) txtSheetBadge.text = node != null && node.strongholdActive ? $"{tierTag} · Lực ~{shPow} · {estGuards} Lính · {node.strongholdHp} HP"
                : node != null && node.miniBossPresent ? $"{BeeKingDefs.Enemies[node.miniBossType].nameVi}"
                : def.type == NodeType.FlowerPatch && node != null ? $"Còn: {node.currentNectar}M · {node.currentPollen}P"
                : mapTitle;

            if (txtSheetSubtitle)
            {
                string settleHint = (node != null && node.strongholdActive && def.type == NodeType.EmptyHollow)
                    ? " · Chiếm xong lập Tổ Con!"
                    : "";
                string shortSub = node != null && node.strongholdActive
                    ? $"Thưởng: +{def.rewardNectar}M +{def.rewardPollen}P +{def.rewardWax}S +{def.rewardMarks} Dấu{settleHint}"
                    : node != null && node.miniBossPresent
                        ? "Thưởng: +11M +8P +4S +1 Dấu"
                        : "";
                txtSheetSubtitle.gameObject.SetActive(!string.IsNullOrEmpty(shortSub));
                txtSheetSubtitle.text = shortSub;
            }

            // Show any squads currently flying TOWARD this node with live ETA (NO instant teleport / "Bay Nhanh"!)
            var marchingHere = game.Sim.State.squads.Where(s => s.targetNode == nodeId && s.state == SquadState.MovingToTarget).ToList();
            foreach (var msq in marchingHere)
            {
                int eta = Mathf.CeilToInt(game.Sim.EstimateRemainingFlightSeconds(msq));
                CreateInfoRow($"{msq.nameVi} ({msq.TotalRegularCount} quân) · Đang bay tới (còn ~{eta}s)");
            }

            if (nodeId == col.colonyId)
            {
                var activeSquads = game.Sim.State.squads.Where(s => s.homeColony == col.colonyId).ToList();
                CreateInfoRow($"Tầm nhìn trinh sát: {game.Sim.State.scoutVisionRadius:0.0}m · Đội đang bay: {activeSquads.Count}/{BeeKingDefs.MaxActiveSquadsPerColony}");
                foreach (var sq in activeSquads)
                {
                    int eta = Mathf.CeilToInt(game.Sim.EstimateRemainingFlightSeconds(sq));
                    string stTxt = sq.state == SquadState.ScoutingWatch ? "Đang đứng gác tầm nhìn"
                                 : sq.state == SquadState.ReturningHome ? $"Đang bay thẳng về tổ (~{eta}s)"
                                 : sq.state == SquadState.InCombat ? "Đang giao tranh"
                                 : sq.state == SquadState.DoingTask ? "Đang thực hiện"
                                 : $"Đang bay tới mục tiêu (~{eta}s)";
                    string sid = sq.squadId;
                    CreateRichActionCard(sheetContent, $"{sq.nameVi} ({sq.TotalRegularCount} quân)",
                        $"{stTxt} -> {(sq.state == SquadState.ReturningHome ? col.nameVi : BeeKingDefs.Nodes[sq.targetNode].nameVi)}",
                        sq.state == SquadState.ReturningHome ? $"Về ~{eta}s" : "Thu Hồi",
                        icons.iconCmdRetreat,
                        sq.state == SquadState.ReturningHome ? BeeKingTheme.MossSafe : BeeKingTheme.CardSurface, () =>
                    {
                        string err = game.Sim.RecallSquad(sid);
                        if (err != null) { PlayInvalid(); ShowToast(err); }
                        else PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                }
                return;
            }

            // Inspecting ANOTHER OWNED COLONY on World Map -> 1-Tap Shared Treasury, Defense-Only Aid (Auto-Return) & Auto-Develop toggle!
            var targetOwnedCol = game.Sim.GetColony(nodeId);
            if (targetOwnedCol != null && targetOwnedCol.isOwned && nodeId != col.colonyId)
            {
                int freeHere = game.Sim.FreeTotalCombatBees(col);
                int freeThere = game.Sim.FreeTotalCombatBees(targetOwnedCol);
                int pullAmt = freeThere;
                int sendAmt = freeHere;
                var activeDefHere = game.Sim.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == col.colonyId);
                var activeDefThere = game.Sim.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == targetOwnedCol.colonyId);

                CreateInfoRow($"Kho: {targetOwnedCol.nectar}M · {targetOwnedCol.pollen}P · {targetOwnedCol.wax}S · Quân thủ: {freeThere}/{targetOwnedCol.TotalCombatBees}");
                if (!targetOwnedCol.isMotherHive)
                    CreateInfoRow($"Tổ Con (1 tầng) · Đã cống nạp Tổ Mẹ: +{targetOwnedCol.totalSharedNectar}M +{targetOwnedCol.totalSharedPollen}P +{targetOwnedCol.totalSharedWax}S");

                CreateRichActionCard(sheetContent,
                    $"RÚT TÀI NGUYÊN CHIA SẺ -> {col.nameVi.ToUpper()}",
                    "", "Nhận 50%",
                    icons.iconNectar, BeeKingTheme.AccentAmber, () =>
                {
                    string err = game.Sim.ShareResourcesBetweenColonies(targetOwnedCol.colonyId, col.colonyId);
                    if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                    RebuildContextSheet();
                    RefreshTopAndOverlays();
                });

                if (activeDefHere != null)
                {
                    int aidEta = Mathf.CeilToInt(game.Sim.EstimateDirectFlightSeconds(targetOwnedCol.colonyId, col.colonyId));
                    CreateRichActionCard(sheetContent,
                        $"CHI VIỆN TOÀN QUÂN THỦ {col.nameVi.ToUpper()} (+{pullAmt})",
                        $"Điều hết quân Tổ Con bay thẳng hỗ trợ thủ nhà (~{aidEta}s tới nơi, tự về sau trận)!", pullAmt > 0 ? $"Bay ~{aidEta}s (+{pullAmt})" : "0 quân",
                        icons.iconCmdReinforce ? icons.iconCmdReinforce : icons.iconGuard,
                        pullAmt > 0 ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
                    {
                        string err = game.Sim.SendInterColonyReinforcements(targetOwnedCol.colonyId, col.colonyId);
                        if (err != null) { PlayInvalid(); ShowToast(err); }
                        else PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                }
                else if (activeDefThere != null)
                {
                    int aidEta = Mathf.CeilToInt(game.Sim.EstimateDirectFlightSeconds(col.colonyId, targetOwnedCol.colonyId));
                    CreateRichActionCard(sheetContent,
                        $"GỬI QUÂN HỖ TRỢ THỦ {targetOwnedCol.nameVi.ToUpper()} (+{sendAmt})",
                        $"Quân hỗ trợ bay thẳng tới thủ nhà (~{aidEta}s, tự động trở về sau trận)!", sendAmt > 0 ? $"Bay ~{aidEta}s (+{sendAmt})" : "Hết quân",
                        icons.iconGuard,
                        sendAmt > 0 ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
                    {
                        string err = game.Sim.SendInterColonyReinforcements(col.colonyId, targetOwnedCol.colonyId);
                        if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                }
                else if (!targetOwnedCol.isMotherHive)
                {
                    CreateInfoRow("Quân Tổ Con chỉ chi viện khi Tổ bị tấn công (tự trở về sau trận, không mang đi đánh).");
                }

                if (!targetOwnedCol.isMotherHive)
                {
                    CreateRowButton(sheetContent,
                        targetOwnedCol.autoDevelopEnabled ? "Tự Phát Triển & Cống Nạp: ĐANG BẬT" : "Tự Phát Triển & Cống Nạp: TẮT",
                        icons.iconAutoForage ? icons.iconAutoForage : icons.iconQueen,
                        targetOwnedCol.autoDevelopEnabled ? BeeKingTheme.MossSafe : BeeKingTheme.ElevatedSlot, () =>
                    {
                        targetOwnedCol.autoDevelopEnabled = !targetOwnedCol.autoDevelopEnabled;
                        PlayTap();
                        RebuildContextSheet();
                    });
                }

                CreateRowButton(sheetContent, $"Vào Xem {targetOwnedCol.nameVi}", icons.iconNavHive, BeeKingTheme.CardSurface, () =>
                {
                    PlayTap();
                    game.SelectColony(targetOwnedCol.colonyId);
                    game.SetViewMode(ViewMode.Hive);
                    RebuildContextSheet();
                });
                return;
            }

            bool isCombatTarget = (node != null && (node.strongholdActive || node.miniBossPresent)) || def.type == NodeType.EnemyOutpost || def.type == NodeType.RivalHive;

            if (isCombatTarget)
            {
                if (!col.isMotherHive)
                {
                    CreateInfoRow("Tổ Con chỉ cung cấp tài nguyên & hỗ trợ thủ nhà — không mang quân đi đánh!");
                    CreateRowButton(sheetContent, "Chuyển Sang Tổ Mẹ Để Xuất Quân", icons.iconNavHive, BeeKingTheme.AccentAmber, () =>
                    {
                        PlayTap();
                        game.SelectColony(NodeId.MotherHive);
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                    return;
                }

                // Clamp selected counts cleanly to free pool (NO 8-bee ceiling! Workers & Wounded EXCLUDED from attack!)
                int fG = game.Sim.FreeGuards(col);
                int fV = game.Sim.FreeVenomSpitters(col);
                int fT = game.Sim.FreeArmorTanks(col);
                int fA = game.Sim.FreeWindAssassins(col);
                int fM = game.Sim.FreePollenMages(col);
                dispGuards = Mathf.Clamp(dispGuards, 0, fG);
                dispSpitters = Mathf.Clamp(dispSpitters, 0, fV);
                dispTanks = Mathf.Clamp(dispTanks, 0, fT);
                dispAssassins = Mathf.Clamp(dispAssassins, 0, fA);
                dispMages = Mathf.Clamp(dispMages, 0, fM);
                if (dispGuards + dispSpitters + dispTanks + dispAssassins + dispMages == 0 && fG + fV + fT + fA + fM > 0)
                {
                    dispGuards = fG; dispSpitters = fV; dispTanks = fT; dispAssassins = fA; dispMages = fM;
                }

                int selTotal = dispGuards + dispSpitters + dispTanks + dispAssassins + dispMages;
                int selPower = game.Sim.EstimateSquadPower(col, dispGuards, dispSpitters, dispTanks, dispAssassins, dispMages);
                string vsLine = (node != null && node.strongholdActive)
                    ? $" · Lực đội: ~{selPower} vs Ổ C{shLv}: ~{shPow}"
                    : "";
                CreateInfoRow($"Quân sẵn sàng: {game.Sim.FreeTotalCombatBees(col)}/{col.TotalCombatBees}{vsLine}{(col.TotalWounded > 0 ? $" · Trị thương: {col.TotalWounded}" : "")}");

                CreateStepperRow($"Vệ Binh ({fG}/{col.guards}): {dispGuards}", fG, dispGuards, true, v => { dispGuards = v; RebuildContextSheet(); });
                CreateStepperRow($"Nhổ Độc ({fV}/{col.venomSpitters}): {dispSpitters}", fV, dispSpitters, true, v => { dispSpitters = v; RebuildContextSheet(); });

                if (game.Sim.IsRoleUnlocked(BeeRole.ArmorTank) || col.armorTanks > 0)
                    CreateStepperRow($"Thiết Giáp ({fT}/{col.armorTanks}): {dispTanks}", fT, dispTanks, true, v => { dispTanks = v; RebuildContextSheet(); });
                if (game.Sim.IsRoleUnlocked(BeeRole.WindAssassin) || col.windAssassins > 0)
                    CreateStepperRow($"Sát Thủ Gió ({fA}/{col.windAssassins}): {dispAssassins}", fA, dispAssassins, true, v => { dispAssassins = v; RebuildContextSheet(); });
                if (game.Sim.IsRoleUnlocked(BeeRole.PollenMage) || col.pollenMages > 0)
                    CreateStepperRow($"Pháp Sư Phấn ({fM}/{col.pollenMages}): {dispMages}", fM, dispMages, true, v => { dispMages = v; RebuildContextSheet(); });

                CreateRowButton(sheetContent, $"Chọn Tất Cả ({game.Sim.FreeTotalCombatBees(col)} quân)", icons.iconCmdReinforce ? icons.iconCmdReinforce : icons.iconGuard, BeeKingTheme.ElevatedSlot, () =>
                {
                    PlayAdjust();
                    dispGuards = fG; dispSpitters = fV; dispTanks = fT; dispAssassins = fA; dispMages = fM;
                    RebuildContextSheet();
                });

                if (node != null && node.strongholdActive)
                {
                    CreateRichActionCard(sheetContent, $"TẤN CÔNG ({selTotal} QUÂN)",
                        "", "Xuất Quân",
                        icons.iconBattle ? icons.iconBattle : icons.iconHazardBoss, BeeKingTheme.HazardCrimson, () =>
                    {
                        if (selTotal <= 0) { PlayInvalid(); ShowToast("Hãy chọn ít nhất 1 chiến binh để tấn công!"); return; }
                        string err = game.Sim.DispatchSquad(col.colonyId, nodeId, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, dispGuards, false, dispSpecialist, dispMutation, dispWestBypass, false, "Đội Công Thành", dispSpitters, dispTanks, dispAssassins, dispMages);
                        if (err != null) { PlayInvalid(); ShowToast(err); return; }
                        PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    });
                }

                if (node != null && node.miniBossPresent)
                {
                    var qMb = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                    bool glowMb = !qMb.canClaim && qMb.highlightKey == "ATTACK_MINIBOSS";
                    CreateRichActionCard(sheetContent, $"SĂN BOSS ({selTotal} QUÂN)",
                        "", "Săn Boss",
                        icons.iconMiniBoss ? icons.iconMiniBoss : icons.iconHazardBoss, BeeKingTheme.RivalOrchid, () =>
                    {
                        if (selTotal <= 0) { PlayInvalid(); ShowToast("Hãy chọn ít nhất 1 chiến binh để săn Boss!"); return; }
                        string err = game.Sim.DispatchSquad(col.colonyId, nodeId, SquadTask.Reinforce, ResourceType.Nectar, 0, 0, dispGuards, false, dispSpecialist, dispMutation, false, false, "Đội Săn Boss", dispSpitters, dispTanks, dispAssassins, dispMages);
                        if (err != null) { PlayInvalid(); ShowToast(err); return; }
                        PlayConfirm();
                        RebuildContextSheet();
                        RefreshTopAndOverlays();
                    }, glowMb);
                }
                return;
            }

            // Peaceful Flower Patch (Workers only — NO Guard Escort!) vs Empty Hollow (Settle unlocks from Chapter 3!)
            int fW = game.Sim.FreeWorkers(col);
            dispWorkers = Mathf.Clamp(dispWorkers, 0, fW);
            bool isEmptyHollowTarget = def.type == NodeType.EmptyHollow && node != null && !node.isOwned && !node.strongholdActive;

            if (isEmptyHollowTarget)
            {
                int minSettleCh = BeeKingDefs.Rooms[RoomType.YoungQueenChamber].minChapter;
                bool canSettleSubColony = game.Sim.State.chapter >= minSettleCh || BeeKingDefs.IsSandboxMode(game.Sim.State.mode) || BeeKingDefs.IsEndlessMode(game.Sim.State.mode);
                if (!canSettleSubColony)
                {
                    CreateInfoRow($"Hốc Trống · Tách Đàn Lập Tổ Con mở từ Chương {minSettleCh}.");
                    return;
                }
                int freeCombatNow = game.Sim.FreeTotalCombatBees(col);
                int freeScoutNow = game.Sim.FreeScouts(col);
                CreateInfoRow($"Chúa Non: {col.youngQueens}/1 · Thợ: {fW}/{BeeKingDefs.SettleMinWorkers} · Trinh Sát: {freeScoutNow}/{BeeKingDefs.SettleMinScouts} · Vệ Binh: {freeCombatNow}/{BeeKingDefs.SettleMinGuards}");
                CreateInfoRow("Tổ Con (1 tầng): tự phát triển, chia sẻ tài nguyên & chi viện thủ nhà (tự trở về sau trận)!");
                var qSet = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
                bool glowSet = !qSet.canClaim && qSet.highlightKey == "SETTLE_SUBCOLONY" && col.youngQueens > 0;
                CreateRichActionCard(sheetContent, "TÁCH ĐÀN LẬP TỔ CON", "", $"{BeeKingDefs.SettleNectarCost}M+{BeeKingDefs.SettlePollenCost}P+{BeeKingDefs.SettleWaxCost}S",
                    icons.iconYoungQueen, col.youngQueens > 0 ? BeeKingTheme.AccentAmber : BeeKingTheme.ElevatedSlot, () =>
                {
                    string err = game.Sim.QuickSettleSubColony(col.colonyId, nodeId);
                    if (err != null) { PlayInvalid(); ShowToast(err); } else PlayConfirm();
                    RebuildContextSheet();
                    RefreshTopAndOverlays();
                }, glowSet);
                if (col.youngQueens <= 0)
                {
                    CreateRowButton(sheetContent, "Về Tổ Xây / Ấp Chúa Non Ngay", icons.iconNavHive, BeeKingTheme.MossSafe, () =>
                    {
                        PlayTap();
                        game.SetViewMode(ViewMode.Hive);
                        if (col.TryFindRoomLocation(RoomType.YoungQueenChamber, out int yt, out int yc))
                            game.HiveView.SelectTierAndCell(yt, yc);
                        RebuildContextSheet();
                    });
                }
                return;
            }

            // Pure Worker Foraging (ZERO Guard Escort!)
            if (dispWorkers == 0 && fW > 0) dispWorkers = Mathf.Min(3, fW);
            CreateStepperRow($"Ong Thợ ({fW}/{col.workers}): {dispWorkers}", fW, dispWorkers, true, v => { dispWorkers = v; RebuildContextSheet(); });

            if (def.type == NodeType.FlowerPatch || def.type == NodeType.AllyHive || def.type == NodeType.SharedDepot)
            {
                CreateRowButton(sheetContent, $"Thu hoạch: {(dispCargo == ResourceType.Nectar ? "Mật Hoa" : "Phấn Hoa")} (Chạm đổi)", dispCargo == ResourceType.Nectar ? icons.iconNectar : icons.iconPollen, BeeKingTheme.CardSurface, () =>
                {
                    PlayTap(); dispCargo = dispCargo == ResourceType.Nectar ? ResourceType.Pollen : ResourceType.Nectar; RebuildContextSheet();
                });
            }

            var qFor = game?.Campaign != null ? game.Campaign.GetCurrentQuestTarget() : default;
            bool glowFor = !qFor.canClaim && qFor.highlightKey == "FORAGE_NECTAR" && nodeId == qFor.targetNode;
            CreateRowButton(sheetContent, $"THU {(dispCargo == ResourceType.Nectar ? "MẬT HOA" : "PHẤN HOA")} ({dispWorkers} Thợ)", icons.iconNavValley, BeeKingTheme.AccentAmber, () =>
            {
                string err = game.Sim.DispatchSquad(col.colonyId, nodeId, SquadTask.Forage, dispCargo, dispWorkers, 0, 0, false, dispSpecialist, dispMutation, dispWestBypass, false, null, 0);
                ShowToast(err ?? "Đã xuất phát!"); RebuildContextSheet();
            }, glowFor);
        }

        string OrderTitle(OrderType o) => o switch
        {
            OrderType.Worker => "2 Ong Thợ",
            OrderType.Scout => "1 Trinh Sát",
            OrderType.Guard => "2 Vệ Binh",
            OrderType.VenomSpitter => "2 Ong Nhổ Độc",
            OrderType.ArmorTank => "1 Ong Thiết Giáp",
            OrderType.WindAssassin => "2 Ong Sát Thủ Gió",
            OrderType.PollenMage => "1 Ong Pháp Sư Phấn",
            OrderType.Larva => "2 Ấu Trùng Đa Năng",
            OrderType.YoungQueen => "1 Chúa Non",
            OrderType.WaxPress => "Ép 2 Sáp",
            OrderType.QueenUpgrade => "Nâng Buồng Chúa",
            _ => o.ToString()
        };

        void CreateInfoRow(string text)
        {
            var go = new GameObject("InfoRow", typeof(RectTransform), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(sheetContent, false);
            var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = 36f; le.preferredHeight = 40f; le.flexibleHeight = 0f;
            var lbl = CreateLabel(go.transform, text, 16, FontStyles.Normal, BeeKingTheme.TextSecondary, TextAlignmentOptions.Left);
            lbl.raycastTarget = false;
            var rt = lbl.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6, 2); rt.offsetMax = new Vector2(-6, -2);
            dynamicControls.Add(go);
        }

        void CreateStepperRow(string label, int maxAvail, int current, bool uncapped, Action<int> onChanged)
        {
            var row = new GameObject("StepperRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            row.transform.SetParent(sheetContent, false);
            var le = row.GetComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = 46f; le.preferredHeight = 46f; le.flexibleHeight = 0f;
            var hl = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hl.spacing = 6f; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;

            var lbl = CreateLabel(row.transform, label, 16, FontStyles.Bold, BeeKingTheme.TextPrimary, TextAlignmentOptions.Left);
            lbl.raycastTarget = false;
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            int cap = uncapped ? Mathf.Max(0, maxAvail) : Mathf.Min(game.ActiveColony.MaxSquadSize, maxAvail);
            AddMiniBtn(row.transform, "−", () => { PlayAdjust(); onChanged(Mathf.Max(0, current - 1)); });
            AddMiniBtn(row.transform, "+", () => { PlayAdjust(); onChanged(Mathf.Min(cap, current + 1)); });
            AddMiniBtn(row.transform, "Tất", () => { PlayAdjust(); onChanged(cap); });
            dynamicControls.Add(row);
        }

        void AddMiniBtn(Transform parent, string txt, Action click)
        {
            var go = new GameObject("Btn_" + txt, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
            le.minWidth = 46f; le.preferredWidth = 46f; le.minHeight = 40f; le.preferredHeight = 40f;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = icons.frameGoldButton; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = BeeKingTheme.ElevatedSlot;
            go.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => click?.Invoke());
            var lbl = CreateLabel(go.transform, txt, 16, FontStyles.Bold, BeeKingTheme.TextPrimary, TextAlignmentOptions.Center);
            lbl.raycastTarget = false;
            var rt = lbl.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        }

        void ApplyStaticGuideGlows(QuestNavigationTarget q)
        {
            bool allowGuide = game?.Sim?.State != null
                && game.Sim.State.mode == GameMode.Campaign
                && !string.IsNullOrEmpty(q.questId)
                && !q.questId.StartsWith("FREE_")
                && !(titleModal && titleModal.activeSelf);

            bool claimNow = allowGuide && q.canClaim;
            string hk = (allowGuide && !q.canClaim) ? (q.highlightKey ?? "") : "";
            bool inHive = game != null && game.CurrentView == ViewMode.Hive;
            bool inMap = game != null && game.CurrentView == ViewMode.WorldMap;
            bool mutOpen = mutationModal && mutationModal.activeSelf;

            SetGuideGlow(btnQuestAction, claimNow);
            SetGuideGlow(btnNavValley, !claimNow && !q.inHiveView && !q.openMutationModal && !inMap && !string.IsNullOrEmpty(hk));
            SetGuideGlow(btnNavHive, !claimNow && q.inHiveView && !q.openMutationModal && !inHive && !string.IsNullOrEmpty(hk));
            SetGuideGlow(btnPendingLarvae, hk == "BTN_LARVAE");
            SetGuideGlow(btnQuickAutoForage, hk == "BTN_AUTO_FORAGE");
            SetGuideGlow(btnQuickScout, hk == "SCOUT_FOG");
            SetGuideGlow(btnNavMutation, hk == "UNLOCK_MUTATION" && !mutOpen);
            SetGuideGlow(btnMutTabMilitary, hk == "UNLOCK_MUTATION" && mutOpen && mutTabDevelopment);
            SetGuideGlow(btnMutUnlock, hk == "UNLOCK_MUTATION" && mutOpen && !mutTabDevelopment);
            SetGuideGlow(btnTier2, hk == "BTN_TIER2" && inHive);
        }

        void SetGuideGlow(Component target, bool active)
        {
            if (!target) return;
            var tr = target.transform.Find("GuideGlowFrame");
            if (!active)
            {
                if (tr) tr.gameObject.SetActive(false);
                return;
            }
            if (!tr)
            {
                var frame = new GameObject("GuideGlowFrame", typeof(RectTransform), typeof(UnityEngine.UI.LayoutElement));
                frame.transform.SetParent(target.transform, false);
                frame.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                var frt = frame.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
                frt.offsetMin = new Vector2(-4f, -4f); frt.offsetMax = new Vector2(4f, 4f);

                void AddEdge(string nm, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
                {
                    var e = new GameObject(nm, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    e.transform.SetParent(frame.transform, false);
                    var ert = e.GetComponent<RectTransform>();
                    ert.anchorMin = aMin; ert.anchorMax = aMax; ert.offsetMin = oMin; ert.offsetMax = oMax;
                    var img = e.GetComponent<UnityEngine.UI.Image>();
                    img.color = new Color(0.16f, 1.0f, 0.45f, 0.96f);
                    img.raycastTarget = false;
                    activeGuideGlowImages.Add(img);
                }
                AddEdge("Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4f), Vector2.zero);
                AddEdge("Bottom", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 4f));
                AddEdge("Left", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4f, 0));
                AddEdge("Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-4f, 0), Vector2.zero);
                tr = frame.transform;
            }
            tr.gameObject.SetActive(true);
            tr.SetAsLastSibling();
        }

        static readonly Regex rxCostToken = new Regex(@"(\d+)\s*(Mật|Phấn|Sáp|Dấu|M|P|S|D|s)\b", RegexOptions.Compiled);

        bool TryBuildInlineCostRow(Transform parent, string costText, float heightPx)
        {
            if (string.IsNullOrEmpty(costText) || icons == null) return false;
            var matches = rxCostToken.Matches(costText);
            if (matches.Count == 0) return false;
            var row = new GameObject("CostIconRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            row.transform.SetParent(parent, false);
            var rLe = row.GetComponent<UnityEngine.UI.LayoutElement>();
            rLe.minHeight = heightPx; rLe.preferredHeight = heightPx; rLe.flexibleHeight = 0f;
            var hl = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            return PopulateCostChips(row.transform, matches, 18f, 14f);
        }

        bool PopulateCostChips(Transform container, MatchCollection matches, float iconPx, float fontSize)
        {
            int added = 0;
            foreach (Match m in matches)
            {
                string num = m.Groups[1].Value;
                string unit = m.Groups[2].Value;
                Sprite sp = null;
                Color col = BeeKingTheme.PollenSaffron;
                if (unit == "M" || unit == "Mật") { sp = icons.iconNectar; col = BeeKingTheme.NectarGold; }
                else if (unit == "P" || unit == "Phấn") { sp = icons.iconPollen; col = BeeKingTheme.PollenSaffron; }
                else if (unit == "S" || unit == "Sáp") { sp = icons.iconWax; col = BeeKingTheme.BeeswaxCream; }
                else if (unit == "D" || unit == "Dấu") { sp = icons.iconMark; col = BeeKingTheme.AdaptationJade; }
                else if (unit == "s") { continue; } // keep timer clean/omitted on compact chips!

                if (sp == null) continue;
                var chip = new GameObject("Chip_" + unit, typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
                chip.transform.SetParent(container, false);
                var chl = chip.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                chl.spacing = 2f; chl.childAlignment = TextAnchor.MiddleCenter;
                chl.childControlWidth = true; chl.childControlHeight = true; chl.childForceExpandWidth = false; chl.childForceExpandHeight = false;

                var numLbl = CreateLabel(chip.transform, num, fontSize, FontStyles.Bold, col, TextAlignmentOptions.Right);
                numLbl.textWrappingMode = TextWrappingModes.NoWrap;
                numLbl.raycastTarget = false;
                var nLe = numLbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                nLe.minWidth = Mathf.Max(14f, num.Length * 9f); nLe.preferredWidth = nLe.minWidth;

                var icGo = new GameObject("ResIc", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                icGo.transform.SetParent(chip.transform, false);
                var ile = icGo.GetComponent<UnityEngine.UI.LayoutElement>();
                ile.minWidth = iconPx; ile.preferredWidth = iconPx; ile.minHeight = iconPx; ile.preferredHeight = iconPx;
                var iImg = icGo.GetComponent<UnityEngine.UI.Image>();
                iImg.sprite = sp; iImg.preserveAspect = true; iImg.raycastTarget = false;
                added++;
            }
            return added > 0;
        }

        void CreateRichActionCard(Transform parent, string title, string subtitle, string badge, Sprite icon, Color bgColor, Action onClick, bool greenGlow = false)
        {
            bool compactDrawer = parent == sheetContent;
            bool showSub = !compactDrawer && !string.IsNullOrEmpty(subtitle);
            var go = new GameObject("RichActionCard", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = showSub ? 64f : 52f; le.preferredHeight = showSub ? 68f : 56f; le.flexibleHeight = 0f;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            bool isAmber = bgColor == BeeKingTheme.AccentAmber;
            bool isMoss = bgColor == BeeKingTheme.MossSafe;
            img.sprite = isAmber ? icons.frameGoldButton : (isMoss && icons.frameMossButton ? icons.frameMossButton : icons.frameAmberCard);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = (isAmber || (isMoss && icons.frameMossButton)) ? Color.white : bgColor;

            var hl = go.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hl.padding = new RectOffset(10, 10, 6, 6); hl.spacing = 8f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.08f, 1.08f, 1.08f, 1f), new Color(0.86f, 0.86f, 0.86f, 1f), BeeKingTheme.AccentDisabled);
            btn.onClick.AddListener(() => onClick?.Invoke());
            go.AddComponent<ButtonJuicePop>();

            if (icon)
            {
                var icGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                icGo.transform.SetParent(go.transform, false);
                var icLe = icGo.GetComponent<UnityEngine.UI.LayoutElement>();
                icLe.minWidth = 34f; icLe.minHeight = 34f; icLe.preferredWidth = 34f; icLe.preferredHeight = 34f;
                var icImg = icGo.GetComponent<UnityEngine.UI.Image>(); icImg.sprite = icon; icImg.preserveAspect = true; icImg.raycastTarget = false;
            }

            var txtCol = new GameObject("TextCol", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            txtCol.transform.SetParent(go.transform, false);
            txtCol.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            var vl = txtCol.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.spacing = 1f; vl.childAlignment = TextAnchor.MiddleLeft; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;

            Color tCol = isAmber ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            Color sCol = isAmber ? new Color(0.22f, 0.14f, 0.06f, 1f) : BeeKingTheme.TextSecondary;
            var lblT = CreateLabel(txtCol.transform, title, showSub ? 15 : 16, FontStyles.Bold, tCol, TextAlignmentOptions.Left);
            lblT.enableAutoSizing = true; lblT.fontSizeMin = 12; lblT.fontSizeMax = showSub ? 15 : 16;
            lblT.raycastTarget = false;
            if (showSub)
            {
                var lblS = CreateLabel(txtCol.transform, subtitle, 12, FontStyles.Normal, sCol, TextAlignmentOptions.Left);
                lblS.raycastTarget = false;
            }

            if (!string.IsNullOrEmpty(badge))
            {
                var matches = icons != null ? rxCostToken.Matches(badge) : null;
                bool hasResTokens = matches != null && matches.Cast<Match>().Any(m => m.Groups[2].Value != "s");

                var bGo = new GameObject("Badge", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                bGo.transform.SetParent(go.transform, false);
                var bImg = bGo.GetComponent<UnityEngine.UI.Image>();
                bImg.sprite = icons.frameAmberCard;
                bImg.type = UnityEngine.UI.Image.Type.Sliced;
                bImg.color = isAmber ? new Color(0.16f, 0.10f, 0.05f, 0.90f) : new Color(0.08f, 0.06f, 0.04f, 0.86f);
                bImg.raycastTarget = false;
                var bLe = bGo.GetComponent<UnityEngine.UI.LayoutElement>();
                bLe.minHeight = 32f; bLe.preferredHeight = 32f;

                if (hasResTokens)
                {
                    var bhl = bGo.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                    bhl.padding = new RectOffset(8, 8, 3, 3); bhl.spacing = 6f; bhl.childAlignment = TextAnchor.MiddleCenter;
                    bhl.childControlWidth = true; bhl.childControlHeight = true; bhl.childForceExpandWidth = false; bhl.childForceExpandHeight = false;
                    PopulateCostChips(bGo.transform, matches, 20f, 14f);
                    int chipCount = matches.Cast<Match>().Count(m => m.Groups[2].Value != "s");
                    float chipW = Mathf.Clamp(chipCount * 46f + 16f, 62f, 210f);
                    bLe.minWidth = chipW; bLe.preferredWidth = chipW;
                }
                else
                {
                    float dynW = Mathf.Clamp(badge.Length * 7.2f + 20f, 88f, 160f);
                    bLe.minWidth = dynW; bLe.preferredWidth = dynW;
                    var bLbl = CreateLabel(bGo.transform, badge, 12, FontStyles.Bold, BeeKingTheme.PollenSaffron, TextAlignmentOptions.Center);
                    bLbl.enableAutoSizing = true; bLbl.fontSizeMin = 9; bLbl.fontSizeMax = 12;
                    bLbl.raycastTarget = false;
                    var brt = bLbl.GetComponent<RectTransform>();
                    brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
                    brt.offsetMin = new Vector2(6f, 2f); brt.offsetMax = new Vector2(-6f, -2f);
                }
            }
            if (greenGlow) SetGuideGlow(go.transform, true);
            if (parent == sheetContent) dynamicControls.Add(go);
        }

        void CreateRowButton(Transform parent, string text, Sprite icon, Color bgColor, Action onClick, bool greenGlow = false)
        {
            var go = new GameObject("ActionBtn", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = 50f; le.preferredHeight = 54f; le.flexibleHeight = 0f;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = icons.frameGoldButton; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = bgColor;

            var hl = go.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hl.padding = new RectOffset(10, 10, 6, 6); hl.spacing = 8f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            BeeKingTheme.ApplyButtonColors(btn, Color.white, new Color(1.1f, 1.1f, 1.1f, 1f), new Color(0.85f, 0.85f, 0.85f, 1f), BeeKingTheme.AccentDisabled);
            btn.onClick.AddListener(() => onClick?.Invoke());

            if (icon)
            {
                var icGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                icGo.transform.SetParent(go.transform, false);
                var icLe = icGo.GetComponent<UnityEngine.UI.LayoutElement>();
                icLe.minWidth = 32f; icLe.minHeight = 32f; icLe.preferredWidth = 32f; icLe.preferredHeight = 32f;
                var icImg = icGo.GetComponent<UnityEngine.UI.Image>(); icImg.sprite = icon; icImg.preserveAspect = true; icImg.raycastTarget = false;
            }

            Color txtColor = bgColor == BeeKingTheme.AccentAmber ? BeeKingTheme.PanelChitin : BeeKingTheme.TextPrimary;
            var lbl = CreateLabel(go.transform, text, 17, FontStyles.Bold, txtColor, TextAlignmentOptions.Left);
            lbl.raycastTarget = false;
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            if (greenGlow) SetGuideGlow(go.transform, true);
            if (parent == sheetContent) dynamicControls.Add(go);
        }

        public TextMeshProUGUI CreateLabel(Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = style == FontStyles.Bold && icons && icons.fontBold ? icons.fontBold : (icons && icons.fontRegular ? icons.fontRegular : TMP_Settings.defaultFontAsset);
            if (tmp.font && tmp.font.material) tmp.fontSharedMaterial = tmp.font.material;
            tmp.text = text; tmp.fontSize = size; tmp.fontStyle = style; tmp.color = color; tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }
    }
}
