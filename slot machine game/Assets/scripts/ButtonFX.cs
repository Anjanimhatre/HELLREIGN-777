using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Makes a button feel alive: it grows when the mouse is over it, shrinks when pressed,
    /// and (optionally) gently "breathes" while waiting to be clicked.
    /// UIManager adds this automatically to every button, so there is nothing to set up.
    /// </summary>
    [DisallowMultipleComponent]
    public class ButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.08f;
        [SerializeField] private float pressedScale = 0.92f;
        [SerializeField] private float smoothing = 14f;
        [SerializeField] private float pulseAmount = 0.05f;
        [SerializeField] private float pulseSpeed = 3f;

        private Button button;
        private Vector3 baseScale;
        private bool hovered;
        private bool pressed;
        private bool idlePulse;

        private void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
        }

        /// <summary>When true the button gently pulses while it is clickable and untouched.</summary>
        public void SetIdlePulse(bool pulse)
        {
            idlePulse = pulse;
        }

        private void Update()
        {
            bool clickable = button == null || button.interactable;

            float target = 1f;
            if (clickable)
            {
                if (pressed) target = pressedScale;
                else if (hovered) target = hoverScale;
                else if (idlePulse) target = 1f + pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
            }

            float blend = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target, blend);
        }

        private void OnDisable()
        {
            hovered = false;
            pressed = false;
            transform.localScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; }
    }
}
