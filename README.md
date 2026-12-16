# Slot Machine Game (Unity)

A three-reel slot machine built in Unity 6 for the Slot Game assignment. Pick a bet, pull the lever (or press **SPIN**), and win when all three reels show the same symbol on any of the three visible rows. Seven-Seven-Seven on the golden pay line is the **JACKPOT**.

<!-- **Play online:** https://YOUR-USERNAME.github.io/YOUR-REPO/Build/WebGL/index.html -->

## Game Overview

- 3 reels, each showing 3 rows, with 4 symbols: **Seven, BAR, Bell, Cherry**
- **Any row wins:** three of the same symbol on the top, middle or bottom row is a win.
- **The golden pay line is the middle row.** Seven on all three reels on the pay line is the **JACKPOT** (big win).
- Start with a balance of **1000**. There are seven bet levels: **5 / 10 / 20 / 50 / 100 / 200 / 500** (change them in `Wallet.cs`). Use the arrow buttons, or the **MAX** button to set the highest bet you can afford.
- Each winning row pays **bet x symbol multiplier**. If more than one row wins, the payouts add up.
- The lever and the SPIN button both start a spin. Controls are disabled while the reels are moving.
- If the balance falls below the chosen bet, the bet is lowered automatically. If the player runs out of credits, the balance resets.

### Payout table

| Symbol | Multiplier | Weight (pay line) | Chance of 3 in a row on the pay line |
|---|---|---|---|
| Seven | x60 | 2 | 0.29% |
| BAR | x25 | 3 | 0.98% |
| Bell | x12 | 4 | 2.33% |
| Cherry | x6 | 5 | 4.56% |

- The **pay line** result is chosen by weighted RNG before the reels move, so its odds depend only on the weights above. On its own the pay line returns about **97.4%** (sum of probability x multiplier over all symbols).
- The **top and bottom rows** are not weighted. They show whatever symbols sit next to the pay line symbol on the reel strip, so their chance comes from the strip, where every symbol appears equally often. These rows add extra winning chances on top of the pay line figures above.
- Payouts and weights live in `SymbolData` assets, so they can be tuned in the Inspector without changing code.

## Instructions to Run the WebGL Build

The build is in [`/Build/WebGL`](Build/WebGL).

**Option 1: play online.** Use the link at the top of this README (GitHub Pages).

**Option 2: run locally.** Browsers block WebGL games opened straight from disk (`file://`), so serve the folder with a small web server:

1. Open a terminal in the `Build/WebGL` folder.
2. Run `python -m http.server 8000`
3. Open http://localhost:8000 in your browser.

**Option 3: open in Unity.** Open the project with Unity 6 (6000.7.0f1), open `Assets/Scenes/SampleScene`, and press Play. For the best view use a Game-view resolution of **2400 x 1000** (the canvas reference resolution).

Audio starts after the first click, as browsers require a user action before playing sound.

## Features

**Gameplay**
- Win on any of 3 rows; the golden middle row is the pay line.
- Jackpot (777 on the pay line) is the only big win.
- Several rows can win in one spin and are paid together; the message lists each one, for example `YOU WIN!  Cherry x6  +  Bell x12`.
- Weighted symbols: rare symbols pay more, common ones pay less.
- **Seven bet levels** (5, 10, 20, 50, 100, 200, 500) and a **MAX** button that sets the highest bet you can afford.
- The bet is lowered automatically if the balance falls below it, and the balance resets when the player is out of credits.

**Animation and feedback**
- **Balance:** rolls up or down to the new value and flashes gold on a gain or red on a loss.
- **Bet text:** pops each time the bet changes.
- **Buttons:** every button grows on hover and shrinks when pressed; the SPIN button gently pulses.
- **Messages:** the message text fades in.
- **Wins:** the winning symbols on every winning row pulse, and the win amount counts up with a pop.
- **Coin shower:** wins rain gold coins that flip as they fall. The coins are drawn by code, so no art is needed.
- **Jackpot:** the machine shakes, a "JACKPOT" popup appears, the coin shower plays and the celebration lasts longer.
- **Lever animation:** the lever sprite swaps to the pulled-down state when a spin starts.
- **Staggered reel stops:** reels stop one after another, left to right, with a small bounce past the stop position.

**Audio**
- Lever pull, looping spin sound, a thud as each reel stops, win, big-win and lose jingles, and button clicks.
- The jackpot plays the longer big-win fanfare; normal wins play the shorter win jingle.

**Scene organisation**
- The machine parts (reel background, three reels, lever and pay line) are grouped under a `MachineRoot` object with a `ScreenShake` component. Only this group shakes, so the HUD (balance, bet, win, message and buttons) stays still and readable.
- `CoinShower` is a full-screen object at the bottom of the Canvas children, so coins fall in front of everything. `BigWinPanel` sits below it, so the popup is in front of the coins.
- All of the animation and effect objects are optional. If one is not assigned in the `UIManager` Inspector, that effect is skipped and the game still runs.

## Thought Process / Approach

**The pay line result is chosen before the animation.** When the player spins, `SlotMachine` picks a symbol for each reel with a weighted random number generator (`System.Random`). Then it tells each reel which symbol to land on in the middle row. The animation can never change that outcome. The top and bottom rows are whatever neighbours the reel strip puts next to it, and all three rows are checked once the reels have stopped.

**One number drives each reel.** Each `Reel` keeps a looping strip of symbols and a single `scroll` value that says which strip position is in the middle row. Five symbol images are used per reel (rows -2 to +2); a mask shows only the middle three. Each frame the images get the right sprite and position, so a reel can spin forever without creating objects. The stop is an ease-out curve with a small overshoot. Its duration is chosen so the speed matches the spinning speed at the moment it begins, which avoids a visible jerk.

**The strip is built from shuffled copies of every symbol.** Each symbol appears at regular intervals, so a reel never needs to travel far to reach a particular one.

**Small classes with one job each:**

| Script | Responsibility |
|---|---|
| `SlotMachine` | Runs a spin from bet to payout: RNG, reels, 3-row win check, jackpot rule |
| `Reel` | Draws and animates one reel, lands on a requested symbol, reports the symbol on any row, pulses winning rows |
| `Wallet` | Balance, the seven bet levels and bet rules (plain C# class, no Unity dependency) |
| `SymbolData` | ScriptableObject: sprite, payout multiplier and weight per symbol |
| `UIManager` | Texts and buttons, balance roll, win count-up, jackpot popup, coin shower and machine shake; raises events instead of making decisions |
| `AudioManager` | Plays every sound; other scripts just call `PlayWin()` etc. |

Scripts talk through events (for example `UIManager.SpinRequested`, `UIManager.MaxBetRequested` and `Reel.Stopped`) instead of holding references to each other's internals.

## Project Structure

```
Assets/
  Scripts/            Game code (namespace SlotGame)
  ScriptableObjects/  Symbol data assets
  Sprites/            Provided artwork
  Sounds/             Sound effects
  Prefabs/  Animations/  UI/
  Scenes/
Build/
  WebGL/              Playable WebGL build
```

## Credits

- Artwork provided with the assignment.
- Sound effects were generated with a short Python script (simple synthesized tones and noise), so there are no licensing concerns.
