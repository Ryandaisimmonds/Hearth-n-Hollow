# One counter meal does nothing against Cold

Status: done
Type: task
Priority: P1
Kind: bug

## What
`DungeonHazardTick` does `Max(1, Round(maxHp × pct))`. Below ~94 max HP the halved bite (e.g. 0.38 HP) still becomes 1 HP every 2 s, so one ginger meal changes nothing, while the HUD says "Cold · 50% less".

## Repro
Season a meal with ginger, enter Frost Hollow, watch the HP ticks. They match a run without ginger.

## Where
`GameSessionDungeon.DungeonHazardTick`.

## Acceptance criteria
- [ ] One counter meal really halves the drain (e.g. carry the fractional remainder between ticks)
- [ ] HUD text matches what happens
- [ ] Test covering low max HP

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) The hazard carries its fractional bite between ticks (`RunState.hazardCarry`), so one counter meal really halves it. Test: `PlaytestFixesTests.Ticket04_OneCounterMeal_HalvesTheCold`.
