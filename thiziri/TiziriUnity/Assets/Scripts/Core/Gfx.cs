// =============================================================================
//  Gfx.cs — dessin de l'interface en pixel art sur une toile virtuelle 640x360,
//  agrandie à l'écran par un facteur entier (pixels nets, sans flou).
//  Police bitmap Latin (+ italique pour les termes amazighs) et Tifinagh.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    /// <summary>Palette maîtresse (16 couleurs) du style guide.</summary>
    public static class Pal
    {
        public static readonly Color32[] C = {
            H(0x1A1423), H(0x2E2A4F), H(0x3B4A8C), H(0x6F8FCF), H(0x1F6F6B), H(0x2FA79A), H(0x93E3CF), H(0x4A2620),
            H(0x8A4B2E), H(0xC27A45), H(0xE3AE6E), H(0x6E1A2A), H(0xB8333A), H(0xDDA63A), H(0x7D6B5D), H(0xF2E9D8) };
        public static Color Nuit { get { return C[0]; } }
        public static Color Indigo { get { return C[2]; } }
        public static Color Ciel { get { return C[3]; } }
        public static Color Turquoise { get { return C[5]; } }
        public static Color Ecume { get { return C[6]; } }
        public static Color TerreCuite { get { return C[8]; } }
        public static Color Ocre { get { return C[9]; } }
        public static Color Sable { get { return C[10]; } }
        public static Color Garance { get { return C[12]; } }
        public static Color Or { get { return C[13]; } }
        public static Color Pierre { get { return C[14]; } }
        public static Color Blanc { get { return C[15]; } }
        static Color32 H(int v) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); }
        public static Color A(Color c, float a) { c.a = a; return c; }
    }

    public class PixelFont
    {
        public Texture2D tex;
        public int cellh;
        public readonly Dictionary<char, int[]> glyphs = new Dictionary<char, int[]>();

        public PixelFont(string name)
        {
            tex = Res.Tex(name);
            var m = Res.Meta(name);
            cellh = J.I(m, "cellh", 14);
            foreach (var kv in J.D(m, "glyphs"))
            {
                var a = J.L(kv.Value);
                if (kv.Key.Length > 0 && a.Count >= 4)
                    glyphs[kv.Key[0]] = new[] { (int)(double)a[0], (int)(double)a[1], (int)(double)a[2], (int)(double)a[3] };
            }
            // Dans les planches, l'espace n'avance que de 3 px, à peine plus que l'écart entre deux lettres :
            // « est vide » se lisait « estvide ». On lui donne environ un tiers de la hauteur de ligne
            // (5 px pour les polices de 12-14 px, 9 px pour la grande).
            int[] sp;
            if (!name.Contains("tifinagh") && glyphs.TryGetValue(' ', out sp))   // les frises tifinagh gardent leur rythme
                glyphs[' '] = new[] { sp[0], sp[1], 0, Mathf.Max(sp[3], Mathf.CeilToInt(cellh * 0.35f)) };
        }

        public int Adv(char c)
        {
            int[] g;
            if (glyphs.TryGetValue(c, out g)) return g[3];
            if (glyphs.TryGetValue('?', out g)) return g[3];
            return 5;
        }
    }

    public static class Gfx
    {
        public const int W = 640, H = 360;            // interface : 640x360 virtuels (textes lisibles)
        // Taille du monde visible selon le zoom choisi (Paramètres > Affichage). Les trois tailles donnent
        // un agrandissement entier en 1080p (x6, x5, x4) : le pixel art reste net quel que soit le zoom.
        static readonly int[] ZoomW = { 320, 384, 480 }, ZoomH = { 180, 216, 270 };
        public static readonly string[] ZoomNames = { "proche", "moyen", "large" };
        static int ZoomIndex { get { return Mathf.Clamp(Settings.Zoom, 0, ZoomW.Length - 1); } }
        public static int WorldW { get { return ZoomW[ZoomIndex]; } }
        public static int WorldH { get { return ZoomH[ZoomIndex]; } }
        /// <summary>Image du monde rendue avec 1 pixel de marge de chaque côté (ex. 322x182) : la caméra reste
        /// calée sur la grille et l'image est décalée d'une fraction de pixel à l'affichage (défilement fluide).</summary>
        public static int WorldRTW { get { return WorldW + 2; } }
        public static int WorldRTH { get { return WorldH + 2; } }
        public static float Scale = 1;            // échelle uniforme (= ScaleY), utilisée pour les tailles
        public static float ScaleX = 1, ScaleY = 1;
        public static Vector2 Offset;
        static readonly Dictionary<string, PixelFont> fonts = new Dictionary<string, PixelFont>();

        public static PixelFont Font(string n)
        {
            PixelFont f;
            if (!fonts.TryGetValue(n, out f)) { f = new PixelFont(n); fonts[n] = f; }
            return f;
        }

        /// <summary>
        /// Calcule l'agrandissement de l'image 640x360 selon le mode choisi :
        /// Remplir = le plus grand possible en gardant les proportions (bandes noires
        /// seulement si l'écran n'est pas en 16:9) ; Pixels nets = multiple entier
        /// (pixels parfaitement réguliers, mais bordures) ; Étirer = tout l'écran.
        /// </summary>
        public static void ComputeScale()
        {
            float sw = Screen.width, sh = Screen.height;
            float s = Mathf.Min(sw / W, sh / H);
            switch (Settings.ScaleMode)
            {
                case 1: ScaleX = ScaleY = s >= 1 ? Mathf.Floor(s) : s; break;
                case 2: ScaleX = sw / W; ScaleY = sh / H; break;
                default: ScaleX = ScaleY = s; break;
            }
            Scale = ScaleY;
            Offset = new Vector2(Mathf.Round((sw - W * ScaleX) / 2f), Mathf.Round((sh - H * ScaleY) / 2f));
        }

        public static void Begin()
        {
            ComputeScale();
            GUI.matrix = Matrix4x4.TRS(new Vector3(Offset.x, Offset.y, 0), Quaternion.identity, new Vector3(ScaleX, ScaleY, 1));
            GUI.color = Color.white;
        }

        public static void End()
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
        }

        public static void Rect(float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), w, h), Res.White);
            GUI.color = Color.white;
        }

        public static void Frame(float x, float y, float w, float h, Color c)
        {
            Rect(x, y, w, 1, c); Rect(x, y + h - 1, w, 1, c); Rect(x, y, 1, h, c); Rect(x + w - 1, y, 1, h, c);
        }

        public static void Tex(Texture t, float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), w, h), t);
            GUI.color = Color.white;
        }

        /// <summary>Dessine une case de planche à (x,y) = coin haut-gauche, échelle entière.</summary>
        public static void Cell(Sheet sh, int col, int row, float x, float y, Color c, bool flip = false, int scale = 1)
        {
            var uv = sh.UV(col, row);
            if (flip) { uv.x += uv.width; uv.width = -uv.width; }
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(x), Mathf.Round(y), sh.fw * scale, sh.fh * scale), sh.tex, uv);
            GUI.color = Color.white;
        }

        public static void CellIndex(Sheet sh, int i, float x, float y, Color c, int scale = 1)
        {
            Cell(sh, i % sh.cols, i / sh.cols, x, y, c, false, scale);
        }

        public static void SpriteAt(Sprite s, float x, float y, Color c, int scale = 1)
        {
            if (s == null) return;
            var t = s.texture;
            var r = s.textureRect;
            var uv = new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height);
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(x), Mathf.Round(y), r.width * scale, r.height * scale), t, uv);
            GUI.color = Color.white;
        }

        public static void Icon(string id, float x, float y, Color c, int size = 32)
        {
            var s = Res.Icon(id);
            if (s == null) return;
            int sc = Mathf.Max(1, size / Mathf.Max(1, (int)s.textureRect.width));
            float off = (size - s.textureRect.width * sc) / 2f;
            SpriteAt(s, x + off, y + off, c, sc);
        }

        /// <summary>Cadre 9 parties (texture carrée, bordure en pixels).</summary>
        static readonly Dictionary<Texture2D, Color> centerColors = new Dictionary<Texture2D, Color>();

        /// <summary>Couleur du pixel central d'une texture (fond d'un cadre 9-slice).</summary>
        static Color CenterColor(Texture2D t)
        {
            Color col;
            if (centerColors.TryGetValue(t, out col)) return col;
            col = Color.clear;
            try
            {
                // couleur la plus fréquente du quart central (les motifs décoratifs sont minoritaires)
                var px = t.GetPixels32();
                var count = new Dictionary<int, int>();
                int best = 0, bestKey = 0;
                for (int yy = t.height / 4; yy < t.height * 3 / 4; yy++)
                    for (int xx = t.width / 4; xx < t.width * 3 / 4; xx++)
                    {
                        var p = px[yy * t.width + xx];
                        if (p.a < 128) continue;
                        int k = (p.r << 16) | (p.g << 8) | p.b, n;
                        count.TryGetValue(k, out n); n++; count[k] = n;
                        if (n > best) { best = n; bestKey = k; }
                    }
                if (best > 0) col = new Color32((byte)(bestKey >> 16), (byte)(bestKey >> 8), (byte)bestKey, 255);
            }
            catch { }
            centerColors[t] = col;
            return col;
        }

        public static void Nine(string texName, float x, float y, float w, float h, Color c)
        {
            var t = Res.Tex(texName);
            int b = J.I(Res.Meta(texName), "nine", 6);
            float tw = t.width, th = t.height;
            x = Mathf.Round(x); y = Mathf.Round(y); w = Mathf.Round(w); h = Mathf.Round(h);
            GUI.color = c;
            float[] xs = { x, x + b, x + w - b, x + w };
            float[] ys = { y, y + b, y + h - b, y + h };
            float[] us = { 0, b / tw, 1 - b / tw, 1 };
            float[] vs = { 1, 1 - b / th, b / th, 0 };
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    if (i == 1 && k == 1) continue;   // le centre est carrelé plus bas
                    var r = new Rect(xs[i], ys[k], xs[i + 1] - xs[i], ys[k + 1] - ys[k]);
                    if (r.width <= 0 || r.height <= 0) continue;
                    var uv = new Rect(us[i], vs[k + 1], us[i + 1] - us[i], vs[k] - vs[k + 1]);
                    GUI.DrawTextureWithTexCoords(r, t, uv);
                }
            // Centre : répété à l'échelle 1 (un motif étiré deviendrait des traits flous).
            // Un aplat de la couleur de fond est posé dessous : à une échelle non entière,
            // l'arrondi des tuiles peut laisser des interstices d'un pixel.
            float cw = tw - 2 * b, ch = th - 2 * b;
            if (cw > 0 && ch > 0 && w > 2 * b && h > 2 * b)
            {
                GUI.DrawTexture(new Rect(x + b, y + b, w - 2 * b, h - 2 * b), Res.White, ScaleMode.StretchToFill, true, 0, c * CenterColor(t), 0, 0);
            }
            if (cw > 0 && ch > 0)
                for (float py = y + b; py < y + h - b; py += ch)
                    for (float px = x + b; px < x + w - b; px += cw)
                    {
                        float rw = Mathf.Min(cw, x + w - b - px), rh = Mathf.Min(ch, y + h - b - py);
                        // échantillonnage décalé d'un demi-texel : à une échelle non entière, le bord
                        // d'une tuile ne doit pas attraper un pixel du cadre voisin (traits sombres)
                        float iw = Mathf.Max(0.5f, rw - 1f), ih = Mathf.Max(0.5f, rh - 1f);
                        var uv = new Rect((b + 0.5f) / tw, (th - b - rh + 0.5f) / th, iw / tw, ih / th);
                        GUI.DrawTextureWithTexCoords(new Rect(px, py, rw, rh), t, uv);
                    }
            GUI.color = Color.white;
        }

        // ------------------------------------------------------------------ texte

        /// <summary>Lettre tifinagh absente d'une police latine : on la prend dans la police tifinagh de taille voisine.</summary>
        static PixelFont Pick(PixelFont f, char ch, string font)
        {
            if (ch < '\u2D30' || ch > '\u2D7F' || f.glyphs.ContainsKey(ch)) return f;
            return Font(font == "font_big" ? "font_tifinagh_big" : "font_tifinagh");
        }

        /// <summary>Largeur en pixels (le balisage *…* bascule en italique).</summary>
        public static int Width(string s, string font = "font_main")
        {
            var f = Font(font); var fi = font == "font_main" ? Font("font_italic") : f;
            int w = 0, best = 0; bool it = false;
            foreach (char ch in s)
            {
                if (ch == '*') { it = !it; continue; }
                if (ch == '\n' || ch == '|') { best = Mathf.Max(best, w); w = 0; continue; }
                w += Pick(it ? fi : f, ch, font).Adv(ch);
            }
            return Mathf.Max(best, w);
        }

        /// <summary>Écrit un texte. Retourne la largeur. '*' = italique doré (termes amazighs).</summary>
        public static int Text(string s, float x, float y, Color c, string font = "font_main", bool shadow = true, int maxChars = -1)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            var f = Font(font);
            var fi = font == "font_main" ? Font("font_italic") : f;
            float cx = Mathf.Round(x), cy = Mathf.Round(y);
            bool it = false; int shown = 0;
            Color sh = Pal.A(Pal.Nuit, c.a * 0.85f);
            Color gold = Pal.A(c.r + c.g + c.b > 2.2f ? Pal.Or : Pal.Garance, c.a);
            foreach (char ch in s)
            {
                if (maxChars >= 0 && shown >= maxChars) break;
                if (ch == '*') { it = !it; continue; }
                if (ch == '\n' || ch == '|') { cx = Mathf.Round(x); cy += f.cellh; continue; }
                var ff = Pick(it ? fi : f, ch, font);
                int[] g;
                if (!ff.glyphs.TryGetValue(ch, out g) && !ff.glyphs.TryGetValue('?', out g)) { cx += 4; shown++; continue; }
                var t = ff.tex;
                var uv = new Rect((float)g[0] / t.width, (float)(t.height - g[1] - ff.cellh) / t.height, (float)g[2] / t.width, (float)ff.cellh / t.height);
                var r = new Rect(cx, cy, g[2], ff.cellh);
                if (g[2] > 0)
                {
                    if (shadow)
                    {
                        GUI.color = sh;
                        GUI.DrawTextureWithTexCoords(new Rect(cx + 1, cy + 1, g[2], ff.cellh), t, uv);
                    }
                    GUI.color = it ? gold : c;
                    GUI.DrawTextureWithTexCoords(r, t, uv);
                }
                cx += g[3];
                shown++;
            }
            GUI.color = Color.white;
            return (int)(cx - x);
        }

        public static void TextCenter(string s, float cx, float y, Color c, string font = "font_main", bool shadow = true)
        {
            Text(s, cx - Width(s, font) / 2f, y, c, font, shadow);
        }

        public static void TextRight(string s, float rx, float y, Color c, string font = "font_main", bool shadow = true)
        {
            Text(s, rx - Width(s, font), y, c, font, shadow);
        }

        /// <summary>Coupe un texte en lignes de largeur maximale (respecte '|' et '\n').</summary>
        public static List<string> Wrap(string s, int maxW, string font = "font_main")
        {
            var lines = new List<string>();
            if (s == null) return lines;
            foreach (var para in s.Replace('|', '\n').Split('\n'))
            {
                var words = para.Split(' ');
                string cur = "";
                bool itOpen = false;
                foreach (var w0 in words)
                {
                    string w = w0;
                    string test = cur.Length == 0 ? w : cur + " " + w;
                    if (Width(test, font) > maxW && cur.Length > 0)
                    {
                        if (itOpen) cur += "*";
                        lines.Add(cur);
                        cur = (itOpen ? "*" : "") + w;
                    }
                    else cur = test;
                    foreach (char ch in w) if (ch == '*') itOpen = !itOpen;
                }
                lines.Add(cur);
            }
            return lines;
        }

        public static int Count(string s)
        {
            int n = 0;
            foreach (char ch in s) if (ch != '*') n++;
            return n;
        }
    }
}
