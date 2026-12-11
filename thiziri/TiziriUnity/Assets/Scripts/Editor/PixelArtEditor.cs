// =============================================================================
//  PixelArtEditor.cs — éditeur pixel art intégré à Unity (prompt 17.2).
//  Menu : Tiziri > Éditeur pixel art
//
//  • Toile 16, 32, 48 ou 64 px (32×32 par défaut, la taille d'une tuile).
//  • Palette amazighe du jeu (16 couleurs) + sélecteur de couleur libre.
//  • Outils : crayon, gomme, remplissage, pipette ; miroir horizontal optionnel
//    (pratique pour les motifs berbères symétriques).
//  • Annuler / rétablir, grille, zoom, fond en damier pour la transparence.
//  • Ouvrir une image existante, exporter en Sprite (PNG réglé : 32 px par
//    unité, filtre Point, sans compression) dans Assets/Sprites/Custom/.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tiziri.EditorTools
{
    public class PixelArtEditor : EditorWindow
    {
        enum Tool { Crayon, Gomme, Remplissage, Pipette }

        const string ExportDir = "Assets/Sprites/Custom";
        static readonly int[] Sizes = { 16, 32, 48, 64 };

        int size = 32;
        Color32[] px;
        Texture2D canvas, checker;
        Tool tool = Tool.Crayon;
        Color color = Pal.C[12];
        bool grid = true, mirror;
        int zoom = 14;
        string fileName = "nouvelle_tuile";
        readonly List<Color32[]> undo = new List<Color32[]>(), redo = new List<Color32[]>();
        bool stroke;
        Vector2 scroll;

        [MenuItem("Tiziri/Éditeur pixel art", false, 300)]
        static void Open()
        {
            var w = GetWindow<PixelArtEditor>("Pixel art");
            w.minSize = new Vector2(620, 560);
        }

        void OnEnable() { if (px == null) NewCanvas(size); }

        void NewCanvas(int s)
        {
            size = s;
            px = new Color32[s * s];
            undo.Clear(); redo.Clear();
            RefreshTexture();
        }

        void RefreshTexture()
        {
            if (canvas == null || canvas.width != size)
            {
                if (canvas != null) DestroyImmediate(canvas);
                canvas = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            }
            canvas.SetPixels32(px);
            canvas.Apply();
            if (checker == null)
            {
                checker = new Texture2D(2, 2) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
                var a = new Color(0.78f, 0.78f, 0.78f); var b = new Color(0.62f, 0.62f, 0.62f);
                checker.SetPixels(new[] { a, b, b, a }); checker.Apply();
            }
            Repaint();
        }

        void PushUndo() { undo.Add((Color32[])px.Clone()); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); }

        // ------------------------------------------------------------------ interface

        void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.BeginHorizontal();
            DrawSidePanel();
            DrawCanvas();
            EditorGUILayout.EndHorizontal();
            HandleShortcuts();
        }

        void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            int si = System.Array.IndexOf(Sizes, size);
            int ns = EditorGUILayout.Popup(si < 0 ? 1 : si, new[] { "16×16", "32×32", "48×48", "64×64" }, EditorStyles.toolbarPopup, GUILayout.Width(70));
            if (Sizes[ns] != size && EditorUtility.DisplayDialog("Nouvelle toile", "Effacer le dessin et passer en " + Sizes[ns] + "×" + Sizes[ns] + " ?", "Oui", "Non")) NewCanvas(Sizes[ns]);
            if (GUILayout.Button("Nouveau", EditorStyles.toolbarButton)) { PushUndo(); px = new Color32[size * size]; RefreshTexture(); }
            if (GUILayout.Button("Ouvrir…", EditorStyles.toolbarButton)) Load();
            GUILayout.Space(10);
            using (new EditorGUI.DisabledScope(undo.Count == 0)) if (GUILayout.Button("Annuler", EditorStyles.toolbarButton)) DoUndo();
            using (new EditorGUI.DisabledScope(redo.Count == 0)) if (GUILayout.Button("Rétablir", EditorStyles.toolbarButton)) DoRedo();
            GUILayout.FlexibleSpace();
            grid = GUILayout.Toggle(grid, "Grille", EditorStyles.toolbarButton);
            mirror = GUILayout.Toggle(mirror, "Miroir", EditorStyles.toolbarButton);
            GUILayout.Label("Zoom", GUILayout.Width(36));
            zoom = (int)GUILayout.HorizontalSlider(zoom, 4, 24, GUILayout.Width(90));
            EditorGUILayout.EndHorizontal();
        }

        void DrawSidePanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(170));
            EditorGUILayout.LabelField("Outil", EditorStyles.boldLabel);
            tool = (Tool)GUILayout.SelectionGrid((int)tool, new[] { "Crayon (B)", "Gomme (E)", "Remplir (G)", "Pipette (I)" }, 2);
            GUILayout.Space(8);
            EditorGUILayout.LabelField("Palette du jeu", EditorStyles.boldLabel);
            for (int r = 0; r < 4; r++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < 4; c++)
                {
                    Color pc = Pal.C[r * 4 + c];
                    var rect = GUILayoutUtility.GetRect(36, 28, GUILayout.Width(36));
                    EditorGUI.DrawRect(rect, pc);
                    if (Approx(pc, color)) { var o = new Rect(rect.x, rect.y, rect.width, 2); EditorGUI.DrawRect(o, Color.white); o.y = rect.yMax - 2; EditorGUI.DrawRect(o, Color.white); }
                    if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                    { color = pc; if (tool == Tool.Gomme || tool == Tool.Pipette) tool = Tool.Crayon; Event.current.Use(); }
                }
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.Space(4);
            color = EditorGUILayout.ColorField("Couleur libre", color);
            GUILayout.Space(10);
            EditorGUILayout.LabelField("Aperçu (taille réelle ×2)", EditorStyles.boldLabel);
            var prev = GUILayoutUtility.GetRect(size * 2, size * 2, GUILayout.Width(size * 2));
            GUI.DrawTextureWithTexCoords(prev, checker, new Rect(0, 0, size / 4f, size / 4f));
            GUI.DrawTexture(prev, canvas);
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField("Exporter", EditorStyles.boldLabel);
            fileName = EditorGUILayout.TextField("Nom", fileName);
            if (GUILayout.Button("Exporter en Sprite", GUILayout.Height(28))) Export();
            EditorGUILayout.LabelField(ExportDir + "/", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        void DrawCanvas()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            float s = size * zoom;
            var area = GUILayoutUtility.GetRect(s + 20, s + 20);
            var r = new Rect(area.x + 10, area.y + 10, s, s);
            GUI.DrawTextureWithTexCoords(r, checker, new Rect(0, 0, size / 2f, size / 2f));
            GUI.DrawTexture(r, canvas);
            if (grid && zoom >= 6)
            {
                var gc = new Color(0, 0, 0, 0.18f);
                for (int i = 0; i <= size; i++)
                {
                    var c = (i % 8 == 0) ? new Color(0, 0, 0, 0.4f) : gc;   // repères tous les 8 px
                    EditorGUI.DrawRect(new Rect(r.x + i * zoom, r.y, 1, s), c);
                    EditorGUI.DrawRect(new Rect(r.x, r.y + i * zoom, s, 1), c);
                }
            }
            var e = Event.current;
            if (r.Contains(e.mousePosition) && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && (e.button == 0 || e.button == 1))
            {
                int x = Mathf.FloorToInt((e.mousePosition.x - r.x) / zoom);
                int y = size - 1 - Mathf.FloorToInt((e.mousePosition.y - r.y) / zoom);   // y = 0 en bas (comme Texture2D)
                if (e.type == EventType.MouseDown) { PushUndo(); stroke = true; last = new Vector2Int(x, y); Apply(x, y, e.button == 1); }
                else if (stroke)
                {
                    // trait continu même si la souris va vite : on relie les deux positions (Bresenham)
                    Tool t = e.button == 1 ? Tool.Gomme : tool;
                    if (t == Tool.Crayon || t == Tool.Gomme) Line(last.x, last.y, x, y, e.button == 1);
                    else Apply(x, y, e.button == 1);
                    last = new Vector2Int(x, y);
                }
                e.Use();
            }
            if (e.type == EventType.MouseUp) stroke = false;
            EditorGUILayout.EndScrollView();
        }

        // ------------------------------------------------------------------ outils

        void Apply(int x, int y, bool rightClick)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            Tool t = rightClick ? Tool.Gomme : tool;
            switch (t)
            {
                case Tool.Crayon: Plot(x, y, color); break;
                case Tool.Gomme: Plot(x, y, new Color32(0, 0, 0, 0)); break;
                case Tool.Remplissage: Fill(x, y, color); if (mirror) Fill(size - 1 - x, y, color); break;
                case Tool.Pipette: color = px[y * size + x]; tool = Tool.Crayon; break;
            }
            RefreshTexture();
        }

        Vector2Int last;

        void Line(int x0, int y0, int x1, int y1, bool erase)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            var c = erase ? new Color32(0, 0, 0, 0) : (Color32)color;
            while (true)
            {
                if (x0 >= 0 && y0 >= 0 && x0 < size && y0 < size) Plot(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
            RefreshTexture();
        }

        void Plot(int x, int y, Color32 c)
        {
            px[y * size + x] = c;
            if (mirror) px[y * size + (size - 1 - x)] = c;
        }

        /// <summary>Remplissage par diffusion (4 voisins) de la zone de même couleur.</summary>
        void Fill(int x, int y, Color32 c)
        {
            var target = px[y * size + x];
            if (Same(target, c)) return;
            var stack = new Stack<Vector2Int>();
            stack.Push(new Vector2Int(x, y));
            while (stack.Count > 0)
            {
                var p = stack.Pop();
                if (p.x < 0 || p.y < 0 || p.x >= size || p.y >= size) continue;
                int i = p.y * size + p.x;
                if (!Same(px[i], target)) continue;
                px[i] = c;
                stack.Push(new Vector2Int(p.x + 1, p.y)); stack.Push(new Vector2Int(p.x - 1, p.y));
                stack.Push(new Vector2Int(p.x, p.y + 1)); stack.Push(new Vector2Int(p.x, p.y - 1));
            }
        }

        static bool Same(Color32 a, Color32 b) { return a.a == 0 && b.a == 0 || (a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a); }
        static bool Approx(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f; }

        void DoUndo() { if (undo.Count == 0) return; redo.Add(px); px = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); RefreshTexture(); }
        void DoRedo() { if (redo.Count == 0) return; undo.Add(px); px = redo[redo.Count - 1]; redo.RemoveAt(redo.Count - 1); RefreshTexture(); }

        void HandleShortcuts()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            bool ctrl = e.control || e.command;
            if (ctrl && e.keyCode == KeyCode.Z) { DoUndo(); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.Y) { DoRedo(); e.Use(); }
            else if (e.keyCode == KeyCode.B) { tool = Tool.Crayon; e.Use(); Repaint(); }
            else if (e.keyCode == KeyCode.E) { tool = Tool.Gomme; e.Use(); Repaint(); }
            else if (e.keyCode == KeyCode.G) { tool = Tool.Remplissage; e.Use(); Repaint(); }
            else if (e.keyCode == KeyCode.I) { tool = Tool.Pipette; e.Use(); Repaint(); }
        }

        // ------------------------------------------------------------------ fichiers

        void Load()
        {
            string p = EditorUtility.OpenFilePanel("Ouvrir une image", Application.dataPath, "png");
            if (string.IsNullOrEmpty(p)) return;
            var t = new Texture2D(2, 2);
            if (!t.LoadImage(File.ReadAllBytes(p))) return;
            int s = 64;
            foreach (int z in Sizes) if (t.width <= z && t.height <= z) { s = z; break; }
            NewCanvas(s);
            for (int y = 0; y < Mathf.Min(s, t.height); y++)
                for (int x = 0; x < Mathf.Min(s, t.width); x++)
                    px[y * s + x] = t.GetPixel(x, y);
            DestroyImmediate(t);
            fileName = Path.GetFileNameWithoutExtension(p);
            RefreshTexture();
        }

        void Export()
        {
            Directory.CreateDirectory(ExportDir);
            string safe = string.IsNullOrEmpty(fileName) ? "tuile" : string.Join("_", fileName.Split(Path.GetInvalidFileNameChars()));
            string path = ExportDir + "/" + safe + ".png";
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Exporter", safe + ".png existe déjà. Le remplacer ?", "Remplacer", "Annuler")) return;
            File.WriteAllBytes(path, canvas.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = Res.PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
            var spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            EditorGUIUtility.PingObject(spr);
            Debug.Log("[Tiziri] Sprite exporté : " + path);
        }
    }
}
