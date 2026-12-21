# Current status

Update this file at every task boundary (replace, don't append a transcript). Use the four levels
exactly: **implemented** / **build passed** / **simulation passed** / **verified in raid** (log or
Joel's eyes). Release history lives in `docs/history/`.

Last updated: 2026-12-11 ~13:20 (scenario spawn stall solved: NVIDIA cap + Smooth Motion, not Mercy; next: allies checklist).

## State of the code

| Version | Where | Level |
|---|---|---|
| 1.1.0 (in progress, version stays 1.1.0 by Joel's call) | main (this commit); Joel tests in **H:/SPT4.1.X FIKA** (loads faster), which is currently on E7F44475 (first ally build) for a spawn A/B test; the latest build of this code (58A965CA) was installed there before | 1.1.0 checklist mostly **verified in raid** 2026-12-10 (FIKA install): menu, Move there, Patch yourself up + dropped meds (after two fixes: GetRootItem only climbs merged containers -> Carried used IsChildOf; meds must list the DamageEffect: Medic.Cures), give-back of unused meds, trust x0.60, Follow catch-up with arms down (Joel: works as intended), friendly truce + bottom-right notification fired. **Allies** (docs/plans/1.2.0-allies.md, Allies.cs) **build passed**; first ally raid verified joins / Take point / Split up / Regroup orders; movement rework (heading from your movement, settle/sprint hysteresis, 2.5 m personal space), Take point = his own AI, kill-turns-squad (Truce.OnDeath) and the spawn LoadState diagnostic NOT yet seen working in game |
| 1.1.0 | main fa41d0c, tag v1.1.0 (re-pointed 2026-12-18 for the settings clean-up), GitHub release (Latest), DLL 92F5F529; installs still hold 36C3DC35 (pre-clean-up) | prisoner meds, Patch yourself up, Move there, Stay/Follow fixes, truce fix, own gun when you're out of sight (one choice); allies left out (compile switch). Run in game 2026-12-10/11 except the 120 s treated truce and the out-of-sight gun choice |
| 1.0.0 | main, tag v1.0.0, GitHub release (Latest) 2026-11-22; packed + installed 2026-11-22 (hash-verified; 0.31.8 DLL + cfg in that session scratchpad `backup-0.31.8`) | 0.31.8 code with the version bumped; 0.31.8 verified in raid (log, 2026-11-22, COMET 1.0.0 on): 8 natural surrenders, 3 bot custodies, 1 clean walk-up (8.5 m), 1 straight-line gun fetch, 0 Mercy/COMET warnings, 0 leaks. Still unseen: the walk-up `stuck (...)` detail (no stall happened) and the fetch detour/door paths |
| 0.31.8 | main (committed + pushed 2026-11-22, no tag/release); packed + installed 2026-11-22 (hash-verified; 0.31.7 DLL + cfg in that session scratchpad `backup-0.31.7`) | build passed; gun fetch route-length rule, door waits in fetch/keep-away stall clocks, captor walk-up stall diagnostics; COMET recognition checked (no change); not run in game |
| 0.31.7 | main @ da7051d (pushed 2026-11-22, no tag/release); packed + installed 2026-11-22 (hash-verified; 0.31.6 DLL + cfg in that session scratchpad `backup-0.31.6`) | build passed; COMET 1.0.0 compatibility: CometAdapter keeps COMET movement recovery off bots a Mercy layer drives (lookup replayed on installed COMET.dll); notes releases-0.31.md, docs/engine/integrations.md; verified in raid with COMET 1.0.0 (log, 2026-11-22): COMET escape runs and captor walk-ups uninterrupted, 0 leaks/errors |
| 0.31.6 | main @ 09373e7 (pushed 2026-11-22, no tag/release; 0.31.4 + 0.31.5 included); packed + installed 2026-11-22 (hash-verified; 0.31.5 DLL + cfg in that session scratchpad `backup-0.31.5`) | build passed; fetch empty-hands root cause, meds/stim wait, bolt route next frame, opening checks capped; 0.31.5 captor aim + ignored surrender + truce verified in raid; 0.31.6 not run in game |
| 0.31.5 | UNCOMMITTED on top of main @ b405669 (with 0.31.4); packed + installed 2026-11-22 (hash-verified; 0.31.4 DLL + cfg in that session scratchpad `backup-0.31.4`) | build passed, cfg bind 441 -> 445, FleePoint equivalence sim 20,000/20,000; captor aim (threat-timed), route search best-first, menu prewarm, Draw timer; not run in game |
| 0.31.4 | UNCOMMITTED on top of main @ b405669; packed + installed 2026-11-22 (hash-verified; 0.31.3 DLL + cfg in that session scratchpad `backup-0.31.3`) | build passed; fixes from the 0.31.3 Customs test raid (late gun dropped, hide wait, fetch hands-wait cap, give-up diagnostics); 0.31.1-0.31.3 fixes verified in raid; not run in game |
| 0.31.3 | main @ fc9d47e (pushed 2026-11-22, no tag/release; 0.31.0-0.31.2 included); packed + installed 2026-11-22 (hash-verified; 0.31.2 DLL + cfg in that session scratchpad `backup-0.31.2`) | build passed; order menu off while Hide all Mercy UI is on (0.31.2 let an invisible menu take F near prisoners); not run in game |
| 0.31.2 | UNCOMMITTED on top of main @ 77dd8bc; packed + installed 2026-11-22 (hash-verified; 0.31.1 DLL + cfg in that session scratchpad `backup-0.31.1`) | build passed, cfg bind 439 -> 441 (2 keys added); Hide all Mercy UI setting + Insert key; not run in game |
| 0.31.1 | UNCOMMITTED on top of main @ 77dd8bc; packed + installed 2026-11-22 (hash-verified; 0.31.0 DLL + cfg in that session scratchpad `backup-0.31.0`) | build passed; empty automatic fast-forwarded out of AutomaticFireOperation before the drop; released men no longer get a weapon change while healing (WeaponState.MaybeChange); not run in game |
| 0.31.0 | UNCOMMITTED on top of main @ 77dd8bc; packed (`dist/Mercy-0.31.0.zip`) + installed in H:/SPT4.1.X 2026-11-22 (hash-verified; 0.30.2 DLL + cfg in that session scratchpad `backup-0.30.2`); notes docs/history/releases-0.31.md | build passed (Debug + Release, 0 warnings), cfg bind 439/439 unchanged; opening hide search deferred, Verbose skip-log dedupe, F12 103 -> 50 visible; not run in game |
| 0.30.2 | main @ 8a60172 (pushed 2026-11-21, no tag/release); packed + installed 2026-11-21 (hash-verified); notes docs/history/releases-0.30.md | build passed, tools/bosstest 55/55; 0.30.1 loose-gun pick-ups, area lock and calm-hide Decide verified in raid; 0.30.2 (drop trigger fix, released-man gun fetch, COMET target fix) not run |
| 0.30.0 (Mercy) | UNCOMMITTED on top of main @ a8c9252 (0.29.0 + 0.29.1 + rename + Lighthouse fixes + prone get-up); packed + installed in H:/SPT4.1.X 2026-11-21 (hash-verified, HandsAreHigh.dll removed, cfg migrated); notes docs/history/releases-0.30.md | build passed, tools/bosstest 55/55, cfg bind 439/439 on the renamed DLL; boss gate + natural last-survivor roll verified in raid on 0.29.1 (Lighthouse); 0.30.0 itself not run |
| 0.29.1 | UNCOMMITTED on top of main; packed (`dist/Mercy-0.29.1.zip`) and installed 2026-11-21 (hash-verified; 0.29.0 DLL + cfg in that session scratchpad `backup-0.29.0`): unset last-seen position fix, trigger-log wording | build passed (Release, 0 warnings), tools/bosstest 52/52; not run in game |
| 0.29.0 | UNCOMMITTED on top of main; packed (`dist/Mercy-0.29.0.zip`) and installed in H:/SPT4.1.X 2026-11-21 (hash-verified; 0.28.6 DLL + cfg in that session scratchpad `backup-0.28.6`). Notes: docs/history/releases-0.29.md | build passed (Debug + Release, 0 warnings), cfg check passed (2 keys added), tools/bosstest 52/52; not run in game |
| 0.28.6 | main @ a6c0d2f + README e1efe57 (pushed 2026-11-21, no tag/release); packed (`dist/Mercy-0.28.6.zip`) and installed in H:/SPT4.1.X 2026-11-21 (hash-verified; 0.28.5 DLL + cfg in that session scratchpad `backup-0.28.5`) | build passed (Debug + Release, 0 warnings); not run in game |
| 0.28.5 | uncommitted on top of main; packed (`dist/Mercy-0.28.5.zip`) and installed in H:/SPT4.1.X 2026-11-21 (hash-verified; 0.28.4 DLL + cfg in that session scratchpad `backup-0.28.4`) | build passed (Debug + Release, 0 warnings); not run in game |
| 0.28.4 | uncommitted on top of main; packed (`dist/Mercy-0.28.4.zip`) and installed in H:/SPT4.1.X 2026-11-21 (hash-verified; 0.28.3 DLL + cfg in that session scratchpad `backup-0.28.3`) | build passed (Debug + Release, 0 warnings), simulation passed (tools/firesim 13/13); not run in game |
| 0.28.3 | uncommitted on top of main; packed (`dist/Mercy-0.28.3.zip`) and installed in H:/SPT4.1.X 2026-11-21 (hash-verified; 0.28.2 DLL + cfg in that session scratchpad `backup-0.28.2`) | build passed (Debug + Release, 0 warnings); not run in game |
| 0.28.2 | uncommitted on top of main; packed (`dist/Mercy-0.28.2.zip`) and installed in H:/SPT4.1.X 2026-11-21 (hash-verified; 0.28.1 DLL + cfg in that session scratchpad `backup-0.28.1`) | build passed (Debug + Release, 0 warnings); not run in game |
| 0.28.1 | uncommitted on top of main; packed (`dist/Mercy-0.28.1.zip`), installed in H:\SPT4.1.X 2026-11-21 (hash-verified; 0.28.0 DLL + cfg in that session scratchpad `backup-0.28.0`) | build passed (Debug + Release, 0 warnings); no settings changed; not run in game |
| 0.28.0 | main @ 988d6e9 (pushed 2026-11-21, no tag/release); packed (`dist/Mercy-0.28.0.zip`) and installed in H:\SPT4.1.X (hash-verified); 0.27.0 DLL + cfg in that session's scratchpad (`backup-0.27.0`); Joel's cfg not yet migrated (the mod does it at the next launch) | build passed (Debug + Release, 0 warnings), cfg check passed (bind.ps1 + carry.py on a copy of Joel's cfg: 428/428 values carried; merged settings on a synthetic copy); not run in game |
| 0.27.0 | main @ b84c866 (pushed 2026-11-21, no tag/release); packed (`dist/Mercy-0.27.0.zip`) and installed in H:\SPT4.1.X; 0.26.0 DLL + cfg in that session's scratchpad (`backup-0.26.0`) | build passed (Debug + Release, 0 warnings), simulation passed (tools/fingersim/lace.py); Joel: "looks better" in game (2026-11-21) |
| 0.26.0 | main @ 0d1d50e (pushed 2026-11-21, no tag/release); packed (`dist/Mercy-0.26.0.zip`) and installed in H:\SPT4.1.X; 0.25.0 DLL + cfg backed up in that session's scratchpad (`backup-0.25.0`) | build passed (Debug + Release, 0 warnings), simulation passed (overlap.py, releasesim, abandonsim), ORBIT members checked by reflection on the installed DLL; Joel: "looks better" in game (2026-11-21) |
| 0.25.0 | main @ f2a4d51 (pushed, no tag/release) | ran in one raid: LogOutput 2026-11-21 03:31 (3 player-vs-Scav scenarios) + Joel's screenshot (top glove inside the other sleeve) |

No GitHub release exists for any version. Joel decides commits/pushes.

## Objective in progress

**After the pre-release (uncommitted; INSTALLED in FIKA 2026-12-20 as E4800F1B, was 31191379, backup in session scratchpad backup-mercy-fika-3119; FIKA now has Euphoria 0.22.0):** debug **Test: surrender after a knockdown key**
(Ctrl+Shift+], DebugKnockdown.cs; needs Euphoria): knock the armed bot down within 30 s, he tries every frame, refused while
down, surrenders the moment Euphoria lets go (logs the delay). Overlay marks held bots "(lying down)" / "(knocked down:
Euphoria)". Bound settings 69.

**1.1.1 RELEASED 2026-12-20 (tag v1.1.1, GitHub Latest, DLL 563279E4 = FIKA install). 4.1.X main install still 1.1.0 (36C3DC35).**

**Joel 2026-12-20 (after two FIKA raids): everything new in 1.1.1 works in game (leftover movement, mid-run/kneel, prone,
order prompt, procedural wave); Euphoria fixes trusted without a knockdown test (its "Chance to go down" was 0 in the
FIKA cfg, so no knockdown happened). MOD-PAGE: Euphoria moved from "Not compatible" to Compatibility (supported); wave
mentioned. Uncommitted since 1396f6c: procedural wave, knockdown debug key, overlay marker, MOD-PAGE, docs.**

**Wave redone (Joel's raid 2026-12-20: the game's FriendlyGesture drops the empty left hand to the belt and snaps it back):**
procedural now (Gestures.WaveAngle -> ArmPose left forearm about fwd, 3 swings in 1.4 s, -6..+34 deg outward, no game clip,
no left-arm hand-over). INSTALLED in FIKA as 563279E4 (was E4800F1B, backup in session scratchpad backup-mercy-fika-E480),
uncommitted, unrun. Same raid confirmed in the log: leftover-movement stops (held input 1.2/1.0 m/s, mover path 2.5 m/s,
re-applied input 5.4 m/s after surrender) and the lying-down test (hands down, up, raise; 5 re-lays). Euphoria tests not run yet.

**1.1.1 pre-release (2026-12-20): tag v1.1.1-beta.1, GitHub pre-release (1.1.0 stays Latest), asset Mercy-1.1.1.zip. Everything below from 2026-12-20 is in it. FIKA install holds the same code as 31191379 (logs 1.1.0).**

**2026-12-20: leftover movement after a surrender (from a player's video, SAIN on, no log): implemented, build passed, uncommitted, not installed, unrun.**
Seen: a man ordered to kneel slid around at running pace on his knees; men gave up, walked off with their hands
still up, then walked up to the player (likely Mercy's own StayPut walking him back to his spot). Cause in code
(EFT 0.16.9 + SAIN 4.5.1 decompiles): SAIN steers by input (`PlayerMovementController.SetTargetMoveDirection`:
pauses BotMover, `Player.Move(dir)`); `MovePlayerState` keeps that direction until the next Move call, and SAIN
stops ticking once its layers are off. Also BotMover walks any leftover path whatever layer runs. Mercy's Start
never cleared either; `Hold` only stopped our own path (StopMove doesn't zero the input). Fix:
`SurrenderLogic.StopForeignMove` (StopMove + `Player.Move(Vector2.zero)` + sprint off) at the layer's Start and in
`Hold`, logged once ("was still moving when he gave up (a held move input, X m/s, ...)"); `Kneel.TryBegin` waits
on a path or real speed > 0.3 m/s; `Kneel.CheckMoved` zeroes it and stands him up if carried > 0.5 m off the
kneel spot (warning names the active layer). Test: hold up a bot while he runs, then order Kneel; leave one standing.
Debug (Joel asked 2026-12-20; 2 new bound settings in 7. Debugging, 63 -> 65): **Test: surrender mid-run key**
(Shift+[, needs Debug keys) drives the bot under the crosshair as SAIN does (DebugMidRun.cs: mover stopped + paused,
Player.Move forward, sprint) for 1.2 s, then surrenders him mid-run; **Test: stop leftover movement** (default on)
switches the fix off for an A/B (off = the bug).
Prone prisoner (same video: lying prone with his hands "up", took no orders), build passed (Release B966E956), NOT installed, unrun:
order menu aimed at `Perception.Chest` (fixed 1.2 m over his feet, empty air over a prone man, outside the 15 deg cone) ->
`Perception.Body` (Ribcage bone) in OrderMenu.LookedAt/Validate; no pose of ours on a prone body (ArmPosePatch);
GetUpFromProne no longer stops after 4 tries (every 3 s after, quiet; simplified skeleton asked once).
Debug **Test: surrender lying down key** (Shift+], DebugProne.cs; bound settings now 66): lays the bot under the crosshair
down (BotLay.IsLay), surrenders him once prone, re-lays him 5 times after each get-up.
Joel's lying-down test on C628FB3B: he lay down WITH his hands up (IsInPronePose flips at once, the animator lags).
Fixed (Release B1A5F083, INSTALLED in FIKA 2026-12-20, was C628FB3B, backup in session scratchpad backup-mercy-fika-C628; unrun): HandsPose.Down = IsInPronePose or EPlayerState ProneIdle/ProneMove/
Transit2Prone/Prone2Stand; while down (s.LyingDown) the arms lower in 0.3 s and nothing of ours is posed (look, kneel,
hands on head, gestures off); raise starts 0.35 s after he is on his feet; first get-up waits 0.6-1.4 s so he visibly lies there.
Wave (Joel): `GestureKind.Wave`, EInteraction.FriendlyGesture (clip tp_gesture_03_friendly 1.3 s; UnityPy streamed curves:
left palm IK target travels 0.13-0.20 m, right 0.04-0.07 m, so the middle finger's left-arm hand-over). One roll per
surrender after the finger's moment, none if he chose the finger (s.DefiantChosen); chance 0.08 x personality (Timmy 1.8 ..
GigaChad 0.4) x (1.2 - 0.4 nerve) x 0.3 if defiant demeanor, max 0.2, cooldown 600 s (BotHistory). Bound: 6. Animations
"Wave" (on) and 7. Debugging "Test: wave key" (Shift+Backspace, no roll). Bound settings now 68.
Forge issue #2 (Euphoria-Style Ragdolls 0.22.0, reporter's codepaste log decrypted): a Scav knocked down by Euphoria gave up
while still a living ragdoll; we dropped his gun from it and posed arms/head on physics bones; Euphoria logged the body
moving while held and its push-up thrown at 7.1 m/s. Fixed (INSTALLED in FIKA 2026-12-20 as 31191379, was 87492894, backup in session scratchpad backup-mercy-fika-8749; unrun; Euphoria not installed
here): EuphoriaAdapter (reflection, EuphoriaStylePhysics.Knockdown.IsActive(Player), source 6ca0fba) -> NaturalGate
KnockedDown, SurrenderInner refuses every source while down, HandsPose.Down true while down. MOD-PAGE still lists Euphoria
as not compatible: Joel 2026-12-20: remove it once it is confirmed working with Euphoria.
INSTALLED in H:/SPT4.1.X FIKA 2026-12-20 as 87492894 (wave + everything above; was B1A5F083, backup in session scratchpad
backup-mercy-fika-B1A5). Unrun, uncommitted.
INSTALLED in H:/SPT4.1.X FIKA 2026-12-20 as C628FB3B (everything above; was B717E4B1, backed up with the cfg in that
session scratchpad backup-mercy-fika-B717). Unrun.
INSTALLED in H:/SPT4.1.X FIKA 2026-12-20 18:02 as B717E4B1 (Release, no allies; was 36C3DC35, backed up with the cfg in that session scratchpad backup-mercy-fika-36C3). Unrun.

**Scenario spawn stall: SOLVED 2026-12-11 13:16 (not Mercy; PC settings).** NVIDIA Smooth Motion (on in the
driver profile since at least 2026-06-01) plus a 120 fps cap in the NVIDIA Control Panel = 60 real fps. Outside
loading screens Diz.Jobs.JobScheduler skips its work while end-of-frame -> LateUpdate >= 1000 / in-game fps
limit (120 -> 8 ms), and bundle loads step through it, so every mid-raid gear load crawled.

| Run (in-game limit 120) | Real fps | Measured / target | Result |
|---|---|---|---|
| cap 120 (12:59) | 60 | 14.1 / 8.0 ms | 129 bundles in 121 s, no squad |
| cap gone (13:16) | ~100 | ~3 / 8.0 ms | squad ready in 9.7 s, 2nd in the same raid 5.7 s |

- Smooth Motion was still on in the driver database after the good run; the removed cap is the known difference.
- Not explained: a run at in-game limit 30 took 24.4 s. Not tested: Smooth Motion + cap with the in-game limit at 60.
- If it comes back: compare real fps with the in-game limit first. The trace used for this (LoadTrace.cs) is removed.
- Next: the allies checklist below. Installed in the FIKA install: AE5A0B0E (clean 103e4a1 build, no trace).

Allies, first raid 2026-12-11 16:32 (FIKA): four problems, fixed in source (uncommitted), installed in the FIKA install 2026-12-11 (SHA256 24FA311A), unrun:
- Turned hostile, never shot back: the squad read "no enemy targeted" for a minute (truce block
  ate their hit reaction; scenario observer override still on). Truce.TurnOn: lift the override,
  clear the ignore flag, BotsGroup.AddEnemy, for every member, on a hit, a kill or a betrayal.
- Talk too much: AllyTalk caps lines at BaseSpeaker.Play (40 s each / 15 s across allies, 5 s in a fight).
- Patch up did one vanilla first-aid pass: now treatment after treatment (wounds to 95 %, destroyed
  limbs) with his own meds via SetInHands, then his gun back.
- Erratic following (follows / with you / gives you room every ~1 s): Follow rewritten on your trail.
- Raid 2 (17:07): Follow, talk, Patch up, hostile, orders (Go here), looting all confirmed by Joel. Then fixed (built, not installed): Take point walked backwards (vanilla patrol, no questing mod) -> Lead: he goes 15 m ahead of you; 0-3 damage grazes always ended it (forgive 0.25) -> grazes forgiven ~70-95 %. Installed FIKA 940A5CA1, unrun.

**2026-12-18: own gun when you're out of sight (in 1.1.0, uncommitted, not installed, unrun).** A prisoner left or let go
makes one weighted choice (braver = more often) the moment you're out of his sight: go back for his own gun or leave it;
never while you can see him or the gun (details in docs/history/releases-1.1.md). dist/Mercy-1.1.0.zip repacked (DLL 36C3DC35), installed in H:/SPT4.1.X and H:/SPT4.1.X FIKA 2026-12-18 (were 1777C2AE).
Test: hold one up, step behind cover, come back: log lines 'chooses to go back for his gun' / 'chooses to leave his gun'.

**1.1.0 release without allies (Joel 2026-12-11).** Allies ship later. The default build leaves them out
(AlliesOff.cs, `#if ALLIES`). Treat + Let go is the 120 s truce with you (`Truce.Between`, never seen in a
raid). `-p:Allies=true` builds the allies in. Packed dist/Mercy-1.1.0.zip (0 warnings, DLL checked for
ally code); notes in docs/history/releases-1.1.md. Installed 2026-12-11 in H:/SPT4.1.X (was 4061D4FF) and H:/SPT4.1.X FIKA (was allies 940A5CA1) as 1777C2AE, unrun; old DLLs + cfg in that session scratchpad backup-mercy-pre-1.1.0.

Allies in-raid checklist (debug keys on: Ctrl+Y make friendly, Ctrl+B ally turns on you):
1. Follow: no running in place, no standing inside you, keeps >= 2.5 m; Regroup the same.
2. Take point / Split up: his own AI (ORBIT/COMET/SAIN) carries on; nobody waits for you.
3. Kill one of a friendly squad: the rest turn at once, "... hostile again" bottom right.
4. Defend you, Hold here, Go here (dot from you, 100 m), Patch up, looting, friendly-fire judgement,
   betrayal (no notice), "re-planned his route N times" lines.

Earlier objectives (0.28-0.31) are in docs/history/releases-0.28.md .. releases-0.31.md.

## What the 0.25.0 raid log showed (verified in raid, log level)

- Hand-off timelines 3.0 s (#1 let go) and 5.2 s (#2 let go, braced rise + hurt leg); an opening
  slip into cover 8.2 s (#2, captor present).
- #1: ORBIT turned him back to his pre-capture objective 3 s after the hand-back; 3 keep-away legs
  each undone by ORBIT; CIRCLED BACK at +46 s (fixed in 0.26.0 at the source).
- Let-go men refuse their own gun ("lies where he was held, off limits"): by design for a Leave
  order (the captor is still there).
- No bot-captor abandonment and no natural surrender in that log.

## What the 0.24.0 raid log showed (verified in raid, log level)

- Working: SAIN layer release, drop timeline (~0.6 s to gun on the ground), "has bullets reads false",
  head rig check, stepping turn ("stepped round 133 deg with the game's turn animation"), kneel and
  rise, hands-up pose numbers, scenario staging/cleanup, ORBIT keep-awake found, SAIN target filter on.
- Fingers: the game's animator writes finger bones every frame (first raid evidence).
- Problems that led to 0.25.0: abandoned prisoners "took it in" 7-10 s (#3, #4, #8); hand-backs came
  11-14 s after leaving captivity; #7 a captor that had walked away was pulled back onto the captor
  layer as a watcher; #6 ORBIT walked a released man back near the capture spot (+84 s, CIRCLED BACK),
  KeepAway then steered him away; released prisoners sat in "SAIN : Combat Layer" targeting the
  ex-captor, sometimes still for 5-14 s (SAIN's own choice; not changed).
- No natural (non-scenario) surrender in that log.

## Needs in-raid verification (nothing below has been seen in game)

0.28.1:
- Keep-away legs (`keeps away, leg N`): a brisk walk; a sprint only while he sees his ex-captor within 30 m.
0.28.0 (test plan in docs/history/releases-0.28.md):
- First launch: `Config layout: 428 saved value(s) moved`; Joel's 10 changed values still set in F12.
- Ignored surrender: `IGNORES the surrender`, prisoner `pays him no attention` -> gun back calmly or
  walk-off, `Truce:` start/end lines, no shots between them, `Truce: ENDED` only on a hit.
0.27.0 (notes in docs/history/releases-0.27.md):
- Laced fingers behind the head (rear/side/front, standing and kneeling, either hand high): fingers
  alternating and across each other, no finger visibly through another, thumbs clear, clean transitions.
0.26.0:
- Hands behind the head (front/side/rear, standing and kneeling, both transitions): no glove in a
  sleeve or through the other hand, top fingers resting on the bottom ones, elbows out and relaxed.
- `ORBIT objective ... dropped` after releases; no `drifting back ... OrbitBrainLayer` / CIRCLED BACK.
- Bot captor walks off leaving the gun: `picks up his X at his feet first`, no shout/turn at the captor,
  then his own AI; covered: `not going for his X at his feet: ... covers him`.
0.25.0:
- Hands one over the other: look on real gloves/sleeves/helmets, front/side/rear; top hand path never
  brushing the bottom hand mid-move; fingers settling as each lands; head still free.
- Abandonment: `notices ... reacts in N s` within ~1-3 s of the captor clearly leaving; no reaction
  when a captor bends for gear beside him; a player aiming at him keeps him put.
- Hand-off: `hand-off timeline` lines; "our layer off (mid-stride)" followed by his AI moving him
  without a stop; Leave by you -> `on his way ... his own AI takes over`.
- F key: opens/confirms; doors/loot/pick-ups never triggered by the same press; holding F doesn't
  repeat; DEBUG take-over of a bot-held prisoner ends the bot's custody cleanly.
- Kneel variants: settled/tense/upright chosen and held; settled refused on slopes/near walls with
  the reason; weight shift before rising; no twisted feet; with hands up and on head.
Older, still open:
- Natural surrender in an ordinary raid: never seen in any log (the only natural-raid log, 0.3.0, had
  rolls at 1-5% that never fired; every later log is scenarios). tools/natsim predicts Scav ~22% /
  PMC ~3% of fast fights with the 0.19.0 defaults.
- Whether SAIN retreats (rather than searches) once HaveBullets reads false; KeepAway vs ORBIT.
- No Profile run exists for any version (all performance claims are by inspection).
- Joel's 0.20.1 report "bots forgot how to fight each other": diagnosed as scenario presets (dry guns
  -> SAIN melee charge, truces by design); open until he compares a raid with no scenarios.
- Looting Bots adapter never run against the real mod; Fika unsupported.

## Next steps

1. In a raid: the out-of-sight gun choice ('chooses to ...' lines) and the 120 s treated truce after Let go.
2. Allies (later update, `-p:Allies=true`): Joel runs the allies checklist; fix what the raid shows.
