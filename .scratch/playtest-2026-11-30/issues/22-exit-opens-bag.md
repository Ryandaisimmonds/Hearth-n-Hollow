# E near the exit opens the bag

Status: done
Type: task
Priority: P3
Kind: bug

## What
With a full bag, a floor item near the exit wins `TryInteract`, so the bag opens and the game pauses instead of leaving. The 6-slot bag fills by Meadow floor 3.

## Repro
Fill the bag, kill a boss so loot drops near the exit, press E at the exit.

## Where
`DungeonController.TryInteract`.

## Acceptance criteria
- [ ] Exit/ladder win over floor items when the bag is full

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Exit/ladder win over loot underfoot.
