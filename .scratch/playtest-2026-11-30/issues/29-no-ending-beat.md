# Nothing marks the end of the slice

Status: done
Type: task
Priority: P3
Kind: design

## What
Beating the Alpha sets Wren to Done, but Wren doesn't come over and the pin just says "The Hollow's yours".

## Repro
Beat the Hoarfrost Alpha and go home.

## Where
`Story` Wren thread.

## Acceptance criteria
- [ ] A closing beat (Wren scene, hearth flare, thanks-for-playing)

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Wren comes over once after the Alpha with a three-page closing scene (flag `wren_finale`). Checked in play. Test: `Ticket29_WrenHasAClosingWord_Once`.
