# Run summary points to Berry Hunt

Status: done
Type: task
Priority: P2
Kind: bug

## What
After clearing Meadow the summary says "Next: Chapter 2: Berry Hunt" and "New routes unlocked! Berry Hunt". Berry Hunt is hidden in the slice; Wren's next step is Chili Ridge.

## Repro
Clear Meadow Hollow for the first time.

## Where
`RunSummaryScreen`, `SettleRun` unlocked routes; filter by `Slice.ShowsRoute`.

## Acceptance criteria
- [ ] Summary only names routes you can see
- [ ] Next step matches Wren's objective

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Summary only lists routes the build shows; "Next" uses Wren's objective in the slice.
