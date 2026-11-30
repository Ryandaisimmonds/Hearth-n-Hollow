# Cooldown text stacks into a tower

Status: done
Type: task
Priority: P3
Kind: bug

## What
Pressing C on cooldown or Q with no skill spawns a floating label each press with no throttle (dash has one). Mashing builds an unreadable pile.

## Repro
Mash C right after using Grand Feast. See `pt_14_chili.png`.

## Where
`PlayerController.TryUltimate` / `TrySkill`.

## Acceptance criteria
- [ ] Throttle like the dash hint

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Ultimate-cooldown and no-skill hints throttled.
