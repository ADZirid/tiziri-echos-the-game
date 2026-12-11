// =============================================================================
//  SaveManager.cs — sauvegarde JSON dans Application.persistentDataPath
//  (méditation près d'un marabout). Enregistre drapeaux, compteurs, sac,
//  équipement, quêtes, capacités, tenues, salles visitées et position.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tiziri
{
    public static class SaveManager
    {
        static string PathFile { get { return Path.Combine(Application.persistentDataPath, "tiziri_save.json"); } }

        public static bool HasSave() { return File.Exists(PathFile); }

        public static void Delete() { if (HasSave()) File.Delete(PathFile); }

        public static void Save()
        {
            var inv = Inventory.I;
            var d = new Dictionary<string, object>();
            d["version"] = 1;
            d["room"] = WorldManager.I.respawnRoom ?? DB.StartRoom;
            d["px"] = WorldManager.I.respawnPos.x;
            d["py"] = WorldManager.I.respawnPos.y;
            d["time"] = Game.I.PlayTime;
            d["flags"] = new List<string>(Game.I.Flags);
            var counters = new Dictionary<string, object>();
            foreach (var kv in Game.I.Counters) counters[kv.Key] = kv.Value;
            d["counters"] = counters;
            var items = new Dictionary<string, object>();
            foreach (var id in inv.order) items[id] = inv.Count(id);
            d["items"] = items;
            d["order"] = new List<string>(inv.order);
            d["equip"] = new List<string> { inv.weapon, inv.shield, inv.armor, inv.head, inv.amulet };
            d["quick"] = new List<string>(inv.quick);
            d["money"] = inv.money;
            d["mana"] = inv.mana;
            d["baraka"] = inv.baraka;
            d["hearts"] = inv.bonusHearts;
            d["skills"] = new List<string>(inv.skills);
            d["spells"] = new List<string>(inv.spells);
            d["spell"] = inv.currentSpell;
            d["outfits"] = new List<string>(inv.outfits);
            d["outfit"] = inv.outfit;
            var q = new Dictionary<string, object>();
            foreach (var kv in QuestManager.I.states) q[kv.Key] = kv.Value;
            d["quests"] = q;
            d["questOrder"] = new List<string>(QuestManager.I.order);
            d["tracked"] = QuestManager.I.tracked;
            d["visited"] = new List<string>(WorldManager.I.visited);
            try { File.WriteAllText(PathFile, J.Write(d)); }
            catch (System.Exception e) { Debug.LogError("[Tiziri] sauvegarde impossible : " + e.Message); }
        }

        public static bool Load(out string room, out Vector2 pos)
        {
            room = DB.StartRoom; pos = new Vector2(-1, -1);
            if (!HasSave()) return false;
            var d = J.O(MiniJson.Parse(File.ReadAllText(PathFile)));
            var inv = Inventory.I;
            inv.ResetAll();
            QuestManager.I.ResetAll();
            WorldManager.I.ResetAll();
            Game.I.Flags.Clear(); Game.I.Counters.Clear();
            room = J.S(d, "room", DB.StartRoom);
            pos = new Vector2(J.F(d, "px", -1), J.F(d, "py", -1));
            Game.I.PlayTime = J.F(d, "time");
            foreach (var f in J.Strings(d, "flags")) Game.I.Flags.Add(f);
            foreach (var kv in J.D(d, "counters")) Game.I.Counters[kv.Key] = (int)(double)kv.Value;
            var items = J.D(d, "items");
            foreach (var id in J.Strings(d, "order")) { inv.items[id] = J.I(items, id, 1); inv.order.Add(id); }
            var eq = J.Strings(d, "equip");
            if (eq.Count == 5) { inv.weapon = eq[0]; inv.shield = eq[1]; inv.armor = eq[2]; inv.head = eq[3]; inv.amulet = eq[4]; }
            var qk = J.Strings(d, "quick");
            for (int i = 0; i < 6 && i < qk.Count; i++) inv.quick[i] = qk[i];
            inv.money = J.I(d, "money"); inv.mana = J.F(d, "mana", 10); inv.baraka = J.I(d, "baraka"); inv.bonusHearts = J.I(d, "hearts");
            foreach (var s in J.Strings(d, "skills")) inv.skills.Add(s);
            foreach (var s in J.Strings(d, "spells")) inv.spells.Add(s);
            inv.currentSpell = J.S(d, "spell");
            inv.outfits.Clear();
            foreach (var s in J.Strings(d, "outfits")) inv.outfits.Add(s);
            if (inv.outfits.Count == 0) inv.outfits.Add("base");
            inv.outfit = J.S(d, "outfit", "base");
            foreach (var kv in J.D(d, "quests")) QuestManager.I.states[kv.Key] = kv.Value as string;
            foreach (var s in J.Strings(d, "questOrder")) QuestManager.I.order.Add(s);
            QuestManager.I.tracked = J.S(d, "tracked");
            foreach (var s in J.Strings(d, "visited")) WorldManager.I.visited.Add(s);
            WorldManager.I.respawnRoom = room;
            WorldManager.I.respawnPos = pos;
            return true;
        }
    }
}
