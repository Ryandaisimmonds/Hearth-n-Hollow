# Run summary text overlaps goods

Status: done
Type: task
Priority: P3
Kind: bug

## What
"New routes unlocked!" sits on top of the last goods chip.

## Repro
See `Temp/ClaudeShots/pt_11_summary.png`.

## Where
`RunSummaryScreen` / its USS.

## Acceptance criteria
- [ ] No overlap with 5+ goods chips

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) `.summary__section { flex-shrink: 0; }`. Not re-checked on screen.
