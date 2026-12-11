// =============================================================================
//  EchoWorld.cs — mécaniques des régions ajoutées (Échos du Tamazgha) :
//   · marée de la Corniche d'Alger : l'estran ('_') se couvre d'eau puis se
//     découvre ; à marée haute, il ralentit et blesse ; Tanit peut la forcer ;
//   · cycle jour / nuit de l'Ahaggar (nuit permanente dans le cratère) ;
//   · lumière volée par Ahilal : lampe éteinte, lampe affaiblie, lumière bue ;
//   · tempête de sable (voile de sable à l'écran pendant le combat).
//  L'état est statique et remis à zéro à chaque salle ; le rendu (eau sur
//  l'estran) est construit par OnRoomLoaded.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class EchoWorld : MonoBehaviour
    {
        public static EchoWorld I;

        // ---------------------------------------------------------------- marée
        /// <summary>Niveau de la marée sur l'estran : 0 = basse, 1 = haute.</summary>
        public static float Tide;
        /// <summary>Marée imposée par un boss (≥ 0), sinon cycle naturel (-1).</summary>
        public static float TideTarget = -1f;
        public static float TideRate = 0.6f;
        /// <summary>Marée rouge (phase 2 de Tanit).</summary>
        public static bool TideRed;
        public const float TidePeriod = 26f;
        static float tideClock;

        // ---------------------------------------------------------------- jour / nuit
        /// <summary>0 = plein jour, 1 = nuit noire.</summary>
        public static float Night;
        public const float DayLength = 160f;
        static float dayClock = 30f;

        // ---------------------------------------------------------------- lumière (Ahilal)
        /// <summary>Lampe soufflée pendant ce temps (secondes).</summary>
        public static float LampOutT;
        /// <summary>Rayon de la lampe multiplié par ce facteur (zones d'ombre).</summary>
        public static float LampDim = 1f;
        /// <summary>Lumière bue par Ahilal : 0 = normale, 1 = presque noire.</summary>
        public static float Absorb;
        public static float SandstormT;

        readonly List<SpriteRenderer> tideCells = new List<SpriteRenderer>();
        readonly List<Vector2Int> tidePos = new List<Vector2Int>();
        static Sprite cellSprite;
        float tideDmgT, lastTide;
        bool warnedTide;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("EchoWorld");
            DontDestroyOnLoad(go);
            I = go.AddComponent<EchoWorld>();
        }

        void Awake() { I = this; }

        static RoomDef Room { get { return WorldManager.I != null ? WorldManager.I.room : null; } }
        public static bool TideRoom { get { var r = Room; return r != null && r.tide; } }
        public static bool IsNight { get { return Night > 0.5f; } }
        public static bool NightRoom { get { var r = Room; return r != null && (r.night || r.nightCycle); } }

        /// <summary>Force de l'obscurité hors des salles « dark » : nuit de l'Ahaggar, lumière bue.</summary>
        public static float DarknessStrength
        {
            get
            {
                var r = Room;
                if (r == null) return 0f;
                if (r.dark) return 1f;
                float n = Mathf.Clamp01((Night - 0.35f) / 0.65f) * 0.8f;
                return Mathf.Max(n, Absorb);
            }
        }

        /// <summary>Facteur appliqué à la lumière ambiante (URP) : nuit et lumière bue.</summary>
        public static float AmbientFactor { get { return Mathf.Lerp(1f, 0.22f, Night) * Mathf.Lerp(1f, 0.12f, Absorb); } }
        public static Color NightColor { get { return new Color(0.42f, 0.48f, 0.92f); } }

        // ---------------------------------------------------------------- salle

        public void OnRoomLoaded(WorldManager wm, Transform root)
        {
            tideCells.Clear(); tidePos.Clear();
            TideTarget = -1f; TideRate = 0.6f; TideRed = false;
            LampOutT = 0; LampDim = 1f; Absorb = 0; SandstormT = 0;
            warnedTide = false; tideDmgT = 0;
            var room = wm.room;
            if (room == null) return;
            if (room.night) Night = 1f;
            else if (!room.nightCycle || !Settings.DayNight) Night = 0f;
            else Night = CycleNight();
            if (!room.tide) { Tide = 0; return; }
            if (cellSprite == null)
                cellSprite = Sprite.Create(Res.White, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            var holder = new GameObject("Maree");
            holder.transform.SetParent(root, false);
            for (int y = 0; y < room.height; y++)
                for (int x = 0; x < room.width; x++)
                {
                    if (room.At(x, y) != '_') continue;
                    var go = new GameObject("eau");
                    go.transform.SetParent(holder.transform, false);
                    go.transform.position = wm.TileCenter(x, y);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = cellSprite;
                    sr.sortingOrder = -998;
                    sr.color = Color.clear;
                    tideCells.Add(sr); tidePos.Add(new Vector2Int(x, y));
                }
            lastTide = Tide;
        }

        /// <summary>Outil de test (éditeur) : avance le cycle jusqu'à la nuit ou jusqu'au jour.</summary>
        public static void DebugToggleNight()
        {
            float ph = Mathf.Repeat(dayClock / DayLength, 1f);
            float target = IsNight ? 0.05f : 0.7f;
            dayClock += Mathf.Repeat(target - ph, 1f) * DayLength;
            if (Room != null && Room.nightCycle) Night = CycleNight();
        }

        static float CycleNight()
        {
            // jour (0..0.5), crépuscule, nuit (0.6..0.92), aube
            float ph = Mathf.Repeat(dayClock / DayLength, 1f);
            float n = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.48f, 0.6f, ph)) * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.9f, 1f, ph)));
            return n;
        }

        void Update()
        {
            var room = Room;
            if (room == null || Game.I == null) return;
            float dt = Game.Playing ? Time.deltaTime : 0f;

            // nuit
            if (room.night) Night = Mathf.MoveTowards(Night, 1f, dt * 0.5f);
            else if (room.nightCycle && Settings.DayNight) { dayClock += dt; Night = CycleNight(); }
            else Night = Mathf.MoveTowards(Night, 0f, dt);

            // lumière d'Ahilal
            if (LampOutT > 0) LampOutT -= dt;
            if (SandstormT > 0) SandstormT -= dt;
            LampDim = Mathf.MoveTowards(LampDim, 1f, dt * 0.8f);

            // marée
            if (!room.tide) return;
            if (TideTarget >= 0f) Tide = Mathf.MoveTowards(Tide, TideTarget, TideRate * dt);
            else
            {
                tideClock += dt;
                float s = 0.5f - 0.5f * Mathf.Cos(tideClock / TidePeriod * Mathf.PI * 2f);
                Tide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((s - 0.15f) / 0.7f));
            }
            if (lastTide < 0.55f && Tide >= 0.55f)
            {
                AudioManager.I.Sfx("tide", 0.7f);
                if (!warnedTide) { warnedTide = true; Game.Notify("La marée monte : quitte l'estran !"); }
            }
            lastTide = Tide;
            float t = Time.time;
            Color baseC = TideRed ? new Color(0.62f, 0.14f, 0.2f) : new Color(0.18f, 0.65f, 0.6f);
            for (int i = 0; i < tideCells.Count; i++)
            {
                var p = tidePos[i];
                float sh = 0.85f + 0.15f * Mathf.Sin(t * 2.1f + p.x * 0.7f + p.y * 1.3f);
                var c = baseC;
                // écume claire au moment où l'eau arrive ou se retire
                float edge = 1f - Mathf.Abs(Tide - 0.45f) / 0.45f;
                c = Color.Lerp(c, new Color(0.85f, 0.95f, 0.92f), Mathf.Clamp01(edge) * 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 3f + p.x)));
                c.a = Mathf.Clamp01(Tide * 0.82f * sh);
                tideCells[i].color = c;
            }
        }

        // ---------------------------------------------------------------- effets sur Tiziri

        /// <summary>La stèle de Tanit : la source apaisée protège Tiziri de la marée.</summary>
        public static bool TideProof { get { return Inventory.I != null && Inventory.I.Count("signe_tanit") > 0; } }

        public static float TideSpeedMul(char c)
        {
            if (!TideRoom || c != '_' || Tide < 0.45f || TideProof) return 1f;
            return Mathf.Lerp(1f, 0.55f, (Tide - 0.45f) / 0.55f);
        }

        /// <summary>Vrai si l'estran est sous l'eau à cet endroit.</summary>
        public static bool Flooded(Vector2 pos)
        {
            return TideRoom && Tide > 0.62f && WorldManager.I.TileAt(pos) == '_';
        }

        public static void PlayerEnvironment(PlayerController p, char c, float dt)
        {
            if (I == null || !TideRoom || p.IsFlying || c != '_' || Tide < 0.72f || TideProof) { if (I != null) I.tideDmgT = Mathf.Min(I.tideDmgT, 0.6f); return; }
            if (Inventory.I.SkillBonusF("steady") <= 0) p.health.AddStatus(Status.Slow, 0.3f);
            I.tideDmgT -= dt;
            if (I.tideDmgT <= 0)
            {
                I.tideDmgT = 1.5f;
                CombatSystem.I.ApplyDamage(p.health, new DamageInfo { amount = TideRed ? 2 : 1, elem = Elem.Water, source = p.Feet, knockback = 0 });
                CombatSystem.I.Popup(p.Center + Vector2.up * 0.6f, "La marée !", Pal.Ecume);
            }
        }

        /// <summary>Distance au point lumineux le plus proche (lampe de Tiziri, braseros allumés) rapportée à son rayon.</summary>
        public static bool IsLit(Vector2 pos)
        {
            var p = PlayerController.I;
            if (p != null && p.lampRadius > 2f && Vector2.Distance(p.Center, pos) < p.lampRadius * 0.95f) return true;
            var wm = WorldManager.I;
            if (wm == null) return false;
            foreach (var o in wm.objects)
            {
                var b = o as Brazier;
                if (b != null && b.lit && Vector2.Distance(b.transform.position, pos) < 3.6f) return true;
            }
            return false;
        }
    }
}
