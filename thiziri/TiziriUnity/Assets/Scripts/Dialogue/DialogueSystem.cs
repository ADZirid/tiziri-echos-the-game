// =============================================================================
//  DialogueSystem.cs — boîtes de dialogue façon Pokémon DS.
//  · Boîte en bas de l'écran (parchemin, bordure berbère), portrait à gauche
//    dans un cadre de laiton, nom du PNJ dans une bannière en haut de la boîte
//  · Texte lettre par lettre (machine à écrire) avec « blips » de voix
//  · Appui = accélérer / passer à la suite ; fermeture automatique à la fin
//  · Dialogues enchaînés (« next »), choix, déclenchement de quêtes et actions
//  · État mémorisé (drapeaux seen_<id>) ; données dans Resources/Data/dialogues.json
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class DialogueSystem : MonoBehaviour
    {
        public static DialogueSystem I;

        [Header("Réglages")]
        [Tooltip("Caractères par seconde")] public float charsPerSecond = 42f;
        public float fastMultiplier = 4f;
        public int boxHeight = 74;

        public bool Active { get; private set; }
        string speaker, portrait, voice;
        readonly List<string> pages = new List<string>();
        int page;
        float shown;
        bool fast;
        Action onDone;
        List<string> pendingActions;
        string pendingNext;
        List<string> choices;
        int choiceIdx;
        bool inChoice;
        GameState prevState;
        float blipT;
        const int TextW = 640 - 16 - 92 - 24;

        void Awake() { I = this; }

        /// <summary>Lance un dialogue défini dans dialogues.json.</summary>
        public void Play(string id, Action done)
        {
            DialogueDef d;
            if (!DB.Dialogues.TryGetValue(id, out d))
            {
                Debug.LogWarning("[Tiziri] dialogue introuvable : " + id);
                if (done != null) done();
                return;
            }
            Game.I.Set("seen_" + id);
            string sp = d.speaker, po = d.portrait, vo = d.voice;
            NpcDef n;
            if (string.IsNullOrEmpty(po) && DB.Npcs.TryGetValue(d.speaker, out n)) { sp = n.name; po = n.portrait; vo = n.voice; }
            Begin(sp, po, vo, d.lines, done, d.actions, d.next, d.choices);
        }

        /// <summary>Affiche des lignes libres (panneaux, messages…).</summary>
        public void Say(string sp, string po, string vo, List<string> lines, Action done, List<string> ch = null)
        {
            Begin(sp, po, vo, lines, done, null, null, ch);
        }

        void Begin(string sp, string po, string vo, List<string> lines, Action done, List<string> actions, string next, List<string> ch)
        {
            if (!Active) prevState = Game.I.State == GameState.Dialogue ? GameState.Playing : Game.I.State;
            speaker = sp; portrait = po; voice = vo;
            pages.Clear();
            int maxW = string.IsNullOrEmpty(po) ? TextW + 84 : TextW;
            foreach (var l in lines)
            {
                var wrapped = Gfx.Wrap(l, maxW);
                for (int i = 0; i < wrapped.Count; i += 3)
                {
                    string pg = wrapped[i];
                    if (i + 1 < wrapped.Count) pg += "\n" + wrapped[i + 1];
                    if (i + 2 < wrapped.Count) pg += "\n" + wrapped[i + 2];
                    pages.Add(pg);
                }
            }
            if (pages.Count == 0) pages.Add("...");
            page = 0; shown = 0; fast = false;
            onDone = done;
            pendingActions = actions;
            pendingNext = next;
            choices = ch != null && ch.Count > 0 ? ch : null;
            inChoice = false; choiceIdx = 0;
            Active = true;
            openT = Time.unscaledTime;
            if (Game.I.State != GameState.Cutscene) Game.I.SetState(GameState.Dialogue);
            GameInput.Eat();
            AudioManager.I.Sfx("dialogue", 0.6f);
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.unscaledDeltaTime;
            string pg = pages[page];
            int total = Gfx.Count(pg);
            if (inChoice)
            {
                if (GameInput.NavUp) { choiceIdx = (choiceIdx + choices.Count - 1) % choices.Count; AudioManager.I.Sfx("ui_select"); }
                if (GameInput.NavDown) { choiceIdx = (choiceIdx + 1) % choices.Count; AudioManager.I.Sfx("ui_select"); }
                if (GameInput.Confirm)
                {
                    AudioManager.I.Sfx("ui_confirm");
                    var parts = choices[choiceIdx].Split('|');
                    Finish(parts.Length > 1 ? parts[1] : "");
                }
                return;
            }
            if (shown < total)
            {
                float before = shown;
                shown += dt * charsPerSecond * (fast ? fastMultiplier : 1f);
                blipT -= dt;
                if ((int)shown != (int)before && blipT <= 0) { AudioManager.I.Blip(voice); blipT = 0.07f; }
                if (GameInput.Confirm || GameInput.Attack) { if (fast) shown = total; fast = true; }
            }
            else if (GameInput.Confirm || GameInput.Attack || GameInput.Cancel)
            {
                AudioManager.I.Sfx("ui_select", 0.5f);
                if (page < pages.Count - 1) { page++; shown = 0; fast = false; }
                else if (choices != null) { inChoice = true; }
                else Finish(null);
            }
        }

        void Finish(string choiceActions)
        {
            var acts = pendingActions;
            var next = pendingNext;
            var done = onDone;
            Active = false;
            GameInput.Eat();
            if (Game.I.State == GameState.Dialogue) Game.I.SetState(prevState == GameState.Dialogue ? GameState.Playing : prevState);
            if (acts != null) Game.I.RunActions(acts);
            if (!string.IsNullOrEmpty(choiceActions))
                foreach (var a in choiceActions.Split(';')) Game.I.RunAction(a.Trim());
            if (!string.IsNullOrEmpty(next) && !Active) { Play(next, done); return; }
            if (done != null) done();
        }

        // ------------------------------------------------------------------ dessin

        float openT;

        /// <summary>La boîte apparaît avec un petit effet d'échelle (léger rebond), puis se dessine normalement.</summary>
        public void Draw()
        {
            if (!Active) return;
            float k = Mathf.Clamp01((Time.unscaledTime - openT) / 0.2f);
            if (k >= 1f) { DrawBox(); return; }
            float c1 = 1.70158f, c3 = c1 + 1f, e = 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);   // easeOutBack
            float sc = Mathf.Lerp(0.82f, 1f, e);
            var m = GUI.matrix;
            var pivot = new Vector2(Gfx.W / 2f * Gfx.ScaleX + Gfx.Offset.x, (Gfx.H - boxHeight / 2f - 8) * Gfx.ScaleY + Gfx.Offset.y);
            GUIUtility.ScaleAroundPivot(new Vector2(sc, sc), pivot);
            DrawBox();
            GUI.matrix = m;
        }

        void DrawBox()
        {
            int x = 8, y = Gfx.H - boxHeight - 8, w = Gfx.W - 16, h = boxHeight;
            Gfx.Rect(x + 3, y + 4, w, h, Pal.A(Pal.Nuit, 0.35f));   // ombre portée douce
            Gfx.Nine("ui_dialog", x, y, w, h, Color.white);
            UIFx.Corners(x, y, w, h, 4);
            UIFx.BiomeFrame(x, y, w, h);
            int tx = x + 18;
            if (!string.IsNullOrEmpty(portrait))
            {
                var ps = Res.GetSheet("portraits");
                int idx;
                if (ps.names.TryGetValue(portrait, out idx))
                {
                    UIFx.Glow(x + 39, y + 38, 40, Pal.A(Pal.Or, 0.35f * UIFx.Pulse(1.8f, 0.6f)));   // lueur du cadre de laiton
                    Gfx.Rect(x + 14, y + 13, 50, 50, Pal.Sable);
                    Gfx.CellIndex(ps, idx, x + 15, y + 14, Color.white);
                    Gfx.Tex(Res.Tex("ui_portrait_frame"), x + 9, y + 8, 60, 60, Color.white);
                }
                tx = x + 92;
            }
            if (!string.IsNullOrEmpty(speaker))
            {
                int bw = Gfx.Width(speaker) + 24;
                float fl = Mathf.Round(Mathf.Sin(UIFx.T * 2.2f) * 1.2f);   // bannière de tissu qui flotte
                Gfx.Rect(x + 72, y - 8 + fl, bw, 14, Pal.A(Pal.Nuit, 0.3f));
                Gfx.Nine("ui_banner", x + 70, y - 11 + fl, bw, 14, Color.white);
                Gfx.Text(speaker, x + 82, y - 11 + fl, Pal.Blanc, "font_main", true);
                UIFx.Diamond(x + 70, y - 4 + fl, 7, Pal.Or, Pal.TerreCuite, false);
                UIFx.Diamond(x + 70 + bw, y - 4 + fl, 7, Pal.Or, Pal.TerreCuite, false);
            }
            string pg = pages[page];
            int n = (int)shown;
            var lines = pg.Split('\n');
            int ly = y + 12;
            int remaining = n;
            foreach (var l in lines)
            {
                int cnt = Gfx.Count(l);
                Gfx.Text(l, tx, ly, Pal.Nuit, "font_main", false, Mathf.Min(remaining, cnt));
                remaining -= cnt;
                if (remaining <= 0) break;
                ly += 16;
            }
            if (n >= Gfx.Count(pg) && !inChoice)
                UIFx.NextArrow(x + w - 24, y + h - 20);
            if (inChoice)
            {
                int cw = 0;
                foreach (var c in choices) cw = Mathf.Max(cw, Gfx.Width(c.Split('|')[0]));
                int bw = cw + 44, bh = choices.Count * 18 + 14;
                int bx = x + w - bw - 4, by = y - bh - 4;
                Gfx.Nine("ui_menu", bx, by, bw, bh, Color.white);
                UIFx.BiomeFrame(bx, by, bw, bh);
                UIFx.Corners(bx, by, bw, bh, 3);
                for (int i = 0; i < choices.Count; i++)
                {
                    int cy = by + 8 + i * 18;
                    if (i == choiceIdx) UIFx.Khomsa(bx + 8, cy);
                    Gfx.Text(choices[i].Split('|')[0], bx + 28, cy + 1, i == choiceIdx ? Pal.Garance : Pal.Nuit, "font_main", false);
                }
            }
        }
    }
}
