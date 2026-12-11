// =============================================================================
//  Bosses.cs — les 5 boss et leurs mécaniques.
//   Ifri (cavernes)        : crachats de lave, séisme, stalactites, forme de lave
//   Aïcha Kandicha (oasis) : danse et lotus noirs, vagues, révélation (pieds de chamelle)
//   Anzar (Atlas)          : pluie et flaques, foudre ciblée, tornades, ciel déchiré
//   Gurzil (désert)        : charge de taureau, frappe de hache (onde), piliers, rage
//   Antée (citadelle)      : se régénère tant qu'il touche le sol ; il faut le soulever
//                            grâce aux bouches de vent activées par la gasba.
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
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.8f; col.offset = new Vector2(0, 0.8f);
            health = gameObject.AddComponent<Health>();
            health.hp = health.max = def != null ? def.hp : 40;
            health.weak = def != null ? ElemUtil.Parse(def.weak) : Elem.None;
            health.immune = def != null ? ElemUtil.Parse(def.immune) : Elem.None;
            health.defense = 0;
            health.onDamaged = OnDamaged;
            health.onDeath = Die;
            anim = SpriteAnimator.Create("sprite", transform, "boss_" + id, "idle");
            anim.transform.localPosition = new Vector3(0, -0.1f, 0);
            home = transform.position;
        }

        public Vector2 Center { get { return (Vector2)transform.position + Vector2.up * 1.2f; } }
        protected PlayerController P { get { return PlayerController.I; } }
        protected Vector2 ToPlayer { get { return P == null ? Vector2.down : (P.Center - Center).normalized; } }

        void Update()
        {
            if (dying || P == null) return;
            if (!started && Game.Playing && Game.I.Has("boss_" + id + "_intro"))
            {
                started = true;
                AudioManager.I.PlayMusic(id == "antee" ? "final" : "boss");
                StartCoroutine(Brain());
            }
            if (started && Game.Playing)
            {
                if (Vector2.Distance(P.Center, Center) < contactR)
                    CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 2, source = Center, knockback = 9 });
                Tick(Time.deltaTime);
                int np = health.hp <= health.max / 3 ? 3 : health.hp <= health.max * 2 / 3 ? 2 : 1;
                if (np != phase) { phase = np; OnPhase(np); }
            }
        }

        protected virtual void Tick(float dt) { }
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
            anim.Flash(0.12f);
            health.iframes = 0.25f;
            AudioManager.I.Sfx("enemy_hurt", 0.9f, 0.7f);
        }

        void Die()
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
            anim.Play("death", true);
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

    // ------------------------------------------------------------------ Ifri
    public class IfriBoss : BossBase
    {
        protected override IEnumerator Brain()
        {
            while (true)
            {
                int r = Random.Range(0, 3);
                if (r == 0)
                {
                    anim.Play("spit", true); AudioManager.I.Sfx("fire");
                    yield return Wait(0.35f);
                    for (int k = -1; k <= 1; k++) Shoot("lava", Rotate(ToPlayer, k * 18), 5.5f + phase, 2, Elem.Fire, Status.Burn);
                    if (phase >= 2) { yield return Wait(0.3f); Ring("lava", 8, 4f, 1, Time.time, Elem.Fire); }
                }
                else if (r == 1)
                {
                    yield return PlayAnim("punch");
                    CameraController.I.Shake(0.4f, 0.12f); AudioManager.I.Sfx("door_stone", 1f, 0.6f);
                    CombatSystem.I.SpawnFx("shock", (Vector2)transform.position, 0.5f, 4f);
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 3.2f && !P.IsDashing)
                        CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 2, source = transform.position, knockback = 10 });
                }
                else
                {
                    anim.Play("stalactite", true); AudioManager.I.Sfx("roar", 0.7f);
                    int n = 3 + phase * 2;
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 at = k == 0 && P != null ? P.Feet + Vector2.up * 0.3f : ArenaPoint();
                        StartCoroutine(Strike(at, 0.9f, 1.4f, 2, "stalactite"));
                        yield return Wait(0.15f);
                    }
                }
                if (phase == 3 && Random.value < 0.5f) Hazard.Make("lava", P != null ? P.Feet : home, 0.8f, 4f, 1, Elem.Fire, Status.Burn, false);
                anim.Play(phase == 3 ? "lava" : "idle");
                yield return Wait(phase == 3 ? 1.0f : 1.6f);
                yield return MoveTo(Vector2.Lerp(home, P != null ? P.Feet : home, 0.3f), 1.2f, 1.2f);
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 3) { Game.Notify("Ifri se change en lave pure !"); anim.Play("lava"); health.weak = Elem.Ice; }
        }

        static Vector2 Rotate(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a)); }
    }

    // ------------------------------------------------------------------ Aïcha Kandicha
    public class AichaBoss : BossBase
    {
        protected override IEnumerator Brain()
        {
            while (true)
            {
                if (phase == 1)
                {
                    anim.Play("dance", true);
                    yield return MoveTo(ArenaPoint(), 3f, 1.5f);
                    for (int k = 0; k < 3; k++) { Ring("lotus", 6, 3.2f, 1, k * 0.5f); AudioManager.I.Sfx("splash", 0.6f); yield return Wait(0.5f); }
                }
                else if (phase == 2)
                {
                    if (Random.value < 0.5f)
                    {
                        yield return PlayAnim("wave");
                        AudioManager.I.Sfx("splash");
                        for (int k = -2; k <= 2; k++) Shoot("wave", new Vector2(ToPlayer.x + k * 0.25f, ToPlayer.y).normalized, 4.5f, 2, Elem.Water);
                    }
                    else
                    {
                        yield return PlayAnim("lotus");
                        for (int k = 0; k < 4; k++) { Hazard.Make("lotus", ArenaPoint(), 0.7f, 6f, 1, Elem.Water, Status.Poison, false); }
                        Ring("lotus", 10, 3f, 1, Time.time);
                    }
                }
                else
                {
                    yield return PlayAnim("roar");
                    AudioManager.I.Sfx("roar");
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 3.5f) P.health.AddStatus(Status.Slow, 2f);
                    anim.Play("final", true);
                    for (int k = 0; k < 3 && P != null; k++)
                    {
                        Vector2 target = P.Feet;
                        yield return MoveTo(target, 7f, 0.6f);
                        Ring("wave", 8, 4f, 2, k, Elem.Water);
                        yield return Wait(0.35f);
                    }
                }
                anim.Play("idle");
                yield return Wait(phase == 3 ? 0.9f : 1.4f);
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 3) Game.Notify("Sous la robe rouge... des pieds de chamelle ! La vérité éclate.");
            else if (p == 2) Game.Notify("Aïcha Kandicha laisse éclater sa colère !");
        }
    }

    // ------------------------------------------------------------------ Anzar
    public class AnzarBoss : BossBase
    {
        protected override void Init(string bid) { base.Init(bid); contactR = 0.7f; }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                int r = Random.Range(0, phase + 1);
                if (r == 0)
                {
                    anim.Play("rain", true); AudioManager.I.Sfx("water_flow", 0.8f);
                    for (int k = 0; k < 4; k++) Hazard.Make("rain", ArenaPoint(), 1.2f, 6f, 0, Elem.Water, Status.Slow, true);
                    yield return Wait(1.2f);
                }
                else if (r == 1)
                {
                    anim.Play("lightning", true);
                    int n = 2 + phase;
                    for (int k = 0; k < n && P != null; k++)
                    {
                        StartCoroutine(Strike(P.Feet + Vector2.up * 0.3f, 0.75f, 1.3f, 2, "lightning"));
                        AudioManager.I.Sfx("lightning", 0.7f);
                        yield return Wait(0.5f);
                    }
                }
                else if (r == 2)
                {
                    anim.Play("storm", true); AudioManager.I.Sfx("wind_mountain");
                    for (int k = 0; k < 3; k++) { Shoot("tornado", ToPlayer, 2.8f, 2, Elem.Ice, Status.Freeze); yield return Wait(0.6f); }
                }
                else
                {
                    yield return PlayAnim("sky");
                    Game.Notify("Le ciel se déchire !");
                    for (int k = 0; k < 8; k++) { StartCoroutine(Strike(ArenaPoint(), 0.9f, 1.4f, 2, "lightning")); yield return Wait(0.12f); }
                }
                anim.Play("idle");
                yield return MoveTo(ArenaPoint(), 2.5f, 1.2f);
                yield return Wait(phase == 3 ? 0.6f : 1.1f);
            }
        }
    }

    // ------------------------------------------------------------------ Gurzil
    public class GurzilBoss : BossBase
    {
        protected override IEnumerator Brain()
        {
            while (true)
            {
                int r = Random.Range(0, 3);
                if (r == 0 && P != null)
                {
                    anim.Play("charge", true); AudioManager.I.Sfx("roar", 0.8f);
                    yield return Wait(0.5f);
                    int times = phase == 3 ? 2 : 1;
                    for (int t = 0; t < times && P != null; t++)
                    {
                        Vector2 dir = (P.Feet - (Vector2)transform.position).normalized;
                        Vector2 target = (Vector2)transform.position + dir * 9f;
                        target.x = Mathf.Clamp(target.x, 1.5f, WorldManager.I.W - 1.5f);
                        target.y = Mathf.Clamp(target.y, 1.5f, WorldManager.I.H - 2.5f);
                        yield return MoveTo(target, 9f + phase, 1.4f);
                        CameraController.I.Shake(0.3f, 0.1f);
                        AudioManager.I.Sfx("door_stone", 1f, 0.5f);
                    }
                }
                else if (r == 1)
                {
                    yield return PlayAnim("smash");
                    CameraController.I.Shake(0.5f, 0.14f); AudioManager.I.Sfx("takouba_hit", 1f, 0.5f);
                    Ring("sand", 12, 4.5f, 2, Time.time, Elem.Sand);
                    if (phase >= 2) { yield return Wait(0.25f); Ring("sand", 12, 3.5f, 2, Time.time + 0.26f, Elem.Sand); }
                }
                else
                {
                    yield return PlayAnim("pillars");
                    for (int k = 0; k < 3 + phase && P != null; k++)
                    {
                        StartCoroutine(Strike(k == 0 ? P.Feet + Vector2.up * 0.2f : ArenaPoint(), 0.8f, 1.2f, 2, "pillar", Elem.Sand));
                        yield return Wait(0.2f);
                    }
                }
                anim.Play(phase == 3 ? "rage" : "idle");
                yield return Wait(phase == 3 ? 0.8f : 1.3f);
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 3) { Game.Notify("La rage de Gurzil fait trembler le désert !"); anim.Play("rage"); }
        }
    }

    // ------------------------------------------------------------------ Antée
    public class AnteeBoss : BossBase
    {
        float regenT, liftT;
        public bool Lifted { get { return liftT > 0; } }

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
                    Game.Notify("Antée est soulevé de terre ! Il ne peut plus se régénérer !");
                    StopAllCoroutines();
                    StartCoroutine(LiftedCo());
                }
            }
            invulnerable = phase == 3 && liftT <= 0;
            // régénération au contact du sol (fils de Gaïa)
            if (liftT <= 0)
            {
                regenT += dt;
                if (regenT > 0.9f && health.hp < health.max)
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
            while (e < 4.5f) { if (Game.Playing) { e += Time.deltaTime; liftT = 4.5f - e; } yield return null; }
            liftT = 0;
            anim.Play("idle", true);
            StartCoroutine(Brain());
        }

        public override void Hit(DamageInfo d)
        {
            if (Lifted) d.amount *= 2;
            base.Hit(d);
        }

        protected override IEnumerator Brain()
        {
            while (true)
            {
                if (P == null) { yield return null; continue; }
                // poursuit Tiziri (on peut l'attirer vers les bouches de vent)
                anim.Play("idle");
                float t = 0;
                while (t < 1.6f && P != null && Vector2.Distance(transform.position, P.Feet) > 1.6f)
                {
                    if (Game.Playing) { t += Time.deltaTime; rb.MovePosition(Vector2.MoveTowards(transform.position, P.Feet, (1.4f + phase * 0.3f) * Time.deltaTime)); }
                    yield return null;
                }
                int r = Random.Range(0, phase >= 2 ? 3 : 1);
                if (r == 0 || r == 2)
                {
                    yield return PlayAnim("attack");
                    CameraController.I.Shake(0.3f, 0.1f);
                    CombatSystem.I.SpawnFx("shock", (Vector2)transform.position + Vector2.up * 0.3f, 0.5f, 3f);
                    if (P != null && Vector2.Distance(P.Feet, transform.position) < 2.6f && !P.IsDashing)
                        CombatSystem.I.ApplyDamage(P.health, new DamageInfo { amount = 2, source = transform.position, knockback = 10 });
                }
                if (r == 1)
                {
                    yield return PlayAnim("roots");
                    for (int k = 0; k < 4 && P != null; k++) { StartCoroutine(Strike(P.Feet + Random.insideUnitCircle, 0.8f, 1.2f, 2, "root", Elem.None, Status.Slow)); yield return Wait(0.3f); }
                }
                yield return Wait(0.8f);
            }
        }

        protected override void OnPhase(int p)
        {
            base.OnPhase(p);
            if (p == 2) Game.Notify("Les racines d'Antée jaillissent du sol !");
            if (p == 3) { anim.Play("rise", true); Game.Notify("Antée devient invulnérable tant qu'il touche le sol... La gasba et le vent !"); }
        }
    }
}
