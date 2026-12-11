// =============================================================================
//  CameraController.cs — caméra pixel-perfect : suit Tiziri, se bloque aux bords
//  de la salle, s'aligne sur la grille de pixels (1/32 d'unité), tremblements.
//  (Remplace Cinemachine : moins de dépendances, rendu net garanti.)
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    public class CameraController : MonoBehaviour
    {
        public static CameraController I;
        public float followSharpness = 10f;
        Vector2 pos;
        float shakeT, shakeMag;
        Camera cam;

        void Awake() { I = this; cam = GetComponent<Camera>(); }

        public void SnapTo(Vector2 p) { pos = Clamp(p + Vector2.up * 0.5f); Apply(); }

        public void Shake(float t, float mag) { if (!Settings.ScreenShake) return; shakeT = Mathf.Max(shakeT, t); shakeMag = Mathf.Max(shakeMag, mag); }

        Vector2 Clamp(Vector2 p)
        {
            var wm = WorldManager.I;
            if (wm == null || wm.room == null) return p;
            float hw = Gfx.W / 2f / Res.PPU, hh = Gfx.H / 2f / Res.PPU;
            float w = wm.W, h = wm.H;
            p.x = w <= hw * 2 ? w / 2f : Mathf.Clamp(p.x, hw, w - hw);
            p.y = h <= hh * 2 ? h / 2f : Mathf.Clamp(p.y, hh, h - hh);
            return p;
        }

        void LateUpdate()
        {
            if (PlayerController.I != null && PlayerController.I.gameObject.activeInHierarchy && Game.I.State != GameState.Title)
            {
                Vector2 target = Clamp((Vector2)PlayerController.I.transform.position + Vector2.up * 0.5f);
                pos = Vector2.Lerp(pos, target, 1 - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime));
                if ((pos - target).sqrMagnitude > 64) pos = target;
            }
            else if (WorldManager.I != null && WorldManager.I.room != null) pos = Clamp(pos);
            Apply();
        }

        void Apply()
        {
            Vector2 p = pos;
            if (shakeT > 0)
            {
                shakeT -= Time.unscaledDeltaTime;
                p += Random.insideUnitCircle * shakeMag;
                if (shakeT <= 0) shakeMag = 0;
            }
            float px = 1f / Res.PPU;
            p.x = Mathf.Round(p.x / px) * px;
            p.y = Mathf.Round(p.y / px) * px;
            transform.position = new Vector3(p.x, p.y, -10);
        }

        public Vector2 WorldToUI(Vector3 world)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            return new Vector2(v.x * Gfx.W, (1 - v.y) * Gfx.H);
        }
    }
}
