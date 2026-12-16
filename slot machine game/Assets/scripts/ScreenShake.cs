using System.Collections;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Shakes the object it is on (used on the "MachineRoot" that holds the whole machine)
    /// to make big wins feel powerful.
    /// </summary>
    public class ScreenShake : MonoBehaviour
    {
        private RectTransform rect;
        private Vector2 homePosition;
        private Coroutine routine;

        private void Awake()
        {
            rect = (RectTransform)transform;
            homePosition = rect.anchoredPosition;
        }

        public void Shake(float duration = 0.5f, float magnitude = 12f)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShakeRoutine(duration, magnitude));
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float fadeOut = 1f - elapsed / duration; // shake gets weaker over time
                rect.anchoredPosition = homePosition + Random.insideUnitCircle * magnitude * fadeOut;
                yield return null;
            }

            rect.anchoredPosition = homePosition;
            routine = null;
        }

        private void OnDisable()
        {
            if (rect != null) rect.anchoredPosition = homePosition;
            routine = null;
        }
    }
}
