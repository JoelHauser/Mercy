# Current status

Update this file at every task boundary (replace, don't append a transcript). Use the four levels
exactly: **implemented** / **build passed** / **simulation passed** / **verified in raid** (log or
Joel's eyes). Release history lives in `docs/history/`.

Last updated: 2026-12-11 ~01:10 (1.1.0 tested in raid 2026-12-10, allies added; LEAVING OFF: scenario spawn stall, see "Objective in progress").

## State of the code

| Version | Where | Level |
|---|---|---|
| 1.1.0 (in progress, version stays 1.1.0 by Joel's call) | main (this commit); Joel tests in **H:/SPT4.1.X FIKA** (loads faster), which is currently on E7F44475 (first ally build) for a spawn A/B test; the latest build of this code (58A965CA) was installed there before | 1.1.0 checklist mostly **verified in raid** 2026-12-10 (FIKA install): menu, Move there, Patch yourself up + dropped meds (after two fixes: GetRootItem only climbs merged containers -> Carried used IsChildOf; meds must list the DamageEffect: Medic.Cures), give-back of unused meds, trust x0.60, Follow catch-up with arms down (Joel: works as intended), friendly truce + bottom-right notification fired. **Allies** (docs/plans/1.2.0-allies.md, Allies.cs) **build passed**; first ally raid verified joins / Take point / Split up / Regroup orders; movement rework (heading from your movement, settle/sprint hysteresis, 2.5 m personal space), Take point = his own AI, kill-turns-squad (Truce.OnDeath) and the spawn LoadState diagnostic NOT yet seen working in game |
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

**LEAVING OFF HERE (2026-12-11 ~01:10)**: debug scenario spawns stall in the FIKA install.
- Symptom: Mercy scenarios ask for bots; profiles take 11-88 s or never arrive within the 30 s
  timeout. Started ~00:15-00:20 on 2026-12-11; worked all evening before (1-3 s).
- NOT Mercy's code (proven twice): the pre-ally build 2B644C3D (spawned fine at 23:49) and the first
  ally build E7F44475 (spawned a PMC squad at 00:10) both stall now. No spawn code changed since e861f1a.
- Not Smoker, not ODT-EngineFixes (stalled with both removed; Smoker is still out of the FIKA install,
  ODT is back in). Server is fine: the scenario timeout diagnostic (ScenarioSpawner.LoadState) showed
  338 profiles cached and all 4 bots stuck **loading gear models** (BotProfileClient.CreateProfile ->
  ObjectsFactory.LoadBundlesAndCreatePools), frame 17 ms, Joel plays with AI amount none.
- Changed around then: Joel's graphics settings (FIKA SPT_Runtime/user/sptSettings/Graphics.ini written
  00:17:16; MipStreaming was false: turning it on halved the wait but didn't fix it; buffer/IO 32/768 vs
  main install 48/1024, SSR Ultra, LodBias 3.5). Joel doubts a graphics cause.
- Next: (1) the same PMC squad scenario in the main install H:/SPT4.1.X (old Mercy, untouched
  graphics) to split FIKA-install vs PC/game-wide; (2) PC restart; (3) then reinstall the latest
  build (58A965CA = this commit) in the FIKA install.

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

1. Resolve the spawn stall (Objective in progress), then reinstall this commit's build in the FIKA install.
2. Joel runs the allies checklist; fix what the raid shows.
3. Release 1.1.0 (with allies) when Joel asks; MOD-PAGE and docs/history/releases-1.1.md need the
   allies, friendly truce, give-back and meds fixes added.
