# Dead code and unreachable Cook moves

Status: needs-triage
Type: task
Priority: P3
Kind: tidy

## What
`DungeonController.AskLadder` has dead code after a `return` (CS0162); `_calmHealT` is unused (CS0414); the Cook's Skewer Lunge, Frying Pan and Rolling Pin have no unlock entry, so they can't be learned.

## Repro
Compile warnings; check `moveUnlocks`.

## Where
`DungeonController.cs`; `DefaultContent.Classes.cs`.

## Acceptance criteria
- [ ] No warnings
- [ ] Decide: unlock entries for those moves or cut them

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Dead code and unused field removed. Cook's Skewer Lunge / Frying Pan / Rolling Pin still have no unlock: your call to add unlocks or cut them.
