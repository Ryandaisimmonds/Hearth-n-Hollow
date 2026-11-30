# Bosses die in about 5 seconds

Status: needs-triage
Type: task
Priority: P1
Kind: balance

## What
Bramble Sow (59 HP) died in 4.4 s for 2 HP lost; Hoarfrost Alpha (118 HP) in 5.0 s for 4 HP lost, both with a Fine tray. Design v2 wants bosses to be planned set pieces.

## Repro
Clear Meadow floor 3 and Frost Hollow floor 3 with a Fine tray and the starting kit.

## Where
Boss HP = (6 + 3×diff) × hpMult × 1.5 (elite) × 2.5 (bossHpMult).

## Acceptance criteria
- [ ] Boss fights last long enough to read and respond to their patterns
- [ ] Prep (meals, element) changes how hard the fight is

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) `bossHpMult` 2.5 → 6 (Sow 140 HP, Alpha 284 HP). Re-play: Bramble Sow still went down in ~5 s with a Fine tray and the ultimate; the Alpha killed the bot (it walked in on 15 HP). Your call on the Sow: more HP, armour, or a phase.
