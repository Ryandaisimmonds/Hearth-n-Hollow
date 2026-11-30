# Holding attack stun-locks normal monsters

Status: needs-triage
Type: task
Priority: P1
Kind: bug

## What
Every hit on a non-elite, non-boss monster puts it into a 0.16 s stagger with knockback, which cancels its windup. The ladle swings every 0.38 s and holding J auto-repeats, so 0.3-0.6 s windups rarely land.

## Repro
Pack a Fine Herb Stew + Mushroom Skewer + Herb Butty, enter Frost Hollow, stand on monsters and hold attack. The test bot cleared all 3 floors losing ~4 HP to monsters. An idle player with the same tray dies on Meadow floor 1 in ~20 s.

## Where
`EnemyController.TakeHit` sets `St.Stagger` on every non-elite hit.

## Acceptance criteria
- [ ] Normal monsters can still finish attacks against a player who holds attack
- [ ] Decide the stagger rule (e.g. stagger cooldown, poise, or windups that can't be interrupted)
- [ ] Re-run the bot playtest and the balance report

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Normal monsters can't be staggered while winding up or striking, and after a stagger they ignore the next for 0.9 s (`EnemyController.StaggerGuard`). Re-play: Meadow still takes almost no damage (Fine-tray hits one-shot most Meadow monsters); Frost Hollow floor 3 now hurts (41→15 HP over the floor). Next lever if wanted: knockback strength or normal-monster HP.
