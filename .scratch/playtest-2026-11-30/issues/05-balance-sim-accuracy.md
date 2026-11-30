# Balance simulator is badly pessimistic

Status: done
Type: task
Priority: P1
Kind: bug

## What
The report says Frost Hollow kills 100% of trays, even Prime. In play a Fine tray cleared it easily. The sim leaves out stagger, skills, the ultimate and its heal; lets Cold kill (the game stops at 1 HP); skips Cold's +25% per floor; and counts the wolves' second bite, which can't land (see 07).

## Repro
Hearth & Hollow → Write Balance Report, then compare with a real Frost Hollow run.

## Where
`Scripts/Editor/BalanceSimulator.cs`.

## Acceptance criteria
- [ ] Sim models stagger, skills/ultimate, the real hazard rules and i-frames
- [ ] Report roughly matches real runs (see the playtest report's run table)

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Sim now: Cold never takes your last HP and is +25% per floor and runs over fight time; the Cook's Skewer Toss and (after Meadow) Grand Feast fight and heal; the report lists what isn't modelled (dodging, stagger, knockback). It's still pessimistic: it doesn't dodge.
