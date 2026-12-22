using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Owns everything the player sees and clicks outside the reels: texts, buttons and effects.
    /// It never decides game rules; it only shows information, animates it,
    /// and tells the rest of the game when a button was pressed (via events).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Texts")]
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text betText;
        [SerializeField] private TMP_Text winText;
        [SerializeField] private TMP_Text messageText;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button leverButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;
        [Tooltip("Optional: sets the bet to the highest amount the player can afford.")]
        [SerializeField] private Button maxBetButton;

        [Header("Optional effects (leave empty to skip)")]
        [SerializeField] private CoinShower coinShower;
        [SerializeField] private ScreenShake machineShake;
        [Tooltip("A panel (with a Text child assigned below) that pops up on big wins.")]
        [SerializeField] private GameObject bigWinPanel;
        [SerializeField] private TMP_Text bigWinText;
        [SerializeField] private float bigWinShakeStrength = 16f;

        [Header("Colours")]
        [SerializeField] private Color gainColor = new Color(1f, 0.85f, 0.2f);   // gold
        [SerializeField] private Color lossColor = new Color(1f, 0.45f, 0.4f);   // soft red

        public event Action SpinRequested;
        public event Action BetUpRequested;
        public event Action BetDownRequested;
        public event Action MaxBetRequested;

        private Color balanceBaseColor;
        private Color winBaseColor;

        private bool walletShown;
        private int shownBalance;
        private int targetBalance;
        private int lastBet;

        private Coroutine balanceRoutine;
        private Coroutine winRoutine;
        private Coroutine messageRoutine;

        private void Awake()
        {
            Hook(spinButton, () => SpinRequested?.Invoke());
            Hook(leverButton, () => SpinRequested?.Invoke());
            Hook(betUpButton, () => BetUpRequested?.Invoke());
            Hook(betDownButton, () => BetDownRequested?.Invoke());
            Hook(maxBetButton, () => MaxBetRequested?.Invoke());

            // Hover / press / idle-pulse animation on the visible buttons.
            AddButtonEffect(spinButton, true);
            AddButtonEffect(betUpButton, false);
            AddButtonEffect(betDownButton, false);
            AddButtonEffect(maxBetButton, false);

            balanceBaseColor = balanceText.color;
            winBaseColor = winText.color;

            if (bigWinPanel != null) bigWinPanel.SetActive(false);
        }

        // ------------------------------------------------------------------ wallet

        public void SetWallet(int balance, int bet)
        {
            // Bet: update the text and pop it when it changes.
            betText.text = "Bet: " + bet;
            if (walletShown && bet != lastBet) Punch(betText, 0.25f);
            lastBet = bet;

            // Balance: the first call just shows the number; later calls roll it up or down.
            if (!walletShown)
            {
                walletShown = true;
                shownBalance = balance;
                targetBalance = balance;
                balanceText.text = "Balance: " + balance;
                return;
            }

            if (balance == targetBalance) return;

            bool gained = balance > targetBalance;
            targetBalance = balance;

            if (balanceRoutine != null) StopCoroutine(balanceRoutine);
            balanceRoutine = StartCoroutine(BalanceRollRoutine(gained));
        }

        private IEnumerator BalanceRollRoutine(bool gained)
        {
            int from = shownBalance;
            int to = targetBalance;
            const float duration = 0.6f;
            Color flash = gained ? gainColor : lossColor;

            Punch(balanceText, gained ? 0.3f : 0.15f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = EaseOutCubic(Mathf.Clamp01(elapsed / duration));

                shownBalance = Mathf.RoundToInt(Mathf.Lerp(from, to, progress));
                balanceText.text = "Balance: " + shownBalance;
                balanceText.color = Color.Lerp(flash, balanceBaseColor, progress);
                yield return null;
            }

            shownBalance = to;
            balanceText.text = "Balance: " + to;
            balanceText.color = balanceBaseColor;
            balanceRoutine = null;
        }

        // ------------------------------------------------------------------ messages and wins

        public void ShowMessage(string message)
        {
            messageText.text = message;

            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(FadeInRoutine(messageText, 0.3f));
        }

        /// <summary>Shows a win amount immediately (use 0 to clear it).</summary>
        public void SetWin(int amount)
        {
            if (winRoutine != null)
            {
                StopCoroutine(winRoutine);
                winRoutine = null;
            }
            winText.text = "Win: " + amount;
            winText.color = winBaseColor;
        }

        /// <summary>Counts the win up, rains coins and, for big wins, shakes the machine and shows a popup.</summary>
        public void CelebrateWin(int amount, bool isBigWin, string title = "BIG WIN")
        {
            SetWin(0);
            winRoutine = StartCoroutine(WinCountRoutine(amount, isBigWin ? 1.6f : 0.9f));

            if (coinShower != null)
            {
                coinShower.Burst(isBigWin ? 80 : 20, isBigWin ? 1.4f : 0.7f);
            }
            else
            {
                Debug.LogWarning("CoinShower is not assigned on UIManager, so no coins will fall.");
            }

            if (isBigWin)
            {
                if (machineShake != null) machineShake.Shake(0.7f, bigWinShakeStrength);
                if (bigWinPanel != null) StartCoroutine(BigWinRoutine(amount, title));
            }
        }

        private IEnumerator WinCountRoutine(int amount, float duration)
        {
            winText.color = gainColor;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                winText.text = "Win: " + Mathf.RoundToInt(Mathf.Lerp(0f, amount, progress));
                yield return null;
            }

            winText.text = "Win: " + amount;
            Punch(winText, 0.5f, 0.5f);
            winRoutine = null;
        }

        private IEnumerator BigWinRoutine(int amount, string title)
        {
            CanvasGroup group = bigWinPanel.GetComponent<CanvasGroup>();
            if (group == null) group = bigWinPanel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; // the popup must never block button clicks
            group.interactable = false;

            RectTransform panel = (RectTransform)bigWinPanel.transform;
            if (bigWinText != null) bigWinText.text = title + "\n" + amount;

            bigWinPanel.SetActive(true);

            // Pop in with a little bounce.
            const float popTime = 0.45f;
            float elapsed = 0f;
            while (elapsed < popTime)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / popTime);
                panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(progress));
                group.alpha = Mathf.Clamp01(progress * 3f);
                yield return null;
            }
            panel.localScale = Vector3.one;
            group.alpha = 1f;

            yield return new WaitForSeconds(1.8f);

            // Fade out.
            const float fadeTime = 0.4f;
            elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                group.alpha = 1f - Mathf.Clamp01(elapsed / fadeTime);
                yield return null;
            }

            bigWinPanel.SetActive(false);
        }

        // ------------------------------------------------------------------ buttons

        /// <summary>Enables/disables every button (used while the reels are spinning).</summary>
        public void SetControlsInteractable(bool interactable)
        {
            spinButton.interactable = interactable;
            leverButton.interactable = interactable;
            betUpButton.interactable = interactable;
            betDownButton.interactable = interactable;
            if (maxBetButton != null) maxBetButton.interactable = interactable;
        }

        // ------------------------------------------------------------------ helpers

        private static void Hook(Button button, Action action)
        {
            if (button != null) button.onClick.AddListener(() => action());
        }

        private static void AddButtonEffect(Button button, bool idlePulse)
        {
            if (button == null) return;

            ButtonFX effect = button.GetComponent<ButtonFX>();
            if (effect == null) effect = button.gameObject.AddComponent<ButtonFX>();
            effect.SetIdlePulse(idlePulse);
        }

        private static void Punch(Component target, float strength, float duration = 0.35f)
        {
            PunchScale punch = target.GetComponent<PunchScale>();
            if (punch == null) punch = target.gameObject.AddComponent<PunchScale>();
            punch.Play(strength, duration);
        }

        private static IEnumerator FadeInRoutine(TMP_Text text, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                text.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            text.alpha = 1f;
        }

        private static float EaseOutCubic(float t)
        {
            float x = 1f - t;
            return 1f - x * x * x;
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