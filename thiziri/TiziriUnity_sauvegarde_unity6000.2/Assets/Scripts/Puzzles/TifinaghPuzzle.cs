// =============================================================================
//  TifinaghPuzzle.cs — puzzle des stèles : le joueur relève sur des stèles une
//  séquence de symboles Tifinagh (avec leur ordre), puis la reproduit sur un autel.
//  Interface : grille de 9 symboles sélectionnables (clavier/manette ou souris),
//  retour visuel et sonore à chaque choix, validation, récompense ou remise à zéro.
//  Plusieurs puzzles (séquences différentes) sont définis dans quests.json.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class TifinaghPuzzle : MonoBehaviour
    {
        public static TifinaghPuzzle I;

        [Tooltip("Alphabet utilisé par défaut (néo-tifinagh)")]
        public char[] tifinagh = { 'ⵣ', 'ⴰ', 'ⵔ', 'ⵉ', 'ⵎ', 'ⵏ', 'ⵡ', 'ⵢ', 'ⵍ', 'ⴽ', 'ⴳ', 'ⵙ' };
        [Tooltip("Délai avant fermeture après réussite")] public float successDelay = 0.9f;

        public bool Active { get; private set; }
        PuzzleDef def;
        char[] grid = new char[9];
        readonly List<char> input = new List<char>();
        int cursor;
        Action<bool> callback;
        float feedbackT, shakeT;
        bool success;
        int lastPicked = -1;
        static readonly Dictionary<char, Sprite> glyphCache = new Dictionary<char, Sprite>();

        void Awake() { I = this; }

        /// <summary>Sprite d'un glyphe Tifinagh (police 32 px) pour le monde.</summary>
        public static Sprite GlyphSprite(char c, bool small)
        {
            Sprite s;
            if (glyphCache.TryGetValue(c, out s)) return s;
            var f = Gfx.Font("font_tifinagh_big");
            int[] g;
            if (!f.glyphs.TryGetValue(c, out g)) return null;
            var r = new Rect(g[0], f.tex.height - g[1] - f.cellh, Mathf.Max(1, g[2]), f.cellh);
            s = Sprite.Create(f.tex, r, new Vector2(0.5f, 0.5f), Res.PPU, 0, SpriteMeshType.FullRect);
            glyphCache[c] = s;
            return s;
        }

        public void Open(string puzzleId, Action<bool> cb)
        {
            if (!DB.Puzzles.TryGetValue(puzzleId, out def)) { Debug.LogWarning("[Tiziri] puzzle inconnu " + puzzleId); if (cb != null) cb(false); return; }
            callback = cb;
            string syms = def.symbols;
            for (int i = 0; i < 9; i++) grid[i] = i < syms.Length ? syms[i] : tifinagh[i % tifinagh.Length];
            input.Clear(); cursor = 4; success = false; feedbackT = 0; lastPicked = -1;
            Active = true;
            Game.I.SetState(GameState.Puzzle);
            AudioManager.I.Sfx("stele");
            GameInput.Eat();
        }

        void Close(bool ok)
        {
            Active = false;
            Game.I.SetState(GameState.Playing);
            GameInput.Eat();
            if (callback != null) callback(ok);
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.unscaledDeltaTime;
            if (feedbackT > 0) feedbackT -= dt;
            if (shakeT > 0) shakeT -= dt;
            if (success)
            {
                if (feedbackT <= 0) Close(true);
                return;
            }
            if (GameInput.Cancel) { AudioManager.I.Sfx("ui_select", 0.6f, 0.8f); Close(false); return; }
            if (GameInput.NavLeft) Move(-1, 0);
            if (GameInput.NavRight) Move(1, 0);
            if (GameInput.NavUp) Move(0, -1);
            if (GameInput.NavDown) Move(0, 1);
            if (GameInput.Confirm) Pick(cursor);
            if (GameInput.Click)
            {
                // grille cliquable à la souris
                int px = (Gfx.W - 260) / 2, gx = px + 130 - 81, gy = 40 + 62;
                for (int i = 0; i < 9; i++)
                {
                    var r = new Rect(gx + (i % 3) * 56, gy + (i / 3) * 52, 50, 46);
                    if (r.Contains(GameInput.MouseUI)) { cursor = i; Pick(i); break; }
                }
            }
        }

        void Move(int dx, int dy)
        {
            int x = cursor % 3, y = cursor / 3;
            x = (x + dx + 3) % 3; y = (y + dy + 3) % 3;
            cursor = y * 3 + x;
            AudioManager.I.Sfx("ui_select", 0.5f);
        }

        void Pick(int i)
        {
            input.Add(grid[i]);
            lastPicked = i;
            feedbackT = 0.25f;
            AudioManager.I.Sfx("note_" + (i % 4), 0.8f, 1f + (i / 4) * 0.12f, false);
            if (input.Count >= def.sequence.Length)
            {
                if (new string(input.ToArray()) == def.sequence)
                {
                    success = true; feedbackT = successDelay;
                    AudioManager.I.Sfx("quest");
                    Game.Notify("Les signes s'illuminent : l'autel répond !");
                }
                else
                {
                    shakeT = 0.4f;
                    AudioManager.I.Sfx("hurt", 0.6f, 0.7f);
                    Game.Notify("Les signes s'éteignent... La séquence est fausse.");
                    input.Clear();
                }
            }
        }

        public void Draw()
        {
            if (!Active) return;
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.6f));
            int pw = 260, ph = 250;
            int px = (Gfx.W - pw) / 2 + (shakeT > 0 ? (Mathf.FloorToInt(shakeT * 60) % 2 == 0 ? 3 : -3) : 0), py = 40;
            Gfx.Nine("ui_menu", px, py, pw, ph, Color.white);
            Gfx.TextCenter("Autel des signes", px + pw / 2, py + 8, Pal.Garance, "font_main", false);
            // séquence saisie
            int n = def.sequence.Length;
            int sx = px + pw / 2 - n * 14;
            for (int k = 0; k < n; k++)
            {
                Gfx.Rect(sx + k * 28, py + 28, 24, 24, Pal.TerreCuite);
                Gfx.Frame(sx + k * 28, py + 28, 24, 24, Pal.Nuit);
                if (k < input.Count) Gfx.Text(input[k].ToString(), sx + k * 28 + 4, py + 32, success ? Pal.Ecume : Pal.Blanc, "font_tifinagh", false);
            }
            // grille 3x3
            int gx = px + pw / 2 - 81, gy = py + 62;
            var big = Gfx.Font("font_tifinagh_big");
            for (int i = 0; i < 9; i++)
            {
                int cx = gx + (i % 3) * 56, cy = gy + (i / 3) * 52;
                bool sel = i == cursor;
                bool fb = i == lastPicked && feedbackT > 0;
                Gfx.Rect(cx, cy, 50, 46, fb ? Pal.Turquoise : (sel ? Pal.Or : Pal.Sable));
                Gfx.Frame(cx, cy, 50, 46, Pal.Nuit);
                int w = Gfx.Width(grid[i].ToString(), "font_tifinagh_big");
                Gfx.Text(grid[i].ToString(), cx + 25 - w / 2, cy + 7, success ? Pal.Turquoise : Pal.Nuit, "font_tifinagh_big", false);
            }
            Gfx.TextCenter("Flèches : choisir · E : graver · Échap : quitter", px + pw / 2, py + ph - 20, Pal.Nuit, "font_small", false);
            if (!string.IsNullOrEmpty(def.hint)) Gfx.TextCenter(def.hint, Gfx.W / 2, py + ph + 6, Pal.Blanc, "font_main", true);
        }
    }
}
