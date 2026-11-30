# Kitchen can't go past level 2 in the slice

Status: done
Type: task
Priority: P2
Kind: bug

## What
Station level 3+ and pantry level 3+ need Fieldstone and River Clay, which no slice area drops (Meadow: timber; Chili: ember coal; Frost: ember coal, iron scrap).

## Repro
Clear all three areas repeatedly; Fieldstone/Clay never appear.

## Where
`stationTiers` / `pantryTiers` in content; area `materialIds`.

## Acceptance criteria
- [ ] Every slice upgrade is reachable with slice materials

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Meadow drops timber + fieldstone, Chili Ridge ember coal + clay. Test: `Ticket08_10_TheSliceHasItsMaterialsAndSalt`.
