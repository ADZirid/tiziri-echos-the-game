// =============================================================================
//  UIFx.cs — finitions « Sea of Stars » de l'interface (prompt 15.1).
//
//  Petite boîte à outils IMGUI, en coordonnées du canevas 640×360 :
//    • halos lumineux doux (glow) qui pulsent ;
//    • rosaces amazighes dorées aux coins des cadres ;
//    • flèche de suite à la Tifinagh (ⵣ stylisé) qui pulse ;
//    • losanges berbères (onglets, cœurs) ;
//    • rayons de soleil qui tournent, sable qui coule dans le sablier ;
//    • tapis berbère animé en fond de menu ;
//    • particules d'interface (étincelles dorées autour de la khomsa, de
//      l'emplacement choisi, de l'objet sélectionné).
//  Toutes les textures sont générées au premier usage, en pixel art (filtre
//  Point), avec la palette du jeu : rien à importer.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public static class UIFx
    {
        static Texture2D glow, rosette, arrow, ray, diamond, diamondEdge, carpet, dot;

        public static float T { get { return Time.unscaledTime; } }

        /// <summary>Valeur qui oscille entre min et 1 (pulsation).</summary>
        public static float Pulse(float speed = 3f, float min = 0.6f) { return min + (1f - min) * (0.5f + 0.5f * Mathf.Sin(T * speed)); }

        static Texture2D Make(int w, int h, System.Func<int, int, Color> f, FilterMode fm = FilterMode.Point)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = fm, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px); t.Apply(false, false);
            return t;
        }

        // ------------------------------------------------------------------ textures générées

        static Texture2D GlowTex
        {
            get
            {
                if (glow == null)
                    glow = Make(32, 32, (x, y) =>
                    {
                        float dx = (x + 0.5f) / 16f - 1f, dy = (y + 0.5f) / 16f - 1f;
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        return new Color(1, 1, 1, d * d * 0.9f);
                    }, FilterMode.Bilinear);
                return glow;
            }
        }

        // rosace amazighe 15×15 : étoile à 8 branches, cœur turquoise
        static readonly string[] RosetteMap = {
            "......#.#......",
            ".......#.......",
            "..#...ooo...#..",
            "...#.ooooo.#...",
            "....oo+++oo....",
            "...oo+ooo+oo...",
            "#.oo+o*t*o+oo.#",
            ".#oo+otTto+oo#.",
            "#.oo+o*t*o+oo.#",
            "...oo+ooo+oo...",
            "....oo+++oo....",
            "...#.ooooo.#...",
            "..#...ooo...#..",
            ".......#.......",
            "......#.#......" };

        static Texture2D RosetteTex
        {
            get
            {
                if (rosette == null)
                    rosette = Make(15, 15, (x, y) =>
                    {
                        char c = RosetteMap[14 - y][x];
                        switch (c)
                        {
                            case '#': return Pal.C[13];
                            case 'o': return Pal.C[13];
                            case '+': return Pal.C[9];
                            case '*': return Pal.C[15];
                            case 't': return Pal.C[5];
                            case 'T': return Pal.C[6];
                        }
                        return new Color(0, 0, 0, 0);
                    });
                return rosette;
            }
        }

        // flèche de suite : chevron vers le bas surmonté du point de « ⵣ »
        static readonly string[] ArrowMap = {
            "....#....",
            "...#o#...",
            "....#....",
            ".........",
            "#.......#",
            "##.....##",
            ".##...##.",
            "..##.##..",
            "...###...",
            "....#...." };

        static Texture2D ArrowTex
        {
            get
            {
                if (arrow == null)
                    arrow = Make(9, 10, (x, y) =>
                    {
                        char c = ArrowMap[9 - y][x];
                        return c == '#' ? (Color)Pal.C[12] : c == 'o' ? (Color)Pal.C[13] : new Color(0, 0, 0, 0);
                    });
                return arrow;
            }
        }

        static Texture2D RayTex
        {
            get
            {
                if (ray == null)
                    ray = Make(32, 32, (x, y) =>
                    {
                        float dx = x - 15.5f, dy = y - 15.5f;
                        float a = Mathf.Atan2(dy, dx), r = Mathf.Sqrt(dx * dx + dy * dy) / 16f;
                        float spoke = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4f)), 18f);
                        float fall = Mathf.Clamp01(1f - r) * Mathf.Clamp01((r - 0.25f) * 4f);
                        return new Color(1, 1, 1, spoke * fall);
                    }, FilterMode.Bilinear);
                return ray;
            }
        }

        static Texture2D DiamondTex
        {
            get
            {
                if (diamond == null)
                {
                    diamond = Make(9, 9, (x, y) => Mathf.Abs(x - 4) + Mathf.Abs(y - 4) <= 4 ? Color.white : new Color(0, 0, 0, 0));
                    diamondEdge = Make(9, 9, (x, y) => Mathf.Abs(x - 4) + Mathf.Abs(y - 4) == 4 ? Color.white : new Color(0, 0, 0, 0));
                }
                return diamond;
            }
        }

        // motif de tapis berbère 32×32 : losanges imbriqués, chevrons, points
        static Texture2D CarpetTex
        {
            get
            {
                if (carpet == null)
                {
                    carpet = Make(32, 32, (x, y) =>
                    {
                        int dx = Mathf.Abs(x - 16), dy = Mathf.Abs(y - 16), d = dx + dy;
                        Color c = Pal.C[11];
                        if (d == 15 || d == 14) c = Pal.C[13];
                        else if (d == 10) c = Pal.C[9];
                        else if (d < 7 && d % 3 == 0) c = Pal.C[15];
                        else if (d < 4) c = Pal.C[2];
                        if ((x == 0 || x == 31) && y % 4 < 2) c = Pal.C[7];
                        return c;
                    });
                    carpet.wrapMode = TextureWrapMode.Repeat;
                }
                return carpet;
            }
        }

        static Texture2D Dot { get { if (dot == null) dot = Make(1, 1, (x, y) => Color.white); return dot; } }

        // ------------------------------------------------------------------ éléments

        /// <summary>Halo doux centré en (cx, cy), rayon r.</summary>
        public static void Glow(float cx, float cy, float r, Color c)
        {
            Gfx.Tex(GlowTex, cx - r, cy - r, r * 2, r * 2, c);
        }

        /// <summary>Rosace dorée avec lueur pulsée (coins des cadres).</summary>
        public static void Rosette(float cx, float cy, float glowAmount = 1f, int scale = 1)
        {
            Glow(cx, cy, 13 * scale, Pal.A(Pal.Or, 0.55f * glowAmount * Pulse(2.2f, 0.5f)));
            int s = 15 * scale;
            Gfx.Tex(RosetteTex, Mathf.Round(cx - s / 2f), Mathf.Round(cy - s / 2f), s, s, Color.white);
        }

        /// <summary>Quatre rosaces aux coins d'un cadre.</summary>
        public static void Corners(float x, float y, float w, float h, float inset = 3)
        {
            Rosette(x + inset, y + inset); Rosette(x + w - inset, y + inset);
            Rosette(x + inset, y + h - inset); Rosette(x + w - inset, y + h - inset);
        }

        /// <summary>Flèche Tifinagh « suite » qui pulse et rebondit.</summary>
        public static void NextArrow(float x, float y)
        {
            float p = Pulse(5f, 0.3f);
            float bob = Mathf.Round(Mathf.Sin(T * 5f) * 1.5f);
            Glow(x + 4.5f, y + 5 + bob, 9, Pal.A(Pal.Garance, 0.5f * p));
            Gfx.Tex(ArrowTex, x, y + bob, 9, 10, Color.white);
        }

        /// <summary>Losange berbère plein avec liseré (et halo si sélectionné).</summary>
        public static void Diamond(float cx, float cy, int size, Color fill, Color edge, bool lit)
        {
            var d = DiamondTex;
            if (lit) Glow(cx, cy, size * 1.4f, Pal.A(fill, 0.6f * Pulse(4f, 0.55f)));
            float x = Mathf.Round(cx - size / 2f), y = Mathf.Round(cy - size / 2f);
            Gfx.Tex(d, x, y, size, size, fill);
            Gfx.Tex(diamondEdge, x, y, size, size, edge);
        }

        /// <summary>Rayons qui tournent lentement derrière le soleil d'endurance.</summary>
        public static void SunRays(float cx, float cy, float r, Color c)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(T * 25f, new Vector2(cx * Gfx.ScaleX + Gfx.Offset.x, cy * Gfx.ScaleY + Gfx.Offset.y));
            Gfx.Tex(RayTex, cx - r, cy - r, r * 2, r * 2, c);
            GUI.matrix = m;
        }

        /// <summary>Tapis berbère qui défile très lentement (fond des menus).</summary>
        public static void Carpet(float x, float y, float w, float h, float alpha)
        {
            var t = CarpetTex;
            float off = T * 0.04f;
            GUI.color = Pal.A(Color.white, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), t, new Rect(off, off * 0.5f, w / 32f, h / 32f));
            GUI.color = Color.white;
        }

        /// <summary>Main de Fatma (khomsa) de sélection, avec halo doré et étincelles.</summary>
        public static void Khomsa(float x, float y)
        {
            Glow(x + 8, y + 8, 14, Pal.A(Pal.Or, 0.55f * Pulse(4f, 0.5f)));
            Gfx.Tex(Res.Tex("ui_khomsa"), x, y, 16, 16, Color.white);
            Sparkle(new Rect(x, y, 16, 16), Pal.Or, 6f);
        }

        /// <summary>Halo d'emplacement sélectionné (inventaire, emplacements rapides).</summary>
        public static void SlotGlow(float x, float y, float w, float h)
        {
            Glow(x + w / 2, y + h / 2, Mathf.Max(w, h) * 0.85f, Pal.A(Pal.Or, 0.5f * Pulse(3.5f, 0.45f)));
        }

        /// <summary>Petit décalage vertical de « flottement » pour l'objet sélectionné.</summary>
        public static float Float(float amp = 1.5f, float speed = 3f) { return Mathf.Round(Mathf.Sin(T * speed) * amp); }

        // ------------------------------------------------------------------ particules d'interface

        struct P { public Vector2 p, v; public float life, max, g; public Color c; }
        static readonly List<P> parts = new List<P>();
        static readonly Dictionary<int, float> emitAcc = new Dictionary<int, float>();
        static int lastFrame = -1;

        /// <summary>Émet n étincelles en pos.</summary>
        public static void Emit(Vector2 pos, Color c, int n, float speed = 18f)
        {
            for (int i = 0; i < n && parts.Count < 240; i++)
            {
                var v = Random.insideUnitCircle * speed; v.y -= speed * 0.4f;
                parts.Add(new P { p = pos, v = v, life = 0, max = Random.Range(0.4f, 0.9f), c = c });
            }
        }

        /// <summary>Une particule avec vitesse et pesanteur (gouttes de mana, grains de sable...).</summary>
        public static void Drop(Vector2 pos, Vector2 vel, Color c, float life, float gravity)
        {
            if (parts.Count >= 240) return;
            parts.Add(new P { p = pos, v = vel, life = 0, max = life, c = c, g = gravity });
        }

        // ------------------------------------------------------------------ battement de cœur

        /// <summary>Battement « lub-dub » : deux impulsions rapprochées par cycle (0..1). rate = cycles par seconde.</summary>
        public static float HeartBeat(float rate)
        {
            if (!Settings.UIMotion) return 0f;
            float ph = Mathf.Repeat(T * rate, 1f);
            float a = Mathf.Exp(-Mathf.Pow((ph - 0.05f) / 0.045f, 2f));
            float b = 0.6f * Mathf.Exp(-Mathf.Pow((ph - 0.24f) / 0.05f, 2f));
            return Mathf.Clamp01(a + b);
        }

        // ------------------------------------------------------------------ cadres selon le biome (Échos)

        static string frameCur, framePrev;
        static float frameSince = -10f;

        /// <summary>Cadre du biome courant (cordages et coquillages à Alger, basalte et argent dans l'Ahaggar),
        /// posé sur un panneau déjà dessiné ; fondu enchaîné de 0,4 s quand on change de biome.</summary>
        public static void BiomeFrame(float x, float y, float w, float h, float alpha = 1f)
        {
            var wm = WorldManager.I;
            string b = wm != null && wm.room != null && Game.I != null && Game.I.State != GameState.Title ? wm.room.biome : "";
            string name = b == "corniche" || b == "ahaggar" ? "ui_frame_" + b : null;
            if (name != frameCur) { framePrev = frameCur; frameCur = name; frameSince = T; }
            float k = Mathf.Clamp01((T - frameSince) / 0.4f);
            if (framePrev != null && k < 1f) Gfx.Nine(framePrev, x, y, w, h, Pal.A(Color.white, (1f - k) * alpha));
            if (frameCur != null) Gfx.Nine(frameCur, x, y, w, h, Pal.A(Color.white, k * alpha));
        }

        /// <summary>Couleur d'accent de la région courante (titres) : turquoise à Alger, argent dans l'Ahaggar.</summary>
        public static Color Accent(string region, Color def)
        {
            string a;
            if (region == null || !DB.RegionAccent.TryGetValue(region, out a)) return def;
            return a == "turquoise" ? Pal.Ecume : a == "argent" ? Color.Lerp(Pal.Blanc, Pal.Ciel, 0.35f) : def;
        }

        /// <summary>Émission continue autour d'un rectangle (rate = particules par seconde).</summary>
        public static void Sparkle(Rect r, Color c, float rate)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            int key = ((int)r.x * 73856093) ^ ((int)r.y * 19349663);
            float acc;
            emitAcc.TryGetValue(key, out acc);
            acc += rate * Time.unscaledDeltaTime;
            while (acc >= 1f)
            {
                acc -= 1f;
                var pos = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
                parts.Add(new P { p = pos, v = new Vector2(Random.Range(-6f, 6f), Random.Range(-16f, -6f)), life = 0, max = Random.Range(0.5f, 1f), c = c });
            }
            emitAcc[key] = acc;
        }

        /// <summary>Met à jour et dessine les particules (une seule mise à jour par image).</summary>
        public static void DrawParticles()
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            float dt = Time.frameCount != lastFrame ? Time.unscaledDeltaTime : 0f;
            lastFrame = Time.frameCount;
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.life += dt;
                if (p.life >= p.max) { parts.RemoveAt(i); continue; }
                p.p += p.v * dt;
                p.v *= 1f - 1.5f * dt;
                p.v.y += p.g * dt;
                parts[i] = p;
                float k = 1f - p.life / p.max;
                int s = k > 0.6f ? 2 : 1;
                Gfx.Tex(Dot, Mathf.Round(p.p.x), Mathf.Round(p.p.y), s, s, Pal.A(p.c, k));
                if (s == 2) Gfx.Tex(Dot, Mathf.Round(p.p.x) - 1, Mathf.Round(p.p.y) + 0.5f, 4, 1, Pal.A(p.c, k * 0.35f));
            }
        }
    }
}
