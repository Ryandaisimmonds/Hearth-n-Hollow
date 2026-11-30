# Prime cooking is easy and doubles stats

Status: done
Type: task
Priority: P2
Kind: balance

## What
The heat bar's gold zone is always at 0.72 and the marker moves at a fixed speed, so Prime is easy after a few tries. Prime is ×2 stats (`gradeMultRare` 2.0) though `Cooking.cs`'s header says ×1.1/×1.2.

## Repro
Cook five meals timing the gold zone.

## Where
`Cooking.CookMarkerAt`, `CookGrade`, tuning `gradeMult*`.

## Acceptance criteria
- [ ] Decide quality size and bar variety (target/speed per recipe or station)
- [ ] Fix the header comment

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Quality ×1.25 / ×1.5 (was ×1.5 / ×2). The cook bar's gold zone moves each cook (0.4–0.85). Header comment fixed.
