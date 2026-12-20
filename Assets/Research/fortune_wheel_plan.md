# Fortune wheel for Söz Bul: design and the reason for each part

This plan turns `fortune_wheel.md` (the research) into features for this game. Each feature has:

- **Decision:** build it now, later, or never.
- **Reason:** the research finding behind it.
- **Evidence:** how much weight that finding carries. *Strong* means academic studies or several independent industry sources. *Medium* means one industry benchmark. *Weak* means one vendor or one game's example.

Anything the research doesn't support is listed under "Left out" at the end, with the reason.

**Owner's decisions (2026-12-20):**

- Multiply the whole economy by 10.
- A level spin every 5 levels.
- Extra spins for watching ads come later.

**Status:** steps 1–7 of section 7 are built and committed.

**Follow-up research:** `fortune_wheel_evidence.md` checks the choices marked weak here, with sources, and lists changes in order of evidence.

## 1. Where the game stands today

| | Söz Bul now | What the research assumes |
|---|---|---|
| Random-letter hint (Hint) | 5 coins | letter hint ≈ 50 |
| Hint on a chosen tile (Pick) | 10 coins | word hint ≈ 100 |
| Bonus word | 2 coins, first playthrough only | coins per bonus word |
| Finishing a level | 0 coins | coins per level |
| New save | 10 coins | not covered |
| Rewarded ads | none | Phase 1, before any wheel |
| In-app purchases | none | needed for a premium wheel |

Two things follow:

1. **The coin scale is 10× too small for a wheel.** With Hint at 5 coins, the research's 25-coin slice would be 2.5 coins, and 2, 3 and 5 are too close together to feel different. Multiplying the whole economy by 10 (Hint 50, Pick 100, bonus word 20, new save 100, existing balances ×10) matches the research's assumptions almost exactly, so its tables can be used as they are. The drafts already show 100–240 coins and a "+25" daily reward, which also suggests the larger scale.
2. **No ads yet.** The research orders the work as economy → rewarded ads → free wheel → milestone wheel. The free wheel itself doesn't need ads. Only the extra "watch an ad to spin again" does, so the wheel can come first and ad spins can be added later without changing it.

## 2. What to build

| Feature | Decision | Reason (from the research) | Evidence |
|---|---|---|---|
| Daily free wheel | **Now** | Lucky Spin is listed first of the 10 key features of top puzzle games. Industry writing treats it mainly as a retention feature: a reason to open the app each day. | Medium (App Annie survey, industry writing) |
| Random prize, not a fixed daily gift | **Now** | Variable rewards doubled playtime (d = 1.26) and persistence after failure (d = 1.19) compared with fixed rewards in a lab study. | Strong (academic, APS 2017) |
| Unlocks after level 5 | **Now** | Hexa Sort unlocks its wheel after 5 levels. The research suggests levels 5–8, so players already know what a hint is worth and a hint prize means something. | Weak (one game) plus reasoning |
| "Wheel at level 5" counter on the menu before it unlocks | **Now** | Hexa Sort shows a progress counter toward the unlock. It also tells the player the feature exists. | Weak (one game) |
| First spin is a labelled welcome prize | **Now** | The research: make the first spin a guaranteed prize, say so openly, and don't secretly script the wheel. | Recommendation, no study |
| Every slice pays something | **Now** | Research: "No 'nothing' segment". A daily gift that can be empty feels like a punishment for coming back. | Recommendation |
| Moderate gap between smallest and biggest prize | **Now** | Princeton/MIT: players prefer variable rewards over fixed ones with the same average, *except* when the range is stretched. So the top prize is 500, not 1,000. | Strong (academic) |
| Odds shown on the wheel screen | **Now** | Honest visuals. The FTC's Genshin case was about hidden odds. The stores require odds only for paid spins, but showing them costs nothing. | Strong (regulator case, store rules) |
| Slow start, fast middle, slow stop, with ticks | **Now** | The near-miss effect weakened once the spin-and-slowdown phase was removed. The anticipation drives the effect. | Strong (academic) |
| Result picked first, then animated honestly | **Now** | Rigged "almost won" stops failed to show any effect in pigeons or humans. The wheel stops wherever the result lands, never deliberately on a slice edge. | Strong (academic) |
| Never during a puzzle | **Now** | Interrupting a level can cut retention in casual puzzle games by 20–30%. The daily wheel lives on the menu. The world wheel comes after the World complete card. | Medium (industry) |
| Hint prizes go into a hint stock, not out as coins | **Now** | A warning sign in the research is coins piling up until hints feel free. Free hints are spent on the board and don't inflate the balance. They also fit the milestone table's "hints 40% or more". | Recommendation plus warning sign |
| Level wheel: a spin every 5 levels, first completion only | **Now** (owner's choice) | The research recommends a milestone wheel at the end of each chapter, which ties the reward to progress rather than to logging in. Every 5 levels is the owner's choice, and the research doesn't test that interval. It is still a progress milestone rather than every level, and the variable-reward finding supports making it a spin. First completion only, so replays can't farm it, the same rule as bonus coins. | Medium: the research supports milestones, not this interval |
| A richer table at each world's end (level 15, 30, …) | **Now** | The research's milestone table (average 150–200, hints ≥ 40%) belongs at the chapter end. Levels 5 and 10 use a smaller table so the world finish stays the big moment. | Recommendation |
| Extra spins for watching an ad (max 3 per day) | **Later**, needs an ad network | Word games lead all genres in rewarded-ad viewing (38.4% of daily players). The daily-reward placement gets the most engagement (30.3%). Comparable games allow up to 5 extra spins. Start at 3. | Medium (Unity, Adjust data) |
| A different top prize each day | **Later**, maybe | Only one game's example (Idle Miner Tycoon). Worth trying if players get bored of the wheel. | Weak |
| Holiday-themed wheels | **Later**, maybe | Mentioned without data. It's cosmetic, so it can wait. | None |
| Measuring with a control group | **Later**, needs analytics | The research recommends 10–20% of players without the wheel and tracking D1/D7/D30. The game has no analytics yet, so this waits until it does. | Method, not a finding |
| Premium wheel paid with coins or money | **Never** (for now) | Paid random prizes raise the rating to PEGI 16 and Australian M. Brazil bans them for games minors can access. Odds disclosure becomes mandatory. The link to problem gambling is driven by real-money sales. A free wheel gets most of the retention without any of this. | Strong (regulators, academic) |

## 3. Daily wheel

**Where:** A wheel button on the menu, next to the gear.

- **Spin ready:** the button pulses and shows a "Free" badge.
- **Already spun today:** the button shows "Next spin in 5 h".
- **Before level 5:** the button is locked and reads "Level 5".

**Why a button and not a pop-up:** the research says the wheel belongs on the home screen when the app opens. A button is visible there without blocking **Start Level**. A forced pop-up every day is the kind of interruption players complain about in reviews, one of the research's warning signs.

**When it resets:** the next spin unlocks at local midnight, not 24 hours after the last one.

- **Why:** with a 24-hour timer, a player who spins at 21:00 can't spin at 08:00 the next morning. A calendar day is easier to remember, and it matches the daily puzzle's Mon–Sun week from the drafts.
- **Clock changes:** the game is offline with nothing to buy, so someone moving the phone's clock forward only cheats themselves. If the clock moves backward, the wheel simply waits.

**Prize table:** this assumes the ×10 economy, with Hint = 50 coins and Pick = 100.

| Slice | Odds | Value in coins |
|---|---|---|
| 25 coins | 30% | 25 |
| 50 coins | 24% | 50 |
| 1 Hint | 15% | 50 |
| 100 coins | 12% | 100 |
| 1 Pick | 9% | 100 |
| 2 Hints | 5% | 100 |
| 250 coins | 3% | 250 |
| 500 coins (top prize) | 2% | 500 |

- **Average:** about 70 coins a spin, the research's "≈ 63, about half a word hint" target, rounded up slightly so the top prize can be more frequent.
- **Hints:** 29% of spins give hints.
- **Range:** the biggest prize is 20× the smallest. The research's table spans 40×, which is the kind of "stretched range" the Princeton/MIT study found players like less.

**How it looks:** equal slices, coloured with the current world's theme. An **Odds** link opens the table above.

- **Why equal slices:** the research allows either slices sized to their odds or a visible odds list. A 2% slice would be 7° wide, too thin to label on a phone, so equal slices plus the list is the readable honest option.

**Welcome spin:** the player's first spin ever is the level-5 level spin (section 4), labelled and always 2 Hints.

- **Why:** the research recommends a labelled first prize, and a hint prize shows a new player what the hint stock is.

## 4. Level wheel (every 5 levels)

**When:** levels 5, 10 and 15 of each world, the first time each is finished. The level-complete card (or the World complete card at level 15) shows a **Spin** button where **Next** usually is, and **Next** appears after the prize.

- **Why:** the research places the milestone wheel right after the completion screen, never during a puzzle. The card already marks the moment.

**The first one is the welcome spin.** Level 5 is also where the daily wheel unlocks, so the level-5 spin is the player's first wheel. It says "Welcome spin: a prize for sure" and always lands on 2 Hints. After that, the menu's wheel button unlocks.

**Levels 5 and 10:**

| Slice | Odds |
|---|---|
| 50 coins | 28% |
| 1 Hint | 22% |
| 100 coins | 16% |
| 1 Pick | 12% |
| 2 Hints | 9% |
| 150 coins | 7% |
| 2 Picks | 4% |
| 400 coins (top prize) | 2% |

- **Average:** about 90 coins, between the daily wheel (70) and the world wheel (150).
- **Hints:** 47% of spins.
- **Range:** the biggest prize is 8× the smallest.

**Level 15, the world's end:**

| Slice | Odds |
|---|---|
| 100 coins | 25% |
| 2 Hints | 20% |
| 150 coins | 15% |
| 1 Pick | 15% |
| 3 Hints | 10% |
| 2 Picks | 7% |
| 300 coins | 5% |
| 750 coins (top prize) | 3% |

- **Average:** about 150 coins, the research's 150–200 range.
- **Hints:** 52% of spins give hints, so the table passes the "hints ≥ 40%" rule.
- **Range:** the biggest prize is 7.5× the smallest.
- **Total:** 21 level spins over the 105 levels, worth about 2,300 coins, roughly 22 per level. A bonus word pays 20, so the level wheel adds about one bonus word's worth per level. That's a boost, not a flood. If hints start feeling free, the research's warning sign, lower the odds of the bigger slices first.

## 5. Hint stock

The **Hint** and **Pick** buttons show a count badge instead of the coin price while the player has free ones. Free hints are used before coins.

- **Where they come from:** only the wheel.
- **How they're saved:** with the progress. Reset Progress clears them, along with the wheel dates and any world spins.

## 6. Left out, and why

- **A spin after every level:** the research recommends wheels at milestones. A spin after every level competes with **Next** for attention, and a reward every level stops being special. The lab result says variable rewards work, but it doesn't say more often is better. Every 5 levels is the compromise.
- **"Nothing" slices:** the research says every spin should pay.
- **Rigged near misses:** academic studies found no effect, and rigging is dishonest.
- **Selling spins:** see "Premium wheel" in the table above.
- **Pop-up on every launch:** see the daily wheel's "Why a button" note.

## 7. Implementation in Unity

These steps follow the project's existing patterns:

1. **Economy ×10.** Change `RandomHintCost`, `PickHintCost`, `coinsPerBonusWord` and `StartingCoins`. Add a save `version` so existing balances are multiplied by 10 once.
2. **Hint stock.** Add `hintStock` and `pickStock` to `ProgressData`. `LevelController` spends stock first, and the hint buttons show a badge.
3. **`WheelSpin` logic.** Pure C# with no Unity types, like `WordTargets`. It holds weighted slices, `Pick(random)` and the daily-reset rule, so it can be unit-tested.
4. **`WheelTable` asset.** A ScriptableObject that stores the slices. The builder creates `DailyWheel.asset`, `LevelWheel.asset` and `WorldWheel.asset` only if they're missing, so Inspector changes survive, the same as the palettes.
5. **`WheelPanel` and `WheelGraphic`.**
   - **Drawing:** the slices are a custom `MaskableGraphic`, like `UILineGraphic`, in the world's colours.
   - **Spinning:** `Tween` runs a 0.5 s ease-in followed by a 3.5 s ease-out to a precomputed angle.
   - **Feedback:** a tick sound from the Kenney interface pack plays each time a slice edge passes the pointer, followed by the prize sound and a haptic.
6. **Menu button** with the badge, the countdown and the lock. Strings for all three languages.
7. **Level wheel.** `LevelCompletePanel` (both `Show` and `ShowWorldComplete`) gets a **Spin** button on the first completion of every fifth level. `ProgressData` records which spins have been used, so leaving the app before spinning doesn't lose the spin.
8. **Later:** an ad network for extra spins, then analytics for measuring.
