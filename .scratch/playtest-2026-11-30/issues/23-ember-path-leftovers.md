# Old Ember Path UI in the slice

Status: done
Type: task
Priority: P3
Kind: polish

## What
Route board shows 8 chapter dots and 5 "?" key items; the smithy lists "???" key items; Meadow's outro mentions the Ember Path.

## Repro
Open the Route board and smithy.

## Where
`RouteScreen`, `GearTab`, route `storyOutro`.

## Acceptance criteria
- [ ] Hide chapter dots and key items while `Slice.On`; slice-appropriate outro

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Slice hides key items (route board + smithy), Ember Path headings and chapter labels (`Features.EmberPath`). Meadow/Chili outros rewritten. (The 8 dots were difficulty pips, not chapters: left as is.)
