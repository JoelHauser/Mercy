# Mercy

SPT 4.1 client mod (BepInEx + BigBrain): a bot can surrender, drop the weapon in his hands and
put his hands up, then act on his own: break when you give him an opening, retreat when you
leave, and come back armed later. Bots take prisoners too. Repo https://github.com/JoelHauser/Mercy.

Stack: C# (LangVersion latest, net472, `TreatWarningsAsErrors`), Harmony, BepInEx 5, BigBrain 1.5.0
(only hard dependency), Unity IMGUI; EFT 0.16.9.40743 (SPT 4.1.x, de-obfuscated) at
`H:\SPT4.1.X`. Optional at runtime (reflection): SAIN 4.5.1, ORBIT 3.1.1, COMET 1.0.0, Looting Bots, Pit Fireteam.
Offline tools: Python 3 (+UnityPy) and one .NET test (`tools/`). The developer is Joel; he tests in
game and sends LogOutput.log and screenshots.

## SPT 5.0 port (branch spt-5.0, version 2.0.0): read this first

EFT 1.3.5.1.48982, IL2CPP, BepInEx 6, .NET 10. 4.1 lives on main; a 5.0 fix never goes into the 4.1 source unless Joel asks.

**LEAVING OFF (2026-12-22): ON HOLD until DrakiaXYZ releases an official BigBrain for SPT 5.0** (Joel's call). No release before then.
Builds pass (default and `-p:Allies=true`, 0 warnings), SPT analyzer clean, 0 invalid interop calls.

First raid (2026-12-22, Woods, two scenario Scavs, no SAIN/ORBIT), from the log:
- Worked: load, scenario spawns, drop, hands up (both men posed after the arm batch), hands on head, turn around, drop your kit, voice,
  flinch. Follow was ordered on the second man; the log doesn't show whether he did.
- Bug: every bot froze once a dropped gun was picked up (LookSensor.UpdateLook read the destroyed muzzle and threw 1,403 times; that
  aborts BotsController.UpdateByUnity). Fix: `LookFromDeadGunPatch` in WeaponState.cs. Built, NEVER RUN.
- Joel saw the arms go down and back up. Likely the same freeze (broke free, stuck, caught again, arms wait for the meds in his hands).
  Not proven; watch for it on a man who never tried to escape.
- Torso lean 41-43 deg on both: check from the side for a hunched look.
- Not tried: kneeling, bot captors, truces, running away, a far bot, allies, any other mod's 5.0 version.

Mercy.dll was taken out of H:\5PT on 2026-12-22 (Joel's word); NeoMindStd's DrakiaXYZ-BigBrain.dll is still there. Install only with
the game and the server closed.

When the official BigBrain is out:
1. Put it in H:\5PT in place of the fork's DLL. Compare its GUID (xyz.drakia.bigbrain), version and the API Mercy uses (CustomLayer,
   CustomLogic, ActionData, BrainManager.AddCustomLayer / GetActiveLayerName) with the fork's.
2. `scripts\pack.ps1 -SPTPath H:\5PT` (add `-BigBrainDll` if it isn't in the install), then SPTStudy's jitcheck and SPT's analyzer.
3. Merge anything new from main, install, and raid with the checklist at the end of this section.

- Hard dependency: a BigBrain built for 5.0. DrakiaXYZ's releases are 4.1 only; NeoMindStd's branch port/spt5-48982 (PR #14, closed
  unmerged) is what this was written and run against (clone and build: H:\SPTMods\_spt5\SPT-BigBrain, not ours, never ship it).
- Patches: one `MercyPatch` (SPT ModulePatch) subclass per target, enabled by hand in `MercyPatch.EnableAll`, taken off by `DisableAll`.
  SAIN and COMET patches are `MercyTargetPatch`, enabled when those mods are found.
- Arms: nearby players' arms are solved in a native batch AFTER VisualPass. ArmPosePatch poses a man at the end of VisualPass unless
  EnqueueLocalSceneIkPlayer queued him this frame; then ArmBatchAppliedPatch (Player.IkApply) does. The log says which, once per man
  ("posed at the end of VisualPass" / "posed after the game's arm batch"). Never both in one frame: partial weights would blend twice.
- Input: DispatchInput/DeliverInput are inlined (a patch never runs). InputGuard filters after InputPreset.UpdateInput and before
  InputManager.FixedUpdate.
- Hostility: BotsGroup.AddEnemy is gone; Truce/Allies use BotGroupHostility.UpdatePlayerHostilityCollection(..., Enemy).
- Same object: `Il2CppHelpers.Same(a, b)` (pointers), never `(object)a == b` on game objects.
- NonAlloc physics needs Il2Cpp arrays: a managed array is copied and stays empty.
- Unity math goes through UMath.cs (managed copies); Quaternion stays native.

Next raid, in this order: make a man surrender, pick up his gun, look away (he must run, and other bots keep moving); let one go (he
runs); arms on a near and a far bot; the order menu's keys not switching weapons; kneeling; follow; a bot captor; the load log ("shares
its native body" on one of our patches would be a problem).

## Read first

1. This file, then [docs/CURRENT_STATUS.md](docs/CURRENT_STATUS.md) (what is in flight, what is
   verified in a raid, next steps).
2. The row for your task in the lookup table at the end of [docs/CODE_MAP.md](docs/CODE_MAP.md):
   it names the engine reference to read and the files/symbols to start from.
3. Engine facts: [docs/engine/](docs/engine/README.md). Build/checks:
   [docs/testing/build-and-checks.md](docs/testing/build-and-checks.md). In-raid checks and log
   reading: [docs/testing/in-raid-regression.md](docs/testing/in-raid-regression.md).
4. **Leaving off (2026-12-11)**: 1.1.0 + allies ([docs/plans/1.2.0-allies.md](docs/plans/1.2.0-allies.md),
   built into 1.1.0 by Joel's call) committed; Joel tests in **H:\SPT4.1.X FIKA**. The debug
   scenario spawn stall is SOLVED (NVIDIA cap + Smooth Motion, not Mercy). Joel's call 2026-12-11: **1.1.0
   ships WITHOUT allies** (they come in a later update). The default build compiles AlliesOff.cs instead of
   Allies.cs/AllyTalk.cs; `-p:Allies=true` builds them in (docs/history/releases-1.1.md). Full notes and the
   next steps in docs/CURRENT_STATUS.md "Objective in progress". 1.1.0 plan: [docs/plans/1.1.0.md](docs/plans/1.1.0.md).
5. History (release notes, investigations, old test plans; some statements superseded):
   `docs/history/releases-*.md`. Open only when you need why something is the way it is
   (search it for the symbol or version; don't read it whole).

## Build and package (PowerShell; Bash mangles `H:\` paths)

```powershell
dotnet build src\Mercy\Mercy.csproj -c Debug -p:SPTPath=H:\SPT4.1.X   # compile check
.\scripts\pack.ps1 -SPTPath H:\SPT4.1.X            # Release + checks + dist\Mercy-<ver>.zip
.\scripts\pack.ps1 -SPTPath H:\SPT4.1.X -Install   # ...and copy the DLL into the install
```

- csproj default `SPTPath` is `C:\HUH` (work laptop): pass it. 0 warnings is required.
- Version lives twice: csproj `<Version>` and `MercyPlugin.PluginVersion` (pack.ps1 refuses a
  mismatch). Bump both without adding a BOM (PowerShell `Set-Content -Encoding utf8` adds one). Zip = `BepInEx/plugins/Mercy.dll` only: no README, no BigBrain, nothing else.
- Before `-Install`: the game must not be running (`Get-Process EscapeFromTarkov`); back up the
  installed DLL and Joel's cfg to the scratchpad; hash-compare after.
- Config changes: run `tools/cfgbind/bind.ps1` on a COPY of Joel's cfg (details in build-and-checks.md).

## Releases (only when Joel asks)

- Latest: **1.1.1** (2026-12-20, tag `v1.1.1`, GitHub release marked Latest, asset `Mercy-1.1.1.zip`; built without allies).
  Before it the same day: pre-release `v1.1.1-beta.1` (superseded). 1.1.0: tag `v1.1.0`.
  On the Forge: https://sp-mod.com/mod/3447/mercy (comments load lazily: a plain fetch shows none).
- Steps: bump both versions, `pack.ps1 -Install`, update CURRENT_STATUS + `docs/history/releases-<major.minor>.md`,
  commit, `git tag -a vX.Y.Z`, push main and the tag, `gh release create vX.Y.Z dist\Mercy-X.Y.Z.zip --latest`.
- Release notes and [MOD-PAGE.md](MOD-PAGE.md) (the Forge description; Joel pastes it himself) stay short and
  player-facing: what it does, install, controls, compatibility, uninstall. No version history, test results,
  internals or emojis. MOD-PAGE.md's header comment lists what to confirm before posting.

## Engineering rules (every task)

**Game and mod APIs**
- Verify every engine/SAIN/ORBIT/BigBrain symbol and its behaviour in the installed version's code
  (decompile on demand: docs/engine/README.md) before using it. Never invent a method or assume a
  finding from another version applies. Record new verified findings in docs/engine/ with version,
  symbol, evidence and verification level.
- Known traps (details in docs/engine/): `BotOwner.GoToPoint` teleports on failure (use our NavMesh
  path + `Mover.GoToByWay`); bot enemies are keyed by `BotOwner` (use `Perception.PlayerOf/Same`);
  SAIN keeps its own target and swallows `BotTalk`/`Player.Say` (use `Speaker.Play`); SAIN's
  `ActiveLayer` flag must be cleared while we hold a bot; `HaveBullets` stays true after a drop
  (WeaponState); `IdlePlayerState.Pickup` ignores its flag (exit only via `LeavePickupState`);
  a Knife is not a Weapon and grenades are never "armed"; the AI root snaps at TrunkRotationLimit 45;
  doors need `DoorOpener.UpdateDoorInteractionStatus` every moving frame; skip the body pose when
  `_bodyupdated` is false; the game may dispatch input before our Update runs; a trigger press
  starts a whole burst (hold-fire needs the per-round burst guard in `Suppression.ShotPatch`, not
  only `TriggerPatch`), and bots' scatter is wider than their look line (`Perception.OnLine` box).

**Hands and inventory**
- One hands request at a time per bot (token, stale callbacks ignored, abandon only after its
  limit). Never stack a drop, draw, reload cut or pick-up on an unanswered one; never cut a running
  transaction; nothing a bot carries is deleted or duplicated (scenario cleanup only removes tracked
  loose scenario items). Hand a bot to the AI only with no hands request of ours open.

**Releasing control (hand-back) must leave nothing of ours behind**
- The registry exit (`SurrenderRegistry.Tick` Finished loop + `Release`/`Unhook`) is the single exit:
  movement (StopMove unless handed back mid-stride on purpose; sprint off), look/turn (TurnDriver.StopNow
  restores TrunkRotationLimit), pose (arms down, kneel pose off first, Fingers.Restore, gestures cancelled),
  custody (Captors.EndCustody: captor layer, Overwatch guard, CaptorLoot job, ORBIT keep-awake),
  hostility (Restraint.Detach for an unarmed release, ForgetPrisoner otherwise; ignore flags and
  GoalEnemy/SAIN guards follow those), events (BeingHitAction / death hooks), ReleaseWatch/Escape start.
  Any new override you add (a patch flag, a layer, a cached decision) needs its removal here and in
  teardown. A layer's `IsActive` must go false as soon as it has nothing to do.
- Never restore stale objectives or targets onto a released bot; we stash none (ORBIT/SAIN keep their own).

**Lifecycle and hot reload**
- Every static registry, cache, Harmony patch, event hook, layer flag or component must be cleared in
  `MercyPlugin.Awake`'s `HotReloadTeardown` list (and on raid change via `EnsureRaid`/`Clear`).
  BigBrain layers can't be unregistered: after teardown old layers must be inert (empty registries).
  New client code ships hot-reload ready from its first commit.

**Dependencies and compatibility**
- BigBrain is the only hard dependency. Everything else optional, by reflection, failing soft with one
  log line. Never `BepInIncompatibility`; never tell Joel to remove a mod; step aside for installed mods.
- Joel runs SAIN + ORBIT 3.1.1 + COMET 1.0.0 (not Looting Bots/Questing Bots). No Fika support.

**Performance**
- Patches on all-player paths and every layer `IsActive` exit on one cheap count first
  (`SurrenderRegistry.Any`, `Restraint.Any`, ...). No LINQ, closures, boxing, string building or
  `FindObjectsOfType` on per-frame paths; NonAlloc physics; heavy path/spot searches through
  `Perception.TakeHeavy`; logs only on events (never per frame), detail lines behind Log/Verbose
  switches. Measured (Profile, 0.28.x raids): ~0.05-0.15% of frame time; heap flat. The ~80-95 ms
  frame every ~10 s is one game GC (present with the mod idle): not ours. Our big single frames are
  event-driven (raid-start prewarm ~20 ms; a surrender with custody): split them across frames (the
  captor decision runs a frame after the surrender, `Captors.TickDue`) rather than adding budgets.
  Profiler detail sections (`Perf.Sec` Kit/Start/Decide) are timed inside others and never summed;
  spike lines say when a GC ran in that frame. Claim a cost as measured only from a Profile line.

**Config**
- BepInEx section/key names must not contain `= \ " ' [ ]` (a throw in Awake kills the plugin
  silently; pack.ps1 checks). Seven sections (0.28.0), one file each (`Settings.1General.cs` ..
  `Settings.7Debugging.cs`), bound in display order. 1.1.0 clean-up (Joel): only ~63 settings are bound
  (56 everyday + 7 advanced: SAIN/ORBIT, layer priorities, nerve override). Every other tuning value is a
  `Fixed<T>` (`X = Fix(default);`, its old description as a comment above it); don't add new settings
  unless Joel asks, and don't turn a Fixed back into `c.Bind` without his word. `Settings.DropRemoved`
  strips the old lines from existing cfgs. Renaming or moving a key
  needs a row in `Settings.Layout.cs` `Moves` (Joel's values live in the old keys). Changed defaults
  migrate through `Settings.Migrate` (Settings.cs) only where still at the old default.
- Never write Joel's cfg yourself from a read that may have failed.

**Behaviour Joel has set (keep unless he changes it)**
- Standing hands-up (not crouched); drop ONLY the weapon in hand; a breaking bot draws the slung gun
  first, then the sidearm, a knife only with no gun. Debug keys off by default; Joel has no numpad
  (menu `/` `.` `=`, digits, F). Scenario-only scopes stay scenario-only (e.g. the spawn magazine-check
  suppression). Never delete files from an SPT install unless Joel names the file.
- Keep-away (`Escape`) avoids the EX-CAPTOR where the man last saw him; the capture spot counts only
  while the ex-captor is near it (SAIN taking a freed man back to his squad is natural, 2026-11-21).
- A bot that never registered a surrender may shoot the man (no decision = no protection); a refused
  surrender may end in a kill logged as a decision. Joel's cfg has Verbose logs on (debug noise).

## Architecture in one screen

- Entry: `MercyPlugin.Awake` binds settings, registers layers (Surrender 95, Captor 70,
  KeepAway 72, Staging 98), patches, teardown. `Runtime.Update` drives the registry, natural checks,
  menu and debug keys every frame.
- Prisoner: `SurrenderRegistry.Surrender` -> `SurrenderState` -> `SurrenderLayer`/`SurrenderLogic`
  phase machine (HandsUp, Retreating, Recovering, PickingUp, Hiding, Regrouping, Rearmed, Released) ->
  hand-back in `SurrenderRegistry.Tick`.
- Captor side: `Captors` (custody, plan, threat), `Encounter` (endings, speech floor), `Judgement`
  (lethal decisions), `Restraint` (hold-fire per observer), `Overwatch` (squad guard), `CaptorLoot`/
  `GearNeeds` (gear), `FireBreak` (incoming fire ends hold-ups).
- Pose: `ArmPosePatch` (VisualPass postfix) runs Kneel/Presence/ArmPose/Fingers in a fixed order.
- Input: `OrderMenu` + `InputGuard`; all orders through `Orders.Give`. Menu (1.1.0): 1 Drop weapons,
  2 Drop kit, 3 Armour off, 4 Follow me / Stay, 5 Get down / Stand up, 6 Hands on head / up, 7 Turn
  around, 8 Move there (`MoveAim`), 9 Let go, 0 Patch yourself up (`Medic`).
- Debug: `Scenarios/` sandbox, `ReleaseWatch`, `SurrenderStats`, `Perf`.
  Full map: docs/CODE_MAP.md.

## Working protocol

- Start with targeted filename/symbol searches (CODE_MAP names them); read the method plus enough
  context to see its callers, the state it touches and its cleanup. Widen only when evidence or a
  shared dependency calls for it; no repository-wide audit for a small fix.
- Logs: search by error text, bot name / scenario tag (`#S3-`), phase arrows, the anchors in
  in-raid-regression.md; read one bot's sequence with enough surrounding lines, never dump the log.
- Don't load generated output (`bin/`, `obj/`, `dist/`, `__pycache__`), binaries, whole decompiles or
  unrelated history.
- Keep related fixes together; no unrelated cleanup or refactors; no behaviour change in a docs task.
- Live raid watching (Joel asks "watch the logs"): `tail -F` delivered no events on this machine.
  Poll instead: a Monitor running a bash loop that every 3 s reads the bytes added since a saved offset
  (offset in a file so a re-armed monitor resumes; restart at 0 if the log shrinks = game relaunched)
  and filters with `grep -aE` / `grep -avE` (`-a` is required: chunks of LogOutput.log read as binary).
  Filter to surrenders, custody, walk-ups, releases, decisions, Mercy/COMET warnings, exceptions,
  RESTRAINT LEAK; skip ORBIT, "no surrender check", "Profile 10 s", "fire +" and the repeated
  acidphantasm-botplacementsystem spawn exception. Report each event in a line or two (Joel wants
  little detail). Changes made mid-raid are built only: install once the game has closed.
- Validate in proportion: Debug build while editing, the tool for the subsystem you changed, cfg bind
  when settings changed, pack when shipping. Don't rerun passing checks without new changes.
- Status words are exact: implemented / build passed / simulation passed / verified in raid. Never
  say something works in game unless a raid log or Joel showed it.
- Report: root cause, changed files, verification done, what still needs a raid. Joel decides when to
  commit and push (use the identity already set in the clone's git config).
- Don't spawn agents for routine work; delegate only with a clear benefit (it costs usage too).
- At a task boundary update docs/CURRENT_STATUS.md (replace, don't append). Put release notes in
  `docs/history/` (newest file) and new verified engine facts in docs/engine/, not here.
