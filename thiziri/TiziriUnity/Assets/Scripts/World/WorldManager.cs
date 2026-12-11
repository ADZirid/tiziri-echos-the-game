// =============================================================================
//  WorldManager.cs — construit les salles à partir de world.json : fond « cuit »
//  dans une texture (tuiles 32x32), collisions fusionnées, décors triés en Y,
//  objets interactifs et ennemis. Gère les transitions entre salles (fondu),
//  les points de réapparition, les salles visitées (mini-carte) et l'obscurité.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tiziri
{
    public class WorldManager : MonoBehaviour
    {
        public static WorldManager I;
        public RoomDef room;
        public Transform roomRoot;
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<Interactable> objects = new List<Interactable>();
        public readonly List<Transform> lights = new List<Transform>();
        public readonly HashSet<string> visited = new HashSet<string>();
        public string respawnRoom;
        public Vector2 respawnPos = new Vector2(-1, -1);
        public bool transitioning;
        public string lastRegion = "";
        public BossBase boss;
        SpriteRenderer bg;
        Sprite[] bgFrames;
        float bgT;
        int bgF;
        static Dictionary<Color32, Color32> darker;

        void Awake() { I = this; }

        public void ResetAll()
        {
            visited.Clear();
            respawnRoom = DB.StartRoom;
            respawnPos = new Vector2(-1, -1);
            lastRegion = "";
        }

        public bool RoomCleared
        {
            get
            {
                foreach (var e in enemies) if (e != null && e.CountsAsAlive) return false;
                return true;
            }
        }

        public int W { get { return room != null ? room.width : 20; } }
        public int H { get { return room != null ? room.height : 11; } }

        // ------------------------------------------------------------------ coordonnées

        /// <summary>Centre d'une tuile (x depuis la gauche, y depuis le haut de la carte).</summary>
        public Vector2 TileCenter(float x, float y) { return new Vector2(x + 0.5f, H - 1 - y + 0.5f); }
        public Vector2 TileBottom(float x, float y) { return new Vector2(x + 0.5f, H - 1 - y); }

        public char TileAt(Vector2 p)
        {
            if (room == null) return '.';
            int x = Mathf.FloorToInt(p.x), y = H - 1 - Mathf.FloorToInt(p.y);
            return room.At(x, y);
        }

        public static bool IsSolidTile(char c) { return c == '#' || c == '%' || c == ' '; }
        public static bool IsGap(char c) { return c == '~' || c == 'X'; }

        // ------------------------------------------------------------------ chargement

        public void Clear()
        {
            if (roomRoot != null) Destroy(roomRoot.gameObject);
            roomRoot = null;
            enemies.Clear(); objects.Clear(); lights.Clear();
            boss = null;
            room = null;
        }

        /// <summary>Charge une salle. pos = tuile (x, y depuis le haut) ; (-1,-1) = point d'apparition.</summary>
        public void LoadRoom(string id, Vector2 pos, bool decorOnly)
        {
            RoomDef def;
            if (!DB.Rooms.TryGetValue(id, out def)) { Debug.LogError("[Tiziri] salle inconnue : " + id); return; }
            Clear();
            room = def;
            var go = new GameObject("Room_" + id);
            roomRoot = go.transform;
            if (UseTilemap) BuildTilemap(); else BuildBackground();
            BuildColliders();
            BuildProps();
            if (!decorOnly)
            {
                foreach (var o in room.objects) ObjectFactory.Spawn(o, this);
                visited.Add(id);
                if (PlayerController.I != null)
                {
                    Vector2 wp;
                    if (pos.x < 0) wp = FindSpawn();
                    else wp = TileCenter(pos.x, pos.y);
                    PlayerController.I.Teleport(wp);
                }
                AudioManager.I.PlayMusic(room.music);
                AudioManager.I.SetAmbient(room.ambient);
                if (room.region != lastRegion)
                {
                    lastRegion = room.region;
                    string rn;
                    if (DB.RegionNames.TryGetValue(room.region, out rn)) UIManager.I.RegionBanner(rn);
                }
                if (room.safe) { respawnRoom = id; respawnPos = pos; }
                if (!string.IsNullOrEmpty(room.name) && Game.I.State == GameState.Playing) { }
            }
            CameraController.I.SnapTo(PlayerController.I != null && !decorOnly ? (Vector2)PlayerController.I.transform.position : new Vector2(W / 2f, H / 2f));
            HD2D.OnRoomLoaded(this, roomRoot, decorOnly);
            HD2D.BuildWater(this, roomRoot);
            if (FX.I != null) FX.I.OnRoomLoaded(this, roomRoot);
            EchoWorld.Ensure();
            EchoWorld.I.OnRoomLoaded(this, roomRoot);
        }

        Vector2 FindSpawn()
        {
            foreach (var o in room.objects)
                if (J.S(o, "t") == "spawn") return TileCenter(J.I(o, "x"), J.I(o, "y"));
            return new Vector2(W / 2f, H / 2f);
        }

        // ------------------------------------------------------------------ fond

        static int Slot(RoomDef r, int x, int y)
        {
            char c = r.At(x, y);
            int h = (x * 73 + y * 151 + r.id.Length * 31) & 0xff;
            switch (c)
            {
                case '.': return h < 200 ? 0 : 1;
                case ',': return 1;
                case ';': return 2;
                case ':': return 3;
                case '#': { char b = r.At(x, y + 1); return (b == '#' || b == '%' || y + 1 >= r.height) ? 14 : 4; }
                case '%': { char b = r.At(x, y + 1); return (b == '#' || b == '%' || y + 1 >= r.height) ? 15 : 5; }
                case '~': return 6;
                case 'X': return 9;
                case '=': return 10;
                case 'r': return 11;
                case '!': return 12;
                case '_': return 13;
                case ' ': return -1;
                default: return h < 220 ? 0 : 2;   // sous les décors et objets
            }
        }

        static void BuildDarker()
        {
            if (darker != null) return;
            darker = new Dictionary<Color32, Color32>();
            int[] map = { 0, 0, 1, 2, 1, 4, 5, 0, 7, 8, 9, 0, 11, 9, 7, 14 };
            for (int i = 0; i < 16; i++) darker[Pal.C[i]] = Pal.C[map[i]];
        }

        static Color32 Dark(Color32 c)
        {
            Color32 d;
            c.a = 255;
            return darker.TryGetValue(c, out d) ? d : new Color32((byte)(c.r * 0.7f), (byte)(c.g * 0.7f), (byte)(c.b * 0.7f), 255);
        }

        /// <summary>Sol en Tilemap + Rule Tiles (prompt 17.1). Faux = ancien fond « cuit » en une image.</summary>
        public static bool UseTilemap = true;
        public Tilemap groundMap, shadowMap;

        void BuildTilemap()
        {
            var b = TileSets.Get(room.biome);
            var grid = new GameObject("Grid").AddComponent<Grid>();
            grid.transform.SetParent(roomRoot, false);
            grid.cellSize = Vector3.one;
            groundMap = MakeLayer(grid, "Sol", -1000);
            shadowMap = MakeLayer(grid, "Ombres", -999);
            int n = room.width * room.height;
            var pos = new Vector3Int[n];
            var tiles = new TileBase[n];
            var spos = new List<Vector3Int>();
            var stiles = new List<TileBase>();
            int i = 0;
            for (int ty = 0; ty < room.height; ty++)
                for (int tx = 0; tx < room.width; tx++, i++)
                {
                    var cell = new Vector3Int(tx, room.height - 1 - ty, 0);
                    pos[i] = cell;
                    tiles[i] = TileSets.GroundTile(b, room, tx, ty, Slot(room, tx, ty));
                    var sh = TileSets.ShadowTile(b, room, tx, ty);
                    if (sh != null) { spos.Add(cell); stiles.Add(sh); }
                }
            groundMap.SetTiles(pos, tiles);
            shadowMap.SetTiles(spos.ToArray(), stiles.ToArray());
            // les cases vides (hors salle) restent noires comme avant
            bgFrames = null; bg = null;
        }

        static Tilemap MakeLayer(Grid grid, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid.transform, false);
            var tm = go.AddComponent<Tilemap>();
            tm.tileAnchor = new Vector3(0.5f, 0.5f, 0);
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            tr.mode = TilemapRenderer.Mode.Chunk;
            return tm;
        }

        void BuildBackground()
        {
            BuildDarker();
            var ts = Res.Tex("tiles_" + room.biome);
            var src = ts.GetPixels32();
            int tw = ts.width, th = ts.height;
            int w = room.width * 32, h = room.height * 32;
            bool hasWater = false;
            foreach (var row in room.map) if (row.IndexOf('~') >= 0) { hasWater = true; break; }
            int frames = hasWater ? 3 : 1;
            bgFrames = new Sprite[frames];
            for (int f = 0; f < frames; f++)
            {
                var px = new Color32[w * h];
                for (int ty = 0; ty < room.height; ty++)
                    for (int tx = 0; tx < room.width; tx++)
                    {
                        int slot = Slot(room, tx, ty);
                        if (slot == 6) slot = 6 + f;
                        int ox = tx * 32, oy = (room.height - 1 - ty) * 32;   // origine bas-gauche de la tuile dans la texture
                        if (slot < 0)
                        {
                            for (int yy = 0; yy < 32; yy++) for (int xx = 0; xx < 32; xx++) px[(oy + yy) * w + ox + xx] = Pal.C[0];
                            continue;
                        }
                        int sx = (slot % 8) * 32, sy = th - (slot / 8 + 1) * 32;
                        for (int yy = 0; yy < 32; yy++)
                            for (int xx = 0; xx < 32; xx++)
                                px[(oy + yy) * w + ox + xx] = src[(sy + yy) * tw + sx + xx];
                        char c = room.At(tx, ty);
                        char up = room.At(tx, ty - 1);
                        char left = room.At(tx - 1, ty);
                        // ombres dures : sous les murs (soleil zénithal) et bord des eaux / vides
                        bool wallUp = (up == '#' || up == '%') && !IsSolidTile(c);
                        bool wallLeft = (left == '#' || left == '%') && !IsSolidTile(c);
                        if (wallUp || ((c == '~' || c == 'X') && up != c))
                            for (int yy = 32 - (c == 'X' ? 8 : 5); yy < 32; yy++)
                                for (int xx = 0; xx < 32; xx++) { int i = (oy + yy) * w + ox + xx; px[i] = Dark(px[i]); }
                        if (wallLeft)
                            for (int yy = 0; yy < 32; yy++)
                                for (int xx = 0; xx < 4; xx++) { int i = (oy + yy) * w + ox + xx; px[i] = Dark(px[i]); }
                    }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(px);
                tex.Apply(false, true);
                bgFrames[f] = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, Res.PPU, 0, SpriteMeshType.FullRect);
            }
            var bgo = new GameObject("Background");
            bgo.transform.SetParent(roomRoot, false);
            bg = bgo.AddComponent<SpriteRenderer>();
            bg.sprite = bgFrames[0];
            bg.sortingOrder = -1000;
        }

        float combatT;

        void Update()
        {
            // musique de combat quand des ennemis attaquent (avec un peu d'inertie)
            if (Game.Playing && room != null && boss == null && !room.safe)
            {
                if (Enemy.AnyAggro) combatT = 3f; else combatT -= Time.deltaTime;
                string want = combatT > 0 ? "combat" : room.music;
                if (AudioManager.I.CurrentMusic != want) AudioManager.I.PlayMusic(want, 1.2f);
            }
            if (bgFrames != null && bgFrames.Length > 1 && bg != null)
            {
                bgT += Time.deltaTime;
                if (bgT > 0.45f) { bgT = 0; bgF = (bgF + 1) % bgFrames.Length; bg.sprite = bgFrames[bgF]; }
            }
        }

        // ------------------------------------------------------------------ collisions

        void BuildColliders()
        {
            var walls = new GameObject("Walls");
            walls.transform.SetParent(roomRoot, false);
            walls.layer = 0;
            var gaps = new GameObject("Gaps");
            gaps.transform.SetParent(roomRoot, false);
            gaps.layer = 4;
            for (int y = 0; y < room.height; y++)
            {
                int run = -1; bool gapRun = false;
                for (int x = 0; x <= room.width; x++)
                {
                    char c = x < room.width ? room.At(x, y) : '.';
                    bool solid = IsSolidTile(c), gap = IsGap(c);
                    bool blocking = solid || gap;
                    if (run >= 0 && (!blocking || gap != gapRun))
                    {
                        AddBox(gapRun ? gaps : walls, run, x - 1, y);
                        run = -1;
                    }
                    if (blocking && run < 0) { run = x; gapRun = gap; }
                }
            }
            // bords de salle : bloqués s'il n'y a pas de sortie de ce côté
            float W0 = room.width, H0 = room.height;
            if (string.IsNullOrEmpty(room.w)) AddEdge(walls, new Vector2(0, 0), new Vector2(0, H0));
            if (string.IsNullOrEmpty(room.e)) AddEdge(walls, new Vector2(W0, 0), new Vector2(W0, H0));
            if (string.IsNullOrEmpty(room.n)) AddEdge(walls, new Vector2(0, H0), new Vector2(W0, H0));
            if (string.IsNullOrEmpty(room.s)) AddEdge(walls, new Vector2(0, 0), new Vector2(W0, 0));
        }

        void AddBox(GameObject go, int x0, int x1, int y)
        {
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(x1 - x0 + 1, 1);
            b.offset = new Vector2((x0 + x1 + 1) / 2f, H - 1 - y + 0.5f);
        }

        void AddEdge(GameObject go, Vector2 a, Vector2 b)
        {
            var e = go.AddComponent<EdgeCollider2D>();
            e.points = new[] { a, b };
        }

        // ------------------------------------------------------------------ décors

        void BuildProps()
        {
            var sh = Res.GetSheet("props_" + room.biome);
            for (int y = 0; y < room.height; y++)
                for (int x = 0; x < room.width; x++)
                {
                    char c = room.At(x, y);
                    int idx = "TYRJoP*?dD".IndexOf(c);
                    if (idx < 0 || c == '?') continue;
                    var go = new GameObject("Prop_" + c);
                    go.transform.SetParent(roomRoot, false);
                    go.transform.position = TileBottom(x, y);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sh.Index(idx);
                    if (c == '*')
                    {
                        var an = go.AddComponent<PropFlicker>();
                        an.a = sh.Index(6); an.b = sh.Index(7); an.sr = sr;
                        lights.Add(go.transform);
                    }
                    var col = go.AddComponent<BoxCollider2D>();
                    col.size = c == 'T' || c == 'Y' || c == 'P' || c == '*' ? new Vector2(0.4f, 0.35f) : new Vector2(0.8f, 0.5f);
                    col.offset = new Vector2(0, 0.25f);
                    if (c == 'J' || c == 'o')
                    {
                        var br = go.AddComponent<Breakable>();
                        br.Init(sr, c == 'J');
                    }
                }
        }

        // ------------------------------------------------------------------ transitions

        void LateUpdate()
        {
            if (room == null || transitioning || PlayerController.I == null || !Game.Playing) return;
            Vector2 p = PlayerController.I.transform.position;
            if (p.x < 0 && !string.IsNullOrEmpty(room.w)) Edge(room.w, 'w', p);
            else if (p.x > room.width && !string.IsNullOrEmpty(room.e)) Edge(room.e, 'e', p);
            else if (p.y > room.height && !string.IsNullOrEmpty(room.n)) Edge(room.n, 'n', p);
            else if (p.y < 0 && !string.IsNullOrEmpty(room.s)) Edge(room.s, 's', p);
        }

        void Edge(string target, char dir, Vector2 p)
        {
            RoomDef nr;
            if (!DB.Rooms.TryGetValue(target, out nr)) { Debug.LogWarning("[Tiziri] sortie vers salle inconnue : " + target); return; }
            float yTop = room.height - p.y;                     // distance depuis le haut
            Vector2 tile;
            switch (dir)
            {
                case 'w': tile = new Vector2(nr.width - 0.6f - 0.5f, Mathf.Clamp(yTop - 0.5f, 0, nr.height - 1)); break;
                case 'e': tile = new Vector2(0.1f, Mathf.Clamp(yTop - 0.5f, 0, nr.height - 1)); break;
                case 'n': tile = new Vector2(Mathf.Clamp(p.x - 0.5f, 0, nr.width - 1), nr.height - 1 - 0.1f); break;
                default: tile = new Vector2(Mathf.Clamp(p.x - 0.5f, 0, nr.width - 1), 0.1f); break;
            }
            Transition(target, tile);
        }

        public void Transition(string target, Vector2 tile, Action after = null)
        {
            if (transitioning) return;
            transitioning = true;
            if (Game.I != null && Game.I.HasWipe) { StartCoroutine(WipeTransition(target, tile, after)); return; }
            UIManager.I.FadeOut(0.18f, () =>
            {
                LoadRoom(target, tile, false);
                PlayerController.I.OnRoomChanged();
                transitioning = false;
                UIManager.I.FadeIn(0.22f, after);
                CheckRoomTriggers();
            });
        }

        /// <summary>Changement de salle avec le volet à motif berbère (prompt 15.2) : le HUD reste visible.</summary>
        System.Collections.IEnumerator WipeTransition(string target, Vector2 tile, Action after)
        {
            // motif : écume pour la Corniche, sable pour l'Ahaggar (en entrant ou en sortant), losanges sinon
            RoomDef nr; DB.Rooms.TryGetValue(target, out nr);
            string b0 = room != null ? room.biome : "", b1 = nr != null ? nr.biome : "";
            Game.I.wipeStyle = (b0 == "corniche" || b1 == "corniche") ? 2 : (b0 == "ahaggar" || b1 == "ahaggar") ? 1 : 0;
            float closeT = Game.I.wipeStyle != 0 ? 0.38f : 0.26f, openT = Game.I.wipeStyle != 0 ? 0.42f : 0.32f;
            for (float t = 0; t < closeT; t += Time.unscaledDeltaTime) { Game.I.wipe = Mathf.SmoothStep(0, 1, t / closeT); yield return null; }
            Game.I.wipe = 1f;
            LoadRoom(target, tile, false);
            PlayerController.I.OnRoomChanged();
            transitioning = false;
            CheckRoomTriggers();
            yield return null;
            for (float t = 0; t < openT; t += Time.unscaledDeltaTime) { Game.I.wipe = 1f - Mathf.SmoothStep(0, 1, t / openT); yield return null; }
            Game.I.wipe = 0f;
            if (after != null) after();
        }

        /// <summary>Déclencheurs à l'entrée : cinématique de boss, texte d'ambiance, etc.</summary>
        public void CheckRoomTriggers()
        {
            foreach (var o in objects)
            {
                var t = o as RoomTrigger;
                if (t != null) t.OnEnter();
            }
        }

        public void RevealSecrets()
        {
            int n = 0;
            foreach (var o in objects)
            {
                var s = o as SecretWall;
                if (s != null && !s.open) { s.Open(); n++; }
            }
            Game.Notify(n > 0 ? "Les osselets révèlent un passage caché !" : "Les osselets restent muets ici.");
        }

        public void RegisterEnemy(Enemy e) { enemies.Add(e); }
    }

    public class PropFlicker : MonoBehaviour
    {
        public Sprite a, b;
        public SpriteRenderer sr;
        float t;
        void Update()
        {
            t += Time.deltaTime;
            if (t > 0.18f) { t = 0; sr.sprite = sr.sprite == a ? b : a; }
        }
    }
}
