# Playtest fixes (30 Nov 2026)

Tickets from the 30 Nov hard playtest of the vertical slice. Full report: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

Priority: P1 = fix first (combat/balance core, save exploit), P2 = progression, economy, smaller bugs, P3 = feel, UI, polish. Status `ready-for-agent` = clear fix; `needs-triage` = needs Ryan's design call.

| # | Ticket | Priority | Status |
| --- | --- | --- | --- |
| 01 | [Holding attack stun-locks normal monsters](issues/01-stagger-stunlock.md) | P1 | needs-triage |
| 02 | [Bosses die in about 5 seconds](issues/02-bosses-too-short.md) | P1 | needs-triage |
| 03 | [Grand Feast heals 30 HP on a short cooldown](issues/03-grand-feast-heal.md) | P1 | done |
| 04 | [One counter meal does nothing against Cold](issues/04-cold-mitigation-rounding.md) | P1 | done |
| 05 | [Balance simulator is badly pessimistic](issues/05-balance-sim-accuracy.md) | P1 | done |
| 06 | [Quitting mid-run keeps the eaten tray](issues/06-quit-keeps-tray.md) | P1 | done |
| 07 | [Wolves' second bite never lands](issues/07-wolf-double-bite.md) | P2 | done |
| 08 | [Kitchen can't go past level 2 in the slice](issues/08-kitchen-material-cap.md) | P2 | done |
| 09 | [Station upgrades unlock almost nothing cookable](issues/09-upgrades-unlock-nothing.md) | P2 | done |
| 10 | [Several slice ingredients have no recipe](issues/10-orphan-ingredients.md) | P2 | done |
| 11 | [Coins pile up with little to spend](issues/11-economy-coins.md) | P2 | done |
| 12 | [No armour source in the slice](issues/12-no-armour.md) | P2 | done |
| 13 | [Fire infusion is mixed in Frost Hollow](issues/13-fire-infusion-mixed.md) | P2 | done |
| 14 | [Prime cooking is easy and doubles stats](issues/14-cook-quality-trivial.md) | P2 | done |
| 15 | [Dangerous day can roll on the first Meadow run](issues/15-dangerous-first-run.md) | P2 | done |
| 16 | [Dying keeps nothing from small stacks](issues/16-death-keep-rounding.md) | P2 | done |
| 17 | [Run summary points to Berry Hunt](issues/17-summary-berry-hunt.md) | P2 | done |
| 18 | [Cook looks like an orange blob in the dungeon](issues/18-player-sprite-blown-out.md) | P3 | done |
| 19 | [Cooldown text stacks into a tower](issues/19-cooldown-text-spam.md) | P3 | done |
| 20 | [Mixed messages for locked skills](issues/20-locked-skill-messages.md) | P3 | needs-triage |
| 21 | [Monsters get stuck behind hedges](issues/21-hedge-stuck-monsters.md) | P3 | done |
| 22 | [E near the exit opens the bag](issues/22-exit-opens-bag.md) | P3 | done |
| 23 | [Old Ember Path UI in the slice](issues/23-ember-path-leftovers.md) | P3 | done |
| 24 | ["Quiet night" chip shows all day](issues/24-quiet-night-chip.md) | P3 | done |
| 25 | ["Can cook now" filter looks ticked when off](issues/25-can-cook-chip.md) | P3 | done |
| 26 | [Run summary text overlaps goods](issues/26-summary-overlap.md) | P3 | done |
| 27 | [Training yard "Space" key chip wraps](issues/27-space-chip-wrap.md) | P3 | done |
| 28 | [Fall intro banner covers the skill bar](issues/28-fall-banner-overlap.md) | P3 | done |
| 29 | [Nothing marks the end of the slice](issues/29-no-ending-beat.md) | P3 | done |
| 30 | [Dead code and unreachable Cook moves](issues/30-code-tidy.md) | P3 | needs-triage |
