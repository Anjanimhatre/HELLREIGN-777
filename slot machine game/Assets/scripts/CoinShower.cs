using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Rains gold coins over the screen when the player wins.
    /// Put this on an empty object stretched over the whole Canvas.
    /// The coin picture is drawn by code, so no extra artwork is needed.
    /// </summary>
    public class CoinShower : MonoBehaviour
    {
        [SerializeField] private float coinSize = 56f;
        [SerializeField] private float gravity = 1500f;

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
        private RectTransform area;

        private void Awake()
        {
            area = (RectTransform)transform;
        }

        /// <summary>Spawns 'count' coins over 'spawnTime' seconds.</summary>
        public void Burst(int count, float spawnTime = 0.8f)
        {
            StartCoroutine(SpawnRoutine(count, spawnTime));
        }

        private IEnumerator SpawnRoutine(int count, float spawnTime)
        {
            float elapsed = 0f;
            int spawned = 0;

            while (spawned < count)
            {
                elapsed += Time.deltaTime;
                int shouldHaveSpawned = Mathf.Min(count, Mathf.CeilToInt(elapsed / spawnTime * count));
                while (spawned < shouldHaveSpawned)
                {
                    SpawnCoin();
                    spawned++;
                }
                yield return null;
            }
        }

        private void SpawnCoin()
        {
            GameObject coinObject = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            coinObject.transform.SetParent(transform, false);

            Image image = coinObject.GetComponent<Image>();
            image.sprite = GetCoinSprite();
            image.raycastTarget = false;

            Rect bounds = area.rect;
            RectTransform rect = (RectTransform)coinObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * coinSize * Random.Range(0.7f, 1.2f);
            rect.anchoredPosition = new Vector2(Random.Range(bounds.xMin, bounds.xMax), bounds.yMax + coinSize);

            coins.Add(new Coin
            {
                Rect = rect,
                Velocity = new Vector2(Random.Range(-140f, 140f), Random.Range(-350f, -60f)),
                FlipPhase = Random.Range(0f, Mathf.PI * 2f),
                FlipSpeed = Random.Range(6f, 14f),
                SpinSpeed = Random.Range(-90f, 90f)
            });
        }

        private void Update()
        {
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

        /// <summary>Draws a shiny gold coin into a texture the first time it is needed.</summary>
        private static Sprite GetCoinSprite()
        {
            if (coinSprite != null) return coinSprite;

            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
            Vector2 highlight = center + new Vector2(-10f, 10f);
            Color lightGold = new Color(1f, 0.9f, 0.4f);
            Color deepGold = new Color(1f, 0.68f, 0.1f);
            Color rimGold = new Color(0.65f, 0.4f, 0.05f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new Vector2(x, y);
                    float distance = Vector2.Distance(point, center) / (size / 2f); // 0 centre .. 1 edge

                    Color color = Color.Lerp(lightGold, deepGold, distance);
                    color = Color.Lerp(color, rimGold, Mathf.SmoothStep(0.78f, 0.92f, distance));

                    float shine = Mathf.Clamp01(1f - Vector2.Distance(point, highlight) / 22f);
                    color = Color.Lerp(color, Color.white, shine * 0.5f);

                    color.a = 1f - Mathf.SmoothStep(0.93f, 1f, distance); // soft round edge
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
