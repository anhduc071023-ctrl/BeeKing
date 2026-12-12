using UnityEngine;
using FlowerKingdom.Audio;
using BeeKing.Data;
using BeeKing.Simulation;

namespace BeeKing.Presentation
{
    public sealed class BeeKingAudioBridge : MonoBehaviour
    {
        public ColonySound colonySound;
        string currentMusic = "";
        string currentAmbience = "";
        bool beeNearPlaying;
        bool waxLoopPlaying;
        bool dialogueDuckActive;
        float impactDuckLeft;
        float currentDuckMul = 1f;
        public float CurrentMusicDuckMultiplier => currentDuckMul;

        void Awake()
        {
            if (!colonySound) colonySound = GetComponent<ColonySound>();
            if (!colonySound) colonySound = gameObject.AddComponent<ColonySound>();
        }

        public void SetDialogueDuck(bool active) => dialogueDuckActive = active;

        public void TriggerImpactDuck(float seconds = 0.40f)
        {
            impactDuckLeft = Mathf.Max(impactDuckLeft, Mathf.Clamp(seconds, 0.1f, 1.5f));
        }

        void Update()
        {
            if (!Application.isPlaying || !colonySound) return;
            float udt = Time.unscaledDeltaTime;
            if (impactDuckLeft > 0f) impactDuckLeft = Mathf.Max(0f, impactDuckLeft - udt);
            float targetDuck = impactDuckLeft > 0f ? 0.50f : (dialogueDuckActive ? 0.48f : 1f);
            float speed = targetDuck < currentDuckMul ? 10f : 3.2f;
            float nextDuck = Mathf.MoveTowards(currentDuckMul, targetDuck, udt * speed);
            if (!Mathf.Approximately(nextDuck, currentDuckMul))
            {
                currentDuckMul = nextDuck;
                colonySound.SetMusicDuckMultiplier(currentDuckMul);
            }
        }

        public void ApplySettings(GameSettingsData settings)
        {
            if (!Application.isPlaying || !colonySound || settings == null) return;
            float sfx = settings.muted ? 0f : settings.sfxVolume;
            float mus = settings.muted ? 0f : settings.musicVolume;
            colonySound.SetEffectsVolume(sfx);
            colonySound.SetMusicVolume(mus);
        }

        public void PlayCue(string id)
        {
            if (!Application.isPlaying || !colonySound || string.IsNullOrEmpty(id)) return;
            colonySound.Play(id);
        }

        public void SyncContext(BeeKingSimulation sim, bool inHiveView)
        {
            SyncContext(sim, inHiveView ? BeeKing.ViewMode.Hive : BeeKing.ViewMode.WorldMap);
        }

        public void SyncContext(BeeKingSimulation sim, BeeKing.ViewMode viewMode)
        {
            if (!Application.isPlaying || !colonySound || sim == null) return;
            var st = sim.State;
            bool inHiveView = viewMode == BeeKing.ViewMode.Hive;

            bool hasBossOrMajorCombat = viewMode == BeeKing.ViewMode.BattleArena
                || (sim.ActiveBattles != null && sim.ActiveBattles.Count > 0)
                || st.endlessWaveActive;
            foreach (var th in st.threats)
                if (th.isActive && (th.type == ThreatType.HornetBoss || th.type == ThreatType.HornetHunter || th.type == ThreatType.RivalColony))
                    hasBossOrMajorCombat = true;

            string desiredMusic = st.c6Completed ? "FlowerFestival"
                : hasBossOrMajorCombat ? "Siege"
                : (st.chapter == 1 || inHiveView) ? "MotherHollow"
                : (st.chapter == 6 ? "FlowerFestival" : "ForageTrail");

            if (desiredMusic != currentMusic)
            {
                currentMusic = desiredMusic;
                colonySound.StartLoop(desiredMusic);
            }

            bool isNightMap = !BeeKingDefs.IsSandboxMode(st.mode) && BeeKingDefs.IsNightChapter(st.chapter);
            string desiredAmb = inHiveView ? "HiveHum"
                : isNightMap ? "ForestNight"
                : (st.chapter >= 5 ? "CreekBed" : "ForestDay");
            if (desiredAmb != currentAmbience)
            {
                if (!string.IsNullOrEmpty(currentAmbience)) colonySound.StopLoop(currentAmbience);
                currentAmbience = desiredAmb;
                colonySound.StartLoop(desiredAmb);
            }

            bool anyWax = false;
            foreach (var c in st.colonies)
            {
                if (!c.isOwned) continue;
                foreach (var cell in c.cells)
                    if (cell != null && cell.room == RoomType.WaxWorkshop && cell.queue.Count > 0) anyWax = true;
            }
            if (anyWax && inHiveView && !waxLoopPlaying) { waxLoopPlaying = true; colonySound.StartLoop("WaxWorkshop"); }
            else if ((!anyWax || !inHiveView) && waxLoopPlaying) { waxLoopPlaying = false; colonySound.StopLoop("WaxWorkshop"); }

            // Mute BeeNear buzz loop during BattleArena & InsideHiveDefense so combat sounds clean without background buzz noise!
            bool anyActiveSquad = viewMode == BeeKing.ViewMode.WorldMap && st.squads.Count > 0;
            if (anyActiveSquad && !beeNearPlaying) { beeNearPlaying = true; colonySound.StartLoop("BeeNear"); }
            else if (!anyActiveSquad && beeNearPlaying) { beeNearPlaying = false; colonySound.StopLoop("BeeNear"); }
        }
    }
}
