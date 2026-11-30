# Grand Feast heals 30 HP on a short cooldown

Status: done
Type: task
Priority: P1
Kind: balance

## What
Grand Feast heals 30 HP (64% of a 47 HP Fine tray; more than a bread-only 18 HP). Every hit cuts 0.5 s off its 22.5 s cooldown, so it comes back about once a room.

## Repro
Learn Grand Feast, run Frost Hollow with 3× Camp Bread: HP went 9 → 18 in one room.

## Where
`c_ult` value 30 in `DefaultContent.Classes.cs`; heal in `PlayerSkills.Ultimates.cs`.

## Acceptance criteria
- [ ] The ultimate's heal scales sensibly with max HP or is reduced
- [ ] Cooldown refund per hit reviewed

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Grand Feast heals 10 (was 30) and its cookfire 1 per half second (was 3, up to 48 HP). Ultimate charge per hit is unchanged (it lives in the Dungeon Settings asset).
