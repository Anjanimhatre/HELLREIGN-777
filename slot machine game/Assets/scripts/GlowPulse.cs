using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Makes an Image glow: its opacity breathes up and down, and it swells slightly in height.
    /// Add it to the golden winning-row strips (PaylineTop, PaylineMiddle, PaylineBottom) so they
    /// pulse while they are shown. It starts every time the object is switched on.
    /// </summary>
    public class GlowPulse : MonoBehaviour
    {
        [Tooltip("Pulses per second, roughly.")]
        [SerializeField] private float speed = 4f;
        [Tooltip("Lowest opacity during the pulse, as a share of the normal opacity.")]
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.55f;
        [Tooltip("How much the height grows at the peak (0.05 = 5%). The width never changes.")]
        [SerializeField, Range(0f, 0.3f)] private float heightSwell = 0.06f;

        private Graphic graphic;
        private Vector3 baseScale;
        private float baseAlpha = 1f;
        private float time;

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
            baseScale = transform.localScale;
            if (graphic != null) baseAlpha = graphic.color.a;
        }

        private void OnEnable()
        {
            time = 0f;
        }

        private void Update()
        {
            time += Time.deltaTime * speed;
            float pulse = 0.5f + 0.5f * Mathf.Sin(time);

            if (graphic != null)
            {
                Color color = graphic.color;
                color.a = Mathf.Lerp(minAlpha * baseAlpha, baseAlpha, pulse);
                graphic.color = color;
            }

            transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + heightSwell * pulse), baseScale.z);
        }

        private void OnDisable()
        {
            // Put everything back so the next time it is shown it starts clean.
            transform.localScale = baseScale;
            if (graphic != null)
            {
                Color color = graphic.color;
                color.a = baseAlpha;
                graphic.color = color;
            }
        }
    }
}
