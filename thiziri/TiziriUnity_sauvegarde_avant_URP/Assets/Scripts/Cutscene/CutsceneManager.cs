// =============================================================================
//  CutsceneManager.cs — cinématiques scriptées (cutscenes.json) : intro façon
//  Pokémon (texte défilant), apparitions et victoires des boss, fin et crédits.
//  Étapes : narrate, text, wait, fade, flash, shake, music, sfx, actions, room,
//  anim, flag, title, credits, tint.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class CutsceneManager : MonoBehaviour
    {
        public static CutsceneManager I;
        public bool Active { get; private set; }
        // narration plein écran
        string[] narr;
        int narrPage;
        float narrShown;
        bool narrWait;
        float narrHold;                 // temps écoulé depuis que la ligne est entièrement affichée
        string[] narrScenes;            // vignette animée de chaque ligne (facultatif)
        string sceneName = ""; float sceneT;
        string bgMode = "";
        float flashT;
        Color flashC = Color.white;
        Color tint = new Color(0, 0, 0, 0);
        string titleCard = ""; float titleT;
        float creditsY = -1;
        List<string> credits;
        GameState prev;

        void Awake() { I = this; }

        public void Play(string id, Action done)
        {
            List<Dictionary<string, object>> steps;
            if (!DB.Cutscenes.TryGetValue(id, out steps)) { Debug.LogWarning("[Tiziri] cinématique inconnue : " + id); if (done != null) done(); return; }
            StartCoroutine(Run(steps, done));
        }

        IEnumerator Run(List<Dictionary<string, object>> steps, Action done)
        {
            prev = Game.I.State == GameState.Cutscene ? GameState.Playing : Game.I.State;
            if (prev == GameState.Title || prev == GameState.Boot) prev = GameState.Playing;
            Active = true;
            Game.I.SetState(GameState.Cutscene);
            // Si l'écran est resté noir (fondu de la scène précédente), on le rouvre,
            // sauf quand la cinématique commence elle-même par un fondu.
            bool startsWithFade = false;
            foreach (var s0 in steps) { string t0 = J.S(s0, "t"); if (t0 == "music" || t0 == "sfx" || t0 == "flag" || t0 == "actions") continue; startsWithFade = t0 == "fade"; break; }
            if (!startsWithFade && UIManager.I.FadeLevel > 0.5f) UIManager.I.FadeIn(0.8f, null);
            foreach (var s in steps)
            {
                string t = J.S(s, "t");
                switch (t)
                {
                    case "narrate":
                        narr = J.Strings(s, "lines").ToArray();
                        narrScenes = s.ContainsKey("scenes") ? J.Strings(s, "scenes").ToArray() : null;
                        bgMode = J.S(s, "bg", bgMode);
                        narrPage = 0; narrShown = 0; narrHold = 0; narrWait = true;
                        sceneName = ""; sceneT = 0;
                        GameInput.Eat();
                        while (narrWait) yield return null;
                        narr = null; narrScenes = null; sceneName = "";
                        break;
                    case "text":
                        bool wait = true;
                        DialogueSystem.I.Say(J.S(s, "speaker"), J.S(s, "portrait"), J.S(s, "voice", "mid"), J.Strings(s, "lines"), () => wait = false);
                        while (wait) yield return null;
                        break;
                    case "dialogue":
                        bool w2 = true;
                        DialogueSystem.I.Play(J.S(s, "id"), () => w2 = false);
                        while (w2) yield return null;
                        break;
                    case "wait": yield return new WaitForSecondsRealtime(J.F(s, "s", 1)); break;
                    case "fade":
                        bool fw = true;
                        if (J.F(s, "to", 1) > 0.5f) UIManager.I.FadeOut(J.F(s, "s", 0.6f), () => fw = false);
                        else UIManager.I.FadeIn(J.F(s, "s", 0.6f), () => fw = false);
                        while (fw) yield return null;
                        break;
                    case "flash": flashT = J.F(s, "s", 0.4f); flashC = J.S(s, "c") == "gold" ? Pal.Or : J.S(s, "c") == "red" ? Pal.Garance : Pal.Blanc; break;
                    case "shake": CameraController.I.Shake(J.F(s, "s", 0.5f), J.F(s, "m", 0.12f)); break;
                    case "music": AudioManager.I.PlayMusic(J.S(s, "v"), J.F(s, "s", 1f)); break;
                    case "sfx": AudioManager.I.Sfx(J.S(s, "v")); break;
                    case "actions": Game.I.RunActions(J.Strings(s, "a")); break;
                    case "flag": Game.I.Set(J.S(s, "v")); break;
                    case "bg": bgMode = J.S(s, "v"); break;
                    case "tint": tint = J.S(s, "v") == "night" ? new Color(0.1f, 0.1f, 0.35f, 0.35f) : J.S(s, "v") == "gold" ? new Color(0.9f, 0.7f, 0.2f, 0.2f) : new Color(0, 0, 0, 0); break;
                    case "room":
                        Game.I.EnsurePlayer();
                        PlayerController.I.gameObject.SetActive(true);
                        WorldManager.I.LoadRoom(J.S(s, "id"), new Vector2(J.F(s, "x", -1), J.F(s, "y", -1)), false);
                        break;
                    case "anim":
                        if (WorldManager.I.boss != null) WorldManager.I.boss.anim.Play(J.S(s, "v"), true);
                        break;
                    case "title": titleCard = J.S(s, "v"); titleT = J.F(s, "s", 2.5f); yield return new WaitForSecondsRealtime(titleT); titleCard = ""; break;
                    case "credits":
                        credits = J.Strings(s, "lines");
                        creditsY = Gfx.H + 10;
                        GameInput.Eat();
                        while (creditsY > -credits.Count * 16 - 40)
                        {
                            creditsY -= Time.unscaledDeltaTime * (GameInput.Move.y < -0.5f || GameInput.Confirm ? 90f : 22f);
                            yield return null;
                        }
                        credits = null; creditsY = -1;
                        break;
                }
            }
            bgMode = "";
            tint = new Color(0, 0, 0, 0);
            Active = false;
            if (Game.I.State == GameState.Cutscene) Game.I.SetState(prev);
            if (done != null) done();
        }

        /// <summary>Durée d'affichage d'une ligne avant de passer seule à la suivante.</summary>
        static float HoldTime(int chars) { return Mathf.Clamp(1.6f + chars * 0.035f, 2f, 4.5f); }

        string SceneFor(int page)
        {
            if (narrScenes == null || narrScenes.Length == 0) return "";
            return narrScenes[Mathf.Clamp(page, 0, narrScenes.Length - 1)];
        }

        void Update()
        {
            if (flashT > 0) flashT -= Time.unscaledDeltaTime;
            if (narr == null || !narrWait) return;
            float dt = Time.unscaledDeltaTime;
            string sc = SceneFor(narrPage);
            if (sc != sceneName) { sceneName = sc; sceneT = 0; }
            sceneT += dt;
            string pg = narr[narrPage];
            int total = Gfx.Count(pg);
            if (narrShown < total)
            {
                float b = narrShown;
                narrShown += dt * 32f;
                if ((int)b != (int)narrShown && (int)narrShown % 3 == 0) AudioManager.I.Blip("old");
                if (GameInput.Confirm || GameInput.Attack) narrShown = total;
                narrHold = 0;
            }
            else
            {
                // la présentation avance seule ; une touche fait passer plus vite à la ligne suivante
                narrHold += dt;
                if (GameInput.Confirm || GameInput.Attack || narrHold >= HoldTime(total))
                {
                    narrPage++; narrShown = 0; narrHold = 0;
                    if (narrPage >= narr.Length) narrWait = false;
                }
            }
            if (GameInput.Menu && narr != null) narrWait = false;   // passer
        }

        public void Draw()
        {
            if (tint.a > 0) Gfx.Rect(0, 0, Gfx.W, Gfx.H, tint);
            if (narr != null && narrWait)
            {
                DrawBg();
                string pg = narr[Mathf.Min(narrPage, narr.Length - 1)];
                bool hasScene = sceneName != "";
                int textY;
                if (hasScene)
                {
                    // vignette animée au-dessus du texte
                    int vx = (Gfx.W - Vignettes.W) / 2, vy = 44;
                    Gfx.Rect(vx - 4, vy - 4, Vignettes.W + 8, Vignettes.H + 8, Pal.A(Pal.Or, 0.85f));
                    Gfx.Rect(vx - 2, vy - 2, Vignettes.W + 4, Vignettes.H + 4, Pal.Nuit);
                    GUI.BeginGroup(new Rect(vx, vy, Vignettes.W, Vignettes.H));
                    try { Vignettes.Draw(sceneName, sceneT); }
                    finally { GUI.EndGroup(); }
                    float fadeIn = 1f - Mathf.Clamp01(sceneT / 0.6f);   // nouvelle scène : fondu depuis le noir
                    if (fadeIn > 0) Gfx.Rect(vx, vy, Vignettes.W, Vignettes.H, Pal.A(Pal.Nuit, fadeIn));
                    textY = vy + Vignettes.H + 26;
                }
                else textY = Gfx.H / 2;
                var lines = Gfx.Wrap(pg, 440);
                int y = textY - lines.Count * 9;
                int rem = (int)narrShown;
                foreach (var l in lines)
                {
                    int cnt = Gfx.Count(l);
                    int w = Gfx.Width(l);
                    Gfx.Text(l, Gfx.W / 2 - w / 2, y, Pal.Blanc, "font_main", true, Mathf.Min(rem, cnt));
                    rem -= cnt; y += 18;
                    if (rem <= 0) break;
                }
                // petite barre qui montre le temps restant avant la ligne suivante
                if ((int)narrShown >= Gfx.Count(pg))
                {
                    float k = Mathf.Clamp01(narrHold / HoldTime(Gfx.Count(pg)));
                    Gfx.Rect(Gfx.W / 2 - 20, y + 8, 40, 2, Pal.A(Pal.Pierre, 0.5f));
                    Gfx.Rect(Gfx.W / 2 - 20, y + 8, Mathf.Round(40 * k), 2, Pal.A(Pal.Or, 0.9f));
                }
                Gfx.Text((narrPage + 1) + " / " + narr.Length, 8, Gfx.H - 16, Pal.A(Pal.Pierre, 0.8f), "font_small", false);
                Gfx.TextRight("Entrée : suivant · Échap : passer", Gfx.W - 8, Gfx.H - 16, Pal.A(Pal.Pierre, 0.8f), "font_small", false);
            }
            if (titleCard != "")
            {
                Gfx.Rect(0, Gfx.H / 2 - 28, Gfx.W, 56, Pal.A(Pal.Nuit, 0.75f));
                Gfx.TextCenter(titleCard, Gfx.W / 2, Gfx.H / 2 - 12, Pal.Or, "font_big", true);
            }
            if (credits != null)
            {
                Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.Nuit);
                DrawBg();
                float y = creditsY;
                foreach (var l in credits)
                {
                    bool head = l.StartsWith("#");
                    string s = head ? l.Substring(1) : l;
                    if (y > -20 && y < Gfx.H)
                        Gfx.TextCenter(s, Gfx.W / 2, y, head ? Pal.Or : Pal.Blanc, head ? "font_big" : "font_main", true);
                    y += head ? 28 : 16;
                }
            }
            if (flashT > 0) Gfx.Rect(0, 0, Gfx.W, Gfx.H, Pal.A(flashC, Mathf.Clamp01(flashT * 2.5f)));
        }

        void DrawBg()
        {
            if (bgMode == "") return;
            Gfx.Rect(0, 0, Gfx.W, Gfx.H, bgMode == "dawn" ? (Color)Pal.C[1] : Pal.Nuit);
            // ciel étoilé et motifs tifinagh qui défilent
            var rnd = new System.Random(7);
            for (int i = 0; i < 90; i++)
            {
                int x = rnd.Next(Gfx.W), y = rnd.Next(Gfx.H);
                bool on = (Mathf.FloorToInt(Time.unscaledTime * 2 + i) % 7) != 0;
                if (on) Gfx.Rect(x, y, 1, 1, i % 9 == 0 ? Pal.Or : Pal.Ciel);
            }
            if (bgMode == "tifinagh" || bgMode == "dawn")
            {
                string row = "ⵣ ⴰ ⵔ ⵉ ⵎ ⵏ ⵡ ⵢ ⵍ ⴽ ⴳ ⵙ ⵣ ⴰ ⵔ ⵉ ⵎ ⵏ ⵡ ⵢ ⵍ ⴽ ⴳ ⵙ ⵣ ⴰ ⵔ ⵉ ⵎ ⵏ ⵡ ⵢ";
                float off = (Time.unscaledTime * 12) % 32;
                Gfx.Text(row, -off, 14, Pal.A(Pal.Indigo, 0.9f), "font_tifinagh", false);
                Gfx.Text(row, off - 32, Gfx.H - 36, Pal.A(Pal.Indigo, 0.9f), "font_tifinagh", false);
            }
            // lune (Tiziri)
            Gfx.Rect(Gfx.W - 90, 40, 26, 26, Pal.A(Pal.Blanc, 0.95f));
            Gfx.Rect(Gfx.W - 92, 44, 2, 18, Pal.A(Pal.Blanc, 0.95f));
            Gfx.Rect(Gfx.W - 64, 44, 2, 18, Pal.A(Pal.Blanc, 0.95f));
            Gfx.Rect(Gfx.W - 86, 38, 18, 2, Pal.A(Pal.Blanc, 0.95f));
            Gfx.Rect(Gfx.W - 86, 66, 18, 2, Pal.A(Pal.Blanc, 0.95f));
            Gfx.Rect(Gfx.W - 80, 46, 6, 5, Pal.A(Pal.Pierre, 0.5f));
        }
    }
}
