// =============================================================================
//  Bosses.cs — les 5 boss et leurs mécaniques.
//   Ifri (cavernes)        : crachats de lave, poing, stalactites ; forme de lave que seule
//                            l'eau (jarres à briser près de lui) rend vulnérable
//   Aïcha Kandicha (oasis) : séduction (charme), colère (vagues, lotus), vérité (pieds de
//                            chamelle, rugissement, attaque finale)
//   Anzar (Atlas)          : quatre phases — pluie, foudre, tempête, ciel déchiré
//   Gurzil (désert)        : charge et hache, piliers-obstacles (qui brisent sa charge), rage
//   Antée (citadelle)      : se régénère au sol ; soulevé par le vent et gardé en l'air
//                            par le tapis magique, il finit par devenir vulnérable.
//  Cadences et phases : fiche du bestiaire, dégâts convertis en cœurs.
//   Tanit et Ahilal (Échos du Tamazgha) : boss articulés, voir EchoBosses.cs.
// =============================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class BossBase : MonoBehaviour
    {
        public string id, displayName;
        public Health health;
        public SpriteAnimator anim;
        public bool started, dying;
        public int phase = 1;
        protected Rigidbody2D rb;
        protected Vector2 home;
        protected bool invulnerable;
        protected float contactR = 0.9f;

        public static BossBase SpawnBoss(string id, Vector2 pos, Transform parent)
        {
            if (Game.I.Has("boss_" + id + "_dead")) return null;
            var go = new GameObject("Boss_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 1;
            BossBase b;
            switch (id)
            {
                case "ifri": b = go.AddComponent<IfriBoss>(); break;
                case "aicha": b = go.AddComponent<AichaBoss>(); break;
                case "anzar": b = go.AddComponent<AnzarBoss>(); break;
                case "gurzil": b = go.AddComponent<GurzilBoss>(); break;
                case "tanit": b = go.AddComponent<TanitBoss>(); break;
                case "ahilal": b = go.AddComponent<AhilalBoss>(); break;
                default: b = go.AddComponent<AnteeBoss>(); break;
            }
            b.Init(id);
            WorldManager.I.boss = b;
            return b;
        }

        protected virtual void Init(string bid)
        {
            id = bid;
            EnemyDef def;
            DB.Enemies.TryGetValue("boss_" + id, out def);
            displayName = def != null ? def.name : id;
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.mass = 50;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.8f; col.offset = new Vector2(0, 0.8f);
            health = gameObject.AddComponent<Health>();
            health.hp = health.max = def != null ? def.hp : 40;
            health.weak = def != null ? ElemUtil.Parse(def.weak) : Elem.None;
            health.immune = def != null ? ElemUtil.Parse(def.immune) : Elem.None;
            health.defense = 0;
            health.onDamaged = OnDamaged;
            health.onDeath = Die;
            CreateVisual();
            home = transform.position;
        }

        /// <summary>Apparence du boss : planche animée (boss d'origine) ou squelette de pièces (RigBoss).</summary>
        protected virtual void CreateVisual()
        {
            anim = SpriteAnimator.Create("sprite", transform, "boss_" + id, "idle");
            anim.transform.localPosition = new Vector3(0, -0.1f, 0);
        }

        /// <summary>Joue une pose / animation nommée (cinématiques, attaques).</summary>
        public virtual void Pose(string name, bool restart = true) { if (anim != null) anim.Play(name, restart); }
        protected virtual void FlashHit() { if (anim != null) anim.Flash(0.12f); }
        /// <summary>Numéro de phase pour une vie donnée (par défaut : trois tiers).</summary>
        protected virtual int PhaseFor(int hp, int max) { return hp <= max / 3 ? 3 : hp <= max * 2 / 3 ? 2 : 1; }
        protected virtual string BossMusic { get { return id == "antee" ? "final" : "boss"; } }
        /// <summary>Nom en tifinagh affiché au-dessus de la barre de vie (vide = aucun).</summary>
        public virtual string TifName { get { return ""; } }

        public Vector2 Center { get { return (Vector2)transform.position + Vector2.up * 1.2f; } }
        protected PlayerController P { get { return PlayerController.I; } }
        protected Vector2 ToPlayer { get { return P == null ? Vector2.down : (P.Center - Center).normalized; } }

        void Update()
        {
            if (dying || P == null) return;
            if (!started && Game.Playing && Game.I.Has("boss_" + id + "_intro"))
            {
                started = true;
                AudioManager.I.PlayMusic(BossMusic);
                StartCoroutine(Brain());
            }
            if (started && Game.Playing)
            {
                if (Vector2.Distance(P.Center, Center) < contactR)
                    CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 2, source = Center, knockback = 9 });
                Tick(Time.deltaTime);
                int np = PhaseFor(health.hp, health.max);
                if (np != phase) { phase = np; OnPhase(np); }
            }
        }

        protected virtual void Tick(float dt) { }
        protected virtual void OnDeathStart() { }
        protected virtual void OnPhase(int p) { CameraController.I.Shake(0.4f, 0.12f); AudioManager.I.Sfx("roar"); }
        protected virtual IEnumerator Brain() { yield break; }

        protected IEnumerator Wait(float t)
        {
            float e = 0;
            while (e < t) { if (Game.Playing) e += Time.deltaTime; yield return null; }
        }

        protected IEnumerator PlayAnim(string a, float min = 0)
        {
            anim.Play(a, true);
            float e = 0;
            while ((!anim.finished || e < min) && e < 4f) { if (Game.Playing) e += Time.deltaTime; yield return null; }
        }

        protected IEnumerator MoveTo(Vector2 target, float speed, float maxT = 3f)
        {
            float e = 0;
            while (Vector2.Distance(transform.position, target) > 0.1f && e < maxT)
            {
                if (Game.Playing)
                {
                    e += Time.deltaTime;
                    Vector2 np = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
                    rb.MovePosition(np);
                }
                yield return null;
            }
        }

        protected void Shoot(string kind, Vector2 dir, float speed, int dmg, Elem e = Elem.None, Status s = Status.None)
        {
            CombatSystem.I.SpawnProjectile(kind, Center + dir * 0.8f, dir, speed,
                new DamageInfo { amount = dmg, elem = e, status = s, statusChance = 0.4f, knockback = 6, source = Center }, false, 4f);
        }

        protected void Ring(string kind, int n, float speed, int dmg, float offset, Elem e = Elem.None)
        {
            for (int i = 0; i < n; i++)
            {
                float a = offset + i * Mathf.PI * 2 / n;
                Shoot(kind, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed, dmg, e);
            }
        }

        /// <summary>Attaque au sol annoncée : cercle d'alerte puis impact.</summary>
        protected IEnumerator Strike(Vector2 at, float delay, float radius, int dmg, string fx, Elem e = Elem.None, Status s = Status.None)
        {
            var warn = CombatSystem.I.SpawnFx("shock", at, delay, radius);
            warn.SetTint(Pal.A(Pal.Garance, 0.8f));
            yield return Wait(delay);
            CombatSystem.I.SpawnFx(fx, at, 0.5f, 1.5f);
            if (P != null && Vector2.Distance(P.Feet + Vector2.up * 0.3f, at) < radius * 0.6f + 0.3f)
                CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = dmg, elem = e, status = s, statusChance = 0.5f, knockback = 8, source = at });
        }

        protected Vector2 ArenaPoint()
        {
            var wm = WorldManager.I;
            for (int k = 0; k < 20; k++)
            {
                Vector2 p = new Vector2(Random.Range(2f, wm.W - 2f), Random.Range(2f, wm.H - 2f));
                char c = wm.TileAt(p);
                if (!WorldManager.IsSolidTile(c) && !WorldManager.IsGap(c)) return p;
            }
            return home;
        }

        public virtual void Hit(DamageInfo d)
        {
            if (!started || dying) return;
            if (invulnerable)
            {
                CombatSystem.I.Popup(Center + Vector2.up, "Immunisé", Pal.Pierre);
                AudioManager.I.Sfx("takouba_hit", 0.5f, 0.7f);
                return;
            }
            CombatSystem.I.ApplyDamage(health, d);
        }

        protected virtual void OnDamaged(int amount, Vector2 from, bool crit)
        {
            FlashHit();
            health.iframes = 0.25f;
            AudioManager.I.Sfx("enemy_hurt", 0.9f, 0.7f);
        }

        protected void Die()
        {
            if (dying) return;
            dying = true;
            StopAllCoroutines();
            rb.linearVelocity = Vector2.zero;
            GetComponent<Collider2D>().enabled = false;
            Game.I.Set("boss_" + id + "_dead");
            foreach (var e in new List<Enemy>(WorldManager.I.enemies)) if (e != null && e.alive) e.health.hp = 0;
            AudioManager.I.PlayMusic("", 0.5f);
            AudioManager.I.Sfx("enemy_die", 1f, 0.6f);
            CameraController.I.Shake(0.8f, 0.15f);
            Pose("death", true);
            OnDeathStart();
            Game.I.Frozen = true;
            Game.I.Delay(2.2f, () =>
            {
                Game.I.Frozen = false;
                CutsceneManager.I.Play("boss_" + id + "_victory", () =>
                {
                    WorldManager.I.boss = null;
                    Destroy(gameObject);
                    if (id == "antee") { Game.I.Ending(); return; }
                    AudioManager.I.PlayMusic(WorldManager.I.room != null ? WorldManager.I.room.music : "village");
                });
            });
        }
    }

    /// <summary>Zone temporaire au sol : lave, flaque, sables.</summary>
    public class Hazard : MonoBehaviour
    {
        public float radius = 0.8f, life = 5f;
        public int dmg = 1;
        public Elem elem;
        public Status status;
        public bool slowOnly;
        float tick;

        public static Hazard Make(string fx, Vector2 pos, float r, float life, int dmg, Elem e, Status s, bool slowOnly)
        {
            var a = CombatSystem.I.SpawnFx(fx, pos, life, r * 1.4f);
            a.sr.sortingOrder = -400;
            var h = a.gameObject.AddComponent<Hazard>();
            h.radius = r; h.life = life; h.dmg = dmg; h.elem = e; h.status = s; h.slowOnly = slowOnly;
            return h;
        }

        void Update()
        {
            if (!Game.Playing || PlayerController.I == null) return;
            tick -= Time.deltaTime;
            if (Vector2.Distance(PlayerController.I.Feet, transform.position) < radius && !PlayerController.I.IsFlying)
            {
                if (slowOnly) PlayerController.I.health.AddStatus(Status.Slow, 0.5f);
                else if (tick <= 0) { tick = 0.8f; CombatSystem.I.ApplyDamage(PlayerController.I.health, new DamageInfo { amount = dmg, elem = elem, status = status, statusChance = 0.5f, source = transform.position }); }
            }
        }
    }

    // ------------------------------------------------------------------ outils communs aux boss de la fiche

    /// <summary>Cible frappable qui n'est ni un ennemi ni un boss (jarres d'eau d'Ifri, piliers…).</summary>
    public interface IStrikeTarget { void Hit(DamageInfo d); }

    /// <summary>Danger mobile qui poursuit la gardienne (tornade d'Anzar).</summary>
    public class Chaser : MonoBehaviour
    {
        public float speed = 2.2f, life = 5f;
        public int dmg = 2;
        public Elem elem;
        float hitT;

        public static Chaser Make(string fx, Vector2 at, float speed, float life, int dmg, Elem e, float scale = 1.6f)
        {
            var a = CombatSystem.I.SpawnFx(fx, at, life, scale);
            var c = a.gameObject.AddComponent<Chaser>();
            c.speed = speed; c.life = life; c.dmg = dmg; c.elem = e;
            return c;
        }

        void Update()
        {
            var p = PlayerController.I;
            if (!Game.Playing || p == null) return;
            life -= Time.deltaTime; hitT -= Time.deltaTime;
            transform.position = Vector2.MoveTowards(transform.position, p.Feet, speed * Time.deltaTime);
            if (hitT <= 0 && Vector2.Distance(transform.position, p.Feet) < 0.7f && !p.IsFlying)
            {
                hitT = 1f;
                CombatSystem.I.ApplyDamage(p.health, new DamageInfo { amount = dmg, elem = elem, knockback = 8, source = transform.position });
            }
        }
    }

    /// <summary>Pilier de Gurzil : obstacle solide quelques secondes ; une charge qui le percute s'y brise.</summary>
    public class GurzilPillar : MonoBehaviour
    {
        public static readonly List<GurzilPillar> All = new List<GurzilPillar>();
        float life = 7f;

        public static GurzilPillar Make(Vector2 at)
        {
            var a = CombatSystem.I.SpawnFx("pillar", at, 7.2f, 1.4f);
            var p = a.gameObject.AddComponent<GurzilPillar>();
            var col = a.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.7f, 0.5f); col.offset = new Vector2(0, 0.2f);
            return p;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Update() { if (Game.Playing) { life -= Time.deltaTime; if (life <= 0) Destroy(gameObject); } }

        public void Shatter()
        {
            CombatSystem.I.SpawnFx("dust", transform.position, 0.6f, 2f);
            AudioManager.I.Sfx("door_stone", 0.9f, 1.3f);
            Destroy(gameObject);
        }
    }

    /// <summary>Jarre d'eau de la caverne d'Ifri : la briser près de lui le refroidit.</summary>
    public class IfriWaterJar : MonoBehaviour, IStrikeTarget
    {
        public static readonly List<IfriWaterJar> All = new List<IfriWaterJar>();

        public static IfriWaterJar Make(Vector2 at)
        {
            var go = new GameObject("Jarre d'eau");
            go.transform.SetParent(WorldManager.I.roomRoot, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Res.GetSheet("props_caves").Index(3);
            sr.color = new Color(0.7f, 0.85f, 1f);
            sr.sortingOrder = Mathf.RoundToInt(-at.y * 10);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, 0.5f); col.offset = new Vector2(0, 0.25f); col.isTrigger = true;
            CombatSystem.I.SpawnFx("foam", at + Vector2.up * 0.3f, 0.5f, 1f);
            return go.AddComponent<IfriWaterJar>();
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Hit(DamageInfo d)
        {
            AudioManager.I.Sfx("pot_break"); AudioManager.I.Sfx("splash", 0.9f);
            CombatSystem.I.SpawnFx("foam", (Vector2)transform.position + Vector2.up * 0.3f, 0.7f, 2.4f);
            if (FX.I != null) FX.I.Burst(transform.position + Vector3.up * 0.3f, new Color(0.5f, 0.8f, 1f), 18, 2.5f);
            var ifri = WorldManager.I.boss as IfriBoss;
            if (ifri != null && Vector2.Distance(ifri.transform.position, transform.position) < 2.6f) ifri.Douse();
            Destroy(gameObject);
        }
    }

    // ------------------------------------------------------------------ Ifri
    //  Phase 1 : crachat de lave (3 s), coup de poing (2,5 s)
    //  Phase 2 : + stalactites (4 s)
    //  Phase 3 : forme de lave pure — insensible aux coups, sensible à l'eau (×3) ;
    //            briser une jarre d'eau près de lui le refroidit un instant. Attaque toutes les 2 s.
    public class IfriBoss : BossBase
    {
        float spitT = 1.5f, punchT = 2.5f, stalT = 4f, lavaT = 2f, jarT, dousedT;
        public bool Doused { get { return dousedT > 0; } }

        protected override void Init(string bid)
        {
            base.Init(bid);
            if (FX.I != null)
                FX.I.Emitter(transform, new Vector3(0, 2.2f, 0), true, 8f, new Color(1f, 0.42f, 0.2f, 0.9f), new Color(1f, 0.84f, 0.2f, 0.8f),
                             0.5f, 1.1f, new Vector2(-0.4f, 0.6f), new Vector2(0.4f, 1.4f), 2f, 0f, 1.2f);
#if TIZIRI_URP
            if (HD2D.Active) HD2D.Point(transform, new Vector2(0, 1.8f), new Color(1f, 0.5f, 0.2f), 4.5f, 1.1f, true);
#endif
        }

        protected override void Tick(float dt)
        {
            if (dousedT > 0)
            {
                dousedT -= dt;
                anim.SetTint(new Color(0.65f, 0.7f, 0.8f));
                if (dousedT <= 0) { anim.SetTint(Color.white); anim.Play("lava"); }
            }
            if (phase == 3)
            {
                // les jarres réapparaissent tant qu'il en manque
                jarT -= dt;
                if (jarT <= 0 && IfriWaterJar.All.Count < 3) { jarT = 6f; IfriWaterJar.Make(ArenaPoint()); }
            }
        }

        public void Douse()
        {
            if (phase < 3) return;
            dousedT = 4f;
            anim.Play("idle", true);
            Game.Notify("L'eau fige la lave d'Ifri : frappe maintenant !");
            AudioManager.I.Sfx("fire", 1f, 0.6f);
            CombatSystem.I.SpawnFx("smoke", Center, 1f, 2.5f);
        }

        public override void Hit(DamageInfo d)
        {
            if (phase == 3 && !dying && started)
            {
                bool water = d.elem == Elem.Water || d.elem == Elem.Ice;
                if (water || Doused)
                {
                    d.amount *= 3;            // l'eau le blesse trois fois plus
                    d.elem = Elem.None;       // (ne pas cumuler avec la faiblesse ordinaire)
                }
                else
                {
                    CombatSystem.I.Popup(Center + Vector2.up, "La lave absorbe le coup", Pal.Or);
                    AudioManager.I.Sfx("fire", 0.5f, 1.3f);
                    if (Once("tip_ifri_eau")) Game.Notify("Insensible aux coups... Brise une jarre d'eau près de lui !");
                    return;
                }
            }
            base.Hit(d);
        }

        bool Once(string flag) { if (Game.I.Has(flag)) return false; Game.I.Set(flag); return true; }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                if (Doused) { yield return null; continue; }
                float dt = Time.deltaTime;
                if (Game.Playing) { spitT -= dt; punchT -= dt; stalT -= dt; lavaT -= dt; }
                if (phase == 3)
                {
                    if (lavaT <= 0)
                    {
                        lavaT = 2f;
                        // forme de lave : anneau de lave puis flaque sous la gardienne
                        anim.Play("lava", true); AudioManager.I.Sfx("fireball", 0.9f, 0.7f);
                        Ring("lava", 10, 4.5f, 3, Time.time, Elem.Fire);
                        if (P != null) Hazard.Make("lava", P.Feet, 0.8f, 4f, 1, Elem.Fire, Status.Burn, false);
                        yield return Wait(0.5f);
                    }
                }
                else if (phase >= 2 && stalT <= 0)
                {
                    stalT = 4f;
                    anim.Play("stalactite", true); AudioManager.I.Sfx("roar", 0.7f);
                    for (int k = 0; k < 6; k++)
                    {
                        Vector2 at = k == 0 && P != null ? P.Feet + Vector2.up * 0.3f : ArenaPoint();
                        StartCoroutine(Strike(at, 0.9f, 1.4f, 1, "stalactite"));
                        yield return Wait(0.15f);
                    }
                    anim.Play("idle");
                }
                else if (spitT <= 0)
                {
                    spitT = 3f;
                    anim.Play("spit", true); AudioManager.I.Sfx("fireball");
                    yield return Wait(0.35f);
                    for (int k = -1; k <= 1; k++) Shoot("lava", Rotate(ToPlayer, k * 18), 5.5f, 2, Elem.Fire, Status.Burn);
                    yield return Wait(0.3f);
                    anim.Play("idle");
                }
                else if (punchT <= 0)
                {
                    punchT = 2.5f;
                    if (P != null && Vector2.Distance(P.Feet, transform.position) > 3f) yield return MoveTo(Vector2.MoveTowards(transform.position, P.Feet, 2f), 2.2f, 0.9f);
                    yield return PlayAnim("punch");
                    CameraController.I.Shake(0.4f, 0.12f); AudioManager.I.Sfx("door_stone", 1f, 0.6f);
                    CombatSystem.I.SpawnFx("shock", (Vector2)transform.position, 0.5f, 4f);
                    if (FX.I != null) FX.I.Burst(transform.position, new Color(1f, 0.42f, 0.2f), 14, 2.5f);
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 3.2f && !P.IsDashing)
                        CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 2, source = transform.position, knockback = 10 });
                    anim.Play("idle");
                }
                yield return null;
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("Ifri fait trembler la voûte : des stalactites tombent !");
            if (p == 3)
            {
                Game.Notify("Ifri se change en lave pure ! Les coups n'y font plus rien...");
                anim.Play("lava");
                for (int k = 0; k < 3; k++) IfriWaterJar.Make(ArenaPoint());
                jarT = 6f;
            }
        }

        protected override void OnDeathStart()
        {
            foreach (var j in IfriWaterJar.All.ToArray()) Destroy(j.gameObject);
            anim.SetTint(Color.white);
        }

        static Vector2 Rotate(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a)); }
    }

    // ------------------------------------------------------------------ Aïcha Kandicha
    //  Phase 1 (séduction) : danse, charme toutes les 3 s (ralentit)
    //  Phase 2 (colère)    : vagues toutes les 2,5 s, invocation de lotus noirs
    //  Phase 3 (vérité)    : révèle ses pieds de chamelle, rugit (invulnérable), attaque finale toutes les 2 s
    public class AichaBoss : BossBase
    {
        ParticleSystem aura, lotus;

        protected override void Init(string bid)
        {
            base.Init(bid);
            if (FX.I != null)
            {
                aura = FX.I.Emitter(transform, new Vector3(0, 0.2f, 0), false, 10f, new Color(0.12f, 0.24f, 0.36f, 0.8f), new Color(0.18f, 0.43f, 0.6f, 0.6f),
                                    0.8f, 1.5f, new Vector2(-0.6f, 0f), new Vector2(0.6f, 0.3f), 3f, 0f, 1.6f);
                lotus = FX.I.Emitter(transform, new Vector3(0, 1.6f, 0), false, 3f, new Color(0.35f, 0.1f, 0.25f, 0.9f), new Color(0.1f, 0.05f, 0.08f, 0.8f),
                                     1f, 2f, new Vector2(-0.5f, -0.2f), new Vector2(0.5f, 0.4f), 2.5f, 0.2f, 1.2f);
            }
        }

        protected override IEnumerator Brain()
        {
            bool waveNext = true;
            while (true)
            {
                if (phase == 1)
                {
                    // séduction : danse gracieuse, puis charme (voile de lotus qui ralentit)
                    anim.Play("dance", true);
                    yield return MoveTo(ArenaPoint(), 3f, 1.5f);
                    anim.Play("dance", true);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = Time.time + k * Mathf.PI / 3;
                        CombatSystem.I.SpawnProjectile("lotus", Center, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 3f,
                            new DamageInfo { amount = 1, status = Status.Slow, statusChance = 1f, knockback = 3, source = Center }, false, 4f);
                    }
                    AudioManager.I.Sfx("note_" + Random.Range(0, 4), 0.7f, 0.9f);
                    anim.Play("idle");
                    yield return Wait(1.5f);
                }
                else if (phase == 2)
                {
                    if (waveNext)
                    {
                        yield return PlayAnim("wave");
                        AudioManager.I.Sfx("water_wave");
                        for (int k = -2; k <= 2; k++) Shoot("wave", new Vector2(ToPlayer.x + k * 0.25f, ToPlayer.y).normalized, 4.5f, 2, Elem.Water);
                    }
                    else
                    {
                        yield return PlayAnim("lotus");
                        for (int k = 0; k < 4; k++) Hazard.Make("lotus", ArenaPoint(), 0.7f, 6f, 1, Elem.Water, Status.Poison, false);
                        Ring("lotus", 10, 3f, 2, Time.time);
                    }
                    waveNext = !waveNext;
                    anim.Play("idle");
                    yield return Wait(2.5f);
                }
                else
                {
                    // vérité : attaque finale — elle fond sur la gardienne, griffes en avant
                    anim.Play("final", true);
                    for (int k = 0; k < 2 && P != null; k++)
                    {
                        yield return MoveTo(P.Feet, 7f, 0.55f);
                        CameraController.I.Shake(0.25f, 0.08f);
                        if (P != null && Vector2.Distance(P.Feet, transform.position) < 1.6f)
                            CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 3, source = transform.position, knockback = 10 });
                        Ring("wave", 8, 4f, 2, k, Elem.Water);
                        yield return Wait(0.3f);
                    }
                    anim.Play("idle");
                    yield return Wait(1.2f);
                }
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2)
            {
                Game.Notify("Aïcha Kandicha laisse éclater sa colère !");
                if (aura != null) { var em = aura.emission; em.rateOverTime = 18f; }
            }
            else if (p == 3)
            {
                StopAllCoroutines();
                StartCoroutine(Reveal());
            }
        }

        IEnumerator Reveal()
        {
            invulnerable = true;
            Game.Notify("Sous la robe rouge... des pieds de chamelle ! La vérité éclate.");
            yield return PlayAnim("reveal");
            yield return PlayAnim("roar");
            AudioManager.I.Sfx("roar"); CameraController.I.Shake(0.6f, 0.15f);
            if (P != null && Vector2.Distance(P.Feet, transform.position) < 4f) P.health.AddStatus(Status.Slow, 2.5f);
            if (lotus != null) { var em = lotus.emission; em.rateOverTime = 10f; }
            invulnerable = false;
            StartCoroutine(Brain());
        }
    }

    // ------------------------------------------------------------------ Anzar
    //  Phase pluie (100-75 %)   : flaques qui ralentissent toutes les 3 s
    //  Phase foudre (75-50 %)   : éclairs ciblés toutes les 2,5 s
    //  Phase tempête (50-25 %)  : tornade qui suit la gardienne toutes les 4 s
    //  Phase finale (< 25 %)    : ciel déchiré, attaque combinée toutes les 2 s
    public class AnzarBoss : BossBase
    {
        protected override void Init(string bid)
        {
            base.Init(bid); contactR = 0.7f;
            if (FX.I != null)
                FX.I.Emitter(transform, new Vector3(0, 2.6f, 0), false, 18f, new Color(0.53f, 0.81f, 0.92f, 0.8f), new Color(0.6f, 0.75f, 0.9f, 0.6f),
                             0.5f, 0.9f, new Vector2(-0.1f, -3f), new Vector2(0.1f, -2f), 1.2f, 0f, 2.4f);
        }

        protected override int PhaseFor(int hp, int max) { return hp <= max / 4 ? 4 : hp <= max / 2 ? 3 : hp <= max * 3 / 4 ? 2 : 1; }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                switch (phase)
                {
                    case 1:
                        anim.Play("rain", true); AudioManager.I.Sfx("water_flow", 0.8f);
                        for (int k = 0; k < 3; k++) Hazard.Make("rain", k == 0 && P != null ? P.Feet : ArenaPoint(), 1.2f, 6f, 0, Elem.Water, Status.Slow, true);
                        yield return MoveTo(ArenaPoint(), 2.5f, 1.2f);
                        yield return Wait(1.6f);
                        break;
                    case 2:
                        anim.Play("lightning", true);
                        if (P != null) StartCoroutine(Strike(P.Feet + Vector2.up * 0.3f, 0.75f, 1.3f, 2, "lightning"));
                        AudioManager.I.Sfx("lightning", 0.8f);
                        CameraController.I.Shake(0.2f, 0.07f);
                        yield return Wait(1.0f);
                        anim.Play("idle");
                        yield return MoveTo(ArenaPoint(), 2.5f, 0.8f);
                        yield return Wait(0.6f);
                        break;
                    case 3:
                        anim.Play("storm", true); AudioManager.I.Sfx("wind_mountain");
                        Chaser.Make("tornado", (Vector2)transform.position + Vector2.down * 0.5f, 2.3f, 3.6f, 2, Elem.Ice);
                        yield return Wait(1.2f);
                        anim.Play("idle");
                        yield return MoveTo(ArenaPoint(), 2.5f, 1.2f);
                        yield return Wait(1.4f);
                        break;
                    default:
                        // ciel déchiré : foudre ciblée + éclairs au hasard + flaques
                        yield return PlayAnim("sky");
                        if (P != null) StartCoroutine(Strike(P.Feet + Vector2.up * 0.3f, 0.7f, 1.3f, 3, "lightning"));
                        for (int k = 0; k < 4; k++) StartCoroutine(Strike(ArenaPoint(), 0.9f, 1.4f, 3, "lightning"));
                        Hazard.Make("rain", ArenaPoint(), 1.2f, 5f, 0, Elem.Water, Status.Slow, true);
                        AudioManager.I.Sfx("lightning", 1f, 0.8f); CameraController.I.Shake(0.35f, 0.1f);
                        yield return Wait(2f);
                        break;
                }
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("La foudre d'Anzar cherche la gardienne !");
            if (p == 3) Game.Notify("Anzar lève la tempête : une tornade te poursuit !");
            if (p == 4) Game.Notify("Le ciel se déchire !");
        }
    }

    // ------------------------------------------------------------------ Gurzil
    //  Phase 1 (100-50 %) : charge toutes les 4 s, hache toutes les 3 s
    //  Phase 2 (50-25 %)  : piliers (obstacles) toutes les 5 s, charge plus rapide
    //  Phase 3 (< 25 %)   : rage, attaque toutes les 1,5 s ; lueur rouge
    public class GurzilBoss : BossBase
    {
        float chargeT = 2f, axeT = 3f, pillarT = 2f, rageT = 1.5f, stunT;

        protected override int PhaseFor(int hp, int max) { return hp <= max / 4 ? 3 : hp <= max / 2 ? 2 : 1; }

        protected override void Tick(float dt) { if (stunT > 0) stunT -= dt; }

        IEnumerator Charge(float speed)
        {
            anim.Play("charge", true); AudioManager.I.Sfx("roar", 0.8f);
            yield return Wait(0.5f);
            if (P == null) yield break;
            Vector2 dir = (P.Feet - (Vector2)transform.position).normalized;
            Vector2 target = (Vector2)transform.position + dir * 9f;
            target.x = Mathf.Clamp(target.x, 1.5f, WorldManager.I.W - 1.5f);
            target.y = Mathf.Clamp(target.y, 1.5f, WorldManager.I.H - 2.5f);
            float e = 0;
            while (Vector2.Distance(transform.position, target) > 0.2f && e < 1.5f)
            {
                if (Game.Playing)
                {
                    e += Time.deltaTime;
                    rb.MovePosition(Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime));
                    if (FX.I != null && Random.value < 0.4f) FX.I.Burst(transform.position, new Color(0.55f, 0.42f, 0.25f), 2, 1f);
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 1.3f && !P.IsDashing)
                        CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 3, source = transform.position, knockback = 12 });
                    // un pilier arrête la charge : Gurzil s'y brise les cornes et reste étourdi
                    foreach (var pl in GurzilPillar.All.ToArray())
                        if (pl != null && Vector2.Distance(pl.transform.position, transform.position) < 1.2f)
                        {
                            pl.Shatter(); stunT = 1.6f;
                            Game.Notify("Gurzil s'écrase contre le pilier !");
                            CameraController.I.Shake(0.4f, 0.12f);
                            anim.Play("idle", true);
                            yield return Wait(1.6f);
                            yield break;
                        }
                }
                yield return null;
            }
            CameraController.I.Shake(0.3f, 0.1f);
            AudioManager.I.Sfx("door_stone", 1f, 0.5f);
        }

        IEnumerator Axe(int dmg)
        {
            if (P != null && Vector2.Distance(P.Feet, transform.position) > 2.5f) yield return MoveTo(Vector2.MoveTowards(transform.position, P.Feet, 2.5f), 3f, 0.8f);
            yield return PlayAnim("smash");
            CameraController.I.Shake(0.5f, 0.14f); AudioManager.I.Sfx("takouba_hit", 1f, 0.5f);
            CombatSystem.I.SpawnFx("dust", (Vector2)transform.position + ToPlayer * 1.4f, 0.6f, 2.4f);
            if (FX.I != null) FX.I.Burst(transform.position, new Color(0.55f, 0.42f, 0.25f), 20, 3f);
            if (P != null && Vector2.Distance(P.Feet, transform.position) < 2.6f && !P.IsDashing)
                CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = dmg, source = transform.position, knockback = 10 });
            Ring("sand", 12, 4.5f, 2, Time.time, Elem.Sand);
        }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                if (Game.Playing) { float dt = Time.deltaTime; chargeT -= dt; axeT -= dt; pillarT -= dt; rageT -= dt; }
                if (stunT > 0) { yield return null; continue; }
                if (phase == 3)
                {
                    if (rageT <= 0)
                    {
                        rageT = 1.5f;
                        if (Random.value < 0.5f) yield return Charge(13f); else yield return Axe(3);
                        anim.Play("rage");
                    }
                }
                else if (phase == 2 && pillarT <= 0)
                {
                    pillarT = 5f;
                    yield return PlayAnim("pillars");
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2 at = k == 0 && P != null ? P.Feet + Random.insideUnitCircle.normalized * 2.2f : ArenaPoint();
                        StartCoroutine(Strike(at, 0.6f, 1.2f, 2, "dust", Elem.Sand));
                        GurzilPillar.Make(at);
                        yield return Wait(0.15f);
                    }
                    if (Game.I != null && !Game.I.Has("tip_gurzil_pilier")) { Game.I.Set("tip_gurzil_pilier"); Game.Notify("Attire sa charge contre un pilier !"); }
                    anim.Play("idle");
                }
                else if (chargeT <= 0)
                {
                    chargeT = 4f;
                    yield return Charge(phase >= 2 ? 13f : 10f);
                    anim.Play("idle");
                }
                else if (axeT <= 0)
                {
                    axeT = 3f;
                    yield return Axe(2);
                    anim.Play("idle");
                }
                yield return null;
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("Gurzil fait jaillir des piliers de pierre !");
            if (p == 3)
            {
                Game.Notify("La rage de Gurzil fait trembler le désert !");
                anim.Play("rage");
#if TIZIRI_URP
                if (HD2D.Active) HD2D.Point(transform, new Vector2(0, 1.6f), new Color(1f, 0.2f, 0.1f), 4f, 1.2f, true);
#endif
            }
        }

        protected override void OnDeathStart() { foreach (var p in GurzilPillar.All.ToArray()) p.Shatter(); }
    }

    // ------------------------------------------------------------------ Antée
    //  Se régénère tant qu'il touche le sol.
    //  Phase 1 (100-66 %) : attaque toutes les 2 s
    //  Phase 2 (66-33 %)  : racines-pièges toutes les 5 s, attaque toutes les 1,8 s
    //  Phase 3 (< 33 %)   : invulnérable tant qu'il touche le sol ; les bouches de vent (gasba) le soulèvent,
    //                       et le tapis magique le maintient en l'air. Tenu 10 s en l'air : il devient vulnérable.
    public class AnteeBoss : BossBase
    {
        float regenT, liftT, airTotal, atkT = 2f, rootT = 3f;
        bool broken;          // tenu 10 s en l'air : plus de régénération ni d'invulnérabilité
        ParticleSystem regenFx;
        public bool Lifted { get { return liftT > 0; } }

        protected override void Init(string bid)
        {
            base.Init(bid);
            contactR = 1.1f;
            if (FX.I != null)
                regenFx = FX.I.Emitter(transform, new Vector3(0, 0.3f, 0), true, 6f, new Color(0.45f, 1f, 0.45f, 0.8f), new Color(0.13f, 0.55f, 0.13f, 0.6f),
                                       0.6f, 1.2f, new Vector2(-0.2f, 0.6f), new Vector2(0.2f, 1.4f), 1.6f, 0f, 1.6f);
        }

        protected override void Tick(float dt)
        {
            // soulevé par une bouche de vent active ?
            if (liftT <= 0)
            {
                var v = WindVent.ActiveNear(transform.position, 1.3f);
                if (v != null)
                {
                    liftT = 4.5f;
                    anim.Play("lifted", true);
                    AudioManager.I.Sfx("wind_desert");
                    Game.Notify(phase == 3 && !broken ? "Antée est soulevé ! Garde-le en l'air avec le tapis magique !" : "Antée est soulevé de terre ! Il ne peut plus se régénérer !");
                    StopAllCoroutines();
                    StartCoroutine(LiftedCo());
                }
            }
            else
            {
                airTotal += dt;
                if (phase == 3 && !broken && airTotal >= 10f)
                {
                    broken = true;
                    Game.Notify("Coupé de la Terre trop longtemps, Antée vacille : il est vulnérable !");
                    CameraController.I.Shake(0.6f, 0.15f);
                    AudioManager.I.Sfx("roar", 1f, 0.7f);
                }
            }
            invulnerable = phase == 3 && liftT <= 0 && !broken;
            bool regen = liftT <= 0 && !broken;
            if (regenFx != null) { var em = regenFx.emission; em.rateOverTime = regen ? 6f : 0f; }
            // régénération au contact du sol (fils de Gaïa) — environ 10 PV/s de la fiche
            if (regen)
            {
                regenT += dt;
                if (regenT > 1.4f && health.hp < health.max)
                {
                    regenT = 0;
                    health.hp = Mathf.Min(health.max, health.hp + 1);
                    CombatSystem.I.Popup(Center + Vector2.up * 0.6f, "+1", Pal.Turquoise);
                }
            }
        }

        IEnumerator LiftedCo()
        {
            float e = 0;
            while (liftT > 0)
            {
                if (Game.Playing)
                {
                    e += Time.deltaTime;
                    // le tapis magique : voler près de lui le garde en l'air
                    bool carpet = P != null && P.IsFlying && Vector2.Distance(P.Feet, transform.position) < 3f;
                    if (!carpet) liftT -= Time.deltaTime;
                    else if ((int)(e * 4) % 2 == 0) CombatSystem.I.SpawnFx("dust", (Vector2)transform.position, 0.3f, 1.2f);
                }
                yield return null;
            }
            liftT = 0;
            anim.Play("idle", true);
            StartCoroutine(Brain());
        }

        public override void Hit(DamageInfo d)
        {
            if (Lifted || broken) d.amount *= 2;
            base.Hit(d);
        }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                if (P == null) { yield return null; continue; }
                if (Game.Playing) { atkT -= Time.deltaTime; rootT -= Time.deltaTime; }
                // poursuit la gardienne (on peut l'attirer vers les bouches de vent)
                anim.Play("idle");
                if (Vector2.Distance(transform.position, P.Feet) > 1.8f && Game.Playing)
                    rb.MovePosition(Vector2.MoveTowards(transform.position, P.Feet, (1.4f + phase * 0.3f) * Time.deltaTime));
                if (phase >= 2 && rootT <= 0)
                {
                    rootT = 5f;
                    yield return PlayAnim("roots");
                    AudioManager.I.Sfx("vines", 0.8f, 0.8f);
                    for (int k = 0; k < 4 && P != null; k++)
                    {
                        Vector2 at = P.Feet + Random.insideUnitCircle;
                        StartCoroutine(Strike(at, 0.8f, 1.2f, 2, "root", Elem.None, Status.Slow));
                        Hazard.Make("root", at, 0.6f, 5f, 1, Elem.None, Status.Slow, false);
                        yield return Wait(0.3f);
                    }
                }
                else if (atkT <= 0 && Vector2.Distance(transform.position, P.Feet) < 3f)
                {
                    atkT = broken ? 1.4f : phase >= 2 ? 1.8f : 2f;
                    yield return PlayAnim("attack");
                    CameraController.I.Shake(0.45f, 0.14f);
                    CombatSystem.I.SpawnFx("shock", (Vector2)transform.position + Vector2.up * 0.3f, 0.5f, 3.4f);
                    if (FX.I != null) FX.I.Burst(transform.position, new Color(0.55f, 0.42f, 0.25f), 20, 3f);
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 2.8f && !P.IsDashing)
                        CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 3, source = transform.position, knockback = 12 });
                }
                yield return null;
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("Les racines d'Antée jaillissent du sol !");
            if (p == 3) { anim.Play("rise", true); Game.Notify("Antée devient invulnérable tant qu'il touche le sol... La gasba, le vent, puis le tapis !"); }
        }
    }
}
