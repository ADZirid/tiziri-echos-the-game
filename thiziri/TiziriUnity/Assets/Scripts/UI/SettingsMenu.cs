// =============================================================================
//  SettingsMenu.cs — écran « Paramètres », commun à l'écran titre et au menu
//  de pause. Pages : Son · Affichage · Commandes (· Partie en pause).
//  Clavier/manette : haut/bas = ligne, gauche/droite = valeur, Entrée = valider ;
//  en haut, la ligne des pages se parcourt avec gauche/droite.
//  Souris : clic sur les pages, curseurs (glisser), cases et touches.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public static class SettingsMenu
    {
        class Item
        {
            public string label;
            public int type;                 // 0 curseur, 1 case, 2 choix, 3 bouton
            public Func<float> get01;
            public Action<float> set01;
            public Func<string> text;
            public Action<int> step;
            public Action press;
            public string hint = "";
        }

        struct Hit { public Rect r; public int kind, a, b; }   // kind : 0 page, 1 ligne, 2 touche, 3 curseur, 4 fermer

        static int page, sel = -1, col;
        static bool inPauseMode;
        static int capAct = -1, capSlot;
        static string msg = "";
        static float msgT;
        static int dragSlider = -1;
        static readonly List<Hit> hits = new List<Hit>();
        static readonly List<Hit> drawHits = new List<Hit>();

        /// <summary>Zone (coordonnées 640x360) où le jeu doit dessiner l'aperçu de luminosité, sinon largeur nulle.</summary>
        public static Rect PreviewRect;
        public static bool Capturing { get { return capAct >= 0; } }

        static string[] Pages { get { return inPauseMode ? new[] { "Son", "Affichage", "Commandes", "Jeu", "Partie" } : new[] { "Son", "Affichage", "Commandes", "Jeu" }; } }

        public static void Open(bool inPause)
        {
            inPauseMode = inPause;
            page = Mathf.Clamp(page, 0, Pages.Length - 1);
            sel = -1; col = 0; capAct = -1; GameInput.Capturing = false; dragSlider = -1;
            hits.Clear(); drawHits.Clear();
        }

        static void Note(string s) { msg = s; msgT = 3f; }

        // ------------------------------------------------------------------ contenu des pages

        static List<Item> Items()
        {
            var l = new List<Item>();
            var am = AudioManager.I;
            switch (page)
            {
                case 0:
                    l.Add(Slider("Volume général", () => Settings.Master, v => Settings.Master = v));
                    l.Add(Slider("Musique", () => Settings.Music, v => Settings.Music = v));
                    l.Add(Slider("Effets sonores", () => Settings.Sfx, v => { Settings.Sfx = v; }, () => am.Sfx("ui_select")));
                    l.Add(Slider("Voix des dialogues", () => Settings.Voice, v => Settings.Voice = v, () => am.Blip("mid")));
                    l.Add(Slider("Ambiance", () => Settings.Ambient, v => Settings.Ambient = v));
                    l.Add(Toggle("Muet hors de la fenêtre", () => Settings.MuteUnfocused, () => Settings.MuteUnfocused = !Settings.MuteUnfocused));
                    l.Add(Button("Réinitialiser le son", () => { Settings.ResetAudio(); Note("Réglages du son rétablis."); }));
                    break;
                case 1:
                    l.Add(Toggle("Plein écran (F11)", () => Settings.Fullscreen, () => Settings.ToggleFullscreen()));
                    l.Add(new Item
                    {
                        label = "Mise à l'échelle", type = 2,
                        text = () => Settings.ScaleNames[Settings.ScaleMode],
                        step = d => { Settings.ScaleMode = (Settings.ScaleMode + d + 3) % 3; Settings.Save(); },
                        hint = Settings.ScaleMode == 0 ? "Remplit l'écran en gardant les proportions du jeu." :
                               Settings.ScaleMode == 1 ? "Pixels parfaitement réguliers, avec des bordures noires." :
                               "Occupe tout l'écran, quitte à déformer légèrement l'image."
                    });
                    l.Add(new Item
                    {
                        label = "Luminosité", type = 0,
                        get01 = () => (Settings.Brightness + 5) / 10f,
                        set01 = v => Settings.Brightness = Mathf.Clamp(Mathf.RoundToInt(v * 10f) - 5, -5, 5),
                        text = () => Settings.Brightness == 0 ? "normale" : (Settings.Brightness > 0 ? "+" : "") + Settings.Brightness,
                        hint = "L'aperçu ci-dessous montre l'effet sur le jeu."
                    });
                    l.Add(Toggle("Secousses de l'écran", () => Settings.ScreenShake, () => Settings.ScreenShake = !Settings.ScreenShake));
                    l.Add(Toggle("Synchro verticale", () => Settings.VSync, () => { Settings.VSync = !Settings.VSync; Settings.ApplyDisplay(); }));
                    l.Add(Toggle("Défilement fluide", () => Settings.SmoothCamera, () => { Settings.SmoothCamera = !Settings.SmoothCamera; }));
                    l.Add(new Item
                    {
                        label = "Zoom de la caméra", type = 2,
                        text = () => Gfx.ZoomNames[Mathf.Clamp(Settings.Zoom, 0, 2)],
                        step = d => { Settings.Zoom = Mathf.Clamp(Settings.Zoom + d, 0, 2); Settings.Save(); if (Game.I != null) Game.I.ApplyZoom(); },
                        hint = "Recule la caméra pour voir plus loin autour de Tiziri. Les trois réglages restent nets en 1080p."
                    });
                    l.Add(Button("Réinitialiser l'affichage", () => { Settings.ResetDisplay(); Note("Réglages d'affichage rétablis."); }));
                    break;
                case 3:
                    {
                        var dn = Toggle("Cycle jour et nuit", () => Settings.DayNight, () => Settings.DayNight = !Settings.DayNight);
                        dn.hint = "Dans l'Ahaggar, la nuit tombe peu à peu et réveille les Kel Essuf. Désactivé, il fait toujours jour (sauf dans l'antre d'Ahilal).";
                        l.Add(dn);
                        var um = Toggle("Interface animée", () => Settings.UIMotion, () => Settings.UIMotion = !Settings.UIMotion);
                        um.hint = "Cœur qui bat, gouttes de la fiole de mana. Désactivée, l'interface reste immobile.";
                        l.Add(um);
                    }
                    break;
                case 4:
                    l.Add(Button("Sauvegarder maintenant", () => { SaveManager.Save(); Note("Progression sauvegardée."); }));
                    l.Add(Button("Retour à l'écran titre", () => { UIManager.I.CloseForTitle(); Game.I.ToTitle(); }));
                    l.Add(Button("Quitter le jeu", () =>
                    {
                        // sauvegarde automatique si une partie est en cours (jamais depuis l'écran titre)
                        if (Game.I.State == GameState.Playing || Game.I.State == GameState.Menu) SaveManager.Save();
                        Application.Quit();
                    }));
                    break;
            }
            return l;
        }

        static Item Slider(string label, Func<float> get, Action<float> set, Action sample = null)
        {
            return new Item
            {
                label = label, type = 0, get01 = get,
                set01 = v => { float old = get(); set(Mathf.Clamp01(v)); if (sample != null && Mathf.Abs(old - get()) > 0.001f) sample(); },
                text = () => Mathf.RoundToInt(get() * 100) + " %"
            };
        }
        static Item Toggle(string label, Func<bool> get, Action flip)
        {
            return new Item { label = label, type = 1, text = () => get() ? "oui" : "non", press = () => { flip(); Settings.Save(); } };
        }
        static Item Button(string label, Action a) { return new Item { label = label, type = 3, press = a }; }

        // ------------------------------------------------------------------ entrées

        /// <summary>Retourne vrai quand le joueur referme l'écran.</summary>
        public static bool HandleInput()
        {
            if (msgT > 0) msgT -= Time.unscaledDeltaTime;
            hits.Clear(); hits.AddRange(drawHits);

            // --- attente d'une nouvelle touche
            if (capAct >= 0)
            {
                string k = GameInput.CaptureKey();
                if (k == null) return false;
                if (k != "")
                {
                    int stolen = GameInput.SetBind(capAct, capSlot, k);
                    Note(stolen >= 0 ? "« " + GameInput.KeyLabel(k) + " » retirée de « " + GameInput.ActNames[stolen] + " »." :
                                       GameInput.ActNames[capAct] + " : " + GameInput.KeyLabel(k));
                    AudioManager.I.Sfx("ui_confirm");
                }
                capAct = -1; GameInput.Capturing = false;
                GameInput.Eat();
                return false;
            }

            var pages = Pages;
            bool cmd = page == 2;
            var items = cmd ? null : Items();
            int rows = cmd ? 8 : items.Count;   // commandes : 7 lignes de touches + « réinitialiser »

            // --- souris
            if (dragSlider >= 0 && !cmd && dragSlider < items.Count)
            {
                if (!GameInput.MouseHeld) { dragSlider = -1; Settings.Save(); }
                else foreach (var h in hits) if (h.kind == 3 && h.a == dragSlider) { items[h.a].set01((GameInput.MouseUI.x - h.r.x) / h.r.width); break; }
            }
            if (GameInput.Click)
            {
                var m = GameInput.MouseUI;
                foreach (var h in hits)
                {
                    if (!h.r.Contains(m)) continue;
                    if (h.kind == 4) { GameInput.Eat(); return true; }
                    if (h.kind == 0) { page = h.a; sel = -1; col = 0; AudioManager.I.Sfx("ui_select"); return false; }
                    if (h.kind == 3 && !cmd) { sel = h.a; dragSlider = h.a; items[h.a].set01((m.x - h.r.x) / h.r.width); return false; }
                    if (h.kind == 2) { sel = h.a; col = h.b; StartCapture(); return false; }
                    if (h.kind == 1)
                    {
                        sel = h.a;
                        if (cmd) { if (sel == 7) ResetKeys(); }
                        else Activate(items[sel], 1);
                        return false;
                    }
                }
            }

            // --- clavier / manette
            if (GameInput.NavUp) { sel = sel <= -1 ? rows - 1 : sel - 1; AudioManager.I.Sfx("ui_select"); }
            if (GameInput.NavDown) { sel = sel >= rows - 1 ? -1 : sel + 1; AudioManager.I.Sfx("ui_select"); }
            int dir = GameInput.NavLeft ? -1 : GameInput.NavRight ? 1 : 0;
            if (sel == -1)
            {
                if (dir != 0) { page = (page + dir + pages.Length) % pages.Length; col = 0; AudioManager.I.Sfx("ui_select"); }
                if (GameInput.Confirm) { sel = 0; AudioManager.I.Sfx("ui_select"); }
                else if (GameInput.Cancel) { GameInput.Eat(); return true; }
                return false;
            }
            if (cmd)
            {
                if (dir != 0 && sel < 7) { col = Mathf.Clamp(col + dir, 0, 3); AudioManager.I.Sfx("ui_select"); }
                if (GameInput.ClearKey && sel < 7)
                {
                    int act = col < 2 ? sel : sel + 7;
                    GameInput.SetBind(act, col % 2, "");
                    Note(GameInput.ActNames[act] + " : touche effacée.");
                    GameInput.Eat();
                    return false;
                }
                if (GameInput.Confirm) { if (sel == 7) ResetKeys(); else StartCapture(); return false; }
            }
            else
            {
                var it = items[Mathf.Clamp(sel, 0, items.Count - 1)];
                if (dir != 0)
                {
                    if (it.type == 0) { it.set01(it.get01() + dir * 0.1f); Settings.Save(); }
                    else if (it.type == 2) { it.step(dir); AudioManager.I.Sfx("ui_select"); }
                    else if (it.type == 1) Activate(it, dir);
                }
                if (GameInput.Confirm && it.type != 0) Activate(it, 1);
            }
            if (GameInput.Cancel) { GameInput.Eat(); return true; }
            return false;
        }

        static void Activate(Item it, int dir)
        {
            if (it.type == 2) it.step(dir);
            else if (it.press != null) it.press();
            AudioManager.I.Sfx("ui_confirm");
            GameInput.Eat();
        }

        static void StartCapture()
        {
            capAct = col < 2 ? sel : sel + 7;
            capSlot = col % 2;
            GameInput.Capturing = true;
            GameInput.Eat();
            AudioManager.I.Sfx("ui_select");
        }

        static void ResetKeys()
        {
            GameInput.ResetBindings();
            Note("Touches par défaut rétablies.");
            AudioManager.I.Sfx("ui_confirm");
            GameInput.Eat();
        }

        // ------------------------------------------------------------------ dessin

        public static void Draw(int x, int y, int w, int h)
        {
            drawHits.Clear();
            PreviewRect = new Rect(0, 0, 0, 0);
            var pages = Pages;

            // ligne des pages
            int tx = x;
            for (int i = 0; i < pages.Length; i++)
            {
                int tw = Gfx.Width(pages[i]) + 20;
                bool s = i == page;
                Color bg = s ? Pal.Garance : Pal.A(Pal.TerreCuite, 0.35f);
                Gfx.Rect(tx, y, tw, 18, bg);
                if (sel == -1 && s) Gfx.Frame(tx - 1, y - 1, tw + 2, 20, Pal.Or);
                Gfx.Text(pages[i], tx + 10, y + 3, s ? Pal.Blanc : Pal.Nuit, "font_main", false);
                AddHit(new Rect(tx, y, tw, 18), 0, i, 0);
                tx += tw + 6;
            }
            // bouton fermer
            string close = "Échap : fermer";
            int cw = Gfx.Width(close, "font_small") + 12;
            Gfx.Rect(x + w - cw, y + 2, cw, 14, Pal.A(Pal.Nuit, 0.15f));
            Gfx.Text(close, x + w - cw + 6, y + 4, Pal.TerreCuite, "font_small", false);
            AddHit(new Rect(x + w - cw, y + 2, cw, 14), 4, 0, 0);

            Gfx.Rect(x, y + 22, w, 1, Pal.A(Pal.TerreCuite, 0.6f));
            int cy = y + 32;

            if (page == 2) DrawKeys(x, cy, w, h - 32);
            else DrawItems(x, cy, w, h - 32);

            // message
            if (msgT > 0 && msg != "")
                Gfx.Text(msg, x, y + h - 12, Pal.A(Pal.Indigo, Mathf.Clamp01(msgT * 2)), "font_small", false);
        }

        static void AddHit(Rect r, int kind, int a, int b) { drawHits.Add(new Hit { r = r, kind = kind, a = a, b = b }); }

        static void DrawItems(int x, int y, int w, int h)
        {
            var items = Items();
            bool preview = page == 1;
            int lw = 210;                              // largeur des libellés
            int cx = x + lw + 30;                      // début des contrôles
            int ctrlW = 200;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                int ry = y + i * 24;
                bool s = i == sel;
                if (s) Gfx.Rect(x - 4, ry - 3, w + 8, 20, Pal.A(Pal.Or, 0.25f));
                if (s) UIFx.Khomsa(x, ry - 1);
                Gfx.Text(it.label, x + 20, ry, s ? Pal.Garance : Pal.Nuit, "font_main", false);
                AddHit(new Rect(x - 4, ry - 3, cx - x, 20), 1, i, 0);
                switch (it.type)
                {
                    case 0:
                        {
                            float v = Mathf.Clamp01(it.get01());
                            Gfx.Rect(cx, ry + 4, ctrlW, 6, Pal.A(Pal.Nuit, 0.25f));
                            Gfx.Rect(cx, ry + 4, Mathf.Round(ctrlW * v), 6, s ? Pal.Garance : Pal.TerreCuite);
                            Gfx.Frame(cx - 1, ry + 3, ctrlW + 2, 8, Pal.A(Pal.Nuit, 0.6f));
                            float kx = cx + Mathf.Round(ctrlW * v);
                            Gfx.Rect(kx - 3, ry, 6, 14, s ? Pal.Or : Pal.Sable);
                            Gfx.Frame(kx - 3, ry, 6, 14, Pal.Nuit);
                            Gfx.Text(it.text(), cx + ctrlW + 10, ry, Pal.Nuit, "font_small", false);
                            AddHit(new Rect(cx - 4, ry - 3, ctrlW + 8, 20), 3, i, 0);
                            break;
                        }
                    case 1:
                        {
                            bool on = it.text() == "oui";
                            Gfx.Rect(cx, ry, 14, 14, Pal.A(Pal.Blanc, 0.8f));
                            Gfx.Frame(cx, ry, 14, 14, Pal.Nuit);
                            if (on) Gfx.Rect(cx + 3, ry + 3, 8, 8, Pal.Turquoise);
                            Gfx.Text(it.text(), cx + 22, ry, Pal.Nuit, "font_main", false);
                            AddHit(new Rect(cx - 4, ry - 3, ctrlW, 20), 1, i, 0);
                            break;
                        }
                    case 2:
                        {
                            string t = "← " + it.text() + " →";
                            Gfx.Text(t, cx, ry, s ? Pal.Garance : Pal.Nuit, "font_main", false);
                            AddHit(new Rect(cx - 4, ry - 3, Gfx.Width(t) + 8, 20), 1, i, 0);
                            break;
                        }
                    case 3:
                        AddHit(new Rect(x - 4, ry - 3, Gfx.Width(it.label) + 30, 20), 1, i, 0);
                        break;
                }
            }
            // aide de la ligne choisie
            if (sel >= 0 && sel < items.Count && items[sel].hint != "")
            {
                int hy = y + items.Count * 24 + 6;
                foreach (var l in Gfx.Wrap(items[sel].hint, preview ? w - 200 : w, "font_small")) { Gfx.Text(l, x, hy, Pal.Indigo, "font_small", false); hy += 11; }
            }
            if (page == 0 && sel == -1)
                Gfx.Text("Gauche/droite ou la souris pour régler un curseur.", x, y + items.Count * 24 + 6, Pal.TerreCuite, "font_small", false);

            // aperçu de la luminosité : le jeu y dessine l'image du monde avec le réglage choisi
            if (preview)
            {
                int pw = 144, ph = 81, px = x + w - pw - 6, py = y + items.Count * 24 + 2;
                Gfx.Rect(px - 3, py - 3, pw + 6, ph + 6, Pal.Nuit);
                PreviewRect = new Rect(px, py, pw, ph);
                Gfx.TextRight("Aperçu", px - 8, py + 2, Pal.TerreCuite, "font_small", false);   // en haut à gauche de la vignette, loin du cadre
            }
        }

        static void DrawKeys(int x, int y, int w, int h)
        {
            int colW = (w - 12) / 2;
            int nameW = 112, keyW = (colW - nameW - 8) / 2;
            Gfx.Text("Action", x + 4, y - 2, Pal.TerreCuite, "font_small", false);
            Gfx.Text("Touche 1", x + nameW + 4, y - 2, Pal.TerreCuite, "font_small", false);
            Gfx.Text("Touche 2", x + nameW + keyW + 10, y - 2, Pal.TerreCuite, "font_small", false);
            Gfx.Text("Action", x + colW + 16, y - 2, Pal.TerreCuite, "font_small", false);
            int ky = y + 12;
            for (int r = 0; r < 7; r++)
                for (int half = 0; half < 2; half++)
                {
                    int act = r + half * 7;
                    int bx = x + half * (colW + 12);
                    int ry = ky + r * 21;
                    bool rowSel = sel == r && (col / 2) == half;
                    Gfx.Text(GameInput.ActNames[act], bx + 4, ry + 3, rowSel ? Pal.Garance : Pal.Nuit, "font_small", false);
                    for (int s = 0; s < 2; s++)
                    {
                        int kx = bx + nameW + s * (keyW + 6);
                        bool cellSel = sel == r && col == half * 2 + s;
                        bool waiting = capAct == act && capSlot == s;
                        Color bg = waiting ? Pal.Or : cellSel ? Pal.A(Pal.Garance, 0.85f) : Pal.A(Pal.Blanc, 0.55f);
                        Gfx.Rect(kx, ry, keyW, 17, bg);
                        Gfx.Frame(kx, ry, keyW, 17, Pal.A(Pal.Nuit, 0.7f));
                        string label = waiting ? "…" : GameInput.KeyLabel(GameInput.GetBind(act, s));
                        while (label.Length > 2 && Gfx.Width(label, "font_small") > keyW - 6) label = label.Substring(0, label.Length - 1);
                        Gfx.TextCenter(label, kx + keyW / 2, ry + 3, cellSel && !waiting ? Pal.Blanc : Pal.Nuit, "font_small", false);
                        AddHit(new Rect(kx, ry, keyW, 17), 2, r, half * 2 + s);
                    }
                }
            int by = ky + 7 * 21 + 4;
            bool rs = sel == 7;
            string rl = "Rétablir les touches par défaut";
            int rw = Gfx.Width(rl) + 30;
            Gfx.Rect(x, by, rw, 18, rs ? Pal.A(Pal.Or, 0.45f) : Pal.A(Pal.TerreCuite, 0.25f));
            if (rs) UIFx.Khomsa(x + 2, by + 1);
            Gfx.Text(rl, x + 22, by + 3, rs ? Pal.Garance : Pal.Nuit, "font_main", false);
            AddHit(new Rect(x, by, rw, 18), 1, 7, 0);

            string help = capAct >= 0
                ? "Appuie sur la nouvelle touche pour « " + GameInput.ActNames[capAct] + " » · Échap : annuler"
                : "Entrée ou clic : changer · Suppr : effacer · Fixes : Échap, Entrée, flèches, 1-6, F11";
            Gfx.Text(help, x, by + 24, capAct >= 0 ? Pal.Garance : Pal.TerreCuite, "font_small", false);
            Gfx.Text("Le nom affiché est celui de la touche sur ton clavier.", x, by + 36, Pal.A(Pal.TerreCuite, 0.8f), "font_small", false);
        }
    }
}
