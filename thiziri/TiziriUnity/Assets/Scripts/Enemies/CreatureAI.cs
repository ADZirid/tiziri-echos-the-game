// =============================================================================
//  CreatureAI.cs — les huit ennemis courants du bestiaire, chacun avec sa propre
//  machine à états (patrouille, détection, poursuite, attaque, repli…).
//
//   Jinn de feu (Ifrit mineur)       JinnFeuBrain
//   Jinn de sable (Marid du désert)  JinnSableBrain
//   Jinn d'eau (Aammar des sources)  JinnEauBrain
//   Ghoulah (ogresse des cimetières) GhoulahBrain
//   Scorpion géant (Aqrab)           AqrabBrain
//   Vipère cornue (Af'as)            AfasBrain
//   Hyène des ruines (Baba Yuch)     BabaYuchBrain
//   Cavalier fantôme (Fares)         FaresBrain
//
//  Enemy garde le corps (physique, vie, butin) et délègue la décision au
//  « cerveau ». Les sons et les effets ne sont pas appelés par les cerveaux :
//  ils écoutent les événements de CreatureEvents (patron Observateur), ce qui
//  permet d'ajouter d'autres réactions (journal, succès…) sans toucher à l'IA.
//
//  Échelle : la fiche donne des PV « RPG » ; le jeu compte en cœurs. Les valeurs
//  de enemies.json en sont la conversion (environ PV/10, dégâts 10-15 → 1,
//  18-25 → 2, 28-35 → 3). Les rayons, cadences et vitesses sont ceux de la fiche
//  (1 unité = 1 tuile).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    // ------------------------------------------------------------------ événements (Observateur)

    public static class CreatureEvents
    {
        /// <summary>La créature vient d'apparaître dans la salle.</summary>
        public static event Action<Enemy> Spawned;
        /// <summary>La créature a repéré la gardienne.</summary>
        public static event Action<Enemy> Detected;
        /// <summary>Action notable : "attack", "fireball", "storm", "wave", "howl", "claw", "sting", "surface",
        /// "burrow", "strike", "bite", "flee", "laugh", "charge", "lance".</summary>
        public static event Action<Enemy, string> Acted;
        /// <summary>La créature est vaincue.</summary>
        public static event Action<Enemy> Died;

        internal static void RaiseSpawned(Enemy e) { if (Spawned != null) Spawned(e); }
        internal static void RaiseDetected(Enemy e) { if (Detected != null) Detected(e); }
        internal static void RaiseActed(Enemy e, string a) { if (Acted != null) Acted(e, a); }
        internal static void RaiseDied(Enemy e) { if (Died != null) Died(e); }
    }

    // ------------------------------------------------------------------ sons et effets (abonnés aux événements)

    /// <summary>Réactions audiovisuelles du bestiaire : un seul abonnement, installé au premier ennemi.</summary>
    public static class CreatureFeedback
    {
        static bool installed;

        struct Snd { public string sfx; public float vol, pitch; public Snd(string s, float v, float p) { sfx = s; vol = v; pitch = p; } }

        // (créature, action) → (son, volume, hauteur)
        static readonly Dictionary<string, Snd> Sounds = new Dictionary<string, Snd>
        {
            { "jinn_fire/spawn", new Snd("fire_whoosh", 0.35f, 1.1f) },  { "jinn_fire/fireball", new Snd("fireball", 0.6f, 1.0f) },
            { "jinn_fire/death", new Snd("jinn_dissipate", 0.6f, 1.2f) },
            { "jinn_sand/spawn", new Snd("sand_storm", 0.25f, 1.3f) },   { "jinn_sand/storm", new Snd("sand_storm", 0.7f, 1.0f) },
            { "jinn_sand/death", new Snd("jinn_dissipate", 0.6f, 0.8f) },
            { "jinn_water/spawn", new Snd("water_wave", 0.3f, 1.3f) },   { "jinn_water/wave", new Snd("water_wave", 0.7f, 1.0f) },
            { "jinn_water/death", new Snd("splash", 0.7f, 0.8f) },
            { "ghoulah/detect", new Snd("ghoulah_screech", 0.6f, 1.0f) }, { "ghoulah/claw", new Snd("claw", 0.7f, 0.9f) },
            { "ghoulah/howl", new Snd("ghoulah_howl", 0.9f, 1.0f) },      { "ghoulah/death", new Snd("ghoulah_screech", 0.7f, 0.7f) },
            { "scorpion/surface", new Snd("sand", 0.6f, 1.2f) },          { "scorpion/sting", new Snd("sting", 0.7f, 1.0f) },
            { "scorpion/burrow", new Snd("sand", 0.45f, 0.9f) },          { "scorpion/detect", new Snd("scorpion_hiss", 0.5f, 1.0f) },
            { "viper/detect", new Snd("viper_hiss", 0.6f, 1.0f) },        { "viper/strike", new Snd("viper_strike", 0.8f, 1.0f) },
            { "hyena/spawn", new Snd("hyena_laugh", 0.35f, 1.1f) },       { "hyena/laugh", new Snd("hyena_laugh", 0.7f, 1.0f) },
            { "hyena/bite", new Snd("bite", 0.7f, 1.0f) },                { "hyena/flee", new Snd("hyena_laugh", 0.6f, 1.35f) },
            { "cavalier/spawn", new Snd("spectral", 0.35f, 1.0f) },       { "cavalier/detect", new Snd("spectral", 0.6f, 0.85f) },
            { "cavalier/charge", new Snd("gallop", 0.8f, 1.0f) },         { "cavalier/lance", new Snd("lance", 0.7f, 1.0f) },
            { "cavalier/death", new Snd("spectral", 0.8f, 0.6f) },
        };

        public static void Install()
        {
            if (installed) return;
            installed = true;
            CreatureEvents.Spawned += e => Play(e, "spawn");
            CreatureEvents.Detected += e => Play(e, "detect");
            CreatureEvents.Acted += (e, a) =>
            {
                Play(e, a);
                if (a == "howl") CameraController.I.Shake(0.35f, 0.08f);
                else if (a == "sting" || a == "surface") CameraController.I.Shake(0.12f, 0.04f);
                else if (a == "charge") CameraController.I.Shake(0.15f, 0.05f);
            };
            CreatureEvents.Died += e => Play(e, "death");
        }

        static void Play(Enemy e, string what)
        {
            Snd s;
            if (e != null && e.def != null && Sounds.TryGetValue(e.def.id + "/" + what, out s) && AudioManager.I != null)
                AudioManager.I.Sfx(s.sfx, s.vol, s.pitch * UnityEngine.Random.Range(0.95f, 1.05f));
        }
    }

    // ------------------------------------------------------------------ cerveau commun

    public abstract class CreatureBrain
    {
        protected Enemy e;
        protected EnemyDef def { get { return e.def; } }
        protected enum S { Patrol, Chase, Windup, Attack, Recover, Flee, Hidden, Special }
        protected S st = S.Patrol;
        protected float stT, atkCd, patrolT;
        protected Vector2 home, patrolTarget;
        protected bool detected;

        // réglages de la fiche (unités = tuiles)
        protected float patrolRadius = 4f, detectRadius = 3f, loseRadius = 7f;
        protected float patrolSpeed = 1f, chaseSpeed = 2f;

        protected PlayerController P { get { return PlayerController.I; } }
        protected SpriteAnimator anim { get { return e.anim; } }

        /// <summary>Cerveau associé au champ "ai" de la fiche (null = comportement générique d'Enemy).</summary>
        public static CreatureBrain For(Enemy e)
        {
            CreatureFeedback.Install();
            CreatureBrain b;
            switch (e.def.ai)
            {
                case "jinn_fire": b = new JinnFeuBrain(); break;
                case "jinn_sand": b = new JinnSableBrain(); break;
                case "jinn_water": b = new JinnEauBrain(); break;
                case "ghoulah": b = new GhoulahBrain(); break;
                case "aqrab": b = new AqrabBrain(); break;
                case "afas": b = new AfasBrain(); break;
                case "babayuch": b = new BabaYuchBrain(); break;
                case "fares": b = new FaresBrain(); break;
                default: return null;
            }
            b.e = e;
            b.home = e.transform.position;
            b.patrolTarget = b.home;
            b.atkCd = UnityEngine.Random.Range(0.6f, 1.4f);
            b.chaseSpeed = e.def.speed;
            b.detectRadius = e.def.aggro;
            b.Init();
            return b;
        }

        protected virtual void Init() { }
        /// <summary>Animation de départ.</summary>
        public virtual string StartAnim { get { return "idle"; } }
        /// <summary>Rayon des dégâts de contact (0 = aucun).</summary>
        public virtual float ContactRadius { get { return 0.45f; } }
        /// <summary>Peut-elle entrer sur cette case ? (l'eau et les vides sont refusés par défaut).</summary>
        public virtual bool CanEnter(char c)
        {
            if (e.def.flying) return !WorldManager.IsSolidTile(c);   // les jinns volants passent au-dessus des vides
            return !(WorldManager.IsGap(c) || c == '!');
        }

        public void Update(float dt)
        {
            if (P == null) return;
            float dist = Vector2.Distance(e.Center, P.Center);
            Vector2 toP = (P.Center - e.Center).normalized;
            stT -= dt; atkCd -= dt;
            e.moveDir = Vector2.zero;
            if (P.dead) { Lose(); }
            Tick(dt, dist, toP);
            if (anim.sr != null && FacesMove && e.moveDir.x != 0) anim.sr.flipX = e.moveDir.x < 0;
        }

        protected virtual bool FacesMove { get { return true; } }
        protected abstract void Tick(float dt, float dist, Vector2 toP);
        public virtual void OnFrame(string a, int f) { }
        /// <summary>Filtre un coup reçu : faux = coup sans effet (caché, invulnérable…).</summary>
        public virtual bool FilterHit(ref DamageInfo d) { return true; }
        public virtual void OnDamaged() { }
        public virtual void OnDeath() { }

        // ---------------------------------------------------------------- outils

        /// <summary>Repère la gardienne dans le rayon de détection (et la perd au-delà du rayon de poursuite).</summary>
        protected bool Sees(float dist)
        {
            if (P.dead) return false;
            if (!detected && dist < detectRadius)
            {
                detected = true; e.SetAggro(true);
                CreatureEvents.RaiseDetected(e);
            }
            else if (detected && dist > loseRadius) Lose();
            return detected;
        }

        protected void Lose()
        {
            if (!detected) return;
            detected = false; e.SetAggro(false);
            st = S.Patrol;
        }

        /// <summary>Patrouille autour du point d'apparition.</summary>
        protected void Patrol(float dt, string moveAnim = "move")
        {
            patrolT -= dt;
            if (patrolT <= 0)
            {
                patrolT = UnityEngine.Random.Range(1.4f, 3.2f);
                for (int k = 0; k < 6; k++)
                {
                    var t = home + UnityEngine.Random.insideUnitCircle * patrolRadius;
                    if (CanEnter(WorldManager.I.TileAt(t))) { patrolTarget = t; break; }
                }
            }
            Vector2 d = patrolTarget - (Vector2)e.transform.position;
            if (d.magnitude > 0.25f && patrolT < 2.6f) { e.moveDir = d.normalized * patrolSpeed * e.health.SpeedMul; Play(moveAnim); }
            else Play("idle");
        }

        protected void Play(string a, bool restart = false)
        {
            if (anim.sheet.HasAnim(a)) anim.Play(a, restart);
            else if (a != "idle" && anim.sheet.HasAnim("move")) anim.Play("move", restart);
            else anim.Play("idle", restart);
        }

        protected void Face(Vector2 dir) { if (anim.sr != null && Mathf.Abs(dir.x) > 0.05f) anim.sr.flipX = dir.x < 0; }

        protected DamageInfo Dmg(int amount, Elem el = Elem.None)
        {
            return new DamageInfo { amount = amount + e.dmgBonus, elem = el, knockback = 6, source = e.Center };
        }

        /// <summary>Coup au corps à corps (portée en tuiles) ; statut optionnel de durée imposée.</summary>
        protected bool Melee(float reach, DamageInfo d, Status s = Status.None, float dur = 0f, float chance = 1f)
        {
            if (P == null || P.dead || Vector2.Distance(P.Center, e.Center) > reach) return false;
            int done = CombatSystem.I.ApplyDamage(P.health, d);
            if (done > 0 && s != Status.None && UnityEngine.Random.value < chance * Balance.StatusChanceMul) P.health.AddStatus(s, dur);
            return done > 0;
        }

        protected void Shoot(string kind, Vector2 dir, float speed, DamageInfo d, float life = 3f)
        {
            CombatSystem.I.SpawnProjectile(kind, e.Center + dir * 0.5f, dir, speed, d, false, life);
        }

        protected bool Walkable(Vector2 p) { return CanEnter(WorldManager.I.TileAt(p)); }

        /// <summary>Lueur 2D colorée (URP) posée sur la créature.</summary>
        protected void Glow(Color c, Vector2 offset, float radius, float intensity, bool flicker)
        {
#if TIZIRI_URP
            if (HD2D.Active) HD2D.Point(e.transform, offset, c, radius, intensity, flicker);
#endif
        }
    }

    // =========================================================================
    //  1. Jinn de feu — patrouille (5), détecte à 3, boule de feu toutes les 2 s
    // =========================================================================
    public class JinnFeuBrain : CreatureBrain
    {
        protected override void Init()
        {
            patrolRadius = 5f; loseRadius = 8f; patrolSpeed = chaseSpeed * 0.5f;
            if (FX.I != null)
            {
                // braises qui montent et traînée de flammes au bout des bras
                FX.I.Emitter(e.transform, new Vector3(0, 1.0f, 0), true, 7f, new Color(1f, 0.55f, 0.2f, 0.9f), new Color(1f, 0.84f, 0.2f, 0.8f),
                             0.5f, 1.0f, new Vector2(-0.2f, 0.5f), new Vector2(0.2f, 1.1f), 1.5f, 0f, 0.5f);
                FX.I.Emitter(e.transform, new Vector3(0.5f, 0.9f, 0), true, 4f, new Color(1f, 0.42f, 0.2f, 0.8f), new Color(1f, 0.55f, 0.26f, 0.6f),
                             0.25f, 0.45f, new Vector2(-0.4f, 0f), new Vector2(-0.1f, 0.2f), 1.2f, 0f, 0.1f);
                FX.I.Emitter(e.transform, new Vector3(-0.5f, 0.9f, 0), true, 4f, new Color(1f, 0.42f, 0.2f, 0.8f), new Color(1f, 0.55f, 0.26f, 0.6f),
                             0.25f, 0.45f, new Vector2(0.1f, 0f), new Vector2(0.4f, 0.2f), 1.2f, 0f, 0.1f);
            }
            Glow(new Color(1f, 0.55f, 0.2f), new Vector2(0, 0.9f), 2.2f, 0.9f, true);
        }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            if (st == S.Attack) { if (stT <= 0) { st = S.Chase; Play("idle"); } return; }
            if (!Sees(dist)) { Patrol(dt); return; }
            // garde ses distances : entre 2,5 et 4 tuiles, en tournant autour de la gardienne
            if (dist < 2.5f) e.moveDir = -toP * chaseSpeed;
            else if (dist > 4f) e.moveDir = toP * chaseSpeed;
            else e.moveDir = new Vector2(-toP.y, toP.x) * chaseSpeed * 0.45f;
            e.moveDir *= e.health.SpeedMul;
            Play("move");
            if (atkCd <= 0 && dist < 6f)
            {
                st = S.Attack; stT = 0.45f; atkCd = 2f;
                Face(toP); Play("attack", true);
            }
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2 || P == null) return;
            Vector2 dir = (P.Center - e.Center).normalized;
            var d = Dmg(def.dmg, Elem.Fire); d.status = Status.Burn; d.statusChance = 0.35f;
            Shoot("fireball", dir, 4.5f, d);
            CreatureEvents.RaiseActed(e, "fireball");
        }
    }

    // =========================================================================
    //  2. Jinn de sable — flotte à 0,5 u, patrouille (8), détecte à 4,
    //     tempête de zone (rayon 2) toutes les 3 s, encaisse moitié moins les coups physiques
    // =========================================================================
    public class JinnSableBrain : CreatureBrain
    {
        float carry;      // fraction de dégâts physiques mise de côté (résistance 50 %)
        float clock;

        protected override void Init()
        {
            patrolRadius = 8f; loseRadius = 9f; patrolSpeed = chaseSpeed * 0.45f;
            anim.transform.localPosition = new Vector3(0, 0.5f, 0);      // flotte au-dessus du sol, sans ombre
            if (FX.I != null)
                FX.I.Emitter(e.transform, new Vector3(0, 0.6f, 0), false, 10f, new Color(0.9f, 0.78f, 0.46f, 0.85f), new Color(0.83f, 0.72f, 0.58f, 0.7f),
                             0.5f, 1.1f, new Vector2(-0.8f, -0.1f), new Vector2(0.8f, 0.4f), 1.5f, 0.1f, 0.6f);
        }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            clock += dt;
            // flottement et ondulation de chaleur (le sable déforme l'air autour de lui)
            anim.transform.localPosition = new Vector3(0, 0.5f + 0.06f * Mathf.Sin(clock * 3f), 0);
            anim.transform.localScale = new Vector3(def.scale * (1f + 0.04f * Mathf.Sin(clock * 11f)), def.scale * (1f - 0.03f * Mathf.Sin(clock * 11f)), 1f);
            if (st == S.Windup)
            {
                if (stT <= 0) Storm();
                return;
            }
            if (st == S.Recover) { if (stT <= 0) st = S.Chase; return; }
            if (!Sees(dist)) { Patrol(dt); return; }
            if (dist > 1.4f) { e.moveDir = toP * chaseSpeed * e.health.SpeedMul; Play("move"); }
            else Play("idle");
            if (atkCd <= 0 && dist < 2.4f)
            {
                st = S.Windup; stT = 0.5f; atkCd = 3f;
                Play("attack", true);
                CombatSystem.I.SpawnFx("shock", e.transform.position, 0.5f, 4f).SetTint(new Color(0.9f, 0.78f, 0.46f, 0.6f));
            }
        }

        void Storm()
        {
            st = S.Recover; stT = 0.6f;
            CreatureEvents.RaiseActed(e, "storm");
            CombatSystem.I.SpawnFx("sand", e.transform.position + Vector3.up * 0.4f, 0.7f, 4f);
            if (FX.I != null) FX.I.Burst(e.transform.position + Vector3.up * 0.5f, new Color(0.9f, 0.78f, 0.46f), 26, 3f, 0.7f);
            var d = Dmg(def.dmg, Elem.Sand); d.knockback = 8;
            Melee(2f, d, Status.Slow, 1.5f, 0.35f);
        }

        public override bool FilterHit(ref DamageInfo d)
        {
            if (d.elem != Elem.None) return true;
            // résistance physique 50 % : un coup sur deux passe (les moitiés se cumulent)
            float half = d.amount * 0.5f + carry;
            d.amount = Mathf.FloorToInt(half);
            carry = half - d.amount;
            if (d.amount <= 0)
            {
                CombatSystem.I.Popup(e.Center + Vector2.up * 0.6f, "Le sable s'écarte", Pal.Sable);
                return false;
            }
            return true;
        }
    }

    // =========================================================================
    //  3. Jinn d'eau — ne quitte pas l'eau, patrouille (6), détecte à 3,5,
    //     vague toutes les 2,5 s ; immunisé à l'eau, deux fois plus sensible au feu
    // =========================================================================
    public class JinnEauBrain : CreatureBrain
    {
        bool hasWater;
        ParticleSystem trail;

        protected override void Init()
        {
            patrolRadius = 6f; loseRadius = 8f; patrolSpeed = chaseSpeed * 0.5f;
            // y a-t-il de l'eau autour de son point d'apparition ? sinon il garde son bassin (1,5 tuile)
            for (int x = -3; x <= 3 && !hasWater; x++)
                for (int y = -3; y <= 3 && !hasWater; y++)
                    if (WorldManager.I.TileAt(home + new Vector2(x, y)) == '~') hasWater = true;
            anim.SetTint(new Color(1f, 1f, 1f, 0.78f));                // translucide
            if (FX.I != null)
            {
                FX.I.Emitter(e.transform, new Vector3(0, 1.1f, 0), false, 5f, new Color(0.56f, 0.95f, 0.9f, 0.9f), new Color(0.25f, 0.88f, 0.82f, 0.7f),
                             0.4f, 0.8f, new Vector2(-0.3f, -0.6f), new Vector2(0.3f, -0.2f), 1.2f, 0.4f, 0.5f);
                trail = FX.I.Emitter(e.transform, new Vector3(0, 0.1f, 0), false, 0f, new Color(0.25f, 0.88f, 0.82f, 0.7f), new Color(0.13f, 0.7f, 0.67f, 0.5f),
                                     0.4f, 0.7f, new Vector2(-0.1f, 0f), new Vector2(0.1f, 0.1f), 2f, 0f, 0.3f);
            }
            Glow(new Color(0.3f, 0.9f, 0.85f), new Vector2(0, 0.8f), 1.8f, 0.6f, false);
        }

        public override bool CanEnter(char c)
        {
            if (hasWater) return c == '~';
            return !(WorldManager.IsGap(c) || c == '!');
        }

        bool InRange(Vector2 p) { return hasWater ? WorldManager.I.TileAt(p) == '~' : Vector2.Distance(p, home) < 1.5f; }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            if (trail != null) { var em = trail.emission; em.rateOverTime = e.moveDir.sqrMagnitude > 0.01f ? 10f : 0f; }
            if (st == S.Attack) { if (stT <= 0) { st = S.Chase; Play("idle"); } return; }
            if (!Sees(dist)) { Patrol(dt); return; }
            // se rapproche par l'eau sans jamais en sortir
            Vector2 want = toP * chaseSpeed * e.health.SpeedMul;
            if (dist > 2.5f && InRange((Vector2)e.transform.position + want.normalized * 0.6f)) { e.moveDir = want; Play("move"); }
            else Play("idle");
            if (atkCd <= 0 && dist < 6f)
            {
                st = S.Attack; stT = 0.5f; atkCd = 2.5f;
                Face(toP); Play("attack", true);
            }
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2 || P == null) return;
            Vector2 dir = (P.Center - e.Center).normalized;
            Shoot("wave", dir, 4f, Dmg(def.dmg, Elem.Water), 2.5f);
            CreatureEvents.RaiseActed(e, "wave");
        }
    }

    // =========================================================================
    //  4. Ghoulah — patrouille lente (4, 1 u/s), détecte à 5, poursuit à 3,5 u/s,
    //     griffes toutes les 1,5 s ; 30 % de chances de hurler (ralentit, secoue l'écran)
    // =========================================================================
    public class GhoulahBrain : CreatureBrain
    {
        ParticleSystem dust;

        protected override void Init()
        {
            patrolRadius = 4f; loseRadius = 9f; patrolSpeed = 1f;
            if (FX.I != null)
                dust = FX.I.Emitter(e.transform, new Vector3(0, 0.1f, 0), false, 0f, new Color(0.6f, 0.52f, 0.42f, 0.7f), new Color(0.45f, 0.4f, 0.34f, 0.5f),
                                    0.3f, 0.6f, new Vector2(-0.4f, 0f), new Vector2(0.4f, 0.3f), 2f, 0f, 0.5f);
            Glow(new Color(1f, 0.1f, 0.1f), new Vector2(0.35f, 1.6f), 0.7f, 1.1f, true);   // yeux rouges
        }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            if (dust != null) { var em = dust.emission; em.rateOverTime = st == S.Chase && e.moveDir.sqrMagnitude > 1f ? 14f : 0f; }
            switch (st)
            {
                case S.Windup:
                    if (stT <= 0) { st = S.Attack; stT = 0.4f; Play("attack", true); }
                    return;
                case S.Attack:
                case S.Special:
                    if (stT <= 0) { st = S.Recover; stT = 0.25f; Play("idle"); }
                    return;
                case S.Recover:
                    if (stT <= 0) st = S.Chase;
                    return;
            }
            if (!Sees(dist)) { Patrol(dt); return; }
            if (dist > 1.0f) { e.moveDir = toP * chaseSpeed * e.health.SpeedMul; Play("move"); }
            else Play("idle");
            if (atkCd <= 0 && dist < 1.4f)
            {
                atkCd = 1.5f; Face(toP);
                if (UnityEngine.Random.value < 0.3f) Howl();
                else { st = S.Windup; stT = 0.2f; }
            }
        }

        void Howl()
        {
            st = S.Special; stT = 0.8f;
            Play("howl", true);
            CreatureEvents.RaiseActed(e, "howl");
            CombatSystem.I.SpawnFx("shock", e.Center, 0.6f, 5f).SetTint(new Color(0.75f, 0.2f, 0.2f, 0.5f));
            if (P != null && Vector2.Distance(P.Center, e.Center) < 6f) P.health.AddStatus(Status.Slow, 2.5f);
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2) return;
            CreatureEvents.RaiseActed(e, "claw");
            Melee(1.5f, Dmg(def.dmg));
        }
    }

    // =========================================================================
    //  5. Aqrab — invisible sous le sable, surgit à 2,5 tuiles,
    //     dard toutes les 2 s (+ poison 3 s), replonge quand on s'éloigne
    // =========================================================================
    public class AqrabBrain : CreatureBrain
    {
        bool buried = true;
        float outT;

        public override string StartAnim { get { return "burrow"; } }
        public override float ContactRadius { get { return buried ? 0f : 0.4f; } }
        protected override bool FacesMove { get { return false; } }

        protected override void Init()
        {
            detectRadius = 2.5f; loseRadius = 6f; patrolRadius = 3f; patrolSpeed = chaseSpeed * 0.35f;
            Bury(false);
        }

        void Bury(bool fx)
        {
            buried = true; st = S.Hidden;
            e.SetBodyEnabled(false);
            anim.SetTint(new Color(1f, 1f, 1f, 0f));
            if (fx) { CombatSystem.I.SpawnFx("dust", e.transform.position + Vector3.up * 0.3f, 0.5f, 1.4f); CreatureEvents.RaiseActed(e, "burrow"); }
        }

        void Surface()
        {
            buried = false; outT = 5f;
            e.SetBodyEnabled(true);
            anim.SetTint(Color.white);
            CombatSystem.I.SpawnFx("dust", e.transform.position + Vector3.up * 0.3f, 0.6f, 1.8f);
            if (FX.I != null) FX.I.Burst(e.transform.position + Vector3.up * 0.2f, new Color(0.83f, 0.69f, 0.48f), 16, 2f);
            CreatureEvents.RaiseActed(e, "surface");
        }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            bool sees = Sees(dist);
            if (buried)
            {
                // invisible tant qu'il est immobile ; un léger monticule trahit ses déplacements
                Play("burrow");
                if (sees && dist > 1.2f) { e.moveDir = toP * patrolSpeed; anim.SetTint(new Color(1f, 1f, 1f, 0.45f)); }
                else anim.SetTint(new Color(1f, 1f, 1f, 0f));
                if (sees && dist < 2.5f)
                {
                    Surface();
                    st = S.Windup; stT = 0.3f; atkCd = 2f;
                    Play("attack", true);
                }
                return;
            }
            outT -= dt;
            switch (st)
            {
                case S.Windup:
                case S.Attack:
                    if (stT <= 0) { st = S.Chase; Play("move"); }
                    return;
            }
            if (!sees || (outT <= 0 && dist > 3.5f)) { Bury(true); return; }
            // déplacement latéral par à-coups, puis dard
            e.moveDir = new Vector2(Mathf.Abs(toP.x) > 0.2f ? Mathf.Sign(toP.x) : 0f, toP.y * 0.6f) * chaseSpeed * e.health.SpeedMul
                        * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 5f)));
            if (dist < 1.1f) e.moveDir *= 0.2f;
            Play("move");
            if (atkCd <= 0 && dist < 1.6f) { st = S.Attack; stT = 0.35f; atkCd = 2f; outT = 5f; Play("attack", true); }
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2) return;
            CreatureEvents.RaiseActed(e, "sting");
            if (Melee(1.7f, Dmg(def.dmg), Status.Poison, 3f) && FX.I != null)
                FX.I.Burst(P.Center, new Color(0.42f, 1f, 0.35f), 10, 1.4f);
        }

        public override bool FilterHit(ref DamageInfo d)
        {
            if (!buried) return true;
            CombatSystem.I.Popup(e.Center + Vector2.up * 0.6f, "Sous le sable", Pal.Sable);
            return false;
        }
    }

    // =========================================================================
    //  6. Af'as — immobile et camouflée, frappe-éclair à 1,5 tuile toutes les 3 s
    //     (+ poison fort 4 s), puis regagne son trou
    // =========================================================================
    public class AfasBrain : CreatureBrain
    {
        float revealT;

        public override float ContactRadius { get { return 0f; } }

        protected override void Init()
        {
            detectRadius = 1.5f; loseRadius = 4f; patrolSpeed = chaseSpeed;
            st = S.Hidden;
        }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            revealT -= dt;
            // camouflage : presque invisible tant qu'elle n'a pas frappé
            float a = revealT > 0 ? 1f : 0.32f;
            anim.SetTint(new Color(1f, 1f, 1f, a));
            if (st == S.Attack) { if (stT <= 0) { st = S.Recover; stT = 0.6f; Play("idle"); } return; }
            if (st == S.Recover) { if (stT <= 0) st = S.Hidden; return; }
            bool sees = Sees(dist);
            if (sees && dist < 1.8f && atkCd <= 0)
            {
                st = S.Attack; stT = 0.3f; atkCd = 3f; revealT = 2.2f;
                Face(toP); Play("attack", true);
                CreatureEvents.RaiseActed(e, "strike");
                return;
            }
            // regagne son trou en ondulant
            Vector2 back = home - (Vector2)e.transform.position;
            if (back.magnitude > 0.3f && dist > 2.5f) { e.moveDir = back.normalized * patrolSpeed * e.health.SpeedMul; Play("move"); }
            else Play("idle");
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 1) return;
            if (Melee(1.8f, Dmg(def.dmg), Status.Poison, 4f) && FX.I != null)
                FX.I.Burst(P.Center, new Color(0.18f, 0.55f, 0.16f), 12, 1.2f);
        }

        public override void OnDamaged() { revealT = 2.5f; }
    }

    // =========================================================================
    //  7. Baba Yuch — patrouille (6), détecte à 4 (ricanement), morsure toutes les 2 s ;
    //     sous 30 % de vie, 40 % de chances de s'enfuir
    // =========================================================================
    public class BabaYuchBrain : CreatureBrain
    {
        bool rolledFlee;
        ParticleSystem dust;

        protected override void Init()
        {
            patrolRadius = 6f; loseRadius = 8f; patrolSpeed = chaseSpeed * 0.4f;
            if (FX.I != null)
                dust = FX.I.Emitter(e.transform, new Vector3(0, 0.1f, 0), false, 0f, new Color(0.78f, 0.61f, 0.42f, 0.7f), new Color(0.6f, 0.48f, 0.34f, 0.5f),
                                    0.3f, 0.5f, new Vector2(-0.5f, 0f), new Vector2(0.5f, 0.3f), 2f, 0f, 0.4f);
        }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            if (dust != null) { var em = dust.emission; em.rateOverTime = e.moveDir.sqrMagnitude > 2f ? 12f : 0f; }
            switch (st)
            {
                case S.Windup:
                    if (stT <= 0) { st = S.Attack; stT = 0.35f; Play("attack", true); }
                    return;
                case S.Attack:
                    if (stT <= 0) { st = S.Recover; stT = 0.5f; Play("idle"); }
                    return;
                case S.Recover:
                    e.moveDir = -toP * chaseSpeed * 0.5f;          // recule après la morsure
                    if (stT <= 0) st = S.Chase;
                    return;
                case S.Flee:
                    e.moveDir = -toP * chaseSpeed * 1.25f * e.health.SpeedMul;
                    Play("flee");
                    if (anim.sr != null) anim.sr.flipX = false;     // la planche de fuite regarde déjà vers l'arrière
                    if (stT <= 0) { st = S.Chase; }
                    return;
            }
            if (!Sees(dist)) { Patrol(dt); return; }
            if (dist > 0.9f) { e.moveDir = toP * chaseSpeed * e.health.SpeedMul; Play("move"); }
            if (atkCd <= 0 && dist < 1.3f) { st = S.Windup; stT = 0.2f; atkCd = 2f; Face(toP); }
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2) return;
            CreatureEvents.RaiseActed(e, "bite");
            Melee(1.3f, Dmg(def.dmg));
        }

        public override void OnDamaged()
        {
            if (!rolledFlee && e.health.hp > 0 && e.health.hp < e.health.max * 0.3f)
            {
                rolledFlee = true;
                if (UnityEngine.Random.value < 0.4f)
                {
                    st = S.Flee; stT = 3.5f;
                    CreatureEvents.RaiseActed(e, "flee");
                }
            }
        }

        protected override bool FacesMove { get { return st != S.Flee; } }
    }

    // =========================================================================
    //  8. Fares — patrouille large (10), détecte à 6, charge à 5 u/s,
    //     coup de lance toutes les 2,5 s ; brume spectrale et lueur bleue
    // =========================================================================
    public class FaresBrain : CreatureBrain
    {
        Vector2 chargeDir;
        float chargeCd = 1.5f;

        protected override void Init()
        {
            patrolRadius = 10f; detectRadius = 6f; loseRadius = 11f; patrolSpeed = 1.4f; chaseSpeed = 2.2f;
            if (FX.I != null)
            {
                FX.I.Emitter(e.transform, new Vector3(0, 1.2f, 0), true, 6f, new Color(0.62f, 0.76f, 1f, 0.8f), new Color(0.29f, 0.44f, 0.65f, 0.6f),
                             0.6f, 1.2f, new Vector2(-0.2f, 0.2f), new Vector2(0.2f, 0.6f), 1.4f, 0f, 0.8f);
                FX.I.Emitter(e.transform, new Vector3(0, 0.15f, 0), false, 9f, new Color(0.75f, 0.85f, 1f, 0.45f), new Color(0.5f, 0.6f, 0.8f, 0.3f),
                             0.8f, 1.4f, new Vector2(-0.3f, 0f), new Vector2(0.3f, 0.15f), 3.5f, 0f, 1.2f);
            }
            Glow(new Color(0.55f, 0.7f, 1f), new Vector2(0, 1.2f), 2.6f, 0.8f, false);
        }

        public override float ContactRadius { get { return st == S.Special ? 0f : 0.5f; } }

        protected override void Tick(float dt, float dist, Vector2 toP)
        {
            chargeCd -= dt;
            switch (st)
            {
                case S.Windup:      // se cabre avant de charger
                    anim.sr.color = (Mathf.FloorToInt(stT * 16) % 2 == 0) ? Color.white : new Color(0.7f, 0.85f, 1f);
                    if (stT <= 0)
                    {
                        st = S.Special; stT = 1.2f; chargeDir = toP;
                        Face(chargeDir); Play("move", true);
                        CreatureEvents.RaiseActed(e, "charge");
                    }
                    return;
                case S.Special:     // charge en ligne droite
                    e.moveDir = chargeDir * 5f;
                    if (Vector2.Distance(P.Center, e.Center) < 0.9f)
                    {
                        var d = Dmg(def.dmg); d.knockback = 11;
                        CombatSystem.I.ApplyDamage(P.health, d);
                    }
                    if (stT <= 0 || !Walkable((Vector2)e.transform.position + chargeDir * 0.7f + Vector2.up * 0.3f))
                    {
                        st = S.Recover; stT = 0.8f; anim.sr.color = Color.white; Play("idle");
                        CombatSystem.I.SpawnFx("dust", e.transform.position, 0.5f, 1.6f);
                    }
                    return;
                case S.Attack:
                    if (stT <= 0) { st = S.Recover; stT = 0.4f; Play("idle"); }
                    return;
                case S.Recover:
                    if (stT <= 0) st = S.Chase;
                    return;
            }
            if (!Sees(dist)) { Patrol(dt); return; }
            if (chargeCd <= 0 && dist > 2.5f && dist < 7f)
            {
                st = S.Windup; stT = 0.6f; chargeCd = 4f;
                return;
            }
            if (dist > 1.6f) { e.moveDir = toP * chaseSpeed * e.health.SpeedMul; Play("move"); }
            else Play("idle");
            if (atkCd <= 0 && dist < 2f) { st = S.Attack; stT = 0.45f; atkCd = 2.5f; Face(toP); Play("attack", true); }
        }

        public override void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2) return;
            CreatureEvents.RaiseActed(e, "lance");
            var d = Dmg(def.dmg); d.knockback = 9;
            Melee(2.1f, d);
        }
    }
}
