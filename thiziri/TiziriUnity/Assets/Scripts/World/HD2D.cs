// =============================================================================
//  HD2D.cs — rendu « HD-2D » (pixel art + lumière moderne) avec URP et le
//  2D Renderer :
//   · caméra pixel perfect 320x180 (Pixel Perfect Camera, 32 px par unité) ;
//   · post-processing : bloom, vignette, étalonnage chaud selon le biome ;
//   · éclairage 2D : lumière globale par biome, flammes, lave, braseros, magie,
//     lampe de Tiziri, halo rouge des ennemis, lueur dorée des objets ;
//   · matériaux : sprites éclairés (contour, vent), objets lumineux (glow).
//  Tout ce qui dépend d'URP est derrière TIZIRI_URP : sans URP, ces fonctions ne
//  font rien et le jeu garde son rendu d'origine.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
#if TIZIRI_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace Tiziri
{
    public static class HD2D
    {
        /// <summary>Vrai quand URP est actif : lumières 2D, bloom, shaders HD-2D.</summary>
        public static bool Active
        {
            get
            {
#if TIZIRI_URP
                return GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset;
#else
                return false;
#endif
            }
        }

        // --- matériaux partagés
        static Material litMat, glowMat;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Material Load(string shader)
        {
            var sh = Resources.Load<Shader>("Shaders/" + shader);
            return sh != null && sh.isSupported ? new Material(sh) { name = shader } : null;
        }

        /// <summary>Matériau éclairé (sprites du monde), avec contour et vent optionnels.</summary>
        public static Material Lit(float outline = 0, Color? outlineColor = null, float wind = 0, float windHeight = 1.5f, float windTop = 0.55f)
        {
            if (!Active) return null;
            string key = "lit_" + outline + "_" + (outlineColor.HasValue ? outlineColor.Value.ToString() : "") + "_" + wind + "_" + windHeight + "_" + windTop;
            Material m;
            if (cache.TryGetValue(key, out m)) return m;
            m = Load("TiziriSpriteLitFX");
            if (m == null) return null;
            m.SetFloat("_OutlineSize", outline);
            m.SetColor("_OutlineColor", outlineColor ?? new Color(0.1f, 0.1f, 0.1f, 1));
            m.SetFloat("_WindStrength", wind);
            m.SetFloat("_WindHeight", windHeight);
            m.SetFloat("_WindTop", windTop);
            cache[key] = m;
            return m;
        }

        /// <summary>Matériau lumineux (alimente le bloom) : objets importants, magie.</summary>
        public static Material Glow(Color c, float intensity = 1.6f, float size = 1.5f)
        {
            if (!Active) return null;
            string key = "glow_" + c + "_" + intensity + "_" + size;
            Material m;
            if (cache.TryGetValue(key, out m)) return m;
            m = Load("TiziriSpriteGlow");
            if (m == null) return null;
            m.SetColor("_GlowColor", c);
            m.SetFloat("_GlowIntensity", intensity);
            m.SetFloat("_GlowSize", size);
            cache[key] = m;
            return m;
        }

        static void SetProp(object o, string name, object v)
        {
            var p = o.GetType().GetProperty(name);
            if (p != null && p.CanWrite) p.SetValue(o, v, null);
        }

        public static void SetMaterial(SpriteRenderer sr, Material m) { if (sr != null && m != null) sr.sharedMaterial = m; }

        // ------------------------------------------------------------------ caméra

        /// <summary>Résolution de référence du Pixel Perfect Camera = image du monde (change avec le zoom).</summary>
        public static void UpdatePixelPerfect(Camera cam)
        {
#if TIZIRI_URP
            if (!Active || cam == null) return;
            var ppc = cam.GetComponent<PixelPerfectCamera>();
            if (ppc == null) return;
            ppc.refResolutionX = Gfx.WorldRTW;
            ppc.refResolutionY = Gfx.WorldRTH;
#endif
        }

        public static void SetupCamera(Camera cam)
        {
#if TIZIRI_URP
            if (!Active || cam == null) return;
            // données de caméra URP (post-processing actif, pas d'anticrénelage : pixels nets)
            var dataType = typeof(PixelPerfectCamera).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            if (dataType != null)
            {
                var data = cam.GetComponent(dataType) ?? cam.gameObject.AddComponent(dataType);
                SetProp(data, "renderPostProcessing", true);
                SetProp(data, "dithering", false);
                SetProp(data, "stopNaN", false);
                var aa = dataType.GetProperty("antialiasing");
                if (aa != null) aa.SetValue(data, System.Enum.ToObject(aa.PropertyType, 0), null);
            }
            var ppc = cam.GetComponent<PixelPerfectCamera>() ?? cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = Mathf.RoundToInt(Res.PPU);
            ppc.refResolutionX = Gfx.WorldRTW;   // ex. 322x182 : 320x180 visibles + 1 pixel de marge (défilement fluide)
            ppc.refResolutionY = Gfx.WorldRTH;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;

            // Volume global de post-processing, réglé ensuite selon le biome
            var vgo = new GameObject("HD2D_PostProcess");
            Object.DontDestroyOnLoad(vgo);
            volume = vgo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            bloom = profile.Add<Bloom>(true);
            vignette = profile.Add<Vignette>(true);
            grading = profile.Add<ColorAdjustments>(true);
            ApplyBiome("village", false);

            // composant de mise à jour (lampe, flammes, projectiles)
            if (runtime == null) { var rgo = new GameObject("HD2D_Runtime"); Object.DontDestroyOnLoad(rgo); runtime = rgo.AddComponent<HD2DRuntime>(); }
#endif
        }

#if TIZIRI_URP
        static Material waterMat;
        static Sprite whiteSprite;
        static Volume volume;
        static VolumeProfile profile;
        static Bloom bloom;
        static Vignette vignette;
        static ColorAdjustments grading;
        static HD2DRuntime runtime;
#endif

        // --- réglages par biome : lumière ambiante, filtre de couleur, bloom
        struct BiomeLook { public Color ambient; public float ambientI; public Color filter; public float bloom, vignette, saturation; }

        static BiomeLook Look(string biome, bool dark)
        {
            var b = new BiomeLook { ambient = Color.white, ambientI = 1f, filter = Color.white, bloom = 0.7f, vignette = 0.22f, saturation = 8 };
            switch (biome)
            {
                case "village": b.ambient = new Color(1f, 0.95f, 0.86f); b.ambientI = 1.0f; b.filter = new Color(1f, 0.97f, 0.9f); break;
                case "caves": b.ambient = new Color(0.72f, 0.66f, 0.92f); b.ambientI = 0.62f; b.filter = new Color(0.95f, 0.9f, 1f); b.bloom = 1.0f; b.vignette = 0.32f; break;
                case "oasis": b.ambient = new Color(0.9f, 1f, 0.95f); b.ambientI = 0.95f; b.filter = new Color(0.94f, 1f, 0.98f); b.saturation = 14; break;
                case "atlas": b.ambient = new Color(0.9f, 0.95f, 1f); b.ambientI = 0.98f; b.filter = new Color(0.93f, 0.97f, 1f); b.bloom = 0.85f; break;
                case "desert": b.ambient = new Color(1f, 0.9f, 0.74f); b.ambientI = 1.05f; b.filter = new Color(1f, 0.93f, 0.82f); b.bloom = 0.8f; break;
                case "citadel": b.ambient = new Color(0.78f, 0.7f, 1f); b.ambientI = 0.6f; b.filter = new Color(0.92f, 0.88f, 1f); b.bloom = 1.1f; b.vignette = 0.35f; break;
                // Corniche d'Alger : lumière méditerranéenne forte, ombres tirant vers le violet
                case "corniche": b.ambient = new Color(1f, 0.97f, 0.92f); b.ambientI = 1.08f; b.filter = new Color(0.97f, 1f, 1f); b.saturation = 16; b.bloom = 0.85f; break;
                // Ahaggar : lumière blanche écrasante le jour, sable rouge (la nuit vient d'EchoWorld)
                case "ahaggar": b.ambient = new Color(1f, 0.93f, 0.84f); b.ambientI = 1.05f; b.filter = new Color(1f, 0.94f, 0.88f); b.saturation = 12; b.bloom = 0.9f; break;
            }
            if (dark && biome == "corniche") { b.ambient = new Color(0.3f, 0.5f, 0.6f); b.ambientI = 0.12f; b.vignette = 0.4f; b.bloom = 1.2f; }   // grottes marines
            else if (dark) { b.ambient = new Color(0.38f, 0.36f, 0.62f); b.ambientI = 0.09f; b.vignette = 0.42f; b.bloom = 1.2f; }
            return b;
        }

        static void ApplyBiome(string biome, bool dark)
        {
#if TIZIRI_URP
            if (profile == null) return;
            var l = Look(biome, dark);
            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(l.bloom);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.78f));
            vignette.intensity.Override(l.vignette);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.06f, 0.04f, 0.1f));
            grading.colorFilter.Override(l.filter);
            grading.saturation.Override(l.saturation);
            grading.contrast.Override(8f);
#endif
        }

        // ------------------------------------------------------------------ salle

        /// <summary>Appelé à la fin du chargement d'une salle : lumières, matériaux, ambiance.</summary>
        public static void OnRoomLoaded(WorldManager wm, Transform root, bool decorOnly)
        {
#if TIZIRI_URP
            if (!Active || wm.room == null) return;
            var room = wm.room;
            var look = Look(room.biome, room.dark);
            ApplyBiome(room.biome, room.dark);

            // lumière globale
            var g = new GameObject("HD2D_GlobalLight");
            g.transform.SetParent(root, false);
            var gl = g.AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Global;
            gl.color = look.ambient;
            gl.intensity = look.ambientI;
            globalLight = gl; globalLook = look;   // nuit, marée rouge, lumière bue : réglés chaque image par HD2DRuntime

            // sprites du décor et des objets : matériau éclairé
            var lit = Lit();
            var palms = Lit(0, null, 0.6f, 2.2f, 0.45f);
            // sol en Tilemap : même matériau éclairé que les sprites (lumières 2D, nuit des grottes)
            foreach (var tr in root.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapRenderer>(true))
                if (lit != null) tr.sharedMaterial = lit;
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.GetComponentInParent<Projectile>() != null) continue;
                bool palm = sr.gameObject.name == "Prop_T" || sr.gameObject.name == "Prop_Y";
                SetMaterial(sr, palm ? palms : lit);
            }

            // flammes du décor (accessoires '*') ; dans les arènes des Échos, elles projettent les ombres des boss
            bool shadows = room.id == "dz_sanctuaire" || room.id == "ah_cratere";
            foreach (var t in wm.lights)
                if (t != null)
                {
                    var fl = Point(t, new Vector2(0, 0.7f), new Color(1f, 0.66f, 0.32f), shadows ? 5f : 3.4f, 1.15f, true);
                    if (shadows) EnableShadows(fl, 0.7f);
                }

            // lave ('!') : une lumière toutes les deux tuiles pour limiter le nombre
            for (int y = 0; y < room.height; y += 2)
                for (int x = 0; x < room.width; x += 2)
                    if (room.At(x, y) == '!' || room.At(Mathf.Min(x + 1, room.width - 1), y) == '!')
                    {
                        var go = new GameObject("HD2D_Lava"); go.transform.SetParent(root, false);
                        go.transform.position = wm.TileCenter(x + 0.5f, y);
                        Point(go.transform, Vector2.zero, new Color(1f, 0.42f, 0.16f), 2.4f, 0.9f, true);
                    }

            if (decorOnly) return;

            // objets : lueur dorée (objets importants), lumières douces
            foreach (var o in wm.objects)
            {
                if (o == null) continue;
                var sr = o.GetComponentInChildren<SpriteRenderer>();
                if (o is Pickup) { SetMaterial(sr, Glow(new Color(1f, 0.82f, 0.3f), 1.5f)); Point(o.transform, new Vector2(0, 0.4f), new Color(1f, 0.85f, 0.4f), 1.6f, 0.7f, false); }
                else if (o is Altar) { SetMaterial(sr, Glow(new Color(1f, 0.85f, 0.35f), 1.3f)); Point(o.transform, new Vector2(0, 0.6f), new Color(1f, 0.85f, 0.45f), 2.6f, 0.9f, false); }
                else if (o is Chest && !Game.I.Has("chest_" + o.key)) Point(o.transform, new Vector2(0, 0.3f), new Color(1f, 0.8f, 0.4f), 1.3f, 0.55f, false);
                else if (o is Marabout) Point(o.transform, new Vector2(0, 0.6f), new Color(0.35f, 0.95f, 0.85f), 2.8f, 0.85f, false);
                else if (o is Brazier) { var l = Point(o.transform, new Vector2(0, 0.8f), new Color(1f, 0.6f, 0.28f), 3.6f, 1.2f, true); runtime.Track((Brazier)o, l); }
                else if (o is Npc) SetMaterial(sr, Lit(0, null, 0.5f, 1.5f, 0.6f));
            }

            // ennemis : halo rouge (contour lumineux) + petite lueur
            foreach (var e in wm.enemies)
            {
                if (e == null) continue;
                foreach (var sr in e.GetComponentsInChildren<SpriteRenderer>()) SetMaterial(sr, Lit(1, new Color(2.2f, 0.25f, 0.25f, 1)));
                Point(e.transform, new Vector2(0, 0.4f), new Color(1f, 0.3f, 0.3f), 1.3f, 0.35f, false);
            }

            // Tiziri : matériau éclairé avec vent dans les cheveux et le foulard
            if (PlayerController.I != null)
                foreach (var sr in PlayerController.I.GetComponentsInChildren<SpriteRenderer>()) SetMaterial(sr, Lit(0, null, 0.7f, 1.5f, 0.62f));
#endif
        }

#if TIZIRI_URP
        static Light2D globalLight;
        static BiomeLook globalLook;

        /// <summary>Lumière ambiante de la salle, modulée par la nuit (Ahaggar), la lune rouge (Tanit) et la lumière bue (Ahilal).</summary>
        public static void UpdateAmbient()
        {
            if (globalLight == null) return;
            float n = EchoWorld.Night;
            Color c = Color.Lerp(globalLook.ambient, EchoWorld.NightColor, n * 0.85f);
            if (EchoWorld.TideRed) c = Color.Lerp(c, new Color(1f, 0.5f, 0.55f), 0.35f);
            globalLight.color = c;
            globalLight.intensity = globalLook.ambientI * EchoWorld.AmbientFactor;
        }

        /// <summary>Ombres portées (Shadow Caster 2D) pour cette lumière.</summary>
        public static void EnableShadows(Light2D l, float intensity)
        {
            if (l == null) return;
            l.shadowsEnabled = true;
            l.shadowIntensity = intensity;
        }

        /// <summary>Le sprite projette une ombre sous les lumières qui ont les ombres activées.</summary>
        public static void CastShadow(GameObject go)
        {
            if (go == null || go.GetComponent<ShadowCaster2D>() != null) return;
            var sc = go.AddComponent<ShadowCaster2D>();
            sc.selfShadows = false;
            sc.castsShadows = true;
        }

        public static Light2D Point(Transform parent, Vector2 offset, Color c, float radius, float intensity, bool flicker)
        {
            var go = new GameObject("HD2D_Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.falloffIntensity = 0.6f;
            // les lumières ponctuelles lisent les normal maps : relief des briques, pierres et décors
            UseNormals(l, 1.6f);
            if (flicker) go.AddComponent<HD2DFlicker>().baseIntensity = intensity;
            return l;
        }
#endif

#if TIZIRI_URP
        // Light2D n'expose ces réglages qu'en lecture : on écrit les champs sérialisés (URP 17).
        static readonly System.Reflection.FieldInfo fNormQ = typeof(Light2D).GetField("m_NormalMapQuality", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo fNormD = typeof(Light2D).GetField("m_NormalMapDistance", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        /// <summary>Active la lecture des normal maps (relief) pour cette lumière ; sans effet si le champ n'existe plus.</summary>
        public static void UseNormals(Light2D l, float distance)
        {
            if (fNormQ != null) fNormQ.SetValue(l, Light2D.NormalMapQuality.Accurate);
            if (fNormD != null) fNormD.SetValue(l, distance);
        }
#endif

        /// <summary>Surface d'eau animée posée sur chaque rangée de tuiles d'eau ('~').</summary>
        public static void BuildWater(WorldManager wm, Transform root)
        {
#if TIZIRI_URP
            if (!Active || wm.room == null) return;
            if (waterMat == null) waterMat = Load("TiziriWater");
            if (waterMat == null) return;
            if (whiteSprite == null) whiteSprite = Sprite.Create(Res.White, new Rect(0, 0, Res.White.width, Res.White.height), Vector2.zero, Res.White.width);
            var room = wm.room;
            for (int y = 0; y < room.height; y++)
            {
                int x = 0;
                while (x < room.width)
                {
                    if (room.At(x, y) != '~') { x++; continue; }
                    int x0 = x;
                    while (x < room.width && room.At(x, y) == '~') x++;
                    var go = new GameObject("HD2D_Water");
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(x0, room.height - 1 - y, 0);
                    go.transform.localScale = new Vector3(x - x0, 1, 1);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = whiteSprite;
                    sr.sharedMaterial = waterMat;
                    sr.sortingOrder = -900;
                }
            }
#endif
        }

        /// <summary>Le sprite du projectile est créé juste après Init : on attend une image.</summary>
        public static void OnProjectileLater(Projectile p, string kind)
        {
#if TIZIRI_URP
            if (!Active || runtime == null) return;
            runtime.StartCoroutine(Later(p, kind));
#endif
        }

        static System.Collections.IEnumerator Later(Projectile p, string kind)
        {
            yield return null;
            OnProjectile(p, kind);
        }

        /// <summary>Lumière d'un projectile (magie bleue, feu orangé…).</summary>
        public static void OnProjectile(Projectile p, string kind)
        {
#if TIZIRI_URP
            if (!Active || p == null) return;
            Color c = new Color(0.45f, 0.7f, 1f);
            if (kind.Contains("fire") || kind.Contains("lava")) c = new Color(1f, 0.55f, 0.2f);
            else if (kind.Contains("sand")) c = new Color(1f, 0.85f, 0.5f);
            else if (kind.Contains("ice") || kind.Contains("water")) c = new Color(0.5f, 0.9f, 1f);
            Point(p.transform, Vector2.zero, c, 1.6f, 1.0f, false);
            SetMaterial(p.GetComponentInChildren<SpriteRenderer>(), Glow(c, 1.8f, 1f));
#endif
        }
    }

#if TIZIRI_URP
    /// <summary>Scintillement d'une flamme.</summary>
    public class HD2DFlicker : MonoBehaviour
    {
        public float baseIntensity = 1f;
        Light2D l; float seed;
        void Awake() { l = GetComponent<Light2D>(); seed = Random.value * 10f; }
        void Update()
        {
            if (l == null) return;
            float t = Time.time * 7f + seed;
            l.intensity = baseIntensity * (0.86f + 0.1f * Mathf.Sin(t) + 0.06f * Mathf.Sin(t * 2.7f + 1.3f));
        }
    }

    /// <summary>Mises à jour continues : lampe de Tiziri, braseros allumés.</summary>
    public class HD2DRuntime : MonoBehaviour
    {
        Light2D playerLight;
        readonly List<KeyValuePair<Brazier, Light2D>> braziers = new List<KeyValuePair<Brazier, Light2D>>();

        public void Track(Brazier b, Light2D l) { braziers.Add(new KeyValuePair<Brazier, Light2D>(b, l)); }

        void Update()
        {
            var p = PlayerController.I;
            var wm = WorldManager.I;
            if (p != null && wm != null && wm.room != null)
            {
                if (playerLight == null)
                {
                    playerLight = HD2D.Point(p.transform, new Vector2(0, 0.6f), new Color(1f, 0.86f, 0.62f), 2.5f, 0.3f, false);
                    playerLight.name = "HD2D_Lampe";
                }
                // salles obscures (ou nuit de l'Ahaggar) : la lampe (ou la faible lueur de Tiziri) remplace le voile sombre
                bool dark = wm.room.dark || EchoWorld.DarknessStrength > 0.45f;
                float r = dark ? p.lampRadius * 1.25f + 0.4f : 2.6f;
                float i = dark ? (p.lampRadius > 2f ? 1.15f : 0.75f) : 0.28f;
                playerLight.pointLightOuterRadius = Mathf.Lerp(playerLight.pointLightOuterRadius, r, Time.deltaTime * 6f);
                playerLight.intensity = Mathf.Lerp(playerLight.intensity, i, Time.deltaTime * 6f);
            }
            HD2D.UpdateAmbient();
            for (int k = braziers.Count - 1; k >= 0; k--)
            {
                var b = braziers[k];
                if (b.Key == null || b.Value == null) { braziers.RemoveAt(k); continue; }
                b.Value.enabled = b.Key.lit;
            }
        }
    }
#endif
}
