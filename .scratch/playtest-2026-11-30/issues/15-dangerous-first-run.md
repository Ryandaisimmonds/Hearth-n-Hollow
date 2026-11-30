# Dangerous day can roll on the first Meadow run

Status: done
Type: task
Priority: P2
Kind: design

## What
Each area has ~12% chance a day of Dangerous (+1 difficulty, double elites), and storms make every route Dangerous. Happens right after the fall.

## Repro
Start a new game, die in the fall, check the Route board over a few days.

## Where
`Economy` route offers (`routeModChance`).

## Acceptance criteria
- [ ] No route mod before the first boss (or similar guard)

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) No route mods until your first boss. Test: `Ticket15_NoRouteTwists_BeforeYourFirstBoss`.
