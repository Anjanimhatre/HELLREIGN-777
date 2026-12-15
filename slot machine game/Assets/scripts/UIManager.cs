using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Owns everything the player sees and clicks outside the reels:
    /// texts and buttons. It never decides game rules; it only shows information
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

        public event Action SpinRequested;
        public event Action BetUpRequested;
        public event Action BetDownRequested;

        private Coroutine winCountRoutine;

        private void Awake()
        {
            Hook(spinButton, () => SpinRequested?.Invoke());
            Hook(leverButton, () => SpinRequested?.Invoke());
            Hook(betUpButton, () => BetUpRequested?.Invoke());
            Hook(betDownButton, () => BetDownRequested?.Invoke());
        }

        public void SetWallet(int balance, int bet)
        {
            balanceText.text = "Balance: " + balance;
            betText.text = "Bet: " + bet;
        }

        public void ShowMessage(string message)
        {
            messageText.text = message;
        }

        /// <summary>Shows a win amount immediately (use 0 to clear it).</summary>
        public void SetWin(int amount)
        {
            if (winCountRoutine != null)
            {
                StopCoroutine(winCountRoutine);
                winCountRoutine = null;
            }
            winText.text = "Win: " + amount;
        }

        /// <summary>Counts the win amount up from 0, like a real slot machine.</summary>
        public void AnimateWin(int amount, float duration = 0.8f)
        {
            SetWin(0);
            winCountRoutine = StartCoroutine(CountUpRoutine(amount, duration));
        }

        /// <summary>Enables/disables every button (used while the reels are spinning).</summary>
        public void SetControlsInteractable(bool interactable)
        {
            spinButton.interactable = interactable;
            leverButton.interactable = interactable;
            betUpButton.interactable = interactable;
            betDownButton.interactable = interactable;
        }

        private IEnumerator CountUpRoutine(int amount, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                int shown = Mathf.RoundToInt(Mathf.Lerp(0f, amount, elapsed / duration));
                winText.text = "Win: " + shown;
                yield return null;
            }

            winText.text = "Win: " + amount;
            winCountRoutine = null;
        }

        private static void Hook(Button button, Action action)
        {
            if (button != null) button.onClick.AddListener(() => action());
        }
    }
}
