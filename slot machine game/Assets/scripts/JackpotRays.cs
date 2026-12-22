using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Slowly rotating golden light rays behind the jackpot popup.
    /// Add this to BigWinPanel. When the panel is shown, the rays are created right behind it
    /// (as a sibling, so they are drawn under the popup picture) and they fade in and out with it.
    /// The ray picture is drawn by code, so no artwork is needed.
    /// </summary>
    public class JackpotRays : MonoBehaviour
    {
        [Tooltip("Degrees per second. Negative turns the other way.")]
        [SerializeField] private float rotationSpeed = 25f;
        [Tooltip("Ray size compared with the popup (2.5 = two and a half times as big).")]
        [SerializeField] private float raysScale = 2.6f;
        [SerializeField] private Color rayColor = new Color(1f, 0.85f, 0.3f, 0.55f);

        private static Sprite raySprite;

        private GameObject raysObject;
        private RectTransform raysRect;
        private Image raysImage;
        private CanvasGroup panelGroup;

        private void OnEnable()
        {
            EnsureRays();
            raysRect.localRotation = Quaternion.identity;
            raysObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (raysObject != null) raysObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (raysObject != null) Destroy(raysObject);
        }

        private void Update()
        {
            if (raysObject == null) return;

            raysRect.Rotate(0f, 0f, -rotationSpeed * Time.deltaTime);

            // Follow the popup's fade so the rays appear and disappear together with it.
            if (panelGroup == null) panelGroup = GetComponent<CanvasGroup>();
            float fade = panelGroup != null ? panelGroup.alpha : 1f;

            Color color = rayColor;
            color.a = rayColor.a * fade;
            raysImage.color = color;
        }

        private void EnsureRays()
        {
            if (raysObject != null) return;

            RectTransform panel = (RectTransform)transform;

            raysObject = new GameObject("JackpotRays", typeof(RectTransform), typeof(Image));
            raysRect = (RectTransform)raysObject.transform;
            raysRect.SetParent(panel.parent, false);
            raysRect.SetSiblingIndex(panel.GetSiblingIndex()); // directly behind the popup

            float size = Mathf.Max(panel.rect.width, panel.rect.height) * raysScale;
            raysRect.anchorMin = new Vector2(0.5f, 0.5f);
            raysRect.anchorMax = new Vector2(0.5f, 0.5f);
            raysRect.pivot = new Vector2(0.5f, 0.5f);
            raysRect.sizeDelta = new Vector2(size, size);
            raysRect.position = panel.TransformPoint(panel.rect.center);

            raysImage = raysObject.GetComponent<Image>();
            raysImage.sprite = GetRaySprite();
            raysImage.raycastTarget = false;
            raysImage.color = new Color(rayColor.r, rayColor.g, rayColor.b, 0f);
        }

        /// <summary>White rays that fade towards the edge; the Image colour tints them.</summary>
        private static Sprite GetRaySprite()
        {
            if (raySprite != null) return raySprite;

            const int size = 256;
            const int rayCount = 14; // whole number, so the pattern joins up with no seam

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 offset = new Vector2(x, y) - center;
                    float distance = offset.magnitude / (size / 2f); // 0 centre .. 1 edge
                    float angle = Mathf.Atan2(offset.y, offset.x);

                    float wave = 0.5f + 0.5f * Mathf.Sin(angle * rayCount);
                    float ray = Mathf.SmoothStep(0.45f, 0.85f, wave);
                    float fade = Mathf.Pow(Mathf.Clamp01(1f - distance), 1.2f);

                    pixels[y * size + x] = new Color(1f, 1f, 1f, ray * fade);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            raySprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return raySprite;
        }
    }
}
