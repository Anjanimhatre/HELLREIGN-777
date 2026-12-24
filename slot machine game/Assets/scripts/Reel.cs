using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// One vertical reel with five rows of symbols:
    ///   rows +2, +1 (top), 0 = golden pay line (middle), -1 (bottom), -2.
    /// The game only checks rows +1, 0 and -1 for wins.
    ///
    /// How it works:
    /// - The reel owns a "strip": a looping list of symbols (e.g. 7, Bell, Cherry, BAR, ...).
    /// - A single number, "scroll", says which strip position is in the middle row.
    ///   scroll = 3.0 means strip[3] sits exactly in the middle; scroll = 3.5 is half way to the next one.
    /// - Five Image objects are used (rows -2 to +2), so the reel can spin without gaps.
    ///   Optionally, a mask (created by this script) hides everything outside the three win rows.
    /// - The Reel does NOT decide the result. SlotMachine picks the three symbols with RNG first,
    ///   then tells the reel which ones to stop on. The animation just lands on them.
    /// </summary>
    public class Reel : MonoBehaviour
    {
        [Header("Layout")]
        [Tooltip("Vertical distance between two symbols, in canvas pixels.")]
        [SerializeField] private float symbolSpacing = 70f;
        [SerializeField] private Vector2 symbolSize = new Vector2(64f, 64f);
        [Tooltip("Tick to hide everything outside the three win rows (+1, 0, -1). Leave off to show all five rows.")]
        [SerializeField] private bool maskToThreeRows = false;

        [Header("Spin Feel")]
        [Tooltip("Full spinning speed, in symbols per second.")]
        [SerializeField, Min(1f)] private float maxSpeed = 20f;
        [Tooltip("Seconds taken to reach full speed.")]
        [SerializeField, Min(0.01f)] private float accelerationTime = 0.25f;
        [Tooltip("Minimum number of symbols the reel travels while slowing down.")]
        [SerializeField, Min(1f)] private float minStopTravel = 2.5f;
        [Tooltip("How far the reel bounces past its stop position (0 = no bounce).")]
        [SerializeField, Min(0f)] private float overshoot = 0.8f;

        private const int BottomRow = -2;          // images cover rows -2, -1, 0, +1, +2
        private const int TopRow = 2;
        private const int SlotCount = 5;
        private const int CopiesPerSymbol = 3;     // how many times each symbol appears on the strip

        private SymbolData[] symbols;
        private int[] strip;                       // each entry is an index into 'symbols'
        private Image[] slotImages;
        private float scroll;
        private Coroutine pulseRoutine;

        public bool IsSpinning { get; private set; }

        /// <summary>Raised the moment this reel has landed on its final symbols.</summary>
        public event System.Action Stopped;

        /// <summary>The symbol currently sitting on the golden pay line (middle row).</summary>
        public SymbolData CenterSymbol => GetSymbolAtRow(0);

        /// <summary>
        /// Symbol on a given row: +2 top ... +1, 0 = pay line (middle), -1 ... -2 bottom.
        /// Only accurate once the reel has stopped.
        /// </summary>
        public SymbolData GetSymbolAtRow(int row)
        {
            return symbols[strip[Mod(Mathf.RoundToInt(scroll) + row, strip.Length)]];
        }

        /// <summary>Builds the strip and the symbol images. Called once by SlotMachine.</summary>
        public void Initialize(SymbolData[] symbolData)
        {
            symbols = symbolData;
            BuildStrip();
            CreateSlotImages();
            scroll = Random.Range(0, strip.Length); // start each reel on a different symbol
            Render();
        }

        /// <summary>
        /// Spins the reel for 'spinDuration' seconds, then slows down and lands showing exactly
        /// the three given symbols on the win rows (top row, pay line, bottom row).
        /// </summary>
        /// <param name="topSymbol">Index into the symbols array for the top row.</param>
        /// <param name="centerSymbol">Index into the symbols array for the pay line (middle row).</param>
        /// <param name="bottomSymbol">Index into the symbols array for the bottom row.</param>
        /// <param name="spinDuration">Seconds of full-speed spinning before the stop begins.</param>
        public IEnumerator SpinRoutine(int topSymbol, int centerSymbol, int bottomSymbol, float spinDuration)
        {
            IsSpinning = true;

            // Phase 1: speed up smoothly, then keep spinning at full speed.
            float elapsed = 0f;
            while (elapsed < spinDuration)
            {
                elapsed += Time.deltaTime;
                float speed = maxSpeed * Mathf.SmoothStep(0f, 1f, elapsed / accelerationTime);
                scroll += speed * Time.deltaTime;
                Render();
                yield return null;
            }

            // Phase 2: choose a strip position a few symbols ahead and write the wanted three symbols
            // into it. It is far enough ahead (at least 4 positions) that the rows being rewritten
            // are not on screen yet, so the player never sees them change.
            int targetIndex = Mathf.CeilToInt(scroll + Mathf.Max(minStopTravel, 4f));
            strip[Mod(targetIndex + 1, strip.Length)] = topSymbol;
            strip[Mod(targetIndex, strip.Length)] = centerSymbol;
            strip[Mod(targetIndex - 1, strip.Length)] = bottomSymbol;

            float startScroll = scroll;
            float distance = targetIndex - startScroll;

            // The ease-out curve starts at speed (3 + overshoot) * distance / duration.
            // Choosing this duration makes that equal maxSpeed, so there is no sudden speed jump.
            float duration = distance * (3f + overshoot) / maxSpeed;

            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                scroll = startScroll + distance * EaseOutBack(t, overshoot);
                Render();
                yield return null;
            }

            // Snap exactly onto the symbols so they are perfectly aligned.
            scroll = Mod(targetIndex, strip.Length);
            Render();
            IsSpinning = false;
            Stopped?.Invoke();
        }

        /// <summary>
        /// Makes the symbols on the given rows grow and shrink a few times (win highlight).
        /// Rows: +1 top, 0 pay line, -1 bottom. With no rows given, only the pay line pulses.
        /// </summary>
        public void StartPulse(params int[] rows)
        {
            StopPulse();
            if (rows == null || rows.Length == 0)
            {
                rows = new[] { 0 };
            }
            pulseRoutine = StartCoroutine(PulseRoutine(rows));
        }

        public void StopPulse()
        {
            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
                pulseRoutine = null;
            }
            if (slotImages != null)
            {
                foreach (Image image in slotImages)
                {
                    image.rectTransform.localScale = Vector3.one;
                }
            }
        }

        private IEnumerator PulseRoutine(int[] rows)
        {
            const float pulseTime = 0.4f;

            for (int i = 0; i < 3; i++)
            {
                float time = 0f;
                while (time < pulseTime)
                {
                    time += Time.deltaTime;
                    float scale = 1f + 0.3f * Mathf.Sin(time / pulseTime * Mathf.PI);
                    SetRowsScale(rows, scale);
                    yield return null;
                }
            }

            SetRowsScale(rows, 1f);
            pulseRoutine = null;
        }

        private void SetRowsScale(int[] rows, float scale)
        {
            foreach (int row in rows)
            {
                if (row < BottomRow || row > TopRow) continue;
                slotImages[row - BottomRow].rectTransform.localScale = Vector3.one * scale;
            }
        }

        /// <summary>
        /// Strip = every symbol shuffled, repeated CopiesPerSymbol times.
        /// This looks random but guarantees each symbol appears regularly while spinning.
        /// </summary>
        private void BuildStrip()
        {
            int symbolCount = symbols.Length;
            strip = new int[symbolCount * CopiesPerSymbol];

            for (int copy = 0; copy < CopiesPerSymbol; copy++)
            {
                int[] order = new int[symbolCount];
                for (int i = 0; i < symbolCount; i++) order[i] = i;

                // Fisher-Yates shuffle
                for (int i = symbolCount - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                for (int i = 0; i < symbolCount; i++)
                {
                    strip[copy * symbolCount + i] = order[i];
                }
            }
        }

        private void CreateSlotImages()
        {
            slotImages = new Image[SlotCount];

            // Optional: put the symbols inside a window that is exactly three rows tall and has a mask.
            RectTransform parent = (RectTransform)transform;
            if (maskToThreeRows)
            {
                GameObject windowObject = new GameObject("SymbolWindow", typeof(RectTransform), typeof(RectMask2D));
                windowObject.transform.SetParent(transform, false);

                RectTransform window = (RectTransform)windowObject.transform;
                window.anchorMin = new Vector2(0.5f, 0.5f);
                window.anchorMax = new Vector2(0.5f, 0.5f);
                window.pivot = new Vector2(0.5f, 0.5f);
                window.anchoredPosition = Vector2.zero;
                window.sizeDelta = new Vector2(symbolSize.x * 1.6f, symbolSpacing * 3f);
                parent = window;
            }

            for (int i = 0; i < SlotCount; i++)
            {
                GameObject slotObject = new GameObject("Symbol_" + i, typeof(RectTransform), typeof(Image));
                slotObject.transform.SetParent(parent, false);

                RectTransform rect = (RectTransform)slotObject.transform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = symbolSize;

                Image image = slotObject.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
                slotImages[i] = image;
            }
        }

        /// <summary>Positions and colours the symbol images for the current scroll value.</summary>
        private void Render()
        {
            int baseIndex = Mathf.FloorToInt(scroll);
            float fraction = scroll - baseIndex;

            for (int slot = 0; slot < SlotCount; slot++)
            {
                int row = slot + BottomRow; // -2 .. +2 (0 is the pay line)
                int stripIndex = Mod(baseIndex + row, strip.Length);

                slotImages[slot].sprite = symbols[strip[stripIndex]].Sprite;
                // Higher scroll = symbols move down the screen.
                slotImages[slot].rectTransform.anchoredPosition = new Vector2(0f, (row - fraction) * symbolSpacing);
            }
        }

        /// <summary>Fast start, smooth slow-down, small bounce past the end.</summary>
        private static float EaseOutBack(float t, float strength)
        {
            float c3 = strength + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + strength * x * x;
        }

        /// <summary>Modulo that also works for negative numbers.</summary>
        private static int Mod(int value, int length)
        {
            return ((value % length) + length) % length;
        }
    }
}