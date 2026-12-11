// =============================================================================
//  Res.cs — chargement des ressources : images pixel art (PNG stockés en .bytes
//  pour éviter toute compression/filtrage à l'import), planches de sprites,
//  données JSON et sons. Tout est mis en cache.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class AnimInfo
    {
        public int row, count, loop;
        public float fps;
    }

    /// <summary>Planche de sprites découpée en cases régulières.</summary>
    public class Sheet
    {
        public string name;
        public Texture2D tex;
        public int fw, fh, cols, rows;
        public Vector2 pivot = new Vector2(0.5f, 0.5f);
        public Dictionary<string, AnimInfo> anims = new Dictionary<string, AnimInfo>();
        public Dictionary<string, int> names = new Dictionary<string, int>();
        readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

        /// <summary>Sprite de la case (col, row) — row 0 = ligne du haut de l'image.</summary>
        public Sprite Cell(int col, int row)
        {
            int key = row * 1000 + col;
            Sprite s;
            if (cache.TryGetValue(key, out s)) return s;
            var r = new Rect(col * fw, tex.height - (row + 1) * fh, fw, fh);
            s = NormalMaps.Create(tex, r, pivot, fw, fh, false);   // relief sous les lumières 2D
            s.name = name + "_" + col + "_" + row;
            cache[key] = s;
            return s;
        }

        public Sprite Index(int i) { return Cell(i % cols, i / cols); }

        public Sprite Named(string n)
        {
            int i;
            return names.TryGetValue(n, out i) ? Index(i) : null;
        }

        public bool HasAnim(string a) { return anims.ContainsKey(a); }

        public Sprite Frame(string anim, int f)
        {
            AnimInfo ai;
            if (!anims.TryGetValue(anim, out ai)) return Cell(0, 0);
            return Cell(Mathf.Clamp(f, 0, ai.count - 1), ai.row);
        }

        /// <summary>Rectangle UV (0..1) d'une case, pour le dessin IMGUI.</summary>
        public Rect UV(int col, int row)
        {
            return new Rect((float)(col * fw) / tex.width, (float)(tex.height - (row + 1) * fh) / tex.height,
                            (float)fw / tex.width, (float)fh / tex.height);
        }

        public Rect UVIndex(int i) { return UV(i % cols, i / cols); }
    }

    public static class Res
    {
        public const float PPU = 32f;   // 1 unité = 1 tuile de 32 px

        static Dictionary<string, object> index;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, object> data = new Dictionary<string, object>();
        static Texture2D white;

        public static Dictionary<string, object> Index
        {
            get
            {
                if (index == null)
                {
                    var ta = Resources.Load<TextAsset>("Art/art_index");
                    index = ta != null ? J.D(J.O(MiniJson.Parse(ta.text)), "sheets") : new Dictionary<string, object>();
                    if (ta == null) Debug.LogError("[Tiziri] art_index.json introuvable dans Resources/Art");
                }
                return index;
            }
        }

        public static Dictionary<string, object> Meta(string name) { return J.D(Index, name); }

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (textures.TryGetValue(name, out t)) return t;
            var ta = Resources.Load<TextAsset>("Art/" + name + ".png");
            t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            if (ta != null) t.LoadImage(ta.bytes, false);
            else Debug.LogWarning("[Tiziri] image manquante : " + name);
            t.filterMode = FilterMode.Point;
            t.name = name;
            textures[name] = t;
            return t;
        }

        public static Sheet GetSheet(string name)
        {
            Sheet s;
            if (sheets.TryGetValue(name, out s)) return s;
            var m = Meta(name);
            s = new Sheet();
            s.name = name;
            s.tex = Tex(name);
            s.fw = J.I(m, "fw", s.tex.width);
            s.fh = J.I(m, "fh", s.tex.height);
            s.cols = Mathf.Max(1, s.tex.width / s.fw);
            s.rows = Mathf.Max(1, s.tex.height / s.fh);
            var pv = J.A(m, "pivot");
            if (pv.Count == 2)
                s.pivot = new Vector2((float)(double)pv[0] / s.fw, (float)(double)pv[1] / s.fh);
            foreach (var kv in J.D(m, "anims"))
            {
                var a = J.L(kv.Value);
                if (a.Count >= 4)
                    s.anims[kv.Key] = new AnimInfo { row = (int)(double)a[0], count = (int)(double)a[1], fps = (float)(double)a[2], loop = (int)(double)a[3] };
            }
            foreach (var kv in J.D(m, "names"))
                s.names[kv.Key] = (int)(double)kv.Value;
            sheets[name] = s;
            return s;
        }

        public static Sprite Icon(string id)
        {
            var s = GetSheet("icons").Named(id);
            if (s != null) return s;
            s = GetSheet("resources").Named(id);
            if (s != null) return s;
            s = GetSheet("icons2").Named(id);       // récompenses des Échos
            if (s != null) return s;
            s = GetSheet("icons3").Named(id);       // matériaux du bestiaire
            if (s != null) return s;
            var rel = GetSheet("relics");
            if (rel.HasAnim(id)) return rel.Frame(id, 0);
            return GetSheet("icons").Index(0);
        }

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                    white.filterMode = FilterMode.Point;
                }
                return white;
            }
        }

        public static object Data(string name)
        {
            object o;
            if (data.TryGetValue(name, out o)) return o;
            var ta = Resources.Load<TextAsset>("Data/" + name);
            o = ta != null ? MiniJson.Parse(ta.text) : null;
            if (ta == null) Debug.LogError("[Tiziri] données manquantes : Data/" + name);
            data[name] = o;
            return o;
        }

        public static AudioClip Clip(string path)
        {
            AudioClip c;
            if (clips.TryGetValue(path, out c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + path);
            clips[path] = c;
            return c;
        }
    }
}
