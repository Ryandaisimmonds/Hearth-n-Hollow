# Wolves' second bite never lands

Status: done
Type: task
Priority: P2
Kind: bug

## What
`Lunge` fires the second `Bite` 0.2 s after the first, but a hit gives the player 0.6 s of i-frames, so `hits = 2` only matters when the first bite misses.

## Repro
Let a wolf or the Hoarfrost Alpha bite you; only one hit lands.

## Where
`EnemyController.Lunge`, `PlayerController.TakeHit` (`hurtInvulnSeconds`).

## Acceptance criteria
- [ ] Decide: double bite bypasses i-frames, or drop `hits` and raise damage

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Second bite lands after the player's i-frames (`hurtInvulnSeconds + 0.05 s`).
