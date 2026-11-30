// Hearth & Hollow — default content: tuning, the starting pantry and the story's title.
// The current design, written out directly (refactor 03 collapsed the old 44 upgrade steps into this).
// Edit freely: these files ARE the design now. Pure C#, no UnityEngine.
using System.Collections.Generic;

namespace HearthHollow.Core
{
    public static partial class DefaultContent
    {
        /// Every number the rules read (only the ones that differ from TuningData's defaults), plus what a new game starts with.
        static void SetTuning(GameContent c)
        {
            var t = c.tuning;
            t.monsterAtkPerDiff = 2f;
            t.monsterDropChance = 0.21f;
            t.enemiesPerRoomMax = 3;
            t.materialDropChance = 0.09f;
            t.materialDropPerFloor = 0.06f;
            // playtest 30 Nov 2026 (content 47)
            t.bossHpMult = 4f;              // ticket 02: bosses fell in ~5 s (was 2.5; ×4 on the raised base below ≈ the ×6 tried first)
            t.monsterHpBase = 13f;          // ticket 01 (Ryan, 30 Nov: option A): a Fine tray (12 dmg) needs two hits on Meadow floor 1 (was 6)
            t.monsterHpPerDiff = 4.5f;      // (was 3)
            t.killCoinPerDiff = 2;          // ticket 11: deep kills paid ~3× a Meadow kill (was 4)
            t.gradeMultUncommon = 1.25f;    // ticket 14: quality is a nudge, tiers are the jump (was 1.5)
            t.gradeMultRare = 1.5f;         // (was 2)
            // ── starterPantry (4) ──
            c.starterPantry.Add(new IngredientCost { ingredientId = "herbs", count = 4 });
            c.starterPantry.Add(new IngredientCost { ingredientId = "wheat", count = 4 });
            c.starterPantry.Add(new IngredientCost { ingredientId = "berries", count = 3 });
            c.starterPantry.Add(new IngredientCost { ingredientId = "mushroom", count = 3 });
            c.storyTitle = "The Everflame";
            c.storyPrologue = "Every hearth in the valley was lit from the Everflame, a fire that has burned in the Hollow Heart for a thousand winters. This autumn it guttered. The fog crept in, the hearths went cold, and the old roads closed. Old Wren, keeper of the camp, has one map left: the Ember Path. Cook well, travel light, and bring the flame home.";
        }
    }
}
