using System.Collections;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// A short intro when the game starts: the machine fades in while it pops up to size
    /// with a little bounce. Add this to MachineRoot.
    /// It only changes the scale and a Canvas Group fade, so it does not fight the screen shake.
    /// </summary>
    public class MachineIntro : MonoBehaviour
    {
        [SerializeField] private float delay = 0.15f;
        [SerializeField] private float duration = 0.8f;
        [Tooltip("Size at the start, as a share of the normal size.")]
        [SerializeField, Range(0.3f, 1f)] private float startScale = 0.85f;

        private IEnumerator Start()
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();

            Vector3 targetScale = transform.localScale;
            group.alpha = 0f;
            transform.localScale = targetScale * startScale;

            yield return new WaitForSeconds(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                group.alpha = Mathf.Clamp01(progress * 2.5f);
                transform.localScale = targetScale * Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(progress));
                yield return null;
            }

            group.alpha = 1f;
            transform.localScale = targetScale;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
