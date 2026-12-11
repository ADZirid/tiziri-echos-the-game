// =============================================================================
//  GasbaSystem.cs — la flûte en roseau (gasba). Tiziri joue 4 notes avec les
//  flèches ; une mélodie apprise déclenche son effet sur la salle :
//   Chant de la mémoire : ouvre les portes mélodiques, apaise un instant les Jnoun
//   Chant du vent       : active les bouches de vent (soulève Antée !)
//   Chant d'Anzar       : appelle la pluie (éteint la lave, blesse les Jnoun de feu)
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class GasbaSystem : MonoBehaviour
    {
        public static GasbaSystem I;
        public bool Active { get; private set; }
        readonly List<int> notes = new List<int>();
        float resultT;
        string result = "";
        static readonly string[] Arrow = { "↑", "→", "↓", "←" };

        void Awake() { I = this; }

        public void Open()
        {
            if (Inventory.I.Count("gasba") == 0) return;
            notes.Clear(); resultT = 0; result = "";
            Active = true;
            Game.I.SetState(GameState.Gasba);
            GameInput.Eat();
            Game.Notify(DB.T("gasba", "Tiziri joue de la gasba !"));
        }

        void Update()
        {
            if (!Active) return;
            if (resultT > 0)
            {
                resultT -= Time.unscaledDeltaTime;
                if (resultT <= 0) Close();
                return;
            }
            if (GameInput.Cancel) { Close(); return; }
            int n = -1;
            if (GameInput.NavUp) n = 0; else if (GameInput.NavRight) n = 1; else if (GameInput.NavDown) n = 2; else if (GameInput.NavLeft) n = 3;
            if (n < 0) return;
            notes.Add(n);
            AudioManager.I.Sfx("note_" + n, 0.9f, 1f, false);
            if (PlayerController.I != null) CombatSystem.I.SpawnFx("note", PlayerController.I.Center + new Vector2(0.4f, 0.6f + notes.Count * 0.15f), 0.8f);
            if (notes.Count >= 4) Evaluate();
        }

        void Evaluate()
        {
            string played = string.Join("", notes.ConvertAll(x => x.ToString()).ToArray());
            foreach (var kv in DB.Melodies)
            {
                string seq = string.Join("", kv.Value);
                if (seq != played) continue;
                if (!Game.I.Has("melody_" + kv.Key)) { result = "Une mélodie inconnue... Tiziri ne sait pas encore la jouer."; resultT = 1.3f; return; }
                result = DB.T("melody_" + kv.Key, kv.Key) + " !";
                resultT = 1.0f;
                Apply(kv.Key);
                return;
            }
            result = "La mélodie se perd dans le vent...";
            resultT = 1.1f;
        }

        void Apply(string m)
        {
            AudioManager.I.Sfx("quest", 0.7f);
            foreach (var o in new List<Interactable>(WorldManager.I.objects)) if (o != null) o.OnMelody(m);
            if (m == "pluie")
            {
                AudioManager.I.Sfx("water_flow");
                foreach (var h in FindObjectsByType<Hazard>(FindObjectsSortMode.None)) if (h.elem == Elem.Fire) Destroy(h.gameObject);
                foreach (var e in WorldManager.I.enemies)
                    if (e != null && e.alive && e.def.elem == "fire")
                        CombatSystem.I.ApplyDamage(e.health, new DamageInfo { amount = 3, elem = Elem.Water, source = e.transform.position });
                if (PlayerController.I != null) CombatSystem.I.SpawnFx("rain", PlayerController.I.Center, 1.2f, 3);
            }
            if (m == "memoire")
                foreach (var e in WorldManager.I.enemies)
                    if (e != null && e.alive && e.def.id.StartsWith("jinn")) e.health.AddStatus(Status.Freeze, 3f);
            Game.I.Set("played_" + m);
        }

        void Close()
        {
            Active = false;
            if (Game.I.State == GameState.Gasba) Game.I.SetState(GameState.Playing);
            GameInput.Eat();
        }

        public void Draw()
        {
            if (!Active) return;
            int w = 300, h = 74, x = (Gfx.W - w) / 2, y = 24;
            Gfx.Nine("ui_menu", x, y, w, h, Color.white);
            Gfx.TextCenter("Gasba — joue 4 notes (flèches)", x + w / 2, y + 8, Pal.Garance, "font_main", false);
            for (int i = 0; i < 4; i++)
            {
                int cx = x + w / 2 - 70 + i * 36;
                Gfx.Rect(cx, y + 28, 30, 24, i < notes.Count ? Pal.Or : Pal.Sable);
                Gfx.Frame(cx, y + 28, 30, 24, Pal.Nuit);
                if (i < notes.Count) Gfx.TextCenter(Arrow[notes[i]], cx + 15, y + 33, Pal.Nuit, "font_main", false);
            }
            if (result != "") Gfx.TextCenter(result, Gfx.W / 2, y + h + 6, Pal.Blanc, "font_main", true);
            // mélodies connues
            int ky = y + h + 26;
            foreach (var kv in DB.Melodies)
            {
                if (!Game.I.Has("melody_" + kv.Key)) continue;
                string s = DB.T("melody_" + kv.Key, kv.Key) + " : ";
                foreach (var nn in kv.Value) { int v; if (int.TryParse(nn, out v)) s += Arrow[v]; }
                Gfx.TextCenter(s, Gfx.W / 2, ky, Pal.Ecume, "font_main", true);
                ky += 14;
            }
        }
    }
}
