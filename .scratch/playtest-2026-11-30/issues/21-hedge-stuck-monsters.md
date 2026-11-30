# Monsters get stuck behind hedges

Status: done
Type: task
Priority: P3
Kind: bug

## What
Chasers walk straight at you, so a slime behind a hedge wall stays put and the room won't clear until you walk round.

## Repro
Meadow rooms with hedge rows (Arena_Cross); stand across a hedge from a slime.

## Where
Enemy movement in `EnemyBehaviour.cs`.

## Acceptance criteria
- [ ] Simple steering round obstacles, or come for the player after N seconds stuck

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Wall avoidance commits to a side for 1.2 s and tries the other side when blocked.
