// =============================================================================
//  TiziriTilemapTools.cs — prompt 17.1 dans l'éditeur Unity.
//
//  Tiziri > Tilemaps > 1. Créer tilesets, Rule Tiles et palettes
//     Pour chaque biome : atlas PNG découpé en 32×32 (Assets/Sprites/Tilesets),
//     une Tile par case, une RuleTile par terrain auto-raccordé (eau, chemin,
//     vide) dans Assets/Tiles/<biome>, et une Tile Palette prête à l'emploi
//     (Window > 2D > Tile Palette).
//
//  Tiziri > Tilemaps > 2. Éditeur de salles
//     Ouvre une salle de world.json dans la scène (Grid + Tilemap) : on la
//     repeint au pinceau, au rectangle ou au pot de peinture de la Tile Palette,
//     puis « Enregistrer » réécrit la carte de la salle dans world.json.
//     Les décors et objets posés sur le sol (lettres T, J, o...) sont conservés.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tiziri.EditorTools
{
    public static class TiziriTilemapTools
    {
        public static readonly string[] Biomes = { "village", "caves", "oasis", "atlas", "desert", "citadel", "corniche", "ahaggar" };
        const string SpriteDir = "Assets/Sprites/Tilesets";
        public const string TileDir = "Assets/Tiles";

        [MenuItem("Tiziri/Tilemaps/1. Créer tilesets, Rule Tiles et palettes", false, 200)]
        public static void BuildAll()
        {
            try
            {
                Directory.CreateDirectory(SpriteDir);
                Directory.CreateDirectory(TileDir + "/Palettes");
                for (int i = 0; i < Biomes.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Tilesets Tiziri", Biomes[i], (float)i / Biomes.Length);
                    BuildBiome(Biomes[i]);
                }
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Tiziri] Tilesets, Rule Tiles et palettes créés dans " + TileDir + ". Ouvre Window > 2D > Tile Palette et choisis « Palette_<biome> ».");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static void BuildBiome(string biome)
        {
            // 1. atlas PNG + découpage en grille 32×32
            var atlas = TileSets.BuildAtlas(biome);
            string png = SpriteDir + "/tiles_" + biome + ".png";
            File.WriteAllBytes(png, atlas.EncodeToPNG());
            Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(png);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = Res.PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var old = new Dictionary<string, GUID>();
            foreach (var r in dp.GetSpriteRects()) old[r.name] = r.spriteID;
            var rects = new List<SpriteRect>();
            int T = TileSets.T, h = TileSets.Rows * T;
            for (int i = 0; i < TileSets.Rows * TileSets.Cols; i++)
            {
                string n = biome + "_" + i;
                GUID id;
                if (!old.TryGetValue(n, out id)) id = GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = n,
                    rect = new Rect((i % TileSets.Cols) * T, h - (i / TileSets.Cols + 1) * T, T, T),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = id,
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            ti.SaveAndReimport();
            var spr = new Dictionary<int, Sprite>();
            foreach (var s in AssetDatabase.LoadAllAssetsAtPath(png).OfType<Sprite>())
            {
                int k;
                if (int.TryParse(s.name.Substring(biome.Length + 1), out k)) spr[k] = s;
            }

            // 2. tuiles simples, ombres et Rule Tiles
            string dir = TileDir + "/" + biome;
            Directory.CreateDirectory(dir);
            var palette = new List<KeyValuePair<Vector3Int, TileBase>>();
            for (int i = 0; i < 16; i++)
            {
                var t = SaveTile(dir + "/" + TileSets.SlotName(i) + ".asset", spr[i]);
                palette.Add(new KeyValuePair<Vector3Int, TileBase>(new Vector3Int(i % 8, 3 - i / 8, 0), t));
            }
            for (int i = 0; i < 5; i++) SaveTile(dir + "/ombre_" + i + ".asset", spr[TileSets.RowShadow * TileSets.Cols + i]);

            var path = SaveRule(dir + "/chemin.asset", TileSets.MakeRule("chemin", m => new[] { spr[TileSets.RowPath * 8 + m] }, 0));
            var gap = SaveRule(dir + "/vide.asset", TileSets.MakeRule("vide", m => new[] { spr[TileSets.RowGap * 8 + m] }, 0));
            var water = SaveRule(dir + "/eau.asset", TileSets.MakeRule("eau", m => new[] {
                spr[TileSets.RowWater * 8 + m], spr[(TileSets.RowWater + 2) * 8 + m], spr[(TileSets.RowWater + 4) * 8 + m] }, 1f / 0.45f));
            palette.Add(new KeyValuePair<Vector3Int, TileBase>(new Vector3Int(0, 0, 0), path));
            palette.Add(new KeyValuePair<Vector3Int, TileBase>(new Vector3Int(1, 0, 0), water));
            palette.Add(new KeyValuePair<Vector3Int, TileBase>(new Vector3Int(2, 0, 0), gap));

            // 3. Tile Palette
            string palPath = TileDir + "/Palettes/Palette_" + biome + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<Object>(palPath) != null) AssetDatabase.DeleteAsset(palPath);
            var palGo = GridPaletteUtility.CreateNewPalette(TileDir + "/Palettes", "Palette_" + biome,
                GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Manual, Vector3.one, GridLayout.CellSwizzle.XYZ);
            string realPath = AssetDatabase.GetAssetPath(palGo);
            var root = PrefabUtility.LoadPrefabContents(realPath);
            var tm = root.GetComponentInChildren<Tilemap>();
            foreach (var kv in palette) tm.SetTile(kv.Key, kv.Value);
            PrefabUtility.SaveAsPrefabAsset(root, realPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static Tile SaveTile(string path, Sprite s)
        {
            var t = AssetDatabase.LoadAssetAtPath<Tile>(path);
            bool isNew = t == null;
            if (isNew) t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s;
            t.colliderType = Tile.ColliderType.None;
            if (isNew) AssetDatabase.CreateAsset(t, path); else EditorUtility.SetDirty(t);
            return t;
        }

        static RuleTile SaveRule(string path, RuleTile fresh)
        {
            var rt = AssetDatabase.LoadAssetAtPath<RuleTile>(path);
            if (rt == null) { AssetDatabase.CreateAsset(fresh, path); return fresh; }
            rt.m_DefaultSprite = fresh.m_DefaultSprite;
            rt.m_DefaultColliderType = fresh.m_DefaultColliderType;
            rt.m_TilingRules = fresh.m_TilingRules;
            EditorUtility.SetDirty(rt);
            Object.DestroyImmediate(fresh);
            return rt;
        }
    }

    // =========================================================================
    //  Éditeur de salles : world.json ⇄ Tilemap
    // =========================================================================
    public class TiziriRoomEditor : EditorWindow
    {
        const string WorldPath = "Assets/Resources/Data/world.json";
        string[] ids = new string[0];
        int sel;
        GameObject edited;
        string editedId;
        string[] editedMap;
        string editedBiome;

        [MenuItem("Tiziri/Tilemaps/2. Éditeur de salles", false, 201)]
        static void Open() { GetWindow<TiziriRoomEditor>("Salles Tiziri").Reload(); }

        void Reload()
        {
            var rooms = J.A(J.O(MiniJson.Parse(File.ReadAllText(WorldPath))), "rooms");
            ids = rooms.Select(r => J.S(J.O(r), "id")).Where(s => !string.IsNullOrEmpty(s)).ToArray();
        }

        void OnGUI()
        {
            if (ids.Length == 0) Reload();
            EditorGUILayout.HelpBox("1. Choisis une salle puis « Ouvrir dans la scène ».\n2. Peins avec Window > 2D > Tile Palette (palette du biome, cible : Sol).\n3. « Enregistrer dans world.json ». Les décors posés sur le sol sont conservés.", MessageType.Info);
            sel = EditorGUILayout.Popup("Salle", sel, ids);
            if (GUILayout.Button("Ouvrir dans la scène")) OpenRoom(ids[sel]);
            using (new EditorGUI.DisabledScope(edited == null))
            {
                if (GUILayout.Button("Enregistrer dans world.json")) Save();
                if (GUILayout.Button("Fermer la salle éditée")) { DestroyImmediate(edited); edited = null; }
            }
            if (edited != null) EditorGUILayout.LabelField("Salle ouverte : " + editedId + " (" + editedBiome + ")");
            GUILayout.Space(8);
            bool canTeleport = Application.isPlaying && WorldManager.I != null && PlayerController.I != null && Game.I != null
                               && Game.I.State == GameState.Playing && PlayerController.I.health.hp > 0;   // pas pendant un menu ou le game over
            using (new EditorGUI.DisabledScope(!canTeleport))
                if (GUILayout.Button("Téléporter Tiziri dans cette salle (mode Play)")) Teleport(ids[sel]);
            // outils de test des Échos (mode Play)
            using (new EditorGUI.DisabledScope(!canTeleport))
            {
                GUILayout.Space(4);
                EditorGUILayout.LabelField("Tests (mode Play)", EditorStyles.boldLabel);
                var boss = canTeleport ? WorldManager.I.boss : null;
                using (new EditorGUI.DisabledScope(boss == null || !boss.started || boss.dying))
                    if (GUILayout.Button("Gardien : passer à la phase 2")) boss.health.hp = Mathf.Max(1, boss.health.max / 2 - 1);
                if (GUILayout.Button(EchoWorld.IsNight ? "Ahaggar : faire venir le jour" : "Ahaggar : faire venir la nuit")) EchoWorld.DebugToggleNight();
                if (GUILayout.Button("Donner la lampe, l'équipement des Échos et 9 baraka"))
                    Game.I.RunActions(new System.Collections.Generic.List<string> { "give:lampe", "give:bouclier_corail", "give:amulette_nacre",
                                                                                    "give:gandoura_indigo", "give:takouba_ahaggar", "baraka:9" });
            }
        }

        /// <summary>Outil de test : envoie Tiziri sur une case libre proche du centre de la salle choisie.</summary>
        void Teleport(string id)
        {
            RoomDef r;
            if (!DB.Rooms.TryGetValue(id, out r)) return;
            int cx = r.width / 2, cy = r.height / 2;
            for (int rad = 0; rad < Mathf.Max(r.width, r.height); rad++)
                for (int dy = -rad; dy <= rad; dy++)
                    for (int dx = -rad; dx <= rad; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != rad) continue;
                        int x = cx + dx, y = cy + dy;
                        char c = r.At(x, y);
                        if (c == ' ' || c == '~' || c == 'X' || c == '!' || WorldManager.IsSolidTile(c)) continue;
                        WorldManager.I.Transition(id, new Vector2(x, y));
                        return;
                    }
        }

        Dictionary<string, object> FindRoom(string id)
        {
            var rooms = J.A(J.O(MiniJson.Parse(File.ReadAllText(WorldPath))), "rooms");
            return rooms.Select(J.O).FirstOrDefault(r => J.S(r, "id") == id);
        }

        void OpenRoom(string id)
        {
            var d = FindRoom(id);
            if (d == null) return;
            var def = RoomDef.From(d);
            string dir = TiziriTilemapTools.TileDir + "/" + def.biome;
            if (!Directory.Exists(dir)) TiziriTilemapTools.BuildAll();
            if (edited != null) DestroyImmediate(edited);
            edited = new GameObject("Salle éditée — " + id);
            var grid = edited.AddComponent<Grid>();
            var go = new GameObject("Sol");
            go.transform.SetParent(edited.transform, false);
            var tm = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>();
            for (int y = 0; y < def.height; y++)
                for (int x = 0; x < def.width; x++)
                {
                    var t = AssetFor(dir, def.At(x, y), x, y);
                    if (t != null) tm.SetTile(new Vector3Int(x, def.height - 1 - y, 0), t);
                }
            editedId = id; editedBiome = def.biome; editedMap = def.map;
            Selection.activeGameObject = go;
            SceneView.lastActiveSceneView?.FrameSelected();
            Undo.RegisterCreatedObjectUndo(edited, "Ouvrir la salle");
        }

        static TileBase AssetFor(string dir, char c, int x, int y)
        {
            string n;
            switch (c)
            {
                case ':': n = "chemin"; break;
                case '~': n = "eau"; break;
                case 'X': n = "vide"; break;
                case '#': n = "mur"; break;
                case '%': n = "mur2"; break;
                case '=': n = "pont"; break;
                case 'r': n = "tapis"; break;
                case '!': n = "piques"; break;
                case '_': n = "dalle"; break;
                case ',': n = "sol_b"; break;
                case ';': n = "sol_c"; break;
                case ' ': return null;
                default: n = "sol"; break;
            }
            return AssetDatabase.LoadAssetAtPath<TileBase>(dir + "/" + n + ".asset");
        }

        static char CharFor(string tileName, char original)
        {
            bool origFloor = !"#%~X:=r!_ ".Contains(original);
            switch (tileName)
            {
                case "chemin": case "chemin_plein": return ':';
                case "eau": case "eau_1": case "eau_2": case "eau_3": return '~';
                case "vide": case "vide_plein": return 'X';
                case "mur": case "mur_haut": return '#';
                case "mur2": case "mur2_haut": return '%';
                case "pont": return '=';
                case "tapis": return 'r';
                case "piques": return '!';
                case "dalle": return '_';
                case "sol": return origFloor && original != ',' && original != ';' ? original : '.';
                case "sol_b": return ',';
                case "sol_c": return ';';
            }
            return original;
        }

        void Save()
        {
            var tm = edited.GetComponentInChildren<Tilemap>();
            int h = editedMap.Length, w = editedMap.Max(r => r.Length);
            var lines = new string[h];
            for (int y = 0; y < h; y++)
            {
                var sb = new StringBuilder();
                for (int x = 0; x < w; x++)
                {
                    char orig = x < editedMap[y].Length ? editedMap[y][x] : ' ';
                    var t = tm.GetTile(new Vector3Int(x, h - 1 - y, 0));
                    sb.Append(t == null ? ' ' : CharFor(t.name, orig));
                }
                lines[y] = sb.ToString();
            }
            // remplacement ciblé du tableau "map" de la salle : le reste du fichier ne bouge pas
            string txt = File.ReadAllText(WorldPath);
            int idPos = txt.IndexOf("\"id\": \"" + editedId + "\"");
            int mapPos = idPos < 0 ? -1 : txt.IndexOf("\"map\"", idPos);
            int open = mapPos < 0 ? -1 : txt.IndexOf('[', mapPos);
            int close = open < 0 ? -1 : txt.IndexOf(']', open);
            if (close < 0) { Debug.LogError("[Tiziri] carte de " + editedId + " introuvable dans world.json"); return; }
            int ls = txt.LastIndexOf('\n', mapPos) + 1;
            string indent = txt.Substring(ls, mapPos - ls);
            var nb = new StringBuilder("[\n");
            for (int i = 0; i < lines.Length; i++)
                nb.Append(indent).Append(' ').Append('"').Append(lines[i]).Append('"').Append(i < lines.Length - 1 ? ",\n" : "\n");
            nb.Append(indent).Append(']');
            txt = txt.Substring(0, open) + nb + txt.Substring(close + 1);
            File.WriteAllText(WorldPath, txt);
            editedMap = lines;
            AssetDatabase.ImportAsset(WorldPath);
            Debug.Log("[Tiziri] salle " + editedId + " enregistrée dans world.json.");
        }
    }
}
