// =============================================================================
//  TiziriAnimatorBuilder.cs — étapes 16.2 et 16.3 automatisées.
//  Menu : Tiziri > HD-2D > 4. Générer l'Animator de Tiziri
//
//  1. Exporte les planches du héros (tenue de base + 3 tenues) en PNG dans
//     Assets/Sprites/Characters, réglées comme le demande le prompt 16.2 :
//     Sprite (Multiple), 32 px par unité, filtre Point, sans compression,
//     découpage en grille 32×48, pivot aux pieds (16, 2).
//  2. Crée les clips dans Assets/Animations/Tiziri (fps du prompt 16.3 :
//     idle 8, marche 12, attaque 16, blessure 8, mort 8).
//  3. Crée Assets/Resources/Animators/Tiziri.controller : paramètres isMoving,
//     isAttacking, isHurt, isDead, dirX, dirY ; arbres de mélange 2D (4 directions)
//     pour Idle, Walk et Attack ; états Hurt et Death ; transitions du prompt.
//  4. Crée un AnimatorOverrideController par tenue (Tiziri_hero_atlas, ...).
//
//  Relancer le menu régénère tout (les assets existants sont remplacés).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Tiziri.EditorTools
{
    public static class TiziriAnimatorBuilder
    {
        const string SpriteDir = "Assets/Sprites/Characters";
        const string AnimDir = "Assets/Animations/Tiziri";
        const string CtrlDir = "Assets/Resources/Animators";
        static readonly string[] Outfits = { "hero_base", "hero_atlas", "hero_desert", "hero_ceremony" };

        struct Spec
        {
            public string clip, anim, kind; public bool flip;
            public Spec(string c, string a, string k, bool f = false) { clip = c; anim = a; kind = k; flip = f; }
        }

        // noms des clips repris du prompt 16.3 (Face = vers le bas, Back = vers le haut)
        static readonly Spec[] Specs = {
            new Spec("IdleFace", "idle_down", "Idle"), new Spec("IdleBack", "idle_up", "Idle"),
            new Spec("IdleLeft", "idle_left", "Idle"), new Spec("IdleRight", "idle_right", "Idle"),
            new Spec("WalkFace", "walk_down", "Walk"), new Spec("WalkBack", "walk_up", "Walk"),
            new Spec("WalkLeft", "walk_left", "Walk"), new Spec("WalkRight", "walk_right", "Walk"),
            new Spec("AttackFace", "attack_down", "Attack"), new Spec("AttackBack", "attack_up", "Attack"),
            new Spec("AttackLeft", "attack_side", "Attack", true), new Spec("AttackRight", "attack_side", "Attack"),
            new Spec("Hurt", "hurt", "Hurt"), new Spec("Death", "death", "Death"),
        };

        [MenuItem("Tiziri/HD-2D/4. Générer l'Animator de Tiziri", false, 120)]
        public static void Build()
        {
            try
            {
                Directory.CreateDirectory(SpriteDir);
                Directory.CreateDirectory(AnimDir);
                Directory.CreateDirectory(CtrlDir);

                var clips = new Dictionary<string, Dictionary<string, AnimationClip>>();
                for (int i = 0; i < Outfits.Length; i++)
                {
                    string o = Outfits[i];
                    EditorUtility.DisplayProgressBar("Animator de Tiziri", "Planche " + o, (float)i / (Outfits.Length + 1));
                    var sprites = ImportSheet(o);
                    if (sprites == null) continue;
                    clips[o] = MakeClips(o, sprites);
                }
                if (!clips.ContainsKey("hero_base")) { Debug.LogError("[Tiziri] planche hero_base introuvable : rien n'a été généré."); return; }

                EditorUtility.DisplayProgressBar("Animator de Tiziri", "Contrôleur", 0.9f);
                var ac = MakeController(clips["hero_base"]);
                foreach (var o in Outfits)
                    if (o != "hero_base" && clips.ContainsKey(o)) MakeOverride(ac, o, clips["hero_base"], clips[o]);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeObject = ac;
                Debug.Log("[Tiziri] Animator généré : " + CtrlDir + "/Tiziri.controller (+ " + (clips.Count - 1) + " variantes de tenue). Lance le jeu : Tiziri est maintenant animé par l'Animator.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------------ 16.2 import + découpage

        static Dictionary<string, Sprite> ImportSheet(string name)
        {
            string src = "Assets/Resources/Art/" + name + ".png.bytes";
            if (!File.Exists(src)) { Debug.LogWarning("[Tiziri] planche manquante : " + src); return null; }
            string dst = SpriteDir + "/" + name + ".png";
            File.WriteAllBytes(dst, File.ReadAllBytes(src));
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);

            var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = Res.PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();

            var meta = Res.Meta(name);
            int fw = J.I(meta, "fw", 32), fh = J.I(meta, "fh", 48);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
            int w = tex != null ? tex.width : J.I(meta, "w", 192), h = tex != null ? tex.height : J.I(meta, "h", 624);
            var pv = J.A(meta, "pivot");
            Vector2 pivot = pv.Count == 2 ? new Vector2((float)(double)pv[0] / fw, (float)(double)pv[1] / fh) : new Vector2(0.5f, 2f / 48f);

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            // on garde les identifiants des sprites déjà découpés (les clips existants restent valides)
            var old = new Dictionary<string, GUID>();
            foreach (var r in dp.GetSpriteRects()) old[r.name] = r.spriteID;

            var rects = new List<SpriteRect>();
            int cols = w / fw, rows = h / fh;
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    string n = name + "_" + row.ToString("00") + "_" + col;
                    GUID id;
                    if (!old.TryGetValue(n, out id)) id = GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = n,
                        rect = new Rect(col * fw, h - (row + 1) * fh, fw, fh),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        spriteID = id,
                    });
                }
            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            ti.SaveAndReimport();

            var dict = new Dictionary<string, Sprite>();
            foreach (var s in AssetDatabase.LoadAllAssetsAtPath(dst).OfType<Sprite>()) dict[s.name] = s;
            return dict;
        }

        // ------------------------------------------------------------------ 16.3 clips

        static Dictionary<string, AnimationClip> MakeClips(string outfit, Dictionary<string, Sprite> sprites)
        {
            var meta = Res.Meta(outfit);
            var anims = J.D(meta, "anims");
            string folder = AnimDir + (outfit == "hero_base" ? "" : "/" + outfit.Substring(5));
            Directory.CreateDirectory(folder);
            string suffix = outfit == "hero_base" ? "" : "_" + outfit.Substring(5);
            var res = new Dictionary<string, AnimationClip>();

            foreach (var sp in Specs)
            {
                var a = J.L(anims.ContainsKey(sp.anim) ? anims[sp.anim] : null);
                if (a.Count < 4) { Debug.LogWarning("[Tiziri] anim absente de " + outfit + " : " + sp.anim); continue; }
                int row = (int)(double)a[0], count = (int)(double)a[1];
                bool loop = (int)(double)a[3] == 1;
                var frames = new List<Sprite>();
                for (int f = 0; f < count; f++)
                {
                    Sprite s;
                    if (sprites.TryGetValue(outfit + "_" + row.ToString("00") + "_" + f, out s)) frames.Add(s);
                }
                if (frames.Count == 0) continue;
                string path = folder + "/Tiziri_" + sp.clip + suffix + ".anim";
                res[sp.clip] = MakeClip(path, frames, CharacterAnimatorFps(sp.kind), loop, sp.flip);
            }
            return res;
        }

        static float CharacterAnimatorFps(string kind) { return CharacterAnimator.ClipFps(kind); }

        static AnimationClip MakeClip(string path, List<Sprite> frames, float fps, bool loop, bool flip)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            else clip.ClearCurves();
            clip.frameRate = fps;

            var keys = new ObjectReferenceKeyframe[frames.Count + 1];
            for (int i = 0; i < frames.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            // dernière clé : la dernière image tient toute sa durée avant de boucler / de s'arrêter
            keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / fps, value = frames[frames.Count - 1] };
            var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keys);

            // miroir horizontal piloté par le clip (attaque vers la gauche = planche de côté retournée)
            float len = frames.Count / fps;
            var flipCurve = new AnimationCurve(new Keyframe(0, flip ? 1 : 0), new Keyframe(len, flip ? 1 : 0));
            for (int i = 0; i < flipCurve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(flipCurve, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(flipCurve, i, AnimationUtility.TangentMode.Constant);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(SpriteRenderer), "m_FlipX"), flipCurve);

            var set = AnimationUtility.GetAnimationClipSettings(clip);
            set.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, set);

            if (isNew) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        // ------------------------------------------------------------------ 16.3 Animator

        static AnimatorController MakeController(Dictionary<string, AnimationClip> c)
        {
            string path = CtrlDir + "/Tiziri.controller";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);

            ac.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ac.AddParameter("isAttacking", AnimatorControllerParameterType.Bool);
            ac.AddParameter("isHurt", AnimatorControllerParameterType.Bool);
            ac.AddParameter("isDead", AnimatorControllerParameterType.Bool);
            ac.AddParameter("dirX", AnimatorControllerParameterType.Float);
            ac.AddParameter("dirY", AnimatorControllerParameterType.Float);
            var ps = ac.parameters;
            foreach (var p in ps) if (p.name == "dirY") p.defaultFloat = -1f;   // regard vers le bas au départ
            ac.parameters = ps;

            var sm = ac.layers[0].stateMachine;
            var idle = Directional(ac, "Idle", c, "IdleFace", "IdleBack", "IdleLeft", "IdleRight");
            var walk = Directional(ac, "Walk", c, "WalkFace", "WalkBack", "WalkLeft", "WalkRight");
            var attack = Directional(ac, "Attack", c, "AttackFace", "AttackBack", "AttackLeft", "AttackRight");
            var hurt = sm.AddState("Hurt"); hurt.motion = Get(c, "Hurt");
            var death = sm.AddState("Death"); death.motion = Get(c, "Death");
            sm.defaultState = idle;

            // positions lisibles dans la fenêtre Animator
            Place(sm, idle, 300, 120); Place(sm, walk, 560, 120); Place(sm, attack, 430, 260);
            Place(sm, hurt, 300, 380); Place(sm, death, 560, 380);

            Link(idle, walk).AddCondition(AnimatorConditionMode.If, 0, "isMoving");
            Link(walk, idle).AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");
            Link(idle, attack).AddCondition(AnimatorConditionMode.If, 0, "isAttacking");
            Link(walk, attack).AddCondition(AnimatorConditionMode.If, 0, "isAttacking");
            var back = Link(attack, idle);   // retour après l'animation
            back.hasExitTime = true; back.exitTime = 1f;
            back.AddCondition(AnimatorConditionMode.IfNot, 0, "isAttacking");

            var toHurt = sm.AddAnyStateTransition(hurt);
            Fast(toHurt); toHurt.canTransitionToSelf = false;
            toHurt.AddCondition(AnimatorConditionMode.If, 0, "isHurt");
            toHurt.AddCondition(AnimatorConditionMode.IfNot, 0, "isDead");
            Link(hurt, idle).AddCondition(AnimatorConditionMode.IfNot, 0, "isHurt");

            var toDeath = sm.AddAnyStateTransition(death);
            Fast(toDeath); toDeath.canTransitionToSelf = false;
            toDeath.AddCondition(AnimatorConditionMode.If, 0, "isDead");
            Link(death, idle).AddCondition(AnimatorConditionMode.IfNot, 0, "isDead");   // réapparition

            EditorUtility.SetDirty(ac);
            return ac;
        }

        static AnimatorState Directional(AnimatorController ac, string name, Dictionary<string, AnimationClip> c,
                                         string down, string up, string left, string right)
        {
            BlendTree bt;
            var st = ac.CreateBlendTreeInController(name, out bt, 0);
            bt.name = name;
            bt.blendType = BlendTreeType.SimpleDirectional2D;
            bt.blendParameter = "dirX";
            bt.blendParameterY = "dirY";
            bt.useAutomaticThresholds = false;
            bt.AddChild(Get(c, down), new Vector2(0, -1));
            bt.AddChild(Get(c, up), new Vector2(0, 1));
            bt.AddChild(Get(c, left), new Vector2(-1, 0));
            bt.AddChild(Get(c, right), new Vector2(1, 0));
            return st;
        }

        static Motion Get(Dictionary<string, AnimationClip> c, string k) { AnimationClip m; return c.TryGetValue(k, out m) ? m : null; }

        static AnimatorStateTransition Link(AnimatorState a, AnimatorState b) { var t = a.AddTransition(b); Fast(t); return t; }

        /// <summary>Pixel art : changement net, sans fondu, sans attendre la fin du clip.</summary>
        static void Fast(AnimatorStateTransition t)
        {
            t.hasExitTime = false; t.exitTime = 0f;
            t.hasFixedDuration = true; t.duration = 0f; t.offset = 0f;
        }

        static void Place(AnimatorStateMachine sm, AnimatorState s, float x, float y)
        {
            var states = sm.states;
            for (int i = 0; i < states.Length; i++)
                if (states[i].state == s) states[i].position = new Vector3(x, y, 0);
            sm.states = states;
        }

        // ------------------------------------------------------------------ tenues

        static void MakeOverride(AnimatorController ac, string outfit, Dictionary<string, AnimationClip> baseClips, Dictionary<string, AnimationClip> clips)
        {
            string path = CtrlDir + "/Tiziri_" + outfit + ".overrideController";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            var oc = new AnimatorOverrideController(ac);
            var list = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            oc.GetOverrides(list);
            for (int i = 0; i < list.Count; i++)
            {
                var orig = list[i].Key;
                string key = baseClips.FirstOrDefault(kv => kv.Value == orig).Key;
                AnimationClip rep;
                if (key != null && clips.TryGetValue(key, out rep)) list[i] = new KeyValuePair<AnimationClip, AnimationClip>(orig, rep);
            }
            oc.ApplyOverrides(list);
            AssetDatabase.CreateAsset(oc, path);
        }
    }
}
