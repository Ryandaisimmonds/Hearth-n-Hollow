# Mixed messages for locked skills

Status: needs-triage
Type: task
Priority: P3
Kind: bug

## What
HUD says Q is locked ("Reach Meadow floor 3") but pressing it says "No second skill equipped". The Space slot shows the dash icon with no visible padlock while the hint says boots are needed.

## Repro
Start a run before buying boots or reaching Meadow floor 3; press Q and Space.

## Where
`DungeonScreen` lock labels; `PlayerController.TrySkill`.

## Acceptance criteria
- [ ] Pressing a locked key gives the unlock hint
- [ ] Padlock visible on the dash slot

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Pressing a locked L now shows how to unlock it. The dash padlock code looks right; I couldn't re-check it in play (my test profile already had boots).
