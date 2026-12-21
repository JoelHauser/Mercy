# Mercy 1.1.x

## 1.1.1 (released 2026-12-20, tag v1.1.1, GitHub Latest; DLL 563279E4 = the build Joel ran in FIKA)

Pre-release v1.1.1-beta.1 first (same day); the full release adds the procedural wave (the game's
FriendlyGesture dropped the empty left hand to the belt), the knockdown debug key and the overlay's
lying-down marker. Joel: everything verified in game except a Euphoria knockdown (his Euphoria cfg had
"Chance to go down" 0); Euphoria now listed as supported on the mod page.

From a player's video (SAIN on), Forge issues #2 and #3, and Joel's requests. Built without allies.
None of it run in a raid yet except where Joel reports otherwise later.

- Leftover movement after giving up: SAIN steers by Player.Move(dir), which persists; Mercy's Start/Hold
  never zeroed it (StopMove doesn't), nor a leftover BotMover path. A man who gave up mid-run kept running
  with his hands up or slid on his knees. `SurrenderLogic.StopForeignMove`; kneel waits on real speed and
  stands him up if carried > 0.5 m.
- Prone: hands down while HandsPose.Down (prone, ProneIdle/ProneMove/Transit2Prone/Prone2Stand, or a
  Euphoria knockdown); lies 0.6-1.4 s, gets up, then raises his hands; get-up retries every 3 s past 4 tries.
- Order menu aims at the Ribcage bone (Perception.Body), not a fixed 1.2 m: crouched/kneeling men up close
  and prone men at any range missed the 15 deg cone (Forge #3).
- Euphoria-Style Ragdolls (Forge #2): EuphoriaAdapter (Knockdown.IsActive by reflection): no surrender
  while knocked down, no pose on its ragdoll.
- Wave: the prisoner's own choice, never with the middle finger. Procedural on the raised left forearm
  (Gestures.WaveAngle in ArmPose): 3 swings in 1.4 s, -6..+34 deg outward.
- Debug: Test: surrender mid-run key, Test: surrender lying down key, Test: wave key, Test: surrender after a
  knockdown key, Test: stop leftover movement; overlay marks lying-down / knocked-down prisoners. Bound settings 63 -> 69.

## 1.1.0 (released 2026-12-18, tag v1.1.0)

Joel 2026-12-11: ship the prisoner features now; the friendly squads and allies ship in a later
update. The release build leaves them out with a compile switch (see below). Plan:
docs/plans/1.1.0.md (from the Forge comments). Allies plan: docs/plans/1.2.0-allies.md.

In the release (each item verified in raid 2026-12-10, FIKA install, unless marked):

- Patch yourself up (menu 0): he treats his wounds with his own meds, arms down (Medic.cs).
- Meds you drop near a wounded prisoner: he decides whether to take and use them; unused meds you
  gave are dropped back at his feet.
- Treated prisoners trust you: openings x0.6, Stay window x1.5, and after Let go a truce with you
  for `Treated: truce after release (s)` (120). The release uses `Truce.Between` (him only, no
  notification); the friendly-squad path (`Truce.Friendly`) is in the allies build only. The
  `Truce.Between` path itself has not been seen in a raid.
- Move there (menu 8): aim dot, F sends him, he walks there hands up and waits.
- Stay holds (waits up to 90 s x nerve even if you walk off); Follow 2 m behind, runs to catch up
  past 7 m with arms down, 20 s out of sight allowed.
- Healing fixes: Carried uses CurrentAddress.IsChildOf; meds must list the DamageEffect they cure.
- Own gun when you're out of sight (Joel 2026-12-18: prisoners left while he healed behind cover
  wandered off and stayed unarmed). Three refusals fixed: LeftDecide rolled 'get his gun' weakly (12 m,
  x0.9); Decide refused his gun within 20 m of where he last saw you / a route within 8 m of it; the
  after-hand-back fetch (Escape.TryStartFetch, the usual path: quick hand-back comes first) needed the gun
  in his sight and a route clear of your last spot. Now (Joel: no timer, the bot has the choice): the moment
  you're out of his sight he makes ONE weighted choice (SurrenderLogic.OwnGunOdds = the LeftDecide weights,
  average fight: nerve 0.2 ~0.68, nerve 0.9 ~0.81; SurrenderState.OwnGunChoice, logged 'chooses to ...').
  Yes: 15 m in LeftDecide, 30 m reach in Escape.TryOwnGun, no line of sight to the gun needed, your last
  spot doesn't bar it. No: his gun is skipped for the rest of that release. Still barred: escapes (not
  CalmFlight), you able to see him or the gun, you within 6 m of it. Setting `Own gun: may go back when you
  are out of sight` (on). Built 2026-12-18, not yet run in game.
- Settings clean-up (Joel 2026-12-18: 400+ hidden settings, most not needed): 398 advanced settings became
  `Fixed<T>` values at their defaults (Settings.cs; description kept as a comment). Bound now: 56 everyday +
  7 advanced (SAIN personality/suppression, ORBIT keep awake, both layer priorities, nerve override pair);
  promoted to everyday: Boss base chance, Bot-held prisoners at once, Own gun: may go back when you are out
  of sight. Settings.Migrate's old steps dropped (all moved Fixed values). Settings.DropRemoved removes the
  orphaned lines from an older cfg on first start. Joel's two cfgs differed from defaults only in everyday
  keys (debug keys, overlay, scenario tools + key), so nothing of his is lost. Release DLL 92F5F529.
- Truce fix (from the allies raids, applies to every truce): a truce ended by a hit or a kill now
  makes each side an enemy at once (`Truce.TurnOn`: lifts the scenario observer override, clears
  the ignore flag, `BotsGroup.AddEnemy`). Seen working in the allies raid 2026-12-11.

The allies switch:

- `Mercy.csproj`: without `-p:Allies=true` the build drops Allies.cs and AllyTalk.cs and compiles
  AlliesOff.cs (an inert `Allies` with the same surface: nobody ever becomes an ally). `#if ALLIES`
  hides the ally settings, `Treated: friendly for the rest of the raid`, the Ctrl+Y / Ctrl+B debug
  keys and the ally layer registration. The release DLL was checked: no AllyLayer, AllyTalkPatch,
  Mercy_Ally or ally config text.
- Allies build for testing: `dotnet build src\Mercy\Mercy.csproj -c Release -p:SPTPath=H:\SPT4.1.X -p:Allies=true`.
  pack.ps1 always packs the release (no allies).
