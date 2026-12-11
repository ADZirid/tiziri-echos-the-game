// =============================================================================
//  PlayerController.cs — Tiziri, la gardienne (singleton).
//  · Déplacement 8 directions fluide (nouvel Input System via GameInput)
//  · Animations synchronisées : idle, marche 4 directions, attaque, blessure, mort
//  · Attaque au corps à corps (flissa…) avec hitbox temporaire ; djaffa à distance
//  · Interaction (E), sprint avec barre d'endurance, roulade avec invincibilité
//  · Dégâts avec recul, mort et réapparition
//  · Sorts (feu, glace, sable, guérison), objets rapides, tapis magique, corde
//  Rigidbody2D pour les collisions ; événements UnityEvent pour l'interface.
// =============================================================================
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Tiziri
{
    [Serializable] public class IntIntEvent : UnityEvent<int, int> { }
    [Serializable] public class FloatEvent : UnityEvent<float> { }

    public class PlayerController : MonoBehaviour
    {
        public static PlayerController I;

        [Header("Déplacement")]
        [Tooltip("Vitesse de marche en tuiles/seconde")] public float walkSpeed = 3.4f;
        public float sprintSpeed = 5.2f;
        public float accel = 30f;

        [Header("Endurance")]
        public float maxStamina = 100f;
        public float stamina = 100f;
        public float sprintCost = 28f;
        public float dashCost = 30f;
        public float staminaRegen = 34f;

        [Header("Roulade")]
        public float dashSpeed = 9f;
        public float dashTime = 0.22f;
        public float dashIFrames = 0.32f;

        [Header("Combat")]
        public float hurtIFrames = 1.0f;
        public float knockbackForce = 7f;

        [Header("Événements pour l'interface")]
        public IntIntEvent OnHealthChanged = new IntIntEvent();
        public FloatEvent OnStaminaChanged = new FloatEvent();
        public UnityEvent OnDeath = new UnityEvent();
        public UnityEvent OnAttack = new UnityEvent();

        public Health health;
        public Rigidbody2D rb;
        public SpriteAnimator anim;
        public Vector2 facing = Vector2.down;
        public bool flying;
        public bool dead;
        public float lampRadius;

        enum PState { Normal, Attack, Dash, Hurt, Dead, Rope, Cast }
        PState st = PState.Normal;
        float stTimer, staminaDelay, atkCooldown, castCooldown, dashCooldown, flyTimer;
        bool attackHit;
        Vector2 knock, dashDir;
        Vector2 lastSafe;
        float coldT, sandT, hazardT, buffT;
        string outfitShown = "";
        SpriteAnimator carpet;
        SpriteRenderer shadow;
        Interactable focus;
        public Interactable Focus { get { return focus; } }
        public Vector2 Feet { get { return transform.position; } }
        public Vector2 Center { get { return (Vector2)transform.position + new Vector2(0, 0.6f); } }

        void Awake()
        {
            I = this;
            DontDestroyOnLoad(gameObject);
            gameObject.layer = 2;
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.26f;
            col.offset = new Vector2(0, 0.22f);
            health = gameObject.AddComponent<Health>();
            health.isPlayer = true;
            health.onDamaged = OnDamaged;
            health.onDeath = Die;
            anim = SpriteAnimator.Create("sprite", transform, "hero_base", "idle_down");
            anim.onFrame = OnAnimFrame;
            CharacterAnimator.Attach(anim, this);   // Animator Unity si généré (Tiziri > HD-2D > 4)
            var sh = new GameObject("shadow");
            sh.transform.SetParent(transform, false);
            shadow = sh.AddComponent<SpriteRenderer>();
            shadow.sprite = ObjectFactory.Obj.Index(31);
            shadow.sortingOrder = -600;
            sh.transform.localPosition = new Vector3(0, 0.38f, 0);
            carpet = SpriteAnimator.Create("carpet", transform, "fx", "carpet", -1);
            carpet.transform.localPosition = new Vector3(0, 0.25f, 0);
            carpet.gameObject.SetActive(false);
        }

        public void ResetForPlay()
        {
            Balance.ResetCarry();
            dead = false;
            st = PState.Normal;
            health.max = Inventory.I.MaxHP;
            health.hp = health.max;
            health.ClearStatus();
            stamina = maxStamina;
            flying = false;
            carpet.gameObject.SetActive(false);
            Physics2D.IgnoreLayerCollision(2, 4, false);
            anim.Play("idle_down", true);
            anim.SetTint(Color.white);
            RefreshOutfit();
            OnHealthChanged.Invoke(health.hp, health.max);
        }

        public void RefreshOutfit()
        {
            string o = Inventory.I.outfit;
            if (o == outfitShown) return;
            outfitShown = o;
            string a = anim.anim;
            anim.SetSheet("hero_" + o);
            anim.Play(a, true);
        }

        public void Teleport(Vector2 p)
        {
            transform.position = p;
            rb.position = p;
            rb.linearVelocity = Vector2.zero;
            lastSafe = p;
        }

        public void OnRoomChanged()
        {
            lastSafe = transform.position;
            knock = Vector2.zero;
        }

        public void FullHeal()
        {
            health.max = Inventory.I.MaxHP;
            health.hp = health.max;
            health.ClearStatus();
            Inventory.I.mana = Inventory.I.MaxMana;
            OnHealthChanged.Invoke(health.hp, health.max);
        }

        public void Heal(int n)
        {
            health.hp = Mathf.Min(health.max, health.hp + n);
            OnHealthChanged.Invoke(health.hp, health.max);
        }

        // ------------------------------------------------------------------ boucle

        void Update()
        {
            if (Game.I == null) return;
            health.max = Inventory.I.MaxHP;
            RefreshOutfit();
            if (!Game.Playing)
            {
                if (st != PState.Dead && Game.I.State != GameState.Cutscene) rb.linearVelocity = Vector2.zero;
                if (Game.I.State == GameState.Cutscene && st == PState.Normal) { rb.linearVelocity = Vector2.zero; PlayIdle(); }
                return;
            }
            float dt = Time.deltaTime;
            atkCooldown -= dt; castCooldown -= dt; dashCooldown -= dt; stTimer -= dt; staminaDelay -= dt;
            if (buffT > 0) buffT -= dt;
            UpdateFocus();
            Environment(dt);
            switch (st)
            {
                case PState.Normal: Normal(dt); break;
                case PState.Attack: if (stTimer <= 0) st = PState.Normal; break;
                case PState.Cast: if (stTimer <= 0) st = PState.Normal; break;
                case PState.Dash: if (stTimer <= 0) { st = PState.Normal; } break;
                case PState.Hurt: if (stTimer <= 0) st = PState.Normal; break;
                case PState.Dead: break;
                case PState.Rope: break;
            }
            if (staminaDelay <= 0 && st != PState.Dash) stamina = Mathf.Min(maxStamina, stamina + staminaRegen * dt);
            OnStaminaChanged.Invoke(stamina / maxStamina);
            if (flying)
            {
                flyTimer -= dt;
                if (flyTimer <= 0) EndCarpet();
            }
            // mana : régénération lente (amulettes)
            Inventory.I.RegenMana(dt);
        }

        void FixedUpdate()
        {
            if (!Game.Playing) return;
            Vector2 v = rb.linearVelocity;
            Vector2 target = Vector2.zero;
            float mul = health.SpeedMul * EnvSpeedMul();
            if (st == PState.Normal)
            {
                bool sprinting = GameInput.Sprint && stamina > 1f && GameInput.Move != Vector2.zero;
                float sp = (sprinting ? sprintSpeed : walkSpeed) * mul;
                target = GameInput.Move * sp;
                if (sprinting) { stamina -= sprintCost * Time.fixedDeltaTime; staminaDelay = 0.6f; }
            }
            else if (st == PState.Dash) target = dashDir * dashSpeed;
            else if (st == PState.Attack || st == PState.Cast) target = GameInput.Move * walkSpeed * 0.25f * mul;
            char tile = WorldManager.I.TileAt(Feet);
            bool ice = tile == '_' && WorldManager.I.room != null && WorldManager.I.room.biome == "atlas" && !flying;
            float a = ice ? 4f : accel;
            v = Vector2.MoveTowards(v, target, a * Time.fixedDeltaTime * Mathf.Max(1f, target.magnitude));
            v += knock;
            knock = Vector2.MoveTowards(knock, Vector2.zero, 40f * Time.fixedDeltaTime);
            // attraction extérieure (chant de sirène, chant d'appel de Tanit) : remise à zéro à chaque pas
            if (st != PState.Dash && !flying) v += externalPull;
            externalPull = Vector2.zero;
            rb.linearVelocity = v;
        }

        /// <summary>Attraction douce vers un point (chant de sirène...) : à appeler à chaque image tant qu'elle dure.</summary>
        public Vector2 externalPull;
        public void Pull(Vector2 toward, float speed)
        {
            Vector2 d = toward - Feet;
            if (d.sqrMagnitude > 0.04f) externalPull += d.normalized * speed;
        }

        void Normal(float dt)
        {
            Vector2 mv = GameInput.Move;
            if (mv != Vector2.zero)
            {
                facing = Mathf.Abs(mv.x) > Mathf.Abs(mv.y) * 1.05f ? new Vector2(Mathf.Sign(mv.x), 0) : new Vector2(0, Mathf.Sign(mv.y));
                anim.Play("walk_" + Dir(), false);
                anim.speed = GameInput.Sprint && stamina > 1 ? 1.5f : 1f;
                if (!flying) AudioManager.I.Footstep(WorldManager.I.TileAt(Feet), WorldManager.I.room != null ? WorldManager.I.room.biome : "", GameInput.Sprint ? 0.24f : 0.34f);
            }
            else { PlayIdle(); anim.speed = 1; }

            if (GameInput.Attack && atkCooldown <= 0) StartAttack();
            else if (GameInput.Dash && dashCooldown <= 0 && stamina >= dashCost * 0.5f) StartDash();
            else if (GameInput.Interact && focus != null) { var f = focus; GameInput.Eat(); f.Interact(); }
            else if (GameInput.Spell && castCooldown <= 0) Cast();
            else if (GameInput.Item) UseQuickItem();
            if (GameInput.SpellCycle) Inventory.I.CycleSpell();
            if (GameInput.SlotNext) Inventory.I.selectedSlot = (Inventory.I.selectedSlot + 1) % 6;
            if (GameInput.SlotKey >= 0) Inventory.I.selectedSlot = GameInput.SlotKey;
        }

        void PlayIdle() { anim.Play("idle_" + Dir(), false); }

        string Dir()
        {
            if (facing.y > 0.5f) return "up";
            if (facing.y < -0.5f) return "down";
            return facing.x < 0 ? "left" : "right";
        }

        // ------------------------------------------------------------------ attaque

        void StartAttack()
        {
            var w = Inventory.I.Weapon;
            if (w == null) { Game.Notify("Tiziri n'a pas encore d'arme..."); atkCooldown = 0.5f; return; }
            st = PState.Attack;
            float spd = Mathf.Max(0.3f, w.speed);
            stTimer = 0.34f / spd;
            atkCooldown = 0.40f / spd;
            attackHit = false;
            string d = Dir();
            anim.speed = 1.2f * spd;
            anim.Play(d == "up" ? "attack_up" : d == "down" ? "attack_down" : "attack_side", true);
            anim.sr.flipX = d == "left";
            AudioManager.I.Sfx(w.ranged ? "djaffa" : "slash", 0.7f);
            OnAttack.Invoke();
            if (w.ranged)
            {
                CombatSystem.I.SpawnProjectile(w.projectile, Center + facing * 0.5f, facing, 9f, Damage(w), true, 0.6f);
                attackHit = true;
            }
        }

        DamageInfo Damage(WeaponData w)
        {
            int dmg = w.damage + Inventory.I.SkillBonus("atk") + (buffT > 0 ? 1 : 0);
            return new DamageInfo
            {
                amount = dmg, elem = w.element, status = w.status, statusChance = w.statusChance,
                critChance = w.critChance + Inventory.I.SkillBonusF("crit"), critMul = 2f, knockback = w.knockback,
                source = Center, fromPlayer = true
            };
        }

        void OnAnimFrame(string a, int f)
        {
            if (anim.anim.StartsWith("walk") || anim.anim.StartsWith("idle")) anim.sr.flipX = false;
            if (!a.StartsWith("attack") || attackHit || f < 1) return;
            attackHit = true;
            var w = Inventory.I.Weapon;
            if (w == null) return;
            float reach = w.reach;
            Vector2 c = Center + facing * (0.55f + 0.45f * reach);
            float r = 0.55f + 0.25f * reach;
            CombatSystem.I.MeleeHit(c, r, Damage(w));
        }

        void StartDash()
        {
            st = PState.Dash;
            stTimer = dashTime;
            dashCooldown = 0.45f;
            dashDir = GameInput.Move != Vector2.zero ? GameInput.Move.normalized : facing;
            stamina -= dashCost; staminaDelay = 0.7f;
            health.iframes = Mathf.Max(health.iframes, dashIFrames + Inventory.I.SkillBonusF("dash"));
            anim.Blink(0.2f);
            AudioManager.I.Sfx("dodge", 0.7f);
            CombatSystem.I.SpawnFx("dust", Feet + new Vector2(0, 0.2f), 0.35f);
        }

        // ------------------------------------------------------------------ sorts

        void Cast()
        {
            string sp = Inventory.I.currentSpell;
            if (string.IsNullOrEmpty(sp)) { Game.Notify("Aucun sort connu. Les reliques en confèrent."); castCooldown = 0.5f; return; }
            int cost = sp == "heal" ? 6 : sp == "sand" ? 5 : 3;
            if (Inventory.I.mana < cost) { Game.Notify("Pas assez de mana (sablier vide)."); AudioManager.I.Sfx("ui_select", 0.6f, 0.6f); castCooldown = 0.4f; return; }
            Inventory.I.mana -= cost;
            if (FX.I != null) FX.I.Sparkle(Center, sp == "fire" ? new Color(1f, 0.6f, 0.25f) : sp == "heal" ? new Color(0.5f, 1f, 0.8f) : sp == "sand" ? new Color(1f, 0.85f, 0.5f) : new Color(0.55f, 0.85f, 1f), 18);
            st = PState.Cast; stTimer = 0.3f; castCooldown = 0.55f;
            anim.Play(Dir() == "up" ? "attack_up" : Dir() == "down" ? "attack_down" : "attack_side", true);
            anim.sr.flipX = Dir() == "left";
            attackHit = true;
            int pow = 2 + Inventory.I.SkillBonus("magic");
            switch (sp)
            {
                case "fire":
                    AudioManager.I.Sfx("fire");
                    CombatSystem.I.SpawnProjectile("fireball", Center + facing * 0.5f, facing, 7f,
                        new DamageInfo { amount = pow + 1, elem = Elem.Fire, status = Status.Burn, statusChance = 0.6f, knockback = 3, source = Center, fromPlayer = true }, true, 1.2f);
                    break;
                case "ice":
                    AudioManager.I.Sfx("ice");
                    CombatSystem.I.SpawnProjectile("ice", Center + facing * 0.5f, facing, 8f,
                        new DamageInfo { amount = pow, elem = Elem.Ice, status = Status.Freeze, statusChance = 0.7f, knockback = 2, source = Center, fromPlayer = true }, true, 1.2f);
                    break;
                case "sand":
                    AudioManager.I.Sfx("sand");
                    CombatSystem.I.SpawnFx("sand", Center, 0.6f, 2);
                    CombatSystem.I.MeleeHit(Center, 2.2f, new DamageInfo { amount = pow, elem = Elem.Sand, status = Status.Slow, statusChance = 1f, knockback = 9, source = Center, fromPlayer = true });
                    break;
                case "heal":
                    AudioManager.I.Sfx("heal");
                    CombatSystem.I.SpawnFx("heal", Center, 1f);
                    Heal(4 + Inventory.I.SkillBonus("magic"));
                    health.ClearStatus();
                    break;
            }
        }

        // ------------------------------------------------------------------ objets rapides

        void UseQuickItem()
        {
            string id = Inventory.I.QuickItem;
            if (string.IsNullOrEmpty(id)) { Game.Notify("Emplacement vide (menu > Sac pour assigner)."); return; }
            switch (id)
            {
                case "tapis": StartCarpet(3.2f + Inventory.I.SkillBonusF("carpet")); break;
                case "gasba": GasbaSystem.I.Open(); break;
                case "osselets": AudioManager.I.Sfx("stele", 0.7f, 1.3f); WorldManager.I.RevealSecrets(); break;
                case "lampe":
                    Inventory.I.lampOn = !Inventory.I.lampOn;
                    Game.Notify(Inventory.I.lampOn ? "Tiziri allume la *mesbah* (lampe à huile)." : "Tiziri éteint la lampe.");
                    AudioManager.I.Sfx("campfire", 0.5f);
                    break;
                case "corde": Game.Notify("Approche-toi d'un point d'ancrage et appuie sur E."); break;
                default: Inventory.I.Use(id); break;
            }
        }

        public void BuffAttack(float t) { buffT = t; }

        // ------------------------------------------------------------------ tapis magique

        public void StartCarpet(float t)
        {
            if (flying) { flyTimer = Mathf.Max(flyTimer, t); return; }
            flying = true;
            flyTimer = t;
            carpet.gameObject.SetActive(true);
            anim.transform.localPosition = new Vector3(0, 0.25f, 0);
            Physics2D.IgnoreLayerCollision(2, 4, true);
            AudioManager.I.Sfx("carpet");
            Game.Notify(DB.T("carpet", "Tiziri utilise le tapis magique !"));
        }

        void EndCarpet()
        {
            flying = false;
            carpet.gameObject.SetActive(false);
            anim.transform.localPosition = Vector3.zero;
            Physics2D.IgnoreLayerCollision(2, 4, false);
            char c = WorldManager.I.TileAt(Feet);
            if (WorldManager.IsGap(c)) FallIntoGap();
        }

        void FallIntoGap()
        {
            AudioManager.I.Sfx(WorldManager.I.TileAt(Feet) == '~' ? "step_water" : "hurt");
            Teleport(lastSafe);
            CombatSystem.I.ApplyDamage(health, new DamageInfo { amount = 1, source = Feet, knockback = 0 });
        }

        // ------------------------------------------------------------------ corde

        public void RopeTo(Vector2 to)
        {
            StartCoroutine(RopeCo(to));
        }

        IEnumerator RopeCo(Vector2 to)
        {
            st = PState.Rope;
            var col = GetComponent<Collider2D>();
            col.enabled = false;
            AudioManager.I.Sfx("dodge");
            Vector2 from = transform.position;
            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime * 1.6f;
                Vector2 p = Vector2.Lerp(from, to, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 0.8f;
                rb.position = p; transform.position = p;
                yield return null;
            }
            col.enabled = true;
            lastSafe = to;
            st = PState.Normal;
        }

        // ------------------------------------------------------------------ interaction

        void UpdateFocus()
        {
            focus = null;
            float best = 9;
            Vector2 c = Center;
            foreach (var o in WorldManager.I.objects)
            {
                if (o == null || !o.isActiveAndEnabled || !o.CanInteract) continue;
                Vector2 d = (Vector2)o.transform.position - c;
                float dist = d.magnitude;
                if (dist > o.radius) continue;
                float score = dist - Vector2.Dot(d.normalized, facing) * 0.4f;
                if (score < best) { best = score; focus = o; }
            }
        }

        void OnCollisionStay2D(Collision2D c)
        {
            if (st != PState.Normal || GameInput.Move == Vector2.zero) return;
            var b = c.collider.GetComponent<PushBlock>();
            if (b == null) return;
            Vector2 d = GameInput.Move;
            Vector2 dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y));
            b.PushFrom(dir);
        }

        // ------------------------------------------------------------------ environnement

        float EnvSpeedMul()
        {
            if (flying) return 1.15f;
            float m = 1f;
            var r = WorldManager.I.room;
            if (r == null) return m;
            char c = WorldManager.I.TileAt(Feet);
            if (Inventory.I.SkillBonusF("steady") > 0) return r.sand && !Inventory.I.SandProtected ? m * 0.8f : m;   // capacité « Pied sûr »
            if (c == '_' && (r.biome == "desert" || r.biome == "ahaggar")) m *= 0.75f;
            m *= EchoWorld.TideSpeedMul(c);
            if (c == '!' && (r.biome == "desert" || r.biome == "village")) m *= 0.45f;
            if (r.sand && !Inventory.I.SandProtected) m *= 0.8f;
            return m;
        }

        void Environment(float dt)
        {
            var r = WorldManager.I.room;
            if (r == null || dead) return;
            char c = WorldManager.I.TileAt(Feet);
            bool safe = !WorldManager.IsGap(c) && c != '!' && !flying && st != PState.Rope && st != PState.Dash;
            if (safe) lastSafe = Feet;
            if (!flying && st != PState.Rope)
            {
                if (WorldManager.IsGap(c) && st != PState.Dash) FallIntoGap();
                if (c == '!')
                {
                    hazardT -= dt;
                    if (hazardT <= 0)
                    {
                        hazardT = 0.8f;
                        if (r.biome == "caves" || r.biome == "citadel")
                        {
                            CombatSystem.I.ApplyDamage(health, new DamageInfo { amount = 2, elem = Elem.Fire, status = Status.Burn, statusChance = 0.5f, source = Feet, knockback = 0 });
                            Teleport(lastSafe);
                        }
                        else if (r.biome == "atlas") FallIntoGap();
                        else if (r.biome == "oasis") CombatSystem.I.ApplyDamage(health, new DamageInfo { amount = 1, source = Feet + Vector2.down, knockback = 5 });
                        else CombatSystem.I.ApplyDamage(health, new DamageInfo { amount = 1, source = Feet, knockback = 0 });
                    }
                }
            }
            if (r.cold && !Inventory.I.ColdProtected)
            {
                coldT += dt;
                if (coldT > 7f) { coldT = 0; CombatSystem.I.ApplyDamage(health, new DamageInfo { amount = 1, elem = Elem.Ice, source = Feet }); Game.Notify("Le froid de l'Atlas te mord... (il faudrait une tenue chaude)"); }
            }
            if (r.sand && !Inventory.I.SandProtected)
            {
                sandT += dt;
                if (sandT > 9f) { sandT = 0; CombatSystem.I.ApplyDamage(health, new DamageInfo { amount = 1, elem = Elem.Sand, source = Feet }); Game.Notify("Le sable brûle les yeux... (il faudrait une tenue du désert)"); }
            }
            EchoWorld.PlayerEnvironment(this, c, dt);
            bool lamp = Inventory.I.lampOn && Inventory.I.Count("lampe") > 0 && EchoWorld.LampOutT <= 0;
            lampRadius = lamp ? (Inventory.I.Count("croissant_argent") > 0 ? 4.6f : 3.4f) * EchoWorld.LampDim : 1.4f;
        }

        // ------------------------------------------------------------------ dégâts et mort

        void OnDamaged(int amount, Vector2 from, bool crit)
        {
            if (dead) return;
            Vector2 dir = ((Vector2)transform.position - from);
            if (dir.sqrMagnitude < 0.001f) dir = -facing;
            knock = dir.normalized * knockbackForce * (from == Feet ? 0 : 1);
            float inv = Balance.EarlyGame ? Mathf.Max(hurtIFrames, Balance.EarlyHurtIFrames) : hurtIFrames;
            health.iframes = inv;
            anim.Blink(inv);
            anim.Flash(0.15f);
            if (st != PState.Dash) { st = PState.Hurt; stTimer = 0.22f; }
            CameraController.I.Shake(0.18f, 0.08f);
            AudioManager.I.Sfx("hurt");
            OnHealthChanged.Invoke(health.hp, health.max);
        }

        void Die()
        {
            if (dead) return;
            dead = true;
            st = PState.Dead;
            rb.linearVelocity = Vector2.zero;
            knock = Vector2.zero;
            if (flying) EndCarpet();
            anim.Play("death", true);
            Game.Notify(DB.T("faint", "Tiziri perd conscience..."));
            OnDeath.Invoke();
            Game.I.Frozen = true;
            Game.I.Delay(1.8f, () => { Game.I.Frozen = false; Game.I.GameOver(); });
        }

        public bool IsFlying { get { return flying; } }
        public bool IsDashing { get { return st == PState.Dash; } }
    }
}
