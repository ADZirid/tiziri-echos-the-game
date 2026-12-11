// =============================================================================
//  SpriteAnimator.cs — joue les animations d'une planche (une ligne = une anim).
//  Gère le tri en profondeur par Y, le clignotement et la teinte de dégâts.
// =============================================================================
using System;
using UnityEngine;

namespace Tiziri
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimator : MonoBehaviour
    {
        public SpriteRenderer sr;
        public Sheet sheet;
        public string anim = "";
        public int frame;
        public bool finished;
        public float speed = 1f;
        /// <summary>Vrai quand un Animator Unity (CharacterAnimator) affiche les images : on garde
        /// alors seulement l'horloge (événements d'attaque, fin d'anim), sans toucher au sprite.</summary>
        public bool externalVisual;
        /// <summary>Compteur de (re)démarrages d'anim, lu par CharacterAnimator.</summary>
        public int plays;
        public Action<string, int> onFrame;   // (anim, frame) à chaque nouvelle image
        public Action<string> onEnd;          // fin d'une anim non bouclée
        float t;
        float flashT, blinkT;
        Color tint = Color.white;

        public static SpriteAnimator Create(string name, Transform parent, string sheetName, string startAnim, int order = 0)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            var a = go.AddComponent<SpriteAnimator>();
            a.sr = sr;
            a.SetSheet(sheetName);
            a.Play(startAnim, true);
            return a;
        }

        void Awake()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
        }

        public void SetSheet(string sheetName)
        {
            sheet = Res.GetSheet(sheetName);
            if (!string.IsNullOrEmpty(anim)) ApplyFrame();
        }

        public void Play(string a, bool restart = false)
        {
            if (sheet == null) return;
            if (!sheet.HasAnim(a))
            {
                if (sheet.HasAnim("idle")) a = "idle";
                else foreach (var k in sheet.anims.Keys) { a = k; break; }
            }
            if (a == anim && !restart && !finished) return;
            anim = a; frame = 0; t = 0; finished = false;
            plays++;
            ApplyFrame();
            if (onFrame != null) onFrame(anim, 0);
        }

        public AnimInfo Info { get { AnimInfo ai; return sheet != null && sheet.anims.TryGetValue(anim, out ai) ? ai : null; } }

        void ApplyFrame()
        {
            if (sheet == null || externalVisual) return;
            sr.sprite = sheet.Frame(anim, frame);
        }

        public void Flash(float dur = 0.12f) { flashT = dur; }
        public void Blink(float dur) { blinkT = dur; }
        public void SetTint(Color c) { tint = c; }

        void Update()
        {
            var ai = Info;
            if (ai != null && !finished)
            {
                t += Time.deltaTime * speed;
                float step = 1f / Mathf.Max(1f, ai.fps);
                while (t >= step)
                {
                    t -= step;
                    frame++;
                    if (frame >= ai.count)
                    {
                        if (ai.loop == 1) frame = 0;
                        else { frame = ai.count - 1; finished = true; if (onEnd != null) onEnd(anim); break; }
                    }
                    ApplyFrame();
                    if (onFrame != null) onFrame(anim, frame);
                }
            }
            Color c = tint;
            if (flashT > 0) { flashT -= Time.deltaTime; c = new Color(1f, 0.45f, 0.45f, tint.a); }
            if (blinkT > 0)
            {
                blinkT -= Time.deltaTime;
                c.a = (Mathf.FloorToInt(blinkT * 20) % 2 == 0) ? 0.25f : tint.a;
            }
            sr.color = c;
        }
    }
}
