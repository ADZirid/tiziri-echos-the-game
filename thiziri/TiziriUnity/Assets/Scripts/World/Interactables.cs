// =============================================================================
//  Interactables.cs — tous les objets du monde : PNJ, coffres, portes, stèles
//  Tifinagh, autels, marabouts (sauvegarde), panneaux, blocs, dalles, braseros,
//  bouches de vent, murs secrets, points de corde, objets ramassables, jarres,
//  déclencheurs de salle. ObjectFactory les crée depuis world.json.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public abstract class Interactable : MonoBehaviour
    {
        public Dictionary<string, object> data;
        public string key;            // identifiant persistant (drapeaux)
        public float radius = 1.1f;
        public virtual string Prompt { get { return "Examiner"; } }
        public virtual bool CanInteract { get { return true; } }
        public virtual void Interact() { }
        public virtual void OnMelody(string melody) { }
        public virtual void OnSpell(Elem e) { }
        protected string P(string k, string def = "") { return J.S(data, k, def); }
        protected int PI(string k, int def = 0) { return J.I(data, k, def); }

        protected SpriteRenderer AddSprite(Sprite s, int order = 0)
        {
            var sr = gameObject.GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        protected BoxCollider2D AddSolid(Vector2 size, Vector2 offset)
        {
            var b = gameObject.AddComponent<BoxCollider2D>();
            b.size = size; b.offset = offset;
            return b;
        }
    }

    public static class ObjectFactory
    {
        public static Sheet Obj { get { return Res.GetSheet("objects"); } }

        public static void Spawn(Dictionary<string, object> d, WorldManager wm)
        {
            string t = J.S(d, "t");
            int x = J.I(d, "x"), y = J.I(d, "y");
            Vector2 c = wm.TileCenter(x, y);
            string key = wm.room.id + "_" + x + "_" + y;
            if (t == "spawn") return;
            if (t == "enemy")
            {
                if (!Game.I.Check(J.S(d, "if"))) return;
                EnemyDef ed;
                if (DB.Enemies.TryGetValue(J.S(d, "id"), out ed)) Enemy.Spawn(ed, c, wm.roomRoot);
                return;
            }
            if (t == "boss")
            {
                BossBase.SpawnBoss(J.S(d, "id"), c, wm.roomRoot);
                return;
            }
            var go = new GameObject(t + "_" + x + "_" + y);
            go.transform.SetParent(wm.roomRoot, false);
            go.transform.position = c;
            Interactable it = null;
            switch (t)
            {
                case "npc": it = go.AddComponent<Npc>(); break;
                case "captive": it = go.AddComponent<Npc>(); break;
                case "chest": it = go.AddComponent<Chest>(); break;
                case "door": it = go.AddComponent<Door>(); break;
                case "stele": it = go.AddComponent<Stele>(); break;
                case "altar": it = go.AddComponent<Altar>(); break;
                case "marabout": it = go.AddComponent<Marabout>(); break;
                case "sign": it = go.AddComponent<Sign>(); break;
                case "block": it = go.AddComponent<PushBlock>(); break;
                case "plate": it = go.AddComponent<Plate>(); break;
                case "brazier": it = go.AddComponent<Brazier>(); break;
                case "carpet": it = go.AddComponent<CarpetPad>(); break;
                case "vent": it = go.AddComponent<WindVent>(); break;
                case "secret": it = go.AddComponent<SecretWall>(); break;
                case "rope": it = go.AddComponent<RopePoint>(); break;
                case "pickup": it = go.AddComponent<Pickup>(); break;
                case "trigger": it = go.AddComponent<RoomTrigger>(); break;
                case "big": it = go.AddComponent<BigDecor>(); break;
                default: Debug.LogWarning("[Tiziri] objet inconnu : " + t); Object.Destroy(go); return;
            }
            it.data = d;
            it.key = key;
            wm.objects.Add(it);
            it.SendMessage("Setup", SendMessageOptions.DontRequireReceiver);
        }

        public static void Drop(string item, int n, Vector2 pos)
        {
            if (WorldManager.I.roomRoot == null) return;
            var go = new GameObject("drop_" + item);
            go.transform.SetParent(WorldManager.I.roomRoot, false);
            go.transform.position = pos + Random.insideUnitCircle * 0.3f;
            var p = go.AddComponent<Pickup>();
            p.data = new Dictionary<string, object> { { "item", item }, { "n", (double)n }, { "temp", true } };
            p.key = "";
            p.SendMessage("Setup");
            WorldManager.I.objects.Add(p);
        }
    }

    // ------------------------------------------------------------------ PNJ

    public class Npc : Interactable
    {
        public NpcDef def;
        SpriteAnimator anim;
        Vector2 home;
        Vector2 target;
        float wanderT, talkT;
        bool wander;

        void Setup()
        {
            string id = P("id");
            if (!DB.Npcs.TryGetValue(id, out def)) { def = new NpcDef { id = id, name = id, sheet = "npc_" + id, portrait = id }; }
            string hideIf = P("hideIf");
            if (!string.IsNullOrEmpty(hideIf) && Game.I.Check(hideIf)) { gameObject.SetActive(false); return; }
            string showIf = P("if");
            if (!string.IsNullOrEmpty(showIf) && !Game.I.Check(showIf)) { gameObject.SetActive(false); return; }
            anim = SpriteAnimator.Create("sprite", transform, def.sheet, "idle");
            anim.transform.localPosition = new Vector3(0, -0.5f, 0);
            AddSolid(new Vector2(0.6f, 0.35f), new Vector2(0, -0.35f));
            home = transform.position; target = home;
            wander = J.B(data, "wander");
            radius = 1.3f;
        }

        public override string Prompt { get { return "Parler"; } }

        public override void Interact()
        {
            string dlg = null;
            foreach (var t in def.talk)
                if (Game.I.Check(t[0])) { dlg = t[1]; break; }
            if (dlg == null) dlg = P("d");
            if (string.IsNullOrEmpty(dlg)) return;
            anim.Play("action", true);
            talkT = 99;
            DialogueSystem.I.Play(dlg, () => { anim.Play("idle"); talkT = 0; if (P("t") == "captive") Refresh(); });
        }

        void Refresh()
        {
            string hideIf = P("hideIf");
            if (!string.IsNullOrEmpty(hideIf) && Game.I.Check(hideIf))
            {
                CombatSystem.I.SpawnFx("heal", transform.position, 0.8f);
                gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (!wander || !Game.Playing || talkT > 0) return;
            wanderT -= Time.deltaTime;
            if (wanderT <= 0) { wanderT = Random.Range(1.5f, 3.5f); target = home + Random.insideUnitCircle * 1.5f; }
            Vector2 p = transform.position;
            Vector2 next = Vector2.MoveTowards(p, target, Time.deltaTime * 0.8f);
            if (!WorldManager.IsSolidTile(WorldManager.I.TileAt(next)) && !WorldManager.IsGap(WorldManager.I.TileAt(next)))
                transform.position = next;
            if (anim != null) anim.sr.flipX = target.x < p.x;
        }
    }

    // ------------------------------------------------------------------ coffre

    public class Chest : Interactable
    {
        SpriteRenderer sr;
        bool opened;
        BoxCollider2D col;
        string cond;

        void Setup()
        {
            sr = AddSprite(ObjectFactory.Obj.Index(4));
            col = AddSolid(new Vector2(0.8f, 0.5f), new Vector2(0, -0.2f));
            opened = Game.I.Has("chest_" + key);
            cond = P("if");
            if (opened) sr.sprite = ObjectFactory.Obj.Index(5);
            UpdateVisible();
        }

        void UpdateVisible()
        {
            bool vis = opened || Game.I.Check(cond);
            sr.enabled = vis; col.enabled = vis;
        }

        void Update() { if (!opened && !sr.enabled && Game.I.Check(cond)) { UpdateVisible(); AudioManager.I.Sfx("quest"); CombatSystem.I.SpawnFx("spark", transform.position, 0.5f); } }

        public override bool CanInteract { get { return !opened && sr.enabled; } }
        public override string Prompt { get { return "Ouvrir"; } }

        public override void Interact()
        {
            opened = true;
            Game.I.Set("chest_" + key);
            sr.sprite = ObjectFactory.Obj.Index(5);
            AudioManager.I.Sfx("chest");
            string item = P("item");
            int n = PI("n", 1);
            if (item == "money") Inventory.I.AddMoney(n);
            else if (!string.IsNullOrEmpty(item)) Inventory.I.Add(item, n, true);
            var acts = J.Strings(data, "actions");
            Game.I.RunActions(acts);
        }
    }

    // ------------------------------------------------------------------ portes

    public class Door : Interactable
    {
        SpriteRenderer sr;
        BoxCollider2D col;
        string kind, cond;
        public bool open;

        void Setup()
        {
            kind = P("kind", "wood");
            cond = P("cond");
            sr = AddSprite(Closed(), 1);
            col = AddSolid(new Vector2(1, 1), Vector2.zero);
            if (Game.I.Has("door_" + key) || (string.IsNullOrEmpty(cond) && kind != "melody" && P("interact") == "")) SetOpen(false);
        }

        Sprite Closed() { return ObjectFactory.Obj.Index(kind == "stone" ? 2 : kind == "boss" ? 20 : kind == "melody" ? 22 : 0); }
        Sprite Opened() { return ObjectFactory.Obj.Index(kind == "stone" ? 3 : kind == "boss" ? 21 : kind == "melody" ? 23 : 1); }

        public void SetOpen(bool fx)
        {
            if (open) return;
            open = true;
            sr.sprite = Opened();
            col.enabled = false;
            Game.I.Set("door_" + key);
            if (fx)
            {
                AudioManager.I.Sfx(kind == "wood" ? "door_wood" : "door_stone");
                CameraController.I.Shake(0.15f, 0.05f);
            }
        }

        public void Close()
        {
            if (!open) return;
            open = false; sr.sprite = Closed(); col.enabled = true;
            Game.I.Unset("door_" + key);
            AudioManager.I.Sfx("door_stone");
        }

        void Update()
        {
            if (open || kind == "melody") return;
            if (P("interact") != "") return;
            if (!string.IsNullOrEmpty(cond) && CheckCond()) SetOpen(true);
        }

        bool CheckCond()
        {
            if (cond == "plates") return Plate.AllPressed();
            if (cond == "braziers") return Brazier.AllLit();
            return Game.I.Check(cond);
        }

        public override bool CanInteract { get { return !open; } }
        public override string Prompt { get { return "Examiner"; } }

        public override void Interact()
        {
            if (P("interact") != "" && CheckCond()) { SetOpen(true); return; }
            string msg = P("msg");
            if (string.IsNullOrEmpty(msg))
                msg = kind == "boss" ? "Un sceau ancien ferme la porte. Il faudrait une relique." :
                      kind == "melody" ? "Des notes sont gravées sur la porte. Une mélodie l'ouvrirait peut-être..." :
                      kind == "stone" ? "La porte de pierre ne bouge pas. Un mécanisme doit l'actionner." :
                      "La porte est fermée.";
            DialogueSystem.I.Say("", "", "mid", new List<string> { msg }, null);
        }

        public override void OnMelody(string melody)
        {
            if (kind == "melody" && !open && (melody == "memoire" || melody == P("melody"))) SetOpen(true);
        }
    }

    // ------------------------------------------------------------------ stèle et autel (puzzle Tifinagh)

    public class Stele : Interactable
    {
        SpriteRenderer sr;
        public bool lit;

        void Setup()
        {
            sr = AddSprite(ObjectFactory.Obj.Index(6));
            AddSolid(new Vector2(0.7f, 0.4f), new Vector2(0, -0.3f));
            string sym = P("sym");
            if (sym.Length > 0)
            {
                var g = new GameObject("glyph");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(0, 0.03f, 0);
                var gsr = g.AddComponent<SpriteRenderer>();
                gsr.sprite = TifinaghPuzzle.GlyphSprite(sym[0], false);
                gsr.color = Pal.Ecume;
                gsr.sortingOrder = 2;
                g.transform.localScale = Vector3.one * 0.55f;
            }
        }

        public override string Prompt { get { return "Lire"; } }

        public override void Interact()
        {
            lit = true;
            sr.sprite = ObjectFactory.Obj.Index(7);
            AudioManager.I.Sfx("stele");
            var lines = J.Strings(data, "text");
            string sym = P("sym");
            int order = PI("order");
            if (lines.Count == 0)
                lines.Add("Des gravures *Tifinagh* ornent la pierre : « " + sym + " ».");
            if (order > 0) lines.Add("Sous le signe, " + order + " point" + (order > 1 ? "s" : "") + " sont gravés.");
            DialogueSystem.I.Say("Stèle", "", "old", lines, null);
            if (P("learn") != "") Game.I.RunAction("learn:" + P("learn"));
        }
    }

    public class Altar : Interactable
    {
        SpriteRenderer sr;
        string puzzle;
        public override string Prompt { get { return "Toucher l'autel"; } }

        void Setup()
        {
            puzzle = P("puzzle");
            sr = AddSprite(ObjectFactory.Obj.Index(Game.I.Has("puzzle_" + puzzle) ? 9 : 8));
            AddSolid(new Vector2(0.9f, 0.5f), new Vector2(0, -0.2f));
        }

        public override bool CanInteract { get { return !Game.I.Has("puzzle_" + puzzle); } }

        public override void Interact()
        {
            TifinaghPuzzle.I.Open(puzzle, ok =>
            {
                if (!ok) return;
                Game.I.Set("puzzle_" + puzzle);
                sr.sprite = ObjectFactory.Obj.Index(9);
                PuzzleDef pd;
                if (DB.Puzzles.TryGetValue(puzzle, out pd)) Game.I.RunActions(pd.reward);
            });
        }
    }

    // ------------------------------------------------------------------ marabout (sauvegarde)

    public class Marabout : Interactable
    {
        void Setup()
        {
            var sh = Res.GetSheet("bigobjects");
            var s = AddSprite(sh.Index(0));
            transform.position += new Vector3(0, -0.5f, 0);
            AddSolid(new Vector2(1.4f, 0.8f), new Vector2(0, 0.4f));
            radius = 1.6f;
            WorldManager.I.respawnRoom = WorldManager.I.room.id;
            WorldManager.I.respawnPos = new Vector2(PI("x"), PI("y") + 1.5f);
        }

        public override string Prompt { get { return "Méditer"; } }

        public override void Interact()
        {
            PlayerController.I.FullHeal();
            AudioManager.I.Sfx("heal");
            CombatSystem.I.SpawnFx("heal", PlayerController.I.transform.position + Vector3.up * 0.6f, 1f);
            WorldManager.I.respawnRoom = WorldManager.I.room.id;
            WorldManager.I.respawnPos = new Vector2(PI("x"), PI("y") + 1.5f);
            DialogueSystem.I.Play("marabout_rest", null);
        }
    }

    public class Sign : Interactable
    {
        void Setup()
        {
            if (P("hidden") == "") AddSprite(ObjectFactory.Obj.Index(19));
            AddSolid(new Vector2(0.6f, 0.3f), new Vector2(0, -0.3f));
        }
        public override string Prompt { get { return "Lire"; } }
        public override void Interact()
        {
            if (P("d") != "") { DialogueSystem.I.Play(P("d"), null); return; }
            DialogueSystem.I.Say(P("speaker"), "", "mid", J.Strings(data, "text"), null);
        }
    }

    public class BigDecor : Interactable
    {
        void Setup()
        {
            var sh = Res.GetSheet("bigobjects");
            AddSprite(sh.Index(PI("i")));
            transform.position += new Vector3(0, -0.5f, 0);
            AddSolid(new Vector2(1.6f, 0.9f), new Vector2(0, 0.45f));
        }
        public override bool CanInteract { get { return P("text") != "" || J.A(data, "text").Count > 0; } }
        public override void Interact() { DialogueSystem.I.Say("", "", "mid", J.Strings(data, "text"), null); }
    }

    // ------------------------------------------------------------------ blocs et dalles

    public class PushBlock : Interactable
    {
        bool moving;
        Vector3 target;
        float pushT;
        Vector2 pushDir;

        void Setup()
        {
            AddSprite(ObjectFactory.Obj.Index(10));
            AddSolid(new Vector2(0.96f, 0.96f), Vector2.zero);
        }

        public override bool CanInteract { get { return false; } }

        public void PushFrom(Vector2 dir)
        {
            if (moving) return;
            if (dir != pushDir) { pushDir = dir; pushT = 0; }
            pushT += Time.deltaTime;
            if (pushT < 0.3f) return;
            pushT = 0;
            Vector2 to = (Vector2)transform.position + dir;
            char c = WorldManager.I.TileAt(to);
            if (WorldManager.IsSolidTile(c) || WorldManager.IsGap(c)) return;
            foreach (var h in Physics2D.OverlapBoxAll(to, new Vector2(0.8f, 0.8f), 0))
                if (h.gameObject != gameObject && !h.isTrigger && h.gameObject.layer != 2) return;
            target = to; moving = true;
            AudioManager.I.Sfx("door_stone", 0.5f, 1.4f);
        }

        void Update()
        {
            if (!moving) return;
            transform.position = Vector3.MoveTowards(transform.position, target, Time.deltaTime * 3f);
            if ((transform.position - target).sqrMagnitude < 0.0001f) moving = false;
        }
    }

    public class Plate : Interactable
    {
        SpriteRenderer sr;
        public bool pressed;
        static readonly List<Plate> all = new List<Plate>();

        void Setup() { sr = AddSprite(ObjectFactory.Obj.Index(11), -500); all.Add(this); }
        void OnDestroy() { all.Remove(this); }
        public override bool CanInteract { get { return false; } }

        void Update()
        {
            bool p = false;
            if (PlayerController.I != null && Vector2.Distance(PlayerController.I.Feet, transform.position) < 0.45f) p = true;
            if (!p)
                foreach (var h in Physics2D.OverlapCircleAll(transform.position, 0.3f))
                    if (h.GetComponent<PushBlock>() != null) { p = true; break; }
            if (p != pressed)
            {
                pressed = p;
                sr.sprite = ObjectFactory.Obj.Index(p ? 12 : 11);
                if (p) AudioManager.I.Sfx("ui_select", 0.6f, 0.7f);
            }
        }

        public static bool AllPressed()
        {
            if (all.Count == 0) return false;
            foreach (var p in all) if (p != null && !p.pressed) return false;
            return true;
        }
    }

    public class Brazier : Interactable
    {
        SpriteRenderer sr;
        public bool lit;
        float t;
        static readonly List<Brazier> all = new List<Brazier>();

        void Setup()
        {
            sr = AddSprite(ObjectFactory.Obj.Index(13));
            AddSolid(new Vector2(0.6f, 0.4f), new Vector2(0, -0.2f));
            all.Add(this);
            if (J.B(data, "lit") || Game.I.Has("brazier_" + key)) Light(false);
        }
        void OnDestroy() { all.Remove(this); }
        public override bool CanInteract { get { return !lit; } }
        public override string Prompt { get { return "Examiner"; } }

        public override void Interact()
        {
            DialogueSystem.I.Say("", "", "mid", new List<string> { "Un brasero éteint. Le *sort de feu* pourrait l'allumer." }, null);
        }

        public override void OnSpell(Elem e) { if (e == Elem.Fire && !lit) Light(true); }

        /// <summary>La flamme est bue (Ahilal) : le brasero s'éteint, on peut le rallumer au sort de feu.</summary>
        public void Extinguish()
        {
            if (!lit) return;
            lit = false; t = 0;
            WorldManager.I.lights.Remove(transform);
            sr.sprite = ObjectFactory.Obj.Index(13);
            CombatSystem.I.SpawnFx("smoke", (Vector2)transform.position + Vector2.up * 0.8f, 0.6f, 1.2f);
        }

        void Light(bool fx)
        {
            lit = true;
            if (J.B(data, "persist")) Game.I.Set("brazier_" + key);
            WorldManager.I.lights.Add(transform);
            if (fx) AudioManager.I.Sfx("fire");
        }

        void Update()
        {
            if (!lit) return;
            t += Time.deltaTime;
            sr.sprite = ObjectFactory.Obj.Index(14 + (int)(t * 6) % 2);
        }

        public static bool AllLit()
        {
            if (all.Count == 0) return false;
            foreach (var b in all) if (b != null && !b.lit) return false;
            return true;
        }
    }

    public class CarpetPad : Interactable
    {
        void Setup() { AddSprite(ObjectFactory.Obj.Index(16), -500); }
        public override string Prompt { get { return "Déployer le tapis"; } }
        public override bool CanInteract { get { return true; } }
        public override void Interact()
        {
            if (Inventory.I.Count("tapis") > 0) PlayerController.I.StartCarpet(4.5f);
            else DialogueSystem.I.Say("", "", "mid", new List<string> { "Un motif de tapis est gravé au sol. On raconte que des tapis volaient d'ici autrefois..." }, null);
        }
    }

    public class WindVent : Interactable
    {
        SpriteRenderer sr;
        public float active;
        float t;
        static readonly List<WindVent> all = new List<WindVent>();
        void Setup() { sr = AddSprite(ObjectFactory.Obj.Index(17), -500); all.Add(this); }
        void OnDestroy() { all.Remove(this); }
        public override bool CanInteract { get { return false; } }
        public override void OnMelody(string melody) { if (melody == "vent") { active = 7f; AudioManager.I.Sfx("wind_mountain"); } }

        void Update()
        {
            if (active > 0)
            {
                active -= Time.deltaTime; t += Time.deltaTime;
                sr.sprite = ObjectFactory.Obj.Index(17 + (int)(t * 10) % 2);
                if ((int)(t * 8) % 4 == 0) CombatSystem.I.SpawnFx("dust", transform.position + Vector3.up * 0.4f, 0.3f);
            }
            else sr.sprite = ObjectFactory.Obj.Index(17);
        }

        public static WindVent ActiveNear(Vector2 p, float r)
        {
            foreach (var v in all) if (v != null && v.active > 0 && Vector2.Distance(v.transform.position, p) < r) return v;
            return null;
        }
    }

    public class SecretWall : Interactable
    {
        SpriteRenderer sr; BoxCollider2D col;
        public bool open;
        void Setup()
        {
            sr = AddSprite(ObjectFactory.Obj.Index(29), -900);
            col = AddSolid(Vector2.one, Vector2.zero);
            if (Game.I.Has("secret_" + key)) Open();
        }
        public override bool CanInteract { get { return !open; } }
        public override void Interact()
        {
            if (Inventory.I.Count("osselets") > 0) Open();
            else DialogueSystem.I.Say("", "", "mid", new List<string> { "Le mur est fissuré... Un objet de divination révélerait peut-être son secret." }, null);
        }
        public void Open()
        {
            open = true; sr.sprite = ObjectFactory.Obj.Index(30); col.enabled = false;
            Game.I.Set("secret_" + key);
            AudioManager.I.Sfx("door_stone", 0.7f, 0.8f);
        }
    }

    public class RopePoint : Interactable
    {
        void Setup() { AddSprite(ObjectFactory.Obj.Index(28), -400); }
        public override string Prompt { get { return "Utiliser la corde"; } }
        public override void Interact()
        {
            if (Inventory.I.Count("corde") == 0)
            {
                DialogueSystem.I.Say("", "", "mid", new List<string> { "Un ancrage solide. Avec une *tighirt* (corde en crin), Tiziri pourrait passer." }, null);
                return;
            }
            Vector2 to = WorldManager.I.TileCenter(PI("tx"), PI("ty"));
            PlayerController.I.RopeTo(to);
        }
    }

    public class Pickup : Interactable
    {
        string item; int n; float life, bob;
        SpriteRenderer sr;
        void Setup()
        {
            item = P("item"); n = PI("n", 1);
            if (!J.B(data, "temp") && Game.I.Has("pick_" + key)) { Destroy(gameObject); return; }
            life = J.B(data, "temp") ? 12f : -1f;
            Sprite s;
            if (item == "heart") s = ObjectFactory.Obj.Index(24);
            else if (item == "dirham") s = ObjectFactory.Obj.Index(25);
            else if (item == "dinar") s = ObjectFactory.Obj.Index(26);
            else if (item == "mana") s = ObjectFactory.Obj.Index(27);
            else s = Res.Icon(item);
            sr = AddSprite(s, 1);
        }
        public override bool CanInteract { get { return false; } }

        void Update()
        {
            bob += Time.deltaTime;
            if (sr != null) sr.transform.localPosition = new Vector3(0, Mathf.Round(Mathf.Sin(bob * 4) * 2) / 32f, 0);
            if (life > 0) { life -= Time.deltaTime; if (life < 3 && sr != null) sr.enabled = Mathf.FloorToInt(life * 8) % 2 == 0; if (life <= 0) Destroy(gameObject); }
            if (PlayerController.I == null) return;
            float d = Vector2.Distance(PlayerController.I.transform.position + Vector3.up * 0.3f, transform.position);
            if (d < 0.55f) Collect();
        }

        void Collect()
        {
            if (FX.I != null) FX.I.Sparkle(transform.position + Vector3.up * 0.3f, new Color(1f, 0.85f, 0.35f), 12, 1.2f);
            if (item == "heart") { PlayerController.I.Heal(2); AudioManager.I.Sfx("heal", 0.5f); }
            else if (item == "mana") { Inventory.I.AddMana(4); AudioManager.I.Sfx("heal", 0.5f, 1.3f); }
            else if (item == "dirham") { Inventory.I.AddMoney(n); AudioManager.I.Sfx("coin"); }
            else if (item == "dinar") { Inventory.I.AddMoney(10 * n); AudioManager.I.Sfx("coin", 1f, 0.8f); }
            else Inventory.I.Add(item, n, true);
            if (!J.B(data, "temp")) Game.I.Set("pick_" + key);
            WorldManager.I.objects.Remove(this);
            Destroy(gameObject);
        }
    }

    public class RoomTrigger : Interactable
    {
        public override bool CanInteract { get { return false; } }
        bool fired;
        public void OnEnter()
        {
            if (fired) return;
            string flag = P("flag");
            if (!string.IsNullOrEmpty(flag) && Game.I.Has(flag)) return;
            if (!Game.I.Check(P("if"))) return;
            fired = true;
            if (!string.IsNullOrEmpty(flag)) Game.I.Set(flag);
            if (P("cutscene") != "") CutsceneManager.I.Play(P("cutscene"), null);
            else if (P("d") != "") DialogueSystem.I.Play(P("d"), null);
            else if (P("notify") != "") Game.Notify(P("notify"));
        }
    }

    /// <summary>Jarre (guelba) ou poterie : se brise et laisse parfois un objet.</summary>
    public class Breakable : MonoBehaviour
    {
        SpriteRenderer sr;
        bool big;
        public void Init(SpriteRenderer s, bool isJar) { sr = s; big = isJar; }

        public void Hit()
        {
            AudioManager.I.Sfx("pot_break");
            CombatSystem.I.SpawnFx("smoke", transform.position + Vector3.up * 0.4f, 0.5f);
            float r = Random.value;
            Vector2 p = (Vector2)transform.position + Vector2.up * 0.3f;
            if (r < 0.35f) ObjectFactory.Drop("dirham", Random.Range(1, 4), p);
            else if (r < 0.55f) ObjectFactory.Drop("heart", 1, p);
            else if (r < 0.65f) ObjectFactory.Drop("mana", 1, p);
            else if (r < 0.70f && big) ObjectFactory.Drop("dinar", 1, p);
            Destroy(gameObject);
        }
    }
}
