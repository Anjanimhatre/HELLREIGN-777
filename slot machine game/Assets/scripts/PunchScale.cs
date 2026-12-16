using System.Collections;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// A quick "pop": the object jumps bigger and wobbles back to normal size.
    /// Used on texts when their value changes. UIManager adds it automatically.
    /// </summary>
    public class PunchScale : MonoBehaviour
    {
        private Vector3 baseScale;
        private Coroutine routine;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        /// <param name="strength">0.25 = grows by 25% at the start of the pop.</param>
        public void Play(float strength = 0.25f, float duration = 0.35f)
        {
            if (routine != null) StopCoroutine(routine);
            transform.localScale = baseScale;
            routine = StartCoroutine(PunchRoutine(strength, duration));
        }

        private IEnumerator PunchRoutine(float strength, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                // Starts big, then swings smaller/bigger with fading strength, like a spring.
                float scale = 1f + strength * (1f - progress) * Mathf.Cos(progress * Mathf.PI * 3f);
                transform.localScale = baseScale * scale;
                yield return null;
            }

            transform.localScale = baseScale;
            routine = null;
        }

        private void OnDisable()
        {
            transform.localScale = baseScale;
            routine = null;
        }
    }
}
