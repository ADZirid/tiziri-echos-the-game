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
//   siren   : reste dans l'eau, plonge (intouchable), refait surface et chante
//             pour attirer la gardienne (Corniche d'Alger)
//   crab    : avance de côté ; la carapace bloque les coups portés de face,
//             sauf juste après son coup de pince
//   burrow  : enfoui sous le sable (seul le monticule bouge), surgit pour piquer
//  Particularités (champ "special") :
//   drowned   : à marée haute, le marin noyé se relève (deux fois au plus)
//   kel_essuf : n'apparaît que la nuit ; la lumière de la lampe le blesse doublement
//  Les huit ennemis courants du bestiaire (jinns, Ghoulah, Aqrab, Af'as, Baba Yuch,
//  Fares) ont leur propre cerveau : voir CreatureAI.cs.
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
        Vector2 home, wanderTarget, chargeDir;
        internal Vector2 moveDir;
        CreatureBrain brain;
        float stateT, atkCd, wanderT, knockT;
        Vector2 knock;
        enum S { Idle, Chase, Windup, Attack, Charge, Recover, Flee, Hidden, Dead }
        S st = S.Idle;
        bool aggro;
        static int aggroCount;
        // comportements des Échos
        float specialT;
        bool burrowed, down;
        int revives;
        Collider2D col2d;
        System.Collections.Generic.List<Behaviour> glows;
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
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;   // mouvement fluide entre deux pas de physique
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = def.size >= 96 ? 0.5f : def.size >= 72 ? 0.42f : def.size >= 64 ? 0.36f : 0.3f;
            col.offset = new Vector2(0, 0.3f);
            col2d = col;
            health = gameObject.AddComponent<Health>();
            // plus Tiziri avance de biome en biome, plus les créatures sont résistantes et frappent fort
            float tier = RegionTier(WorldManager.I != null && WorldManager.I.room != null ? WorldManager.I.room.region : "");
            health.hp = health.max = Mathf.Max(1, Mathf.RoundToInt(def.hp * (1f + 0.15f * Mathf.Max(0f, tier - 1f))));
            dmgBonus = tier >= 4.5f ? 1 : 0;   // Ahaggar et citadelle finale
            health.weak = ElemUtil.Parse(def.weak);
            health.immune = ElemUtil.Parse(def.immune);
            health.onDamaged = OnDamaged;
            health.onDeath = Die;
            anim = SpriteAnimator.Create("sprite", transform, def.sheet, def.ai == "skitter" || def.ai == "crab" ? "move" : def.ai == "burrow" ? "burrow" : "idle");
            anim.transform.localScale = Vector3.one * def.scale;
            anim.onFrame = OnFrame;
            home = transform.position;
            wanderTarget = home;
            atkCd = Random.Range(0.5f, 1.5f);
            if (def.ai == "ambush") st = S.Hidden;
            if (def.ai == "siren")
            {
                // la sirène ne quitte pas l'eau : corps cinématique, sans collision avec les vides
                rb.bodyType = RigidbodyType2D.Kinematic;
                col.isTrigger = true;
                st = S.Hidden; specialT = Random.Range(0.8f, 2.4f);
            }
            if (def.ai == "burrow") { burrowed = true; specialT = 0; }
            brain = CreatureBrain.For(this);
            if (brain != null)
            {
                anim.Play(brain.StartAnim, true);
                CreatureEvents.RaiseSpawned(this);
            }
        }

        /// <summary>Active ou coupe le corps (collision) : créature enfouie, plongée…</summary>
        internal void SetBodyEnabled(bool on) { if (col2d != null) col2d.enabled = on; }

        /// <summary>Kel Essuf caché par le jour : ni visible, ni vulnérable, ni compté pour « salle vidée ».</summary>
        public bool HiddenByDay { get { return def != null && def.special == "kel_essuf" && !EchoWorld.IsNight && EchoWorld.NightRoom && Settings.DayNight; } }
        public bool CountsAsAlive { get { return alive && !HiddenByDay; } }

        internal Vector2 Center { get { return (Vector2)transform.position + Vector2.up * 0.5f; } }

        internal void SetAggro(bool a)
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
            if (brain != null)
            {
                brain.Update(dt);
                float cr = brain.ContactRadius;
                if (cr > 0) ContactDamage(cr);
                return;
            }
            if (p.dead) { SetAggro(false); st = S.Idle; }
            else if (dist < def.aggro) SetAggro(true);
            else if (dist > def.aggro * 1.8f) SetAggro(false);

            if (down) { DownUpdate(dt); return; }
            if (def.special == "kel_essuf" && !KelEssufUpdate(dist, dt)) return;
            if (def.ai == "siren") { SirenUpdate(p, dist, dt); return; }
            if (def.ai == "burrow" && burrowed) { BurrowUpdate(dist, toP, spd, dt); return; }
            if (def.ai == "burrow" && st == S.Chase) { specialT -= dt; if (specialT <= 0) Burrow(); }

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
                    if (stateT <= 0) { st = def.ai == "hitrun" ? S.Flee : S.Recover; stateT = def.ai == "hitrun" ? 1.2f : def.ai == "crab" ? 0.9f : 0.4f; anim.Play(def.ai == "skitter" || def.ai == "crab" ? "move" : "idle"); }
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
            if (anim.sr != null && moveDir.x != 0 && def.ai != "skitter" && def.ai != "crab") anim.sr.flipX = moveDir.x < 0 ^ def.size == 48;
        }

        void Wander(float dt, float spd)
        {
            wanderT -= dt;
            if (wanderT <= 0) { wanderT = Random.Range(1.2f, 3f); wanderTarget = home + Random.insideUnitCircle * 2f; }
            Vector2 d = wanderTarget - (Vector2)transform.position;
            if (d.magnitude > 0.2f) moveDir = d.normalized * spd * 0.4f;
            if (def.ai == "skitter" || def.ai == "crab") moveDir.y = 0;
            anim.Play(anim.sheet.HasAnim("move") && moveDir != Vector2.zero ? "move" : (def.ai == "skitter" || def.ai == "crab" ? "move" : "idle"));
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
                case "crab":
                    // de côté, par petites courses ; se recale lentement en hauteur
                    moveDir = new Vector2(Mathf.Abs(toP.x) > 0.25f ? Mathf.Sign(toP.x) : 0f, toP.y * 0.45f) * spd * (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 4f)));
                    if (dist < 1.3f && atkCd <= 0) { st = S.Windup; stateT = 0.35f; atkCd = def.cooldown; }
                    break;
                default:   // chase, hitrun, ambush, spin
                    if (dist > def.range * 0.8f) moveDir = toP * spd;
                    if (dist < def.range + 0.3f && atkCd <= 0) { st = S.Windup; stateT = def.ai == "ambush" ? 0.1f : 0.3f; atkCd = def.cooldown; }
                    break;
            }
            if (st == S.Chase || st == S.Idle) { st = S.Chase; anim.Play(anim.sheet.HasAnim("move") && moveDir != Vector2.zero ? "move" : (def.ai == "skitter" || def.ai == "crab" ? "move" : "idle")); }
        }

        void OnFrame(string a, int f)
        {
            if (brain != null) { if (alive) brain.OnFrame(a, f); return; }
            if (a != "attack" || f != 2 || !alive || def.ai == "siren") return;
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

        internal int dmgBonus;

        /// <summary>Rang de difficulté d'une région, dans l'ordre du voyage (le ksar = 0, la citadelle finale = 5).</summary>
        public static float RegionTier(string region)
        {
            switch (region)
            {
                case "agadir": return 1f;
                case "targa": return 2f;
                case "dzayer": return 2.5f;
                case "adrar": return 3f;
                case "tiniri": return 4f;
                case "ahaggar": return 4.5f;
                case "ighrem": return 5f;
                default: return 0f;
            }
        }

        DamageInfo Dmg()
        {
            return new DamageInfo { amount = def.dmg + dmgBonus, elem = ElemUtil.Parse(def.elem), status = ElemUtil.ParseStatus(def.status), statusChance = def.statusChance, knockback = 6, source = Center };
        }

        void ContactDamage(float r)
        {
            var p = PlayerController.I;
            if (p == null || p.dead || def.ai == "siren" || burrowed || down || HiddenByDay) return;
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
            if (brain != null && v != Vector2.zero)
            {
                // chaque créature décide des cases où elle peut aller (le jinn d'eau ne quitte pas l'eau)
                char bc = WorldManager.I.TileAt((Vector2)transform.position + v.normalized * 0.45f + Vector2.up * 0.2f);
                if (!brain.CanEnter(bc)) v = Vector2.zero;
            }
            // évite les vides et l'eau (sauf volants)
            else if (!def.flying && v != Vector2.zero)
            {
                char c = WorldManager.I.TileAt((Vector2)transform.position + v.normalized * 0.45f + Vector2.up * 0.2f);
                if (WorldManager.IsGap(c) || c == '!') v = Vector2.zero;
            }
            rb.linearVelocity = v + knock;
            knock = Vector2.MoveTowards(knock, Vector2.zero, 30 * Time.fixedDeltaTime);
        }

        public void Hit(DamageInfo d)
        {
            if (!alive || down || HiddenByDay) return;
            if (brain != null && !brain.FilterHit(ref d)) return;
            if (def.ai == "siren" && st == S.Hidden)
            {
                CombatSystem.I.Popup(Center + Vector2.up * 0.8f, "Elle plonge !", Pal.Ecume);
                return;
            }
            if (def.ai == "burrow" && burrowed)
            {
                CombatSystem.I.Popup(Center + Vector2.up * 0.6f, "Sous le sable", Pal.Sable);
                return;
            }
            if (def.ai == "crab" && st != S.Recover)
            {
                // carapace : bloque ce qui vient de face (au-dessus ou au-dessous), laisse passer les côtés
                Vector2 v = d.source - Center;
                if (Mathf.Abs(v.y) >= Mathf.Abs(v.x) * 0.8f)
                {
                    CombatSystem.I.Popup(Center + Vector2.up * 0.8f, "Bloqué !", Pal.Blanc);
                    AudioManager.I.Sfx("takouba_hit", 0.5f, 1.4f);
                    knock = -v.normalized * 2f;
                    return;
                }
            }
            if (def.special == "kel_essuf" && EchoWorld.IsLit(Center)) d.amount *= 2;   // la lumière le blesse
            if (st == S.Hidden) st = S.Chase;
            CombatSystem.I.ApplyDamage(health, d);
        }

        // ------------------------------------------------------------------ comportements des Échos

        void SirenUpdate(PlayerController p, float dist, float dt)
        {
            moveDir = Vector2.zero;
            specialT -= dt;
            switch (st)
            {
                case S.Hidden:     // sous l'eau
                    anim.Play("idle");
                    anim.SetTint(new Color(0.7f, 0.9f, 1f, 0.3f));
                    if (specialT <= 0 && aggro)
                    {
                        st = S.Idle; specialT = 1.3f;
                        anim.SetTint(Color.white);
                        CombatSystem.I.SpawnFx("foam", Center, 0.5f, 1.2f);
                        AudioManager.I.Sfx("splash", 0.4f, 1.2f);
                    }
                    break;
                case S.Attack:     // chant : attire la gardienne vers l'eau
                    anim.Play("attack");
                    if (!p.dead) p.Pull(Center, 1.5f);
                    if (dist < 1.4f && atkCd < def.cooldown - 0.6f)
                    {
                        CombatSystem.I.ApplyDamage(p.health, Dmg());
                    }
                    if (specialT <= 0) { st = S.Recover; specialT = 1.0f; anim.Play("idle", true); }
                    break;
                case S.Recover:    // reste à découvert un instant, puis plonge
                    if (specialT <= 0) Dive();
                    break;
                default:           // à la surface
                    anim.Play("idle");
                    if (aggro && atkCd <= 0)
                    {
                        st = S.Attack; specialT = 1.9f; atkCd = def.cooldown;
                        anim.Play("attack", true);
                        AudioManager.I.Sfx("note_" + Random.Range(0, 4), 0.5f, 0.8f);
                    }
                    else if (specialT <= 0) Dive();
                    break;
            }
        }

        void Dive()
        {
            st = S.Hidden; specialT = Random.Range(1.6f, 2.8f);
            CombatSystem.I.SpawnFx("foam", Center, 0.5f, 1.2f);
            AudioManager.I.Sfx("splash", 0.35f, 0.9f);
        }

        void BurrowUpdate(float dist, Vector2 toP, float spd, float dt)
        {
            // le monticule avance vers la gardienne : c'est le sable qui bouge qui le trahit
            if (aggro) moveDir = toP * spd * 0.75f;
            else Wander(dt, spd);
            anim.Play("burrow");
            if (aggro && dist < 1.5f && atkCd <= 0)
            {
                burrowed = false;
                st = S.Windup; stateT = 0.35f; atkCd = def.cooldown;
                specialT = 3f;
                anim.Play("attack", true);
                CombatSystem.I.SpawnFx("dust", transform.position + Vector3.up * 0.3f, 0.5f, 1.4f);
                AudioManager.I.Sfx("sand", 0.6f, 1.2f);
            }
        }

        void Burrow()
        {
            burrowed = true;
            st = S.Idle;
            CombatSystem.I.SpawnFx("dust", transform.position + Vector3.up * 0.3f, 0.5f, 1.4f);
            AudioManager.I.Sfx("sand", 0.4f, 0.9f);
        }

        /// <summary>Kel Essuf : invisible le jour ; la nuit, translucide. Retourne faux s'il ne doit pas agir.</summary>
        bool KelEssufUpdate(float dist, float dt)
        {
            bool vis = !HiddenByDay;
            if (col2d != null) col2d.enabled = vis;
            // la petite lueur rouge posée sous chaque ennemi (lumières 2D) disparaît avec lui
            if (glows == null)
            {
                glows = new System.Collections.Generic.List<Behaviour>();
                foreach (var b in GetComponentsInChildren<Behaviour>(true)) if (b.GetType().Name == "Light2D") glows.Add(b);
            }
            foreach (var g in glows) if (g != null) g.enabled = vis;
            float a = vis ? 0.8f + 0.1f * Mathf.Sin(Time.time * 3f) : 0f;
            bool lit = vis && EchoWorld.IsLit(Center);
            anim.SetTint(lit ? new Color(1f, 1f, 1f, a) : new Color(0.75f, 0.82f, 1f, a * 0.85f));
            if (!vis) { moveDir = Vector2.zero; SetAggro(false); st = S.Idle; return false; }
            if (lit && st == S.Charge) { moveDir *= 0.5f; }
            return true;
        }

        void DownUpdate(float dt)
        {
            moveDir = Vector2.zero;
            specialT -= dt;
            anim.SetTint(new Color(0.7f, 0.95f, 0.95f, 0.35f + 0.15f * Mathf.Sin(Time.time * 6f)));
            if (specialT > 0) return;
            if (EchoWorld.Tide < 0.5f)
            {
                // la mer s'est retirée pendant qu'il gisait : il ne se relève pas
                down = false; health.hp = 0; alive = true; Die(); return;
            }
            down = false;
            if (col2d != null) col2d.enabled = true;
            anim.SetTint(Color.white);
            anim.Play("idle", true);
            st = S.Chase;
            CombatSystem.I.SpawnFx("foam", Center, 0.5f, 1.3f);
            if (!Game.I.Has("tip_noye")) { Game.I.Set("tip_noye"); Game.Notify("Le marin noyé se relève avec la marée ! Attends qu'elle baisse."); }
        }

        void OnDamaged(int amount, Vector2 from, bool crit)
        {
            anim.Flash(0.15f);
            health.iframes = 0.18f;
            Vector2 dir = ((Vector2)transform.position - from).normalized;
            knock = dir * Mathf.Max(0, 6f * (1 - def.knockResist));
            AudioManager.I.Sfx("enemy_hurt", 0.7f);
            if (brain != null) { brain.OnDamaged(); return; }
            SetAggro(true);
            if (st == S.Attack || st == S.Windup) { } else if (def.ai != "charge") { st = S.Recover; stateT = 0.2f; }
        }

        void Die()
        {
            if (!alive) return;
            if (def.special == "drowned" && !down && revives < 2 && EchoWorld.TideRoom && EchoWorld.Tide > 0.6f)
            {
                revives++;
                down = true; specialT = 3.2f;
                health.hp = Mathf.Max(1, health.max / 2);
                health.ClearStatus();
                rb.linearVelocity = Vector2.zero; knock = Vector2.zero;
                if (col2d != null) col2d.enabled = false;
                anim.Play(anim.sheet.HasAnim("death") ? "death" : "idle", true);
                AudioManager.I.Sfx("splash", 0.6f, 0.8f);
                return;
            }
            alive = false;
            SetAggro(false);
            st = S.Dead;
            rb.linearVelocity = Vector2.zero;
            GetComponent<Collider2D>().enabled = false;
            AudioManager.I.Sfx("enemy_die");
            if (brain != null) { brain.OnDeath(); CreatureEvents.RaiseDied(this); }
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
