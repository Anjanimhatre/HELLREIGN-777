using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Soft glowing fireflies that drift across the jungle background and slowly pulse.
    /// Put this on an empty object under the Canvas, directly below Background in the Hierarchy,
    /// so the fireflies float behind the machine. It stretches itself over the whole screen.
    /// The glow picture is drawn by code, so no artwork is needed.
    /// </summary>
    public class Fireflies : MonoBehaviour
    {
        [SerializeField, Range(0, 80)] private int count = 28;
        [Tooltip("Smallest and largest firefly size in canvas units.")]
        [SerializeField] private Vector2 sizeRange = new Vector2(10f, 26f);
        [SerializeField] private Color color = new Color(1f, 0.9f, 0.45f, 1f);
        [Tooltip("Top drifting speed in canvas units per second.")]
        [SerializeField] private float speed = 25f;
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.9f;

        private class Fly
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public Vector2 TargetVelocity;
            public float TurnTimer;
            public float Phase;
            public float PulseSpeed;
        }

        private static Sprite glowSprite;

        private readonly List<Fly> flies = new List<Fly>();
        private RectTransform area;
        private bool spawned;

        private void Awake()
        {
            area = transform as RectTransform;
            if (area == null)
            {
                Debug.LogError("Fireflies must be a child of the Canvas (it needs a Rect Transform).");
                enabled = false;
                return;
            }

            // Stretch over the whole parent, whatever the Inspector says.
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.pivot = new Vector2(0.5f, 0.5f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            // Wait until the canvas has a real size, then create the fireflies once.
            if (!spawned)
            {
                if (area.rect.width < 10f) return;
                Spawn();
                spawned = true;
            }

            Rect bounds = area.rect;
            const float margin = 40f;

            foreach (Fly fly in flies)
            {
                // Wander: every few seconds pick a new gentle direction and ease towards it.
                fly.TurnTimer -= Time.deltaTime;
                if (fly.TurnTimer <= 0f)
                {
                    fly.TurnTimer = Random.Range(1.5f, 4f);
                    fly.TargetVelocity = RandomVelocity();
                }
                fly.Velocity = Vector2.Lerp(fly.Velocity, fly.TargetVelocity, Time.deltaTime * 0.8f);

                Vector2 position = fly.Rect.anchoredPosition + fly.Velocity * Time.deltaTime;

                // Leaving one side brings the firefly back on the opposite side.
                if (position.x < bounds.xMin - margin) position.x = bounds.xMax + margin;
                else if (position.x > bounds.xMax + margin) position.x = bounds.xMin - margin;
                if (position.y < bounds.yMin - margin) position.y = bounds.yMax + margin;
                else if (position.y > bounds.yMax + margin) position.y = bounds.yMin - margin;
                fly.Rect.anchoredPosition = position;

                // Slow glow pulse.
                fly.Phase += fly.PulseSpeed * Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(fly.Phase);
                Color tint = color;
                tint.a = maxAlpha * (0.15f + 0.85f * pulse);
                fly.Image.color = tint;
            }
        }

        private void Spawn()
        {
            Rect bounds = area.rect;

            for (int i = 0; i < count; i++)
            {
                GameObject flyObject = new GameObject("Firefly", typeof(RectTransform), typeof(Image));
                flyObject.transform.SetParent(area, false);

                Image image = flyObject.GetComponent<Image>();
                image.sprite = GetGlowSprite();
                image.raycastTarget = false;

                RectTransform rect = (RectTransform)flyObject.transform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = Vector2.one * Random.Range(sizeRange.x, sizeRange.y);
                rect.anchoredPosition = new Vector2(
                    Random.Range(bounds.xMin, bounds.xMax),
                    Random.Range(bounds.yMin, bounds.yMax));

                Vector2 velocity = RandomVelocity();
                flies.Add(new Fly
                {
                    Rect = rect,
                    Image = image,
                    Velocity = velocity,
                    TargetVelocity = velocity,
                    TurnTimer = Random.Range(0f, 3f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    PulseSpeed = Random.Range(0.8f, 2.2f)
                });
            }
        }

        private Vector2 RandomVelocity()
        {
            return Random.insideUnitCircle.normalized * Random.Range(speed * 0.3f, speed);
        }

        /// <summary>A white soft round glow; the Image colour tints it.</summary>
        private static Sprite GetGlowSprite()
        {
            if (glowSprite != null) return glowSprite;

            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                    float alpha = Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f) * 1.4f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return glowSprite;
        }
    }
}
