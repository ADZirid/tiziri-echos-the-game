// =============================================================================
//  MapView.cs — onglet « Carte » du menu de pause.
//  Deux vues :
//   · Région   : chaque salle explorée en miniature (plan réel de la salle, cuit
//                une fois en petite texture), avec la position de Tiziri, les
//                sauvegardes, coffres, gardiens, captifs, stèles et habitants,
//                les passages entre salles et les sorties vers les autres régions.
//                Un panneau décrit la salle survolée ou choisie ; une légende
//                explique les symboles.
//   · Tamazgha : vue d'ensemble des six régions, routes, reliques obtenues.
//  Clavier : haut/bas = salle suivante · Entrée = changer de vue
//  Souris  : survol = détails · clic sur une région (vue Tamazgha) = l'ouvrir
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public static class MapView
    {
        struct Hit { public Rect r; public int kind; public string id; }   // kind : 0 bouton de vue, 1 salle, 2 région

        static bool world;                 // vue Tamazgha
        static string region = "";         // région affichée dans la vue Région
        static string selRoom = "";        // salle choisie au clavier / au clic
        static string hoverId = "";
        static readonly List<Hit> hits = new List<Hit>(), drawHits = new List<Hit>();
        static readonly Dictionary<string, Texture2D> thumbs = new Dictionary<string, Texture2D>();

        static readonly string[] Regions = { "village", "agadir", "targa", "adrar", "tiniri", "ighrem", "dzayer", "ahaggar" };
        static readonly Dictionary<string, Vector2> WorldPos = new Dictionary<string, Vector2> {
            { "ighrem", new Vector2(0.30f, 0.08f) }, { "village", new Vector2(0.30f, 0.52f) }, { "agadir", new Vector2(0.56f, 0.38f) },
            { "targa", new Vector2(0.80f, 0.56f) }, { "adrar", new Vector2(0.60f, 0.86f) }, { "tiniri", new Vector2(0.12f, 0.82f) },
            { "dzayer", new Vector2(0.08f, 0.30f) }, { "ahaggar", new Vector2(0.36f, 0.82f) } };
        static readonly Dictionary<string, string> RegionBiome = new Dictionary<string, string> {
            { "village", "village" }, { "agadir", "caves" }, { "targa", "oasis" }, { "adrar", "atlas" }, { "tiniri", "desert" }, { "ighrem", "citadel" },
            { "dzayer", "corniche" }, { "ahaggar", "ahaggar" } };
        static readonly Dictionary<string, string> RegionRelic = new Dictionary<string, string> {
            { "agadir", "pierre_ifri" }, { "targa", "miroir_tanit" }, { "adrar", "larme_anzar" }, { "tiniri", "corne_gurzil" } };
        static readonly Dictionary<string, string> BossNames = new Dictionary<string, string> {
            { "ifri", "Ifri" }, { "aicha", "Aïcha Kandicha" }, { "anzar", "Anzar" }, { "gurzil", "Gurzil" }, { "antee", "Antée" },
            { "tanit", "Tanit" }, { "ahilal", "Ahilal" } };

        public static void Open()
        {
            var room = WorldManager.I != null ? WorldManager.I.room : null;
            region = room != null ? room.region : "village";
            selRoom = room != null ? room.id : "";
            world = false; hoverId = "";
            hits.Clear(); drawHits.Clear();
        }

        // ------------------------------------------------------------------ entrées

        /// <summary>Retourne vrai si l'entrée a été utilisée (sinon le menu gère gauche/droite pour changer d'onglet).</summary>
        public static bool HandleInput()
        {
            hits.Clear(); hits.AddRange(drawHits);
            var m = GameInput.MouseUI;
            hoverId = "";
            foreach (var h in hits) if (h.kind != 0 && h.r.Contains(m)) { hoverId = h.id; break; }
            if (GameInput.Click)
                foreach (var h in hits)
                {
                    if (!h.r.Contains(m)) continue;
                    if (h.kind == 0) { world = h.id == "world"; AudioManager.I.Sfx("ui_select"); GameInput.Eat(); return true; }
                    if (h.kind == 1) { selRoom = h.id; AudioManager.I.Sfx("ui_select"); GameInput.Eat(); return true; }
                    if (h.kind == 2 && RegionVisited(h.id)) { region = h.id; world = false; selRoom = FirstVisited(h.id); AudioManager.I.Sfx("ui_confirm"); GameInput.Eat(); return true; }
                }
            if (GameInput.Confirm) { world = !world; AudioManager.I.Sfx("ui_select"); GameInput.Eat(); return true; }
            if (!world && (GameInput.NavUp || GameInput.NavDown))
            {
                var list = VisitedRooms(region);
                if (list.Count > 0)
                {
                    int i = list.IndexOf(selRoom);
                    i = GameInput.NavDown ? (i + 1) % list.Count : (i <= 0 ? list.Count - 1 : i - 1);
                    selRoom = list[i];
                    AudioManager.I.Sfx("ui_select");
                }
                return true;
            }
            return false;
        }

        /// <summary>Salles affichées sur la carte (le décor de l'écran titre n'en fait pas partie).</summary>
        static bool Listed(RoomDef r) { return r.id != "title_bg"; }

        static bool RegionVisited(string reg)
        {
            foreach (var r in DB.Rooms.Values) if (Listed(r) && r.region == reg && WorldManager.I.visited.Contains(r.id)) return true;
            return false;
        }

        static string FirstVisited(string reg) { var l = VisitedRooms(reg); return l.Count > 0 ? l[0] : ""; }

        static List<string> VisitedRooms(string reg)
        {
            var l = new List<RoomDef>();
            foreach (var r in DB.Rooms.Values) if (Listed(r) && r.region == reg && WorldManager.I.visited.Contains(r.id)) l.Add(r);
            l.Sort((a, b) => a.ry != b.ry ? a.ry.CompareTo(b.ry) : a.rx.CompareTo(b.rx));
            var ids = new List<string>();
            foreach (var r in l) ids.Add(r.id);
            return ids;
        }

        // ------------------------------------------------------------------ dessin

        public static void Draw(int x, int y, int w, int h)
        {
            drawHits.Clear();
            var wm = WorldManager.I;
            if (wm == null || wm.room == null) return;
            if (string.IsNullOrEmpty(region)) Open();

            // boutons de vue
            string rname = RegionName(region);
            DrawViewButton(x, y, "Région : " + rname, !world, "region");
            DrawViewButton(x + Gfx.Width("Région : " + rname) + 30, y, "Tamazgha (monde)", world, "world");
            Gfx.TextRight("Entrée : changer de vue", x + w, y + 4, Pal.TerreCuite, "font_small", false);
            Gfx.Rect(x, y + 22, w, 1, Pal.A(Pal.TerreCuite, 0.6f));

            if (world) DrawWorld(x, y + 28, w, h - 28);
            else DrawRegion(x, y + 28, w, h - 28);
        }

        static void DrawViewButton(int x, int y, string label, bool on, string id)
        {
            int bw = Gfx.Width(label) + 20;
            Gfx.Rect(x, y, bw, 18, on ? Pal.Garance : Pal.A(Pal.TerreCuite, 0.35f));
            Gfx.Text(label, x + 10, y + 3, on ? Pal.Blanc : Pal.Nuit, "font_main", false);
            drawHits.Add(new Hit { r = new Rect(x, y, bw, 18), kind = 0, id = id });
        }

        static string RegionName(string reg) { string n; return DB.RegionNames.TryGetValue(reg, out n) ? n : reg; }

        // ---------------------------------------------------------------- vue Région

        static void DrawRegion(int x, int y, int w, int h)
        {
            var wm = WorldManager.I;
            var rooms = new List<RoomDef>();
            int minx = 99, miny = 99, maxx = -99, maxy = -99;
            foreach (var r in DB.Rooms.Values)
            {
                if (r.region != region || !Listed(r)) continue;
                rooms.Add(r);
                minx = Mathf.Min(minx, r.rx); maxx = Mathf.Max(maxx, r.rx); miny = Mathf.Min(miny, r.ry); maxy = Mathf.Max(maxy, r.ry);
            }
            if (rooms.Count == 0) return;
            int cols = maxx - minx + 1, rows = maxy - miny + 1;
            int bottomH = 78;
            int gridH = h - bottomH - 6;
            const int gap = 10;
            float cwByW = (w - (cols - 1) * gap - 20) / (float)cols;
            float cwByH = (gridH - (rows - 1) * gap) / (float)rows * 20f / 11f;
            int cw = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(cwByW, cwByH)), 30, 120);
            int ch = Mathf.RoundToInt(cw * 11f / 20f);
            int gw = cols * cw + (cols - 1) * gap, gh = rows * ch + (rows - 1) * gap;
            int ox = x + (w - gw) / 2, oy = y + Mathf.Max(0, (gridH - gh) / 2);

            // passages entre salles (dessinés d'abord, sous les salles)
            foreach (var r in rooms)
            {
                bool vis = wm.visited.Contains(r.id);
                int rx = ox + (r.rx - minx) * (cw + gap), ry = oy + (r.ry - miny) * (ch + gap);
                RoomDef t;
                if (!string.IsNullOrEmpty(r.e) && DB.Rooms.TryGetValue(r.e, out t) && t.region == region)
                    Gfx.Rect(rx + cw, ry + ch / 2 - 2, gap, 4, vis || wm.visited.Contains(t.id) ? Pal.TerreCuite : Pal.A(Pal.Pierre, 0.35f));
                if (!string.IsNullOrEmpty(r.s) && DB.Rooms.TryGetValue(r.s, out t) && t.region == region)
                    Gfx.Rect(rx + cw / 2 - 2, ry + ch, 4, gap, vis || wm.visited.Contains(t.id) ? Pal.TerreCuite : Pal.A(Pal.Pierre, 0.35f));
            }

            foreach (var r in rooms)
            {
                bool vis = wm.visited.Contains(r.id);
                bool here = r.id == wm.room.id;
                int rx = ox + (r.rx - minx) * (cw + gap), ry = oy + (r.ry - miny) * (ch + gap);
                drawHits.Add(new Hit { r = new Rect(rx, ry, cw, ch), kind = 1, id = r.id });
                bool focus = r.id == (hoverId != "" ? hoverId : selRoom);
                if (!vis)
                {
                    Gfx.Rect(rx, ry, cw, ch, Pal.A(Pal.Nuit, 0.08f));
                    Gfx.Frame(rx, ry, cw, ch, Pal.A(Pal.Pierre, focus ? 0.9f : 0.45f));
                    Gfx.TextCenter("?", rx + cw / 2, ry + ch / 2 - 6, Pal.A(Pal.Pierre, 0.7f), "font_main", false);
                    continue;
                }
                Gfx.Rect(rx - 1, ry - 1, cw + 2, ch + 2, Pal.Nuit);
                Gfx.Tex(Thumb(r), rx, ry, cw, ch, Color.white);
                if (here)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5);
                    Gfx.Frame(rx - 2, ry - 2, cw + 4, ch + 4, Pal.A(Pal.Or, 0.6f + 0.4f * pulse));
                    Gfx.Frame(rx - 3, ry - 3, cw + 6, ch + 6, Pal.A(Pal.Or, 0.3f * pulse));
                }
                else if (focus) Gfx.Frame(rx - 2, ry - 2, cw + 4, ch + 4, Pal.Garance);
                DrawRoomIcons(r, rx, ry, cw, ch, here);
                DrawRegionExits(r, rx, ry, cw, ch);
            }

            // bas : panneau d'informations + légende
            int by = y + h - bottomH;
            Gfx.Rect(x, by - 4, w, 1, Pal.A(Pal.TerreCuite, 0.4f));
            string show = hoverId != "" ? hoverId : (selRoom != "" ? selRoom : wm.room.id);
            DrawRoomInfo(show, x, by, w - 190);
            DrawLegend(x + w - 180, by);
        }

        static Color Floor(string b)
        {
            switch (b)
            {
                case "caves": return Pal.TerreCuite;
                case "oasis": return Color.Lerp(Pal.Sable, Pal.Turquoise, 0.35f);
                case "atlas": return Color.Lerp(Pal.Blanc, Pal.Pierre, 0.25f);
                case "citadel": return Color.Lerp(Pal.Pierre, Pal.Indigo, 0.25f);
                case "corniche": return Color.Lerp(Pal.Blanc, Pal.Sable, 0.4f);
                case "ahaggar": return Color.Lerp(Pal.Ocre, Pal.TerreCuite, 0.4f);
                default: return Pal.Sable;
            }
        }
        static Color Wall(string b)
        {
            switch (b)
            {
                case "caves": return (Color)Pal.C[7];
                case "oasis": return (Color)Pal.C[4];
                case "atlas": return Pal.Pierre;
                case "citadel": return (Color)Pal.C[1];
                case "desert": return Pal.Ocre;
                case "corniche": return Pal.Turquoise;
                case "ahaggar": return (Color)Pal.C[1];
                default: return (Color)Pal.C[8];
            }
        }

        /// <summary>Plan de la salle cuit en petite texture (1 pixel par tuile).</summary>
        static Texture2D Thumb(RoomDef r)
        {
            Texture2D tex;
            if (thumbs.TryGetValue(r.id, out tex) && tex != null) return tex;
            int W = Mathf.Max(1, r.width), H = Mathf.Max(1, r.height);
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color fl = Floor(r.biome), wa = Wall(r.biome), face = Color.Lerp(wa, Color.black, 0.25f);
            var px = new Color[W * H];
            for (int ty = 0; ty < H; ty++)
                for (int tx = 0; tx < W; tx++)
                {
                    char c = tx < r.map[ty].Length ? r.map[ty][tx] : ' ';
                    Color col;
                    switch (c)
                    {
                        case '#': col = wa; break;
                        case '%': col = face; break;
                        case '~': col = Pal.Turquoise; break;
                        case 'X': case ' ': col = Pal.Nuit; break;
                        case '=': col = Pal.Ocre; break;
                        case 'r': col = Pal.Garance; break;
                        case '!': col = Pal.Or; break;
                        case '_': col = r.biome == "atlas" ? Pal.Blanc : (r.biome == "oasis" ? (Color)Pal.C[5] : Color.Lerp(fl, Pal.Ocre, 0.4f)); break;
                        case ':': case ',': case ';': col = Color.Lerp(fl, Pal.Pierre, 0.35f); break;
                        case '.': col = fl; break;
                        default: col = Color.Lerp(fl, Color.black, 0.28f); break;   // décors (palmiers, jarres…)
                    }
                    col.a = 1;
                    px[(H - 1 - ty) * W + tx] = col;
                }
            tex.SetPixels(px);
            tex.Apply();
            thumbs[r.id] = tex;
            return tex;
        }

        // petits symboles (dessinés en pixels)
        static void IconSave(float x, float y) { Gfx.Rect(x - 1, y - 3, 3, 7, Pal.Turquoise); Gfx.Rect(x - 3, y - 1, 7, 3, Pal.Turquoise); Gfx.Rect(x, y, 1, 1, Pal.Blanc); }
        static void IconChest(float x, float y) { Gfx.Rect(x - 3, y - 2, 7, 5, Pal.Nuit); Gfx.Rect(x - 2, y - 1, 5, 3, Pal.Or); Gfx.Rect(x - 2, y, 5, 1, Pal.TerreCuite); }
        static void IconBoss(float x, float y, bool dead) { var c = dead ? Pal.Pierre : Pal.Garance; Gfx.Rect(x - 3, y - 3, 7, 6, Pal.Nuit); Gfx.Rect(x - 2, y - 2, 5, 4, c); Gfx.Rect(x - 1, y - 1, 1, 1, Pal.Nuit); Gfx.Rect(x + 1, y - 1, 1, 1, Pal.Nuit); }
        static void IconNpc(float x, float y) { Gfx.Rect(x - 1, y - 1, 3, 3, Pal.Nuit); Gfx.Rect(x, y, 1, 1, Pal.Blanc); }
        static void IconCaptive(float x, float y) { Gfx.Rect(x - 2, y - 2, 5, 5, Pal.Nuit); Gfx.Rect(x - 1, y - 1, 3, 3, Pal.Ciel); }
        static void IconStele(float x, float y) { Gfx.Rect(x - 1, y - 3, 3, 6, Pal.Nuit); Gfx.Rect(x, y - 2, 1, 4, Pal.Ciel); }
        static void IconPlayer(float x, float y)
        {
            bool on = Mathf.FloorToInt(Time.unscaledTime * 4) % 2 == 0;
            Gfx.Rect(x - 3, y - 3, 7, 7, Pal.Nuit);
            Gfx.Rect(x - 2, y - 2, 5, 5, on ? Pal.Or : Pal.Blanc);
        }

        static void DrawRoomIcons(RoomDef r, int rx, int ry, int cw, int ch, bool here)
        {
            float sx = cw / (float)Mathf.Max(1, r.width), sy = ch / (float)Mathf.Max(1, r.height);
            foreach (var o in r.objects)
            {
                string t = J.S(o, "t");
                float ox = rx + (J.F(o, "x", 0) + 0.5f) * sx, oy = ry + (J.F(o, "y", 0) + 0.5f) * sy;
                switch (t)
                {
                    case "marabout": IconSave(ox, oy); break;
                    case "boss": IconBoss(ox, oy, Game.I.Has("boss_" + J.S(o, "id") + "_dead")); break;
                    case "npc": IconNpc(ox, oy); break;
                    case "stele": IconStele(ox, oy); break;
                    case "captive":
                        { string hide = J.S(o, "hideIf"); if (hide == "" || !Game.I.Has(hide)) IconCaptive(ox, oy); break; }
                    case "chest":
                        {
                            string key = r.id + "_" + J.I(o, "x") + "_" + J.I(o, "y");
                            string cond = J.S(o, "if");
                            if (!Game.I.Has("chest_" + key) && (cond == "" || Game.I.Check(cond))) IconChest(ox, oy);
                            break;
                        }
                }
            }
            if (here && PlayerController.I != null)
            {
                var p = PlayerController.I.transform.position;
                float tx = Mathf.Clamp(p.x, 0, r.width), ty = Mathf.Clamp(r.height - p.y, 0, r.height);
                IconPlayer(rx + tx * sx, ry + ty * sy);
            }
        }

        static void DrawRegionExits(RoomDef r, int rx, int ry, int cw, int ch)
        {
            string[] dirs = { r.n, r.s, r.e, r.w };
            for (int i = 0; i < 4; i++)
            {
                RoomDef t;
                if (string.IsNullOrEmpty(dirs[i]) || !DB.Rooms.TryGetValue(dirs[i], out t) || t.region == r.region) continue;
                // flèche dorée vers une autre région
                Color c = Pal.Or;
                switch (i)
                {
                    case 0: for (int k = 0; k < 4; k++) Gfx.Rect(rx + cw / 2 - k, ry - 2 - 4 + k, k * 2 + 1, 1, c); break;
                    case 1: for (int k = 0; k < 4; k++) Gfx.Rect(rx + cw / 2 - k, ry + ch + 5 - k, k * 2 + 1, 1, c); break;
                    case 2: for (int k = 0; k < 4; k++) Gfx.Rect(rx + cw + 5 - k, ry + ch / 2 - k, 1, k * 2 + 1, c); break;
                    case 3: for (int k = 0; k < 4; k++) Gfx.Rect(rx - 6 + k, ry + ch / 2 - k, 1, k * 2 + 1, c); break;
                }
            }
        }

        static readonly string[] DirNames = { "au nord", "au sud", "à l'est", "à l'ouest" };

        static void DrawRoomInfo(string id, int x, int y, int w)
        {
            RoomDef r;
            if (!DB.Rooms.TryGetValue(id, out r)) return;
            var wm = WorldManager.I;
            bool vis = wm.visited.Contains(r.id);
            var lines = new List<string>();
            if (!vis) lines.Add("Salle pas encore explorée.");
            else
            {
                if (r.id == wm.room.id) lines.Add("Tu es ici.");
                int chests = 0, opened = 0;
                foreach (var o in r.objects)
                {
                    string t = J.S(o, "t");
                    if (t == "marabout") lines.Add("Marabout : médite ici pour sauvegarder et reprendre des forces.");
                    else if (t == "boss")
                    {
                        string bid = J.S(o, "id"), bn; BossNames.TryGetValue(bid, out bn);
                        lines.Add(Game.I.Has("boss_" + bid + "_dead") ? "Gardien vaincu : " + (bn ?? bid) + "." : "Gardien redoutable : " + (bn ?? bid) + ".");
                    }
                    else if (t == "chest")
                    {
                        string key = r.id + "_" + J.I(o, "x") + "_" + J.I(o, "y");
                        if (Game.I.Has("chest_" + key)) opened++;
                        else { string cond = J.S(o, "if"); if (cond == "" || Game.I.Check(cond)) chests++; }
                    }
                    else if (t == "captive") { string hide = J.S(o, "hideIf"); if (hide == "" || !Game.I.Has(hide)) lines.Add("Un captif attend d'être libéré."); }
                    else if (t == "stele" && !lines.Contains("Stèle tifinagh : une énigme à résoudre.")) lines.Add("Stèle tifinagh : une énigme à résoudre.");
                    else if (t == "npc")
                    {
                        NpcDef n;
                        if (DB.Npcs.TryGetValue(J.S(o, "id"), out n) && !string.IsNullOrEmpty(n.name) && !n.name.StartsWith("Villag")) lines.Add("Ici : " + n.name + ".");
                    }
                }
                if (chests > 0) lines.Add(chests == 1 ? "Un coffre à ouvrir." : chests + " coffres à ouvrir.");
                else if (opened > 0) lines.Add("Coffre déjà ouvert.");
                if (r.dark) lines.Add("Salle obscure : une lampe aide à y voir.");
                if (r.cold) lines.Add("Froid mordant : une tenue chaude protège.");
                if (r.sand) lines.Add("Vent de sable : protège-toi du sable.");
                string[] dirs = { r.n, r.s, r.e, r.w };
                for (int i = 0; i < 4; i++)
                {
                    RoomDef t;
                    if (!string.IsNullOrEmpty(dirs[i]) && DB.Rooms.TryGetValue(dirs[i], out t) && t.region != r.region)
                        lines.Add("Sortie " + DirNames[i] + " vers " + RegionName(t.region) + ".");
                }
            }
            Gfx.Text(vis ? r.name : "Salle inconnue", x, y, Pal.Garance, "font_main", false);
            int ly = y + 16;
            foreach (var l in lines)
            {
                foreach (var wl in Gfx.Wrap(l, w, "font_small")) { if (ly > y + 66) break; Gfx.Text(wl, x, ly, Pal.Nuit, "font_small", false); ly += 11; }
            }
        }

        static void DrawLegend(int x, int y)
        {
            Gfx.Text("Légende", x, y, Pal.TerreCuite, "font_small", false);
            int c2 = x + 92, ly = y + 13;
            IconPlayer(x + 4, ly + 4); Gfx.Text("Toi", x + 12, ly, Pal.Nuit, "font_small", false);
            IconSave(c2 + 4, ly + 4); Gfx.Text("Sauvegarde", c2 + 12, ly, Pal.Nuit, "font_small", false);
            ly += 13;
            IconChest(x + 4, ly + 4); Gfx.Text("Coffre", x + 12, ly, Pal.Nuit, "font_small", false);
            IconBoss(c2 + 4, ly + 4, false); Gfx.Text("Gardien", c2 + 12, ly, Pal.Nuit, "font_small", false);
            ly += 13;
            IconCaptive(x + 4, ly + 4); Gfx.Text("Captif", x + 12, ly, Pal.Nuit, "font_small", false);
            IconStele(c2 + 4, ly + 4); Gfx.Text("Stèle", c2 + 12, ly, Pal.Nuit, "font_small", false);
            ly += 13;
            for (int k = 0; k < 4; k++) Gfx.Rect(x + 6 - k, ly + 4 - k, 1, k * 2 + 1, Pal.Or);
            Gfx.Text("Sortie", x + 12, ly, Pal.Nuit, "font_small", false);
            Gfx.Frame(c2, ly, 9, 8, Pal.Pierre); Gfx.Text("Inconnue", c2 + 12, ly, Pal.Nuit, "font_small", false);
        }

        // ---------------------------------------------------------------- vue Tamazgha

        static List<KeyValuePair<string, string>> links;

        static void BuildLinks()
        {
            links = new List<KeyValuePair<string, string>>();
            var seen = new HashSet<string>();
            foreach (var r in DB.Rooms.Values)
                if (Listed(r))
                foreach (var d in new[] { r.n, r.s, r.e, r.w })
                {
                    RoomDef t;
                    if (string.IsNullOrEmpty(d) || !DB.Rooms.TryGetValue(d, out t) || t.region == r.region) continue;
                    string a = string.CompareOrdinal(r.region, t.region) < 0 ? r.region : t.region, b = a == r.region ? t.region : r.region;
                    if (seen.Add(a + "|" + b)) links.Add(new KeyValuePair<string, string>(a, b));
                }
        }

        static void DrawWorld(int x, int y, int w, int h)
        {
            if (links == null) BuildLinks();
            var wm = WorldManager.I;
            int mh = h - 40;
            Gfx.Rect(x, y, w, mh, Pal.A(Pal.Ocre, 0.25f));     // parchemin
            Gfx.Frame(x, y, w, mh, Pal.A(Pal.TerreCuite, 0.6f));
            System.Func<string, Vector2> P = reg => { Vector2 v; WorldPos.TryGetValue(reg, out v); return new Vector2(x + 40 + v.x * (w - 80), y + 16 + v.y * (mh - 40)); };

            // routes en pointillés
            foreach (var l in links)
            {
                Vector2 a = P(l.Key), b = P(l.Value);
                bool known = RegionVisited(l.Key) && RegionVisited(l.Value);
                float len = Vector2.Distance(a, b);
                for (float d = 0; d < len; d += 6)
                {
                    var q = Vector2.Lerp(a, b, d / len);
                    Gfx.Rect(Mathf.Round(q.x) - 1, Mathf.Round(q.y) - 1, 3, 3, known ? Pal.TerreCuite : Pal.A(Pal.Pierre, 0.5f));
                }
            }

            string hover = "";
            foreach (var reg in Regions)
            {
                var c = P(reg);
                bool vis = RegionVisited(reg);
                bool here = wm.room.region == reg;
                string biome; RegionBiome.TryGetValue(reg, out biome);
                Color col = vis ? Floor(biome) : Pal.A(Pal.Pierre, 0.5f);
                float r = 17;
                var hr = new Rect(c.x - 40, c.y - 22, 80, 52);
                drawHits.Add(new Hit { r = hr, kind = 2, id = reg });
                bool hov = hoverId == reg;
                if (hov) hover = reg;
                CircleFill(c.x, c.y, r + 2, Pal.Nuit);
                CircleFill(c.x, c.y, r, col);
                if (vis) CircleFill(c.x, c.y, r - 6, Color.Lerp(col, Wall(biome), 0.5f));
                if (!vis) Gfx.TextCenter("?", c.x, c.y - 6, Pal.Blanc, "font_main", false);
                if (here)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5);
                    CircleRing(c.x, c.y, r + 5 + pulse * 2, Pal.Or);
                    IconPlayer(c.x, c.y);
                }
                else if (hov) CircleRing(c.x, c.y, r + 4, Pal.Garance);
                Gfx.TextCenter(RegionName(reg), c.x, c.y + r + 4, vis ? Pal.Nuit : Pal.A(Pal.Nuit, 0.55f), "font_small", false);
                string relic;
                if (RegionRelic.TryGetValue(reg, out relic) && Game.I.Check("has:" + relic)) Gfx.Icon(relic, c.x + r - 2, c.y - r - 6, Color.white, 16);
                if (reg == "ighrem" && Inventory.I.RelicCount() < 4)
                {
                    Gfx.Rect(c.x + r - 2, c.y - r - 2, 9, 7, Pal.Pierre);           // cadenas
                    Gfx.Frame(c.x + r, c.y - r - 6, 5, 5, Pal.Pierre);
                }
            }
            Gfx.Text("Reliques : " + Inventory.I.RelicCount() + " / 4", x + 8, y + 6, Pal.Garance, "font_small", false);

            // panneau du bas
            string show = hover != "" ? hover : wm.room.region;
            int by = y + mh + 6;
            Gfx.Text(RegionName(show), x, by, Pal.Garance, "font_main", false);
            int total = 0, seen = 0;
            foreach (var r in DB.Rooms.Values) if (r.region == show && Listed(r)) { total++; if (wm.visited.Contains(r.id)) seen++; }
            string info = "Salles explorées : " + seen + " / " + total;
            string rel;
            if (RegionRelic.TryGetValue(show, out rel)) info += Game.I.Check("has:" + rel) ? " · relique obtenue" : " · relique à trouver";
            if (show == "ighrem") info += Inventory.I.RelicCount() >= 4 ? " · la porte du nord est ouverte" : " · il faut les 4 reliques pour entrer";
            if (show == wm.room.region) info += " · tu es ici";
            Gfx.Text(info, x, by + 16, Pal.Nuit, "font_small", false);
            Gfx.TextRight(RegionVisited(show) ? "Clic : voir le détail de la région" : "Région pas encore explorée", x + w, by + 16, Pal.TerreCuite, "font_small", false);
        }

        static void CircleFill(float cx, float cy, float r, Color c)
        {
            for (float dy = -r; dy <= r; dy += 1)
            {
                float half = Mathf.Sqrt(Mathf.Max(0, r * r - dy * dy));
                Gfx.Rect(Mathf.Round(cx - half), Mathf.Round(cy + dy), Mathf.Round(half * 2), 1, c);
            }
        }

        static void CircleRing(float cx, float cy, float r, Color c)
        {
            for (int a = 0; a < 48; a++)
            {
                float t = a / 48f * Mathf.PI * 2;
                Gfx.Rect(Mathf.Round(cx + Mathf.Cos(t) * r), Mathf.Round(cy + Mathf.Sin(t) * r), 2, 2, c);
            }
        }
    }
}
