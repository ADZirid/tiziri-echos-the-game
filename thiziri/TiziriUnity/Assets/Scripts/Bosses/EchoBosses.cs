// =============================================================================
//  EchoBosses.cs — boss articulés des Échos du Tamazgha.
//
//  RigBoss : un boss fait de pièces (planche « boss_<id>_parts ») assemblées en
//  squelette. Chaque os est un Transform avec son sprite, pivot à l'articulation.
//  L'animation est procédurale :
//    · poses (angles cibles par os) atteintes en douceur ;
//    · respiration (torse) et flottement ;
//    · étirement / écrasement (ressort amorti sur l'échelle du squelette) ;
//    · recul quand le boss est touché ;
//    · chaînes à ressort (voile, écume, pans du tagelmust) qui suivent le
//      mouvement avec un léger retard, sans images clés.
//  Effets : particules attachées aux os (FX.Emitter), lumières 2D attachées aux os
//  et ombres portées (Shadow Caster 2D) sous URP.
//
//  Tanit, déesse de la fertilité et de la guerre (sanctuaire de la Corniche), 4 phases :
//    fertilité (lianes, régénération), guerre (lance, charge au bouclier),
//    bénédiction (gardiens invoqués), colère (combo, immunité après la charge).
//  Ahilal / Auyyr, dieu de la lune et de la nuit (cratère de l'Ahaggar), 4 phases :
//    lune (rayons), étoiles (étoiles filantes), nuit (il boit la lumière : seuls ses
//    sceaux éclairés sont vulnérables), éclipse (invulnérable 5 s, puis assaut final).
// =============================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if TIZIRI_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Tiziri
{
    public class Bone
    {
        public string name;
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 basePos;
        public float rot;               // angle courant (pose), en degrés
        public float spring, springVel; // ressort des chaînes
        public Vector3 scale = Vector3.one;
        public bool flip;               // parité des miroirs depuis la racine (pièces dessinées retournées dans le PSB)
        public string part0;            // pièce de départ (calque visible du PSB)
    }

    public abstract class RigBoss : BossBase
    {
        protected Transform rig;
        protected readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        protected readonly List<List<Bone>> chains = new List<List<Bone>>();
        protected readonly Dictionary<string, float> target = new Dictionary<string, float>();
        protected string pose = "idle";
        protected float poseT, clock, alpha = 1f;
        float squash, squashVel, flashT, recoil;
        Vector2 recoilDir;
        Sheet parts;
        Dictionary<string, object> partsMeta;
        readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        readonly Dictionary<Bone, float> lastWorldAngle = new Dictionary<Bone, float>();
        protected float riseOffset;    // cinématique d'apparition : le squelette sort du sol / de l'eau

        // ---------------------------------------------------------------- construction

        // ---------------------------------------------------------------- PSB (2D PSD Importer)
        // Quand Resources/Bosses/boss_<id>.psb existe (importé en mode personnage) avec le plan
        // boss_<id>_layout.json qu'écrit Tiziri > HD-2D > 5. Préparer les boss, le dessin des pièces
        // et la position des os viennent du PSB : on peut retoucher le dessin dans un logiciel de
        // dessin et déplacer les os dans le Skinning Editor (puis relancer « Exporter le plan »).
        // Sinon, la planche de pièces sert, comme avant. L'animation reste pilotée par le code.

        /// <summary>Désactivable pour comparer avec la planche de pièces.</summary>
        public static bool UsePSB = true;
        bool psb;
        readonly Dictionary<string, Vector2> psbBone = new Dictionary<string, Vector2>();   // os → position dans le document (px)
        readonly Dictionary<string, Vector2> psbPiece = new Dictionary<string, Vector2>();  // calque → coin bas gauche dans le document (px)
        readonly Dictionary<string, Sprite> psbSrc = new Dictionary<string, Sprite>();
        public bool FromPSB { get { return psb; } }

        void LoadPSB()
        {
            psb = false;
            if (!UsePSB) return;
            var layout = Resources.Load<TextAsset>("Bosses/boss_" + id + "_layout");
            if (layout == null) return;
            foreach (var sp in Resources.LoadAll<Sprite>("Bosses/boss_" + id)) psbSrc[sp.name] = sp;
            var d = J.O(MiniJson.Parse(layout.text));
            foreach (var o in J.A(d, "bones")) { var b = J.O(o); psbBone[J.S(b, "name")] = new Vector2(J.F(b, "x"), J.F(b, "y")); }
            foreach (var o in J.A(d, "pieces")) { var c = J.O(o); psbPiece[J.S(c, "name")] = new Vector2(J.F(c, "x"), J.F(c, "y")); }
            if (psbSrc.Count == 0 || psbBone.Count == 0) return;
            foreach (var sp in psbSrc.Values)
            {
                // une seule texture (mosaïque) pour tout le PSB : elle doit être lisible pour les normal maps
                if (!sp.texture.isReadable)
                {
                    Debug.LogWarning("[Tiziri] PSB du boss " + id + " non lisible : lancer Tiziri > HD-2D > 5. Préparer les boss.");
                    return;
                }
                break;
            }
            psb = true;
        }

        /// <summary>Sprite du calque « os.pièce » du PSB, avec son pivot ramené sur l'articulation de l'os.</summary>
        Sprite PsbPiece(string bone, string part)
        {
            string key = bone + "." + part;
            Sprite s;
            if (cache.TryGetValue("psb:" + key, out s)) return s;
            Sprite src; Vector2 corner, joint;
            if (!psbSrc.TryGetValue(key, out src) || !psbPiece.TryGetValue(key, out corner) || !psbBone.TryGetValue(bone, out joint)) return null;
            var r = src.rect;
            Vector2 pivotPx = joint - corner;   // articulation, en pixels depuis le coin bas gauche du calque
            s = NormalMaps.Create(src.texture, r, new Vector2(pivotPx.x / r.width, pivotPx.y / r.height), src.texture.width, src.texture.height, false);
            s.name = id + "_" + key;
            cache["psb:" + key] = s;
            return s;
        }

        /// <summary>Applique une pièce à un os : calque du PSB s'il existe, sinon case de la planche.</summary>
        void ApplyPiece(Bone b, string part)
        {
            if (b.sr == null) return;
            var ps = psb ? PsbPiece(b.name, part) : null;
            b.sr.sprite = ps != null ? ps : Part(part);
            // le PSB contient déjà les pièces retournées : le retournement de l'os les remet à l'endroit
            b.sr.flipX = ps != null && b.flip;
        }

        protected override void CreateVisual()
        {
            anim = null;
            parts = Res.GetSheet("boss_" + id + "_parts");
            partsMeta = J.D(Res.Meta("boss_" + id + "_parts"), "parts");
            LoadPSB();
            var go = new GameObject("Squelette");
            go.transform.SetParent(transform, false);
            rig = go.transform;
            // le boss entier est trié comme un seul objet (selon ses pieds), ses pièces selon leur ordre
            transform.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            BuildRig();
        }

        protected abstract void BuildRig();

        protected Sprite Part(string name)
        {
            Sprite s;
            if (cache.TryGetValue(name, out s)) return s;
            var m = J.L(J.Get(partsMeta, name));
            if (m.Count < 4) { Debug.LogWarning("[Tiziri] pièce de boss inconnue : " + name); return null; }
            int col = (int)(double)m[0], row = (int)(double)m[1];
            float px = (float)(double)m[2], py = (float)(double)m[3];
            var r = new Rect(col * parts.fw, parts.tex.height - (row + 1) * parts.fh, parts.fw, parts.fh);
            s = NormalMaps.Create(parts.tex, r, new Vector2(px / parts.fw, py / parts.fh), parts.fw, parts.fh, false);
            s.name = id + "_" + name;
            cache[name] = s;
            return s;
        }

        /// <summary>Ajoute un os : position en pixels par rapport à l'os parent (ou au pied du boss).</summary>
        protected Bone AddBone(string name, string part, Bone parent, Vector2 posPx, int order, bool mirror = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent.t : rig, false);
            var b = new Bone { name = name, t = go.transform, basePos = posPx / Res.PPU, part0 = part };
            b.flip = (parent != null && parent.flip) != mirror;
            // position de l'os : celle du PSB (relative au parent) si l'os y figure, la racine restant au pied du boss
            Vector2 w, pw;
            if (psb && parent != null && psbBone.TryGetValue(name, out w) && psbBone.TryGetValue(parent.name, out pw))
            {
                Vector2 d = (w - pw) / Res.PPU;
                b.basePos = new Vector2(parent.flip ? -d.x : d.x, d.y);
            }
            go.transform.localPosition = b.basePos;
            if (mirror) b.scale = new Vector3(-1, 1, 1);
            go.transform.localScale = b.scale;
            if (!string.IsNullOrEmpty(part))
            {
                b.sr = go.AddComponent<SpriteRenderer>();
                b.sr.sortingOrder = order;
                ApplyPiece(b, part);
            }
            bones[name] = b;
            return b;
        }

        protected List<Bone> Chain(params Bone[] b) { var l = new List<Bone>(b); chains.Add(l); return l; }

        protected void SetPart(string bone, string part)
        {
            Bone b;
            if (bones.TryGetValue(bone, out b) && b.sr != null) ApplyPiece(b, part);
        }

        protected Vector2 BonePos(string bone, Vector2 localPx)
        {
            Bone b;
            return bones.TryGetValue(bone, out b) ? (Vector2)b.t.TransformPoint(localPx / Res.PPU) : Center;
        }

        // ---------------------------------------------------------------- poses et animation

        public override void Pose(string name, bool restart = true)
        {
            if (name == pose && !restart) return;
            pose = name; poseT = 0;
            if (name == "rise") riseOffset = -2.5f;
        }

        protected override void FlashHit()
        {
            flashT = 0.14f;
            var p = PlayerController.I;
            recoilDir = p != null ? ((Vector2)transform.position - p.Feet).normalized : Vector2.up;
            recoil = 1f;
            Squash(-0.12f);
        }

        /// <summary>Impulsion sur le ressort d'échelle : positif = étirement, négatif = écrasement.</summary>
        protected void Squash(float amount) { squashVel += amount * 14f; }

        /// <summary>Angles cibles (degrés) de chaque os pour la pose courante.</summary>
        protected abstract void PoseTargets(string pose, float t, Dictionary<string, float> tgt);

        protected virtual void AnimateExtra(float dt) { }

        void LateUpdate()
        {
            if (rig == null) return;
            float dt = Time.deltaTime;
            clock += dt; poseT += dt;
            target.Clear();
            PoseTargets(pose, poseT, target);
            foreach (var kv in bones)
            {
                var b = kv.Value;
                float tg;
                if (!target.TryGetValue(kv.Key, out tg)) tg = 0f;
                b.rot = Mathf.LerpAngle(b.rot, tg, 1f - Mathf.Exp(-dt * 10f));
            }
            // chaînes à ressort : chaque segment réagit à la rotation de son parent avec un temps de retard
            foreach (var ch in chains)
                for (int i = 0; i < ch.Count; i++)
                {
                    var b = ch[i];
                    var parent = b.t.parent;
                    float pa = parent != null ? parent.eulerAngles.z : 0f;
                    float last;
                    if (!lastWorldAngle.TryGetValue(b, out last)) last = pa;
                    float angVel = Mathf.DeltaAngle(last, pa) / Mathf.Max(dt, 0.0001f);
                    lastWorldAngle[b] = pa;
                    float wave = Mathf.Sin(clock * 2.4f - i * 0.9f) * (5f + i * 2.5f);
                    float tgt = -angVel * 0.035f + wave;
                    b.springVel += ((tgt - b.spring) * 60f - b.springVel * 9f) * dt;
                    b.spring = Mathf.Clamp(b.spring + b.springVel * dt, -50f, 50f);
                }
            foreach (var b in bones.Values)
            {
                b.t.localRotation = Quaternion.Euler(0, 0, b.rot + b.spring);
                b.t.localPosition = b.basePos;
            }
            // respiration, étirement / écrasement, recul
            squashVel += (-squash * 120f - squashVel * 10f) * dt;
            squash = Mathf.Clamp(squash + squashVel * dt, -0.35f, 0.35f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 5f);
            riseOffset = Mathf.MoveTowards(riseOffset, 0f, dt * 1.6f);
            rig.localScale = new Vector3(1f - squash * 0.5f, 1f + squash, 1f);
            rig.localPosition = (Vector3)(recoilDir * 0.12f * recoil) + new Vector3(0, riseOffset + Hover(), 0);
            AnimateExtra(dt);
            // teinte : éclair de coup, transparence (apparition / mort)
            Color c = flashT > 0 ? new Color(1f, 0.55f, 0.55f, alpha) : new Color(1, 1, 1, alpha);
            if (flashT > 0) flashT -= dt;
            foreach (var b in bones.Values) if (b.sr != null && b.sr.enabled) { var cc = c * PartTint(b); cc.a = c.a * PartAlpha(b); b.sr.color = cc; }
        }

        protected virtual float Hover() { return 0f; }
        protected virtual float PartAlpha(Bone b) { return 1f; }
        /// <summary>Teinte propre à une pièce (statue d'or de Tanit…).</summary>
        protected virtual Color PartTint(Bone b) { return Color.white; }

        protected override void OnDeathStart() { StartCoroutine(FadeOut()); }

        IEnumerator FadeOut()
        {
            float t = 0;
            while (t < 2.2f) { t += Time.unscaledDeltaTime; alpha = Mathf.Clamp01(1f - t / 2.2f); riseOffset = -t * 0.6f; yield return null; }
        }

        protected IEnumerator Telegraph(string p, float t) { Pose(p); yield return Wait(t); }

        protected int CountAlive(string enemyId)
        {
            int n = 0;
            foreach (var e in WorldManager.I.enemies) if (e != null && e.alive && e.def.id == enemyId) n++;
            return n;
        }

        protected bool Once(string flag)
        {
            if (Game.I.Has(flag)) return false;
            Game.I.Set(flag);
            return true;
        }

#if TIZIRI_URP
        protected Light2D Light(string bone, Vector2 offsetPx, Color c, float radius, float intensity)
        {
            Bone b;
            if (!bones.TryGetValue(bone, out b)) return null;
            return HD2D.Point(b.t, offsetPx / Res.PPU, c, radius, intensity, false);
        }
#endif
    }

    // =====================================================================================
    //  Tanit, déesse de la fertilité et de la guerre
    // =====================================================================================
    //  Phase fertilité (100-75 %)  : lianes-pièges toutes les 4 s ; se soigne doucement
    //  Phase guerre (75-50 %)      : coup de lance toutes les 2 s, charge au bouclier toutes les 5 s
    //  Phase bénédiction (50-25 %) : invoque deux gardiens toutes les 10 s (et garde sa lance)
    //  Phase colère (< 25 %)       : combo toutes les 1,5 s ; immunisée 3 s après chaque charge
    //  Mort : elle se change en statue d'or.
    public class TanitBoss : RigBoss
    {
        float vineT = 1.5f, spearT = 2f, chargeT = 3f, blessT = 0.5f, comboT = 1.5f, regenT, immuneT, statue;
        int combo;
        ParticleSystem gold;
        Behaviour vfxGold, vfxRed;      // VFX Graph (particules d'or, colère) ; null si indisponible
#if TIZIRI_URP
        Light2D symbol, eyeL, eyeR;
#endif

        public override string TifName { get { return "ⵜⴰⵏⵉⵜ"; } }
        protected override string BossMusic { get { return "boss_tanit"; } }
        protected override int PhaseFor(int hp, int max) { return hp <= max / 4 ? 4 : hp <= max / 2 ? 3 : hp <= max * 3 / 4 ? 2 : 1; }

        protected override void Init(string bid)
        {
            base.Init(bid);
            contactR = 0.75f;
            GetComponent<CircleCollider2D>().offset = new Vector2(0, 1.4f);
        }

        protected override void BuildRig()
        {
            var hip = AddBone("hanche", "skirt", null, new Vector2(0, 38), 9);
            var thL = AddBone("cuisseG", "thigh", hip, new Vector2(-5, -2), 7);
            AddBone("tibiaG", "shin", thL, new Vector2(0, -18), 7);
            var thR = AddBone("cuisseD", "thigh", hip, new Vector2(5, -2), 8);
            AddBone("tibiaD", "shin", thR, new Vector2(0, -18), 8);
            var torso = AddBone("torse", "torso", hip, new Vector2(0, 2), 10);
            var head = AddBone("tete", "head_calm", torso, new Vector2(0, 31), 13);
            var b0 = AddBone("tresse0", "braid0", head, new Vector2(0, 22), 3);
            var b1 = AddBone("tresse1", "braid1", b0, new Vector2(0, -14), 2);
            var b2 = AddBone("tresse2", "braid2", b1, new Vector2(0, -14), 1);
            Chain(b0, b1, b2);
            var shL = AddBone("epauleG", "arm", torso, new Vector2(-12, 28), 12, true);
            var elL = AddBone("coudeG", "forearm", shL, new Vector2(0, -16), 12);
            AddBone("bouclier", "shield", elL, new Vector2(0, -15), 14);
            var shR = AddBone("epauleD", "arm", torso, new Vector2(12, 28), 11);
            var elR = AddBone("coudeD", "forearm", shR, new Vector2(0, -16), 11);
            AddBone("lance", "spear", elR, new Vector2(0, -15), 15);
            if (FX.I != null)
                gold = FX.I.Emitter(torso.t, new Vector3(0, 16 / Res.PPU, 0), true, 6f, new Color(1f, 0.84f, 0.2f, 0.9f), new Color(0.85f, 0.65f, 0.13f, 0.7f),
                                    0.6f, 1.2f, new Vector2(-0.3f, 0.3f), new Vector2(0.3f, 0.9f), 1.4f, 0f, 1.1f);
#if TIZIRI_URP
            symbol = Light("torse", new Vector2(0, 17), new Color(1f, 0.84f, 0.3f), 1.6f, 0.6f);
            eyeL = Light("tete", new Vector2(-4, 14), new Color(1f, 0.25f, 0.15f), 0.6f, 0f);
            eyeR = Light("tete", new Vector2(4, 14), new Color(1f, 0.25f, 0.15f), 0.6f, 0f);
            HD2D.CastShadow(torso.t.gameObject);
            HD2D.CastShadow(hip.t.gameObject);
#endif
            // VFX Graph : poussière d'or, et colère rouge prête pour la dernière phase
            vfxGold = BossVFX.Attach(transform, "tanit_or", new Vector2(0, 1.2f), 9, true);
            vfxRed = BossVFX.Attach(transform, "tanit_rouge", new Vector2(0, 1.6f), 15, false);
        }

        protected override void PoseTargets(string p, float t, Dictionary<string, float> g)
        {
            float br = Mathf.Sin(clock * 2.2f);
            // lance tenue droite, bouclier devant
            float shL = 30 + 3 * br, elL = 70, shR = 8 + 2 * br, elR = -10, spear = 10, shield = 0;
            float torso = 1.5f * Mathf.Sin(clock * 1.2f), head = 2 * Mathf.Sin(clock * 0.9f), legL = 0, legR = 0, knee = 0;
            // pas de marche selon la vitesse
            float v = rb != null ? rb.linearVelocity.magnitude : 0f;
            if (v > 0.3f) { legL = 22 * Mathf.Sin(clock * 9f); legR = -legL; knee = 12; }
            switch (p)
            {
                case "fertility":   // bras levés : les lianes jaillissent
                    shL = shR = 150; elL = elR = -15; head = -10; spear = 0; break;
                case "thrust_ready":
                    shR = 120; elR = -80; spear = 90; torso = -6; break;
                case "thrust":      // coup de lance vers l'avant
                    shR = 80 - Mathf.Min(1, t * 8) * 10; elR = 0; spear = 90; torso = 12; legL = -20; legR = 25; break;
                case "charge":      // tête baissée derrière le bouclier
                    torso = 18; head = 10; shL = 80; elL = 20; shield = -20; shR = 40; elR = 30; spear = 70; legL = 30 * Mathf.Sin(clock * 14f); legR = -legL; knee = 18; break;
                case "bless":       // bras ouverts, tête levée vers le ciel
                    shL = shR = 115; elL = elR = 10; head = -16; torso = -4; spear = 0; break;
                case "wrath":       // fureur : la lance tournoie
                    shR = 100 + 60 * Mathf.Sin(clock * 14f); elR = -20; spear = clock * 900f % 360f; torso = 6 * Mathf.Sin(clock * 7f); head = 6; break;
                case "rise":
                    head = 14 - Mathf.Min(1, t) * 14; shL = shR = 60 - Mathf.Min(1, t) * 40; break;
                case "death":
                    head = 4; torso = 2; break;
            }
            g["torse"] = torso; g["tete"] = head;
            g["epauleG"] = shL; g["coudeG"] = elL; g["bouclier"] = shield;
            g["epauleD"] = shR; g["coudeD"] = elR; g["lance"] = spear;
            g["cuisseG"] = legL; g["cuisseD"] = legR; g["tibiaG"] = -knee; g["tibiaD"] = -knee;
        }

        protected override Color PartTint(Bone b)
        {
            // mort : elle se change en statue d'or
            return statue > 0 ? Color.Lerp(Color.white, new Color(1f, 0.82f, 0.25f), statue) : Color.white;
        }

        protected override void AnimateExtra(float dt)
        {
            immuneT -= dt;
            invulnerable = immuneT > 0 && !dying;
            SetPart("tete", phase >= 4 ? "head_wrath" : "head_calm");
            SetPart("torse", pose == "bless" || phase == 3 ? "torso_glow" : "torso");
            SetPart("bouclier", immuneT > 0 ? "shield_glow" : "shield");
#if TIZIRI_URP
            if (symbol != null) symbol.intensity = Mathf.Lerp(symbol.intensity, (pose == "bless" ? 1.6f : phase == 3 ? 1.1f : 0.6f) * alpha, dt * 4f);
            float eyes = phase >= 4 ? 1.1f : 0f;
            if (eyeL != null) eyeL.intensity = Mathf.Lerp(eyeL.intensity, eyes * alpha, dt * 5f);
            if (eyeR != null) eyeR.intensity = eyeL != null ? eyeL.intensity : 0f;
#endif
            // phase fertilité : la déesse se régénère doucement (fiche : 5 PV/s)
            if (started && !dying && phase == 1 && health.hp < health.max)
            {
                regenT += dt;
                if (regenT > 3f) { regenT = 0; health.hp++; CombatSystem.I.Popup(Center + Vector2.up * 0.8f, "+1", Pal.Turquoise); }
            }
        }

        public override void Hit(DamageInfo d)
        {
            if (invulnerable && started && !dying)
            {
                CombatSystem.I.Popup(Center + Vector2.up, "Le bouclier de Tanit repousse le coup", Pal.Or);
                AudioManager.I.Sfx("shield_bash", 0.6f, 1.2f);
                return;
            }
            base.Hit(d);
        }

        protected override IEnumerator Brain()
        {
            EchoWorld.TideTarget = 0f;
            while (true)
            {
                if (Game.Playing)
                {
                    float dt = Time.deltaTime;
                    vineT -= dt; spearT -= dt; chargeT -= dt; blessT -= dt; comboT -= dt;
                }
                switch (phase)
                {
                    case 1:
                        if (vineT <= 0) { vineT = 4f; yield return Vines(4); }
                        else yield return Stalk(1.2f);
                        break;
                    case 2:
                        if (chargeT <= 0) { chargeT = 5f; yield return Charge(); }
                        else if (spearT <= 0 && Near(2.8f)) { spearT = 2f; yield return Thrust(2); }
                        else yield return Stalk(1.8f);
                        break;
                    case 3:
                        if (blessT <= 0) { blessT = 10f; yield return Bless(); }
                        else if (spearT <= 0 && Near(2.8f)) { spearT = 2.5f; yield return Thrust(2); }
                        else yield return Stalk(1.6f);
                        break;
                    default:
                        if (comboT <= 0)
                        {
                            comboT = 1.5f;
                            int k = combo++ % 3;
                            if (k == 0) yield return Thrust(3);
                            else if (k == 1) { yield return Charge(); immuneT = 3f; }
                            else yield return SpinStrike();
                        }
                        else yield return Stalk(2.2f);
                        break;
                }
                yield return null;
            }
        }

        bool Near(float d) { return P != null && Vector2.Distance(P.Feet, transform.position) < d; }

        /// <summary>Avance vers la gardienne pendant une fraction de seconde (marche).</summary>
        IEnumerator Stalk(float speed)
        {
            Pose("idle", false);
            float e = 0;
            while (e < 0.25f && P != null)
            {
                if (Game.Playing)
                {
                    e += Time.deltaTime;
                    if (Vector2.Distance(P.Feet, transform.position) > 1.6f)
                        rb.MovePosition(Vector2.MoveTowards(transform.position, P.Feet, speed * Time.deltaTime));
                }
                yield return null;
            }
        }

        IEnumerator Vines(int n)
        {
            Pose("fertility"); Squash(0.15f);
            AudioManager.I.Sfx("vines", 0.9f);
            var spots = new List<Vector2>();
            for (int k = 0; k < n; k++)
            {
                Vector2 at = k == 0 && P != null ? P.Feet : ArenaPoint();
                spots.Add(at);
                CombatSystem.I.SpawnFx("dust", at, 0.9f, 1.1f).SetTint(new Color(0.3f, 0.6f, 0.2f, 0.9f));
            }
            yield return Wait(0.8f);
            foreach (var at in spots) TanitTentacle.Make(Part("vine"), at, phase);
            if (Once("tip_tanit_liane")) Game.Notify("Les lianes de Tanit agrippent : tranche-les ou esquive !");
            yield return Wait(0.5f);
            Pose("idle");
        }

        IEnumerator Thrust(int dmg)
        {
            if (P != null && Vector2.Distance(P.Feet, transform.position) > 2.2f)
                yield return MoveTo(Vector2.MoveTowards(transform.position, P.Feet, 1.5f), 3f, 0.5f);
            Pose("thrust_ready");
            yield return Wait(0.35f);
            Pose("thrust"); Squash(0.2f);
            AudioManager.I.Sfx("spear_thrust");
            Vector2 tip = BonePos("lance", new Vector2(0, 30));
            CombatSystem.I.SpawnFx("spark", tip, 0.3f, 1.2f);
            if (P != null && (Vector2.Distance(P.Center, tip) < 1.3f || Vector2.Distance(P.Feet, transform.position) < 2.6f) && !P.IsDashing)
                CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = dmg, knockback = 9, source = transform.position });
            yield return Wait(0.4f);
            Pose("idle");
        }

        IEnumerator Charge()
        {
            if (P == null) yield break;
            Pose("charge");
            SetPart("bouclier", "shield_glow");
            yield return Wait(0.55f);
            AudioManager.I.Sfx("shield_bash", 0.9f, 0.8f);
            Vector2 dir = (P.Feet - (Vector2)transform.position).normalized;
            Vector2 target = (Vector2)transform.position + dir * 8f;
            target.x = Mathf.Clamp(target.x, 1.5f, WorldManager.I.W - 1.5f);
            target.y = Mathf.Clamp(target.y, 1.5f, WorldManager.I.H - 2.5f);
            float e = 0;
            while (Vector2.Distance(transform.position, target) > 0.2f && e < 1.2f)
            {
                if (Game.Playing)
                {
                    e += Time.deltaTime;
                    rb.MovePosition(Vector2.MoveTowards(transform.position, target, 9f * Time.deltaTime));
                    if (FX.I != null && Random.value < 0.5f) FX.I.Burst(transform.position, new Color(1f, 0.84f, 0.3f), 2, 1f);
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 1.2f && !P.IsDashing)
                        CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 3, knockback = 12, source = transform.position });
                }
                yield return null;
            }
            CameraController.I.Shake(0.35f, 0.1f);
            AudioManager.I.Sfx("shield_bash", 1f, 0.7f);
            Pose("idle");
        }

        IEnumerator Bless()
        {
            Pose("bless");
            AudioManager.I.Sfx("blessing");
            if (FX.I != null) FX.I.Burst(Center, new Color(1f, 0.84f, 0.3f), 30, 2.5f, 0.9f);
            var pts = new[] { (Vector2)transform.position + new Vector2(-2.5f, -1f), (Vector2)transform.position + new Vector2(2.5f, -1f) };
            foreach (var pt in pts) CombatSystem.I.SpawnFx("heal", pt, 0.9f, 1.4f);
            yield return Wait(0.9f);
            EnemyDef def;
            if (DB.Enemies.TryGetValue("guardian", out def))
                foreach (var pt in pts)
                {
                    if (CountAlive("guardian") >= 2) break;
                    char c = WorldManager.I.TileAt(pt);
                    if (WorldManager.IsSolidTile(c) || WorldManager.IsGap(c)) continue;
                    Enemy.Spawn(def, pt, WorldManager.I.roomRoot);
                }
            if (Once("tip_tanit_gardiens")) Game.Notify("Tanit bénit ses gardiens et les appelle à son secours !");
            yield return Wait(0.6f);
            Pose("idle");
        }

        IEnumerator SpinStrike()
        {
            Pose("wrath");
            AudioManager.I.Sfx("spear_thrust", 1f, 0.7f);
            yield return Wait(0.3f);
            for (int k = 0; k < 2; k++)
            {
                Ring("moonshard", 10, 4.5f, 3, Time.time + k * 0.3f);
                yield return Wait(0.3f);
            }
            if (P != null && Vector2.Distance(P.Feet, transform.position) < 2.4f && !P.IsDashing)
                CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 3, knockback = 10, source = transform.position });
            Pose("idle");
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("Tanit lève sa lance : la déesse de la guerre s'éveille !");
            if (p == 3) Game.Notify("Le signe de Tanit rayonne : elle bénit ses gardiens.");
            if (p == 4)
            {
                Game.Notify("La colère de Tanit éclate !");
                if (vfxRed != null) BossVFX.Play(vfxRed, true);
                if (gold != null) { var em = gold.emission; em.rateOverTime = 14f; }
            }
        }

        protected override void OnDeathStart()
        {
            // pas de fondu : la déesse se fige en statue d'or
            StartCoroutine(Statue());
            BossVFX.Play(vfxGold, false); BossVFX.Play(vfxRed, false);
            if (gold != null) { var em = gold.emission; em.rateOverTime = 0f; }
            foreach (var t in FindObjectsByType<TanitTentacle>(FindObjectsSortMode.None)) Destroy(t.gameObject);
        }

        IEnumerator Statue()
        {
            float t = 0;
            AudioManager.I.Sfx("blessing", 1f, 0.6f);
            while (t < 2f)
            {
                t += Time.unscaledDeltaTime;
                statue = Mathf.Clamp01(t / 1.6f);
                if (FX.I != null && Random.value < 0.3f) FX.I.Burst(Center + Random.insideUnitCircle, new Color(1f, 0.84f, 0.3f), 2, 0.8f);
                yield return null;
            }
        }
    }

    /// <summary>Liane de fertilité (Tanit) : surgit, ondule, agrippe au contact (ralentit), puis se fane.
    /// Tiziri peut la trancher : quelques coups la font disparaître avant la fin.</summary>
    public class TanitTentacle : MonoBehaviour
    {
        SpriteRenderer sr;
        Transform body;
        float t, life = 3.2f, hitT, seed, flashT;
        int hp = 2;
        bool down;

        public static void Make(Sprite s, Vector2 at, int phase)
        {
            if (s == null) return;
            var go = new GameObject("Liane");
            go.transform.SetParent(WorldManager.I.roomRoot, false);
            go.transform.position = at;
            var tt = go.AddComponent<TanitTentacle>();
            tt.hp = phase >= 2 ? 3 : 2;
            // la racine garde une échelle de 1 (zone de coup stable), le corps visible pousse
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;
            col.offset = new Vector2(0, 0.55f);
            var b = new GameObject("Corps");
            b.transform.SetParent(go.transform, false);
            tt.body = b.transform;
            tt.sr = b.AddComponent<SpriteRenderer>();
            tt.sr.sprite = s;
            tt.sr.sortingOrder = Mathf.RoundToInt(-at.y * 10);
            tt.seed = Random.value * 6f;
            b.transform.localScale = new Vector3(1, 0, 1);
            CombatSystem.I.SpawnFx("dust", at + Vector2.up * 0.2f, 0.5f, 1.1f);
        }

        /// <summary>Hauteur de pousse (0 = sous terre, 1 = dressée).</summary>
        float Up { get { return Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((life - t) / 0.4f); } }

        /// <summary>Coup d'épée ou sort de Tiziri.</summary>
        public void Hit()
        {
            if (down || Up < 0.5f) return;
            hp--;
            flashT = 0.12f;
            if (FX.I != null) FX.I.Burst((Vector2)transform.position + Vector2.up * 0.6f, new Color(0.3f, 0.69f, 0.31f), 6, 1.2f);
            if (hp > 0) return;
            // tranchée : elle se fane aussitôt et n'agrippe plus
            down = true;
            t = Mathf.Max(t, life - 0.4f);
            AudioManager.I.Sfx("vines", 0.6f, 1.4f);
        }

        void Update()
        {
            if (!Game.Playing) return;
            t += Time.deltaTime;
            float up = Up;
            body.localScale = new Vector3(1, up, 1);
            body.localRotation = Quaternion.Euler(0, 0, 7f * Mathf.Sin(t * 3f + seed));
            flashT -= Time.deltaTime;
            sr.color = flashT > 0 ? new Color(1f, 0.6f, 0.6f) : Color.white;
            hitT -= Time.deltaTime;
            var p = PlayerController.I;
            if (!down && p != null && up > 0.6f && hitT <= 0 && Vector2.Distance(p.Feet, transform.position) < 0.65f)
            {
                hitT = 1f;
                if (CombatSystem.I.ApplyDamage(p.health, new DamageInfo { amount = 1, knockback = 3, source = transform.position }) > 0)
                    p.health.AddStatus(Status.Slow, 2f);
            }
            if (t >= life) Destroy(gameObject);
        }
    }

    // =====================================================================================
    //  Ahilal (Auyyr), dieu de la lune et de la nuit
    // =====================================================================================
    //  Phase lune (100-75 %)    : rayons de lune (zones de dégâts) toutes les 3 s
    //  Phase étoiles (75-50 %)  : étoiles filantes (projectiles rapides) toutes les 2 s
    //  Phase nuit (50-25 %)     : il boit la lumière (vision réduite) ; attaque toutes les 2,5 s ;
    //                             seuls ses sceaux d'étoile éclairés par la lampe ou un brasero sont vulnérables
    //  Phase éclipse (< 25 %)   : invulnérable 5 s, puis combo toutes les 1,5 s (ombres doubles comprises)
    //  Mort : il se dissipe en brume.
    public class AhilalBoss : RigBoss
    {
        int broken, combo;
        float hintT, rayT = 1.5f, starT = 1f, nightT = 2.5f, comboT, eclipseT;
        readonly string[] weak = { "faible0", "faible1", "faible2" };
        ParticleSystem mist, starDust;
        Behaviour vfxVoid;              // VFX Graph (vide de la nuit) ; null si indisponible
#if TIZIRI_URP
        Light2D eyes, moonGlow;
        readonly Light2D[] weakLights = new Light2D[3];
#endif

        public override string TifName { get { return "ⴰⵢⵢⵓⵔ"; } }
        protected override string BossMusic { get { return "boss_ahilal"; } }
        protected override int PhaseFor(int hp, int max) { return hp <= max / 4 ? 4 : hp <= max / 2 ? 3 : hp <= max * 3 / 4 ? 2 : 1; }
        protected override float Hover() { return 0.12f * Mathf.Sin(clock * 1.1f); }
        bool Eclipsed { get { return eclipseT > 0; } }

        protected override void Init(string bid)
        {
            base.Init(bid);
            contactR = 0.9f;
            GetComponent<CircleCollider2D>().offset = new Vector2(0, 1.6f);
        }

        protected override void BuildRig()
        {
            var b = AddBone("base", "skirt", null, new Vector2(0, 52), 8);
            var body = AddBone("corps", "body", b, new Vector2(0, 0), 10);
            var head = AddBone("tete", "head", body, new Vector2(0, 33), 12);
            var m0 = AddBone("meche0", "hair0", head, new Vector2(-3, 24), 4);
            var m1 = AddBone("meche1", "hair1", m0, new Vector2(-5, 15), 3);
            var m2 = AddBone("meche2", "hair2", m1, new Vector2(-5, 14), 2);
            Chain(m0, m1, m2);
            var shL = AddBone("epauleG", "arm", body, new Vector2(-13, 30), 11, true);
            AddBone("coudeG", "forearm", shL, new Vector2(0, -16), 11);
            var shR = AddBone("epauleD", "arm", body, new Vector2(13, 30), 13);
            var elR = AddBone("coudeD", "forearm", shR, new Vector2(0, -16), 13);
            AddBone("croissant", "crescent", elR, new Vector2(0, -15), 14);
            AddBone("faible0", "weak", body, new Vector2(-6, 22), 15);
            AddBone("faible1", "weak", body, new Vector2(7, 10), 15);
            AddBone("faible2", "weak", head, new Vector2(0, 14), 15);
            foreach (var w in weak) bones[w].t.localScale = new Vector3(0.45f, 0.45f, 1);
            if (FX.I != null)
            {
                // brume au bas de la robe, poussière d'étoiles autour de lui
                mist = FX.I.Emitter(b.t, new Vector3(0, -46 / Res.PPU, 0), false, 6f, new Color(0.69f, 0.77f, 0.87f, 0.6f), new Color(0.35f, 0.4f, 0.6f, 0.4f),
                                    0.8f, 1.5f, new Vector2(-0.4f, 0f), new Vector2(0.4f, 0.25f), 3f, 0f, 1.2f);
                starDust = FX.I.Emitter(body.t, new Vector3(0, 18 / Res.PPU, 0), true, 5f, new Color(0.9f, 0.95f, 1f, 0.9f), new Color(0.75f, 0.75f, 0.75f, 0.7f),
                                        0.6f, 1.2f, new Vector2(-0.4f, -0.1f), new Vector2(0.4f, 0.5f), 1.2f, 0f, 1.5f);
            }
#if TIZIRI_URP
            eyes = Light("tete", new Vector2(0, 15), new Color(0.88f, 1f, 1f), 1.3f, 0.9f);
            moonGlow = Light("croissant", new Vector2(0, 18), new Color(1f, 0.84f, 0.3f), 2f, 0.7f);
            for (int i = 0; i < 3; i++) weakLights[i] = Light(weak[i], Vector2.zero, new Color(0.88f, 1f, 1f), 0.9f, 0f);
            HD2D.CastShadow(body.t.gameObject);
            HD2D.CastShadow(b.t.gameObject);
#endif
            // VFX Graph : cendres du vide, allumées quand Ahilal boit la lumière
            vfxVoid = BossVFX.Attach(transform, "ahilal_vide", new Vector2(0, 1.5f), 7, false);
        }

        protected override void PoseTargets(string p, float t, Dictionary<string, float> g)
        {
            float br = Mathf.Sin(clock * 1.8f);
            float shL = 14 + 3 * br, elL = 10, shR = 22 + 3 * br, elR = 30, body = 1.5f * br, head = 2 * Mathf.Sin(clock * 0.8f);
            switch (p)
            {
                case "cast": shL = shR = 160; elL = elR = -15; head = -10; break;              // appelle la lune
                case "stars": shR = 170; elR = -10; shL = 40; head = -18; break;              // désigne le ciel
                case "sweep_ready": shR = 150; elR = -60; body = -10; head = 6; break;         // croissant levé
                case "sweep": shR = 40 - Mathf.Min(1, t * 6) * 60; elR = 10; body = 12; break; // balayage
                case "absorb": shL = shR = 95; elL = elR = -40; head = -18; body = -5; break;  // boit la lumière
                case "eclipse": shL = shR = 120; elL = elR = 40; head = -22; body = -6; break; // bras ouverts, face à la lune noire
                case "rise": shL = shR = 140 - Mathf.Min(1, t) * 120; head = -10; break;
                case "death": head = 25; body = 18; shL = shR = 4; break;
            }
            g["corps"] = body; g["tete"] = head;
            g["epauleG"] = shL; g["coudeG"] = elL; g["epauleD"] = shR; g["coudeD"] = elR;
        }

        protected override float PartAlpha(Bone b)
        {
            if (b.name.StartsWith("faible"))
            {
                if (phase < 3 && broken == 0) return 0f;
                int i = b.name[6] - '0';
                if (i < broken) return 1f;                       // sceau déjà brisé (sprite éteint)
                return EchoWorld.IsLit(b.t.position) ? 1f : 0.12f;
            }
            return 1f;
        }

        protected override void AnimateExtra(float dt)
        {
            if (eclipseT > 0) eclipseT -= dt;
            invulnerable = Eclipsed && !dying;
            bool bright = pose == "cast" || pose == "stars";
            SetPart("tete", Eclipsed || phase >= 4 ? "head_eclipse" : bright ? "head_bright" : "head");
            SetPart("corps", phase >= 3 ? "body_stars" : "body");
#if TIZIRI_URP
            if (eyes != null) eyes.intensity = Mathf.Lerp(eyes.intensity, (bright ? 1.6f : Eclipsed ? 0.2f : 0.9f) * alpha, dt * 5f);
            if (moonGlow != null) moonGlow.intensity = Mathf.Lerp(moonGlow.intensity, (Eclipsed ? 0.1f : 0.7f) * alpha, dt * 3f);
            for (int i = 0; i < 3; i++)
                if (weakLights[i] != null)
                {
                    bool show = phase >= 3 && i >= broken && EchoWorld.IsLit(bones[weak[i]].t.position);
                    weakLights[i].intensity = Mathf.Lerp(weakLights[i].intensity, show ? 1.2f : 0f, dt * 8f);
                }
#endif
        }

        bool AnyWeakLit()
        {
            for (int i = broken; i < 3; i++) if (EchoWorld.IsLit(bones[weak[i]].t.position)) return true;
            return false;
        }

        public override void Hit(DamageInfo d)
        {
            if (!started || dying) return;
            if (Eclipsed)
            {
                CombatSystem.I.Popup(Center + Vector2.up, "L'éclipse le protège", Pal.Pierre);
                AudioManager.I.Sfx("takouba_hit", 0.5f, 0.6f);
                return;
            }
            if (phase >= 3)
            {
                if (!AnyWeakLit())
                {
                    if (Time.time > hintT)
                    {
                        hintT = Time.time + 1.2f;
                        CombatSystem.I.Popup(Center + Vector2.up, "Dans l'ombre, il ne craint rien", Pal.Pierre);
                        AudioManager.I.Sfx("takouba_hit", 0.5f, 0.6f);
                    }
                    return;
                }
                for (int i = broken; i < 3; i++)
                    if (EchoWorld.IsLit(bones[weak[i]].t.position)) { if (FX.I != null) FX.I.Burst(bones[weak[i]].t.position, new Color(0.88f, 1f, 1f), 10, 1.6f); break; }
            }
            base.Hit(d);
            if (phase >= 3) CheckBreaks();
        }

        void CheckBreaks()
        {
            int shouldBreak = health.hp <= health.max * 0.17f ? 2 : health.hp <= health.max * 0.34f ? 1 : 0;
            while (broken < shouldBreak)
            {
                var b = bones[weak[broken]];
                SetPart(weak[broken], "weak_broken");
                CombatSystem.I.SpawnFx("silver", b.t.position, 0.5f, 1.3f);
                if (FX.I != null) FX.I.Burst(b.t.position, Color.white, 18, 2.2f);
                AudioManager.I.Sfx("takouba_hit", 1f, 1.5f);
                CameraController.I.Shake(0.25f, 0.08f);
                Game.Notify(broken == 0 ? "Un sceau d'étoile se brise !" : "Un deuxième sceau cède !");
                broken++;
            }
        }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                if (Game.Playing) { float dt = Time.deltaTime; rayT -= dt; starT -= dt; nightT -= dt; comboT -= dt; }
                if (Eclipsed) { Pose("eclipse", false); yield return null; continue; }
                switch (phase)
                {
                    case 1:
                        if (rayT <= 0) { rayT = 3f; yield return MoonRays(3); }
                        break;
                    case 2:
                        if (starT <= 0) { starT = 2f; yield return ShootingStars(5); }
                        else if (rayT <= 0) { rayT = 4.5f; yield return MoonRays(2); }
                        break;
                    case 3:
                        if (nightT <= 0)
                        {
                            nightT = 2.5f;
                            int k = combo++ % 3;
                            if (k == 0) yield return LightSteal();
                            else if (k == 1) yield return CrescentSweep();
                            else yield return ShadowZones();
                        }
                        break;
                    default:
                        if (comboT <= 0)
                        {
                            comboT = 1.5f;
                            int k = combo++ % 4;
                            if (k == 0) yield return CrescentSweep(3);
                            else if (k == 1) yield return Meteors(4, 3);
                            else if (k == 2) yield return ShadowDoubles();
                            else yield return ShootingStars(6, 3);
                        }
                        break;
                }
                // dérive lente entre deux attaques
                if (P != null && Game.Playing) rb.MovePosition(Vector2.MoveTowards(transform.position, Vector2.Lerp(home, P.Feet, 0.3f), 0.8f * Time.deltaTime));
                Pose("idle", false);
                yield return null;
            }
        }

        /// <summary>Rayons de lune : cercles de clarté annoncés, puis colonnes de lumière qui brûlent.</summary>
        IEnumerator MoonRays(int n)
        {
            Pose("cast"); Squash(0.12f);
            AudioManager.I.Sfx("moon_ray", 0.8f);
            for (int k = 0; k < n && P != null; k++)
            {
                Vector2 at = k == 0 ? P.Feet + Vector2.up * 0.2f : ArenaPoint();
                CombatSystem.I.SpawnFx("silver", at, 0.9f, 1.6f).SetTint(new Color(0.88f, 1f, 1f, 0.5f));
                StartCoroutine(Strike(at, 0.9f, 1.3f, 2, "silver"));
                yield return Wait(0.15f);
            }
            if (Once("tip_ahilal_rayon")) Game.Notify("Les cercles de clarté annoncent les rayons de lune : sors-en vite !");
            yield return Wait(0.8f);
        }

        /// <summary>Étoiles filantes : projectiles très rapides qui tombent en biais du ciel vers la gardienne.</summary>
        IEnumerator ShootingStars(int n, int dmg = 1)
        {
            Pose("stars");
            AudioManager.I.Sfx("shooting_star", 0.8f);
            yield return Wait(0.3f);
            for (int k = 0; k < n && P != null; k++)
            {
                Vector2 target = P.Feet + Random.insideUnitCircle * 1.2f;
                Vector2 from = target + new Vector2(Random.Range(-4f, 4f), 6f);
                CombatSystem.I.SpawnProjectile("moonshard", from, (target - from).normalized, 10f,
                    new DamageInfo { amount = dmg, knockback = 5, source = from }, false, 1.2f);
                AudioManager.I.Sfx("shooting_star", 0.35f, 1.3f);
                yield return Wait(0.12f);
            }
            yield return Wait(0.3f);
        }

        IEnumerator Meteors(int n, int dmg = 2)
        {
            Pose("cast"); Squash(0.15f);
            for (int k = 0; k < n && P != null; k++)
            {
                Vector2 at = k == 0 ? P.Feet + Vector2.up * 0.2f : ArenaPoint();
                StartCoroutine(MeteorStrike(at, dmg));
                yield return Wait(0.22f);
            }
            yield return Wait(0.6f);
        }

        IEnumerator MeteorStrike(Vector2 at, int dmg)
        {
            var sh = CombatSystem.I.SpawnFx("shadow", at, 1.05f, 0.9f);
            sh.SetTint(new Color(0.1f, 0.08f, 0.14f, 0.75f));
            AudioManager.I.Sfx("meteor", 0.55f);
            yield return Wait(0.65f);
            var m = CombatSystem.I.SpawnFx("meteor", at + new Vector2(1.6f, 4.5f), 0.45f, 1.3f);
            float t = 0;
            while (t < 0.35f && m != null)
            {
                if (Game.Playing) { t += Time.deltaTime; m.transform.position = Vector2.Lerp(at + new Vector2(1.6f, 4.5f), at, t / 0.35f); }
                yield return null;
            }
            CombatSystem.I.SpawnFx("dust", at, 0.5f, 1.8f);
            CameraController.I.Shake(0.18f, 0.06f);
            if (P != null && Vector2.Distance(P.Feet + Vector2.up * 0.3f, at) < 1.0f)
                CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = dmg, knockback = 7, source = at });
        }

        IEnumerator ShadowZones()
        {
            Pose("cast");
            yield return Wait(0.5f);
            for (int k = 0; k < 3; k++)
            {
                Vector2 at = k == 0 && P != null ? P.Feet : ArenaPoint();
                var h = Hazard.Make("shadow", at, 1.1f, 6f, 1, Elem.None, Status.None, false);
                h.gameObject.AddComponent<ShadowZone>().radius = 1.1f;
            }
            if (Once("tip_ahilal_ombre")) Game.Notify("Les zones d'ombre affaiblissent ta lampe : ne t'y attarde pas.");
            AudioManager.I.Sfx("absorb", 0.5f, 1.2f);
            yield return Wait(0.6f);
        }

        /// <summary>Éclipse : Ahilal se dédouble. Les ombres imitent ses tirs ; à la lumière de la lampe,
        /// elles deviennent translucides et seule la vraie silhouette garde sa netteté.</summary>
        IEnumerator ShadowDoubles()
        {
            if (ShadowDouble.All.Count > 0) { yield return Meteors(3); yield break; }
            Pose("cast"); Squash(0.2f);
            AudioManager.I.Sfx("absorb", 0.8f, 1.3f);
            if (FX.I != null) FX.I.Burst(Center, new Color(0.12f, 0.08f, 0.2f), 24, 2.4f);
            yield return Wait(0.6f);
            Vector2 real = ArenaPoint();
            for (int k = 0; k < 2; k++) ShadowDouble.Make(this, ArenaPoint());
            CombatSystem.I.SpawnFx("shadow", transform.position, 0.6f, 1.4f).SetTint(new Color(0.05f, 0.04f, 0.08f, 0.9f));
            transform.position = real;
            if (rb != null) rb.position = real;
            CombatSystem.I.SpawnFx("shadow", real, 0.6f, 1.4f).SetTint(new Color(0.05f, 0.04f, 0.08f, 0.9f));
            if (Once("tip_ahilal_double")) Game.Notify("Ahilal se dédouble ! La lampe trahit les ombres : elles pâlissent à sa lumière.");
            yield return Wait(0.8f);
        }

        /// <summary>Copie instantanée du squelette (pièces, positions, ordre) pour fabriquer une ombre.</summary>
        public void CopyRigInto(Transform dst, Color tint)
        {
            foreach (var kv in bones)
            {
                var b = kv.Value;
                if (b.sr == null || b.sr.sprite == null || kv.Key.StartsWith("faible")) continue;
                var go = new GameObject(kv.Key);
                go.transform.SetParent(dst, false);
                go.transform.localPosition = b.t.position - transform.position;
                go.transform.localRotation = b.t.rotation;
                go.transform.localScale = b.t.lossyScale;
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = b.sr.sprite;
                r.flipX = b.sr.flipX;
                r.sortingOrder = b.sr.sortingOrder;
                r.color = tint;
            }
        }

        IEnumerator CrescentSweep(int dmg = 2)
        {
            Pose("sweep_ready");
            var warn = CombatSystem.I.SpawnFx("moonshard", BonePos("croissant", Vector2.zero), 0.6f, 1.6f);
            warn.SetTint(Pal.A(Pal.Ciel, 0.9f));
            yield return Wait(0.65f);
            Pose("sweep"); Squash(0.2f);
            AudioManager.I.Sfx("dodge", 1f, 0.6f);
            if (P != null)
            {
                Vector2 dir = ToPlayer;
                float baseA = Mathf.Atan2(dir.y, dir.x);
                for (int k = -4; k <= 4; k++)
                {
                    float a = baseA + k * 15f * Mathf.Deg2Rad;
                    Shoot("moonshard", new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 5f, dmg);
                }
            }
            if (Once("tip_ahilal_croissant")) Game.Notify("Le croissant balaie l'arène : esquive au travers !");
            yield return Wait(0.5f);
        }

        IEnumerator LightSteal()
        {
            if (P == null) yield break;
            Vector2 at = P.Feet;
            Pose("absorb");
            var w = CombatSystem.I.SpawnFx("shadow", at, 0.9f, 1.8f);
            w.SetTint(new Color(0.05f, 0.04f, 0.08f, 0.9f));
            yield return Wait(0.9f);
            AudioManager.I.Sfx("absorb", 0.9f);
            if (P != null && Vector2.Distance(P.Feet, at) < 1.4f && !P.IsDashing)
            {
                EchoWorld.LampOutT = 4f;
                Game.Notify("Ahilal a soufflé ta lampe !");
            }
            yield return Wait(0.4f);
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("Ahilal fait pleuvoir les étoiles filantes !");
            if (p == 3) { StopAllCoroutines(); StartCoroutine(NightFalls()); }
            if (p == 4) { StopAllCoroutines(); StartCoroutine(Eclipse()); }
        }

        /// <summary>Phase nuit : il boit toute la lumière ; seuls ses sceaux éclairés sont vulnérables.</summary>
        IEnumerator NightFalls()
        {
            invulnerable = true;
            Pose("absorb"); Squash(0.25f);
            AudioManager.I.Sfx("absorb", 1f, 0.8f);
            Game.Notify("Ahilal boit toute la lumière : la nuit tombe !");
            foreach (var o in WorldManager.I.objects) { var b = o as Brazier; if (b != null) b.Extinguish(); }
            if (vfxVoid != null) BossVFX.Play(vfxVoid, true);
            float t = 0;
            while (t < 2f) { if (Game.Playing) { t += Time.deltaTime; EchoWorld.Absorb = Mathf.Clamp01(t / 2f) * 0.92f; } yield return null; }
            Game.Notify("Seule la lumière révèle ses sceaux d'étoile : garde ta lampe allumée.");
            Game.Notify("Rallume les braseros avec le sort de feu.");
            invulnerable = false;
            Pose("idle");
            StartCoroutine(Brain());
        }

        /// <summary>Phase éclipse : invulnérable 5 s, puis l'assaut final.</summary>
        IEnumerator Eclipse()
        {
            eclipseT = 5f;
            Pose("eclipse"); Squash(0.3f);
            AudioManager.I.Sfx("eclipse");
            CameraController.I.Shake(0.8f, 0.12f);
            Game.Notify("Éclipse ! La lune noire couvre Ahilal...");
            if (FX.I != null) FX.I.Burst(Center, new Color(0.1f, 0.1f, 0.2f), 40, 3f, 1f);
            if (starDust != null) { var em = starDust.emission; em.rateOverTime = 0f; }
            while (eclipseT > 0) yield return null;
            Game.Notify("L'éclipse s'achève : Ahilal se déchaîne !");
            if (starDust != null) { var em = starDust.emission; em.rateOverTime = 12f; }
            comboT = 0f;
            StartCoroutine(Brain());
        }

        protected override void OnDeathStart()
        {
            base.OnDeathStart();      // fondu : il se dissipe en brume
            EchoWorld.Absorb = 0f; EchoWorld.SandstormT = 0; EchoWorld.LampOutT = 0;
            BossVFX.Play(vfxVoid, false);
            if (mist != null) { var em = mist.emission; em.rateOverTime = 30f; }
            if (FX.I != null) FX.I.Burst(Center, new Color(0.69f, 0.77f, 0.87f), 40, 2f, 1.4f);
            for (int i = broken; i < 3; i++) { SetPart(weak[i], "weak_broken"); }
            broken = 3;
            foreach (var d in ShadowDouble.All.ToArray()) d.Vanish();
        }
    }

    /// <summary>Zone d'ombre d'Ahilal : la lampe de Tiziri faiblit tant qu'elle s'y tient.</summary>
    public class ShadowZone : MonoBehaviour
    {
        public float radius = 1f;
        void Update()
        {
            var p = PlayerController.I;
            if (p == null || !Game.Playing) return;
            if (Vector2.Distance(p.Feet, transform.position) < radius) EchoWorld.LampDim = Mathf.Min(EchoWorld.LampDim, 0.45f);
        }
    }

    /// <summary>Ombre double d'Ahilal : une silhouette sombre qui flotte, tire des éclats de lune
    /// et se dissipe au premier coup. Sous la lampe, elle devient translucide.</summary>
    public class ShadowDouble : MonoBehaviour
    {
        static readonly Color Ink = new Color(0.2f, 0.15f, 0.32f, 0.92f);
        /// <summary>Ombres présentes dans la salle (le voile d'obscurité leur ménage un halo).</summary>
        public static readonly List<ShadowDouble> All = new List<ShadowDouble>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        Transform look;
        float t, life = 8f, shotT = 1.4f, seed, fade = 1f, shown = 0.92f;
        bool gone;
        Vector2 anchor;

        public static ShadowDouble Make(AhilalBoss src, Vector2 at)
        {
            var go = new GameObject("Ombre d'Ahilal");
            go.transform.SetParent(WorldManager.I.roomRoot, false);
            go.transform.position = at;
            go.AddComponent<UnityEngine.Rendering.SortingGroup>();
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;
            col.offset = new Vector2(0, 1.4f);
            var d = go.AddComponent<ShadowDouble>();
            var look = new GameObject("Silhouette").transform;
            look.SetParent(go.transform, false);
            d.look = look;
            src.CopyRigInto(look, Ink);
            d.parts.AddRange(look.GetComponentsInChildren<SpriteRenderer>());
            d.seed = Random.value * 6f;
            d.anchor = at;
            d.shotT = 1.2f + Random.value * 0.8f;
#if TIZIRI_URP
            HD2D.Point(go.transform, new Vector2(0, 1.4f), new Color(0.6f, 0.45f, 1f), 2.2f, 0.7f, false);
#endif
            return d;
        }

        Vector2 Center { get { return (Vector2)transform.position + Vector2.up * 1.2f; } }

        public void Hit()
        {
            if (gone) return;
            AudioManager.I.Sfx("absorb", 0.6f, 1.6f);
            Vanish();
        }

        public void Vanish()
        {
            if (gone) return;
            gone = true;
            if (FX.I != null) FX.I.Burst(Center, new Color(0.15f, 0.1f, 0.25f), 16, 2f);
            var c = GetComponent<Collider2D>();
            if (c != null) c.enabled = false;
        }

        void Update()
        {
            if (!Game.Playing) return;
            float dt = Time.deltaTime;
            t += dt;
            if (gone || t > life)
            {
                gone = true;
                fade -= dt * 3f;
                if (fade <= 0f) { Destroy(gameObject); return; }
            }
            var p = PlayerController.I;
            // flotte autour de son point d'apparition, en se rapprochant un peu de Tiziri
            if (!gone && p != null)
            {
                Vector2 goal = Vector2.Lerp(anchor, p.Feet, 0.2f) + new Vector2(Mathf.Cos(t * 0.9f + seed), Mathf.Sin(t * 0.7f + seed) * 0.5f) * 1.1f;
                transform.position = Vector2.MoveTowards(transform.position, goal, 1.3f * dt);
                shotT -= dt;
                if (shotT <= 0f)
                {
                    shotT = 2.2f;
                    Vector2 dir = (p.Center - Center).normalized;
                    float a0 = Mathf.Atan2(dir.y, dir.x);
                    for (int k = -1; k <= 1; k++)
                    {
                        float a = a0 + k * 14f * Mathf.Deg2Rad;
                        var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        CombatSystem.I.SpawnProjectile("moonshard", Center + v * 0.8f, v, 4.2f,
                            new DamageInfo { amount = 1, knockback = 5, source = Center }, false, 3.5f);
                    }
                    AudioManager.I.Sfx("dodge", 0.5f, 0.8f);
                }
            }
            look.localPosition = new Vector3(0, 0.03f * Mathf.Sin(t * 1.1f + seed), 0);
            // à la lumière de la lampe, l'ombre se trahit
            float want = EchoWorld.IsLit(Center) ? 0.3f + 0.08f * Mathf.Sin(t * 9f) : Ink.a;
            shown = Mathf.Lerp(shown, want, dt * 6f);
            var col = new Color(Ink.r, Ink.g, Ink.b, shown * Mathf.Clamp01(fade));
            foreach (var r in parts) r.color = col;
        }
    }
}
