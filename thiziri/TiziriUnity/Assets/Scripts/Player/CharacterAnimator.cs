// =============================================================================
//  CharacterAnimator.cs — pilote l'Animator Unity de Tiziri (prompts 16.3 / 16.4).
//
//  Principe : le PlayerController décide toujours QUOI jouer (via SpriteAnimator,
//  qui garde l'horloge de jeu : image de frappe de l'attaque, fin d'anim...).
//  Ce composant traduit cette décision en paramètres d'Animator
//  (isMoving, isAttacking, isHurt, isDead, dirX, dirY) et laisse l'Animator
//  afficher les clips générés par « Tiziri > HD-2D > 4. Générer l'Animator ».
//
//  Synchronisation de l'attaque : à chaque (re)démarrage d'une anim, l'état est
//  relancé à 0 et la vitesse de l'Animator est ajustée pour que la durée du clip
//  (fps du prompt : 16 pour l'attaque) colle à la durée de jeu (fps de la planche).
//  La frappe tombe donc au même moment à l'écran et dans la logique.
//
//  Si les assets d'animation n'ont pas encore été générés, rien ne change :
//  SpriteAnimator continue d'afficher seul les images.
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    [DefaultExecutionOrder(100)]   // après PlayerController et SpriteAnimator
    public class CharacterAnimator : MonoBehaviour
    {
        public SpriteAnimator source;
        public Animator animator;
        public PlayerController player;

        static readonly int pMoving = Animator.StringToHash("isMoving");
        static readonly int pAttacking = Animator.StringToHash("isAttacking");
        static readonly int pHurt = Animator.StringToHash("isHurt");
        static readonly int pDead = Animator.StringToHash("isDead");
        static readonly int pDirX = Animator.StringToHash("dirX");
        static readonly int pDirY = Animator.StringToHash("dirY");

        int lastPlays = -1;
        string lastSheet;

        /// <summary>Images par seconde des clips d'Animator (prompt 16.3).</summary>
        public static float ClipFps(string kind)
        {
            switch (kind)
            {
                case "Idle": return 8f;
                case "Walk": return 12f;
                case "Attack": return 16f;
                case "Hurt": return 8f;
                case "Death": return 8f;
            }
            return 10f;
        }

        /// <summary>Ajoute l'Animator au sprite du joueur si le contrôleur existe dans Resources/Animators.</summary>
        public static CharacterAnimator Attach(SpriteAnimator sa, PlayerController pc)
        {
            if (sa == null) return null;
            var ctrl = ControllerFor(sa.sheet != null ? sa.sheet.name : "hero_base");
            if (ctrl == null) return null;
            var an = sa.GetComponent<Animator>();
            if (an == null) an = sa.gameObject.AddComponent<Animator>();
            an.runtimeAnimatorController = ctrl;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.updateMode = AnimatorUpdateMode.Normal;
            var ca = sa.gameObject.AddComponent<CharacterAnimator>();
            ca.source = sa; ca.animator = an; ca.player = pc;
            ca.lastSheet = sa.sheet != null ? sa.sheet.name : null;
            sa.externalVisual = true;
            return ca;
        }

        /// <summary>Contrôleur de base, ou sa variante (AnimatorOverrideController) pour une tenue.</summary>
        static RuntimeAnimatorController ControllerFor(string sheet)
        {
            RuntimeAnimatorController c = null;
            if (!string.IsNullOrEmpty(sheet) && sheet != "hero_base")
                c = Resources.Load<RuntimeAnimatorController>("Animators/Tiziri_" + sheet);
            if (c == null) c = Resources.Load<RuntimeAnimatorController>("Animators/Tiziri");
            return c;
        }

        void Update()
        {
            if (source == null || animator == null || source.sheet == null) return;

            // changement de tenue : on bascule sur le contrôleur correspondant
            if (source.sheet.name != lastSheet)
            {
                lastSheet = source.sheet.name;
                var c = ControllerFor(lastSheet);
                if (c != null) animator.runtimeAnimatorController = c;
                lastPlays = -1;
            }

            string kind; Vector2 dir;
            if (!Decode(source.anim, out kind, out dir))
            {
                // anim inconnue de l'Animator : SpriteAnimator reprend la main
                source.externalVisual = false;
                animator.enabled = false;
                return;
            }
            if (!animator.enabled) { animator.enabled = true; source.externalVisual = true; lastPlays = -1; }

            animator.SetFloat(pDirX, dir.x);
            animator.SetFloat(pDirY, dir.y);
            animator.SetBool(pMoving, kind == "Walk");
            animator.SetBool(pAttacking, kind == "Attack" && !source.finished);
            animator.SetBool(pHurt, kind == "Hurt" && !source.finished);
            animator.SetBool(pDead, kind == "Death");

            // vitesse : boucles au rythme du jeu (sprint compris), actions calées sur la durée de jeu
            bool oneShot = kind == "Attack" || kind == "Hurt" || kind == "Death";
            var info = source.Info;
            float sheetFps = info != null ? info.fps : ClipFps(kind);
            animator.speed = source.speed * (oneShot ? sheetFps / ClipFps(kind) : 1f);

            // (re)démarrage décidé par le jeu : on relance l'état au début, même image que la logique
            if (source.plays != lastPlays)
            {
                lastPlays = source.plays;
                animator.Play(kind, 0, 0f);
            }
        }

        /// <summary>« walk_left » → (Walk, (-1,0)) ; attack_side prend le sens du regard du joueur.</summary>
        bool Decode(string a, out string kind, out Vector2 dir)
        {
            kind = null; dir = Vector2.down;
            if (string.IsNullOrEmpty(a)) return false;
            if (a.StartsWith("idle")) kind = "Idle";
            else if (a.StartsWith("walk")) kind = "Walk";
            else if (a.StartsWith("attack")) kind = "Attack";
            else if (a == "hurt") kind = "Hurt";
            else if (a == "death") kind = "Death";
            else return false;

            if (a.EndsWith("_down")) dir = Vector2.down;
            else if (a.EndsWith("_up")) dir = Vector2.up;
            else if (a.EndsWith("_left")) dir = Vector2.left;
            else if (a.EndsWith("_right")) dir = Vector2.right;
            else if (a.EndsWith("_side")) dir = player != null && player.facing.x < 0 ? Vector2.left : Vector2.right;
            else if (player != null) dir = Card(player.facing);
            return true;
        }

        static Vector2 Card(Vector2 f)
        {
            if (Mathf.Abs(f.x) > Mathf.Abs(f.y)) return f.x < 0 ? Vector2.left : Vector2.right;
            return f.y > 0 ? Vector2.up : Vector2.down;
        }
    }
}
