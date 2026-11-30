# "Quiet night" chip shows all day

Status: done
Type: task
Priority: P3
Kind: polish

## What
Camp events are off in the slice, so every overlay header says "Quiet night", even in the afternoon.

## Repro
Open any town overlay.

## Where
`CampEventOverlay.ChipText`.

## Acceptance criteria
- [ ] Hide the chip when camp events are off, or match time of day

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Event chip hidden when camp events are off.
