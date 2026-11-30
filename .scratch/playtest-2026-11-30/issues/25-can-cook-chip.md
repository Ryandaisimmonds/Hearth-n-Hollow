# "Can cook now" filter looks ticked when off

Status: done
Type: task
Priority: P3
Kind: polish

## What
The ✅ emoji is part of the label, so it reads as ticked.

## Repro
Open the cooking area.

## Where
`CookingTab` filter chips.

## Acceptance criteria
- [ ] Label shows state only through chip styling

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Label is now plain "Can cook now".
