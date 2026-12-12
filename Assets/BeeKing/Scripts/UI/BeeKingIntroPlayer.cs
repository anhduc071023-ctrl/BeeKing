using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeeKing.UI
{
    /// <summary>
    /// Full-screen native Unity 60fps cinematic intro story cutscene player.
    /// Renders all 6 HD painterly story artworks with smooth Ken Burns zoom/pan,
    /// dual-layer GPU crossfades, scene-matched floating atmosphere motes, crisp SDF Vietnamese subtitles,
    /// epic title crest reveal, and synchronized Vietnamese narration + orchestral music AudioClip.
    /// Works 100% reliably across Unity Device Simulator, Game View, Windows, Android, iOS, and WebGL
    /// without Unity VideoPlayer pause/codec/black-screen issues.
    /// </summary>
    public sealed class BeeKingIntroPlayer : MonoBehaviour
    {
        public static bool SkipInTests = false;

        struct SceneDef
        {
            public float Start;
            public float Duration;
            public float ZoomFrom;
            public float ZoomTo;
            public Vector2 PanFrom;
            public Vector2 PanTo;
            public Color MoteColor;
            public float MoteRise;
            public string Subtitle;
            public bool ShowTitleReveal;
        }

        const float CrossfadeSec = 0.55f;
        const float TotalDurationSec = 33.17f;

        static readonly SceneDef[] Scenes =
        {
            new SceneDef
            {
                Start = 0.000f, Duration = 5.885f,
                ZoomFrom = 1.02f, ZoomTo = 1.11f,
                PanFrom = new Vector2(-22f, 12f), PanTo = new Vector2(22f, -12f),
                MoteColor = new Color(1.00f, 0.88f, 0.42f, 0.72f), MoteRise = 26f,
                Subtitle = "Thuở ban sơ, Vương Quốc Mùa Hoa là khu rừng rực rỡ với dòng suối trong lành."
            },
            new SceneDef
            {
                Start = 5.335f, Duration = 5.680f,
                ZoomFrom = 1.03f, ZoomTo = 1.13f,
                PanFrom = new Vector2(24f, -12f), PanTo = new Vector2(-24f, 16f),
                MoteColor = new Color(0.56f, 0.92f, 0.34f, 0.66f), MoteRise = 36f,
                Subtitle = "Rồi nguồn nước ô nhiễm tràn về, nhuộm độc dòng sông và nhấn chìm rừng xanh."
            },
            new SceneDef
            {
                Start = 10.465f, Duration = 6.412f,
                ZoomFrom = 1.02f, ZoomTo = 1.14f,
                PanFrom = new Vector2(-24f, 12f), PanTo = new Vector2(24f, -16f),
                MoteColor = new Color(1.00f, 0.34f, 0.24f, 0.74f), MoteRise = 44f,
                Subtitle = "Côn trùng rừng già đột biến mất trí, hóa thành bầy quái hung tợn tàn phá khắp nơi."
            },
            new SceneDef
            {
                Start = 16.327f, Duration = 5.559f,
                ZoomFrom = 1.11f, ZoomTo = 1.02f,
                PanFrom = new Vector2(20f, -12f), PanTo = new Vector2(-20f, 12f),
                MoteColor = new Color(0.76f, 0.74f, 0.72f, 0.56f), MoteRise = -28f,
                Subtitle = "Cây Cổ Thụ dần héo úa, cả khu rừng hoang tàn chìm trong bóng tối."
            },
            new SceneDef
            {
                Start = 21.336f, Duration = 6.141f,
                ZoomFrom = 1.02f, ZoomTo = 1.12f,
                PanFrom = new Vector2(0f, 18f), PanTo = new Vector2(0f, -18f),
                MoteColor = new Color(0.62f, 1.00f, 0.68f, 0.78f), MoteRise = 34f,
                Subtitle = "Nhưng giữa tro tàn, một mầm non và đóa Hoa Tinh Khiết vẫn bừng sáng chờ nguồn sống."
            },
            new SceneDef
            {
                Start = 26.927f, Duration = 6.240f,
                ZoomFrom = 1.02f, ZoomTo = 1.11f,
                PanFrom = new Vector2(-18f, 20f), PanTo = new Vector2(18f, -18f),
                MoteColor = new Color(1.00f, 0.90f, 0.44f, 0.88f), MoteRise = 42f,
                Subtitle = "Thức tỉnh bởi phấn hoa, quân đoàn ong cất cánh tái sinh Vương Quốc Mùa Hoa!",
                ShowTitleReveal = true
            }
        };

        struct Mote
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 BaseNorm;
            public float Speed;
            public float Phase;
            public float Size;
        }

        GameObject overlayRoot;
        CanvasGroup overlayGroup;
        RectTransform stageRect;
        RawImage[] sceneImages;
        RectTransform[] sceneRects;
        Image topLetterbox;
        Image bottomLetterbox;
        Image subtitleBg;
        TextMeshProUGUI subtitleText;
        CanvasGroup titleRevealGroup;
        Image progressFill;
        Mote[] motes;

        AudioSource introAudio;
        Texture2D[] artworks;
        Action onFinishedCallback;

        bool isPlaying;
        bool isFadingOut;
        float elapsed;

        public bool IsPlaying => isPlaying || isFadingOut;
        float fadeTimer;
        int currentSubIdx = -1;

        public bool IsActive => isPlaying || isFadingOut;

        public bool PlayIntroIfAvailable(Canvas uiCanvas, BeeKingIcons icons, Texture2D[] introArtworks, AudioClip introAudioClip, float volume01, bool muted, Action onFinished)
        {
            onFinishedCallback = onFinished;
            if (SkipInTests || !Application.isPlaying || !uiCanvas || introArtworks == null || introArtworks.Length == 0)
            {
                onFinished?.Invoke();
                return false;
            }

            artworks = introArtworks;
            BuildOverlay(uiCanvas, icons);

            for (int i = 0; i < sceneImages.Length; i++)
            {
                var tex = artworks[Mathf.Min(i, artworks.Length - 1)];
                sceneImages[i].texture = tex;
                sceneImages[i].color = new Color(1f, 1f, 1f, i == 0 ? 1f : 0f);
                sceneImages[i].gameObject.SetActive(i == 0);
            }

            if (introAudioClip)
            {
                introAudio.Stop();
                introAudio.clip = introAudioClip;
                introAudio.mute = muted;
                introAudio.volume = Mathf.Clamp01(volume01 > 0.01f ? volume01 : 0.88f);
                introAudio.time = 0f;
                introAudio.Play();
            }

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            overlayGroup.alpha = 1f;
            if (titleRevealGroup) titleRevealGroup.alpha = 0f;
            isPlaying = true;
            isFadingOut = false;
            elapsed = 0f;
            fadeTimer = 0f;
            currentSubIdx = -1;

            EvaluateTimeline(0f);
            Debug.Log($"[BeeKingIntroPlayer] Native cinematic intro started ({artworks.Length} HD scenes, {Mathf.RoundToInt(TotalDurationSec)}s, audio={(introAudioClip ? introAudioClip.name : "none")}).");
            return true;
        }

        Sprite glowSprite;

        static Sprite CreateSoftGlowSprite()
        {
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "IntroMoteGlow", wrapMode = TextureWrapMode.Clamp };
            float half = (sz - 1) * 0.5f;
            var cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                cols[y * sz + x] = new Color(1f, 1f, 1f, a * a);
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }

        void BuildOverlay(Canvas uiCanvas, BeeKingIcons icons)
        {
            if (overlayRoot) return;

            overlayRoot = new GameObject("IntroCutsceneOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            overlayRoot.transform.SetParent(uiCanvas.transform, false);
            var rootRt = overlayRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;
            var rootBg = overlayRoot.GetComponent<Image>();
            rootBg.color = Color.black;
            rootBg.raycastTarget = true;
            overlayGroup = overlayRoot.GetComponent<CanvasGroup>();
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;

            // Clipped full-bleed cinematic stage (covers entire screen cleanly with 16:9 aspect crop/fill)
            var stageGo = new GameObject("CinematicStage", typeof(RectTransform), typeof(RectMask2D));
            stageGo.transform.SetParent(overlayRoot.transform, false);
            stageRect = stageGo.GetComponent<RectTransform>();
            stageRect.anchorMin = Vector2.zero; stageRect.anchorMax = Vector2.one;
            stageRect.offsetMin = Vector2.zero; stageRect.offsetMax = Vector2.zero;

            sceneImages = new RawImage[Scenes.Length];
            sceneRects = new RectTransform[Scenes.Length];
            for (int i = 0; i < Scenes.Length; i++)
            {
                var go = new GameObject($"IntroScene_{i}", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                go.transform.SetParent(stageRect, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<RawImage>();
                img.color = new Color(1f, 1f, 1f, 0f);
                img.raycastTarget = false;
                var arf = go.GetComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 16f / 9f;
                sceneImages[i] = img;
                sceneRects[i] = rt;
            }

            // Floating atmospheric pollen / toxic spore / ash motes
            var moteLayer = new GameObject("AtmosphereMotes", typeof(RectTransform));
            moteLayer.transform.SetParent(stageRect, false);
            var mRt = moteLayer.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero; mRt.anchorMax = Vector2.one;
            mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;

            if (!glowSprite) glowSprite = CreateSoftGlowSprite();
            motes = new Mote[28];
            var rng = new System.Random(2026);
            for (int i = 0; i < motes.Length; i++)
            {
                var mGo = new GameObject($"Mote_{i}", typeof(RectTransform), typeof(Image));
                mGo.transform.SetParent(mRt, false);
                var rt = mGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float sz = 8f + (float)rng.NextDouble() * 16f;
                rt.sizeDelta = new Vector2(sz, sz);
                var img = mGo.GetComponent<Image>();
                img.sprite = glowSprite;
                img.color = Color.clear;
                img.raycastTarget = false;
                motes[i] = new Mote
                {
                    Rect = rt,
                    Img = img,
                    BaseNorm = new Vector2((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f),
                    Speed = 0.65f + (float)rng.NextDouble() * 0.9f,
                    Phase = (float)rng.NextDouble() * Mathf.PI * 2f,
                    Size = sz
                };
            }

            // Subtle top & bottom cinema letterbox bars
            topLetterbox = CreateBand(overlayRoot.transform, "TopLetterbox", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), 54f, new Color(0.02f, 0.015f, 0.01f, 0.78f));
            bottomLetterbox = CreateBand(overlayRoot.transform, "BottomLetterbox", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), 118f, new Color(0.02f, 0.015f, 0.01f, 0.84f));

            // Center-top Title Reveal (fades in during final Scene 6)
            var titleGo = new GameObject("TitleReveal", typeof(RectTransform), typeof(CanvasGroup));
            titleGo.transform.SetParent(overlayRoot.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 0.68f); trt.anchorMax = new Vector2(0.5f, 0.68f);
            trt.sizeDelta = new Vector2(1280f, 210f);
            titleRevealGroup = titleGo.GetComponent<CanvasGroup>();
            titleRevealGroup.alpha = 0f;
            titleRevealGroup.blocksRaycasts = false;

            var tagTmp = CreateTmp(titleGo.transform, "Tagline", icons ? icons.fontBold : null, "CHIẾN THUẬT TỔ ONG 3D", 22f, new Color(0.52f, 0.95f, 0.76f, 1f), new Vector2(0f, 52f), new Vector2(960f, 40f));
            tagTmp.characterSpacing = 6f;
            var mainTitle = CreateTmp(titleGo.transform, "MainTitle", icons ? icons.fontBold : null, "VƯƠNG QUỐC MÙA HOA", 74f, new Color(1.00f, 0.86f, 0.34f, 1f), new Vector2(0f, -8f), new Vector2(1260f, 110f));
            mainTitle.outlineWidth = 0.24f;
            mainTitle.outlineColor = new Color(0.16f, 0.07f, 0.02f, 0.95f);

            // Crisp Vietnamese cinematic subtitle ribbon
            var subGo = new GameObject("SubtitleRibbon", typeof(RectTransform), typeof(Image));
            subGo.transform.SetParent(overlayRoot.transform, false);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.08f, 0f); subRt.anchorMax = new Vector2(0.84f, 0f);
            subRt.pivot = new Vector2(0.5f, 0f);
            subRt.anchoredPosition = new Vector2(0f, 18f);
            subRt.sizeDelta = new Vector2(0f, 82f);
            subtitleBg = subGo.GetComponent<Image>();
            subtitleBg.color = new Color(0.04f, 0.03f, 0.02f, 0.62f);
            subtitleBg.raycastTarget = false;

            var stGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            stGo.transform.SetParent(subGo.transform, false);
            var stRt = stGo.GetComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero; stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(24f, 6f); stRt.offsetMax = new Vector2(-24f, -6f);
            subtitleText = stGo.GetComponent<TextMeshProUGUI>();
            if (icons && icons.fontBold) subtitleText.font = icons.fontBold;
            subtitleText.fontSize = 26f;
            subtitleText.fontStyle = FontStyles.Bold;
            subtitleText.alignment = TextAlignmentOptions.Center;
            subtitleText.textWrappingMode = TextWrappingModes.Normal;
            subtitleText.color = new Color(0.99f, 0.96f, 0.88f, 1f);
            subtitleText.outlineWidth = 0.16f;
            subtitleText.outlineColor = new Color(0f, 0f, 0f, 0.9f);
            subtitleText.raycastTarget = false;

            // Thin golden progress bar along the bottom edge
            var progBg = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            progBg.transform.SetParent(overlayRoot.transform, false);
            var pbrt = progBg.GetComponent<RectTransform>();
            pbrt.anchorMin = new Vector2(0f, 0f); pbrt.anchorMax = new Vector2(1f, 0f);
            pbrt.pivot = new Vector2(0.5f, 0f);
            pbrt.anchoredPosition = Vector2.zero;
            pbrt.sizeDelta = new Vector2(0f, 5f);
            progBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            var progFillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            progFillGo.transform.SetParent(progBg.transform, false);
            var pfrt = progFillGo.GetComponent<RectTransform>();
            pfrt.anchorMin = Vector2.zero; pfrt.anchorMax = Vector2.one;
            pfrt.offsetMin = Vector2.zero; pfrt.offsetMax = Vector2.zero;
            progressFill = progFillGo.GetComponent<Image>();
            progressFill.color = new Color(1f, 0.78f, 0.24f, 0.95f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;

            // Bottom-right Skip button ("Bỏ qua >>")
            var skipGo = new GameObject("BtnSkipIntro", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(overlayRoot.transform, false);
            var srt = skipGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(1f, 0f); srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-34f, 30f);
            srt.sizeDelta = new Vector2(182f, 54f);
            var simg = skipGo.GetComponent<Image>();
            simg.color = new Color(0.12f, 0.09f, 0.05f, 0.90f);
            if (icons && icons.frameAmberCard) { simg.sprite = icons.frameAmberCard; simg.type = Image.Type.Sliced; }
            var btn = skipGo.GetComponent<Button>();
            btn.onClick.AddListener(SkipIntro);

            var lbl = CreateTmp(skipGo.transform, "Label", icons ? icons.fontBold : null, "Bỏ qua  >>", 19f, new Color(1f, 0.90f, 0.56f, 1f), Vector2.zero, new Vector2(182f, 54f));
            lbl.raycastTarget = false;

            // Dedicated AudioSource for narration + soundtrack
            introAudio = gameObject.GetComponent<AudioSource>();
            if (!introAudio) introAudio = gameObject.AddComponent<AudioSource>();
            introAudio.playOnAwake = false;
            introAudio.spatialBlend = 0f;
            introAudio.loop = false;
        }

        static Image CreateBand(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, float height, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI CreateTmp(Transform parent, string name, TMP_FontAsset font, string text, float size, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            return tmp;
        }

        void EvaluateTimeline(float t)
        {
            // Fade-in from black (first 0.55s) and gentle fade-out at end (last 0.65s)
            float globalFade = 1f;
            if (t < 0.55f) globalFade = Mathf.Clamp01(t / 0.55f);
            else if (t > TotalDurationSec - 0.65f) globalFade = Mathf.Clamp01((TotalDurationSec - t) / 0.65f);

            int primaryIdx = 0;
            Color activeMoteCol = Scenes[0].MoteColor;
            float activeRise = Scenes[0].MoteRise;

            for (int i = 0; i < Scenes.Length; i++)
            {
                var sc = Scenes[i];
                float localT = t - sc.Start;
                bool active = localT >= -0.05f && localT <= sc.Duration + 0.05f;
                if (sceneImages[i].gameObject.activeSelf != active)
                    sceneImages[i].gameObject.SetActive(active);
                if (!active) continue;

                float u = Mathf.Clamp01(localT / sc.Duration);
                float eu = u * u * (3f - 2f * u); // Smoothstep Ken Burns easing

                // Compute smooth crossfade alpha
                float a = 1f;
                if (i > 0 && localT < CrossfadeSec)
                    a = Mathf.Clamp01(localT / CrossfadeSec);
                if (i < Scenes.Length - 1)
                {
                    float nextStart = Scenes[i + 1].Start;
                    if (t > nextStart)
                        a = Mathf.Min(a, 1f - Mathf.Clamp01((t - nextStart) / CrossfadeSec));
                }

                float finalA = a * globalFade;
                sceneImages[i].color = new Color(1f, 1f, 1f, finalA);

                float scale = Mathf.Lerp(sc.ZoomFrom, sc.ZoomTo, eu);
                Vector2 pan = Vector2.Lerp(sc.PanFrom, sc.PanTo, eu);
                sceneRects[i].localScale = new Vector3(scale, scale, 1f);
                sceneRects[i].anchoredPosition = pan;

                if (a >= 0.48f)
                {
                    primaryIdx = i;
                    activeMoteCol = sc.MoteColor;
                    activeRise = sc.MoteRise;
                }
            }

            // Update Vietnamese subtitle cleanly
            if (primaryIdx != currentSubIdx)
            {
                currentSubIdx = primaryIdx;
                if (subtitleText) subtitleText.text = Scenes[primaryIdx].Subtitle;
            }
            if (subtitleText)
            {
                var sc = Scenes[primaryIdx];
                float lt = t - sc.Start;
                float subA = Mathf.Clamp01(lt / 0.35f) * Mathf.Clamp01((sc.Duration - lt) / 0.35f) * globalFade;
                subtitleText.alpha = subA;
                if (subtitleBg) subtitleBg.color = new Color(0.04f, 0.03f, 0.02f, 0.62f * subA);
            }

            // Epic Title Reveal during final scene
            if (titleRevealGroup)
            {
                var last = Scenes[Scenes.Length - 1];
                float titleStart = last.Start + 1.35f;
                float ta = t >= titleStart ? Mathf.Clamp01((t - titleStart) / 0.85f) * globalFade : 0f;
                titleRevealGroup.alpha = ta;
                float ts = Mathf.Lerp(0.92f, 1.0f, ta);
                titleRevealGroup.transform.localScale = new Vector3(ts, ts, 1f);
            }

            // Animate floating atmosphere motes
            if (motes != null && stageRect)
            {
                float halfW = Mathf.Max(480f, stageRect.rect.width * 0.5f);
                float halfH = Mathf.Max(270f, stageRect.rect.height * 0.5f);
                for (int i = 0; i < motes.Length; i++)
                {
                    var m = motes[i];
                    float driftX = Mathf.Sin(t * 0.7f * m.Speed + m.Phase) * 34f;
                    float yRaw = m.BaseNorm.y * halfH + (t * activeRise * m.Speed);
                    float yWrap = Mathf.Repeat(yRaw + halfH, halfH * 2f) - halfH;
                    m.Rect.anchoredPosition = new Vector2(m.BaseNorm.x * halfW + driftX, yWrap);
                    float pulse = 0.55f + 0.45f * Mathf.Sin(t * 2.1f * m.Speed + m.Phase);
                    var c = activeMoteCol;
                    c.a *= pulse * globalFade;
                    m.Img.color = c;
                }
            }

            if (progressFill) progressFill.fillAmount = Mathf.Clamp01(t / TotalDurationSec);
        }

        public void SkipIntro()
        {
            if (!isPlaying && !isFadingOut) return;
            BeginFadeOut();
        }

        void BeginFadeOut()
        {
            if (isFadingOut) return;
            isPlaying = false;
            isFadingOut = true;
            fadeTimer = 0f;
        }

        void FinishImmediately()
        {
            isPlaying = false;
            isFadingOut = false;
            if (introAudio && introAudio.isPlaying) introAudio.Stop();
            if (overlayRoot) overlayRoot.SetActive(false);
            var cb = onFinishedCallback;
            onFinishedCallback = null;
            cb?.Invoke();
        }

        void Update()
        {
            if (isPlaying)
            {
                if (overlayRoot) overlayRoot.transform.SetAsLastSibling();

                // Clamp per-frame delta so Unity Editor Play-Mode frame-1 startup spikes never skip the intro!
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (introAudio && introAudio.clip && introAudio.isPlaying && introAudio.time > elapsed + 0.08f && introAudio.time < elapsed + 1.5f)
                    elapsed = Mathf.Lerp(elapsed, introAudio.time, 0.35f);
                else
                    elapsed += dt;

                EvaluateTimeline(elapsed);

                if (elapsed >= TotalDurationSec)
                {
                    BeginFadeOut();
                    return;
                }

                var kb = Keyboard.current;
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    SkipIntro();
            }
            else if (isFadingOut)
            {
                fadeTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float u = Mathf.Clamp01(fadeTimer / 0.45f);
                if (overlayGroup) overlayGroup.alpha = 1f - u;
                if (introAudio && introAudio.isPlaying) introAudio.volume *= (1f - u * 0.25f);
                if (u >= 1f) FinishImmediately();
            }
        }
    }
}
