// =============================================================================
//  UIManager.cs — toute l'interface : écran titre, HUD (cœurs-losanges, sablier
//  de mana, soleil d'endurance, mini-carte, emplacements rapides, dirhams,
//  quête suivie), notifications, bannière de région, menu de pause (Sac,
//  Équipement, Capacités, Quêtes, Carte, Options), boutique, forge, game over,
//  obscurité des grottes, tempêtes de sable, fondus.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager I;

        // fondu
        float fade = 1f, fadeFrom, fadeTo, fadeDur, fadeT;
        Action fadeCb;
        bool fading;
        // notifications
        class Note { public string text; public float t; }
        readonly List<Note> notes = new List<Note>();
        string banner = ""; float bannerT;
        // menus
        enum Screen2 { None, Title, Pause, Shop, Forge, GameOver }
        Screen2 screen = Screen2.None;
        int titleIdx, titleSub;   // titleSub : 0 menu, 1 options
        int tab, sel, sel2;
        string shopId = "merchant";
        bool shopSell;
        int goIdx;
        // obscurité
        Texture2D darkTex;
        Color32[] darkPx;
        const int DW = 160, DH = 90;
        static readonly string[] Tabs = { "Sac", "Équipement", "Capacités", "Quêtes", "Carte", "Paramètres" };
        bool settingsOpen;
        // confirmation « Quitter le jeu ? » (Échap ou bouton ✕ du HUD)
        bool quitConfirm;
        int quitIdx;   // 0 = Reprendre, 1 = Quitter

        void Awake() { I = this; }

        // ------------------------------------------------------------------ fondus

        public float FadeLevel { get { return fade; } }
        public void FadeOut(float d, Action cb) { StartFade(fade, 1f, d, cb); }
        public void FadeIn(float d, Action cb) { StartFade(fade, 0f, d, cb); }

        void StartFade(float from, float to, float d, Action cb)
        {
            fadeFrom = from; fadeTo = to; fadeDur = Mathf.Max(0.01f, d); fadeT = 0; fadeCb = cb; fading = true;
        }

        public void Notify(string msg)
        {
            notes.Add(new Note { text = msg, t = 0 });
            if (notes.Count > 4) notes.RemoveAt(0);
        }

        public void RegionBanner(string n) { banner = n; bannerT = 3f; }

        // ------------------------------------------------------------------ ouverture d'écrans

        public void ShowTitle() { screen = Screen2.Title; titleIdx = SaveManager.HasSave() ? 1 : 0; titleSub = 0; FadeIn(1f, null); }
        public void ShowGameOver()
        {
            screen = Screen2.GameOver; goIdx = 0; settingsOpen = false;
            GameInput.Capturing = false;   // jamais de saisie de touche « oubliée » sur cet écran
            GameInput.Eat();
        }

        public void OpenPause(int t)
        {
            screen = Screen2.Pause; tab = t; sel = 0; sel2 = 0; settingsOpen = false;
            MapView.Open();
            Game.I.SetState(GameState.Menu);
            AudioManager.I.Sfx("ui_inventory");
        }

        public void OpenSkills() { OpenPause(2); }

        public void OpenShop(string id)
        {
            shopId = id; screen = Screen2.Shop; sel = 0; shopSell = false;
            Game.I.SetState(GameState.Shop);
            AudioManager.I.Sfx("ui_inventory");
        }

        public void OpenForge()
        {
            screen = Screen2.Forge; sel = 0;
            Game.I.SetState(GameState.Shop);
            AudioManager.I.Sfx("ui_inventory");
        }

        /// <summary>Ferme le menu de pause sans repasser en jeu (retour à l'écran titre).</summary>
        public void CloseForTitle() { screen = Screen2.None; settingsOpen = false; GameInput.Eat(); }

        void CloseMenu()
        {
            settingsOpen = false;
            GameInput.Capturing = false;
            screen = Screen2.None;
            Game.I.SetState(GameState.Playing);
            GameInput.Eat();
            AudioManager.I.Sfx("ui_select", 0.6f, 0.8f);
        }

        // ------------------------------------------------------------------ confirmation de sortie

        /// <summary>Dialogue « Quitter le jeu ? » — ouvert par Échap ou le bouton ✕ du HUD.</summary>
        public void OpenQuitConfirm()
        {
            if (quitConfirm) return;
            quitConfirm = true; quitIdx = 0;   // la sortie n'est jamais pré-sélectionnée
            Game.I.SetState(GameState.Menu);   // fige le monde pendant la demande
            GameInput.Eat();
            AudioManager.I.Sfx("ui_select");
        }

        void CloseQuitConfirm()
        {
            quitConfirm = false;
            Game.I.SetState(GameState.Playing);
            GameInput.Eat();
            AudioManager.I.Sfx("ui_select", 0.6f, 0.8f);
        }

        /// <summary>Sauvegarde la partie puis ferme l'application.</summary>
        void QuitGame()
        {
            AudioManager.I.Sfx("ui_confirm");
            SaveManager.Save();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;   // en éditeur : arrêter le mode Lecture
#endif
        }

        /// <summary>Rectangle d'un bouton du dialogue (valeurs identiques à DrawQuitConfirm).</summary>
        static Rect QuitBtn(int i)
        {
            const int bw = 92, bh = 24, gap = 14;
            return new Rect(Gfx.W / 2 - bw - gap / 2 + i * (bw + gap), Gfx.H / 2 + 6, bw, bh);
        }

        void QuitConfirmInput()
        {
            if (GameInput.NavLeft || GameInput.NavRight) { quitIdx = 1 - quitIdx; AudioManager.I.Sfx("ui_select"); }
            bool clicked = false;
            if (GameInput.Click)
                for (int i = 0; i < 2; i++)
                    if (QuitBtn(i).Contains(GameInput.MouseUI)) { quitIdx = i; clicked = true; }
            if (GameInput.Cancel || GameInput.Menu) { CloseQuitConfirm(); return; }   // Échap : annuler
            if (!GameInput.Confirm && !clicked) return;
            GameInput.Eat();
            if (quitIdx == 0) CloseQuitConfirm(); else QuitGame();
        }

        void DrawQuitConfirm()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.72f));
            int w = 252, h = 96, x = Gfx.W / 2 - w / 2, y = Gfx.H / 2 - h / 2 - 6;
            Gfx.Nine("ui_menu", x, y, w, h, Color.white);
            UIFx.BiomeFrame(x, y, w, h);
            UIFx.Corners(x, y, w, h, 4);
            Gfx.TextCenter("Quitter le jeu ?", Gfx.W / 2, y + 14, Pal.Or, "font_main", false);
            Gfx.TextCenter("Ta progression sera sauvegardée.", Gfx.W / 2, y + 34, Pal.Sable, "font_small", false);
            for (int i = 0; i < 2; i++)
            {
                var r = QuitBtn(i);
                bool s = i == quitIdx;
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", (int)r.x, (int)r.y, (int)r.width, (int)r.height, Color.white);
                Gfx.TextCenter(i == 0 ? "Reprendre" : "Quitter", r.x + r.width / 2, r.y + 6, s ? Pal.Garance : Pal.Nuit, "font_main", false);
            }
        }

        // ------------------------------------------------------------------ logique

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (fading)
            {
                fadeT += dt;
                fade = Mathf.Lerp(fadeFrom, fadeTo, fadeT / fadeDur);
                if (fadeT >= fadeDur) { fade = fadeTo; fading = false; var cb = fadeCb; fadeCb = null; if (cb != null) cb(); }
            }
            for (int i = notes.Count - 1; i >= 0; i--) { notes[i].t += dt; if (notes[i].t > 3.2f) notes.RemoveAt(i); }
            if (bannerT > 0) bannerT -= dt;
            if (screen == Screen2.GameOver) DiagnoseGameOverInput();
            if (fading && screen != Screen2.GameOver) return;
            if (quitConfirm) { QuitConfirmInput(); return; }   // le dialogue de sortie intercepte toute la saisie
            if (screen == Screen2.None && Game.I.State == GameState.Playing && !Game.I.Frozen && GameInput.Click)
            {
                int hb = HudButtonAt(GameInput.MouseUI);
                if (hb >= 0) { GameInput.Eat(); if (hb == 6) OpenQuitConfirm(); else OpenPause(hb); return; }
            }
            switch (screen)
            {
                case Screen2.Title: if (Game.I.State == GameState.Title) TitleInput(); break;
                case Screen2.GameOver: GameOverInput(); break;
                case Screen2.Pause: PauseInput(); break;
                case Screen2.Shop: ShopInput(); break;
                case Screen2.Forge: ForgeInput(); break;
            }
        }

        void TitleInput()
        {
            if (titleSub == 1) { if (SettingsMenu.HandleInput()) { titleSub = 0; Settings.Save(); } return; }
            if (GameInput.NavUp) { titleIdx = (titleIdx + 3) % 4; AudioManager.I.Sfx("ui_select"); }
            if (GameInput.NavDown) { titleIdx = (titleIdx + 1) % 4; AudioManager.I.Sfx("ui_select"); }
            bool clicked = false;
            if (GameInput.Click)
            {
                var m = GameInput.MouseUI;
                for (int i = 0; i < 4; i++)
                    if (m.x >= Gfx.W / 2 - 80 && m.x <= Gfx.W / 2 + 80 && m.y >= 186 + 28 * i && m.y < 208 + 28 * i) { titleIdx = i; clicked = true; }
            }
            if (!GameInput.Confirm && !clicked) return;
            AudioManager.I.Sfx("ui_confirm");
            switch (titleIdx)
            {
                case 0: screen = Screen2.None; Game.I.NewGame(); break;
                case 1: if (SaveManager.HasSave()) { screen = Screen2.None; Game.I.Continue(); } else AudioManager.I.Sfx("hurt", 0.4f); break;
                case 2: titleSub = 1; SettingsMenu.Open(false); break;
                case 3: Application.Quit(); break;
            }
            GameInput.Eat();
        }

        static readonly string[] GameOverItems = { "Se relever (dernier marabout)", "Retour à l'écran titre" };
        const int GameOverY = 190, GameOverStep = 30, GameOverH = 24;

        static Rect GameOverButton(int i)
        {
            int bw = 0;
            foreach (var s in GameOverItems) bw = Mathf.Max(bw, Gfx.Width(s));
            bw += 48;
            return new Rect(Gfx.W / 2 - bw / 2, GameOverY + i * GameOverStep, bw, GameOverH);
        }

        /// <summary>
        /// Écran de game over piloté aussi par les événements de fenêtre (clic, touche) que Windows envoie
        /// directement : ils ne dépendent ni de l'Input System ni de l'ordre des Update. Vrai si l'événement est traité.
        /// </summary>
        public bool OnWindowEvent(Event e)
        {
            if (screen != Screen2.GameOver || e == null) return false;
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                Gfx.ComputeScale();
                var m = new Vector2((e.mousePosition.x - Gfx.Offset.x) / Mathf.Max(0.01f, Gfx.ScaleX), (e.mousePosition.y - Gfx.Offset.y) / Mathf.Max(0.01f, Gfx.ScaleY));
                for (int i = 0; i < 2; i++)
                    if (GameOverButton(i).Contains(m)) { goIdx = i; GameOverChoose(); return true; }
                Debug.Log("[Tiziri][game over] clic hors des boutons : " + m + " (boutons " + GameOverButton(0) + " / " + GameOverButton(1) + ")");
                return false;
            }
            if (e.type != EventType.KeyDown) return false;
            switch (e.keyCode)
            {
                case KeyCode.UpArrow: case KeyCode.DownArrow: case KeyCode.W: case KeyCode.S: case KeyCode.Z:
                    goIdx = 1 - goIdx; AudioManager.I.Sfx("ui_select"); return true;
                case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.Space: case KeyCode.E: case KeyCode.J:
                    GameOverChoose(); return true;
            }
            return false;
        }

        void GameOverChoose()
        {
            if (screen != Screen2.GameOver) return;
            AudioManager.I.Sfx("ui_confirm");
            screen = Screen2.None;
            if (goIdx == 0) Game.I.Respawn(); else Game.I.ToTitle();
            GameInput.Eat();
        }

        void GameOverInput()
        {
            if (GameInput.NavUp || GameInput.NavDown) { goIdx = 1 - goIdx; AudioManager.I.Sfx("ui_select"); }
            bool clicked = false;
            for (int i = 0; i < 2; i++)
                if (GameInput.Click && GameOverButton(i).Contains(GameInput.MouseUI)) { goIdx = i; clicked = true; }   // le survol ne change rien : le clavier garde la main
            if (!GameInput.Confirm && !clicked) return;
            GameOverChoose();
        }

        /// <summary>Bandeau quand la fenêtre n'a plus le clavier : un clic dans le jeu le rend.</summary>
        void DrawFocusHint()
        {
            const string msg = "Le clavier est dans une autre fenêtre : clique dans le jeu pour reprendre.";
            int w = Gfx.Width(msg, "font_small") + 24;
            int x = Gfx.W / 2 - w / 2, y = 6;
            Gfx.Rect(x, y, w, 16, Pal.A(Pal.Nuit, 0.85f));
            Gfx.Frame(x, y, w, 16, Pal.Or);
            Gfx.TextCenter(msg, Gfx.W / 2, y + 4, Pal.Blanc, "font_small", false);
        }

        float diagGoT = -10f;

        /// <summary>Si une touche est enfoncée sur l'écran de game over sans effet, on note l'état dans Player.log.</summary>
        void DiagnoseGameOverInput()
        {
            bool raw = false;
#if ENABLE_INPUT_SYSTEM
            raw = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            raw |= Input.anyKeyDown && !Input.GetMouseButtonDown(0);
#endif
            if (!raw || GameInput.Confirm || GameInput.NavUp || GameInput.NavDown) return;
            if (Time.unscaledTime - diagGoT < 1f) return;
            diagGoT = Time.unscaledTime;
            Debug.Log("[Tiziri][game over] touche sans effet · fondu=" + fading + " · saisie=" + GameInput.Capturing + " · état=" + Game.I.State + " · focus=" + Application.isFocused);
        }

        void PauseInput()
        {
            if (tab == 5 && !settingsOpen) { SettingsMenu.Open(true); settingsOpen = true; }
            if (tab != 5) settingsOpen = false;
            if (!SettingsMenu.Capturing || tab != 5)
            {
                if (GameInput.Menu || GameInput.Pause || (GameInput.Cancel && tab != 5)) { CloseMenu(); return; }   // Échap ou Tab : refermer
                if (GameInput.SlotNext || GameInput.Map) { tab = (tab + 1) % Tabs.Length; sel = 0; AudioManager.I.Sfx("ui_select"); return; }
                if (GameInput.Click)
                {
                    // clic sur un onglet : mêmes rectangles que le dessin (TabRect)
                    for (int i = 0; i < Tabs.Length; i++)
                        if (TabRect(i).Contains(GameInput.MouseUI))
                        { if (tab != i) { tab = i; sel = 0; AudioManager.I.Sfx("ui_select"); } GameInput.Click = false; return; }
                }
            }
            var inv = Inventory.I;
            switch (tab)
            {
                case 0: // sac
                    {
                        var list = inv.order;
                        int cols = 7;
                        if (list.Count == 0) { TabNav(); break; }
                        if (GameInput.NavLeft) { if (sel % cols == 0) { tab = Tabs.Length - 1; sel = 0; } else sel--; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.NavRight) { if (sel % cols == cols - 1 || sel == list.Count - 1) { tab = 1; sel = 0; } else sel++; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.NavUp && sel >= cols) { sel -= cols; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.NavDown && sel + cols < list.Count) { sel += cols; AudioManager.I.Sfx("ui_select"); }
                        sel = Mathf.Clamp(sel, 0, list.Count - 1);
                        string id = list[sel];
                        if (GameInput.Confirm)
                        {
                            var d = DB.Item(id);
                            if (d != null && d.cat == "consumable") inv.Use(id);
                            else if (d != null && (d.cat == "weapon" || d.cat == "shield" || d.cat == "armor" || d.cat == "amulet")) inv.Equip(id);
                            else if (d != null && d.cat == "tool") { AssignQuick(id); }
                        }
                        if (GameInput.SlotKey >= 0) { inv.quick[GameInput.SlotKey] = id; Game.Notify(DB.Item(id) != null ? DB.Item(id).name + " → emplacement " + (GameInput.SlotKey + 1) : id); AudioManager.I.Sfx("ui_confirm"); }
                    }
                    break;
                case 1: // équipement
                    if (!TabNav())
                    {
                        if (GameInput.NavUp) { sel = (sel + 5) % 6; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.NavDown) { sel = (sel + 1) % 6; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.Confirm) CycleEquip(sel);
                    }
                    break;
                case 2: // capacités
                    {
                        if (GameInput.NavLeft) { if (sel % 3 == 0) { tab = 1; sel = 0; } else sel--; AudioManager.I.Sfx("ui_select"); }
                        else if (GameInput.NavRight) { if (sel % 3 == 2) { tab = 3; sel = 0; } else sel++; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.NavUp && sel >= 3) { sel -= 3; AudioManager.I.Sfx("ui_select"); }
                        if (GameInput.NavDown && sel + 3 < DB.Skills.Count) { sel += 3; AudioManager.I.Sfx("ui_select"); }
                        sel = Mathf.Clamp(sel, 0, Mathf.Max(0, DB.Skills.Count - 1));
                        if (GameInput.Confirm && DB.Skills.Count > 0)
                        {
                            var s = SkillAt(sel);
                            if (s != null && !inv.Unlock(s)) AudioManager.I.Sfx("hurt", 0.4f);
                        }
                    }
                    break;
                case 3: // quêtes
                    if (!TabNav())
                    {
                        int n = QuestManager.I.order.Count;
                        if (n > 0)
                        {
                            if (GameInput.NavUp) sel = (sel + n - 1) % n;
                            if (GameInput.NavDown) sel = (sel + 1) % n;
                            if (GameInput.Confirm) QuestManager.I.tracked = QuestManager.I.order[sel];
                        }
                    }
                    break;
                case 4: if (!MapView.HandleInput()) TabNav(); break;
                case 5: // paramètres
                    if (SettingsMenu.HandleInput()) { Settings.Save(); CloseMenu(); }
                    break;
            }
        }

        bool TabNav()
        {
            if (GameInput.NavLeft) { tab = (tab + Tabs.Length - 1) % Tabs.Length; sel = 0; AudioManager.I.Sfx("ui_select"); return true; }
            if (GameInput.NavRight) { tab = (tab + 1) % Tabs.Length; sel = 0; AudioManager.I.Sfx("ui_select"); return true; }
            return false;
        }

        void AssignQuick(string id)
        {
            var inv = Inventory.I;
            for (int i = 0; i < 6; i++) if (inv.quick[i] == id) { Game.Notify("Déjà en emplacement " + (i + 1) + " (touches 1-6 pour changer)."); return; }
            for (int i = 0; i < 6; i++) if (string.IsNullOrEmpty(inv.quick[i]) || inv.Count(inv.quick[i]) == 0) { inv.quick[i] = id; Game.Notify("Placé en emplacement " + (i + 1) + "."); return; }
            inv.quick[inv.selectedSlot] = id;
        }

        static readonly string[] EquipSlots = { "Arme", "Bouclier", "Armure", "Coiffe", "Amulette", "Tenue" };

        void CycleEquip(int slot)
        {
            var inv = Inventory.I;
            if (slot == 5)
            {
                int i = inv.outfits.IndexOf(inv.outfit);
                inv.outfit = inv.outfits[(i + 1) % inv.outfits.Count];
                AudioManager.I.Sfx("ui_confirm");
                return;
            }
            var opts = new List<string> { "" };
            foreach (var id in inv.order)
            {
                var d = DB.Item(id);
                if (d == null) continue;
                if (slot == 0 && d.cat == "weapon") opts.Add(id);
                if (slot == 1 && d.cat == "shield") opts.Add(id);
                if (slot == 2 && d.cat == "armor" && d.slot != "head") opts.Add(id);
                if (slot == 3 && d.cat == "armor" && d.slot == "head") opts.Add(id);
                if (slot == 4 && d.cat == "amulet") opts.Add(id);
            }
            string cur = slot == 0 ? inv.weapon : slot == 1 ? inv.shield : slot == 2 ? inv.armor : slot == 3 ? inv.head : inv.amulet;
            int k = Mathf.Max(0, opts.IndexOf(cur));
            string next = opts[(k + 1) % opts.Count];
            if (slot == 0 && next == "" && opts.Count > 1) next = opts[1 % opts.Count];
            if (next == "") { if (slot == 1) inv.shield = ""; if (slot == 2) inv.armor = ""; if (slot == 3) inv.head = ""; if (slot == 4) inv.amulet = ""; AudioManager.I.Sfx("ui_select"); }
            else inv.Equip(next);
        }

        SkillDef SkillAt(int i)
        {
            // grille 3 branches (colonnes) x niveaux (lignes)
            var branches = new[] { "tazmert", "tafat", "adu" };
            int col = i % 3, row = i / 3;
            foreach (var s in DB.Skills) if (s.branch == branches[col] && s.tier == row) return s;
            return null;
        }

        List<string> ShopStock()
        {
            var d = J.O(Res.Data("items"));
            return J.Strings(J.D(d, "shops"), shopId);
        }

        void ShopInput()
        {
            if (GameInput.Cancel || GameInput.Menu) { CloseMenu(); return; }
            var inv = Inventory.I;
            if (GameInput.NavLeft || GameInput.NavRight) { shopSell = !shopSell; sel = 0; AudioManager.I.Sfx("ui_select"); }
            var list = shopSell ? Sellable() : ShopStock();
            if (list.Count == 0) return;
            if (GameInput.NavUp) { sel = (sel + list.Count - 1) % list.Count; AudioManager.I.Sfx("ui_select"); }
            if (GameInput.NavDown) { sel = (sel + 1) % list.Count; AudioManager.I.Sfx("ui_select"); }
            sel = Mathf.Clamp(sel, 0, list.Count - 1);
            if (!GameInput.Confirm) return;
            var it = DB.Item(list[sel]);
            if (it == null) return;
            if (shopSell)
            {
                inv.Remove(it.id, 1);
                inv.AddMoney(Mathf.Max(1, it.price / 2));
                AudioManager.I.Sfx("coin");
            }
            else if (inv.money >= it.price)
            {
                inv.money -= it.price;
                inv.Add(it.id, 1, false);
                Game.Notify("Acheté : " + it.name);
                AudioManager.I.Sfx("coin", 1f, 0.8f);
            }
            else { Game.Notify("Pas assez de dirhams."); AudioManager.I.Sfx("hurt", 0.4f); }
        }

        List<string> Sellable()
        {
            var r = new List<string>();
            foreach (var id in Inventory.I.order)
            {
                var d = DB.Item(id);
                if (d != null && (d.cat == "resource" || d.cat == "consumable") && d.price > 0) r.Add(id);
            }
            return r;
        }

        List<string> Recipes()
        {
            var r = new List<string>();
            foreach (var kv in DB.Items) if (!string.IsNullOrEmpty(kv.Value.recipe)) r.Add(kv.Key);
            return r;
        }

        void ForgeInput()
        {
            if (GameInput.Cancel || GameInput.Menu) { CloseMenu(); return; }
            var list = Recipes();
            if (list.Count == 0) return;
            if (GameInput.NavUp) { sel = (sel + list.Count - 1) % list.Count; AudioManager.I.Sfx("ui_select"); }
            if (GameInput.NavDown) { sel = (sel + 1) % list.Count; AudioManager.I.Sfx("ui_select"); }
            if (GameInput.Confirm)
            {
                var d = DB.Item(list[sel]);
                if (Inventory.I.Count(d.id) > 0) Game.Notify("Tu possèdes déjà cet objet.");
                else if (!Inventory.I.Forge(d)) { Game.Notify("Il manque des matériaux ou des dirhams."); AudioManager.I.Sfx("hurt", 0.4f); }
            }
        }

        // ------------------------------------------------------------------ dessin principal

        public void Draw()
        {
            var st = Game.I.State;
            bool inGame = st != GameState.Title && st != GameState.Boot && WorldManager.I.room != null && PlayerController.I != null && PlayerController.I.gameObject.activeSelf;
            if (inGame)
            {
                DrawDarkness();
                DrawWeather();
                DrawPopups();
                if (st != GameState.Cutscene && st != GameState.Ending) DrawHUD();
                DrawPrompt();
            }
            if (bannerT > 0 && inGame) DrawBanner();
            if (screen == Screen2.Title) DrawTitle();
            CutsceneManager.I.Draw();
            DialogueSystem.I.Draw();
            TifinaghPuzzle.I.Draw();
            GasbaSystem.I.Draw();
            if (screen == Screen2.Pause) DrawPause();
            if (screen == Screen2.Shop) DrawShop();
            if (screen == Screen2.Forge) DrawForge();
            if (screen == Screen2.GameOver) DrawGameOver();
            if (quitConfirm) DrawQuitConfirm();
            UIFx.DrawParticles();
            DrawNotes();
            if (!Application.isFocused && st != GameState.Boot) DrawFocusHint();
            if (fade > 0.001f) Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, fade));
        }

        // ------------------------------------------------------------------ HUD

        void DrawHUD()
        {
            var p = PlayerController.I;
            var inv = Inventory.I;
            var hearts = Res.GetSheet("ui_hearts");
            int maxH = p.health.max / 2;
            if (p.health.hp < lastHp) heartHitT = UIFx.T;   // coup reçu : les cœurs pulsent
            lastHp = p.health.hp;
            float hit = Mathf.Clamp01(1f - (UIFx.T - heartHitT) / 0.5f);
            bool lowLife = p.health.hp <= Mathf.Max(1, Mathf.FloorToInt(p.health.max * 0.3f));
            float beat = UIFx.HeartBeat(lowLife ? 1.6f : 0.8f);          // « lub-dub », plus rapide quand la vie est basse
            int curHeart = Mathf.Clamp((p.health.hp - 1) / 2, 0, maxH - 1);   // le cœur entamé (le dernier plein)
            for (int i = 0; i < maxH; i++)
            {
                int v = Mathf.Clamp(p.health.hp - i * 2, 0, 2);
                int hx = 8 + (i % 7) * 15, hy = 8 + (i / 7) * 15;
                if (v > 0 && i == curHeart)
                {
                    hy -= Mathf.RoundToInt(beat * 1.5f);
                    UIFx.Glow(hx + 6.5f, hy + 6.5f, 9 + 5 * beat, Pal.A(Pal.Garance, 0.35f + 0.4f * beat));
                }
                if (v > 0 && lowLife)   // liseré rouge
                    for (int d = 0; d < 4; d++)
                        Gfx.Cell(hearts, v, 0, hx + (d == 0 ? -1 : d == 1 ? 1 : 0), hy + (d == 2 ? -1 : d == 3 ? 1 : 0), Pal.A(Pal.Garance, 0.55f + 0.45f * beat));
                if (hit > 0) { hx += Mathf.RoundToInt(Mathf.Sin(UIFx.T * 60f + i) * 1.5f * hit); UIFx.Glow(hx + 6.5f, hy + 6.5f, 10 + 6 * hit, Pal.A(Pal.Garance, 0.8f * hit)); }
                if (v > 0)   // lueur rouge des cœurs-losanges, plus vive et rapide quand la vie est basse
                {
                    bool low = p.health.hp <= 2;
                    UIFx.Glow(hx + 6.5f, hy + 6.5f, low ? 11 : 9, Pal.A(Pal.Garance, (low ? 0.75f : 0.4f) * UIFx.Pulse(low ? 9f : 2.5f, 0.45f)));
                }
                Gfx.Cell(hearts, v, 0, hx, hy, Color.white);
            }
            int rowsH = (maxH + 6) / 7;
            int y2 = 10 + rowsH * 15;
            // sablier de mana + soleil d'endurance
            DrawManaVial(8, y2, inv.mana / Mathf.Max(0.01f, inv.MaxMana));
            UIFx.SunRays(34, y2 + 8, 15, Pal.A(Pal.Or, 0.25f + 0.35f * p.stamina / Mathf.Max(1f, p.maxStamina)));
            var sun = Res.GetSheet("ui_stamina");
            int sl = Mathf.Clamp(Mathf.RoundToInt(p.stamina / p.maxStamina * 8), 0, 8);
            Gfx.Cell(sun, sl, 0, 26, y2, p.stamina < p.dashCost ? Pal.A(Color.white, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 10)) : Color.white);
            // dirhams
            Gfx.Tex(Res.Tex("ui_coin"), 54, y2 + 6, 12, 12, Color.white);
            Gfx.Text(inv.money.ToString(), 70, y2 + 5, Pal.Blanc, "font_main", true);
            if (inv.baraka > 0) Gfx.Text("Baraka " + inv.baraka, 110, y2 + 5, Pal.Or, "font_small", true);
            // sort courant
            if (inv.currentSpell != "")
                Gfx.Text("R : " + Inventory.SpellName(inv.currentSpell), 8, y2 + 28, Pal.Ecume, "font_small", true);
            // statuts
            int sx = 8;
            foreach (var s in p.health.statuses.Keys)
            {
                string n = s == Status.Poison ? "Poison" : s == Status.Burn ? "Brûlure" : s == Status.Freeze ? "Gel" : "Lenteur";
                Gfx.Text(n, sx, y2 + 42, s == Status.Burn ? Pal.Or : s == Status.Poison ? Pal.Turquoise : Pal.Ciel, "font_small", true);
                sx += Gfx.Width(n, "font_small") + 6;
            }
            // mini-carte circulaire
            UIFx.Glow(Gfx.W - 74, 46, 50, Pal.A(Pal.Turquoise, 0.18f * UIFx.Pulse(1.5f, 0.6f)));
            DrawMinimap(Gfx.W - 114, 6, 80);   // décalée : le coin droit reçoit le bouton ✕ de sortie
            if (Game.I.State == GameState.Playing) DrawHudButtons();
            // indicateur de quête
            string qt = QuestManager.I.TrackedTitle;
            if (qt != "")
            {
                Gfx.Tex(Res.Tex("ui_quest"), Gfx.W - 20, 90, 16, 16, Color.white);
                Gfx.TextRight(qt, Gfx.W - 24, 91, Pal.Blanc, "font_small", true);
            }
            // emplacements rapides
            var slot = Res.Tex("ui_slot"); var slotSel = Res.Tex("ui_slot_sel");
            int qx = Gfx.W / 2 - 6 * 27 / 2, qy = Gfx.H - 30;
            if (DialogueSystem.I.Active) qy = -100;
            for (int i = 0; i < 6; i++)
            {
                int x = qx + i * 27;
                if (i == inv.selectedSlot && qy > 0)
                {
                    UIFx.SlotGlow(x, qy, 24, 24);
                    if (screen == Screen2.None) UIFx.Sparkle(new Rect(x + 2, qy + 2, 20, 20), Pal.Or, 2.5f);
                }
                Gfx.Tex(i == inv.selectedSlot ? slotSel : slot, x, qy, 24, 24, Color.white);
                string id = inv.quick[i];
                if (!string.IsNullOrEmpty(id) && inv.Count(id) > 0)
                {
                    var s = Res.Icon(id);
                    if (s != null)
                    {
                        float sc = 20f / Mathf.Max(s.textureRect.width, s.textureRect.height);
                        var t = s.texture; var r = s.textureRect;
                        GUI.color = Color.white;
                        GUI.DrawTextureWithTexCoords(new Rect(x + 2, qy + 2, 20, 20), t, new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
                    }
                    var d = DB.Item(id);
                    if (d != null && d.cat == "consumable") Gfx.TextRight(inv.Count(id).ToString(), x + 24, qy + 13, Pal.Blanc, "font_small", true);
                }
                Gfx.Text((i + 1).ToString(), x + 2, qy - 9, Pal.A(Pal.Sable, 0.8f), "font_small", true);
            }
            // barre du boss
            var b = WorldManager.I.boss;
            if (b != null && b.started && !b.dying)
            {
                int bw = 300, bx = Gfx.W / 2 - bw / 2, by = Gfx.H - 52;
                if (b.TifName != "")   // nom bilingue : tifinagh au-dessus, latin dessous
                    Gfx.TextCenter(b.TifName, Gfx.W / 2, by - 28, UIFx.Accent(WorldManager.I.room.region, Pal.Or), "font_tifinagh", true);
                Gfx.TextCenter(b.displayName, Gfx.W / 2, by - 14, Pal.Or, "font_main", true);
                Gfx.Rect(bx - 2, by - 2, bw + 4, 10, Pal.Nuit);
                Gfx.Rect(bx, by, bw * b.health.hp / Mathf.Max(1, b.health.max), 6, Pal.Garance);
                Gfx.Rect(bx, by, bw * b.health.hp / Mathf.Max(1, b.health.max), 2, Pal.Or);
            }
        }

        float lastMana = -1f, manaShown = -1f;

        /// <summary>Fiole de mana liquide : surface qui ondule, gouttes quand on dépense, bulles quand elle se recharge.</summary>
        void DrawManaVial(int x, int y, float frac)
        {
            frac = Mathf.Clamp01(frac);
            if (manaShown < 0) manaShown = frac;
            bool spending = lastMana >= 0 && frac < lastMana - 0.002f;
            bool filling = lastMana >= 0 && frac > lastMana + 0.0005f;
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                manaShown = Mathf.MoveTowards(manaShown, frac, Time.unscaledDeltaTime * 1.5f);
                lastMana = frac;
            }
            float t = UIFx.T;
            int bx = x + 2, bw = 12, by = y + 6, bh = 17;              // corps de la fiole
            UIFx.Glow(x + 8, y + 15, 12, Pal.A(Pal.Turquoise, 0.2f + 0.3f * frac));
            Gfx.Rect(x + 5, y, 6, 1, Pal.Ocre);                         // bouchon de liège
            Gfx.Rect(x + 5, y + 1, 6, 2, Pal.TerreCuite);
            Gfx.Rect(x + 5, y + 3, 6, 3, Pal.Nuit);                     // col
            Gfx.Rect(x + 6, y + 3, 4, 3, Pal.A(Pal.Indigo, 0.7f));
            Gfx.Rect(bx - 1, by - 1, bw + 2, bh + 2, Pal.Nuit);         // contour
            Gfx.Rect(bx, by, bw, bh, Pal.A(Pal.Indigo, 0.75f));         // verre vide
            int level = Mathf.RoundToInt(manaShown * bh);
            if (level > 0)
            {
                for (int cx = 0; cx < bw; cx++)
                {
                    int wave = (level < bh) ? Mathf.RoundToInt(Mathf.Sin(t * 4.5f + cx * 0.9f) * (filling || spending ? 1.2f : 0.6f)) : 0;
                    int top = Mathf.Clamp(by + bh - level + wave, by, by + bh - 1);
                    Gfx.Rect(bx + cx, top, 1, by + bh - top, Pal.Turquoise);
                    Gfx.Rect(bx + cx, top, 1, 1, Pal.Ecume);                // surface claire
                }
                // bulles qui montent pendant la recharge
                if (filling)
                    for (int k = 0; k < 3; k++)
                    {
                        float bubY = by + bh - 1 - Mathf.Repeat(t * 9f + k * 4.1f, Mathf.Max(1, level - 1));
                        Gfx.Rect(bx + 2 + (k * 4) % (bw - 3), Mathf.Round(bubY), 1, 1, Pal.Blanc);
                    }
            }
            if (spending && Settings.UIMotion && (Event.current == null || Event.current.type == EventType.Repaint))
                for (int k = 0; k < 3; k++)   // gouttes qui s'échappent
                    UIFx.Drop(new Vector2(bx + UnityEngine.Random.Range(1, bw - 1), by + bh - level), new Vector2(UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(-28f, -14f)), Pal.Ecume, UnityEngine.Random.Range(0.4f, 0.7f), 90f);
            Gfx.Rect(bx + 1, by + 1, 1, bh - 3, Pal.A(Pal.Blanc, 0.45f));   // reflet du verre
        }

        // ------------------------------------------------------------------ boutons d'accès rapide

        static readonly string[] HudLabels = { "Sac", "Équipement", "Capacités", "Quêtes", "Carte", "Paramètres", "Quitter" };
        const int HudBtnX = Gfx.W - 26, HudBtnY = 112, HudBtnS = 20, HudBtnGap = 23;

        static Rect HudButtonRect(int i)
        {
            // le bouton quitter (6) occupe seul le coin supérieur droit, à droite de la mini-carte
            if (i == 6) return new Rect(Gfx.W - 28, 6, HudBtnS, HudBtnS);
            return new Rect(HudBtnX, HudBtnY + i * HudBtnGap, HudBtnS, HudBtnS);
        }

        /// <summary>Bouton du HUD sous la souris (= onglet du menu à ouvrir), ou -1. La mini-carte ouvre la carte.</summary>
        static int HudButtonAt(Vector2 m)
        {
            for (int i = 0; i < 7; i++) if (HudButtonRect(i).Contains(m)) return i;
            if (new Rect(Gfx.W - 114, 6, 80, 80).Contains(m)) return 4;
            return -1;
        }

        void DrawHudButtons()
        {
            int hov = HudButtonAt(GameInput.MouseUI);
            for (int i = 0; i < 7; i++)
            {
                var r = HudButtonRect(i);
                bool h = hov == i;
                Gfx.Rect(r.x, r.y, r.width, r.height, Pal.A(Pal.Nuit, h ? 0.9f : 0.65f));
                Gfx.Frame(r.x, r.y, r.width, r.height, h ? Pal.Or : Pal.A(Pal.Sable, 0.7f));
                HudIcon(i, (int)r.x + 4, (int)r.y + 4);
            }
            if (hov >= 0)
            {
                // la carte a sa propre touche ; les onglets s'ouvrent depuis le menu pause (Tab) ; le ✕ répond à Échap
                string key = hov == 4 ? GameInput.KeyLabel(GameInput.GetBind((int)Act.Map, 0))
                           : hov == 6 ? "Échap"
                           : GameInput.KeyLabel(GameInput.GetBind((int)Act.Menu, 0));
                string tip = HudLabels[hov] + "  (" + key + ")";
                int tw = Gfx.Width(tip, "font_small") + 10;
                var hr = HudButtonRect(hov);
                bool onBtn = hr.Contains(GameInput.MouseUI);
                int ty = onBtn ? (int)hr.y + 4 : 40;
                int tx = onBtn ? (int)hr.x - tw - 4 : Gfx.W - 118 - tw;
                Gfx.Rect(tx, ty - 2, tw, 14, Pal.A(Pal.Nuit, 0.9f));
                Gfx.Text(tip, tx + 5, ty, Pal.Blanc, "font_small", false);
            }
        }

        /// <summary>Petites icônes 12x12 dessinées en pixels.</summary>
        static void HudIcon(int i, int x, int y)
        {
            switch (i)
            {
                case 0: // sac
                    Gfx.Rect(x + 3, y + 1, 6, 2, Pal.TerreCuite);
                    Gfx.Rect(x + 1, y + 3, 10, 8, Pal.Ocre);
                    Gfx.Rect(x + 1, y + 4, 10, 1, Pal.Or);
                    Gfx.Rect(x + 5, y + 6, 2, 2, Pal.TerreCuite);
                    break;
                case 1: // épée
                    for (int k = 0; k < 7; k++) Gfx.Rect(x + 4 + k, y + 6 - k, 2, 2, Pal.Blanc);
                    Gfx.Rect(x + 1, y + 7, 6, 2, Pal.Or);
                    Gfx.Rect(x + 1, y + 9, 2, 3, Pal.TerreCuite);
                    break;
                case 2: // étoile (capacités)
                    Gfx.TextCenter("★", x + 6, y - 1, Pal.Or, "font_main", false);
                    break;
                case 3: // parchemin (quêtes)
                    Gfx.Rect(x + 2, y + 2, 8, 9, Pal.Sable);
                    Gfx.Rect(x + 1, y + 1, 10, 2, Pal.Ocre); Gfx.Rect(x + 1, y + 10, 10, 2, Pal.Ocre);
                    Gfx.Rect(x + 3, y + 5, 6, 1, Pal.TerreCuite); Gfx.Rect(x + 3, y + 7, 4, 1, Pal.TerreCuite);
                    break;
                case 4: // carte pliée
                    Gfx.Rect(x, y + 2, 4, 9, Pal.Sable); Gfx.Rect(x + 4, y + 1, 4, 9, Pal.Ocre); Gfx.Rect(x + 8, y + 2, 4, 9, Pal.Sable);
                    Gfx.Rect(x + 2, y + 6, 1, 1, Pal.TerreCuite); Gfx.Rect(x + 4, y + 5, 1, 1, Pal.TerreCuite); Gfx.Rect(x + 6, y + 6, 1, 1, Pal.TerreCuite);
                    Gfx.Rect(x + 8, y + 4, 3, 1, Pal.Garance); Gfx.Rect(x + 9, y + 3, 1, 3, Pal.Garance);
                    break;
                case 5: // engrenage
                    Gfx.Rect(x + 3, y + 3, 6, 6, Pal.Blanc);
                    Gfx.Rect(x + 5, y + 1, 2, 2, Pal.Blanc); Gfx.Rect(x + 5, y + 9, 2, 2, Pal.Blanc);
                    Gfx.Rect(x + 1, y + 5, 2, 2, Pal.Blanc); Gfx.Rect(x + 9, y + 5, 2, 2, Pal.Blanc);
                    Gfx.Rect(x + 2, y + 2, 2, 2, Pal.Blanc); Gfx.Rect(x + 8, y + 2, 2, 2, Pal.Blanc);
                    Gfx.Rect(x + 2, y + 8, 2, 2, Pal.Blanc); Gfx.Rect(x + 8, y + 8, 2, 2, Pal.Blanc);
                    Gfx.Rect(x + 5, y + 5, 2, 2, Pal.Nuit);
                    break;
                case 6: // croix « quitter »
                    for (int k = 0; k < 8; k++)
                    {
                        Gfx.Rect(x + 1 + k, y + 1 + k, 2, 2, Pal.Garance);
                        Gfx.Rect(x + 8 - k, y + 1 + k, 2, 2, Pal.Garance);
                    }
                    break;
            }
        }

        void DrawMinimap(int x, int y, int size)
        {
            var wm = WorldManager.I;
            var room = wm.room;
            int cx = x + size / 2, cy = y + size / 2;
            Gfx.Rect(x + 8, y + 8, size - 16, size - 16, Pal.A(Pal.Nuit, 0.75f));
            if (room != null)
            {
                const int cw = 10, ch = 7;
                foreach (var kv in DB.Rooms)
                {
                    var r = kv.Value;
                    if (r.region != room.region || !wm.visited.Contains(r.id)) continue;
                    int dx = r.rx - room.rx, dy = r.ry - room.ry;
                    if (Mathf.Abs(dx) > 2 || Mathf.Abs(dy) > 3) continue;
                    int rx = cx + dx * (cw + 2) - cw / 2, ry = cy + dy * (ch + 2) - ch / 2;
                    Gfx.Rect(rx, ry, cw, ch, r.id == room.id ? Pal.Or : (r.safe ? Pal.Turquoise : Pal.Ocre));
                }
                if (Mathf.FloorToInt(Time.unscaledTime * 3) % 2 == 0) Gfx.Rect(cx - 1, cy - 1, 3, 3, Pal.Blanc);
            }
            Gfx.Tex(Res.Tex("ui_minimap"), x, y, size, size, Color.white);
        }

        void DrawPrompt()
        {
            var p = PlayerController.I;
            if (Game.I.State != GameState.Playing || p.Focus == null) return;
            var ui = CameraController.I.WorldToUI(p.Focus.transform.position + Vector3.up * 0.9f);
            string txt = (GameInput.UsingGamepad ? "A" : "E") + " : " + p.Focus.Prompt;
            int w = Gfx.Width(txt, "font_small") + 10;
            Gfx.Rect(ui.x - w / 2, ui.y - 14, w, 13, Pal.A(Pal.Nuit, 0.8f));
            Gfx.TextCenter(txt, ui.x, ui.y - 13, Pal.Blanc, "font_small", false);
        }

        void DrawPopups()
        {
            foreach (var pp in CombatSystem.I.popups)
            {
                var ui = CameraController.I.WorldToUI(pp.pos);
                Gfx.TextCenter(pp.text, ui.x, ui.y, Pal.A(pp.color, 1 - pp.t / 0.8f * 0.6f), "font_main", true);
            }
        }

        void DrawBanner()
        {
            float a = Mathf.Clamp01(bannerT) * Mathf.Clamp01((3f - bannerT) * 3);
            int w = Gfx.Width(banner, "font_big") + 60;
            Gfx.Nine("ui_banner", Gfx.W / 2 - w / 2, 54, w, 30, Pal.A(Color.white, a));
            Gfx.TextCenter(banner, Gfx.W / 2, 57, Pal.A(Pal.Blanc, a), "font_big", true);
            var room = WorldManager.I != null ? WorldManager.I.room : null;
            string tif;
            if (room != null && DB.RegionTif.TryGetValue(room.region, out tif))
            {
                // le nom en tifinagh, encadré de deux petits losanges
                Color acc = UIFx.Accent(room.region, Pal.Or);
                int tw = Gfx.Width(tif, "font_tifinagh");
                Gfx.Rect(Gfx.W / 2 - tw / 2 - 10, 87, tw + 20, 14, Pal.A(Pal.Nuit, 0.55f * a));
                Gfx.TextCenter(tif, Gfx.W / 2, 88, Pal.A(acc, a), "font_tifinagh", true);
                UIFx.Diamond(Gfx.W / 2 - tw / 2 - 6, 94, 2, Pal.A(acc, a), Pal.A(Pal.Nuit, a), false);
                UIFx.Diamond(Gfx.W / 2 + tw / 2 + 6, 94, 2, Pal.A(acc, a), Pal.A(Pal.Nuit, a), false);
            }
        }

        void DrawNotes()
        {
            int y = 120;
            if (Game.I.State == GameState.Title) y = 300;
            foreach (var n in notes)
            {
                float a = Mathf.Clamp01((3.2f - n.t) * 2) * Mathf.Clamp01(n.t * 6);
                int w = Mathf.Min(560, Gfx.Width(n.text) + 20);
                Gfx.Rect(Gfx.W / 2 - w / 2, y, w, 16, Pal.A(Pal.Nuit, 0.7f * a));
                Gfx.TextCenter(n.text, Gfx.W / 2, y + 1, Pal.A(Pal.Blanc, a), "font_main", false);
                y += 18;
            }
        }

        // ------------------------------------------------------------------ obscurité et météo

        void DrawDarkness()
        {
            if (HD2D.Active) return;   // URP : les lumières 2D font l'obscurité
            var room = WorldManager.I.room;
            if (room == null) return;
            float strength = EchoWorld.DarknessStrength;   // 1 dans les salles obscures ; nuit et lumière bue dans l'Ahaggar
            if (strength < 0.05f) return;
            if (darkTex == null)
            {
                darkTex = new Texture2D(DW, DH, TextureFormat.RGBA32, false);
                darkTex.filterMode = FilterMode.Point;
                darkPx = new Color32[DW * DH];
            }
            var cam = Game.I.worldCam.transform.position;
            float wW = Gfx.WorldW / Res.PPU, wH = Gfx.WorldH / Res.PPU;
            var lights = new List<Vector3>();
            var p = PlayerController.I;
            lights.Add(new Vector3(p.transform.position.x, p.transform.position.y + 0.5f, p.lampRadius));
            foreach (var l in WorldManager.I.lights) if (l != null) lights.Add(new Vector3(l.position.x, l.position.y + 0.8f, 2.6f));
            foreach (var pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) lights.Add(new Vector3(pr.transform.position.x, pr.transform.position.y, 1.4f));
            // ombres doubles d'Ahilal : un halo violet les détache du noir (la vraie silhouette aussi, pour que le choix reste lisible)
            if (ShadowDouble.All.Count > 0)
            {
                foreach (var sd in ShadowDouble.All) lights.Add(new Vector3(sd.transform.position.x, sd.transform.position.y + 1.4f, 1.6f));
                var boss = FindFirstObjectByType<AhilalBoss>();
                if (boss != null) lights.Add(new Vector3(boss.transform.position.x, boss.transform.position.y + 1.4f, 1.6f));
            }
            float flick = 1f + Mathf.Sin(Time.time * 9) * 0.03f;
            byte nr = Pal.C[0].r, ng = Pal.C[0].g, nb = Pal.C[0].b;
            for (int y = 0; y < DH; y++)
            {
                float wy = cam.y + wH / 2 - (y + 0.5f) / DH * wH;
                for (int x = 0; x < DW; x++)
                {
                    float wx = cam.x - wW / 2 + (x + 0.5f) / DW * wW;
                    float best = 9;
                    foreach (var l in lights)
                    {
                        float d = Mathf.Sqrt((wx - l.x) * (wx - l.x) + (wy - l.y) * (wy - l.y)) / (l.z * flick);
                        if (d < best) best = d;
                    }
                    byte a;
                    if (best < 0.7f) a = 0;
                    else if (best < 1f) a = (byte)(((x + y) & 1) == 0 ? 150 : 90);
                    else if (best < 1.3f) a = (byte)(((x + y) & 1) == 0 ? 245 : 180);
                    else a = 245;
                    darkPx[y * DW + x] = new Color32(nr, ng, nb, (byte)(a * strength));
                }
            }
            // la texture est remplie de haut en bas : inversion verticale
            var flipped = new Color32[DW * DH];
            for (int y = 0; y < DH; y++) Array.Copy(darkPx, y * DW, flipped, (DH - 1 - y) * DW, DW);
            darkTex.SetPixels32(flipped);
            darkTex.Apply(false);
            GUI.DrawTexture(new Rect(0, 0, Gfx.W, Gfx.H), darkTex);
        }

        void DrawWeather()
        {
            if (EchoWorld.SandstormT > 0)
            {
                // tempête de sable d'Ahilal : voile ocre et rafales de grains
                float k = Mathf.Clamp01(EchoWorld.SandstormT * 2f) * Mathf.Clamp01((4.5f - EchoWorld.SandstormT) * 3f);
                float tt = Time.time;
                Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.TerreCuite, 0.42f * k));
                for (int i = 0; i < 120; i++)
                {
                    float x = (i * 97 + tt * (260 + i % 7 * 40)) % (Gfx.W + 40) - 20;
                    float y = (i * 53 + Mathf.Sin(tt * 3 + i) * 10) % Gfx.H;
                    Gfx.Rect(x, y, 3 + i % 4, 1, Pal.A(i % 3 == 0 ? Pal.Sable : Pal.Ocre, 0.85f * k));
                }
            }
            if (HD2D.Active) return;   // URP : sable et neige en particules
            var room = WorldManager.I.room;
            if (room == null) return;
            float t = Time.time;
            if (room.sand)
            {
                Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Ocre, Inventory.I.SandProtected ? 0.12f : 0.25f));
                for (int i = 0; i < 70; i++)
                {
                    float x = (i * 97 + t * (180 + i % 5 * 30)) % (Gfx.W + 40) - 20;
                    float y = (i * 53 + Mathf.Sin(t * 2 + i) * 8) % Gfx.H;
                    Gfx.Rect(x, y, 3 + i % 3, 1, Pal.A(Pal.Sable, 0.8f));
                }
            }
            else if (room.cold)
            {
                for (int i = 0; i < 60; i++)
                {
                    float x = (i * 113 + Mathf.Sin(t + i) * 12) % Gfx.W;
                    float y = (i * 71 + t * (14 + i % 4 * 4)) % Gfx.H;
                    Gfx.Rect(x, y, 1, 1, Pal.Blanc);
                }
            }
            else if (room.biome == "desert" || room.biome == "village")
            {
                // poussière en suspension (style guide)
                for (int i = 0; i < 9; i++)
                {
                    float x = (i * 151 + t * (5 + i % 3 * 2)) % Gfx.W;
                    float y = (i * 89 + Mathf.Sin(t * 0.7f + i) * 6) % Gfx.H;
                    Gfx.Rect(x, y, 1 + i % 2, 1 + i % 2, Pal.A(i % 2 == 0 ? Pal.Sable : Pal.Blanc, 0.7f));
                }
            }
        }

        // ------------------------------------------------------------------ écran titre

        void DrawTitle()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.45f));
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 1.5f) * 2);
            Gfx.Tex(Res.Tex("ui_logo"), Gfx.W / 2 - 160, 36 + bob, 320, 80, Color.white);
            Gfx.TextCenter("Échos du Tamazgha", Gfx.W / 2, 120, Pal.Sable, "font_big", true);
            Gfx.TextCenter("ⵜⵉⵣⵉⵔⵉ", Gfx.W / 2, 148, Pal.A(Pal.Ecume, 0.9f), "font_tifinagh", false);
            if (titleSub == 1)
            {
                Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.55f));
                Gfx.Nine("ui_menu", 24, 20, Gfx.W - 48, Gfx.H - 40, Color.white);
                SettingsMenu.Draw(38, 32, Gfx.W - 76, Gfx.H - 62);
                return;
            }
            string[] items = { DB.T("title_new", "Nouvelle partie"), DB.T("title_continue", "Continuer"), "Paramètres", DB.T("title_quit", "Quitter") };
            int y = 186;
            for (int i = 0; i < items.Length; i++)
            {
                bool dis = i == 1 && !SaveManager.HasSave();
                bool s = i == titleIdx;
                if (s) UIFx.Glow(Gfx.W / 2, y + 11, 70, Pal.A(Pal.Or, 0.22f * UIFx.Pulse(3f, 0.5f)));
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", Gfx.W / 2 - 80, y, 160, 22, Color.white);
                Gfx.TextCenter(items[i], Gfx.W / 2, y + 4, dis ? Pal.Pierre : (s ? Pal.Garance : Pal.Nuit), "font_main", false);
                if (s) UIFx.Khomsa(Gfx.W / 2 - 100, y + 3);
                y += 28;
            }
            // bandeau sombre sous les deux lignes : le texte reste lisible sur le sable comme sur la pierre
            Gfx.Rect(0, Gfx.H - 38, Gfx.W, 34, Pal.A(Pal.Nuit, 0.55f));
            Gfx.TextCenter("Flèches, ZQSD ou WASD : se déplacer · Entrée, E ou Espace : valider", Gfx.W / 2, Gfx.H - 34, Pal.Sable, "font_small", true);
            Gfx.TextCenter("Un mini-jeu inspiré de la culture amazighe", Gfx.W / 2, Gfx.H - 20, Pal.A(Pal.Blanc, 0.85f), "font_small", true);
        }

        // ------------------------------------------------------------------ menu de pause

        const int PauseX = 24, PauseY = 20;

        /// <summary>Rectangle d'un onglet du menu de pause (partagé par le dessin et le clic).</summary>
        static Rect TabRect(int i)
        {
            int tx = PauseX + 14;
            for (int j = 0; j < i; j++) tx += Gfx.Width(Tabs[j]) + 30 + 3;
            return new Rect(tx, PauseY, Gfx.Width(Tabs[i]) + 30, 20);
        }

        void DrawPause()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.55f));
            UIFx.Carpet(0, 0, Gfx.W, Gfx.H, 0.16f);   // tapis berbère qui défile doucement
            int x = 24, y = 20, w = Gfx.W - 48, h = Gfx.H - 40;
            Gfx.Rect(x + 4, y + 23, w, h - 18, Pal.A(Pal.Nuit, 0.4f));
            Gfx.Nine("ui_menu", x, y + 18, w, h - 18, Color.white);
            UIFx.BiomeFrame(x, y + 18, w, h - 18);
            UIFx.Corners(x, y + 18, w, h - 18, 4);
            // onglets à losange : celui ouvert s'illumine
            for (int i = 0; i < Tabs.Length; i++)
            {
                var tr = TabRect(i);
                int tx = (int)tr.x, tw = (int)tr.width;
                bool s = i == tab;
                if (s) UIFx.Glow(tx + tw / 2f, y + 10, tw * 0.7f, Pal.A(Pal.Or, 0.3f * UIFx.Pulse(3f, 0.5f)));
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", tx, y + (s ? 0 : 3), tw, 20, Color.white);
                UIFx.Diamond(tx + 10, y + (s ? 10 : 13), 7, s ? Pal.Garance : Pal.TerreCuite, s ? Pal.Or : Pal.Nuit, s);
                Gfx.Text(Tabs[i], tx + 18, y + (s ? 3 : 6), s ? Pal.Garance : Pal.Nuit, "font_main", false);
            }
            Gfx.TextRight("C ou clic : changer d'onglet · Échap ou Tab : fermer", x + w - 4, y + h + 3, Pal.Sable, "font_small", true);
            int cx = x + 14, cy = y + 34;
            switch (tab)
            {
                case 0: DrawBag(cx, cy, w - 28); break;
                case 1: DrawEquip(cx, cy, w - 28); break;
                case 2: DrawSkills(cx, cy, w - 28); break;
                case 3: DrawQuests(cx, cy, w - 28); break;
                case 4: DrawMap(cx, cy, w - 28, h - 60); break;
                case 5: SettingsMenu.Draw(cx, cy, w - 28, h - 44); break;
            }
        }

        void DrawBag(int x, int y, int w)
        {
            var inv = Inventory.I;
            var list = inv.order;
            int cols = 7, gw = cols * 40 + 12;
            Section(x, y, gw, 250, "Objets");
            int dx = x + gw + 10, dw = w - gw - 10;
            Section(dx, y, dw, 250, "Détails");
            if (list.Count == 0)
            {
                Para("Le sac est vide. Les coffres, les ennemis et le marchand te donneront des objets.", x + 8, y + 24, gw - 16, Pal.Nuit);
                Para("Choisis un objet pour voir sa description et ce qu'il permet de faire.", dx + 8, y + 24, dw - 16, Pal.TerreCuite);
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                int ix = x + 7 + (i % cols) * 40, iy = y + 22 + (i / cols) * 40;
                if (iy > y + 214) break;
                bool isSel = i == sel;
                if (isSel) UIFx.SlotGlow(ix, iy, 36, 36);
                Gfx.Tex(Res.Tex(isSel ? "ui_slot_sel" : "ui_slot"), ix, iy, 36, 36, Color.white);
                Gfx.Icon(list[i], ix + 2, iy + 2 + (isSel ? UIFx.Float() - 1 : 0), Color.white, 32);   // l'objet choisi flotte
                if (isSel) UIFx.Sparkle(new Rect(ix + 4, iy + 4, 28, 28), Pal.Or, 3f);
                int n = inv.Count(list[i]);
                if (n > 1) Gfx.TextRight(n.ToString(), ix + 35, iy + 23, Pal.Blanc, "font_small", true);
                if (inv.IsEquipped(list[i])) Gfx.Text("E", ix + 2, iy + 1, Pal.Or, "font_small", true);
            }
            sel = Mathf.Clamp(sel, 0, list.Count - 1);
            var d = DB.Item(list[sel]);
            if (d != null)
            {
                Gfx.Rect(dx + 8, y + 22, 36, 36, Pal.A(Pal.Nuit, 0.18f));
                Gfx.Icon(d.id, dx + 10, y + 24, Color.white, 32);
                Para(d.name, dx + 52, y + 24, dw - 60, Pal.Garance);
                Gfx.Text(Cat(d.cat) + " · " + d.rarity, dx + 52, y + 44, Pal.TerreCuite, "font_small", false);
                if (descId != d.id) { descId = d.id; descT = UIFx.T; }
                int nChars = Mathf.Clamp(Mathf.FloorToInt((UIFx.T - descT) * 70f), 0, d.desc.Length);
                int ly = Para(d.desc.Substring(0, nChars), dx + 8, y + 66, dw - 16, Pal.Nuit, "font_main", y + 200) + 4;
                if (d.cat == "weapon") Para("Dégâts " + d.dmg + " · Portée " + d.reach.ToString("0.0") + " · Critique " + Mathf.RoundToInt(d.crit * 100) + " %" + (d.elem != "" ? " · " + ElemUtil.Name(ElemUtil.Parse(d.elem)) : ""), dx + 8, ly, dw - 16, Pal.Indigo, "font_small");
                if (d.cat == "shield" || d.cat == "armor" || d.cat == "amulet") Para("Défense " + d.def + (d.resist != "" ? " · résiste : " + ElemUtil.Name(ElemUtil.Parse(d.resist)) : "") + (d.cold ? " · protège du froid" : "") + (d.sand ? " · protège du sable" : ""), dx + 8, ly, dw - 16, Pal.Indigo, "font_small");
                string hint = d.cat == "consumable" ? "E : utiliser · 1-6 : ranger en emplacement rapide" : d.cat == "tool" ? "E ou 1-6 : ranger en emplacement rapide" :
                              (d.cat == "weapon" || d.cat == "shield" || d.cat == "armor" || d.cat == "amulet") ? "E : équiper" : "";
                if (hint != "") { Gfx.Rect(dx + 3, y + 228, dw - 6, 18, Pal.A(Pal.Or, 0.3f)); Gfx.Text(hint, dx + 8, y + 232, Pal.Nuit, "font_small", false); }
            }
        }

        string descId; float descT;
        int lastHp = 999; float heartHitT = -10f;   // description qui s'écrit lettre par lettre

        static string Cat(string c)
        {
            switch (c)
            {
                case "weapon": return "Arme"; case "shield": return "Bouclier"; case "armor": return "Armure"; case "amulet": return "Amulette";
                case "consumable": return "Consommable"; case "tool": return "Outil"; case "relic": return "Relique"; case "resource": return "Ressource";
            }
            return "Objet de quête";
        }

        // ------------------------------------------------------------------ mise en page commune

        /// <summary>Encadré titré : bandeau brun + fond légèrement plus sombre que le parchemin.</summary>
        static void Section(int x, int y, int w, int h, string title)
        {
            Gfx.Rect(x, y, w, h, Pal.A(Pal.TerreCuite, 0.13f));
            Gfx.Rect(x, y, w, 16, Pal.A(Pal.TerreCuite, 0.9f));
            Gfx.Text(title, x + 6, y + 3, Pal.Blanc, "font_small", false);
            Gfx.Frame(x, y, w, h, Pal.A(Pal.TerreCuite, 0.7f));
        }

        /// <summary>Texte replié sur plusieurs lignes ; renvoie la position y suivante.</summary>
        static int Para(string t, int x, int y, int w, Color c, string font = "font_main", int maxY = 9999)
        {
            int lh = font == "font_small" ? 11 : 15;
            foreach (var l in Gfx.Wrap(t, w, font)) { if (y + lh > maxY) break; Gfx.Text(l, x, y, c, font, false); y += lh; }
            return y;
        }

        static void StatLine(string label, string value, int x, int y, int w, Color vc)
        {
            Gfx.Text(label, x, y, Pal.TerreCuite, "font_main", false);
            Gfx.TextRight(value, x + w, y, vc, "font_main", false);
        }

        void DrawEquip(int x, int y, int w)
        {
            var inv = Inventory.I;
            var p = PlayerController.I;
            string[] ids = { inv.weapon, inv.shield, inv.armor, inv.head, inv.amulet, "" };

            // objets portés
            int lw = 292;
            Section(x, y, lw, 222, "Équipement porté");
            for (int i = 0; i < 6; i++)
            {
                int iy = y + 22 + i * 33;
                bool s = i == sel;
                if (s) Gfx.Rect(x + 3, iy - 2, lw - 6, 31, Pal.A(Pal.Or, 0.35f));
                if (s) Gfx.Frame(x + 3, iy - 2, lw - 6, 31, Pal.Garance);
                Gfx.Text(EquipSlots[i], x + 10, iy + 7, s ? Pal.Garance : Pal.TerreCuite, "font_main", false);
                Gfx.Rect(x + 92, iy, 26, 26, Pal.A(Pal.Nuit, 0.18f));
                if (i == 5)
                {
                    Gfx.Text(Inventory.OutfitName(inv.outfit), x + 126, iy + 7, Pal.Nuit, "font_main", false);
                }
                else if (!string.IsNullOrEmpty(ids[i]))
                {
                    Gfx.Icon(ids[i], x + 93, iy + 1, Color.white, 24);
                    var d = DB.Item(ids[i]);
                    Gfx.Text(d != null ? d.name : ids[i], x + 126, iy + 7, Pal.Nuit, "font_main", false);
                }
                else Gfx.Text("aucun", x + 126, iy + 7, Pal.TerreCuite, "font_main", false);
            }
            Gfx.Text("Haut/bas : choisir · E ou Entrée : changer", x, y + 228, Pal.TerreCuite, "font_small", false);

            // portrait
            int px = x + lw + 10, pw = 118;
            Section(px, y, pw, 150, "Tiziri");
            var sheet = Res.GetSheet("hero_" + inv.outfit);
            int f = Mathf.FloorToInt(Time.unscaledTime * 4) % 4;
            if (sheet != null) Gfx.Cell(sheet, f, 0, px + pw / 2 - 32, y + 22, Color.white, false, 2);
            Gfx.TextCenter("Tenues : " + inv.outfits.Count + " / 4", px + pw / 2, y + 132, Pal.TerreCuite, "font_small", false);

            // reliques sous le portrait
            Section(px, y + 156, pw, 66, "Reliques");
            string[] relics = { "pierre_ifri", "miroir_tanit", "larme_anzar", "corne_gurzil" };
            for (int i = 0; i < 4; i++)
            {
                int rx = px + 8 + i * 27, ry = y + 178;
                Gfx.Rect(rx, ry, 24, 24, Pal.A(Pal.Nuit, 0.18f));
                if (Game.I.Check("has:" + relics[i])) Gfx.Icon(relics[i], rx, ry, Color.white, 24);
                else Gfx.TextCenter("?", rx + 12, ry + 5, Pal.TerreCuite, "font_main", false);
            }
            Gfx.TextCenter(inv.RelicCount() + " / 4", px + pw / 2, y + 206, Pal.Garance, "font_small", false);

            // statistiques + sorts
            int sx = px + pw + 10, sw = x + w - sx;
            Section(sx, y, sw, 104, "Statistiques");
            var wpn = inv.Weapon;
            int ly = y + 22;
            StatLine("PV", p.health.hp + " / " + p.health.max, sx + 6, ly, sw - 12, Pal.Garance); ly += 16;
            StatLine("Mana", Mathf.FloorToInt(inv.mana) + " / " + inv.MaxMana, sx + 6, ly, sw - 12, Pal.Indigo); ly += 16;
            StatLine("Attaque", (wpn != null ? wpn.damage + inv.SkillBonus("atk") : 0).ToString(), sx + 6, ly, sw - 12, Pal.Nuit); ly += 16;
            StatLine("Défense", inv.Defense.ToString(), sx + 6, ly, sw - 12, Pal.Nuit); ly += 16;
            StatLine("Dirhams", inv.money.ToString(), sx + 6, ly, sw - 12, Pal.Nuit);

            Section(sx, y + 110, sw, 112, "Sorts");
            ly = y + 132;
            if (inv.spells.Count == 0)
                Para("Aucun sort pour l'instant. Chaque relique en apporte un.", sx + 6, ly, sw - 12, Pal.Nuit, "font_small");
            else
            {
                foreach (var sp in inv.spells)
                {
                    bool cur = sp == inv.currentSpell;
                    if (cur) Gfx.Rect(sx + 3, ly - 2, sw - 6, 15, Pal.A(Pal.Or, 0.35f));
                    Gfx.Text(Inventory.SpellName(sp), sx + 8, ly, cur ? Pal.Garance : Pal.Nuit, "font_main", false);
                    ly += 16;
                }
                Para("R : lancer · T : changer", sx + 6, y + 206, sw - 12, Pal.TerreCuite, "font_small");
            }
        }

        void DrawSkills(int x, int y, int w)
        {
            var inv = Inventory.I;
            Gfx.Rect(x, y - 2, w, 16, Pal.A(Pal.Or, 0.3f));
            int bw0 = Gfx.Text("Baraka disponible : " + inv.baraka, x + 6, y, Pal.Garance, "font_main", false);
            // la source de la baraka à droite, seulement s'il reste la place (jamais par-dessus le compteur)
            string src = "Elle vient des captifs libérés, des gardiens vaincus et des coffres.";
            if (Gfx.Width(src, "font_small") > w - bw0 - 24) src = "Captifs, gardiens, coffres";
            if (Gfx.Width(src, "font_small") <= w - bw0 - 24)
                Gfx.TextRight(src, x + w - 4, y + 2, Pal.TerreCuite, "font_small", false);
            string[] names = { "Tazmert (force)", "Tafat (lumière)", "Aḍu (vent)" };
            int colW = (w - 20) / 3;
            for (int c = 0; c < 3; c++)
            {
                int cx = x + c * (colW + 10);
                Section(cx, y + 20, colW, 186, names[c]);
            }
            // 5 niveaux par branche : le dernier s'ouvre avec l'avancée dans le jeu (un gardien précis vaincu)
            for (int i = 0; i < 15; i++)
            {
                var s = SkillAt(i);
                if (s == null) continue;
                int sx = x + (i % 3) * (colW + 10) + 4, sy = y + 40 + (i / 3) * 33;
                int bw = colW - 8;   // assez large pour « Bénédiction des ancêtres » en petite police
                bool own = inv.skills.Contains(s.id), can = inv.CanUnlock(s), reached = inv.Reached(s);
                bool selc = i == sel;
                Gfx.Rect(sx, sy, bw, 28, own ? Pal.A(Pal.Turquoise, 0.35f) : Pal.A(Pal.Blanc, can ? 0.55f : 0.3f));
                Gfx.Frame(sx, sy, bw, 28, selc ? Pal.Garance : Pal.A(Pal.TerreCuite, 0.7f));
                if (selc) Gfx.Frame(sx - 1, sy - 1, bw + 2, 30, Pal.Garance);
                bool longName = Gfx.Width(s.name) > bw - 14;
                Gfx.Text(s.name, sx + (longName ? 3 : 6), sy + (longName ? 4 : 2), reached ? Pal.Nuit : Pal.A(Pal.Nuit, 0.55f), longName ? "font_small" : "font_main", false);
                // « pas assez » seulement s'il manque de la baraka (pas quand il manque la capacité précédente)
                string state = own ? "acquise" : !reached ? char.ToUpper(s.lockText[0]) + s.lockText.Substring(1) : s.cost + " baraka" + (inv.baraka >= s.cost ? "" : " (pas assez)");
                Gfx.Text(state, sx + 6, sy + 16, own ? (Color)Pal.C[4] : (can ? Pal.Garance : Pal.TerreCuite), "font_small", false);
                if (i >= 3) Gfx.Rect(sx + bw / 2 - 1, sy - 5, 2, 5, Pal.TerreCuite);
            }
            Section(x, y + 212, w, 58, "Description");
            var cur = SkillAt(sel);
            int ly = y + 232;
            if (cur != null) ly = Para(cur.desc + (inv.Reached(cur) ? "" : " S'ouvre " + cur.lockText + "."), x + 6, ly, w - 12, Pal.Nuit, "font_main", y + 262);
            Gfx.Text("Flèches : choisir · E ou Entrée : apprendre", x + 6, y + 256, Pal.TerreCuite, "font_small", false);
        }

        void DrawQuests(int x, int y, int w)
        {
            var qm = QuestManager.I;
            int lw = 270;
            Section(x, y, lw, 250, "Journal des quêtes");
            if (qm.order.Count == 0)
            {
                Para("Aucune quête pour l'instant. Parle aux habitants du ksar.", x + 8, y + 24, lw - 16, Pal.Nuit);
                Section(x + lw + 10, y, w - lw - 10, 250, "Détails");
                Para("Les quêtes acceptées apparaîtront ici avec leurs objectifs.", x + lw + 18, y + 24, w - lw - 26, Pal.TerreCuite);
                return;
            }
            for (int i = 0; i < qm.order.Count; i++)
            {
                string id = qm.order[i];
                QuestDef q; DB.Quests.TryGetValue(id, out q);
                bool done = qm.StateOf(id) == "done";
                int iy = y + 22 + i * 20;
                if (iy > y + 230) break;
                bool s = i == sel;
                if (s) Gfx.Rect(x + 3, iy - 2, lw - 6, 18, Pal.A(Pal.Or, 0.35f));
                string mark = done ? "★" : (id == qm.tracked ? "→" : "•");
                Gfx.Text(mark, x + 8, iy + 1, done ? (Color)Pal.C[4] : Pal.Garance, "font_main", false);
                Gfx.Text(q != null ? q.title : id, x + 24, iy + 1, done ? Pal.TerreCuite : (s ? Pal.Garance : Pal.Nuit), "font_main", false);
            }
            sel = Mathf.Clamp(sel, 0, qm.order.Count - 1);
            string cid = qm.order[sel];
            QuestDef cq; DB.Quests.TryGetValue(cid, out cq);
            int dx = x + lw + 10, dw = w - lw - 10;
            Section(dx, y, dw, 250, "Détails");
            if (cq != null)
            {
                bool done = qm.StateOf(cid) == "done";
                int ly = Para(cq.title, dx + 8, y + 24, dw - 16, Pal.Garance);
                Gfx.Rect(dx + 8, ly + 1, done ? 70 : 60, 14, done ? Pal.A(Pal.Turquoise, 0.5f) : Pal.A(Pal.Or, 0.45f));
                Gfx.Text(done ? "Accomplie" : "En cours", dx + 12, ly + 3, Pal.Nuit, "font_small", false);
                ly += 22;
                Para(cq.desc, dx + 8, ly, dw - 16, Pal.Nuit, "font_main", y + 244);
            }
            Gfx.Text("★ accomplie · → suivie à l'écran · • en cours", x, y + 256, Pal.TerreCuite, "font_small", false);
        }

        void DrawMap(int x, int y, int w, int h) { MapView.Draw(x, y, w, h); }

        // ------------------------------------------------------------------ boutique et forge

        void DrawShop()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.5f));
            int x = 80, y = 30, w = 480, h = 290;
            Gfx.Nine("ui_menu", x, y, w, h, Color.white);
            UIFx.BiomeFrame(x, y, w, h);
            Gfx.Text(shopSell ? "Vendre au marchand" : "Marchandises de l'azarif", x + 14, y + 10, Pal.Garance, "font_big", false);
            Gfx.TextRight("← → : acheter / vendre", x + w - 14, y + 14, Pal.TerreCuite, "font_small", false);
            Gfx.Tex(Res.Tex("ui_coin"), x + 14, y + h - 22, 12, 12, Color.white);
            Gfx.Text(Inventory.I.money + " dirhams (1 dinar = 10 dirhams)", x + 30, y + h - 23, Pal.Nuit, "font_main", false);
            var list = shopSell ? Sellable() : ShopStock();
            if (list.Count == 0) { Gfx.Text("Rien à " + (shopSell ? "vendre." : "acheter."), x + 20, y + 50, Pal.Nuit, "font_main", false); return; }
            int start = Mathf.Max(0, sel - 9);
            for (int i = start; i < Mathf.Min(list.Count, start + 11); i++)
            {
                var d = DB.Item(list[i]);
                if (d == null) continue;
                int iy = y + 42 + (i - start) * 20;
                if (i == sel) Gfx.Rect(x + 10, iy - 2, w - 220, 20, Pal.A(Pal.Or, 0.4f));
                Gfx.Icon(d.id, x + 14, iy - 1, Color.white, 16);
                Gfx.Text(d.name + (shopSell ? " ×" + Inventory.I.Count(d.id) : ""), x + 36, iy, Pal.Nuit, "font_main", false);
                Gfx.TextRight((shopSell ? Mathf.Max(1, d.price / 2) : d.price) + " dh", x + w - 220, iy, Pal.Garance, "font_main", false);
            }
            var cur = DB.Item(list[Mathf.Clamp(sel, 0, list.Count - 1)]);
            if (cur != null)
            {
                Gfx.Icon(cur.id, x + w - 196, y + 46, Color.white, 32);
                int ly = y + 84;
                foreach (var l in Gfx.Wrap(cur.desc, 180)) { Gfx.Text(l, x + w - 196, ly, Pal.Nuit, "font_small", false); ly += 12; }
            }
        }

        void DrawForge()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.5f));
            int x = 70, y = 30, w = 500, h = 290;
            Gfx.Nine("ui_menu", x, y, w, h, Color.white);
            UIFx.BiomeFrame(x, y, w, h);
            Gfx.Text("Forge de Massin", x + 14, y + 10, Pal.Garance, "font_big", false);
            var list = Recipes();
            for (int i = 0; i < list.Count; i++)
            {
                var d = DB.Item(list[i]);
                int iy = y + 42 + i * 22;
                bool own = Inventory.I.Count(d.id) > 0, can = Inventory.I.CanForge(d);
                if (i == sel) Gfx.Rect(x + 10, iy - 2, w - 20, 22, Pal.A(Pal.Or, 0.4f));
                Gfx.Icon(d.id, x + 14, iy, Color.white, 16);
                Gfx.Text(d.name, x + 36, iy + 1, own ? Pal.Pierre : Pal.Nuit, "font_main", false);
                string rec = "";
                foreach (var part in d.recipe.Split(','))
                {
                    var p = part.Split(':');
                    var rd = DB.Item(p[0]);
                    rec += (rd != null ? rd.name : p[0]) + " ×" + (p.Length > 1 ? p[1] : "1") + "  ";
                }
                Gfx.Text(rec + d.forge + " dh", x + 170, iy + 2, own ? Pal.Pierre : (can ? Pal.Turquoise : Pal.Garance), "font_small", false);
            }
            Gfx.Text("Les matériaux se trouvent dans le monde et sur les ennemis vaincus.", x + 14, y + h - 22, Pal.TerreCuite, "font_small", false);
        }

        void DrawGameOver()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.8f));
            Gfx.TextCenter(DB.T("faint", "Tiziri perd conscience..."), Gfx.W / 2, 120, Pal.Garance, "font_big", true);
            Gfx.TextCenter("Mais les esprits des ancêtres veillent sur la gardienne.", Gfx.W / 2, 150, Pal.Sable, "font_main", true);
            for (int i = 0; i < 2; i++)
            {
                var r = GameOverButton(i);
                bool s = i == goIdx;
                if (s) UIFx.Glow(Gfx.W / 2, r.y + r.height / 2, r.width * 0.6f, Pal.A(Pal.Or, 0.22f * UIFx.Pulse(3f, 0.5f)));
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", r.x, r.y, r.width, r.height, Color.white);
                Gfx.TextCenter(GameOverItems[i], Gfx.W / 2, r.y + 5, s ? Pal.Garance : Pal.Nuit, "font_main", false);
                if (s) UIFx.Khomsa(r.x - 20, r.y + 4);
            }
            Gfx.TextCenter("Flèches : choisir · Entrée, E ou Espace : valider · ou clique", Gfx.W / 2, GameOverY + 2 * GameOverStep + 10, Pal.A(Pal.Sable, 0.85f), "font_small", true);
        }
    }
}
