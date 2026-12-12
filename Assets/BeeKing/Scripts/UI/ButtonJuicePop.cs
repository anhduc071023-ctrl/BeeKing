using UnityEngine;
using UnityEngine.EventSystems;

namespace BeeKing.UI
{
    /// <summary>
    /// Lightweight mobile-friendly button juice (eased scale punch using unscaled time).
    /// Respects ReducedMotion accessibility setting.
    /// </summary>
    public sealed class ButtonJuicePop : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public static bool ReducedMotion;

        Vector3 baseScale = Vector3.one;
        bool initialized;
        bool pressed;
        float popTimer;
        const float PopDuration = 0.16f;

        void Awake()
        {
            baseScale = transform.localScale;
            initialized = true;
        }

        void OnDisable()
        {
            pressed = false;
            popTimer = 0f;
            if (initialized) transform.localScale = baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!initialized) { baseScale = transform.localScale; initialized = true; }
            pressed = true;
            popTimer = 0f;
            if (!ReducedMotion)
                transform.localScale = baseScale * 0.93f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressed) return;
            pressed = false;
            if (!ReducedMotion)
                popTimer = PopDuration;
            else if (initialized)
                transform.localScale = baseScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!pressed) return;
            pressed = false;
            popTimer = 0f;
            if (initialized) transform.localScale = baseScale;
        }

        void Update()
        {
            if (popTimer <= 0f) return;
            popTimer = Mathf.Max(0f, popTimer - Time.unscaledDeltaTime);
            float t = 1f - (popTimer / PopDuration);
            // Ease-out back overshoot (peaks ~1.045x then settles cleanly to 1.0x)
            float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.045f * (1f - t * 0.35f);
            transform.localScale = baseScale * (popTimer <= 0f ? 1f : overshoot);
        }

        public static void AttachToAllButtons(Transform root)
        {
            if (!root) return;
            var buttons = root.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = buttons[i];
                if (b && !b.GetComponent<ButtonJuicePop>())
                    b.gameObject.AddComponent<ButtonJuicePop>();
            }
        }
    }
}
