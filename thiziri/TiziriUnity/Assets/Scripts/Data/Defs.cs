// =============================================================================
//  Defs.cs — définitions des données du jeu (lues depuis Resources/Data/*.json)
//  et ScriptableObjects des statistiques d'armes, boucliers et armures.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public enum Elem { None, Fire, Water, Sand, Ice }
    public enum Status { None, Poison, Burn, Freeze, Slow }

    public static class ElemUtil
    {
        public static Elem Parse(string s)
        {
            switch (s) { case "fire": return Elem.Fire; case "water": return Elem.Water; case "sand": return Elem.Sand; case "ice": return Elem.Ice; }
            return Elem.None;
        }
        public static Status ParseStatus(string s)
        {
            switch (s) { case "poison": return Status.Poison; case "burn": return Status.Burn; case "freeze": return Status.Freeze; case "slow": return Status.Slow; }
            return Status.None;
        }
        public static string Name(Elem e)
        {
            switch (e) { case Elem.Fire: return "feu"; case Elem.Water: return "eau"; case Elem.Sand: return "sable"; case Elem.Ice: return "glace"; }
            return "neutre";
        }
    }

    // ---------------------------------------------------------------- ScriptableObjects

    /// <summary>Statistiques d'une arme (flissa, takouba, nimcha, koumiya, djaffa, lance, tabarzin).</summary>
    public class WeaponData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int damage = 2;
        [Tooltip("Multiplicateur de cadence (1 = normal, >1 = plus rapide)")] public float speed = 1f;
        [Tooltip("Portée en tuiles")] public float reach = 1f;
        [Range(0, 1)] public float critChance = 0.05f;
        public float critMultiplier = 2f;
        public Elem element = Elem.None;
        public Status status = Status.None;
        [Range(0, 1)] public float statusChance = 0f;
        public float knockback = 4f;
        public bool ranged;
        public string projectile = "bullet";
    }

    /// <summary>Statistiques d'un bouclier (tarsga, adourrif, bouclier de pisé).</summary>
    public class ShieldData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int defense = 1;
        [Range(0, 1)] public float blockChance = 0.15f;
        public Elem resist = Elem.None;
    }

    /// <summary>Armure, coiffe ou amulette : défense et résistances.</summary>
    public class ArmorData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int defense = 1;
        public Elem resist = Elem.None;
        [Range(0, 1)] public float statusResist = 0f;
        public bool coldProtection, sandProtection;
        public int bonusHearts;
        public float manaRegen;
    }

    // ---------------------------------------------------------------- définitions JSON

    public class ItemDef
    {
        public string id, name, cat, icon, desc, rarity, elem, status, effect, proj, resist, buff, recipe, slot;
        public int forge, price, dmg, def, heal, mana, bonusHearts, stack = 99;
        public float speed = 1, reach = 1, crit, statusChance, knock = 4, stamina, buffTime, block, manaRegen;
        public bool ranged, cold, sand;
        public WeaponData weapon;
        public ShieldData shield;
        public ArmorData armor;

        public static ItemDef From(Dictionary<string, object> d)
        {
            var i = new ItemDef();
            i.id = J.S(d, "id"); i.name = J.S(d, "name", i.id); i.cat = J.S(d, "cat", "quest"); i.icon = J.S(d, "icon", i.id);
            i.desc = J.S(d, "desc"); i.rarity = J.S(d, "rarity", "commune"); i.elem = J.S(d, "elem"); i.status = J.S(d, "status");
            i.recipe = J.S(d, "recipe"); i.slot = J.S(d, "slot"); i.forge = J.I(d, "forge");
            i.effect = J.S(d, "effect"); i.proj = J.S(d, "proj", "bullet"); i.resist = J.S(d, "resist"); i.buff = J.S(d, "buff");
            i.price = J.I(d, "price"); i.dmg = J.I(d, "dmg"); i.def = J.I(d, "def"); i.heal = J.I(d, "heal"); i.mana = J.I(d, "mana");
            i.bonusHearts = J.I(d, "hearts"); i.stack = J.I(d, "stack", 99);
            i.speed = J.F(d, "speed", 1); i.reach = J.F(d, "reach", 1); i.crit = J.F(d, "crit"); i.statusChance = J.F(d, "statusChance");
            i.knock = J.F(d, "knock", 4); i.stamina = J.F(d, "stamina"); i.buffTime = J.F(d, "buffTime"); i.block = J.F(d, "block");
            i.manaRegen = J.F(d, "manaRegen");
            i.ranged = J.B(d, "ranged"); i.cold = J.B(d, "cold"); i.sand = J.B(d, "sand");
            if (i.cat == "weapon")
            {
                var w = ScriptableObject.CreateInstance<WeaponData>();
                w.id = i.id; w.displayName = i.name; w.damage = i.dmg; w.speed = i.speed; w.reach = i.reach; w.critChance = i.crit;
                w.element = ElemUtil.Parse(i.elem); w.status = ElemUtil.ParseStatus(i.status); w.statusChance = i.statusChance;
                w.knockback = i.knock; w.ranged = i.ranged; w.projectile = i.proj; w.name = i.id;
                i.weapon = w;
            }
            else if (i.cat == "shield")
            {
                var s = ScriptableObject.CreateInstance<ShieldData>();
                s.id = i.id; s.displayName = i.name; s.defense = i.def; s.blockChance = i.block; s.resist = ElemUtil.Parse(i.resist); s.name = i.id;
                i.shield = s;
            }
            else if (i.cat == "armor" || i.cat == "amulet")
            {
                var a = ScriptableObject.CreateInstance<ArmorData>();
                a.id = i.id; a.displayName = i.name; a.defense = i.def; a.resist = ElemUtil.Parse(i.resist); a.coldProtection = i.cold;
                a.sandProtection = i.sand; a.bonusHearts = i.bonusHearts; a.manaRegen = i.manaRegen; a.statusResist = i.statusChance; a.name = i.id;
                i.armor = a;
            }
            return i;
        }
    }

    public class EnemyDef
    {
        public string id, name, sheet, ai, proj, elem, weak, immune, status, special;
        public int hp, dmg, money, size;
        public float speed, aggro, range, projSpeed, cooldown, statusChance, knockResist, scale = 1;
        public bool flying, boss;
        /// <summary>Butin en dirhams exact (fiche du bestiaire) au lieu d'une somme aléatoire.</summary>
        public bool moneyFixed;
        public List<string> drops = new List<string>();

        public static EnemyDef From(Dictionary<string, object> d)
        {
            var e = new EnemyDef();
            e.id = J.S(d, "id"); e.name = J.S(d, "name", e.id); e.sheet = J.S(d, "sheet"); e.ai = J.S(d, "ai", "chase");
            e.proj = J.S(d, "proj"); e.elem = J.S(d, "elem"); e.weak = J.S(d, "weak"); e.immune = J.S(d, "immune");
            e.status = J.S(d, "status"); e.special = J.S(d, "special");
            e.hp = J.I(d, "hp", 3); e.dmg = J.I(d, "dmg", 1); e.money = J.I(d, "money", 1); e.size = J.I(d, "size", 64);
            e.speed = J.F(d, "speed", 1.5f); e.aggro = J.F(d, "aggro", 5); e.range = J.F(d, "range", 1);
            e.projSpeed = J.F(d, "projSpeed", 5); e.cooldown = J.F(d, "cooldown", 1.5f); e.statusChance = J.F(d, "statusChance");
            e.knockResist = J.F(d, "knockResist"); e.scale = J.F(d, "scale", 1);
            e.flying = J.B(d, "flying"); e.boss = J.B(d, "boss"); e.moneyFixed = J.B(d, "moneyFixed");
            e.drops = J.Strings(d, "drops");
            return e;
        }
    }

    public class RoomDef
    {
        public string id, region, biome, music, name, n, s, e, w, ambient;
        public int width, height, rx, ry;
        public bool dark, cold, sand, safe;
        /// <summary>Échos : marée sur l'estran ('_'), nuit permanente, cycle jour/nuit.</summary>
        public bool tide, night, nightCycle;
        public string[] map;
        public List<Dictionary<string, object>> objects = new List<Dictionary<string, object>>();

        public static RoomDef From(Dictionary<string, object> d)
        {
            var r = new RoomDef();
            r.id = J.S(d, "id"); r.region = J.S(d, "region"); r.biome = J.S(d, "biome", "village"); r.music = J.S(d, "music", r.biome);
            r.name = J.S(d, "name"); r.n = J.S(d, "n"); r.s = J.S(d, "s"); r.e = J.S(d, "e"); r.w = J.S(d, "w");
            r.ambient = J.S(d, "ambient");
            r.rx = J.I(d, "rx"); r.ry = J.I(d, "ry");
            r.dark = J.B(d, "dark"); r.cold = J.B(d, "cold"); r.sand = J.B(d, "sand"); r.safe = J.B(d, "safe");
            r.tide = J.B(d, "tide"); r.night = J.B(d, "night"); r.nightCycle = J.B(d, "night_cycle");
            r.map = J.Strings(d, "map").ToArray();
            r.height = r.map.Length;
            r.width = 0;
            foreach (var row in r.map) r.width = Mathf.Max(r.width, row.Length);
            foreach (var o in J.A(d, "objects")) r.objects.Add(J.O(o));
            return r;
        }

        public char At(int x, int y)
        {
            if (y < 0 || y >= height || x < 0) return '#';
            var row = map[y];
            return x < row.Length ? row[x] : '#';
        }
    }

    public class DialogueDef
    {
        public string id, speaker, portrait, voice, next;
        public List<string> lines = new List<string>();
        public List<string> actions = new List<string>();
        public List<string> choices = new List<string>();

        public static DialogueDef From(Dictionary<string, object> d)
        {
            var x = new DialogueDef();
            x.id = J.S(d, "id"); x.speaker = J.S(d, "speaker"); x.portrait = J.S(d, "portrait"); x.voice = J.S(d, "voice", "mid");
            x.next = J.S(d, "next");
            x.lines = J.Strings(d, "lines"); x.actions = J.Strings(d, "actions"); x.choices = J.Strings(d, "choices");
            return x;
        }
    }

    public class NpcDef
    {
        public string id, name, sheet, portrait, voice;
        public List<string[]> talk = new List<string[]>();   // [condition, dialogueId]

        public static NpcDef From(Dictionary<string, object> d)
        {
            var n = new NpcDef();
            n.id = J.S(d, "id"); n.name = J.S(d, "name", n.id); n.sheet = J.S(d, "sheet", "npc_" + n.id);
            n.portrait = J.S(d, "portrait", n.id); n.voice = J.S(d, "voice", "mid");
            foreach (var t in J.A(d, "talk"))
            {
                var td = J.O(t);
                n.talk.Add(new[] { J.S(td, "if"), J.S(td, "d") });
            }
            return n;
        }
    }

    public class QuestDef { public string id, title, desc; }
    public class PuzzleDef { public string id, symbols, sequence, hint; public List<string> reward = new List<string>(); }
    public class SkillDef
    {
        public string id, name, branch, req, desc, effect;
        /// <summary>Condition d'avancée dans le jeu (drapeau) et texte affiché tant qu'elle manque (« après Tanit »).</summary>
        public string cond, lockText;
        public int cost, tier; public float value;
    }

    /// <summary>Base de données centrale chargée une seule fois.</summary>
    public static class DB
    {
        public static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>();
        public static readonly Dictionary<string, EnemyDef> Enemies = new Dictionary<string, EnemyDef>();
        public static readonly Dictionary<string, RoomDef> Rooms = new Dictionary<string, RoomDef>();
        public static readonly Dictionary<string, DialogueDef> Dialogues = new Dictionary<string, DialogueDef>();
        public static readonly Dictionary<string, NpcDef> Npcs = new Dictionary<string, NpcDef>();
        public static readonly Dictionary<string, QuestDef> Quests = new Dictionary<string, QuestDef>();
        public static readonly Dictionary<string, PuzzleDef> Puzzles = new Dictionary<string, PuzzleDef>();
        public static readonly List<SkillDef> Skills = new List<SkillDef>();
        public static readonly Dictionary<string, List<Dictionary<string, object>>> Cutscenes = new Dictionary<string, List<Dictionary<string, object>>>();
        public static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
        public static readonly Dictionary<string, string[]> Melodies = new Dictionary<string, string[]>();
        public static readonly Dictionary<string, string> RegionNames = new Dictionary<string, string>();
        /// <summary>Nom de région en tifinagh et couleur d'accent (régions des Échos).</summary>
        public static readonly Dictionary<string, string> RegionTif = new Dictionary<string, string>();
        public static readonly Dictionary<string, string> RegionAccent = new Dictionary<string, string>();
        public static string StartRoom = "v_home";
        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            var items = J.O(Res.Data("items"));
            foreach (var o in J.A(items, "items")) { var i = ItemDef.From(J.O(o)); Items[i.id] = i; }
            var en = J.O(Res.Data("enemies"));
            foreach (var o in J.A(en, "enemies")) { var e = EnemyDef.From(J.O(o)); Enemies[e.id] = e; }
            var w = J.O(Res.Data("world"));
            StartRoom = J.S(w, "start", StartRoom);
            foreach (var kv in J.D(w, "regions"))
            {
                var ro = J.O(kv.Value);
                RegionNames[kv.Key] = J.S(ro, "name", kv.Key);
                if (J.S(ro, "tif") != "") RegionTif[kv.Key] = J.S(ro, "tif");
                if (J.S(ro, "accent") != "") RegionAccent[kv.Key] = J.S(ro, "accent");
            }
            foreach (var o in J.A(w, "rooms")) { var r = RoomDef.From(J.O(o)); Rooms[r.id] = r; }
            var dl = J.O(Res.Data("dialogues"));
            foreach (var o in J.A(dl, "dialogues")) { var d = DialogueDef.From(J.O(o)); Dialogues[d.id] = d; }
            foreach (var o in J.A(dl, "npcs")) { var n = NpcDef.From(J.O(o)); Npcs[n.id] = n; }
            foreach (var kv in J.D(dl, "texts")) Texts[kv.Key] = kv.Value as string ?? "";
            var q = J.O(Res.Data("quests"));
            foreach (var o in J.A(q, "quests")) { var d = J.O(o); Quests[J.S(d, "id")] = new QuestDef { id = J.S(d, "id"), title = J.S(d, "title"), desc = J.S(d, "desc") }; }
            foreach (var o in J.A(q, "puzzles"))
            {
                var d = J.O(o);
                Puzzles[J.S(d, "id")] = new PuzzleDef { id = J.S(d, "id"), symbols = J.S(d, "symbols"), sequence = J.S(d, "sequence"), hint = J.S(d, "hint"), reward = J.Strings(d, "reward") };
            }
            foreach (var o in J.A(q, "skills"))
            {
                var d = J.O(o);
                Skills.Add(new SkillDef { id = J.S(d, "id"), name = J.S(d, "name"), branch = J.S(d, "branch"), req = J.S(d, "req"), desc = J.S(d, "desc"),
                                          effect = J.S(d, "effect"), cost = J.I(d, "cost", 1), tier = J.I(d, "tier"), value = J.F(d, "value"),
                                          cond = J.S(d, "cond"), lockText = J.S(d, "lock") });
            }
            foreach (var kv in J.D(q, "melodies")) Melodies[kv.Key] = J.Strings(J.D(q, "melodies"), kv.Key).ToArray();
            var cs = J.O(Res.Data("cutscenes"));
            foreach (var kv in J.D(cs, "cutscenes"))
            {
                var steps = new List<Dictionary<string, object>>();
                foreach (var s in J.L(kv.Value)) steps.Add(J.O(s));
                Cutscenes[kv.Key] = steps;
            }
            Debug.Log("[Tiziri] Données : " + Items.Count + " objets, " + Enemies.Count + " ennemis, " + Rooms.Count + " salles, " +
                      Dialogues.Count + " dialogues, " + Npcs.Count + " PNJ, " + Cutscenes.Count + " cinématiques.");
        }

        public static ItemDef Item(string id) { ItemDef i; return id != null && Items.TryGetValue(id, out i) ? i : null; }
        public static string T(string key, string def = "") { string s; return Texts.TryGetValue(key, out s) ? s : def; }
    }
}
