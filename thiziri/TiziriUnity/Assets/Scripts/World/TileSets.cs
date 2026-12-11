// =============================================================================
//  TileSets.cs — tilesets et Rule Tiles (prompt 17.1).
//
//  Pour chaque biome, on part de la planche tiles_<biome> (16 tuiles 32×32) et
//  on génère les tuiles de bord qui manquaient pour l'auto-tiling :
//    • eau  (~) : liseré d'écume et berge sombre, 16 combinaisons × 3 images ;
//    • chemin (:) : bords tramés qui se fondent dans le sol ;
//    • vide (X) : rebord de falaise.
//  Chaque terrain devient une RuleTile (paquet 2D Tilemap Extras) dont les 16
//  règles regardent les 4 voisins : la Tilemap choisit seule le bon bord.
//  Les ombres portées des murs sont des tuiles semi-transparentes sur un calque
//  à part. Tout est construit au lancement (aucun asset requis) ; l'outil
//  « Tiziri > Tilemaps » enregistre les mêmes tuiles en assets pour l'éditeur.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tiziri
{
    public class BiomeTiles
    {
        public string biome;
        public Texture2D atlas;
        public readonly List<Sprite> sprites = new List<Sprite>();
        public Tile[] slots = new Tile[16];                 // tuiles simples (index = case de la planche)
        public RuleTile water, path, gap;                   // terrains auto-raccordés
        public Tile[] shadows = new Tile[5];                // haut 5 px, gauche 4 px, haut+gauche, haut 8 px, haut 8 px+gauche
        public readonly Dictionary<string, TileBase> named = new Dictionary<string, TileBase>();
    }

    public static class TileSets
    {
        public const int T = 32, Cols = 8;
        // disposition de l'atlas généré (en lignes de 8 tuiles)
        public const int RowBase = 0, RowPath = 2, RowGap = 4, RowWater = 6, RowShadow = 12, Rows = 13;
        public const int N = 1, E = 2, S = 4, W = 8;        // masque : côté qui borde un AUTRE terrain

        static readonly Dictionary<string, BiomeTiles> cache = new Dictionary<string, BiomeTiles>();

        public static BiomeTiles Get(string biome)
        {
            BiomeTiles b;
            if (cache.TryGetValue(biome, out b)) return b;
            b = Build(biome);
            cache[biome] = b;
            return b;
        }

        // ------------------------------------------------------------------ atlas

        /// <summary>Atlas complet d'un biome (planche d'origine + bords générés + ombres).</summary>
        public static Texture2D BuildAtlas(string biome)
        {
            var srcTex = Res.Tex("tiles_" + biome);
            var src = srcTex.GetPixels32();
            int sw = srcTex.width, sh = srcTex.height;
            int w = Cols * T, h = Rows * T;
            var px = new Color32[w * h];

            System.Func<int, Color32[]> slot = s =>
            {
                var o = new Color32[T * T];
                int sx = (s % 8) * T, sy = sh - (s / 8 + 1) * T;
                for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) o[y * T + x] = src[(sy + y) * sw + sx + x];
                return o;
            };

            for (int s = 0; s < 16; s++) Put(px, w, h, s, slot(s));
            var floor = slot(0);
            var pathT = slot(3);
            var gapT = slot(9);
            for (int m = 0; m < 16; m++)
            {
                Put(px, w, h, RowPath * Cols + m, PathEdge(pathT, floor, m));
                Put(px, w, h, RowGap * Cols + m, GapEdge(gapT, m));
                for (int f = 0; f < 3; f++)
                    Put(px, w, h, (RowWater + f * 2) * Cols + m, WaterEdge(slot(6 + f), m));
            }
            Put(px, w, h, RowShadow * Cols + 0, Shadow(5, 0));
            Put(px, w, h, RowShadow * Cols + 1, Shadow(0, 4));
            Put(px, w, h, RowShadow * Cols + 2, Shadow(5, 4));
            Put(px, w, h, RowShadow * Cols + 3, Shadow(8, 0));
            Put(px, w, h, RowShadow * Cols + 4, Shadow(8, 4));

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "tiles_" + biome + "_auto";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>Copie une tuile à l'index i (0 = coin haut-gauche de l'atlas).</summary>
        static void Put(Color32[] px, int w, int h, int i, Color32[] t)
        {
            int ox = (i % Cols) * T, oy = h - (i / Cols + 1) * T;
            for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) px[(oy + y) * w + ox + x] = t[y * T + x];
        }

        // distance (en px) au bord concerné ; y = 0 en bas de la tuile
        static int Dist(int x, int y, int m)
        {
            int d = 99;
            if ((m & N) != 0) d = Mathf.Min(d, T - 1 - y);
            if ((m & S) != 0) d = Mathf.Min(d, y);
            if ((m & W) != 0) d = Mathf.Min(d, x);
            if ((m & E) != 0) d = Mathf.Min(d, T - 1 - x);
            return d;
        }

        static Color32[] WaterEdge(Color32[] water, int m)
        {
            var o = (Color32[])water.Clone();
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int d = Dist(x, y, m);
                    if (d == 0) o[y * T + x] = Pal.C[4];                                   // berge sombre
                    else if (d == 1) o[y * T + x] = Pal.C[6];                              // écume claire
                    else if (d == 2 && ((x + y) & 1) == 0) o[y * T + x] = Pal.C[6];        // écume tramée
                    else if (d == 3 && ((x * 3 + y) % 5) == 0) o[y * T + x] = Pal.C[15];   // éclats
                }
            return o;
        }

        static Color32[] PathEdge(Color32[] path, Color32[] floor, int m)
        {
            var o = (Color32[])path.Clone();
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int d = Dist(x, y, m);
                    int hsh = (x * 7 + y * 13) & 7;
                    bool useFloor = d == 0 || (d == 1 && hsh < 6) || (d == 2 && hsh < 3) || (d == 3 && hsh == 0);
                    if (useFloor) o[y * T + x] = floor[y * T + x];
                }
            return o;
        }

        static Color32[] GapEdge(Color32[] gap, int m)
        {
            var o = (Color32[])gap.Clone();
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int d = Dist(x, y, m);
                    if (d == 0) o[y * T + x] = Pal.C[14];
                    else if (d == 1) o[y * T + x] = Pal.C[7];
                }
            return o;
        }

        static Color32[] Shadow(int top, int left)
        {
            var o = new Color32[T * T];
            var c = Pal.C[0]; c.a = 110;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                    o[y * T + x] = (y >= T - top || x < left) ? c : new Color32(0, 0, 0, 0);
            return o;
        }

        // ------------------------------------------------------------------ tuiles

        static BiomeTiles Build(string biome)
        {
            var b = new BiomeTiles { biome = biome };
            b.atlas = BuildAtlas(biome);
            int h = b.atlas.height;
            for (int i = 0; i < Rows * Cols; i++)
            {
                var r = new Rect((i % Cols) * T, h - (i / Cols + 1) * T, T, T);
                var s = NormalMaps.Create(b.atlas, r, new Vector2(0.5f, 0.5f), T, T, true);   // briques et pierres en relief
                s.name = biome + "_" + i;
                b.sprites.Add(s);
            }
            for (int i = 0; i < 16; i++) b.slots[i] = MakeTile(b.sprites[i], biome + "_" + SlotName(i));
            for (int i = 0; i < 5; i++) b.shadows[i] = MakeTile(b.sprites[RowShadow * Cols + i], biome + "_ombre_" + i);

            b.path = MakeRule(biome + "_chemin", m => new[] { b.sprites[RowPath * Cols + m] }, 0);
            b.gap = MakeRule(biome + "_vide", m => new[] { b.sprites[RowGap * Cols + m] }, 0);
            b.water = MakeRule(biome + "_eau", m => new[] {
                b.sprites[RowWater * Cols + m], b.sprites[(RowWater + 2) * Cols + m], b.sprites[(RowWater + 4) * Cols + m] }, 1f / 0.45f);

            for (int i = 0; i < 16; i++) b.named[SlotName(i)] = b.slots[i];
            b.named["chemin"] = b.path; b.named["vide"] = b.gap; b.named["eau"] = b.water;
            return b;
        }

        public static string SlotName(int i)
        {
            switch (i)
            {
                case 0: return "sol"; case 1: return "sol_b"; case 2: return "sol_c"; case 3: return "chemin_plein";
                case 4: return "mur_haut"; case 5: return "mur2_haut"; case 6: return "eau_1"; case 7: return "eau_2";
                case 8: return "eau_3"; case 9: return "vide_plein"; case 10: return "pont"; case 11: return "tapis";
                case 12: return "piques"; case 13: return "dalle"; case 14: return "mur"; case 15: return "mur2";
            }
            return "t" + i;
        }

        static Tile MakeTile(Sprite s, string name)
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s; t.name = name;
            t.colliderType = Tile.ColliderType.None;
            return t;
        }

        static readonly Vector3Int[] Around = { new Vector3Int(0, 1, 0), new Vector3Int(1, 0, 0), new Vector3Int(0, -1, 0), new Vector3Int(-1, 0, 0) };

        /// <summary>RuleTile à 16 règles : pour chaque côté, « même terrain » ou « autre terrain ».</summary>
        public static RuleTile MakeRule(string name, System.Func<int, Sprite[]> spritesFor, float animSpeed)
        {
            var rt = ScriptableObject.CreateInstance<RuleTile>();
            rt.name = name;
            rt.m_DefaultSprite = spritesFor(15)[0];
            rt.m_DefaultColliderType = Tile.ColliderType.None;
            rt.m_TilingRules = new List<RuleTile.TilingRule>();
            // la tuile sans bord en premier : c'est la plus fréquente
            for (int k = 0; k < 16; k++)
            {
                int m = k;
                var rule = new RuleTile.TilingRule();
                rule.m_NeighborPositions = new List<Vector3Int>(Around);
                rule.m_Neighbors = new List<int>
                {
                    (m & N) != 0 ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                    (m & E) != 0 ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                    (m & S) != 0 ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                    (m & W) != 0 ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                };
                var sp = spritesFor(m);
                rule.m_Sprites = sp;
                rule.m_ColliderType = Tile.ColliderType.None;
                if (sp.Length > 1 && animSpeed > 0)
                {
                    rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Animation;
                    rule.m_MinAnimationSpeed = rule.m_MaxAnimationSpeed = animSpeed;   // images par seconde
                }
                else rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single;
                rt.m_TilingRules.Add(rule);
            }
            return rt;
        }

        // ------------------------------------------------------------------ salle → Tilemap

        /// <summary>Tuile de sol d'une case de salle (null = rien).</summary>
        public static TileBase GroundTile(BiomeTiles b, RoomDef r, int x, int y, int slot)
        {
            char c = r.At(x, y);
            if (c == '~') return b.water;
            if (c == ':') return b.path;
            if (c == 'X') return b.gap;
            if (slot < 0) return null;
            return b.slots[Mathf.Clamp(slot, 0, 15)];
        }

        /// <summary>Ombre portée d'une case (mur au-dessus / à gauche, bord des eaux et des vides).</summary>
        public static Tile ShadowTile(BiomeTiles b, RoomDef r, int x, int y)
        {
            char c = r.At(x, y), up = r.At(x, y - 1), left = r.At(x - 1, y);
            bool solid = WorldManager.IsSolidTile(c);
            bool wallUp = (up == '#' || up == '%') && !solid;
            bool wallLeft = (left == '#' || left == '%') && !solid;
            bool gapTop = (c == 'X') && up != c;
            int top = gapTop ? 8 : wallUp ? 5 : 0;
            if (top == 0 && !wallLeft) return null;
            if (top == 5) return wallLeft ? b.shadows[2] : b.shadows[0];
            if (top == 8) return wallLeft ? b.shadows[4] : b.shadows[3];
            return b.shadows[1];
        }
    }
}
