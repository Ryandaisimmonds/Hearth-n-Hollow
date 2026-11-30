# Station upgrades unlock almost nothing cookable

Status: done
Type: task
Priority: P2
Kind: design

## What
Pot and BBQ levels 2-5 only unlock dishes needing salt, nettle, truffle, cave eggs, ember meat or fire honey, none found in the slice. The one reachable unlock (Minty Trail Wrap, Sandwich 3) is behind the material cap (08).

## Repro
Upgrade stations with dev materials and check the menu.

## Where
Recipes in `DefaultContent.Food.cs`; `Routes.Obtainable`.

## Acceptance criteria
- [ ] Each station upgrade in the slice unlocks at least one dish you can cook

## Comments

(Claude, 30 Nov) From the 30 Nov playtest. Full context: https://claude.ai/artifact/AfL6EP3fFEkihYKH4swsfu

(Claude, 30 Nov, branch `claude/playtest-fixes`) Station levels for slice dishes: Salt-Crust Fish BBQ 2, Hearty Herb Stew Pot 3, Honey-Glazed Skewer BBQ 3, Golden Herb Butty Sandwich 4. Firecracker Skewer stays BBQ 1 (moving it soft-locked the autoplay bot at the season-a-chili step).
