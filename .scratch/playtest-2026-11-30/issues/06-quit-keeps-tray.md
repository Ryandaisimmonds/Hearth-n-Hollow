# Quitting mid-run keeps the eaten tray

Status: done
Type: task
Priority: P1
Kind: bug

## What
`Profile.packed` is only cleared at `EndRun`, and the game saves on focus loss. Eat the tray, quit before dying, relaunch: the same meals are still packed, and the death penalty is dodged.

## Repro
Set out, quit or crash mid-run, relaunch. Confirmed after an editor crash: profile reloaded with all 3 packed meals.

## Where
`GameSession.StartRun` / `EndRun`; `GameBootstrap.OnApplicationFocus`.

## Acceptance criteria
- [ ] A run in progress at quit is settled sensibly (e.g. counts as a fall or the tray is spent at set-out)
- [ ] Save test for it

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) The tray leaves the profile at set-out (`GameSession.StartRun`). A quit mid-run now loses the meals instead of refunding them. Test: `Ticket06_TheTrayIsSpent_WhenYouSetOut`.
