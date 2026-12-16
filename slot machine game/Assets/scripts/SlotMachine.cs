using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// The game controller. Runs one spin from start to finish:
    ///   1. take the bet,
    ///   2. pick the result for every reel with RNG (BEFORE any animation),
    ///   3. spin the reels so they land on those results,
    ///   4. check for a win and pay out.
    /// Because the result is chosen first, the animation can never change the outcome.
    /// </summary>
    public class SlotMachine : MonoBehaviour
    {
        [Header("Game Data")]
        [SerializeField] private SymbolData[] symbols;
        [SerializeField] private int startingBalance = 1000;

        [Header("Scene References")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private AudioManager audioManager;

        [Header("Lever")]
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;

        [Header("Timing (seconds)")]
        [Tooltip("Full-speed spin time of the first reel. Later reels spin longer, so they stop one after another.")]
        [SerializeField] private float firstReelSpinTime = 1.2f;
        [SerializeField] private float delayBetweenReels = 0.45f;
        [SerializeField] private float winCelebrationTime = 1.5f;

        [Header("Audio")]
        [Tooltip("Wins paying this multiplier or more play the big-win sound.")]
        [SerializeField] private int bigWinMultiplier = 25;

        private Wallet wallet;
        private System.Random rng;
        private bool isBusy;

        private void Start()
        {
            rng = new System.Random(); // seeded from the system clock, so results differ every run
            wallet = new Wallet(startingBalance);
            wallet.Changed += RefreshUI;

            foreach (Reel reel in reels)
            {
                reel.Initialize(symbols);
                reel.Stopped += audioManager.PlayReelStop; // a thud each time a reel lands
            }

            uiManager.SpinRequested += OnSpinRequested;
            uiManager.BetUpRequested += OnBetUpRequested;
            uiManager.BetDownRequested += OnBetDownRequested;

            RefreshUI();
            uiManager.SetWin(0);
            uiManager.ShowMessage("Press SPIN or pull the lever!");
        }

        private void OnSpinRequested()
        {
            if (!isBusy)
            {
                StartCoroutine(SpinRoutine());
            }
        }

        private void OnBetUpRequested()
        {
            audioManager.PlayClick();
            wallet.IncreaseBet();
        }

        private void OnBetDownRequested()
        {
            audioManager.PlayClick();
            wallet.DecreaseBet();
        }

        private IEnumerator SpinRoutine()
        {
            // 1. Take the bet.
            if (!wallet.TryPlaceBet())
            {
                uiManager.ShowMessage("Not enough balance for this bet!");
                yield break;
            }

            isBusy = true;
            uiManager.SetControlsInteractable(false);
            uiManager.SetWin(0);
            uiManager.ShowMessage("Good luck!");
            audioManager.PlayLever();
            audioManager.StartSpinLoop();

            foreach (Reel reel in reels)
            {
                reel.StopPulse();
            }

            // 2. Decide the result first (RNG), then 3. animate the reels towards it.
            int[] results = RollResults();
            for (int i = 0; i < reels.Length; i++)
            {
                float spinTime = firstReelSpinTime + i * delayBetweenReels;
                StartCoroutine(reels[i].SpinRoutine(results[i], spinTime));
            }

            // Lever goes down briefly while the reels start.
            SetLever(true);
            yield return new WaitForSeconds(0.25f);
            SetLever(false);

            while (AnyReelSpinning())
            {
                yield return null;
            }

            audioManager.StopSpinLoop();

            // 4. Check the pay line and pay out.
            if (IsWinningSpin(out SymbolData winningSymbol))
            {
                int payout = wallet.CurrentBet * winningSymbol.PayoutMultiplier;
                wallet.AddWinnings(payout);

                uiManager.ShowMessage("YOU WIN!  " + winningSymbol.SymbolName + " x" + winningSymbol.PayoutMultiplier);
                uiManager.AnimateWin(payout);

                if (winningSymbol.PayoutMultiplier >= bigWinMultiplier)
                {
                    audioManager.PlayBigWin();
                }
                else
                {
                    audioManager.PlayWin();
                }

                foreach (Reel reel in reels)
                {
                    reel.StartPulse();
                }

                yield return new WaitForSeconds(winCelebrationTime);
            }
            else
            {
                uiManager.ShowMessage("No win. Try again!");
                audioManager.PlayLose();
            }

            // If the balance fell below the chosen bet, lower the bet. If the player is broke, restart.
            wallet.ClampBetToBalance();
            if (wallet.IsBroke)
            {
                uiManager.ShowMessage("Out of credits! Balance has been reset.");
                yield return new WaitForSeconds(1.5f);
                wallet.Reset(startingBalance);
            }

            isBusy = false;
            uiManager.SetControlsInteractable(true);
        }

        /// <summary>Picks one symbol index per reel using weighted RNG.</summary>
        private int[] RollResults()
        {
            int[] results = new int[reels.Length];
            for (int i = 0; i < results.Length; i++)
            {
                results[i] = PickWeightedSymbolIndex();
            }
            return results;
        }

        /// <summary>
        /// Weighted random pick: a symbol with weight 5 is 5 times as likely as one with weight 1.
        /// Imagine a bag holding 'weight' tickets per symbol and drawing one ticket.
        /// </summary>
        private int PickWeightedSymbolIndex()
        {
            int totalWeight = 0;
            foreach (SymbolData symbol in symbols)
            {
                totalWeight += symbol.Weight;
            }

            int roll = rng.Next(totalWeight); // 0 .. totalWeight-1
            for (int i = 0; i < symbols.Length; i++)
            {
                roll -= symbols[i].Weight;
                if (roll < 0) return i;
            }
            return symbols.Length - 1; // not reached
        }

        /// <summary>Win condition: every reel shows the same symbol on the pay line (middle row).</summary>
        private bool IsWinningSpin(out SymbolData winningSymbol)
        {
            winningSymbol = reels[0].CenterSymbol;
            for (int i = 1; i < reels.Length; i++)
            {
                if (reels[i].CenterSymbol != winningSymbol) return false;
            }
            return true;
        }

        private bool AnyReelSpinning()
        {
            foreach (Reel reel in reels)
            {
                if (reel.IsSpinning) return true;
            }
            return false;
        }

        private void SetLever(bool pulledDown)
        {
            if (leverImage != null)
            {
                leverImage.sprite = pulledDown ? leverDownSprite : leverUpSprite;
            }
        }

        private void RefreshUI()
        {
            uiManager.SetWallet(wallet.Balance, wallet.CurrentBet);
        }
    }
}
