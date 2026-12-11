// =============================================================================
//  Vignettes.cs — petites scènes animées dessinées au-dessus du texte des
//  narrations (intro et fin). Tout est dessiné par programme : dégradés de ciel,
//  montagnes et dunes en parallaxe, pluie, feu, brume… et les sprites du jeu
//  (divinités, Jnoun, villageois, Tiziri, reliques), animés image par image.
//  Coordonnées locales : (0,0) = coin haut-gauche de la vignette (W x H).
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    public static class Vignettes
    {
        public const int W = 320, H = 150;

        public static void Draw(string scene, float t)
        {
            switch (scene)
            {
                case "land": Land(t, false); break;
                case "land_dawn": Land(t, true); break;
                case "gods": Gods(t); break;
                case "anzar": Anzar(t); break;
                case "gurzil": Gurzil(t); break;
                case "tanit": Tanit(t); break;
                case "ifri": Ifri(t); break;
                case "jnoun": Feast(t, false, false); break;
                case "jnoun_day": Feast(t, true, false); break;
                case "fest": Feast(t, true, true); break;
                case "veil": Veil(t, false); break;
                case "veil_tear": Veil(t, true); break;
                case "ksar": Ksar(t, false); break;
                case "ksar_dawn": Ksar(t, true); break;
                case "source": Source(t, false); break;
                case "source_flow": Source(t, true); break;
                case "tiziri": TiziriPortrait(t); break;
                case "moon": Moon(t); break;
                case "thamin": Thamin(t); break;
                case "depart": Depart(t); break;
                case "antee": Antee(t); break;
                case "relics": Relics(t); break;
                case "sceptre": Sceptre(t); break;
                case "terrace": Terrace(t); break;
                case "oasis_moon": OasisMoon(t); break;
                default: Sky(Pal.Nuit, (Color)Pal.C[1]); Stars(t, 3); break;
            }
        }

        // ------------------------------------------------------------------ outils

        static Color Mix(Color a, Color b, float k) { return Color.Lerp(a, b, Mathf.Clamp01(k)); }

        static void Sky(Color top, Color bottom)
        {
            const int bands = 12;
            for (int i = 0; i < bands; i++)
                Gfx.Rect(0, i * H / (float)bands, W, H / (float)bands + 1, Mix(top, bottom, i / (float)(bands - 1)));
        }

        static void Stars(float t, int seed, float maxY = 0.6f)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < 45; i++)
            {
                int x = rnd.Next(W), y = rnd.Next((int)(H * maxY));
                bool on = (Mathf.FloorToInt(t * 2 + i * 0.7f) % 6) != 0;
                if (on) Gfx.Rect(x, y, 1, 1, i % 7 == 0 ? Pal.Or : Pal.A(Pal.Blanc, 0.8f));
            }
        }

        /// <summary>Chaîne de montagnes (colonnes de 2 px), décalée de off pixels pour la parallaxe.</summary>
        static void Mountains(Color c, float baseY, float amp, float period, float off)
        {
            for (int x = 0; x < W; x += 2)
            {
                float u = x + off;
                float hgt = amp * (0.62f * Mathf.Abs(Mathf.Sin(u / period)) + 0.38f * Mathf.Abs(Mathf.Sin(u / (period * 0.41f) + 1.3f)));
                float y = Mathf.Round(baseY - hgt);
                Gfx.Rect(x, y, 2, H - y, c);
            }
        }

        static void Dunes(Color c, float baseY, float amp, float period, float off)
        {
            for (int x = 0; x < W; x += 2)
            {
                float y = Mathf.Round(baseY - amp * (0.5f + 0.5f * Mathf.Sin((x + off) / period)));
                Gfx.Rect(x, y, 2, H - y, c);
            }
        }

        static void Circle(float cx, float cy, float r, Color c)
        {
            for (float dy = -r; dy <= r; dy += 1)
            {
                float half = Mathf.Sqrt(Mathf.Max(0, r * r - dy * dy));
                Gfx.Rect(Mathf.Round(cx - half), Mathf.Round(cy + dy), Mathf.Round(half * 2), 1, c);
            }
        }

        /// <summary>Sprite animé, posé par le milieu de sa base (cx, bottom).</summary>
        static void Sprite(string sheet, string anim, float t, float cx, float bottom, int scale, Color c, bool flip = false)
        {
            var sh = Res.GetSheet(sheet);
            if (sh == null || sh.tex == null) return;
            int col = 0, row = 0;
            AnimInfo ai;
            if (sh.anims.TryGetValue(anim, out ai))
            {
                int f = Mathf.FloorToInt(t * ai.fps);
                col = ai.loop != 0 ? f % Mathf.Max(1, ai.count) : Mathf.Min(f, ai.count - 1);
                row = ai.row;
            }
            Gfx.Cell(sh, col, row, Mathf.Round(cx - sh.fw * scale / 2f), Mathf.Round(bottom - sh.fh * scale), c, flip, scale);
        }

        static void Ground(Color c, float y) { Gfx.Rect(0, y, W, H - y, c); }

        static void Palm(float x, float bottom, Color trunk, Color leaf)
        {
            for (int i = 0; i < 6; i++) Gfx.Rect(x + (i % 2), bottom - 6 - i * 5, 3, 6, trunk);
            float ty = bottom - 36;
            Gfx.Rect(x - 10, ty, 22, 3, leaf);
            Gfx.Rect(x - 14, ty + 3, 8, 3, leaf); Gfx.Rect(x + 8, ty + 3, 8, 3, leaf);
            Gfx.Rect(x - 6, ty - 3, 14, 3, leaf);
        }

        static void Tower(float x, float bottom, float w, float h, Color wall, Color shade)
        {
            Gfx.Rect(x, bottom - h, w, h, wall);
            Gfx.Rect(x + w - 4, bottom - h, 4, h, shade);
            for (float cx = x; cx < x + w; cx += 6) Gfx.Rect(cx, bottom - h - 4, 3, 4, wall);   // créneaux
            Gfx.Rect(x + w / 2 - 2, bottom - h + 10, 4, 6, Pal.Nuit);                          // fenêtre
            Gfx.Rect(x + w / 2 - 3, bottom - 12, 6, 12, Pal.A(Pal.Nuit, 0.85f));                // porte
        }

        // ------------------------------------------------------------------ scènes

        static void Land(float t, bool dawn)
        {
            if (dawn) Sky((Color)Pal.C[11], Pal.Or); else Sky(Pal.Nuit, (Color)Pal.C[2]);
            if (!dawn) { Stars(t, 4); Circle(262, 30, 9, Pal.Blanc); }
            else Circle(220, 112 - Mathf.Min(t * 6, 40), 16, Pal.A(Pal.Blanc, 0.9f));
            Mountains(dawn ? (Color)Pal.C[7] : (Color)Pal.C[1], 96, 46, 37, t * 4);
            Mountains(dawn ? (Color)Pal.C[8] : (Color)Pal.C[7], 116, 30, 23, t * 8);
            Dunes(Pal.TerreCuite, 128, 7, 40, t * 14);
            Dunes(Pal.Ocre, 141, 5, 31, t * 22);
        }

        static readonly string[] RelicAnims = { "larme_anzar", "corne_gurzil", "miroir_tanit", "pierre_ifri" };

        static void Gods(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[1]);
            Stars(t, 9, 1f);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Clamp01((t - i * 0.45f) * 2f);
                float ang = t * 0.5f + i * Mathf.PI / 2f;
                float cx = W / 2 + Mathf.Cos(ang) * 92, cy = 80 + Mathf.Sin(ang) * 38;
                Circle(cx, cy - 22, 20, Pal.A(Pal.Or, 0.18f * a));
                Sprite("relics", RelicAnims[i], t, cx, cy + 2, 1, Pal.A(Color.white, a));
            }
        }

        static void Anzar(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[2]);
            for (int i = 0; i < 4; i++)   // nuages
            {
                float cx = (i * 97 + t * 10) % (W + 80) - 40;
                Circle(cx, 22 + (i % 2) * 10, 16, Pal.A((Color)Pal.C[1], 0.9f));
                Circle(cx + 18, 26 + (i % 2) * 10, 12, Pal.A((Color)Pal.C[1], 0.9f));
            }
            Ground((Color)Pal.C[4], 132);
            Sprite("boss_anzar", "rain", t, W / 2, 140, 1, Color.white);
            for (int i = 0; i < 70; i++)  // pluie
            {
                float x = (i * 53 + t * 25) % W, y = (i * 37 + t * 230) % H;
                Gfx.Rect(x, y, 1, 6, Pal.A(Pal.Ciel, 0.65f));
            }
            if (Mathf.Repeat(t, 3.2f) < 0.08f) Gfx.Rect(0, 0, W, H, Pal.A(Pal.Blanc, 0.35f));   // éclair
        }

        static void Gurzil(float t)
        {
            Sky((Color)Pal.C[11], Pal.Ocre);
            for (int i = 0; i < 9; i++)   // rayons dorés
            {
                float a = 0.10f + 0.08f * Mathf.Sin(t * 2 + i);
                Gfx.Rect(i * 38 - 6 + Mathf.Sin(t + i) * 4, 0, 14, H, Pal.A(Pal.Or, a));
            }
            Dunes(Pal.TerreCuite, 134, 6, 30, t * 6);
            Sprite("boss_gurzil", "idle", t, W / 2, 144, 1, Color.white);
            var rnd = new System.Random(5);
            for (int i = 0; i < 20; i++)
            {
                float x = rnd.Next(W), y = (rnd.Next(H) - t * 30 * (1 + i % 3)) % H; if (y < 0) y += H;
                Gfx.Rect(x, y, 2, 2, Pal.A(Pal.Or, 0.8f));
            }
        }

        static void Tanit(float t)
        {
            Sky((Color)Pal.C[2], (Color)Pal.C[4]);
            Stars(t, 2, 0.4f);
            // symbole de Tanit : disque, barre, triangle
            float sx = W / 2, sy = 28 + Mathf.Sin(t * 1.5f) * 2;
            Circle(sx, sy, 7, Pal.A(Pal.Or, 0.9f));
            Gfx.Rect(sx - 14, sy + 9, 28, 3, Pal.A(Pal.Or, 0.9f));
            for (int i = 0; i < 16; i++) Gfx.Rect(sx - i, sy + 12 + i, i * 2 + 1, 1, Pal.A(Pal.Or, 0.9f));
            Ground((Color)Pal.C[7], 128);
            var rnd = new System.Random(11);
            for (int i = 0; i < 46; i++)   // blé qui pousse
            {
                float x = 8 + i * 6.8f + rnd.Next(3);
                float hgt = Mathf.Min(t * (18 + rnd.Next(10)), 26 + rnd.Next(10));
                float sway = Mathf.Sin(t * 2 + i * 0.6f) * 1.5f;
                Gfx.Rect(x, 128 - hgt, 1, hgt, Pal.Ocre);
                if (hgt > 14) Gfx.Rect(x - 1 + sway, 128 - hgt - 4, 3, 5, Pal.Or);
            }
            Sprite("relics", "miroir_tanit", t, W / 2, 104, 1, Color.white);
        }

        static void Ifri(float t)
        {
            Sky((Color)Pal.C[7], Pal.Nuit);
            var rnd = new System.Random(3);
            for (int i = 0; i < 14; i++)   // stalactites
            {
                float x = i * 24 + rnd.Next(10), len = 10 + rnd.Next(26);
                for (int k = 0; k < len; k += 2) Gfx.Rect(x + k / 4f, k, Mathf.Max(1, 8 - k / 4f * 2), 2, (Color)Pal.C[8]);
            }
            float glow = 0.35f + 0.15f * Mathf.Sin(t * 5);
            Gfx.Rect(0, 120, W, 30, Pal.A(Pal.Garance, glow));
            Gfx.Rect(0, 136, W, 14, Pal.A(Pal.Or, glow));
            Sprite("boss_ifri", "lava", t, W / 2, 144, 1, Color.white);
        }

        static void Feast(float t, bool day, bool happy)
        {
            if (day) Sky(Pal.Ocre, Pal.Sable); else Sky(Pal.Nuit, (Color)Pal.C[1]);
            if (!day) Stars(t, 7, 0.5f);
            Mountains(day ? (Color)Pal.C[8] : (Color)Pal.C[1], 100, 22, 30, 0);
            Ground(day ? Pal.Ocre : (Color)Pal.C[7], 124);
            float fx = W / 2;
            Circle(fx, 118, 26 + Mathf.Sin(t * 6) * 2, Pal.A(Pal.Or, 0.18f));
            Sprite("fx", "fireball", t, fx, 132, 2, Color.white);
            string[] vill = { "npc_villager1", "npc_villager2", "npc_villager3", "npc_villager1" };
            float[] vx = { 60, 112, 208, 262 };
            for (int i = 0; i < 4; i++)
                Sprite(vill[i], "action", t + i * 0.3f, vx[i], 140 + (i % 2) * 2, 1, Color.white, vx[i] > fx);
            string[] jinn = { "enemy_jinn_fire", "enemy_jinn_sand", "enemy_jinn_water" };
            for (int i = 0; i < 3; i++)
            {
                float jx = 70 + i * 90 + Mathf.Sin(t * 0.8f + i * 2) * 14;
                float jy = 74 + Mathf.Sin(t * 2.2f + i) * 5;
                Sprite(jinn[i], "idle", t + i * 0.2f, jx, jy, 1, Pal.A(Color.white, happy ? 0.95f : 0.9f));
            }
        }

        static void Veil(float t, bool tear)
        {
            // fête qui s'éteint (ou qui revient quand le voile se déchire)
            Sky(Pal.Nuit, (Color)Pal.C[1]);
            Stars(t, 7, 0.5f);
            Mountains((Color)Pal.C[1], 100, 22, 30, 0);
            Ground((Color)Pal.C[7], 124);
            float k = tear ? 1 - Mathf.Clamp01(t / 3f) : Mathf.Clamp01(t / 3f);   // force du voile
            string[] jinn = { "enemy_jinn_fire", "enemy_jinn_sand", "enemy_jinn_water" };
            for (int i = 0; i < 3; i++)
            {
                float jx = 70 + i * 90 + Mathf.Sin(t * 0.8f + i * 2) * 14 * (1 - k);
                float jy = 74 + Mathf.Sin(t * 2.2f + i) * 5;
                Sprite(jinn[i], k > 0.5f ? "attack" : "idle", t, jx, jy, 1, Mix(Color.white, Pal.Garance, k));
            }
            for (int i = 0; i < 7; i++)   // brume violette
            {
                float x = Mathf.Repeat(i * 61 + t * (12 + i * 3), W + 120) - 120;
                Gfx.Rect(x, 10 + i * 18, 140, 26, Pal.A((Color)Pal.C[1], 0.55f * k));
            }
            Gfx.Rect(0, 0, W, H, Pal.A(Pal.Nuit, 0.35f * k));
            if (tear)
            {
                float gap = Mathf.Clamp01(t / 2.5f) * W;   // déchirure lumineuse
                Gfx.Rect(W / 2 - gap / 2, 0, gap, H, Pal.A(Pal.Or, 0.25f * (1 - Mathf.Clamp01(t / 4f))));
            }
        }

        static void Ksar(float t, bool dawn)
        {
            if (dawn) Sky((Color)Pal.C[11], Pal.Sable); else Sky(Pal.Ocre, Pal.Sable);
            if (dawn) Circle(250, 64 - Mathf.Min(t * 5, 20), 14, Pal.A(Pal.Blanc, 0.9f));
            Mountains((Color)Pal.C[8], 92, 34, 40, 10);
            Ground(Pal.Ocre, 126);
            Tower(40, 128, 40, 58, Pal.TerreCuite, (Color)Pal.C[7]);
            Tower(92, 128, 54, 44, Pal.Ocre, (Color)Pal.C[8]);
            Tower(160, 128, 36, 66, Pal.TerreCuite, (Color)Pal.C[7]);
            Tower(208, 128, 60, 40, Pal.Ocre, (Color)Pal.C[8]);
            Palm(22, 130, (Color)Pal.C[8], Pal.Turquoise);
            Palm(288, 132, (Color)Pal.C[8], Pal.Turquoise);
            for (int i = 0; i < 3; i++)   // fumées des foyers
            {
                float y = 60 - Mathf.Repeat(t * 10 + i * 12, 40);
                Gfx.Rect(110 + i * 70 + Mathf.Sin(t + i) * 2, y, 4, 4, Pal.A(Pal.Blanc, 0.4f * (y - 20) / 40f));
            }
        }

        static void Source(float t, bool flow)
        {
            Sky(Pal.Ocre, Pal.Sable);
            Gfx.Rect(0, 60, W, 70, Pal.TerreCuite);     // mur du ksar
            for (float x = 0; x < W; x += 8) Gfx.Rect(x, 56, 4, 4, Pal.TerreCuite);
            Ground(Pal.Sable, 126);
            // bassin de pierre
            float bx = 100, bw = 120, by = 96, bh = 30;
            Gfx.Rect(bx - 6, by - 4, bw + 12, bh + 10, Pal.Pierre);
            Gfx.Rect(bx, by, bw, bh, (Color)Pal.C[7]);
            float level = flow ? Mathf.Lerp(0.1f, 1f, t / 3f) : Mathf.Lerp(1f, 0.12f, t / 4.5f);
            level = Mathf.Clamp01(level);
            float wy = by + bh * (1 - level);
            Gfx.Rect(bx, wy, bw, by + bh - wy, Pal.Turquoise);
            Gfx.Rect(bx, wy, bw, 2, Pal.Ecume);
            Gfx.Rect(W / 2 - 4, 60, 8, 36, Pal.Pierre);  // colonne
            if (flow)
            {
                for (int i = 0; i < 14; i++)   // jet d'eau
                {
                    float ph = Mathf.Repeat(t * 1.6f + i / 14f, 1f);
                    float x = W / 2 + Mathf.Sin(i * 1.7f) * ph * 26, y = 58 - Mathf.Sin(ph * Mathf.PI) * 30;
                    Gfx.Rect(x, y, 2, 2, Pal.Ecume);
                }
            }
            else
            {
                float drip = Mathf.Repeat(t, 1.4f);
                if (level > 0.3f && drip < 0.6f) Gfx.Rect(W / 2 - 1, 64 + drip * 50, 2, 3, Pal.Ecume);
                if (level < 0.4f)   // fissures
                {
                    Gfx.Rect(bx + 20, by + bh - 8, 14, 1, Pal.Nuit); Gfx.Rect(bx + 33, by + bh - 7, 1, 6, Pal.Nuit);
                    Gfx.Rect(bx + 80, by + bh - 5, 18, 1, Pal.Nuit);
                }
            }
        }

        static void TiziriPortrait(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[2]);
            Stars(t, 12, 0.7f);
            Circle(W / 2, 70, 46 + Mathf.Sin(t * 1.5f) * 2, Pal.A(Pal.Ciel, 0.16f));
            Circle(W / 2, 70, 30, Pal.A(Pal.Ciel, 0.12f));
            Ground((Color)Pal.C[7], 138);
            Sprite("hero_base", "idle_down", t, W / 2, 144, 2, Color.white);
            Gfx.TextCenter("ⵜⵉⵣⵉⵔⵉ", W / 2, 4, Pal.A(Pal.Ecume, Mathf.Clamp01(t)), "font_tifinagh", false);
        }

        static void Moon(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[1]);
            Stars(t, 13, 0.9f);
            float cy = Mathf.Lerp(120, 52, Mathf.Clamp01(t / 3.5f));
            Circle(W / 2, cy, 34, Pal.A(Pal.Ciel, 0.15f));
            Circle(W / 2, cy, 26, Pal.Blanc);
            Circle(W / 2 - 8, cy - 6, 5, Pal.A(Pal.Pierre, 0.35f));
            Circle(W / 2 + 9, cy + 8, 4, Pal.A(Pal.Pierre, 0.35f));
            Mountains((Color)Pal.C[1], 128, 18, 26, 30);
            Ground(Pal.Nuit, 136);
            Sprite("hero_base", "idle_up", t, W / 2, 146, 1, Color.white);
        }

        static void Thamin(float t)
        {
            Sky(Pal.Ocre, Pal.Sable);
            Mountains((Color)Pal.C[8], 96, 26, 34, 50);
            Ground(Pal.Sable, 128);
            Tower(10, 128, 50, 54, Pal.TerreCuite, (Color)Pal.C[7]);
            Sprite("npc_thamin", "idle", t, 110, 140, 1, Color.white);
            float hx = Mathf.Lerp(300, 168, Mathf.Clamp01(t / 2.4f));
            bool walking = t < 2.4f;
            Sprite("hero_base", walking ? "walk_left" : "idle_left", t, hx, 140, 1, Color.white);
            if (!walking && Mathf.Repeat(t, 1.2f) < 0.8f) Gfx.Text("…", 104, 78, Pal.Nuit, "font_main", false);
        }

        static void Depart(float t)
        {
            Sky((Color)Pal.C[11], Pal.Or);
            Circle(240, 112 - Mathf.Min(t * 8, 50), 18, Pal.A(Pal.Blanc, 0.9f));
            Mountains((Color)Pal.C[7], 98, 44, 37, t * 10);
            Mountains((Color)Pal.C[8], 118, 28, 23, t * 22);
            Dunes(Pal.TerreCuite, 132, 6, 40, t * 40);
            Dunes(Pal.Ocre, 143, 4, 31, t * 60);
            Sprite("hero_base", "walk_right", t, W / 2 - 20, 142, 1, Color.white);
        }

        static void Antee(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[7]);
            Ground((Color)Pal.C[7], 132);
            Sprite("boss_antee", "death", t, W / 2, 144, 1, Color.white);
            var rnd = new System.Random(21);
            for (int i = 0; i < 40; i++)   // pluie d'argile
            {
                float x = rnd.Next(W), y = (rnd.Next(H) + t * (60 + rnd.Next(60))) % H;
                Gfx.Rect(x, y, 2, 3, Pal.A(Pal.TerreCuite, 0.9f));
            }
        }

        static void Relics(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[1]);
            Stars(t, 15, 1f);
            Ground((Color)Pal.C[7], 134);
            float r = Mathf.Lerp(90, 30, Mathf.Clamp01(t / 4f));
            for (int i = 0; i < 4; i++)
            {
                float ang = t * (0.6f + t * 0.15f) + i * Mathf.PI / 2f;
                float cx = W / 2 + Mathf.Cos(ang) * r, cy = 76 + Mathf.Sin(ang) * r * 0.4f;
                Circle(cx, cy - 22, 16, Pal.A(Pal.Or, 0.2f));
                Sprite("relics", RelicAnims[i], t, cx, cy, 1, Color.white);
            }
            Sprite("hero_base", "idle_down", t, W / 2, 144, 1, Color.white);
        }

        static void Sceptre(float t)
        {
            Sky((Color)Pal.C[11], Pal.Or);
            for (int i = 0; i < 12; i++)
            {
                float a = 0.12f + 0.1f * Mathf.Sin(t * 3 + i);
                float w = 6 + i % 3 * 4;
                Gfx.Rect(W / 2 - w / 2 + (i - 6) * 26, 0, w, H, Pal.A(Pal.Blanc, a));
            }
            Circle(W / 2, 72, 40 + Mathf.Sin(t * 4) * 3, Pal.A(Pal.Blanc, 0.25f));
            Sprite("relics", "sceptre", t, W / 2, 124, 2, Color.white);
            var rnd = new System.Random(8);
            for (int i = 0; i < 24; i++)
            {
                float ang = rnd.Next(628) / 100f + t, d = Mathf.Repeat(rnd.Next(60) + t * 30, 80);
                Gfx.Rect(W / 2 + Mathf.Cos(ang) * d, 72 + Mathf.Sin(ang) * d * 0.6f, 2, 2, Pal.Blanc);
            }
        }

        static void Terrace(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[2]);
            Stars(t, 17, 0.8f);
            Circle(250, 34, 14, Pal.Blanc);
            Gfx.Rect(0, 112, W, 38, (Color)Pal.C[8]);              // toit du ksar
            for (float x = 0; x < W; x += 8) Gfx.Rect(x, 106, 4, 6, (Color)Pal.C[8]);
            Sprite("hero_base", "idle_up", t, W / 2, 114, 1, Color.white);
        }

        static void OasisMoon(float t)
        {
            Sky(Pal.Nuit, (Color)Pal.C[1]);
            Stars(t, 19, 0.6f);
            Circle(W / 2, 30, 13, Pal.Blanc);
            Ground((Color)Pal.C[4], 96);
            Gfx.Rect(0, 96, W, 40, (Color)Pal.C[2]);                // eau
            for (int i = 0; i < 8; i++)                      // reflet qui ondule
            {
                float w = 26 - i * 2 + Mathf.Sin(t * 3 + i) * 4;
                Gfx.Rect(W / 2 - w / 2, 100 + i * 4, w, 2, Pal.A(Pal.Blanc, 0.6f - i * 0.06f));
            }
            Ground((Color)Pal.C[7], 136);
            Palm(40, 136, Pal.Nuit, (Color)Pal.C[4]); Palm(78, 138, Pal.Nuit, (Color)Pal.C[4]);
            Palm(250, 137, Pal.Nuit, (Color)Pal.C[4]); Palm(286, 136, Pal.Nuit, (Color)Pal.C[4]);
        }
    }
}
