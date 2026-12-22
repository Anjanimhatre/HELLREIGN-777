using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// The game controller. Runs one spin from start to finish:
    ///   1. take the bet,
    ///   2. pick the result for every reel with RNG (BEFORE any animation),
    ///   3. spin the reels so they land on those results,
    ///   4. check the 3 visible rows for a win and pay out.
    ///
    /// Rules:
    ///   - Three of the same symbol on any of the 3 rows is a win.
    ///   - The middle row (row 0) is the golden pay line.
    ///   - The jackpot symbol (Seven) on the golden pay line is a BIG WIN / JACKPOT.
    ///   - Each winning row pays: bet x that symbol's payout multiplier.
    ///   - The golden strip is shown only on the rows that win.
    /// Because the pay line result is chosen first, the animation can never change it.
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

        [Header("Win Row Highlights")]
        [Tooltip("Golden strips in this order: top, middle (pay line), bottom. Shown only on winning rows.")]
        [SerializeField] private GameObject[] rowHighlights;

        [Header("Timing (seconds)")]
        [Tooltip("Full-speed spin time of the first reel. Later reels spin longer, so they stop one after another.")]
        [SerializeField] private float firstReelSpinTime = 1.2f;
        [SerializeField] private float delayBetweenReels = 0.45f;
        [SerializeField] private float winCelebrationTime = 1.5f;
        [SerializeField] private float bigWinCelebrationTime = 3.2f;

        [Header("TESTING ONLY")]
        [Tooltip("When ticked, every spin lands the jackpot symbol (777) on the middle row so you can test the coin shower. UNTICK before building the final game!")]
        [SerializeField] private bool forceJackpotForTesting = false;

        // Rows to check, top to bottom. Row 0 is the golden pay line (middle).
        private static readonly int[] RowsToCheck = { 1, 0, -1 };
        private const int PayLineRow = 0;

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
            uiManager.MaxBetRequested += OnMaxBetRequested;

            SetRowHighlights(null);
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

        /// <summary>Sets the bet to the highest amount the player can currently afford.</summary>
        private void OnMaxBetRequested()
        {
            audioManager.PlayClick();
            wallet.SetMaxBet();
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
            SetRowHighlights(null);

            // 2. Decide the pay line result first (RNG), then 3. animate the reels towards it.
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

            // 4. Check the 3 rows and pay out.
            int totalPayout = 0;
            SymbolData payLineSymbol = null;
            List<int> winningRows = new List<int>();
            List<string> winParts = new List<string>();

            foreach (int row in RowsToCheck)
            {
                if (!IsRowWinning(row, out SymbolData rowSymbol)) continue;

                winningRows.Add(row);
                totalPayout += wallet.CurrentBet * rowSymbol.PayoutMultiplier;
                winParts.Add(rowSymbol.SymbolName + " x" + rowSymbol.PayoutMultiplier);
                if (row == PayLineRow) payLineSymbol = rowSymbol;
            }

            if (winningRows.Count > 0)
            {
                wallet.AddWinnings(totalPayout);

                // Big win only when the jackpot symbol (the Seven) lines up on the golden pay line.
                bool isBigWin = payLineSymbol != null && payLineSymbol == GetJackpotSymbol();
                string title = isBigWin ? "JACKPOT" : "YOU WIN";

                uiManager.ShowMessage(title + "!  " + string.Join("  +  ", winParts));
                uiManager.CelebrateWin(totalPayout, isBigWin, title); // count-up, coins, popup, shake

                if (isBigWin)
                {
                    audioManager.PlayBigWin();
                }
                else
                {
                    audioManager.PlayWin();
                }

                SetRowHighlights(winningRows); // golden strip only on the winning rows

                int[] rowsToPulse = winningRows.ToArray();
                foreach (Reel reel in reels)
                {
                    reel.StartPulse(rowsToPulse);
                }

                yield return new WaitForSeconds(isBigWin ? bigWinCelebrationTime : winCelebrationTime);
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

        /// <summary>Picks one symbol index per reel (for the pay line) using weighted RNG.</summary>
        private int[] RollResults()
        {
            int[] results = new int[reels.Length];

            // TESTING: put the jackpot symbol (777) on the middle row of every reel.
            if (forceJackpotForTesting)
            {
                int jackpotIndex = System.Array.IndexOf(symbols, GetJackpotSymbol());
                for (int i = 0; i < results.Length; i++)
                {
                    results[i] = jackpotIndex;
                }
                return results;
            }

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

        /// <summary>True if every reel shows the same symbol on the given row (+1 top, 0 pay line, -1 bottom).</summary>
        private bool IsRowWinning(int row, out SymbolData symbol)
        {
            symbol = reels[0].GetSymbolAtRow(row);
            for (int i = 1; i < reels.Length; i++)
            {
                if (reels[i].GetSymbolAtRow(row) != symbol) return false;
            }
            return true;
        }

        /// <summary>Returns the symbol with the highest payout multiplier (the jackpot symbol).</summary>
        private SymbolData GetJackpotSymbol()
        {
            SymbolData top = symbols[0];
            foreach (SymbolData symbol in symbols)
            {
                if (symbol.PayoutMultiplier > top.PayoutMultiplier) top = symbol;
            }
            return top;
        }

        /// <summary>Shows the golden strip only on the given winning rows (null hides all).</summary>
        private void SetRowHighlights(List<int> rows)
        {
            if (rowHighlights == null) return;
            for (int i = 0; i < rowHighlights.Length && i < RowsToCheck.Length; i++)
            {
                if (rowHighlights[i] == null) continue;
                rowHighlights[i].SetActive(rows != null && rows.Contains(RowsToCheck[i]));
            }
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