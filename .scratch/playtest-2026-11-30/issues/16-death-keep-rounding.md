# Dying keeps nothing from small stacks

Status: done
Type: task
Priority: P2
Kind: balance

## What
The 25% keep is rounded down per stack, so stacks of 1-3 are lost entirely. First death lost 2 berries + 1 mushroom, kept nothing.

## Repro
Die with small stacks in the bag.

## Where
`Economy.SettleRun` (`deathKeepFraction`).

## Acceptance criteria
- [ ] Small stacks keep something (round up, or keep per bag)

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Death keep rounds to nearest (a stack of 2–3 keeps one). Test: `Ticket16_ASmallStack_KeepsSomething_WhenYouFall`.
