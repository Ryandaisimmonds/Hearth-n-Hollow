# Cook looks like an orange blob in the dungeon

Status: done
Type: task
Priority: P3
Kind: art

## What
The carried light (intensity 1.84, more with BBQ meals) sits right on the sprite and blows it out. Town sprite is fine.

## Repro
Enter any dungeon; see `Temp/ClaudeShots/pt_09_room7.png`.

## Where
`RoomLighting.MakePlayerLight`.

## Acceptance criteria
- [ ] Player sprite readable under the carried light (exclude it from the light, cap intensity, or rim light)

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Player sprite dimmed under its own light (`PlayerController.BodyDim`). Note: much of the "blob" look is the Cook spawning facing up (back of the head); worth a look.
