# Coins pile up with little to spend

Status: done
Type: task
Priority: P2
Kind: balance

## What
One Fine clear paid 264 coins (Meadow), 160 (Chili Ridge), 963 (Frost Hollow, Rich day). Frost pays ~3× per kill vs Meadow floor 2 even without Rich. After the slice: 1,432 coins and nothing left worth buying.

## Repro
Clear each area once; compare coins with the shop's total cost.

## Where
`RunRules.KillCoins`, `dungeonKillCoinMult`, route `coinMult`.

## Acceptance criteria
- [ ] Coin income matches a planned spend curve through the slice

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) `killCoinPerDiff` 4 → 2; Frost Hollow `coinMult` 1.3 → 1.1. Re-play Frost Hollow paid 323 (was 963 on a Rich day).
