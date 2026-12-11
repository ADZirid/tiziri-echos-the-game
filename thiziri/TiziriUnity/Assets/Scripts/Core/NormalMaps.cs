// =============================================================================
//  NormalMaps.cs — normal maps générées à partir du pixel art (prompt 18.2 §4).
//
//  Pour donner du relief sous les lumières 2D (briques, pierres, troncs...),
//  on calcule une carte de hauteur par case de planche :
//    • la luminosité du pixel (les joints sombres sont « en creux ») ;
//    • un biseau près des bords transparents (silhouettes arrondies).
//  Un filtre de Sobel transforme cette hauteur en normales, encodées dans une
//  texture linéaire attachée au sprite comme texture secondaire « _NormalMap ».
//  Les cases sont traitées séparément (bouclage dans la case) : pas de couture
//  entre deux tuiles voisines dans l'atlas.
//  Rien n'est calculé hors URP : sans lumières 2D, les normales ne servent pas.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public static class NormalMaps
    {
        static readonly Dictionary<Texture2D, Texture2D> cache = new Dictionary<Texture2D, Texture2D>();

        /// <summary>Normales actives seulement avec le rendu URP (lumières 2D).</summary>
        public static bool Enabled { get { return HD2D.Active; } }

        /// <summary>
        /// Précalcule les normal maps (tuiles des 6 biomes + planches du monde) une par image, pendant l'écran
        /// titre : plus de petit gel au premier affichage d'une planche lors d'un changement de salle.
        /// </summary>
        public static System.Collections.IEnumerator WarmUp()
        {
            if (!Enabled) yield break;
            yield return null;
            foreach (var b in new[] { "village", "caves", "oasis", "atlas", "desert", "citadel", "corniche", "ahaggar" })
            {
                TileSets.Get(b);
                yield return null;
            }
            var names = new List<string>(Res.Index.Keys);
            foreach (var n in names)
            {
                if (n.StartsWith("ui_") || n.StartsWith("font") || n.StartsWith("tiles_") || n == "portraits") continue;
                try
                {
                    var sh = Res.GetSheet(n);
                    if (sh != null && sh.tex != null && sh.fw > 0 && sh.fh > 0) For(sh.tex, sh.fw, sh.fh, false);
                }
                catch (System.Exception ex) { Debug.LogWarning("[Tiziri] relief non précalculé pour " + n + " : " + ex.Message); }
                yield return null;
            }
        }

        /// <summary>Crée le sprite, avec sa normal map si le rendu HD-2D est actif.</summary>
        public static Sprite Create(Texture2D tex, Rect r, Vector2 pivot, int cellW, int cellH, bool tileable)
        {
            if (!Enabled) return Sprite.Create(tex, r, pivot, Res.PPU, 0, SpriteMeshType.FullRect);
            var n = For(tex, cellW, cellH, tileable);
            return Sprite.Create(tex, r, pivot, Res.PPU, 0, SpriteMeshType.FullRect, Vector4.zero, false,
                new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = n } });
        }

        /// <summary>Normal map d'une planche (mise en cache par texture).</summary>
        public static Texture2D For(Texture2D src, int cellW, int cellH, bool tileable, float strength = 2.2f)
        {
            Texture2D n;
            if (cache.TryGetValue(src, out n) && n != null) return n;
            n = Build(src, Mathf.Max(1, cellW), Mathf.Max(1, cellH), tileable, strength);
            cache[src] = n;
            return n;
        }

        static Texture2D Build(Texture2D src, int cw, int ch, bool tileable, float strength)
        {
            int w = src.width, h = src.height;
            var px = src.GetPixels32();
            var height = new float[w * h];
            var alpha = new bool[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                alpha[i] = px[i].a > 8;
                var c = px[i];
                height[i] = alpha[i] ? (0.30f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f : 0f;
            }

            // biseau : distance au bord transparent (jusqu'à 3 px), seulement pour les sprites découpés
            if (!tileable)
            {
                var bevel = new float[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (!alpha[i]) continue;
                        int d = 3;
                        for (int k = 1; k <= 3 && d == 3; k++)
                            if (!A(alpha, w, h, x + k, y) || !A(alpha, w, h, x - k, y) || !A(alpha, w, h, x, y + k) || !A(alpha, w, h, x, y - k)) d = k - 1;
                        bevel[i] = d / 3f;
                    }
                for (int i = 0; i < height.Length; i++) height[i] = height[i] * 0.45f + bevel[i] * 0.55f;
            }

            var outPx = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (!alpha[i]) { outPx[i] = new Color32(128, 128, 255, 255); continue; }
                    int cx0 = (x / cw) * cw, cy0 = (y / ch) * ch;   // la case qui contient le pixel
                    // Sobel 3×3, en restant dans la case
                    float tl = Hs(height, alpha, w, cx0, cy0, cw, ch, x - 1, y + 1, tileable, height[i]);
                    float t = Hs(height, alpha, w, cx0, cy0, cw, ch, x, y + 1, tileable, height[i]);
                    float tr = Hs(height, alpha, w, cx0, cy0, cw, ch, x + 1, y + 1, tileable, height[i]);
                    float l = Hs(height, alpha, w, cx0, cy0, cw, ch, x - 1, y, tileable, height[i]);
                    float r = Hs(height, alpha, w, cx0, cy0, cw, ch, x + 1, y, tileable, height[i]);
                    float bl = Hs(height, alpha, w, cx0, cy0, cw, ch, x - 1, y - 1, tileable, height[i]);
                    float b = Hs(height, alpha, w, cx0, cy0, cw, ch, x, y - 1, tileable, height[i]);
                    float br = Hs(height, alpha, w, cx0, cy0, cw, ch, x + 1, y - 1, tileable, height[i]);
                    float dx = (tr + 2 * r + br) - (tl + 2 * l + bl);
                    float dy = (tl + 2 * t + tr) - (bl + 2 * b + br);
                    var nrm = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    outPx[i] = new Color32((byte)((nrm.x * 0.5f + 0.5f) * 255), (byte)((nrm.y * 0.5f + 0.5f) * 255), (byte)((nrm.z * 0.5f + 0.5f) * 255), 255);
                }

            // texture linéaire RGBA, alpha = 1 : lisible par UnpackNormal en encodage RG comme AG
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = src.name + "_normales",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(outPx);
            tex.Apply(false, true);   // plus besoin de la copie CPU
            return tex;
        }

        static bool A(bool[] a, int w, int h, int x, int y) { return x >= 0 && y >= 0 && x < w && y < h && a[y * w + x]; }

        /// <summary>Hauteur d'un voisin, bouclée (tuiles) ou bornée (sprites) dans la case.</summary>
        static float Hs(float[] hgt, bool[] a, int w, int cx0, int cy0, int cw, int ch, int x, int y, bool wrap, float self)
        {
            int lx = x - cx0, ly = y - cy0;
            if (wrap) { lx = (lx + cw) % cw; ly = (ly + ch) % ch; }
            else if (lx < 0 || ly < 0 || lx >= cw || ly >= ch) return 0f;
            int i = (cy0 + ly) * w + cx0 + lx;
            if (i < 0 || i >= hgt.Length) return self;
            return a[i] ? hgt[i] : 0f;
        }
    }
}
