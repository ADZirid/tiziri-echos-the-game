// ============================================================================
//  BossVFX.cs — effets VFX Graph des boss (écume et marée rouge de Tanit,
//  cendres du vide d'Ahilal).
//
//  Les graphes sont dans Resources/VFX (*.vfx). Le code reste compilable sans
//  le paquet Visual Effect Graph : tout ce qui touche au VFX est réservé au
//  symbole TIZIRI_VFX, que Tiziri > HD-2D > 5. Préparer les boss ajoute.
//  Sans VFX Graph (paquet absent, carte sans compute shaders), Attach renvoie
//  null et les boss gardent leurs systèmes de particules.
// ============================================================================
using UnityEngine;
#if TIZIRI_VFX
using UnityEngine.VFX;
#endif

namespace Tiziri
{
    public static class BossVFX
    {
        /// <summary>Vrai si les effets VFX Graph peuvent tourner sur cette machine.</summary>
        public static bool Available
        {
            get
            {
#if TIZIRI_VFX
                return SystemInfo.supportsComputeShaders;
#else
                return false;
#endif
            }
        }

        /// <summary>Ajoute l'effet Resources/VFX/&lt;asset&gt; sous parent. Renvoie null si indisponible.</summary>
        public static Behaviour Attach(Transform parent, string asset, Vector2 localPos, int sortingOrder, bool play)
        {
#if TIZIRI_VFX
            if (!Available || parent == null) return null;
            var a = Resources.Load<VisualEffectAsset>("VFX/" + asset);
            if (a == null) return null;
            var go = new GameObject("VFX " + asset);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var v = go.AddComponent<VisualEffect>();
            v.visualEffectAsset = a;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sortingOrder = sortingOrder;   // trié avec les pièces du boss (SortingGroup)
            if (!play) v.Stop();
            return v;
#else
            return null;
#endif
        }

        /// <summary>Lance ou arrête l'émission (les particules déjà nées finissent leur vie).</summary>
        public static void Play(Behaviour fx, bool on)
        {
#if TIZIRI_VFX
            var v = fx as VisualEffect;
            if (v == null) return;
            if (on) v.Play(); else v.Stop();
#endif
        }
    }
}
