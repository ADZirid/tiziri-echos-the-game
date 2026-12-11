// =============================================================================
//  FX.cs — particules du monde (pixel art) : poussière de pas, étincelles de
//  sorts, sable tourbillonnant, neige, braises, poussière dans les rayons de
//  lumière des grottes. Systèmes de particules Unity créés par code, avec des
//  textures de quelques pixels générées au démarrage et un shader de particules
//  propre au jeu (Resources/Shaders/TiziriParticle), compatible URP et rendu intégré.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class FX : MonoBehaviour
    {
        public static FX I;
        Material alphaMat, addMat;
        Texture2D dotTex, sparkTex, flakeTex, rayTex;
        ParticleSystem dust, sparks, embersBurst;
        readonly List<GameObject> roomFx = new List<GameObject>();
        Vector3 lastStep;
        float stepT;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("FX");
            DontDestroyOnLoad(go);
            I = go.AddComponent<FX>();
        }

        void Awake()
        {
            I = this;
            dotTex = MakeTex(2, 2, (x, y) => 1f);
            sparkTex = MakeTex(5, 5, (x, y) => (x == 2 || y == 2) ? ((x == 2 && y == 2) ? 1f : 0.7f) : 0f);
            flakeTex = MakeTex(3, 3, (x, y) => (x == 1 || y == 1) ? 1f : 0.25f);
            rayTex = MakeTex(8, 32, (x, y) => Mathf.Sin(x / 7f * Mathf.PI) * (y / 31f));
            var sh = Resources.Load<Shader>("Shaders/TiziriParticle");
            if (sh != null)
            {
                alphaMat = new Material(sh) { name = "FX_Alpha" };
                addMat = new Material(sh) { name = "FX_Add" };
                addMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                addMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            }
            dust = Make("FX_Dust", alphaMat, dotTex, 40, false);
            sparks = Make("FX_Sparks", addMat, sparkTex, 120, false);
            embersBurst = Make("FX_Embers", addMat, dotTex, 80, false);
        }

        static Texture2D MakeTex(int w, int h, System.Func<int, int, float> a)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a(x, y))));
            t.Apply();
            return t;
        }

        ParticleSystem Make(string name, Material mat, Texture2D tex, int max, bool loop, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = loop;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.startSpeed = 0;
            main.startSize = 1f / Res.PPU * 2f;
            var em = ps.emission; em.rateOverTime = 0;
            var shape = ps.shape; shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (mat != null) { r.sharedMaterial = new Material(mat); r.sharedMaterial.mainTexture = tex; }
            r.sortingOrder = 30000;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, Color c, float size, float life)
        {
            if (ps == null) return;
            var e = new ParticleSystem.EmitParams { position = pos, velocity = vel, startColor = c, startSize = size, startLifetime = life, applyShapeToPosition = false };
            ps.Emit(e, 1);
        }

        // ------------------------------------------------------------------ effets ponctuels

        /// <summary>Petit nuage de poussière sous les pieds.</summary>
        public void Footstep(Vector3 pos, string biome)
        {
            Color c = biome == "atlas" ? new Color(0.95f, 0.97f, 1f, 0.8f) : biome == "caves" ? new Color(0.6f, 0.42f, 0.32f, 0.8f) :
                      biome == "oasis" ? new Color(0.75f, 0.8f, 0.6f, 0.7f) : biome == "ahaggar" ? new Color(0.76f, 0.42f, 0.27f, 0.85f) :
                      biome == "corniche" ? new Color(0.95f, 0.9f, 0.8f, 0.8f) : new Color(0.89f, 0.72f, 0.5f, 0.85f);
            if (biome == "corniche" && EchoWorld.Flooded(pos)) c = new Color(0.85f, 0.97f, 0.95f, 0.9f);   // éclaboussures sur l'estran
            for (int i = 0; i < 3; i++)
                Emit(dust, pos + new Vector3(Random.Range(-0.18f, 0.18f), 0.02f, 0), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.15f, 0.45f), 0), c, Random.Range(1.5f, 2.5f) / Res.PPU, Random.Range(0.3f, 0.5f));
        }

        /// <summary>Étincelles magiques (sorts, coups critiques, objets ramassés).</summary>
        public void Sparkle(Vector3 pos, Color c, int n = 14, float speed = 1.6f)
        {
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f) * speed;
                Emit(sparks, pos, new Vector3(d.x, d.y + 0.4f, 0), c, Random.Range(3f, 5f) / Res.PPU, Random.Range(0.35f, 0.7f));
            }
        }

        public void Embers(Vector3 pos, int n = 6)
        {
            for (int i = 0; i < n; i++)
                Emit(embersBurst, pos + new Vector3(Random.Range(-0.25f, 0.25f), 0, 0), new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1.2f), 0),
                     Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.35f, 0.15f), Random.value), 2f / Res.PPU, Random.Range(0.6f, 1.2f));
        }

        // ------------------------------------------------------------------ ambiance de salle

        public void OnRoomLoaded(WorldManager wm, Transform root)
        {
            roomFx.Clear();
            var room = wm.room;
            if (room == null) return;
            float w = wm.W, h = wm.H;
            if (room.biome == "desert" || room.sand)
            {
                // sable porté par le vent, en volutes
                var ps = Ambient(root, "FX_Sand", alphaMat, dotTex, room.sand ? 160 : 60, w, h);
                var m = ps.main;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.8f, 0.55f, 0.75f), new Color(0.85f, 0.65f, 0.42f, 0.55f));
                m.startSpeed = 0; m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                m.startSize = new ParticleSystem.MinMaxCurve(1f / Res.PPU, 2.5f / Res.PPU);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(room.sand ? 4f : 2f, room.sand ? 6f : 3f); v.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.3f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                // les trois courbes orbitales doivent partager le même mode (deux constantes)
                v.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); v.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                v.orbitalZ = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                var n = ps.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 0.6f; n.scrollSpeed = 0.4f;
                ps.Play();
            }
            if (room.biome == "ahaggar" && !room.night)
            {
                // vent léger chargé de sable rouge
                var ps = Ambient(root, "FX_SableRouge", alphaMat, dotTex, 40, w, h);
                var m = ps.main;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.5f, 0.3f, 0.7f), new Color(0.7f, 0.35f, 0.22f, 0.5f));
                m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
                m.startSize = new ParticleSystem.MinMaxCurve(1f / Res.PPU, 2f / Res.PPU);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(1.5f, 2.6f); v.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.2f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                var n = ps.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.5f;
                ps.Play();
            }
            if (room.biome == "corniche")
            {
                // embruns : là où la mer touche la terre, une gerbe d'écume de temps en temps
                for (int y = 0; y < room.height; y++)
                    for (int x = 0; x < room.width; x += 2)
                    {
                        if (room.At(x, y) != '~') continue;
                        char a = room.At(x, y + 1), b = room.At(x + 1, y), d = room.At(x - 1, y);
                        bool shore = (a != '~' && a != '#' && a != '%') || (b != '~' && b != '#' && b != '%') || (d != '~' && d != '#' && d != '%');
                        if (!shore || ((x * 7 + y * 3) % 3) != 0) continue;
                        var go = new GameObject("FX_Embruns"); go.transform.SetParent(root, false);
                        go.transform.position = wm.TileCenter(x, y);
                        var ps = Make("FX_Embruns", alphaMat, dotTex, 40, true, go.transform);
                        var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
                        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.85f), new Color(0.6f, 0.9f, 0.85f, 0.7f));
                        m.startSize = new ParticleSystem.MinMaxCurve(1f / Res.PPU, 2f / Res.PPU);
                        m.gravityModifier = 0.25f;
                        var em = ps.emission; em.rateOverTime = 0;
                        em.SetBursts(new[] { new ParticleSystem.Burst(Random.Range(0f, 3f), 6, 10, 0, Random.Range(2.5f, 4.5f)) });
                        var shp = ps.shape; shp.enabled = true; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(0.8f, 0.2f, 0.1f);
                        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                        v.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); v.y = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                        ps.Play();
                    }
            }
            if (room.biome == "atlas" || room.cold)
            {
                var ps = Ambient(root, "FX_Snow", alphaMat, flakeTex, room.cold ? 140 : 70, w, h);
                var m = ps.main;
                m.startColor = new Color(1f, 1f, 1f, 0.9f);
                m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
                m.startSize = new ParticleSystem.MinMaxCurve(2f / Res.PPU, 3f / Res.PPU);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.6f); v.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.6f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                var n = ps.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 0.5f;
                ps.Play();
            }
            if (room.biome == "caves" || room.biome == "citadel")
            {
                // rayons de lumière tombant des fissures, avec poussière qui y flotte
                var rnd = new System.Random(room.id.GetHashCode());
                int rays = 2 + rnd.Next(2);
                for (int i = 0; i < rays; i++)
                {
                    float x = 2 + (float)rnd.NextDouble() * (w - 4);
                    var go = new GameObject("FX_Ray");
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(x, h - 0.2f, 0);
                    go.transform.rotation = Quaternion.Euler(0, 0, -14f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = Sprite.Create(rayTex, new Rect(0, 0, rayTex.width, rayTex.height), new Vector2(0.5f, 1f), 32f / 2.2f);
                    sr.color = new Color(1f, 0.92f, 0.7f, 0.22f);
                    sr.sortingOrder = 29000;
                    if (addMat != null) { sr.sharedMaterial = new Material(addMat); }
                    go.AddComponent<FXRayPulse>().sr = sr;
                    var ps = Make("FX_Motes", addMat, dotTex, 30, true, go.transform);
                    var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f); m.startColor = new Color(1f, 0.95f, 0.75f, 0.7f);
                    m.startSize = 1f / Res.PPU; m.simulationSpace = ParticleSystemSimulationSpace.World;
                    var em = ps.emission; em.rateOverTime = 6;
                    var shp = ps.shape; shp.enabled = true; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(1.2f, 4f, 0.1f); shp.position = new Vector3(0, -2f, 0);
                    var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                    v.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f); v.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.1f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                    ps.Play();
                }
            }
            // braises au-dessus des flammes et de la lave
            foreach (var t in wm.lights) if (t != null) EmberSource(t, new Vector3(0, 0.75f, 0), 3f);
            for (int y = 0; y < room.height; y += 3)
                for (int x = 0; x < room.width; x += 3)
                    if (room.At(x, y) == '!')
                    {
                        var go = new GameObject("FX_LavaEmbers"); go.transform.SetParent(root, false);
                        go.transform.position = wm.TileCenter(x, y);
                        EmberSource(go.transform, Vector3.zero, 2f);
                    }
        }

        ParticleSystem Ambient(Transform root, string name, Material mat, Texture2D tex, int rate, float w, float h)
        {
            var ps = Make(name, mat, tex, rate * 8, true, root);
            ps.transform.position = new Vector3(w / 2f, h / 2f, 0);
            var main = ps.main; main.loop = true; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = rate;
            var shp = ps.shape; shp.enabled = true; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(w + 4, h + 2, 0.1f);
            return ps;
        }

        void EmberSource(Transform t, Vector3 offset, float rate)
        {
            var ps = Make("FX_Embers", addMat, dotTex, 30, true, t);
            ps.transform.localPosition = offset;
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.15f));
            m.startSize = 1f / Res.PPU;
            var em = ps.emission; em.rateOverTime = rate;
            var shp = ps.shape; shp.enabled = true; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(0.3f, 0.1f, 0.1f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f); v.y = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = gr;
            ps.Play();
        }

        // ------------------------------------------------------------------ émetteurs attachés (boss des Échos)

        /// <summary>Émetteur de particules attaché à un os ou un objet : yeux qui luisent, larmes, traînée de sable, aura.</summary>
        public ParticleSystem Emitter(Transform t, Vector3 offset, bool additive, float rate, Color c0, Color c1,
                                      float life0, float life1, Vector2 vel0, Vector2 vel1, float size, float gravity = 0f, float spread = 0.15f)
        {
            var ps = Make("FX_Emetteur", additive ? addMat : alphaMat, dotTex, Mathf.Max(20, (int)(rate * life1 * 2f)), true, t);
            ps.transform.localPosition = offset;
            var m = ps.main; m.loop = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
            m.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
            m.startSize = size / Res.PPU;
            m.gravityModifier = gravity;
            var em = ps.emission; em.rateOverTime = rate;
            var shp = ps.shape; shp.enabled = true; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(spread, spread, 0.1f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(vel0.x, vel1.x); v.y = new ParticleSystem.MinMaxCurve(vel0.y, vel1.y); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = gr;
            ps.Play();
            return ps;
        }

        /// <summary>Gerbe ponctuelle (impact, point faible brisé).</summary>
        public void Burst(Vector3 pos, Color c, int n, float speed, float life = 0.6f)
        {
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitCircle.normalized * Random.Range(0.3f, 1f) * speed;
                Emit(sparks, pos, new Vector3(d.x, d.y, 0), c, Random.Range(2f, 4f) / Res.PPU, Random.Range(life * 0.6f, life));
            }
        }

        // ------------------------------------------------------------------ suivi des pas

        void Update()
        {
            var p = PlayerController.I;
            var wm = WorldManager.I;
            if (p == null || wm == null || wm.room == null || Game.I.State != GameState.Playing) return;
            var pos = p.transform.position;
            float moved = (pos - lastStep).magnitude;
            stepT -= Time.deltaTime;
            if (moved > 0.42f && stepT <= 0) { Footstep(pos, wm.room.biome); lastStep = pos; stepT = 0.12f; }
            else if (moved > 3f) lastStep = pos;
        }
    }

    /// <summary>Rayon de lumière qui respire doucement.</summary>
    public class FXRayPulse : MonoBehaviour
    {
        public SpriteRenderer sr;
        float seed;
        void Awake() { seed = Random.value * 6f; }
        void Update() { if (sr != null) { var c = sr.color; c.a = 0.16f + 0.07f * Mathf.Sin(Time.time * 0.8f + seed); sr.color = c; } }
    }
}
