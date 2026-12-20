# Fortune wheel for Word Wheel crossword: research findings and a rollout plan

## Bottom line

Wheels are one of the most common features in puzzle games, and the evidence supports adding one. The catch is that Word Wheel crossword has no money-making features yet, and a wheel can only pay out coins and hints if those exist.

- **Build in this order:** coins and hints first, then rewarded ads, then the free wheel, then wheels at level milestones.
- **Paid spins:** leave them out at launch. Selling spins changes your age rating and your legal obligations.

## Why a wheel fits this genre

- **Very common in puzzle games.** App Annie's study of top puzzle games listed Lucky Spin/Scratch Card first among the 10 key features used by leading hypercasual puzzle games.
- **One mechanic, two jobs.** Industry writing treats the wheel primarily as a retention feature that also helps monetization, since one spin tends to leave players wanting another.
- **Word players watch rewarded ads.** Unity's 2023 data puts word games at the top: 38.4% of daily active users watch rewarded ads, ahead of RPGs at 37.6% and casual games at 36%.
- **Retention lift, but weak evidence.** One spin-to-win case study, for a snack brand's app rather than a game, reported about 10.9% higher retention even past day 28 and about 11.87% more active users. It comes from a vendor, so treat it as a hint, not a forecast.

## Key numbers from research and industry data

| Topic | Finding | Source quality |
|---|---|---|
| Random vs. fixed rewards | In a lab study, variable-ratio rewards doubled playtime (d = 1.26) and persistence after failure (d = 1.19) | Academic (APS 2017) |
| Prize spread | Players in a Princeton/MIT study preferred variable rewards over fixed ones with the same average, except when the variable range was stretched. Keep the gap between small and large prizes moderate. | Academic |
| Near misses | Rigged "almost won" stops failed to show the predicted effect in either pigeons or humans. A wheel-of-fortune experiment found the near-miss effect weakened once the spin-and-slowdown phase was removed. The spin animation matters; fake near misses don't. | Academic |
| Rewarded ad placement | Daily-reward placements see about 30.3% engagement. Ads between levels see 23.8% of players engaging. | Industry |
| Ad completion | Rewarded videos are completed 75.8% of the time | Industry (Adjust) |
| Ad revenue | US rewarded video earns per 1,000 views from about $13 to $30 depending on the source. One 2026 benchmark puts the US at $24.39 on iOS and $30.25 on Android. | Industry |
| Ads vs. purchases | Players who watched a rewarded ad were 4.5x more likely to make an in-app purchase, with average spend up 326%. This is correlation only: engaged players do both. | Vendor (Tapjoy) |
| Interrupting play | Showing ads in the middle of a level can lower retention in casual puzzle games by 20-30% | Industry |
| Retention baselines | Median D1 is about 22%, D7 about 4%, D30 about 0.7%. The top 10% of games reach about 40%, 12% and 4%. Word games have historically retained well: a typical word game had 16% D7 retention. | GameAnalytics |

## When to add each wheel

**1. In your roadmap**

- **Phase 1: Economy.** Add coins (earned per level and from bonus words), letter and word hints that cost coins, and rewarded ads ("watch to double your level coins", "free hint"). A coin-doubling offer after a reward is the most popular rewarded video placement in puzzle games.
- **Phase 2: Free daily wheel**, plus extra spins for watching an ad.
- **Phase 3: Milestone wheel** at the end of each chapter.
- **Phase 4 (optional, later): Premium wheel** paid with coins. See the regulations section first.

**2. In the player's lifecycle**

- **Unlock after onboarding**, not on day one. Hexa Sort, for example, unlocks its wheel after 5 completed levels with a progress counter, makes the first spin free with modest rewards, then offers a paid premium wheel.
- My suggestion is around level 5–8, so players already know what a hint is worth.
- Make the first spin a guaranteed welcome prize and label it that way. Don't secretly script it.

**3. Within a session**

- **Daily wheel:** on the home screen when the app opens, with a 24-hour timer.
- **Milestone wheel:** right after the "chapter complete" screen.
- **Never mid-puzzle.** That's the 20–30% retention risk noted above.

## Wheel design (starting values to A/B test)

**Free daily wheel: 8 segments, 1 free spin per day, plus ad spins**

These numbers assume a word hint costs about 100 coins and a letter hint about 50. That's my assumption, not a benchmark.

| Segment | Odds |
|---|---|
| 25 coins | 30% |
| 50 coins | 25% |
| 1 letter hint | 15% |
| 100 coins | 12% |
| 1 word hint | 8% |
| 2× coins for 3 levels | 6% |
| 250 coins | 3.5% |
| Jackpot: 1,000 coins | 0.5% |

- **Average value:** about 63 coins per spin, or roughly half a word hint. That's enough to feel good without making hint purchases pointless.
- **No "nothing" segment.** Every spin pays something.
- **Ad spins:** cap them at 3 per day to start and test 5. Comparable games use 5: Word Search's free wheel allows one daily spin plus up to 5 more by watching ads.
- **Honest visuals:** either size each slice to match its odds, or show an odds list. Equal-sized slices that hide a 0.5% jackpot mislead players.
- **Animation:** start slow, speed up mid-spin, then slow down near the prize. As noted above, the anticipation is what drives the effect.
- **Variety:** change the featured top prize daily, as Idle Miner Tycoon does. Run themed wheels for holidays.

**Milestone wheel (each chapter):** a richer table with an average around 150–200 coins, and hints making up 40% or more of the prizes. This ties the reward to skill and progress rather than just logging in.

**Premium wheel (only if you add one later):**

- 1 spin per day, paid with coins.
- Odds always shown.
- At least one big prize. For comparison, Word Search's premium wheel lists coin packs at 50%, power-up packs at 45%, and an XL bundle at 5%.

## Regulations for paid spins

You said your audience is adults worldwide. Even so, these rules apply once spins cost money or bought coins.

- **App Store and Google Play:** both require that randomized items sold for purchase disclose the odds of each item type before purchase. Developers have read Apple's rule as covering spins bought with in-game premium currency, not only real money.
- **Europe (PEGI, June 2026):** PEGI's definition of paid random items names prize wheels explicitly, alongside loot boxes and gacha. Such games get a minimum PEGI 16 rating by default. The new criteria also look at time-limited offers and daily-return incentives, and time- or quantity-limited offers alone trigger PEGI 12.
- **Australia:** games with chance-based in-game purchases are rated at least M (not recommended under 15).
- **Brazil:** since March 2026, loot boxes are prohibited in games accessible to minors.
- **US (FTC):** in the Genshin Impact case, the FTC objected to misleading odds and unclear costs to win prizes. The $20M settlement requires the publisher to disclose loot box odds and exchange rates for multi-tiered virtual currency.
- **Player harm:** across Zendle's studies, higher loot box spending went with more severe problem gambling. The same research suggests real-money sale is what drives the link, regardless of other features.

**What this means for you:** a free wheel, plus spins earned by watching ads, gets most of the retention and ad revenue without the rating jump. I'm not a lawyer, and whether an ad-funded spin counts as "paid" under each country's rules is worth confirming before launch.

## How to measure it

- **Run a controlled test.** Keep a control group so results can be compared against a baseline. Start with 10–20% of players without the wheel.
- **Main metrics:**
  - D1, D7 and D30 retention
  - sessions per active user
  - share of daily players watching rewarded ads (goal: 30% or more)
  - ad revenue per active user
  - hint usage and purchase conversion, once purchases exist
- **Warning signs:**
  - coins piling up because the wheel gives too much (hint purchases fall, puzzles feel trivial)
  - longer level times
  - more uninstalls or 1-star reviews mentioning ads

## Open decisions for you

1. What a hint costs, and how many coins a level pays. Every wheel value above scales from these.
2. Whether to commit to never selling spins, which keeps a lower age rating, or plan for a premium wheel and accept PEGI 16 and the extra compliance work.
3. Which ad network to use: AppLovin MAX, LevelPlay or AdMob. All support rewarded video.
