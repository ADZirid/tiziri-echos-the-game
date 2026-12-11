// =============================================================================
//  Inventory.cs — sac, équipement (arme, bouclier, armure, coiffe, amulette),
//  6 emplacements rapides, monnaie (dirhams ; 1 dinar = 10 dirhams), mana,
//  sorts conférés par les reliques, tenues, baraka et arbre de capacités, forge.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class Inventory : MonoBehaviour
    {
        public static Inventory I;
        public readonly Dictionary<string, int> items = new Dictionary<string, int>();
        public readonly List<string> order = new List<string>();
        public string weapon = "", shield = "", armor = "", head = "", amulet = "";
        public string[] quick = new string[6];
        public int selectedSlot;
        public int money;
        public float mana = 10;
        public int baraka;
        public int bonusHearts;
        public readonly HashSet<string> skills = new HashSet<string>();
        public readonly List<string> spells = new List<string>();
        public string currentSpell = "";
        public readonly List<string> outfits = new List<string> { "base" };
        public string outfit = "base";
        public bool lampOn = true;
        float defBuffT, manaRegenAcc;

        void Awake() { I = this; }

        public void ResetAll()
        {
            items.Clear(); order.Clear();
            weapon = shield = armor = head = amulet = "";
            quick = new string[6];
            selectedSlot = 0; money = 0; baraka = 0; bonusHearts = 0;
            skills.Clear(); spells.Clear(); currentSpell = "";
            outfits.Clear(); outfits.Add("base"); outfit = "base";
            mana = MaxMana; lampOn = true;
        }

        // ------------------------------------------------------------------ objets

        public int Count(string id) { int n; return items.TryGetValue(id, out n) ? n : 0; }

        public void Add(string id, int n, bool notify)
        {
            var def = DB.Item(id);
            if (def != null && def.cat == "relic") { AddRelic(id, notify); return; }
            if (!items.ContainsKey(id)) { items[id] = 0; order.Add(id); }
            items[id] += n;
            if (def != null && def.stack > 0) items[id] = Mathf.Min(items[id], def.stack);
            if (notify)
            {
                string nm = def != null ? def.name : id;
                Game.Notify("Obtenu : " + nm + (n > 1 ? " ×" + n : ""));
                AudioManager.I.Sfx(def != null && (def.cat == "weapon" || def.cat == "tool") ? "quest" : "coin", 0.7f);
            }
            if (def == null) return;
            // auto-équipement de la première arme / protection, auto-rangement en emplacement rapide
            if (def.cat == "weapon" && weapon == "") Equip(id, false);
            if (def.cat == "shield" && shield == "") Equip(id, false);
            if ((def.cat == "armor" || def.cat == "amulet") && Slot(def) == "") Equip(id, false);
            if (def.cat == "tool" || def.cat == "consumable") AutoQuick(id);
        }

        void AutoQuick(string id)
        {
            for (int i = 0; i < 6; i++) if (quick[i] == id) return;
            for (int i = 0; i < 6; i++) if (string.IsNullOrEmpty(quick[i])) { quick[i] = id; return; }
        }

        public void Remove(string id, int n)
        {
            if (!items.ContainsKey(id)) return;
            items[id] -= n;
            if (items[id] <= 0)
            {
                items.Remove(id); order.Remove(id);
                for (int i = 0; i < 6; i++) if (quick[i] == id) quick[i] = "";
            }
        }

        void AddRelic(string id, bool notify)
        {
            if (Count(id) > 0) return;
            items[id] = 1; order.Add(id);
            var def = DB.Item(id);
            if (notify) Game.Notify("Relique obtenue : " + (def != null ? def.name : id));
            AudioManager.I.Sfx("quest");
            switch (id)
            {
                case "pierre_ifri": UnlockSpell("fire"); break;
                case "miroir_tanit": UnlockSpell("heal"); break;
                case "larme_anzar": UnlockSpell("ice"); break;
                case "corne_gurzil": UnlockSpell("sand"); break;
            }
        }

        public int RelicCount()
        {
            int n = 0;
            foreach (var r in new[] { "pierre_ifri", "miroir_tanit", "larme_anzar", "corne_gurzil" }) if (Count(r) > 0) n++;
            return n;
        }

        public void AddMoney(int n)
        {
            money = Mathf.Max(0, money + n);
            if (n > 0) AudioManager.I.Sfx("coin", 0.6f);
        }

        // ------------------------------------------------------------------ équipement

        string Slot(ItemDef d)
        {
            if (d.cat == "amulet") return amulet;
            if (d.slot == "head") return head;
            return armor;
        }

        public void Equip(string id, bool notify = true)
        {
            var d = DB.Item(id);
            if (d == null || Count(id) == 0) return;
            switch (d.cat)
            {
                case "weapon": weapon = id; break;
                case "shield": shield = id; break;
                case "amulet": amulet = id; break;
                case "armor": if (d.slot == "head") head = id; else armor = id; break;
                default: return;
            }
            if (notify) { Game.Notify("Tiziri équipe " + Article(d.name) + "."); AudioManager.I.Sfx(d.cat == "weapon" ? "flissa_draw" : "ui_confirm"); }
        }

        static string Article(string n)
        {
            string l = n.ToLowerInvariant();
            if (l.StartsWith("le ") || l.StartsWith("la ") || l.StartsWith("l'") || l.StartsWith("les ")) return n;
            return "« " + n + " »";
        }

        public bool IsEquipped(string id) { return id == weapon || id == shield || id == armor || id == head || id == amulet; }

        public WeaponData Weapon { get { var d = DB.Item(weapon); return d != null ? d.weapon : null; } }
        public ShieldData Shield { get { var d = DB.Item(shield); return d != null ? d.shield : null; } }

        IEnumerable<ArmorData> Armors()
        {
            foreach (var id in new[] { armor, head, amulet })
            {
                var d = DB.Item(id);
                if (d != null && d.armor != null) yield return d.armor;
            }
        }

        public int Defense
        {
            get
            {
                int def = SkillBonus("def") + (defBuffT > Time.time ? 2 : 0);
                var s = Shield; if (s != null) def += s.defense;
                foreach (var a in Armors()) def += a.defense;
                return def;
            }
        }

        public bool Resists(Elem e)
        {
            var s = Shield; if (s != null && s.resist == e) return true;
            foreach (var a in Armors()) if (a.resist == e) return true;
            return false;
        }

        public bool ColdProtected { get { if (outfit == "atlas") return true; foreach (var a in Armors()) if (a.coldProtection) return true; return false; } }
        public bool SandProtected { get { if (outfit == "desert") return true; foreach (var a in Armors()) if (a.sandProtection) return true; return false; } }

        public int MaxHP
        {
            get
            {
                int hearts = 5 + bonusHearts + SkillBonus("hearts");
                foreach (var a in Armors()) hearts += a.bonusHearts;
                return Mathf.Clamp(hearts, 1, 14) * 2;
            }
        }

        public int MaxMana { get { return 10 + SkillBonus("mana") * 2; } }

        public void AddMana(float n) { mana = Mathf.Min(MaxMana, mana + n); }

        public void RegenMana(float dt)
        {
            float r = 0.12f + SkillBonusF("regen");
            foreach (var a in Armors()) r += a.manaRegen;
            mana = Mathf.Min(MaxMana, mana + r * dt);
        }

        // ------------------------------------------------------------------ consommables

        public string QuickItem { get { var q = quick[Mathf.Clamp(selectedSlot, 0, 5)]; return string.IsNullOrEmpty(q) || Count(q) == 0 ? "" : q; } }

        public void Use(string id)
        {
            var d = DB.Item(id);
            var p = PlayerController.I;
            if (d == null || p == null || Count(id) == 0) return;
            if (d.cat != "consumable") { Equip(id); return; }
            string msg = "";
            if (d.heal > 0) { p.Heal(d.heal); msg = "PV restaurés."; }
            if (d.mana > 0) { AddMana(d.mana); msg += (msg == "" ? "" : " ") + "Mana restauré."; }
            if (d.stamina > 0) { p.stamina = p.maxStamina; msg += (msg == "" ? "" : " ") + "Énergie restaurée."; }
            switch (d.effect)
            {
                case "atk": p.BuffAttack(d.buffTime); msg += " Attaque renforcée !"; break;
                case "def": defBuffT = Time.time + d.buffTime; msg += " Défense renforcée !"; break;
                case "cleanse": p.health.ClearStatus(); msg += " Malédictions dissipées."; break;
                case "manafull": mana = MaxMana; break;
            }
            Remove(id, 1);
            AudioManager.I.Sfx("heal", 0.7f);
            CombatSystem.I.SpawnFx("heal", p.Center, 0.8f);
            string verb = DB.T("use_" + id, "Tiziri utilise " + d.name + ".");
            Game.Notify(verb + " " + msg.Trim());
        }

        // ------------------------------------------------------------------ sorts et tenues

        public void UnlockSpell(string s)
        {
            if (spells.Contains(s)) return;
            spells.Add(s);
            if (currentSpell == "") currentSpell = s;
            Game.Notify("Nouveau sort : " + SpellName(s) + " (touche R)");
        }

        public void CycleSpell()
        {
            if (spells.Count == 0) return;
            int i = spells.IndexOf(currentSpell);
            currentSpell = spells[(i + 1) % spells.Count];
            Game.Notify("Sort : " + SpellName(currentSpell));
            AudioManager.I.Sfx("ui_select");
        }

        public static string SpellName(string s)
        {
            switch (s) { case "fire": return "Feu d'Ifri"; case "ice": return "Glace d'Anzar"; case "sand": return "Sable de Gurzil"; case "heal": return "Souffle de Tanit"; }
            return s;
        }

        public void UnlockOutfit(string o)
        {
            if (!outfits.Contains(o)) outfits.Add(o);
            outfit = o;
            Game.Notify("Nouvelle tenue : " + OutfitName(o));
        }

        public static string OutfitName(string o)
        {
            switch (o) { case "atlas": return "Tenue d'Atlas"; case "desert": return "Tenue du désert"; case "ceremony": return "Tenue cérémonielle"; }
            return "Tenue de gardienne";
        }

        // ------------------------------------------------------------------ capacités

        public int SkillBonus(string effect) { return Mathf.RoundToInt(SkillBonusF(effect)); }

        public float SkillBonusF(string effect)
        {
            float v = 0;
            foreach (var s in DB.Skills) if (s.effect == effect && skills.Contains(s.id)) v += s.value;
            return v;
        }

        public bool CanUnlock(SkillDef s)
        {
            if (skills.Contains(s.id) || baraka < s.cost || !Reached(s)) return false;
            return string.IsNullOrEmpty(s.req) || skills.Contains(s.req);
        }

        /// <summary>Capacités de haut niveau : il faut avoir assez avancé dans le jeu (un gardien précis vaincu).</summary>
        public bool Reached(SkillDef s) { return string.IsNullOrEmpty(s.cond) || Game.I.Check(s.cond); }

        public bool Unlock(SkillDef s)
        {
            if (!CanUnlock(s)) return false;
            baraka -= s.cost;
            skills.Add(s.id);
            if (s.effect == "hearts" && PlayerController.I != null) PlayerController.I.FullHeal();
            AudioManager.I.Sfx("quest");
            Game.Notify("Capacité acquise : " + s.name);
            return true;
        }

        // ------------------------------------------------------------------ forge

        public bool CanForge(ItemDef d)
        {
            if (d == null || string.IsNullOrEmpty(d.recipe) || money < d.forge) return false;
            foreach (var part in d.recipe.Split(','))
            {
                var p = part.Split(':');
                int n = p.Length > 1 ? int.Parse(p[1]) : 1;
                if (Count(p[0]) < n) return false;
            }
            return true;
        }

        public bool Forge(ItemDef d)
        {
            if (!CanForge(d)) return false;
            foreach (var part in d.recipe.Split(','))
            {
                var p = part.Split(':');
                Remove(p[0], p.Length > 1 ? int.Parse(p[1]) : 1);
            }
            money -= d.forge;
            Add(d.id, 1, true);
            AudioManager.I.Sfx("takouba_hit", 1f, 0.9f);
            return true;
        }
    }
}
