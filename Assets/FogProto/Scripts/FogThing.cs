// Fog & Lantern prototype — everything you can walk up to and press E on:
// forage, campfires, waystones, a zone's heart of fog, and the hearth at camp.
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FogProto
{
    public class FogThing : MonoBehaviour
    {
        public enum Kind { Node, Campfire, Waystone, Heart, Hearth }

        public static readonly string[] RarityNames = { "Wild herb", "Sweetroot", "Glowcap", "Starfruit" };
        public static readonly string[] RarityWords = { "common", "uncommon", "rare", "epic" };
        public static readonly Color[] RarityColors = { new(0.8f, 0.85f, 0.7f), new(0.4f, 0.9f, 0.4f), new(0.35f, 0.65f, 1f), new(0.9f, 0.45f, 1f) };
        public static readonly int[] RarityValue = { 1, 3, 8, 20 };
        public static readonly int[] RarityWeight = { 1, 1, 2, 3 };

        public Kind kind;
        public int rarity;
        public bool lit, kindled, usedThisRun;
        [System.NonSerialized] public FogZone zone;
        SpriteRenderer _sr;
        Light2D _light;
        float _seed;

        public float Range => kind switch { Kind.Hearth => 2.6f, Kind.Heart => 2.4f, Kind.Campfire => 2f, _ => 1.5f };

        public static FogThing Make(Kind k, Transform parent, Vector2 p)
        {
            var g = new GameObject(k.ToString());
            g.transform.SetParent(parent, false);
            g.transform.position = p;
            var t = g.AddComponent<FogThing>();
            t.kind = k;
            t._seed = Random.value * 10f;
            t.Build();
            return t;
        }

        void Build()
        {
            switch (kind)
            {
                case Kind.Node:
                    _sr = FogArt.Sprite(transform, "Forage", FogArt.Circle, Color.white, transform.position, 0.55f, 1);
                    break;
                case Kind.Campfire:
                    FogArt.Sprite(transform, "Stones", FogArt.Ring, new Color(0.5f, 0.5f, 0.5f), transform.position, 1.6f, 0);
                    _sr = FogArt.Sprite(transform, "Flame", FogArt.Soft, new Color(1f, 0.6f, 0.2f), transform.position, 1.4f, 1, unlit: true);
                    FogArt.Sprite(transform, "Safe ring", FogArt.Ring, new Color(1f, 0.6f, 0.3f, 0.12f), transform.position, FogProtoGame.I.campfireSafeRadius * 2f, -50, unlit: true);
                    _light = FogArt.PointLight(transform, new Color(1f, 0.6f, 0.3f), FogProtoGame.I.campfireSafeRadius + 1f, 0.9f);
                    var col = gameObject.AddComponent<CircleCollider2D>(); col.radius = 0.5f;
                    break;
                case Kind.Waystone:
                    _sr = FogArt.Sprite(transform, "Stone", FogArt.Square, new Color(0.55f, 0.55f, 0.6f), transform.position, 0.8f, 1);
                    _sr.transform.localScale = new Vector3(0.6f, 1.2f, 1f);
                    var wc = gameObject.AddComponent<BoxCollider2D>(); wc.size = new Vector2(0.6f, 1f);
                    break;
                case Kind.Heart:
                    _sr = FogArt.Sprite(transform, "Heart of fog", FogArt.Circle, new Color(0.6f, 0.3f, 0.8f), transform.position, 1.6f, 1, unlit: true);
                    _light = FogArt.PointLight(transform, new Color(0.6f, 0.3f, 1f), 4f, 0.8f);
                    break;
                case Kind.Hearth:
                    FogArt.Sprite(transform, "Hearth stones", FogArt.Ring, new Color(0.6f, 0.55f, 0.5f), transform.position, 2.4f, 0);
                    _sr = FogArt.Sprite(transform, "Hearth flame", FogArt.Soft, new Color(1f, 0.55f, 0.15f), transform.position, 2.4f, 1, unlit: true);
                    var hc = gameObject.AddComponent<CircleCollider2D>(); hc.radius = 0.9f;
                    break;
            }
        }

        public void SetRarity(int r)
        {
            rarity = r;
            _sr.color = RarityColors[r];
            if (r >= 2) _light = FogArt.PointLight(transform, RarityColors[r], 1.2f + r * 0.3f, 0.6f);   // rare finds glint in the dark
        }

        public bool Usable(FogProtoGame g) => kind switch
        {
            Kind.Node => true,
            Kind.Waystone => !lit,
            Kind.Campfire => !usedThisRun,
            Kind.Heart => zone != null && !zone.cleared,
            Kind.Hearth => true,
            _ => false
        };

        public string Prompt(FogProtoGame g) => kind switch
        {
            Kind.Node => $"E: pick up {RarityNames[rarity]} ({RarityWords[rarity]}, worth {RarityValue[rarity]}, weight {RarityWeight[rarity]})",
            Kind.Waystone => $"E: light the waystone (−{g.waystoneCost:0}s oil). Lit stones stay lit and mark the road home.",
            Kind.Campfire => $"E: rest (heal a little, +{g.campfireOil:0}s oil, makes this an outpost)",
            Kind.Heart => zone.bossDead ? $"E: snuff the heart of fog — clear {zone.name} for good" : $"The heart of {zone.name}. Its guardian is still about.",
            Kind.Hearth => g.hearthLevel < g.hearthCosts.Length ? $"E: feed the hearth {g.hearthCosts[g.hearthLevel]} embers (you have {g.stash})" : "The hearth is at full strength.",
            _ => ""
        };

        public void Use(FogProtoGame g, FogPlayer p)
        {
            switch (kind)
            {
                case Kind.Node:
                    p.bag.Add(rarity);
                    g.Say($"Picked up {RarityNames[rarity]} ({RarityWords[rarity]}).");
                    Destroy(gameObject);
                    break;
                case Kind.Waystone:
                    if (p.fuel <= 0f) { g.Say("You need oil in your lantern to light a waystone."); return; }
                    p.fuel = Mathf.Max(0f, p.fuel - g.waystoneCost);
                    lit = true;
                    _sr.color = new Color(0.75f, 0.9f, 1f);
                    _light = FogArt.PointLight(transform, new Color(0.6f, 0.8f, 1f), 4.5f, 0.9f);
                    FogArt.Sprite(transform, "Beacon", FogArt.Soft, new Color(0.6f, 0.85f, 1f, 0.5f), transform.position, 1.6f, 11, unlit: true);
                    g.Say("Waystone lit. It will guide you home even in the dark.");
                    break;
                case Kind.Campfire:
                    if (p.hp < g.maxHp * g.campfireHealCap) p.hp = Mathf.Min(g.maxHp * g.campfireHealCap, p.hp + g.maxHp * g.campfireHeal);
                    p.fuel = Mathf.Min(g.MaxFuel, p.fuel + g.campfireOil);   // a little oil: further, but not too far
                    usedThisRun = true;
                    bool first = !kindled;
                    kindled = true;
                    _light.intensity = 1.2f;
                    g.Say("You rest by the fire and top up your lantern." + (first ? " This campfire is now an outpost you can set out from." : ""));
                    break;
                case Kind.Heart:
                    if (!zone.bossDead) { g.Say("Something guards this heart. Beat it first."); return; }
                    g.ClearZone(zone);
                    _sr.color = new Color(1f, 0.9f, 0.6f);
                    _light.color = new Color(1f, 0.85f, 0.5f);
                    break;
                case Kind.Hearth:
                    g.TryUpgradeHearth();
                    break;
            }
        }

        void Update()
        {
            if (_sr == null) return;
            if (kind == Kind.Campfire || kind == Kind.Hearth)
            {
                float f = 1f + 0.08f * Mathf.Sin(Time.time * 9f + _seed) + 0.05f * Mathf.Sin(Time.time * 23f + _seed);
                _sr.transform.localScale = Vector3.one * (kind == Kind.Hearth ? 2.4f + 0.25f * FogProtoGame.I.hearthLevel : 1.4f) * f;
                if (_light != null) _light.intensity = (kindled ? 1.2f : 0.9f) * f;
            }
            else if (kind == Kind.Heart && zone != null && !zone.cleared)
            {
                float f = 1f + 0.15f * Mathf.Sin(Time.time * 2.5f);
                _sr.transform.localScale = Vector3.one * 1.6f * f;
                if (_light != null) _light.intensity = 0.8f * f;
            }
            else if (kind == Kind.Waystone && lit && _light != null)
            {
                _light.intensity = 0.85f + 0.1f * Mathf.Sin(Time.time * 1.7f + _seed);
            }
        }
    }
}
