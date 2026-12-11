// =============================================================================
//  Enemy.cs — IA des ennemis (Jnoun, Ghoulah, faune du désert, gardiens).
//  Comportements (champ "ai" de enemies.json) :
//   chase   : erre puis poursuit et frappe au contact
//   ranged  : garde ses distances et tire des projectiles
//   charge  : se prépare puis charge en ligne droite
//   blink   : disparaît et réapparaît près de la gardienne
//   ambush  : immobile/caché, frappe vite quand on s'approche (vipère)
//   skitter : se déplace latéralement par à-coups (scorpion)
//   hitrun  : mord puis fuit (hyène)
//   spin    : attaque tournoyante (gardien possédé)
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    public class Enemy : MonoBehaviour
    {
        public EnemyDef def;
        public Health health;
        public bool alive = true;
        public SpriteAnimator anim;
        Rigidbody2D rb;
        Vector2 home, wanderTarget, moveDir, chargeDir;
        float stateT, atkCd, wanderT, knockT;
        Vector2 knock;
        enum S { Idle, Chase, Windup, Attack, Charge, Recover, Flee, Hidden, Dead }
        S st = S.Idle;
        bool aggro;
        static int aggroCount;
        public static bool AnyAggro { get { return aggroCount > 0; } }

        public static Enemy Spawn(EnemyDef def, Vector2 pos, Transform parent)
        {
            var go = new GameObject("Enemy_" + def.id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 1;
            var e = go.AddComponent<Enemy>();
            e.Init(def);
            WorldManager.I.RegisterEnemy(e);
            return e;
        }

        void Init(EnemyDef d)
        {
            def = d;
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = def.size >= 64 ? 0.36f : 0.3f;
            col.offset = new Vector2(0, 0.3f);
            health = gameObject.AddComponent<Health>();
            health.hp = health.max = def.hp;
            health.weak = ElemUtil.Parse(def.weak);
            health.immune = ElemUtil.Parse(def.immune);
            health.onDamaged = OnDamaged;
            health.onDeath = Die;
            anim = SpriteAnimator.Create("sprite", transform, def.sheet, def.ai == "skitter" ? "move" : "idle");
            anim.transform.localScale = Vector3.one * def.scale;
            anim.onFrame = OnFrame;
            home = transform.position;
            wanderTarget = home;
            atkCd = Random.Range(0.5f, 1.5f);
            if (def.ai == "ambush") st = S.Hidden;
        }

        Vector2 Center { get { return (Vector2)transform.position + Vector2.up * 0.5f; } }

        void SetAggro(bool a)
        {
            if (a == aggro) return;
            aggro = a;
            aggroCount += a ? 1 : -1;
            if (aggroCount < 0) aggroCount = 0;
        }

        void OnDestroy() { if (aggro) { aggroCount = Mathf.Max(0, aggroCount - 1); } }

        void Update()
        {
            if (!alive || !Game.Playing || PlayerController.I == null) { if (rb != null && alive) rb.linearVelocity = Vector2.zero; return; }
            var p = PlayerController.I;
            float dist = Vector2.Distance(Center, p.Center);
            float dt = Time.deltaTime;
            stateT -= dt; atkCd -= dt; knockT -= dt;
            float spd = def.speed * health.SpeedMul;
            Vector2 toP = (p.Center - Center).normalized;
            moveDir = Vector2.zero;
            if (p.dead) { SetAggro(false); st = S.Idle; }
            else if (dist < def.aggro) SetAggro(true);
            else if (dist > def.aggro * 1.8f) SetAggro(false);

            switch (st)
            {
                case S.Hidden:
                    anim.Play("idle");
                    if (dist < 2.2f) { st = S.Windup; stateT = 0.15f; }
                    break;
                case S.Idle:
                case S.Chase:
                    if (!aggro) Wander(dt, spd);
                    else Approach(dist, toP, spd);
                    break;
                case S.Windup:
                    if (def.ai == "charge") { anim.sr.color = (Mathf.FloorToInt(stateT * 16) % 2 == 0) ? Color.white : new Color(1, 0.7f, 0.7f); }
                    if (stateT <= 0)
                    {
                        if (def.ai == "charge") { st = S.Charge; stateT = 0.7f; chargeDir = toP; anim.Play(def.special == "cavalier" ? "move" : "attack", true); AudioManager.I.Sfx("dodge", 0.6f, 0.7f); }
                        else { st = S.Attack; stateT = 0.5f; anim.Play("attack", true); }
                    }
                    break;
                case S.Attack:
                    if (def.ai == "spin") moveDir = toP * spd * 0.6f;
                    if (stateT <= 0) { st = def.ai == "hitrun" ? S.Flee : S.Recover; stateT = def.ai == "hitrun" ? 1.2f : 0.4f; anim.Play(def.ai == "skitter" ? "move" : "idle"); }
                    break;
                case S.Charge:
                    moveDir = chargeDir * spd * 3.2f;
                    ContactDamage(0.75f);
                    if (stateT <= 0 || HitWall(chargeDir)) { st = S.Recover; stateT = 0.8f; anim.Play("idle"); anim.sr.color = Color.white; CameraController.I.Shake(0.1f, 0.04f); }
                    break;
                case S.Recover:
                    if (stateT <= 0) st = S.Chase;
                    break;
                case S.Flee:
                    moveDir = -toP * spd * 1.2f;
                    anim.Play(anim.sheet.HasAnim("move") ? "move" : "idle");
                    if (stateT <= 0) st = S.Chase;
                    break;
            }
            if (st != S.Charge && st != S.Hidden) ContactDamage(0.55f);
            if (anim.sr != null && moveDir.x != 0 && def.ai != "skitter") anim.sr.flipX = moveDir.x < 0 ^ def.size == 48;
        }

        void Wander(float dt, float spd)
        {
            wanderT -= dt;
            if (wanderT <= 0) { wanderT = Random.Range(1.2f, 3f); wanderTarget = home + Random.insideUnitCircle * 2f; }
            Vector2 d = wanderTarget - (Vector2)transform.position;
            if (d.magnitude > 0.2f) moveDir = d.normalized * spd * 0.4f;
            if (def.ai == "skitter") moveDir.y = 0;
            anim.Play(anim.sheet.HasAnim("move") && moveDir != Vector2.zero ? "move" : (def.ai == "skitter" ? "move" : "idle"));
        }

        void Approach(float dist, Vector2 toP, float spd)
        {
            switch (def.ai)
            {
                case "ranged":
                    if (dist < def.range * 0.6f) moveDir = -toP * spd;
                    else if (dist > def.range) moveDir = toP * spd;
                    else moveDir = new Vector2(-toP.y, toP.x) * spd * 0.4f;
                    if (atkCd <= 0 && dist < def.range * 1.3f) { st = S.Attack; stateT = 0.45f; atkCd = def.cooldown; anim.Play("attack", true); }
                    break;
                case "charge":
                    if (dist > 4f) moveDir = toP * spd;
                    if (atkCd <= 0 && dist < 6f) { st = S.Windup; stateT = 0.6f; atkCd = def.cooldown; }
                    break;
                case "blink":
                    if (atkCd <= 0)
                    {
                        CombatSystem.I.SpawnFx("smoke", transform.position + Vector3.up * 0.5f, 0.4f);
                        Vector2 np = PlayerController.I.Feet + Random.insideUnitCircle.normalized * 1.6f;
                        if (!WorldManager.IsSolidTile(WorldManager.I.TileAt(np)) && !WorldManager.IsGap(WorldManager.I.TileAt(np))) { transform.position = np; rb.position = np; }
                        st = S.Windup; stateT = 0.45f; atkCd = def.cooldown;
                    }
                    else moveDir = new Vector2(-toP.y, toP.x) * spd * 0.5f;
                    break;
                case "skitter":
                    moveDir = new Vector2(Mathf.Sign(toP.x), Mathf.Sin(Time.time * 3) * 0.5f) * spd * (Mathf.Abs(toP.x) > 0.2f ? 1 : 0.2f);
                    if (dist < 1.3f && atkCd <= 0) { st = S.Windup; stateT = 0.25f; atkCd = def.cooldown; }
                    break;
                default:   // chase, hitrun, ambush, spin
                    if (dist > def.range * 0.8f) moveDir = toP * spd;
                    if (dist < def.range + 0.3f && atkCd <= 0) { st = S.Windup; stateT = def.ai == "ambush" ? 0.1f : 0.3f; atkCd = def.cooldown; }
                    break;
            }
            if (st == S.Chase || st == S.Idle) { st = S.Chase; anim.Play(anim.sheet.HasAnim("move") && moveDir != Vector2.zero ? "move" : (def.ai == "skitter" ? "move" : "idle")); }
        }

        void OnFrame(string a, int f)
        {
            if (a != "attack" || f != 2 || !alive) return;
            var p = PlayerController.I;
            if (p == null) return;
            Vector2 toP = (p.Center - Center).normalized;
            if (def.ai == "ranged" || !string.IsNullOrEmpty(def.proj) && def.ai != "chase")
            {
                if (!string.IsNullOrEmpty(def.proj))
                {
                    CombatSystem.I.SpawnProjectile(def.proj, Center + toP * 0.5f, toP, def.projSpeed, Dmg(), false, 3f);
                    AudioManager.I.Sfx(def.elem == "fire" ? "fire" : def.elem == "sand" ? "sand" : def.elem == "water" ? "splash" : "slash", 0.5f);
                    return;
                }
            }
            float reach = def.ai == "spin" ? 1.5f : def.range + 0.4f;
            if (Vector2.Distance(p.Center, Center) < reach)
                CombatSystem.I.ApplyDamage(p.health, Dmg());
        }

        DamageInfo Dmg()
        {
            return new DamageInfo { amount = def.dmg, elem = ElemUtil.Parse(def.elem), status = ElemUtil.ParseStatus(def.status), statusChance = def.statusChance, knockback = 6, source = Center };
        }

        void ContactDamage(float r)
        {
            var p = PlayerController.I;
            if (p == null || p.dead) return;
            if (Vector2.Distance(p.Center, Center) < r + (def.size >= 64 ? 0.2f : 0f))
                CombatSystem.I.ApplyDamage(p.health, Dmg());
        }

        bool HitWall(Vector2 dir)
        {
            Vector2 ahead = (Vector2)transform.position + dir * 0.5f + Vector2.up * 0.3f;
            char c = WorldManager.I.TileAt(ahead);
            return WorldManager.IsSolidTile(c) || WorldManager.IsGap(c);
        }

        void FixedUpdate()
        {
            if (!alive || rb == null) return;
            if (!Game.Playing) { rb.linearVelocity = Vector2.zero; return; }
            Vector2 v = moveDir;
            // évite les vides et l'eau (sauf volants)
            if (!def.flying && v != Vector2.zero)
            {
                char c = WorldManager.I.TileAt((Vector2)transform.position + v.normalized * 0.45f + Vector2.up * 0.2f);
                if (WorldManager.IsGap(c) || c == '!') v = Vector2.zero;
            }
            rb.linearVelocity = v + knock;
            knock = Vector2.MoveTowards(knock, Vector2.zero, 30 * Time.fixedDeltaTime);
        }

        public void Hit(DamageInfo d)
        {
            if (!alive) return;
            if (st == S.Hidden) st = S.Chase;
            CombatSystem.I.ApplyDamage(health, d);
        }

        void OnDamaged(int amount, Vector2 from, bool crit)
        {
            anim.Flash(0.15f);
            health.iframes = 0.18f;
            Vector2 dir = ((Vector2)transform.position - from).normalized;
            knock = dir * Mathf.Max(0, 6f * (1 - def.knockResist));
            AudioManager.I.Sfx("enemy_hurt", 0.7f);
            SetAggro(true);
            if (st == S.Attack || st == S.Windup) { } else if (def.ai != "charge") { st = S.Recover; stateT = 0.2f; }
        }

        void Die()
        {
            if (!alive) return;
            alive = false;
            SetAggro(false);
            st = S.Dead;
            rb.linearVelocity = Vector2.zero;
            GetComponent<Collider2D>().enabled = false;
            AudioManager.I.Sfx("enemy_die");
            Game.I.AddCounter("kills", 1);
            Game.I.AddCounter("kill_" + def.id, 1);
            CombatSystem.I.DropLoot(def, (Vector2)transform.position + Vector2.up * 0.3f);
            if (anim.sheet.HasAnim("death")) anim.Play("death", true);
            CombatSystem.I.SpawnFx("smoke", transform.position + Vector3.up * 0.5f, 0.6f, 1.5f);
            if (Random.value < 0.25f) Game.Notify(def.name + " est vaincu !");
            Destroy(gameObject, anim.sheet.HasAnim("death") ? 0.6f : 0.15f);
        }
    }
}
