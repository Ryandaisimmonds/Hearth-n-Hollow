# Fog & Lantern prototype (greybox)

A separate feel-test of the open-world idea. Nothing here touches the main game's scenes, scripts, content or save:
it has its own assembly (`FogProto`, not auto-referenced) and never writes to disk.

**Play it:** open `Assets/FogProto/FogProto.unity` and press Play. All tuning numbers are on the
`FogProto (tuning lives here)` object and can be changed live in the Inspector.

## Controls
WASD move · mouse aim + left click (or J) swing · Space dash · E use · 1/2/3 wick low/normal/high.
At camp: E on the hearth to upgrade it, Tab to pick an outpost, G to set out from it.
Debug: F1 help, F2 refill oil, F3 +50 embers, F4 reveal map (zoomed-out, lit).

## What's in it
- **Camp in the middle, zones around it.** Three tier-1 zones near camp, two tier-2, two tier-3 at the far edges.
  Deeper = denser fog, tougher monsters, rarer forage (common/uncommon/rare/epic; rare and epic glint in the dark).
- **The lantern is the only fog mechanic.** No fog meter: just oil (seconds). Fog shrinks your light; denser fog shrinks it more.
  The wick (1/2/3) trades oil burn and light radius against monster strength.
- **Monster strength** = tier × (1 + fog density) × wick × hearth level. It's live, so turning the wick up makes every monster tougher at once. They're drawn to your light.
- **Lantern out = run.** Light drops to an ember, monsters hunt from 10 units away, 1.5× faster, 1.3× harder.
- **Lost path.** While lit, an amber arrow points home. Out of oil, there's no arrow until you reach a lit waystone; from then a blue arrow leads stone to stone back to camp.
- **Waystones** sit along the roads. E lights one for 4 s of oil; they stay lit. Walking near a lit stone is 1.5× faster (the lit road home is the quick way back from deep).
- **Campfires**: rest once per trip for +40% HP (capped at 80%) and +20 s oil. Monsters keep out of their ring. Resting makes it an **outpost**: next trip you can start from it.
- **Bag weight**: over 14 and you walk at 60% speed. That's it. No spoilage.
- **Cash out** by walking back into camp: the bag turns into embers, and the wilds reset (monsters and forage respawn). Falling drops the bag.
- **Hearth** (E at camp): embers buy levels: +20 s oil, +15% light, bigger camp, +20% damage, and monsters +8%.
- **Clearing a zone**: beat its guardian, then press E on the heart of fog in its centre. The fog lifts for good, no oil burns there, and no monsters come back.

## Bot (for automated tests)
`FogBot` is a tiny autopilot used through the Unity MCP (`FogBot.Go`, `LightRoad`, `FollowHome`, `Report`). It isn't part of the design.
