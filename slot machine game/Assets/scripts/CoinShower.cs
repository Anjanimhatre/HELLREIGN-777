using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Rains gold coins over the screen when the player wins.
    /// Put this on any object under your Canvas (it does not need to be stretched or sorted).
    ///
    /// The coins are drawn on their own Screen Space - Overlay canvas that is created at runtime
    /// with a very high sorting order, so they always appear on top of every popup, panel and fade.
    /// The coin picture is drawn by code, so no extra artwork is needed.
    ///
    /// A part of each burst appears instantly in the upper part of the screen, so the shower is
    /// visible the moment the win happens; the rest falls in from just above the top edge.
    /// </summary>
    public class CoinShower : MonoBehaviour
    {
        [SerializeField] private float coinSize = 90f;
        [SerializeField] private float gravity = 1500f;

        [Header("Burst")]
        [Tooltip("Share of each burst that appears instantly, already in view (0 = none, 1 = all).")]
        [SerializeField, Range(0f, 1f)] private float instantShare = 0.35f;

        [Header("Draw Order")]
        [Tooltip("Sorting order of the coin canvas. Higher draws on top. Keep it above every other canvas in your game (max 32767).")]
        [SerializeField] private int sortingOrder = 30000;

        private class Coin
        {
            public RectTransform Rect;
            public Vector2 Velocity;
            public float FlipPhase;
            public float FlipSpeed;
            public float SpinSpeed;
        }

        private static Sprite coinSprite;

        private readonly List<Coin> coins = new List<Coin>();
        private GameObject overlayRoot;
        private RectTransform area;

        private void Awake()
        {
            Canvas gameCanvas = GetComponentInParent<Canvas>();
            if (gameCanvas == null)
            {
                Debug.LogError("CoinShower must be placed under the Canvas in the Hierarchy.");
                enabled = false;
                return;
            }
            gameCanvas = gameCanvas.rootCanvas;

            // A separate top-level canvas that is always drawn last. A canvas nested inside another
            // one can never be drawn above a popup that lives on a different root canvas, which is
            // why coins can end up hidden behind (or dimmed by) a big jackpot popup.
            overlayRoot = new GameObject("CoinShowerOverlay", typeof(RectTransform), typeof(Canvas));
            Canvas overlay = overlayRoot.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = sortingOrder;

            // Copy the scaling of the game canvas so the coins are the same size as the rest of the UI.
            CanvasScaler source = gameCanvas.GetComponent<CanvasScaler>();
            if (source != null)
            {
                CanvasScaler scaler = overlayRoot.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = source.uiScaleMode;
                scaler.referenceResolution = source.referenceResolution;
                scaler.screenMatchMode = source.screenMatchMode;
                scaler.matchWidthOrHeight = source.matchWidthOrHeight;
                scaler.scaleFactor = source.scaleFactor;
                scaler.referencePixelsPerUnit = source.referencePixelsPerUnit;
            }

            area = (RectTransform)overlayRoot.transform;
        }

        private void OnDestroy()
        {
            if (overlayRoot != null) Destroy(overlayRoot);
        }

        /// <summary>Spawns 'count' coins: some at once, the rest over 'spawnTime' seconds.</summary>
        public void Burst(int count, float spawnTime = 0.8f)
        {
            if (area == null) return; // not set up correctly, see the error from Awake
            StartCoroutine(SpawnRoutine(count, spawnTime));
        }

        private IEnumerator SpawnRoutine(int count, float spawnTime)
        {
            // Part of the burst appears at once, already in view, so the shower is visible immediately.
            int instant = Mathf.RoundToInt(count * instantShare);
            for (int i = 0; i < instant; i++)
            {
                SpawnCoin(true);
            }

            // The rest fall in from just above the top edge over 'spawnTime' seconds.
            int remaining = count - instant;
            float elapsed = 0f;
            int spawned = 0;

            while (spawned < remaining)
            {
                elapsed += Time.deltaTime;
                int shouldHaveSpawned = Mathf.Min(remaining, Mathf.CeilToInt(elapsed / spawnTime * remaining));
                while (spawned < shouldHaveSpawned)
                {
                    SpawnCoin(false);
                    spawned++;
                }
                yield return null;
            }
        }

        private void SpawnCoin(bool instant)
        {
            GameObject coinObject = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            coinObject.transform.SetParent(area, false);

            Image image = coinObject.GetComponent<Image>();
            image.sprite = GetCoinSprite();
            image.raycastTarget = false;
            image.color = Color.white;

            // Soft dark shadow so the coins stand out against bright backgrounds.
            Shadow shadow = coinObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(4f, -4f);

            Rect bounds = area.rect;
            float spawnY = instant
                ? Random.Range(bounds.yMax - bounds.height * 0.4f, bounds.yMax) // already in view
                : bounds.yMax + coinSize * 0.7f;                                // just above the top edge

            RectTransform rect = (RectTransform)coinObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * coinSize * Random.Range(0.7f, 1.2f);
            rect.anchoredPosition = new Vector2(Random.Range(bounds.xMin, bounds.xMax), spawnY);

            coins.Add(new Coin
            {
                Rect = rect,
                Velocity = new Vector2(Random.Range(-140f, 140f), Random.Range(-600f, -200f)),
                FlipPhase = Random.Range(0f, Mathf.PI * 2f),
                FlipSpeed = Random.Range(6f, 14f),
                SpinSpeed = Random.Range(-90f, 90f)
            });
        }

        private void Update()
        {
            if (area == null) return;
            float floor = area.rect.yMin - coinSize * 2f;

            for (int i = coins.Count - 1; i >= 0; i--)
            {
                Coin coin = coins[i];

                coin.Velocity.y -= gravity * Time.deltaTime;
                coin.Rect.anchoredPosition += coin.Velocity * Time.deltaTime;

                // Squashing the width with a cosine makes the coin look like it is flipping in the air.
                coin.FlipPhase += coin.FlipSpeed * Time.deltaTime;
                coin.Rect.localScale = new Vector3(Mathf.Cos(coin.FlipPhase), 1f, 1f);
                coin.Rect.Rotate(0f, 0f, coin.SpinSpeed * Time.deltaTime);

                if (coin.Rect.anchoredPosition.y < floor)
                {
                    Destroy(coin.Rect.gameObject);
                    coins.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Draws a gold coin into a texture the first time it is needed:
        /// dark outline, bright lit rim, a groove, and a recessed face with a ring and a shine.
        /// The dark outline keeps it readable on any background.
        /// </summary>
        private static Sprite GetCoinSprite()
        {
            if (coinSprite != null) return coinSprite;

            const int size = 128;
            // No mipmaps: they can wash out and blur a small UI sprite.
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
            Vector2 lightDir = new Vector2(-0.7f, 0.7f).normalized; // light comes from the top-left
            Vector2 highlight = center + new Vector2(-26f, 26f);

            Color outline = new Color(0.30f, 0.14f, 0.02f);
            Color groove = new Color(0.60f, 0.33f, 0.02f);
            Color lightGold = new Color(1.00f, 0.95f, 0.50f);
            Color midGold = new Color(1.00f, 0.76f, 0.10f);
            Color deepGold = new Color(0.85f, 0.48f, 0.00f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new Vector2(x, y);
                    Vector2 offset = point - center;
                    float d = offset.magnitude / (size / 2f); // 0 centre .. 1 edge
                    Vector2 dir = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector2.zero;
                    float light = 0.5f + 0.5f * Vector2.Dot(dir, lightDir); // 0 dark side .. 1 lit side

                    Color color;
                    if (d > 0.90f)
                    {
                        color = outline;                                  // dark outer outline
                    }
                    else if (d > 0.74f)
                    {
                        color = Color.Lerp(deepGold, lightGold, light);   // bright rim, lit from the top-left
                    }
                    else if (d > 0.70f)
                    {
                        color = groove;                                   // thin groove between rim and face
                    }
                    else
                    {
                        // Recessed face: brighter in the middle, with a darker ring pressed into it.
                        color = Color.Lerp(midGold, lightGold, 0.6f * (1f - d / 0.70f) + 0.2f * (1f - light));
                        if (Mathf.Abs(d - 0.42f) < 0.035f)
                        {
                            color = Color.Lerp(color, groove, 0.7f);
                        }
                    }

                    float shine = Mathf.Clamp01(1f - Vector2.Distance(point, highlight) / 30f);
                    color = Color.Lerp(color, Color.white, shine * 0.45f);

                    color.a = 1f - Mathf.SmoothStep(0.96f, 1f, d);        // soft round edge
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            coinSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return coinSprite;
        }
    }
}