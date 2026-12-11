// =============================================================================
//  CombatSystem.cs — gestion centrale des combats.
//  · PV du joueur et des ennemis (composant Health)
//  · Dégâts selon l'arme (WeaponData), défense selon bouclier/armure (ShieldData,
//    ArmorData), coups critiques, résistances élémentaires (feu, eau, sable, glace)
//  · Effets de statut : poison, brûlure, gel, ralentissement
//  · Recul (knockback), invincibilité temporaire (i-frames)
//  · Mort du joueur (game over) et butin des ennemis
//  Pattern Observer : événements statiques OnDamage, OnKill, OnPlayerHit, OnCritical.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public struct DamageInfo
    {
        public int amount;
        public Elem elem;
        public Status status;
        public float statusChance;
        public float critChance;
        public float critMul;
        public float knockback;
        public Vector2 source;
        public bool fromPlayer;
    }

    public class Health : MonoBehaviour
    {
        public int hp = 3, max = 3;
        public float iframes;
        public bool isPlayer;
        public Elem weak = Elem.None, immune = Elem.None;
        public float statusResist;
        public int defense;
        public Action<int, Vector2, bool> onDamaged;
        public Action onDeath;
        public readonly Dictionary<Status, float> statuses = new Dictionary<Status, float>();
        float tick;

        public bool Dead { get { return hp <= 0; } }

        public float SpeedMul
        {
            get
            {
                if (statuses.ContainsKey(Status.Freeze)) return 0.15f;
                if (statuses.ContainsKey(Status.Slow)) return 0.5f;
                return 1f;
            }
        }

        public void ClearStatus() { statuses.Clear(); }

        public void AddStatus(Status s, float dur)
        {
            if (s == Status.None) return;
            float cur;
            statuses.TryGetValue(s, out cur);
            statuses[s] = Mathf.Max(cur, dur);
        }

        void Update()
        {
            if (iframes > 0) iframes -= Time.deltaTime;
            if (statuses.Count == 0 || Dead) return;
            tick += Time.deltaTime;
            bool doTick = tick >= (isPlayer ? Balance.PlayerStatusTick : Balance.StatusTick);
            if (doTick) tick = 0;
            var keys = new List<Status>(statuses.Keys);
            foreach (var k in keys)
            {
                statuses[k] -= Time.deltaTime;
                if (doTick && (k == Status.Poison || k == Status.Burn))
                {
                    hp = Mathf.Max(0, hp - 1);
                    CombatSystem.I.Popup(transform.position + Vector3.up, "1", k == Status.Burn ? Pal.Or : Pal.Turquoise);
                    if (isPlayer && PlayerController.I != null) PlayerController.I.OnHealthChanged.Invoke(hp, max);
                    if (hp <= 0 && onDeath != null) { onDeath(); return; }
                }
                if (statuses[k] <= 0) statuses.Remove(k);
            }
        }
    }

    public class CombatSystem : MonoBehaviour
    {
        public static CombatSystem I;

        // --- Observer ---
        public static event Action<Health, int, bool> OnDamage;       // cible, dégâts, critique
        public static event Action<Health> OnKill;
        public static event Action<int> OnPlayerHit;
        public static event Action OnCritical;

        public class Popup2 { public Vector3 pos; public string text; public Color color; public float t; }
        public readonly List<Popup2> popups = new List<Popup2>();

        void Awake() { I = this; }

        /// <summary>Applique des dégâts en tenant compte de l'armure, des éléments, du critique et des statuts.</summary>
        public int ApplyDamage(Health target, DamageInfo d)
        {
            if (target == null || target.Dead || target.iframes > 0) return 0;
            if (target.isPlayer && PlayerController.I != null && PlayerController.I.IsDashing) return 0;
            float dmg = d.amount;
            bool crit = false;
            if (d.critChance > 0 && UnityEngine.Random.value < d.critChance) { dmg *= Mathf.Max(1.5f, d.critMul); crit = true; }
            if (d.elem != Elem.None && d.elem == target.immune) dmg = 0;
            else if (d.elem != Elem.None && d.elem == target.weak) dmg *= 2f;
            if (target.isPlayer)
            {
                var inv = Inventory.I;
                var sh = inv.Shield;
                if (sh != null && UnityEngine.Random.value < sh.blockChance)
                {
                    Popup(target.transform.position + Vector3.up * 1.4f, "Paré !", Pal.Blanc);
                    AudioManager.I.Sfx("takouba_hit", 0.6f, 1.4f);
                    return 0;
                }
                int def = inv.Defense;
                if (d.elem != Elem.None && inv.Resists(d.elem)) dmg *= 0.5f;
                dmg = Mathf.Max(dmg > 0 ? 1 : 0, dmg - def * 0.5f);
            }
            else dmg = Mathf.Max(dmg > 0 ? 1 : 0, dmg - target.defense);
            int final;
            if (target.isPlayer && dmg > 0)
            {
                final = Balance.ScalePlayerDamage(dmg);
                if (final <= 0)
                {
                    // coup amorti par l'équilibrage du début de partie : recul et clignotement, sans perte de vie
                    Popup(target.transform.position + Vector3.up * 1.5f, "Égratignure", Pal.Sable);
                    if (target.onDamaged != null) target.onDamaged(0, d.source, false);
                    return 0;
                }
            }
            else final = Mathf.RoundToInt(dmg);
            if (final <= 0)
            {
                Popup(target.transform.position + Vector3.up * 1.2f, "Immunisé", Pal.Pierre);
                return 0;
            }
            target.hp = Mathf.Max(0, target.hp - final);
            float stChance = d.statusChance * (1 - target.statusResist) * (target.isPlayer ? Balance.StatusChanceMul : 1f);
            if (d.status != Status.None && UnityEngine.Random.value < stChance)
                target.AddStatus(d.status, d.status == Status.Freeze ? 2.2f : 4f);
            Popup(target.transform.position + Vector3.up * (target.isPlayer ? 1.5f : 1.2f), final.ToString(), crit ? Pal.Or : (target.isPlayer ? Pal.Garance : Pal.Blanc));
            if (crit)
            {
                Popup(target.transform.position + Vector3.up * 1.9f, "Critique !", Pal.Or);
                if (OnCritical != null) OnCritical();
            }
            if (OnDamage != null) OnDamage(target, final, crit);
            if (target.isPlayer && OnPlayerHit != null) OnPlayerHit(final);
            if (target.onDamaged != null) target.onDamaged(final, d.source, crit);
            if (target.Dead)
            {
                if (OnKill != null) OnKill(target);
                if (target.onDeath != null) target.onDeath();
            }
            return final;
        }

        /// <summary>Hitbox temporaire circulaire de l'attaque du joueur.</summary>
        public void MeleeHit(Vector2 c, float r, DamageInfo d)
        {
            bool hitAny = false;
            var done = new HashSet<GameObject>();
            foreach (var h in Physics2D.OverlapCircleAll(c, r))
            {
                var go = h.attachedRigidbody != null ? h.attachedRigidbody.gameObject : h.gameObject;
                if (done.Contains(go)) continue;
                done.Add(go);
                var e = go.GetComponent<Enemy>();
                if (e != null && e.alive) { e.Hit(d); hitAny = true; continue; }
                var b = go.GetComponent<BossBase>();
                if (b != null) { b.Hit(d); hitAny = true; continue; }
                var st = go.GetComponent<IStrikeTarget>();
                if (st != null) { st.Hit(d); hitAny = true; continue; }
                var tt = go.GetComponent<TanitTentacle>();
                if (tt != null) { tt.Hit(); hitAny = true; continue; }
                var sd = go.GetComponent<ShadowDouble>();
                if (sd != null) { sd.Hit(); hitAny = true; continue; }
                var br = go.GetComponent<Breakable>();
                if (br != null) { br.Hit(); continue; }
                var it = go.GetComponent<Interactable>();
                if (it != null && d.elem != Elem.None) it.OnSpell(d.elem);
            }
            if (hitAny)
            {
                AudioManager.I.Sfx("hit");
                SpawnFx("spark", c, 0.25f);
                Hitstop(0.05f);
            }
        }

        public void Hitstop(float t)
        {
            Time.timeScale = 0.05f;
            Game.I.Delay(t, () => { if (Game.I.State == GameState.Playing) Time.timeScale = 1f; });
        }

        public Projectile SpawnProjectile(string kind, Vector2 pos, Vector2 dir, float speed, DamageInfo d, bool fromPlayer, float life)
        {
            if (WorldManager.I.roomRoot == null) return null;
            var go = new GameObject("proj_" + kind);
            go.transform.SetParent(WorldManager.I.roomRoot, false);
            go.transform.position = pos;
            var p = go.AddComponent<Projectile>();
            p.Init(kind, dir.normalized * speed, d, fromPlayer, life);
            return p;
        }

        public SpriteAnimator SpawnFx(string kind, Vector2 pos, float life, float scale = 1f)
        {
            Transform parent = WorldManager.I.roomRoot;
            var a = SpriteAnimator.Create("fx_" + kind, parent, FxSheet(kind), kind, 50);
            a.transform.position = pos;
            a.transform.localScale = Vector3.one * scale;
            Destroy(a.gameObject, life);
            return a;
        }

        /// <summary>Planche d'effets qui contient cette animation : « fx » (jeu de base) ou « fx2 » (Échos).</summary>
        public static string FxSheet(string kind)
        {
            if (Res.GetSheet("fx").HasAnim(kind)) return "fx";
            return Res.GetSheet("fx2").HasAnim(kind) ? "fx2" : "fx";
        }

        public void Popup(Vector3 pos, string text, Color c)
        {
            popups.Add(new Popup2 { pos = pos, text = text, color = c, t = 0 });
        }

        void Update()
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].t += Time.unscaledDeltaTime;
                popups[i].pos += Vector3.up * Time.unscaledDeltaTime * 0.8f;
                if (popups[i].t > 0.8f) popups.RemoveAt(i);
            }
        }

        /// <summary>Butin à la mort d'un ennemi.</summary>
        public void DropLoot(EnemyDef def, Vector2 pos)
        {
            foreach (var dr in def.drops)
            {
                var p = dr.Split(':');
                float ch = p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 1f;
                if (UnityEngine.Random.value < ch) ObjectFactory.Drop(p[0], 1, pos);
            }
            if (def.moneyFixed)
            {
                // somme exacte de la fiche : les dizaines en dinars, le reste en dirhams
                if (def.money >= 10) ObjectFactory.Drop("dinar", def.money / 10, pos);
                if (def.money % 10 > 0) ObjectFactory.Drop("dirham", def.money % 10, pos);
            }
            else
            {
                int m = def.money + UnityEngine.Random.Range(0, def.money + 1);
                if (m > 0 && UnityEngine.Random.value < 0.7f) ObjectFactory.Drop(m >= 10 ? "dinar" : "dirham", m >= 10 ? m / 10 : m, pos);
            }
            if (UnityEngine.Random.value < 0.18f) ObjectFactory.Drop("heart", 1, pos);
            else if (UnityEngine.Random.value < 0.12f) ObjectFactory.Drop("mana", 1, pos);
        }
    }

    // ------------------------------------------------------------------ projectiles

    public class Projectile : MonoBehaviour
    {
        Vector2 vel;
        DamageInfo dmg;
        bool fromPlayer;
        float life;
        string kind;
        SpriteAnimator a;

        public void Init(string k, Vector2 v, DamageInfo d, bool player, float l)
        {
            HD2D.OnProjectileLater(this, k);
            kind = k; vel = v; dmg = d; fromPlayer = player; life = l;
            var an = SpriteAnimator.Create("spr", transform, CombatSystem.FxSheet(k), k, 40);
            a = an;
            if (k == "ice" || k == "bullet" || k == "fireball")
            {
                float ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                an.transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(ang / 90f) * 90f);
            }
            dmg.source = transform.position;
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) return;
            life -= Time.deltaTime;
            if (life <= 0) { Destroy(gameObject); return; }
            Vector2 p = transform.position;
            Vector2 np = p + vel * Time.deltaTime;
            transform.position = np;
            dmg.source = p;
            char c = WorldManager.I.TileAt(np);
            if (WorldManager.IsSolidTile(c)) { Burst(); return; }
            if (fromPlayer)
            {
                foreach (var h in Physics2D.OverlapCircleAll(np, 0.3f))
                {
                    var e = h.GetComponent<Enemy>();
                    if (e != null && e.alive) { e.Hit(dmg); Burst(); return; }
                    var b = h.GetComponent<BossBase>();
                    if (b != null) { b.Hit(dmg); Burst(); return; }
                    var st = h.GetComponent<IStrikeTarget>();
                    if (st != null) { st.Hit(dmg); Burst(); return; }
                    var tt = h.GetComponent<TanitTentacle>();
                    if (tt != null) { tt.Hit(); Burst(); return; }
                    var sd = h.GetComponent<ShadowDouble>();
                    if (sd != null) { sd.Hit(); Burst(); return; }
                    var br = h.GetComponent<Breakable>();
                    if (br != null) { br.Hit(); Burst(); return; }
                    var it = h.GetComponent<Interactable>();
                    if (it != null) { it.OnSpell(dmg.elem); if (h.isTrigger == false && !(it is Pickup)) { Burst(); return; } }
                }
            }
            else if (PlayerController.I != null)
            {
                if (Vector2.Distance(PlayerController.I.Center, np) < 0.45f)
                {
                    CombatSystem.I.ApplyDamage(PlayerController.I.health, dmg);
                    Burst();
                }
            }
        }

        void Burst()
        {
            CombatSystem.I.SpawnFx(kind == "fireball" || kind == "lava" ? "smoke" : "spark", transform.position, 0.3f);
            Destroy(gameObject);
        }
    }
}
