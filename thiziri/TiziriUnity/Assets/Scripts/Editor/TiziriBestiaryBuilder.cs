// =============================================================================
//  TiziriBestiaryBuilder.cs — Tiziri > Bestiaire > Créer les créatures dans Unity
//
//  Pour chaque créature de enemies.json (ennemis courants et boss) :
//    1. planche de sprites importée en vrai asset (Assets/Art/Bestiaire/<planche>.png),
//       découpée image par image (« idle_0 », « attack_2 »…), 32 px par unité, filtrage point ;
//    2. un Animation Clip par animation (images et cadence de la fiche) ;
//    3. un Animator Controller : paramètres Vitesse (float), Attaque, Mort (triggers),
//       Phase (int, boss) et un trigger par animation spéciale (hurlement, fuite…) ;
//    4. une fiche CreatureStats (ScriptableObject) ;
//    5. un prefab : SpriteRenderer, Animator, Rigidbody2D, CircleCollider2D, CreaturePrefab.
//       Tanit et Ahilal, boss articulés, portent l'aperçu de leur PSB (le squelette animé
//       est monté en jeu par EchoBosses.cs).
//  Puis la scène Assets/Scenes/Bestiaire.unity aligne tous les prefabs (la scène du jeu
//  reste ouverte, intacte).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Tiziri.EditorTools
{
    public static class TiziriBestiaryBuilder
    {
        const string ArtDir = "Assets/Art/Bestiaire";
        const string AnimDir = "Assets/Art/Bestiaire/Animations";
        const string PrefabDir = "Assets/Prefabs/Bestiaire";
        const string StatsDir = "Assets/Data/ScriptableObjects/Creatures";
        const string ScenePath = "Assets/Scenes/Bestiaire.unity";

        static readonly HashSet<string> MoveAnims = new HashSet<string> { "move", "walk", "charge" };

        [MenuItem("Tiziri/Bestiaire/Créer les créatures dans Unity (prefabs, animations, scène)", false, 140)]
        public static void BuildAll()
        {
            DB.Load();
            foreach (var d in new[] { ArtDir, AnimDir, PrefabDir, StatsDir, "Assets/Scenes" }) Directory.CreateDirectory(d);
            var made = new List<GameObject>();
            int n = 0;
            try
            {
                foreach (var def in DB.Enemies.Values)
                {
                    EditorUtility.DisplayProgressBar("Bestiaire", def.name, (float)n / DB.Enemies.Count);
                    var prefab = BuildCreature(def);
                    if (prefab != null) { made.Add(prefab); n++; }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.SaveAssets();
            BuildScene(made);
            Debug.Log("[Tiziri] Bestiaire : " + n + " créatures créées (prefabs dans " + PrefabDir + ", scène " + ScenePath + ").");
        }

        // ------------------------------------------------------------------ une créature

        static GameObject BuildCreature(EnemyDef def)
        {
            var stats = CreatureStats.From(def);
            string statsPath = StatsDir + "/" + def.id + ".asset";
            AssetDatabase.DeleteAsset(statsPath);
            AssetDatabase.CreateAsset(stats, statsPath);

            GameObject root;
            // boss articulés (Tanit, Ahilal) : en jeu, le squelette est monté par le code depuis le PSB ;
            // le prefab porte l'aperçu du dessin complet (Assets/Art/Bestiaire/Apercus)
            string preview = ArtDir + "/Apercus/" + def.id + ".png";
            if (def.boss && File.Exists(preview))
            {
                AssetDatabase.ImportAsset(preview, ImportAssetOptions.ForceUpdate);
                var pi = (TextureImporter)AssetImporter.GetAtPath(preview);
                pi.textureType = TextureImporterType.Sprite;
                pi.spriteImportMode = SpriteImportMode.Single;
                pi.spritePixelsPerUnit = Res.PPU;
                pi.filterMode = FilterMode.Point;
                pi.mipmapEnabled = false;
                pi.alphaIsTransparency = true;
                pi.textureCompression = TextureImporterCompression.Uncompressed;
                var pst = new TextureImporterSettings();
                pi.ReadTextureSettings(pst);
                pst.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                pst.spriteMeshType = SpriteMeshType.FullRect;
                pi.SetTextureSettings(pst);
                pi.SaveAndReimport();
                root = new GameObject(def.name);
                root.AddComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(preview);
            }
            else
            {
                string sheetName = def.sheet;
                var meta = string.IsNullOrEmpty(sheetName) ? null : Res.Meta(sheetName);
                if (meta == null || meta.Count == 0 || !File.Exists("Assets/Resources/Art/" + sheetName + ".png.bytes"))
                { Debug.LogWarning("[Tiziri] Bestiaire : planche introuvable pour " + def.id); return null; }
                var sprites = ImportSheet(sheetName, meta);
                if (sprites.Count == 0) return null;
                root = new GameObject(def.name);
                var sr = root.AddComponent<SpriteRenderer>();
                Sprite first;
                sr.sprite = sprites.TryGetValue("idle_0", out first) ? first : sprites.Values.First();
                var animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = BuildController(def, sheetName, meta, sprites);
            }
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (def.boss) rb.mass = 50;
            var col = root.AddComponent<CircleCollider2D>();
            col.radius = def.boss ? 0.8f : def.size >= 96 ? 0.5f : def.size >= 72 ? 0.42f : def.size >= 64 ? 0.36f : 0.3f;
            col.offset = new Vector2(0, def.boss ? 0.8f : 0.3f);
            var cp = root.AddComponent<CreaturePrefab>();
            cp.creatureId = def.id;
            cp.stats = AssetDatabase.LoadAssetAtPath<CreatureStats>(statsPath);
            cp.notes = def.boss ? (File.Exists(preview) ? "Boss articulé (PSB Resources/Bosses, os animés par EchoBosses.cs)" : "Boss — comportement : Bosses.cs") : "IA : " + def.ai + " (CreatureAI.cs / Enemy.cs)";
            string path = PrefabDir + "/" + def.id + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ planche → sprites

        static Dictionary<string, Sprite> ImportSheet(string sheetName, Dictionary<string, object> meta)
        {
            string png = ArtDir + "/" + sheetName + ".png";
            File.WriteAllBytes(png, File.ReadAllBytes("Assets/Resources/Art/" + sheetName + ".png.bytes"));
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(png);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = Res.PPU;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteGenerateFallbackPhysicsShape = false;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();

            int fw = J.I(meta, "fw"), fh = J.I(meta, "fh", fw);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            int texH = tex != null ? tex.height : J.I(meta, "h");
            var pv = J.A(meta, "pivot");
            Vector2 pivot = pv.Count >= 2 ? new Vector2((float)(double)pv[0] / fw, (float)(double)pv[1] / fh) : new Vector2(0.5f, 0.05f);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();
            // identifiants conservés d'une génération à l'autre : les clips existants restent valides
            var old = new Dictionary<string, GUID>();
            foreach (var r in dp.GetSpriteRects()) old[r.name] = r.spriteID;
            var rects = new List<SpriteRect>();
            foreach (var kv in J.D(meta, "anims"))
            {
                var a = J.L(kv.Value);
                int row = (int)(double)a[0], count = (int)(double)a[1];
                for (int i = 0; i < count; i++)
                {
                    GUID id;
                    if (!old.TryGetValue(kv.Key + "_" + i, out id)) id = GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = kv.Key + "_" + i,
                        rect = new Rect(i * fw, texH - (row + 1) * fh, fw, fh),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        spriteID = id
                    });
                }
            }
            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            imp.SaveAndReimport();

            var result = new Dictionary<string, Sprite>();
            foreach (var s in AssetDatabase.LoadAllAssetsAtPath(png).OfType<Sprite>()) result[s.name] = s;
            return result;
        }

        // ------------------------------------------------------------------ clips et Animator

        static RuntimeAnimatorController BuildController(EnemyDef def, string sheetName, Dictionary<string, object> meta, Dictionary<string, Sprite> sprites)
        {
            string dir = AnimDir + "/" + def.id;
            Directory.CreateDirectory(dir);
            string ctrlPath = dir + "/" + def.id + ".controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attaque", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Mort", AnimatorControllerParameterType.Trigger);
            if (def.boss) ctrl.AddParameter("Phase", AnimatorControllerParameterType.Int);
            var sm = ctrl.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            int k = 0;
            foreach (var kv in J.D(meta, "anims"))
            {
                var a = J.L(kv.Value);
                int count = (int)(double)a[1];
                float fps = (float)(double)a[2];
                bool loop = (int)(double)a[3] == 1;
                var clip = new AnimationClip { frameRate = fps, name = def.id + "_" + kv.Key };
                var keys = new ObjectReferenceKeyframe[count + 1];
                for (int i = 0; i <= count; i++)
                {
                    Sprite s;
                    sprites.TryGetValue(kv.Key + "_" + Mathf.Min(i, count - 1), out s);
                    keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = s };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                var set = AnimationUtility.GetAnimationClipSettings(clip);
                set.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, set);
                string clipPath = dir + "/" + kv.Key + ".anim";
                AssetDatabase.DeleteAsset(clipPath);
                AssetDatabase.CreateAsset(clip, clipPath);
                var st = sm.AddState(kv.Key, new Vector3(260 + (k % 3) * 220, 60 + (k / 3) * 90, 0));
                st.motion = clip;
                states[kv.Key] = st;
                k++;
            }
            AnimatorState idle;
            if (!states.TryGetValue("idle", out idle)) idle = states.Values.First();
            sm.defaultState = idle;
            foreach (var kv in states)
            {
                string name = kv.Key;
                var st = kv.Value;
                if (st == idle) continue;
                if (MoveAnims.Contains(name) && !def.boss)
                {
                    var go = idle.AddTransition(st); go.hasExitTime = false; go.duration = 0; go.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Vitesse");
                    var back = st.AddTransition(idle); back.hasExitTime = false; back.duration = 0; back.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse");
                    continue;
                }
                string trigger = name == "attack" ? "Attaque" : name == "death" ? "Mort" : "Anim_" + name;
                if (trigger.StartsWith("Anim_")) ctrl.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
                var any = sm.AddAnyStateTransition(st);
                any.hasExitTime = false; any.duration = 0; any.canTransitionToSelf = false;
                any.AddCondition(AnimatorConditionMode.If, 0, trigger);
                if (name != "death")
                {
                    var ret = st.AddTransition(idle);
                    ret.hasExitTime = true; ret.exitTime = 1f; ret.duration = 0;
                }
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // ------------------------------------------------------------------ scène de présentation

        static void BuildScene(List<GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var camGo = new GameObject("Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 15f; cam.backgroundColor = new Color(0.16f, 0.13f, 0.12f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            EditorSceneManager.MoveGameObjectToScene(camGo, scene);
            // ennemis courants en rangées de 6, boss sur les rangées du bas
            int common = 0, bosses = 0;
            foreach (var p in prefabs)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(p, scene);
                var cp = inst.GetComponent<CreaturePrefab>();
                bool boss = cp != null && cp.creatureId.StartsWith("boss_");
                if (boss) { inst.transform.position = new Vector3((bosses % 4) * 6.5f - 9.75f, -10f - (bosses / 4) * 6.5f, 0); bosses++; }
                else { inst.transform.position = new Vector3((common % 6) * 4f - 10f, 9f - (common / 6) * 4f, 0); common++; }
            }
            camGo.transform.position = new Vector3(0, -3f, -10f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
