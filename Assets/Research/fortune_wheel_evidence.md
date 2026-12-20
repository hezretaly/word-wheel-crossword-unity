# Fortune wheel: evidence for the weakly supported choices, and what to change

`fortune_wheel_plan.md` marked several choices as resting on one game's example, a recommendation, or nothing. This document researches each one and says whether to keep it, change it, or drop it.

**Labels:**
- *Field* means a real-world experiment with customers or players.
- *Lab* means a controlled study in a laboratory.
- *Industry* means vendor or practitioner data, usually correlations rather than controlled tests.

Researched on 2026-12-20. Where I only read summaries, not the paper itself, the text says so.

## Summary

| Choice | Was | Verdict | New evidence | What to do |
|---|---|---|---|---|
| Wheel opens after level 5 | Weak | Keep, tune later | Medium | Nothing now. Make the level adjustable once analytics exist. |
| "Level 5" label before unlock | Weak | **Change** | Strong | Show progress, "3/5", instead of a fixed label. Add a "next spin" progress row after every level. |
| Welcome spin, always 2 Hints | No study | Keep as it is, **don't enlarge** | Medium | Nothing. A bigger first prize isn't supported. |
| Every slice pays | Recommendation | Keep | Medium | Nothing. |
| Hint prizes go to a stock | Recommendation | Keep | Medium | Watch coin balances once analytics exist. |
| Richer table at world end | Recommendation | Keep | Weak to medium | Nothing. Pair every spin with a visible next goal (see the progress row above). |
| Different top prize each week | Weak | **Do**, with limits | Medium | Rotate the top prize weekly among options of equal value. |
| Holiday wheels | None | Optional, later | Weak (correlational) | A free seasonal look for New Year and Nowruz, with the same odds. |
| Measuring with a control group | Method | **Start now, in two steps** | Strong (method) | First the store dashboards, which need no code. Then Unity Analytics with Remote Config. |
| Daily reset at local midnight | Reasoning | Keep | Medium | Nothing for the wheel. For the daily puzzle, consider a weekly streak freeze. |
| A button, not a pop-up | Reasoning | Keep | Medium | Nothing. |

## 1. When the wheel opens (after level 5)

**What I found:**
- **Apple's onboarding guidance** says to introduce things that aren't crucial only after onboarding. Its example: Two Dots lets players finish several levels before showing premium items. That supports waiting, but it gives no particular level. [Apple: Onboarding for Games](https://developer.apple.com/app-store/onboarding-for-games/)
- **A study of over 45,000 players** (Andersen et al., CHI 2012, *field*) tested eight tutorial designs in three games. Tutorials raised play time by up to 29% in the most complex game, and did nothing significant in the two simple games, whose mechanics players could discover by experimenting. [UW project page](https://grail.cs.washington.edu/projects/game-abtesting/chi2012/)
  - The wheel is simple, so it doesn't need a tutorial. The real reason to wait is the one in the plan: a hint prize means something once the player has used hints.
  - Introducing it at the moment it's earned, on the level-5 complete card, matches the paper's point that learning in context works better.
- **No source gives a best level.** Several guides say to measure retention around feature gates and adjust.

**Verdict: keep level 5.** Treat it as a setting to tune, not a fact (see section 9).

## 2. Showing progress toward rewards

The plan shows a fixed "Level 5" label on the locked wheel.

**What I found:**
- **Goal gradient** (Kivetz, Urminsky & Zheng 2006, *field*): in a real café's "buy 10, get 1 free" programme, customers bought coffee more often the closer they were to the free one. In an online song-rating programme, people visited more often, rated more per visit and kept going longer as they neared the reward. [Columbia summary](https://business.columbia.edu/faculty/research/goal-gradient-hypothesis-resurrected-purchase-acceleration-illusionary-goal), [paper](https://business.columbia.edu/sites/default/files-efs/pubfiles/1200/goalgradient.pdf)
- **Endowed progress** (Nunes & Drèze 2006, *field*): at a car wash, a 10-stamp card with 2 stamps already given got more people to finish than an 8-stamp card, even though both needed 8 washes. Visible progress itself increases persistence. [Paper (PDF)](https://msbfile03.usc.edu/digitalmeasures/jnunes/intellcont/Endowed%20Progress%20Effect-1.pdf)
- **Unity's first-time-experience tips** say to show players what there is to unlock and a clear path to it. [Unity](https://unity.com/how-to/10-first-time-user-experience-tips-games)
- **Pausing after a reward** (behaviour research, *lab*, animals): after a reward, subjects pause before working again, and the pause depends on how far away the next reward is. That suggests the moment after a spin is when players are most likely to stop. Showing the next goal straight away counters that. [Review, PMC](https://pmc.ncbi.nlm.nih.gov/articles/PMC2395348)

**Verdict: change.** Progress toward a reward is one of the best-supported findings here.
- The locked wheel tile and daily card should say "3/5", not "Level 5".
- Every level-complete card should show progress toward the next spin.
- **Not doing:** faking a head start, the car-wash trick. Starting at 0 and counting real levels is honest and still uses the goal-gradient effect.

## 3. The welcome spin (always 2 Hints)

**What I found:**
- **Big early wins** (Kassinove & Schare 2001, *lab*, 180 people on a slot machine): a large early win had **no** significant effect on how long people kept playing. [Summary and citations](https://link.springer.com/article/10.1007%2Fs10899-019-09891-8)
- **Near misses** in the same study did raise persistence, most at 30% of spins. That's a gambling hook the plan already rules out.

**Verdict: keep the welcome spin as it is, and don't make it bigger.**
- The evidence says a big first prize doesn't keep players. What the welcome spin is good for is teaching: the first prize fills the new hint stock, so the player sees what a hint prize is.
- Keep it modest, labelled and honest. A larger "jackpot welcome" would be a gambling technique with no benefit.

## 4. Every slice pays

**What I found:**
- **Missing an expected reward** (Amsel's frustration theory, *lab*): when a reward someone expects doesn't come, it produces an unpleasant state of frustration. The effect depends on the reward being expected, and a daily gift is expected. The theory is classic but has competing explanations. [Overview](https://Www.Wikipedia.org/wiki/Abram_Amsel), [2022 review](https://link.springer.com/10.3758/s13420-022-00519-3)

**Verdict: keep.** A daily gift that can be empty punishes the player for coming back.

## 5. Hint prizes into a hint stock

**What I found:**
- **Virtual economies** (Lehdonvirta & Castronova, *Virtual Economies*, MIT Press 2014; I read a summary, not the book): currency comes in through "faucets" and leaves through "sinks". When more comes in than goes out, prices lose meaning and inflation follows. [Book summary](https://www.antoinebuteau.com/virtual-economies-book-summary/)
  - A hint prize is a faucet whose only exit is the hint sink, so it can't pile up as spending money.
- **"House money"** (Thaler & Johnson 1990, *lab*): people treat money they've just won differently from their own, and take more risks with it. Later replications are mixed. [Abstract](https://ideas.repec.org/a/inm/ormnsc/v36y1990i6p643-660.html), [2023 follow-up](https://link.springer.com/10.1007/s11166-023-09411-5)
  - This weakly suggests won hints get used freely, which is the point of them.

**Verdict: keep.** Once analytics exist, check the coin balance at levels 15, 30 and 60. The plan's warning sign is balances growing until hints feel free.

## 6. A richer table at each world's end

No direct study exists on varying prize size by milestone.

- **Goal gradient** (section 2) and **pausing after a reward** both say the most important thing is what follows the reward: a visible next goal.
- The richer world-end table is a reasonable design choice, but it isn't research-backed.

**Verdict: keep.** The progress row from section 2 matters more than the table.

## 7. A different top prize, changing weekly

**What I found:**
- **Varied rewards** (behaviour research, *lab*, small samples of children): Egel 1981 found responding fell off with the same reward every time and held steady when rewards varied. [JABA](https://pmc.ncbi.nlm.nih.gov/articles/PMC1308220)
  - Milo, Mace & Nevin found all four children preferred varied rewards and worked more for them.
  - Bowman et al. 1997 found 4 of 7 preferred variety, 2 preferred the single best reward, and 1 had no preference.
  - Koehler et al. 2005 found variety stops helping when the mix includes rewards people don't want.
- **Novelty** (Wittmann et al. 2008, *Neuron*, *lab*, brain imaging): unfamiliar options attract choices even when they pay the same. [PMC](https://pmc.ncbi.nlm.nih.gov/articles/PMC2535823) A later study found novelty boosts the brain's reward response mainly when rewards are rare (Guitart-Masip et al. 2010), and the top prize is the rare slice.

**Verdict: do it, with two limits taken from the studies:**
- **Equal value:** every option is worth the same, so the odds and the economy don't change.
- **Only wanted prizes:** each option must be something players want.

Example rotation for the daily wheel's top slice: 500 coins, then 10 Letter hints, then 5 Tile hints, changing each Monday. It's computed from the date like the daily puzzle, so it works offline and is the same for everyone.

## 8. Holiday wheels

**What I found:**
- **Industry data (GameRefinery):** over 90% of the top-grossing 100 iOS games run seasonal events, compared with far fewer outside the top 100. That's a correlation: successful games run events, which doesn't show that events make games successful. [GameRefinery](https://www.gamerefinery.com/drive-up-your-revenues-with-seasonal-events/), [prevalence](https://www.gamerefinery.com/in-game-events-market-trends/)
- **Developers' reports:** retention fell in games that ran fewer events or repeated the same ones. These are anecdotes. [PocketGamer.biz](https://www.pocketgamer.biz/mobile-developers-on-in-game-events/)
- **PEGI's 2026 criteria** look at time-limited *offers*, meaning purchases. A free change of look isn't an offer.

**Verdict: optional, low priority.** If done, keep it cosmetic: a seasonal look for the wheel with the same odds. For this game's players, the dates that matter are New Year (the biggest holiday in both Turkmenistan and Russia) and Nowruz (21 March, a national holiday in Turkmenistan).

## 9. Measuring

**What I found:**
- **Apple's guidance:** use App Analytics, and if retention drops between day 1 and day 7, change the onboarding and compare. [Apple](https://developer.apple.com/app-store/onboarding-for-games/)
- **Unity Gaming Services:** Analytics is free up to 50,000 monthly active players. Remote Config and A/B testing are listed as free. [Unity pricing](https://unity.com/products/gaming-services/pricing), [Analytics FAQ](https://docs.unity.com/analytics/FAQ.html)
  - I did **not** confirm how Unity handles consent. That needs checking before release.

**Verdict: start now, in two steps:**
1. **No code: store dashboards.** App Store Connect's App Analytics and the Google Play Console already show installs, sessions and day-1, 7 and 28 retention for players who share data. Record a baseline for each release, so every big change (the wheel, the daily puzzle) can be compared with the one before.
2. **Later: Unity Analytics plus Remote Config.** In-game events would include:
   - `level_complete`
   - `hint_used` (coins or free)
   - `wheel_spin` (which wheel, which prize)
   - `daily_complete`
   - the coin balance at each world's end

   Remote Config would let the unlock level, the odds and the reward amounts change without an app update, and an A/B test could then hold back 10–20% of players as the plan's control group. This needs:
   - an update to the App Store privacy label and the Play data-safety form
   - a privacy policy
   - checking the consent requirements for players in the EU

## 10. Daily reset at local midnight

**What I found:**
- **Habit formation** (Lally et al. 2010, *field*, 96 people): habits formed through daily repetition in a steady context, taking 66 days on average (anywhere from 18 to 254). Missing **one** day didn't significantly harm forming the habit, but very inconsistent people never formed one. [UCL summary](https://www.ucl.ac.uk/news/2009/aug/how-long-does-it-take-form-habit), [BPS digest](https://bps.org.uk/research-digest/how-form-habit)
  - A calendar day gives a steady daily cue, such as "with my morning tea", better than a timer that drifts.
- **Duolingo's published tests (Duolingo blog, plus one secondary figure):**
  - Letting learners hold two streak freezes raised daily active learners by 0.38% (secondary source).
  - A "streak wager" raised day-7 retention by 14%.
  - Separating the daily goal from the streak raised day-14 retention by 3.3%. [Duolingo blog](https://blog.duolingo.com/improving-the-streak), [Making Duolingo](https://making.duolingo.com/how-streaks-keep-duolingo-learners-committed-to-their-language-goals)

**Verdict: keep midnight for the wheel.** A related suggestion for the daily puzzle's streak: Lally's result says one missed day doesn't break a habit, but the current streak resets to 0 after one missed day. A free **streak freeze**, one per week used automatically, would match the research and Duolingo's experience.

## 11. A button, not a pop-up

**What I found:**
- **Nielsen Norman Group** (surveys including 452 US adults, plus years of usability studies): pop-ups are among the most disliked techniques. Modal overlays, which block everything until answered, are the most disruptive, and they're justified only for critical warnings. [NN/g: Popups](https://www.nngroup.com/articles/popups/), [Overlay overload](https://www.nngroup.com/articles/overlay-overload/), [Modal dialogs](https://www.nngroup.com/articles/modal-nonmodal-dialog/)

**Verdict: keep the pulsing button.** A daily wheel isn't critical.

## Implementation plan

Ordered by strength of evidence, then by cost:

1. **Progress toward the next spin.** Strong evidence, small change. *Built 2026-12-20.*
   - Level-complete card: a row of five pips under the title ("Next spin ●●●○○") filling up level by level, which bursts into the Spin button on every fifth level.
   - Locked wheel tile and daily card: "3/5" instead of "Level 5".
   - *Files:* `LevelCompletePanel`, `WheelButton`, `DailyCard`, `GameBuilder`, `Strings`.
2. **Store-dashboard baseline.** No code. Note the day-1, 7 and 28 retention for each release in App Store Connect and the Play Console.
3. **Weekly featured top prize.** Medium evidence, small change. *Built 2026-12-20.*
   - A `featuredPrizes` list on `WheelTable` (all of equal value); the top slice's prize comes from the week number.
   - The odds list shows the week's prize.
   - *Files:* `WheelTable`, `WheelSpin` (week index, pure and testable), `FortuneWheel`, `WheelPanel`.
4. **Daily puzzle streak freeze.** Medium evidence, small change. *Built 2026-12-20.*
   - One free freeze per week, used automatically when a day is missed. A snowflake on that day in the week strip.
   - *Files:* `DailySchedule.Streak`, `DailyState`, `DailyCard`.
5. **Unity Analytics plus Remote Config.** Strong method, bigger job.
   - The events above, settings moved into Remote Config, and the privacy label, policy and consent.
   - Then an A/B test with a control group.
6. **Seasonal wheel look.** Weak evidence, optional: New Year and Nowruz.

**Not changing:**
- the unlock at level 5
- the welcome spin, which stays modest
- every slice paying
- the hint stock
- the world-end table
- the midnight reset
- the button instead of a pop-up

## Reward overlap check (2026-12-20)

I checked the code for rewards that stack or pay twice.

**Already safe:**
- **Level 15** gives one spin from the world table, not a level spin plus a world spin.
- **Replays** pay no bonus-word coins and earn no spins.
- **The daily puzzle** pays once per day, across all languages.
- **The welcome spin** is the first spin, once.
- **Spins** are saved together with the level's completion, so closing the app can't lose or repeat one.

**Fixed:**
- **Bonus words were uncapped.** On 7-letter wheels there are 56–61 findable bonus words, and 124 in a Sunday daily puzzle, so a word hunter could earn 1,000–2,500 coins on one level. That's far more than every other reward combined, and it's the plan's "coins piling up" warning sign. Now only the first 5 bonus words of a playthrough pay, up to 100 coins, the same as the daily puzzle's reward. The rest still count and show +0.
- **Level spins once per level number.** Each language has its own progress, so every language replayed all 21 level spins. Now a spin level pays its spin only in the first language that finishes it. Bonus coins still pay per language, because those are new words found.

**Accepted:** moving the phone's date forward gives new daily spins and daily puzzles. Preventing that needs a server clock. The game is offline with nothing to buy, so it only affects the person doing it.
