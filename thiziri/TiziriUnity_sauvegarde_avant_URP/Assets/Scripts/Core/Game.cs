// =============================================================================
//  Game.cs — cœur du jeu « Tiziri : Échos du Tamazgha ».
//  Démarre tout seul (aucune scène à préparer) : crée les caméras pixel-perfect
//  640x360, les gestionnaires, et pilote les états (titre, jeu, dialogue, menu,
//  cinématique, game over). Contient aussi le moteur d'actions/conditions utilisé
//  par les dialogues, coffres, puzzles et cinématiques.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Tiziri
{
    public enum GameState { Boot, Title, Playing, Dialogue, Menu, Cutscene, GameOver, Puzzle, Gasba, Shop, Ending }

    public class Game : MonoBehaviour
    {
        public static Game I;
        public GameState State = GameState.Boot;
        public Camera worldCam;
        public RenderTexture rt;
        public readonly HashSet<string> Flags = new HashSet<string>();
        public readonly Dictionary<string, int> Counters = new Dictionary<string, int>();
        public float PlayTime;
        public bool Frozen;            // gèle ennemis et joueur (cinématiques)
        public static bool Playing { get { return I != null && I.State == GameState.Playing && !I.Frozen; } }

        // ------------------------------------------------------------------ démarrage
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("TIZIRI_GAME");
            go.AddComponent<Game>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Physics2D.gravity = Vector2.zero;
            Settings.Load();
            Settings.ApplyDisplay();
            DB.Load();
            SetupCameras();
            gameObject.AddComponent<AudioManager>();
            gameObject.AddComponent<QuestManager>();
            gameObject.AddComponent<Inventory>();
            gameObject.AddComponent<DialogueSystem>();
            gameObject.AddComponent<WorldManager>();
            gameObject.AddComponent<CombatSystem>();
            gameObject.AddComponent<CutsceneManager>();
            gameObject.AddComponent<TifinaghPuzzle>();
            gameObject.AddComponent<GasbaSystem>();
            gameObject.AddComponent<UIManager>();
            // couches : 2 = joueur, 1 = ennemis, 4 = vides/eau (franchissables en tapis volant)
            Physics2D.IgnoreLayerCollision(2, 1, true);
            Physics2D.IgnoreLayerCollision(1, 1, false);
        }

        void Start()
        {
            ToTitle();
        }

        void SetupCameras()
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;   // caméras de la scène par défaut
            rt = new RenderTexture(Gfx.W, Gfx.H, 16, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Point;
            rt.Create();
            var wc = new GameObject("WorldCamera");
            DontDestroyOnLoad(wc);
            worldCam = wc.AddComponent<Camera>();
            worldCam.orthographic = true;
            worldCam.orthographicSize = Gfx.H / 2f / Res.PPU;
            worldCam.clearFlags = CameraClearFlags.SolidColor;
            worldCam.backgroundColor = Pal.Nuit;
            worldCam.targetTexture = rt;
            worldCam.transparencySortMode = TransparencySortMode.CustomAxis;
            worldCam.transparencySortAxis = new Vector3(0, 1, 0);
            worldCam.transform.position = new Vector3(10, 5.5f, -10);
            worldCam.cullingMask = ~0;
            wc.AddComponent<CameraController>();
            wc.AddComponent<AudioListener>();
            // caméra écran : efface simplement l'écran en noir, l'image est dessinée par l'interface
            var sc = new GameObject("ScreenCamera");
            DontDestroyOnLoad(sc);
            var cam = sc.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.depth = -50;
        }

        // ------------------------------------------------------------------ boucle

        void Update()
        {
            GameInput.Update();
            if (State == GameState.Playing) PlayTime += Time.unscaledDeltaTime;
            Time.timeScale = (State == GameState.Dialogue || State == GameState.Menu || State == GameState.Puzzle ||
                              State == GameState.Gasba || State == GameState.Shop) ? 0f : 1f;
            if (State == GameState.Playing && !Frozen)
            {
                if (GameInput.Menu) { GameInput.Eat(); UIManager.I.OpenPause(0); }
                else if (GameInput.Map) { GameInput.Eat(); UIManager.I.OpenPause(4); }
            }
        }

        // ------------------------------------------------------------------ transitions d'état

        public void SetState(GameState s) { State = s; }

        public void ToTitle()
        {
            State = GameState.Title;
            Frozen = false;
            WorldManager.I.Clear();
            if (PlayerController.I != null) PlayerController.I.gameObject.SetActive(false);
            WorldManager.I.LoadRoom("title_bg", new Vector2(10, 6), true);
            AudioManager.I.PlayMusic("title");
            UIManager.I.ShowTitle();
        }

        public void NewGame()
        {
            Flags.Clear(); Counters.Clear(); PlayTime = 0;
            Inventory.I.ResetAll();
            QuestManager.I.ResetAll();
            WorldManager.I.ResetAll();
            UIManager.I.FadeOut(0.6f, () =>
            {
                WorldManager.I.Clear();
                State = GameState.Cutscene;
                CutsceneManager.I.Play("intro", () =>
                {
                    StartPlaying(DB.StartRoom, new Vector2(-1, -1));
                });
            });
        }

        public void StartPlaying(string room, Vector2 pos)
        {
            EnsurePlayer();
            PlayerController.I.gameObject.SetActive(true);
            PlayerController.I.ResetForPlay();
            WorldManager.I.LoadRoom(room, pos, false);
            State = GameState.Playing;
            Frozen = false;
            UIManager.I.FadeIn(0.6f, null);
        }

        public void Continue()
        {
            UIManager.I.FadeOut(0.5f, () =>
            {
                string room; Vector2 pos;
                if (SaveManager.Load(out room, out pos)) StartPlaying(room, pos);
                else StartPlaying(DB.StartRoom, new Vector2(-1, -1));
            });
        }

        public void EnsurePlayer()
        {
            if (PlayerController.I != null) return;
            var go = new GameObject("Tiziri");
            go.AddComponent<PlayerController>();
        }

        public void GameOver()
        {
            State = GameState.GameOver;
            AudioManager.I.PlayMusic("", 1.5f);
            UIManager.I.ShowGameOver();
        }

        public void Respawn()
        {
            UIManager.I.FadeOut(0.5f, () =>
            {
                Inventory.I.money = Mathf.FloorToInt(Inventory.I.money * 0.9f);
                var rp = WorldManager.I.respawnRoom;
                StartPlaying(string.IsNullOrEmpty(rp) ? DB.StartRoom : rp, WorldManager.I.respawnPos);
                Notify(DB.T("revive", "Tiziri se relève !"));
            });
        }

        public void Ending()
        {
            State = GameState.Ending;
            CutsceneManager.I.Play("ending", () => { Set("game_completed"); SaveManager.Save(); ToTitle(); });
        }

        public static void Notify(string msg) { if (UIManager.I != null) UIManager.I.Notify(msg); }

        // ------------------------------------------------------------------ drapeaux et conditions

        public bool Has(string f) { return Flags.Contains(f); }
        public void Set(string f) { if (!string.IsNullOrEmpty(f)) Flags.Add(f); }
        public void Unset(string f) { Flags.Remove(f); }
        public int Counter(string k) { int v; return Counters.TryGetValue(k, out v) ? v : 0; }
        public void AddCounter(string k, int n) { Counters[k] = Counter(k) + n; }

        /// <summary>
        /// Évalue une condition : liste séparée par des virgules (toutes vraies).
        /// Formes : drapeau, !drapeau, has:objet, !has:objet, quest:id:active|done|none,
        /// money>=N, relics>=N, cleared, counter:clé>=N
        /// </summary>
        public bool Check(string cond)
        {
            if (string.IsNullOrEmpty(cond)) return true;
            foreach (var raw in cond.Split(','))
            {
                var c = raw.Trim();
                if (c.Length == 0) continue;
                bool neg = c[0] == '!';
                if (neg) c = c.Substring(1);
                bool ok;
                if (c.StartsWith("has:")) ok = Inventory.I.Count(c.Substring(4)) > 0;
                else if (c.StartsWith("quest:"))
                {
                    var p = c.Split(':');
                    ok = p.Length >= 3 && QuestManager.I.StateOf(p[1]) == p[2];
                }
                else if (c.StartsWith("money>=")) ok = Inventory.I.money >= ParseInt(c.Substring(7));
                else if (c.StartsWith("relics>=")) ok = Inventory.I.RelicCount() >= ParseInt(c.Substring(8));
                else if (c.StartsWith("counter:"))
                {
                    var p = c.Substring(8).Split(new[] { ">=" }, StringSplitOptions.None);
                    ok = p.Length == 2 && Counter(p[0]) >= ParseInt(p[1]);
                }
                else if (c == "cleared") ok = WorldManager.I.RoomCleared;
                else ok = Flags.Contains(c);
                if (neg) ok = !ok;
                if (!ok) return false;
            }
            return true;
        }

        static int ParseInt(string s) { int v; int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); return v; }

        /// <summary>
        /// Exécute une liste d'actions (dialogues, coffres, puzzles, cinématiques).
        /// flag:x · unflag:x · give:objet:n · take:objet:n · money:n · quest:start:id · quest:done:id
        /// heal · save · outfit:nom · learn:mélodie · baraka:n · shop · forge · skills · cutscene:id
        /// notify:texte · sfx:nom · music:nom · teleport:salle:x:y · spell:nom · maxhp:n · end
        /// </summary>
        public void RunActions(List<string> actions)
        {
            if (actions == null) return;
            foreach (var a in actions) RunAction(a);
        }

        public void RunAction(string a)
        {
            if (string.IsNullOrEmpty(a)) return;
            var p = a.Split(':');
            string cmd = p[0];
            string a1 = p.Length > 1 ? p[1] : "";
            string a2 = p.Length > 2 ? p[2] : "";
            switch (cmd)
            {
                case "flag": Set(a1); break;
                case "unflag": Unset(a1); break;
                case "give": Inventory.I.Add(a1, a2 == "" ? 1 : ParseInt(a2), true); break;
                case "take": Inventory.I.Remove(a1, a2 == "" ? 1 : ParseInt(a2)); break;
                case "money": Inventory.I.AddMoney(ParseInt(a1)); break;
                case "quest":
                    if (a1 == "start") QuestManager.I.StartQuest(a2);
                    else if (a1 == "done") QuestManager.I.Complete(a2);
                    break;
                case "heal": if (PlayerController.I != null) PlayerController.I.FullHeal(); break;
                case "save": SaveManager.Save(); Notify(DB.T("saved", "Les esprits se souviennent de ton voyage.")); break;
                case "outfit": Inventory.I.UnlockOutfit(a1); break;
                case "learn": Set("melody_" + a1); Notify("Mélodie apprise : " + DB.T("melody_" + a1, a1)); AudioManager.I.Sfx("quest"); break;
                case "baraka": Inventory.I.baraka += ParseInt(a1); Notify("+" + a1 + " baraka (capacités au marabout)"); break;
                case "shop": UIManager.I.OpenShop(a1 == "" ? "merchant" : a1); break;
                case "forge": UIManager.I.OpenForge(); break;
                case "skills": UIManager.I.OpenSkills(); break;
                case "cutscene": CutsceneManager.I.Play(a1, null); break;
                case "notify": Notify(a.Substring(7)); break;
                case "sfx": AudioManager.I.Sfx(a1); break;
                case "music": AudioManager.I.PlayMusic(a1); break;
                case "spell": Inventory.I.UnlockSpell(a1); break;
                case "maxhp": Inventory.I.bonusHearts += ParseInt(a1); if (PlayerController.I != null) PlayerController.I.FullHeal(); break;
                case "teleport":
                    if (p.Length >= 4) WorldManager.I.Transition(a1, new Vector2(ParseInt(a2), ParseInt(p[3])));
                    break;
                case "end": Ending(); break;
                case "reveal": WorldManager.I.RevealSecrets(); break;
                case "talk": DialogueSystem.I.Play(a1, null); break;
                default: Debug.LogWarning("[Tiziri] action inconnue : " + a); break;
            }
        }

        // ------------------------------------------------------------------ dessin

        void OnGUI()
        {
            GameInput.OnGuiEvent(Event.current);
            if (Event.current.type != EventType.Repaint) return;
            SettingsMenu.PreviewRect = new Rect(0, 0, 0, 0);
            Gfx.ComputeScale();
            GUI.matrix = Matrix4x4.identity;
            DrawWorld(new Rect(Gfx.Offset.x, Gfx.Offset.y, Gfx.W * Gfx.ScaleX, Gfx.H * Gfx.ScaleY), true);
            Gfx.Begin();
            GUI.BeginGroup(new Rect(0, 0, Gfx.W, Gfx.H));   // tout ce qui dépasse du cadre 640x360 est coupé
            try
            {
                if (UIManager.I != null) UIManager.I.Draw();
            }
            finally
            {
                GUI.EndGroup();
                Gfx.End();
            }
            // aperçu de luminosité (Paramètres > Affichage), par-dessus l'interface
            var pr = SettingsMenu.PreviewRect;
            if (pr.width > 0)
                DrawWorld(new Rect(Gfx.Offset.x + pr.x * Gfx.ScaleX, Gfx.Offset.y + pr.y * Gfx.ScaleY, pr.width * Gfx.ScaleX, pr.height * Gfx.ScaleY), true);
        }

        Material brightMat;
        bool brightTried;

        /// <summary>Image du monde (RenderTexture 640x360) dessinée dans un rectangle d'écran (pixels), avec la luminosité choisie.</summary>
        void DrawWorld(Rect r, bool fallbackVeil)
        {
            if (rt == null) return;
            int b = Settings.Brightness;
            if (b != 0 && !brightTried)
            {
                brightTried = true;
                var sh = Resources.Load<Shader>("Shaders/TiziriBrightness");
                if (sh == null) sh = Shader.Find("Hidden/Tiziri/Brightness");
                if (sh != null && sh.isSupported) brightMat = new Material(sh);
            }
            if (b != 0 && brightMat != null)
            {
                brightMat.SetFloat("_Gamma", Settings.Gamma);
                Graphics.DrawTexture(r, rt, brightMat);
            }
            else
            {
                GUI.DrawTexture(r, rt);
                // repli sans shader : voile sombre ou clair
                if (fallbackVeil && b < 0) { GUI.color = new Color(0, 0, 0, -b * 0.08f); GUI.DrawTexture(r, Res.White); }
                else if (fallbackVeil && b > 0) { GUI.color = new Color(1, 1, 1, b * 0.035f); GUI.DrawTexture(r, Res.White); }
                GUI.color = Color.white;
            }
        }

        void OnApplicationFocus(bool f) { AudioListener.volume = Settings.EffectiveMaster; }

        public Coroutine Delay(float t, Action a) { return StartCoroutine(DelayCo(t, a)); }
        IEnumerator DelayCo(float t, Action a) { yield return new WaitForSecondsRealtime(t); if (a != null) a(); }
    }
}
