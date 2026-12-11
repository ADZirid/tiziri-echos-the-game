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
        public void ShowGameOver() { screen = Screen2.GameOver; goIdx = 0; }

        public void OpenPause(int t)
        {
            screen = Screen2.Pause; tab = t; sel = 0; sel2 = 0; settingsOpen = false;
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
            if (fading) return;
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

        void GameOverInput()
        {
            if (GameInput.NavUp || GameInput.NavDown) { goIdx = 1 - goIdx; AudioManager.I.Sfx("ui_select"); }
            if (!GameInput.Confirm) return;
            AudioManager.I.Sfx("ui_confirm");
            screen = Screen2.None;
            if (goIdx == 0) Game.I.Respawn(); else Game.I.ToTitle();
            GameInput.Eat();
        }

        void PauseInput()
        {
            if (tab == 5 && !settingsOpen) { SettingsMenu.Open(true); settingsOpen = true; }
            if (tab != 5) settingsOpen = false;
            if (!SettingsMenu.Capturing || tab != 5)
            {
                if (GameInput.Menu || (GameInput.Cancel && tab != 5)) { CloseMenu(); return; }
                if (GameInput.SlotNext || GameInput.Map) { tab = (tab + 1) % Tabs.Length; sel = 0; AudioManager.I.Sfx("ui_select"); return; }
                if (GameInput.Click)
                {
                    // clic sur un onglet (mêmes positions que DrawPause)
                    int tx = 24 + 10;
                    for (int i = 0; i < Tabs.Length; i++)
                    {
                        int tw = Gfx.Width(Tabs[i]) + 22;
                        var m = GameInput.MouseUI;
                        if (m.x >= tx && m.x < tx + tw && m.y >= 20 && m.y < 40)
                        { if (tab != i) { tab = i; sel = 0; AudioManager.I.Sfx("ui_select"); } GameInput.Click = false; return; }
                        tx += tw + 4;
                    }
                }
            }
            var inv = Inventory.I;
            switch (tab)
            {
                case 0: // sac
                    {
                        var list = inv.order;
                        int cols = 8;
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
                case 4: TabNav(); break;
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
            DrawNotes();
            if (fade > 0.001f) Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, fade));
        }

        // ------------------------------------------------------------------ HUD

        void DrawHUD()
        {
            var p = PlayerController.I;
            var inv = Inventory.I;
            var hearts = Res.GetSheet("ui_hearts");
            int maxH = p.health.max / 2;
            for (int i = 0; i < maxH; i++)
            {
                int v = Mathf.Clamp(p.health.hp - i * 2, 0, 2);
                Gfx.Cell(hearts, v, 0, 8 + (i % 7) * 15, 8 + (i / 7) * 15, Color.white);
            }
            int rowsH = (maxH + 6) / 7;
            int y2 = 10 + rowsH * 15;
            // sablier de mana + soleil d'endurance
            var mana = Res.GetSheet("ui_mana");
            int ml = Mathf.Clamp(Mathf.RoundToInt(inv.mana / inv.MaxMana * 8), 0, 8);
            Gfx.Cell(mana, ml, 0, 8, y2, Color.white);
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
            DrawMinimap(Gfx.W - 88, 6, 80);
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
                Gfx.TextCenter(b.displayName, Gfx.W / 2, by - 14, Pal.Or, "font_main", true);
                Gfx.Rect(bx - 2, by - 2, bw + 4, 10, Pal.Nuit);
                Gfx.Rect(bx, by, bw * b.health.hp / Mathf.Max(1, b.health.max), 6, Pal.Garance);
                Gfx.Rect(bx, by, bw * b.health.hp / Mathf.Max(1, b.health.max), 2, Pal.Or);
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
            var room = WorldManager.I.room;
            if (room == null || !room.dark) return;
            if (darkTex == null)
            {
                darkTex = new Texture2D(DW, DH, TextureFormat.RGBA32, false);
                darkTex.filterMode = FilterMode.Point;
                darkPx = new Color32[DW * DH];
            }
            var cam = Game.I.worldCam.transform.position;
            float wW = Gfx.W / Res.PPU, wH = Gfx.H / Res.PPU;
            var lights = new List<Vector3>();
            var p = PlayerController.I;
            lights.Add(new Vector3(p.transform.position.x, p.transform.position.y + 0.5f, p.lampRadius));
            foreach (var l in WorldManager.I.lights) if (l != null) lights.Add(new Vector3(l.position.x, l.position.y + 0.8f, 2.6f));
            foreach (var pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) lights.Add(new Vector3(pr.transform.position.x, pr.transform.position.y, 1.4f));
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
                    darkPx[y * DW + x] = new Color32(nr, ng, nb, a);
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
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", Gfx.W / 2 - 80, y, 160, 22, Color.white);
                Gfx.TextCenter(items[i], Gfx.W / 2, y + 4, dis ? Pal.Pierre : (s ? Pal.Garance : Pal.Nuit), "font_main", false);
                if (s) Gfx.Tex(Res.Tex("ui_khomsa"), Gfx.W / 2 - 100, y + 3, 16, 16, Color.white);
                y += 28;
            }
            Gfx.TextCenter("ZQSD/WASD/flèches · E/Espace valider", Gfx.W / 2, Gfx.H - 34, Pal.A(Pal.Sable, 0.85f), "font_small", true);
            Gfx.TextCenter("Un mini-jeu inspiré de la culture amazighe", Gfx.W / 2, Gfx.H - 20, Pal.A(Pal.Pierre, 0.9f), "font_small", true);
        }

        // ------------------------------------------------------------------ menu de pause

        void DrawPause()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.55f));
            int x = 24, y = 20, w = Gfx.W - 48, h = Gfx.H - 40;
            Gfx.Nine("ui_menu", x, y + 18, w, h - 18, Color.white);
            // onglets en losange
            int tx = x + 10;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int tw = Gfx.Width(Tabs[i]) + 22;
                bool s = i == tab;
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", tx, y + (s ? 0 : 3), tw, 20, Color.white);
                Gfx.Text(Tabs[i], tx + 11, y + (s ? 3 : 6), s ? Pal.Garance : Pal.Nuit, "font_main", false);
                tx += tw + 4;
            }
            Gfx.TextRight("C ou clic : changer d'onglet · Échap : fermer", x + w - 4, y + h + 3, Pal.Sable, "font_small", true);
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
            if (list.Count == 0) { Gfx.Text("Le sac est vide.", x, y, Pal.Nuit, "font_main", false); return; }
            int cols = 8;
            for (int i = 0; i < list.Count; i++)
            {
                int ix = x + (i % cols) * 40, iy = y + (i / cols) * 40;
                Gfx.Tex(Res.Tex(i == sel ? "ui_slot_sel" : "ui_slot"), ix, iy, 36, 36, Color.white);
                Gfx.Icon(list[i], ix + 2, iy + 2, Color.white, 32);
                int n = inv.Count(list[i]);
                if (n > 1) Gfx.TextRight(n.ToString(), ix + 35, iy + 23, Pal.Blanc, "font_small", true);
                if (inv.IsEquipped(list[i])) Gfx.Text("E", ix + 2, iy + 1, Pal.Or, "font_small", true);
            }
            sel = Mathf.Clamp(sel, 0, list.Count - 1);
            var d = DB.Item(list[sel]);
            int dx = x + cols * 40 + 10, dw = w - cols * 40 - 10;
            if (d != null)
            {
                Gfx.Icon(d.id, dx, y, Color.white, 32);
                Gfx.Text(d.name, dx + 38, y + 2, Pal.Garance, "font_main", false);
                Gfx.Text(Cat(d.cat) + " · " + d.rarity, dx + 38, y + 17, Pal.TerreCuite, "font_small", false);
                int ly = y + 40;
                foreach (var l in Gfx.Wrap(d.desc, dw)) { Gfx.Text(l, dx, ly, Pal.Nuit, "font_main", false); ly += 15; }
                ly += 4;
                if (d.cat == "weapon") Gfx.Text("Dégâts " + d.dmg + " · Portée " + d.reach.ToString("0.0") + " · Crit " + Mathf.RoundToInt(d.crit * 100) + "%" + (d.elem != "" ? " · " + ElemUtil.Name(ElemUtil.Parse(d.elem)) : ""), dx, ly, Pal.Indigo, "font_small", false);
                if (d.cat == "shield" || d.cat == "armor" || d.cat == "amulet") Gfx.Text("Défense " + d.def + (d.resist != "" ? " · résiste " + ElemUtil.Name(ElemUtil.Parse(d.resist)) : "") + (d.cold ? " · protège du froid" : "") + (d.sand ? " · protège du sable" : ""), dx, ly, Pal.Indigo, "font_small", false);
                string hint = d.cat == "consumable" ? "E : utiliser · 1-6 : emplacement rapide" : d.cat == "tool" ? "E/1-6 : placer en emplacement rapide" :
                              (d.cat == "weapon" || d.cat == "shield" || d.cat == "armor" || d.cat == "amulet") ? "E : équiper" : "";
                Gfx.Text(hint, dx, y + 240, Pal.TerreCuite, "font_small", false);
            }
        }

        static string Cat(string c)
        {
            switch (c)
            {
                case "weapon": return "Arme"; case "shield": return "Bouclier"; case "armor": return "Armure"; case "amulet": return "Amulette";
                case "consumable": return "Consommable"; case "tool": return "Outil"; case "relic": return "Relique"; case "resource": return "Ressource";
            }
            return "Objet de quête";
        }

        void DrawEquip(int x, int y, int w)
        {
            var inv = Inventory.I;
            string[] ids = { inv.weapon, inv.shield, inv.armor, inv.head, inv.amulet, "" };
            for (int i = 0; i < 6; i++)
            {
                int iy = y + i * 38;
                bool s = i == sel;
                Gfx.Nine(s ? "ui_button_selected" : "ui_button_normal", x, iy, 300, 34, Color.white);
                Gfx.Text(EquipSlots[i], x + 10, iy + 10, Pal.TerreCuite, "font_main", false);
                if (i == 5) Gfx.Text(Inventory.OutfitName(inv.outfit), x + 120, iy + 10, Pal.Nuit, "font_main", false);
                else if (!string.IsNullOrEmpty(ids[i]))
                {
                    Gfx.Icon(ids[i], x + 84, iy + 1, Color.white, 32);
                    var d = DB.Item(ids[i]);
                    Gfx.Text(d != null ? d.name : ids[i], x + 120, iy + 10, Pal.Nuit, "font_main", false);
                }
                else Gfx.Text("—", x + 120, iy + 10, Pal.Pierre, "font_main", false);
            }
            Gfx.Text("E : changer", x, y + 6 * 38 + 4, Pal.TerreCuite, "font_small", false);
            // aperçu et statistiques
            int sx = x + 330;
            var sheet = Res.GetSheet("hero_" + inv.outfit);
            int f = Mathf.FloorToInt(Time.unscaledTime * 4) % 4;
            Gfx.Rect(sx, y, 110, 150, Pal.A(Pal.Sable, 0.6f));
            Gfx.Cell(sheet, f, 0, sx + 7, y + 3, Color.white, false, 3);
            var wpn = inv.Weapon;
            var p = PlayerController.I;
            int ly = y + 160;
            Gfx.Text("PV : " + p.health.hp + " / " + p.health.max, sx, ly, Pal.Nuit, "font_main", false); ly += 16;
            Gfx.Text("Mana : " + Mathf.FloorToInt(inv.mana) + " / " + inv.MaxMana, sx, ly, Pal.Nuit, "font_main", false); ly += 16;
            Gfx.Text("Attaque : " + (wpn != null ? wpn.damage + inv.SkillBonus("atk") : 0), sx, ly, Pal.Nuit, "font_main", false); ly += 16;
            Gfx.Text("Défense : " + inv.Defense, sx, ly, Pal.Nuit, "font_main", false); ly += 16;
            Gfx.Text("Reliques : " + inv.RelicCount() + " / 4", sx, ly, Pal.Garance, "font_main", false);
            int rx = sx + 130;
            Gfx.Text("Sorts", rx, y, Pal.Garance, "font_main", false);
            int k = 0;
            foreach (var s in inv.spells) { Gfx.Text((s == inv.currentSpell ? "→ " : "  ") + Inventory.SpellName(s), rx, y + 18 + k * 15, Pal.Nuit, "font_main", false); k++; }
            if (inv.spells.Count == 0) Gfx.Text("(données par les reliques)", rx, y + 18, Pal.Pierre, "font_small", false);
            Gfx.Text("Tenues : " + inv.outfits.Count + " / 4", rx, y + 90, Pal.Nuit, "font_main", false);
        }

        void DrawSkills(int x, int y, int w)
        {
            var inv = Inventory.I;
            Gfx.Text("Baraka disponible : " + inv.baraka, x, y, Pal.Or, "font_main", true);
            string[] names = { "Tazmert (force)", "Tafat (lumière)", "Aḍu (vent)" };
            for (int c = 0; c < 3; c++) Gfx.TextCenter(names[c], x + 80 + c * 190, y + 20, Pal.Garance, "font_main", false);
            for (int i = 0; i < 12; i++)
            {
                var s = SkillAt(i);
                if (s == null) continue;
                int sx = x + 10 + (i % 3) * 190, sy = y + 40 + (i / 3) * 44;
                bool own = inv.skills.Contains(s.id), can = inv.CanUnlock(s);
                bool selc = i == sel;
                Gfx.Nine(selc ? "ui_button_selected" : "ui_button_normal", sx, sy, 160, 36, own ? Color.white : (can ? Color.white : Pal.A(Color.white, 0.55f)));
                Gfx.Text(s.name, sx + 8, sy + 4, own ? Pal.Turquoise : Pal.Nuit, "font_main", false);
                Gfx.Text(own ? "acquise" : s.cost + " baraka", sx + 8, sy + 19, own ? Pal.Turquoise : (can ? Pal.Garance : Pal.Pierre), "font_small", false);
                if (i >= 3) Gfx.Rect(sx + 79, sy - 8, 2, 8, Pal.TerreCuite);
            }
            var cur = SkillAt(sel);
            if (cur != null) Gfx.Text(cur.desc, x, y + 220, Pal.Nuit, "font_main", false);
            { int by = y + 232; foreach (var l in Gfx.Wrap("La baraka s'obtient en libérant les captifs, en vainquant les gardiens et dans certains coffres.", w, "font_small")) { Gfx.Text(l, x, by, Pal.TerreCuite, "font_small", false); by += 11; } }
        }

        void DrawQuests(int x, int y, int w)
        {
            var qm = QuestManager.I;
            if (qm.order.Count == 0) { Gfx.Text("Aucune quête pour l'instant.", x, y, Pal.Nuit, "font_main", false); return; }
            for (int i = 0; i < qm.order.Count; i++)
            {
                string id = qm.order[i];
                QuestDef q; DB.Quests.TryGetValue(id, out q);
                bool done = qm.StateOf(id) == "done";
                int iy = y + i * 18;
                if (i == sel) Gfx.Tex(Res.Tex("ui_khomsa"), x, iy, 16, 16, Color.white);
                Gfx.Text((done ? "★ " : (id == qm.tracked ? "→ " : "• ")) + (q != null ? q.title : id), x + 20, iy + 1, done ? Pal.Pierre : Pal.Nuit, "font_main", false);
            }
            sel = Mathf.Clamp(sel, 0, qm.order.Count - 1);
            QuestDef cq; DB.Quests.TryGetValue(qm.order[sel], out cq);
            if (cq != null)
            {
                int ly = y;
                foreach (var l in Gfx.Wrap(cq.desc, 230)) { Gfx.Text(l, x + w - 240, ly, Pal.Indigo, "font_main", false); ly += 15; }
            }
        }

        void DrawMap(int x, int y, int w, int h)
        {
            var wm = WorldManager.I;
            var room = wm.room;
            if (room == null) return;
            string rn; DB.RegionNames.TryGetValue(room.region, out rn);
            Gfx.Text(rn ?? room.region, x, y, Pal.Garance, "font_big", false);
            int minx = 99, miny = 99, maxx = -99, maxy = -99;
            foreach (var r in DB.Rooms.Values) if (r.region == room.region) { minx = Mathf.Min(minx, r.rx); maxx = Mathf.Max(maxx, r.rx); miny = Mathf.Min(miny, r.ry); maxy = Mathf.Max(maxy, r.ry); }
            int cw = 44, ch = 26;
            int ox = x + w / 2 - (maxx - minx + 1) * (cw + 6) / 2, oy = y + 40;
            foreach (var r in DB.Rooms.Values)
            {
                if (r.region != room.region) continue;
                bool vis = wm.visited.Contains(r.id);
                int rx = ox + (r.rx - minx) * (cw + 6), ry = oy + (r.ry - miny) * (ch + 6);
                if (!vis) { Gfx.Frame(rx, ry, cw, ch, Pal.A(Pal.Pierre, 0.5f)); continue; }
                Gfx.Rect(rx, ry, cw, ch, r.id == room.id ? Pal.Or : (r.safe ? Pal.Turquoise : Pal.Sable));
                Gfx.Frame(rx, ry, cw, ch, Pal.Nuit);
                if (!string.IsNullOrEmpty(r.e)) Gfx.Rect(rx + cw, ry + ch / 2 - 1, 6, 3, Pal.TerreCuite);
                if (!string.IsNullOrEmpty(r.s)) Gfx.Rect(rx + cw / 2 - 1, ry + ch, 3, 6, Pal.TerreCuite);
                foreach (var o in r.objects)
                {
                    string t = J.S(o, "t");
                    if (t == "boss" && !Game.I.Has("boss_" + J.S(o, "id") + "_dead")) Gfx.Text("!", rx + 2, ry + 2, Pal.Garance, "font_small", false);
                    if (t == "marabout") Gfx.Text("M", rx + cw - 12, ry + 2, Pal.Indigo, "font_small", false);
                }
            }
            Gfx.Text("Or : ici · Turquoise : marabout (sauvegarde) · cadre vide : non visité", x, y + h - 14, Pal.TerreCuite, "font_small", false);
        }

        // ------------------------------------------------------------------ boutique et forge

        void DrawShop()
        {
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(Pal.Nuit, 0.5f));
            int x = 80, y = 30, w = 480, h = 290;
            Gfx.Nine("ui_menu", x, y, w, h, Color.white);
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
            string[] o = { "Se relever (dernier marabout)", "Retour à l'écran titre" };
            for (int i = 0; i < 2; i++)
            {
                int y = 190 + i * 28;
                Gfx.Nine(i == goIdx ? "ui_button_selected" : "ui_button_normal", Gfx.W / 2 - 110, y, 220, 22, Color.white);
                Gfx.TextCenter(o[i], Gfx.W / 2, y + 4, i == goIdx ? Pal.Garance : Pal.Nuit, "font_main", false);
            }
        }
    }
}
