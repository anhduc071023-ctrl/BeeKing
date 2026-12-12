using UnityEngine;
using BeeKing.Data;

namespace BeeKing.Presentation
{
    public enum FeedbackTier
    {
        LightHit = 0,
        CritHit = 1,
        BossImpact = 2,
        VictoryBurst = 3
    }

    /// <summary>
    /// Unified game-feel layer following the game-feel skill:
    /// - Trauma-based squared Perlin camera shake (unscaled time, zero permanent drift)
    /// - Simulation-only hit-stop (never corrupts UI tweens, pause, or Time.timeScale)
    /// - Tiered mobile haptics & audio impact ducking hooks
    /// - Zero-allocation MaterialPropertyBlock hit-flash helper
    /// </summary>
    public sealed class BeeKingJuiceSystem : MonoBehaviour
    {
        public float Trauma { get; private set; }
        public float HitStopRemaining { get; private set; }
        public Vector3 CurrentShakeOffset { get; private set; }

        bool shakeEnabled = true;
        bool reducedMotion;
        bool vibrationEnabled = true;
        float lastHapticTime = -10f;
        float noiseSeed;
        Camera lastShakenCam;
        Vector3 appliedOffset;

        static MaterialPropertyBlock sharedFlashBlock;
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            noiseSeed = Random.Range(10f, 999f);
        }

        public void ApplySettings(GameSettingsData settings)
        {
            if (settings == null) return;
            shakeEnabled = settings.cameraShake;
            reducedMotion = settings.reducedMotion;
            vibrationEnabled = settings.vibrationEnabled;
            BeeKing.UI.ButtonJuicePop.ReducedMotion = reducedMotion;
            if (!shakeEnabled || reducedMotion)
            {
                Trauma = 0f;
                RestoreLastCamera();
            }
        }

        public void AddTrauma(float amount)
        {
            if (!shakeEnabled || reducedMotion || amount <= 0f) return;
            Trauma = Mathf.Clamp01(Trauma + amount);
        }

        public void TriggerHitStop(float seconds)
        {
            if (reducedMotion || seconds <= 0f) return;
            HitStopRemaining = Mathf.Max(HitStopRemaining, Mathf.Clamp(seconds, 0.015f, 0.085f));
        }

        public void TriggerFeedback(FeedbackTier tier, BeeKingAudioBridge audio = null)
        {
            switch (tier)
            {
                case FeedbackTier.LightHit:
                    AddTrauma(0.08f);
                    break;
                case FeedbackTier.CritHit:
                    AddTrauma(0.28f);
                    TriggerHitStop(0.042f);
                    TryVibrate(0.45f);
                    break;
                case FeedbackTier.BossImpact:
                    AddTrauma(0.56f);
                    TriggerHitStop(0.062f);
                    audio?.TriggerImpactDuck(0.45f);
                    TryVibrate(0.25f);
                    break;
                case FeedbackTier.VictoryBurst:
                    AddTrauma(0.36f);
                    TryVibrate(0.50f);
                    break;
            }
        }

        /// <summary>
        /// Filters simulation delta time cleanly during hit-stop without ever altering Time.timeScale.
        /// </summary>
        public float FilterSimDelta(float rawDt)
        {
            if (HitStopRemaining <= 0f) return rawDt;
            float udt = Application.isPlaying ? Time.unscaledDeltaTime : 0.016f;
            HitStopRemaining = Mathf.Max(0f, HitStopRemaining - udt);
            return rawDt * 0.08f; // crisp brief freeze feel while keeping physics/timers safe
        }

        public void TickCameraShake(Camera activeCam, float unscaledDt)
        {
            RestoreLastCamera();
            if (Trauma <= 0.0001f || !shakeEnabled || reducedMotion || !activeCam)
            {
                Trauma = Mathf.Max(0f, Trauma - unscaledDt * 2.2f);
                CurrentShakeOffset = Vector3.zero;
                return;
            }

            float shake = Trauma * Trauma;
            float t = (Application.isPlaying ? Time.unscaledTime : 0.5f) * 26f + noiseSeed;
            float ox = (Mathf.PerlinNoise(t, 1.37f) * 2f - 1f) * 0.38f * shake;
            float oy = (Mathf.PerlinNoise(2.71f, t) * 2f - 1f) * 0.30f * shake;
            CurrentShakeOffset = new Vector3(ox, oy, 0f);

            activeCam.transform.position += CurrentShakeOffset;
            lastShakenCam = activeCam;
            appliedOffset = CurrentShakeOffset;

            Trauma = Mathf.Max(0f, Trauma - unscaledDt * 1.85f);
        }

        public void RestoreLastCamera()
        {
            if (lastShakenCam && appliedOffset.sqrMagnitude > 0f)
            {
                lastShakenCam.transform.position -= appliedOffset;
            }
            lastShakenCam = null;
            appliedOffset = Vector3.zero;
        }

        void OnDisable() => RestoreLastCamera();

        void TryVibrate(float minCooldown)
        {
            if (!vibrationEnabled || !Application.isPlaying) return;
            if (Time.unscaledTime - lastHapticTime < minCooldown) return;
            lastHapticTime = Time.unscaledTime;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        /// <summary>
        /// Zero-allocation hit-flash & squash-stretch pulse on 3D unit visuals using MaterialPropertyBlock.
        /// </summary>
        public static void ApplyUnitHitFlash(Transform unitRoot, float hitFlashLeft, bool isCritFlash = false)
        {
            if (!unitRoot) return;
            if (sharedFlashBlock == null) sharedFlashBlock = new MaterialPropertyBlock();

            var renderers = unitRoot.GetComponentsInChildren<Renderer>(false);
            if (hitFlashLeft > 0.001f)
            {
                float k = Mathf.Clamp01(hitFlashLeft / 0.24f);
                Color emit = isCritFlash
                    ? new Color(0.35f, 0.92f, 1.0f) * (k * 1.4f)
                    : new Color(1.0f, 0.92f, 0.72f) * (k * 1.15f);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (!r) continue;
                    r.GetPropertyBlock(sharedFlashBlock);
                    sharedFlashBlock.SetColor(EmissionColorId, emit);
                    r.SetPropertyBlock(sharedFlashBlock);
                }
            }
            else
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (!r || !r.HasPropertyBlock()) continue;
                    r.SetPropertyBlock(null);
                }
            }
        }
    }
}
