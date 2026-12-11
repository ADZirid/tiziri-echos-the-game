// ============================================================================
//  TiziriBossRigs.cs — Tiziri > HD-2D > 5. Préparer les boss (PSB, Skinning
//  Editor, VFX Graph)
//
//  1. Ajoute le symbole TIZIRI_VFX (effets VFX Graph des boss).
//  2. Règle l'import des fichiers Resources/Bosses/boss_*.psb : mode personnage
//     « paper doll » (chaque calque suit son os sans déformation), mosaïque,
//     32 px par unité, filtrage point, texture lisible (normal maps).
//  3. Pose le squelette décrit par boss_*_rig.json (os, parents, positions) et
//     rattache chaque calque « os.pièce » à son os.
//
//  4. Écrit boss_*_layout.json (position des os et des calques dans le
//     document), que le jeu lit pour placer les pièces.
//
//  Ensuite, les os s'ajustent dans le Skinning Editor (Sprite Editor >
//  Skinning Editor) et le dessin se retouche dans le PSB ; « 6. Exporter le
//  plan des boss » met le plan à jour sans toucher au squelette. Relancer le
//  menu 5 remet le squelette d'origine.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.PSD;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace Tiziri.EditorTools
{
    public static class TiziriBossRigs
    {
        const string Folder = "Assets/Resources/Bosses";

        [Serializable] class RigBone { public string name; public int parent; public float x, y; public string part; public bool flip; }
        [Serializable] class RigLayer { public string layer, bone; public bool visible; }
        [Serializable] class Rig { public string boss; public float ppu; public int width, height; public RigBone[] bones; public RigLayer[] layers; }

        [MenuItem("Tiziri/HD-2D/5. Préparer les boss (PSB, Skinning Editor, VFX Graph)", false, 130)]
        public static void PrepareAll()
        {
            AddDefine("TIZIRI_VFX");
            var psbs = Directory.Exists(Folder) ? Directory.GetFiles(Folder, "boss_*.psb") : new string[0];
            int ok = 0;
            foreach (var f in psbs)
            {
                string path = f.Replace('\\', '/');
                try { if (Prepare(path)) ok++; }
                catch (Exception e) { Debug.LogError("[Tiziri] PSB " + path + " : " + e); }
            }
            Debug.Log("[Tiziri] Boss préparés : " + ok + " PSB sur " + psbs.Length + ". Symbole TIZIRI_VFX actif (effets VFX Graph).");
        }

        [MenuItem("Tiziri/HD-2D/6. Exporter le plan des boss (après le Skinning Editor)", false, 131)]
        public static void ExportAll()
        {
            var psbs = Directory.Exists(Folder) ? Directory.GetFiles(Folder, "boss_*.psb") : new string[0];
            foreach (var f in psbs) ExportLayout(f.Replace('\\', '/'));
            AssetDatabase.Refresh();
        }

        /// <summary>Plan lu par le jeu : os (position absolue dans le document, px) et coin bas gauche de chaque calque.</summary>
        static void ExportLayout(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as PSDImporter;
            if (imp == null) return;
            var dp = (ISpriteEditorDataProvider)imp;
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            var cdp = dp.GetDataProvider<ICharacterDataProvider>();
            if (cdp == null) return;
            var cd = cdp.GetCharacterData();
            var bones = cd.bones ?? new SpriteBone[0];
            var absPos = new Vector3[bones.Length];
            var absRot = new Quaternion[bones.Length];
            var done = new bool[bones.Length];
            Action<int> solve = null;
            solve = i =>
            {
                if (done[i]) return;
                int p = bones[i].parentId;
                if (p < 0 || p >= bones.Length) { absPos[i] = bones[i].position; absRot[i] = bones[i].rotation; }
                else { solve(p); absPos[i] = absPos[p] + absRot[p] * bones[i].position; absRot[i] = absRot[p] * bones[i].rotation; }
                done[i] = true;
            };
            var sb = new System.Text.StringBuilder();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sb.Append("{\n \"ppu\": ").Append(imp.spritePixelsPerUnit.ToString(inv)).Append(",\n \"bones\": [");
            for (int i = 0; i < bones.Length; i++)
            {
                solve(i);
                sb.Append(i == 0 ? "\n  " : ",\n  ").Append("{\"name\": \"").Append(bones[i].name).Append("\", \"x\": ")
                  .Append(absPos[i].x.ToString("0.###", inv)).Append(", \"y\": ").Append(absPos[i].y.ToString("0.###", inv)).Append("}");
            }
            sb.Append("\n ],\n \"pieces\": [");
            int n = 0;
            foreach (var part in cd.parts ?? new CharacterPart[0])
            {
                var r = rects.FirstOrDefault(x => x.spriteID.ToString() == part.spriteId);
                if (r == null) continue;
                sb.Append(n++ == 0 ? "\n  " : ",\n  ").Append("{\"name\": \"").Append(r.name).Append("\", \"x\": ")
                  .Append(part.spritePosition.x).Append(", \"y\": ").Append(part.spritePosition.y)
                  .Append(", \"w\": ").Append(part.spritePosition.width).Append(", \"h\": ").Append(part.spritePosition.height).Append("}");
            }
            sb.Append("\n ]\n}\n");
            string outPath = path.Replace(".psb", "_layout.json");
            File.WriteAllText(outPath, sb.ToString());
            AssetDatabase.ImportAsset(outPath);
            Debug.Log("[Tiziri] Plan exporté : " + Path.GetFileName(outPath) + " (" + bones.Length + " os, " + n + " calques).");
        }

        static bool Prepare(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as PSDImporter;
            if (imp == null) { Debug.LogWarning("[Tiziri] " + path + " n'est pas importé par le PSD Importer."); return false; }
            string rigPath = path.Replace(".psb", "_rig.json");
            if (!File.Exists(rigPath)) { Debug.LogWarning("[Tiziri] squelette manquant : " + rigPath); return false; }
            var rig = JsonUtility.FromJson<Rig>(File.ReadAllText(rigPath));

            // --- 1. réglages d'import
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.useMosaicMode = true;
            imp.useCharacterMode = true;
            imp.spritePixelsPerUnit = rig.ppu > 0 ? rig.ppu : 32f;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.isReadable = true;
            imp.spriteMeshType = SpriteMeshType.FullRect;
            foreach (var platform in new[] { "DefaultTexturePlatform", "Standalone" })
            {
                var ps = new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = platform != "DefaultTexturePlatform",
                    maxTextureSize = 2048,
                    format = platform == "Standalone" ? TextureImporterFormat.RGBA32 : TextureImporterFormat.Automatic,
                    textureCompression = TextureImporterCompression.Uncompressed
                };
                imp.SetImporterPlatformSettings(ps);
            }
            var so = new SerializedObject(imp);
            SetBool(so, "m_PaperDollMode", true);        // calques rigides, chacun sous son os
            SetBool(so, "m_ImportHiddenLayers", true);   // les variantes (tête rouge…) sont des calques masqués
            // mosaïque gardée à sa taille réelle : une mise à l'échelle en puissance de deux décalerait les pièces
            var npot = so.FindProperty("m_TextureImporterSettings.m_NPOTScale");
            if (npot != null) npot.intValue = (int)TextureImporterNPOTScale.None;
            so.ApplyModifiedPropertiesWithoutUndo();
            imp.SaveAndReimport();

            // --- 2. squelette et rattachement des calques
            imp = AssetImporter.GetAtPath(path) as PSDImporter;
            var dp = (ISpriteEditorDataProvider)imp;
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            var cdp = dp.GetDataProvider<ICharacterDataProvider>();
            if (cdp == null) { Debug.LogWarning("[Tiziri] mode personnage indisponible (paquet 2D Animation ?)."); return false; }
            var cd = cdp.GetCharacterData();

            var bones = new SpriteBone[rig.bones.Length];
            for (int i = 0; i < rig.bones.Length; i++)
            {
                var rb = rig.bones[i];
                Vector2 p = new Vector2(rb.x, rb.y);
                if (rb.parent >= 0) p -= new Vector2(rig.bones[rb.parent].x, rig.bones[rb.parent].y);   // relatif au parent (sans rotation)
                bones[i] = new SpriteBone
                {
                    name = rb.name,
                    guid = GUID.Generate().ToString(),
                    position = p,
                    rotation = Quaternion.identity,
                    length = 6f,
                    parentId = rb.parent,
                    color = new Color32(255, 200, 80, 255)
                };
            }
            cd.bones = bones;

            var parts = cd.parts ?? new CharacterPart[0];
            int linked = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                var r = rects.FirstOrDefault(x => x.spriteID.ToString() == parts[i].spriteId);
                if (r == null) continue;
                string bone = r.name.Contains(".") ? r.name.Substring(0, r.name.IndexOf('.')) : r.name;
                int bi = Array.FindIndex(rig.bones, b => b.name == bone);
                parts[i].bones = bi >= 0 ? new[] { bi } : new int[0];
                if (bi >= 0) linked++;
            }
            cd.parts = parts;
            cdp.SetCharacterData(cd);
            dp.Apply();
            imp.SaveAndReimport();

            // --- 3. plan lu par le jeu
            ExportLayout(path);

            // --- 4. contrôle : le prefab produit doit contenir les os et les pièces
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            int boneCount = 0, pieceCount = 0;
            if (prefab != null)
                foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                {
                    if (t.GetComponent<SpriteRenderer>() != null) pieceCount++;
                    else if (Array.Exists(rig.bones, b => b.name == t.name)) boneCount++;
                }
            Debug.Log("[Tiziri] " + Path.GetFileName(path) + " : " + boneCount + "/" + rig.bones.Length + " os, "
                      + pieceCount + " pièces, " + linked + "/" + parts.Length + " calques rattachés.");
            return prefab != null && boneCount == rig.bones.Length;
        }

        static void SetBool(SerializedObject so, string field, bool v)
        {
            var p = so.FindProperty(field);
            if (p != null) p.boolValue = v;
            else Debug.LogWarning("[Tiziri] réglage introuvable dans le PSD Importer : " + field);
        }

        static void AddDefine(string d)
        {
            var t = NamedBuildTarget.Standalone;
            var defs = PlayerSettings.GetScriptingDefineSymbols(t);
            if (!defs.Split(';').Contains(d)) PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(defs) ? d : defs + ";" + d);
        }
    }
}
