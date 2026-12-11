// =============================================================================
//  Balance.cs — réglages d'équilibrage du joueur, regroupés en un seul endroit.
//
//  Début de partie (tant qu'aucun gardien n'est vaincu) plus indulgent :
//    • dégâts reçus divisés par deux. Comme 1 point = un demi-cœur et qu'un coup
//      ne peut pas descendre sous 1, on garde le reste fractionnaire : deux coups
//      d'1 point retirent un demi-cœur au lieu d'un cœur entier ;
//    • poison et brûlure : 1 point toutes les 2 s (au lieu de 1,2 s), et deux
//      fois moins de chances d'être empoisonné ;
//    • invulnérabilité après un coup un peu plus longue (1,3 s).
//  Le froid de l'Atlas et le sable du désert passent aussi par ces règles.
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    public static class Balance
    {
        public const float EarlyDamageMul = 0.5f;
        public const float EarlyStatusChanceMul = 0.5f;
        public const float EarlyStatusTick = 2.0f;
        public const float StatusTick = 1.2f;
        public const float EarlyHurtIFrames = 1.3f;

        /// <summary>Vrai tant qu'aucun gardien (boss) n'a été vaincu.</summary>
        public static bool EarlyGame
        {
            get
            {
                if (Game.I == null) return false;
                foreach (var f in Game.I.Flags)
                    if (f.StartsWith("boss_") && f.EndsWith("_dead")) return false;
                return true;
            }
        }

        public static float DamageMul { get { return EarlyGame ? EarlyDamageMul : 1f; } }
        public static float StatusChanceMul { get { return EarlyGame ? EarlyStatusChanceMul : 1f; } }
        public static float PlayerStatusTick { get { return EarlyGame ? EarlyStatusTick : StatusTick; } }

        static float carry;   // reste de dégâts pas encore appliqué (fraction de point)

        /// <summary>Dégâts réellement retirés au joueur ; 0 = simple égratignure (le reste est gardé pour le coup suivant).</summary>
        public static int ScalePlayerDamage(float dmg)
        {
            carry += dmg * DamageMul;
            int f = Mathf.FloorToInt(carry + 0.0001f);
            carry -= f;
            return f;
        }

        /// <summary>À appeler à chaque (re)départ du joueur.</summary>
        public static void ResetCarry() { carry = 0f; }
    }
}
