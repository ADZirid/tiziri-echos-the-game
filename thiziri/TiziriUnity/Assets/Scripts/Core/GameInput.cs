// =============================================================================
//  GameInput.cs — couche d'entrée unique. Utilise le NOUVEL Input System de Unity
//  (clavier + manette) quand il est actif ; retombe sur l'ancien Input Manager
//  sinon.
//
//  Clavier : chaque action a deux touches, modifiables dans Paramètres > Commandes
//  et mémorisées (PlayerPrefs). Les touches sont repérées par leur POSITION
//  physique : « W » désigne la touche Z d'un clavier AZERTY, et l'écran des
//  commandes affiche le nom réel de la touche selon la disposition du clavier.
//  Toujours actifs, quoi qu'on remappe : Échap (menu / retour), Entrée (valider),
//  flèches (naviguer dans les menus), 1-6 (emplacements rapides), F11 (plein écran).
//
//  Manette : stick/croix · X attaque · A interagir · B roulade · Y objet · RB sort
//            LB changer de sort · RT sprint · LT emplacement suivant · Start menu · Select carte
// =============================================================================
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace Tiziri
{
    public enum Act { Up, Down, Left, Right, Attack, Dash, Sprint, Interact, Item, Spell, SpellCycle, SlotNext, Menu, Map }

    public static class GameInput
    {
        public static Vector2 Move;
        public static bool Attack, Interact, Dash, Sprint, Item, Spell, SpellCycle, Menu, Pause, Confirm, Cancel, Map, SlotNext, SlotPrev;
        // Menu = Échap (quitter le jeu, avec confirmation) ; Pause = Tab (ouvrir/fermer le menu pause).
        public static bool NavUp, NavDown, NavLeft, NavRight;
        public static int SlotKey = -1;
        public static bool AnyKey;
        public static bool Click, MouseHeld;
        public static Vector2 MouseUI;
        public static bool UsingGamepad;
        public static bool ClearKey;   // Suppr / Retour arrière (effacer une touche dans l'écran des commandes)

        static Vector2 lastNav;
        static float navTimer;

        // Appuis très brefs (tap de pavé tactile, touche effleurée) : l'appui et le relâchement
        // peuvent tomber entre deux images et échapper à la lecture d'état. Les événements de
        // fenêtre (IMGUI) les rattrapent ; ils ne comptent que si la lecture normale les a manqués.
        static bool qClick, qConfirm;
        static Vector2 qNav;
        static bool clickSeenThisFrame, navSeenThisFrame, confirmSeenThisFrame;

        /// <summary>Appelé depuis OnGUI pour chaque événement de fenêtre.</summary>
        public static void OnGuiEvent(Event e)
        {
            if (e == null || Capturing) return;
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (!clickSeenThisFrame && !MouseButtonHeld()) qClick = true;
            }
            else if (e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
            {
                switch (e.keyCode)
                {
                    case KeyCode.UpArrow: if (!navSeenThisFrame && !ArrowHeld()) qNav.y = 1; break;
                    case KeyCode.DownArrow: if (!navSeenThisFrame && !ArrowHeld()) qNav.y = -1; break;
                    case KeyCode.LeftArrow: if (!navSeenThisFrame && !ArrowHeld()) qNav.x = -1; break;
                    case KeyCode.RightArrow: if (!navSeenThisFrame && !ArrowHeld()) qNav.x = 1; break;
                    case KeyCode.Return:
                    case KeyCode.KeypadEnter: if (!confirmSeenThisFrame) qConfirm = true; break;
                }
            }
        }

        static bool MouseButtonHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var ms = Mouse.current; return ms != null && ms.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        static bool ArrowHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed);
#else
            return Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);
#endif
        }

        // ------------------------------------------------------------------ touches
        public const int ActCount = 14;
        public static readonly string[] ActNames = {
            "Haut", "Bas", "Gauche", "Droite", "Attaque", "Roulade", "Sprint", "Interagir",
            "Objet rapide", "Sort", "Sort suivant", "Objet suivant", "Menu", "Carte" };

        // Noms de touches = noms de l'énumération UnityEngine.InputSystem.Key (position physique, disposition US).
        static readonly string[,] Defaults = {
            { "W", "UpArrow" }, { "S", "DownArrow" }, { "A", "LeftArrow" }, { "D", "RightArrow" },
            { "J", "Space" }, { "K", "LeftCtrl" }, { "LeftShift", "RightShift" }, { "E", "" },
            { "F", "" }, { "R", "" }, { "T", "" }, { "C", "" }, { "Tab", "" }, { "M", "" } };

        static readonly string[,] binds = new string[ActCount, 2];
        public static bool Capturing;   // vrai pendant qu'on attend une nouvelle touche

#if ENABLE_INPUT_SYSTEM
        static readonly KeyControl[,] ctl = new KeyControl[ActCount, 2];
        static Keyboard ctlKeyboard;
#endif
#if ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
        // Filet de sécurité : certaines frappes (clavier virtuel, bureau à distance, outils
        // d'accessibilité) n'atteignent que l'ancien gestionnaire d'entrées. On lit donc les deux.
        static readonly KeyCode[,] legacy = new KeyCode[ActCount, 2];

        static KeyCode ToKeyCode(int a, int s)
        {
            string key = binds[a, s];
            if (string.IsNullOrEmpty(key)) return KeyCode.None;
            // l'ancien système suit la disposition : on passe par la lettre réellement imprimée
            var c = ctl[a, s];
            if (c != null && !string.IsNullOrEmpty(c.displayName) && c.displayName.Length == 1 && char.IsLetter(c.displayName[0]))
            {
                KeyCode lk;
                if (System.Enum.TryParse(c.displayName.ToUpperInvariant(), out lk)) return lk;
            }
            switch (key)
            {
                case "LeftCtrl": return KeyCode.LeftControl;
                case "RightCtrl": return KeyCode.RightControl;
                case "Enter": return KeyCode.Return;
                case "NumpadEnter": return KeyCode.KeypadEnter;
                case "Backquote": return KeyCode.BackQuote;
                case "LeftMeta": return KeyCode.LeftWindows;
                case "RightMeta": return KeyCode.RightWindows;
            }
            if (key.StartsWith("Digit") && key.Length == 6) return KeyCode.Alpha0 + (key[5] - '0');
            if (key.StartsWith("Numpad") && key.Length == 7 && char.IsDigit(key[6])) return KeyCode.Keypad0 + (key[6] - '0');
            KeyCode k;
            return System.Enum.TryParse(key, out k) ? k : KeyCode.None;
        }

        static bool LHeld(Act a) { var k0 = legacy[(int)a, 0]; var k1 = legacy[(int)a, 1]; return (k0 != KeyCode.None && Input.GetKey(k0)) || (k1 != KeyCode.None && Input.GetKey(k1)); }
        static bool LDown(Act a) { var k0 = legacy[(int)a, 0]; var k1 = legacy[(int)a, 1]; return (k0 != KeyCode.None && Input.GetKeyDown(k0)) || (k1 != KeyCode.None && Input.GetKeyDown(k1)); }
#endif

        public static void LoadBindings()
        {
            for (int a = 0; a < ActCount; a++)
                for (int s = 0; s < 2; s++)
                    binds[a, s] = PlayerPrefs.GetString("tiziri_key_" + a + "_" + s, DefaultKey(a, s));
            RefreshControls();
        }

        public static void SaveBindings()
        {
            for (int a = 0; a < ActCount; a++)
                for (int s = 0; s < 2; s++)
                    PlayerPrefs.SetString("tiziri_key_" + a + "_" + s, binds[a, s] ?? "");
            PlayerPrefs.Save();
        }

        public static void ResetBindings()
        {
            for (int a = 0; a < ActCount; a++)
                for (int s = 0; s < 2; s++)
                    binds[a, s] = DefaultKey(a, s);
            SaveBindings();
            RefreshControls();
        }

        /// <summary>
        /// Touche par défaut. Le déplacement est positionnel (ZQSD en AZERTY = WASD en QWERTY) ;
        /// pour les autres actions, une lettre désigne la touche qui PORTE cette lettre sur le
        /// clavier du joueur (sinon « Carte : M » tomberait sur la virgule d'un clavier AZERTY).
        /// </summary>
        static string DefaultKey(int a, int s)
        {
            string d = Defaults[a, s];
            if (a < (int)Act.Attack || d.Length != 1 || !char.IsLetter(d[0])) return d;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
                foreach (var c in kb.allKeys)
                    if (c != null && string.Equals(c.displayName, d, System.StringComparison.OrdinalIgnoreCase))
                        return c.keyCode.ToString();
#endif
            return d;
        }

        public static string GetBind(int act, int slot) { return binds[act, slot] ?? ""; }

        /// <summary>Affecte une touche ; si elle servait déjà ailleurs, elle y est retirée. Retourne l'action dépossédée (ou -1).</summary>
        public static int SetBind(int act, int slot, string key)
        {
            int stolen = -1;
            if (!string.IsNullOrEmpty(key))
                for (int a = 0; a < ActCount; a++)
                    for (int s = 0; s < 2; s++)
                        if ((a != act || s != slot) && binds[a, s] == key) { binds[a, s] = ""; if (a != act) stolen = a; }
            binds[act, slot] = key ?? "";
            SaveBindings();
            RefreshControls();
            return stolen;
        }

        /// <summary>Nom affiché d'une touche, selon la disposition réelle du clavier (AZERTY → « Z » pour W).</summary>
        public static string KeyLabel(string key)
        {
            if (string.IsNullOrEmpty(key)) return "—";
            string n = null;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            Key k;
            if (kb != null && System.Enum.TryParse(key, out k) && k != Key.None)
            {
                var c = kb[k];
                if (c != null) n = c.displayName;
            }
#endif
            if (string.IsNullOrEmpty(n)) n = key;
            switch (key)
            {
                case "UpArrow": return "Flèche ↑";
                case "DownArrow": return "Flèche ↓";
                case "LeftArrow": return "Flèche ←";
                case "RightArrow": return "Flèche →";
                case "Space": return "Espace";
                case "LeftShift": return "Maj G";
                case "RightShift": return "Maj D";
                case "LeftCtrl": return "Ctrl G";
                case "RightCtrl": return "Ctrl D";
                case "LeftAlt": return "Alt";
                case "RightAlt": return "Alt Gr";
                case "Tab": return "Tab";
                case "Enter": return "Entrée";
                case "Backspace": return "Retour arr.";
            }
            return n.Length == 1 ? n.ToUpperInvariant() : n;
        }

        static void RefreshControls()
        {
#if ENABLE_INPUT_SYSTEM
            ctlKeyboard = Keyboard.current;
            for (int a = 0; a < ActCount; a++)
                for (int s = 0; s < 2; s++)
                {
                    ctl[a, s] = null;
                    Key k;
                    if (ctlKeyboard != null && !string.IsNullOrEmpty(binds[a, s]) && System.Enum.TryParse(binds[a, s], out k) && k != Key.None)
                        ctl[a, s] = ctlKeyboard[k];
                }
#endif
#if ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            for (int a = 0; a < ActCount; a++)
                for (int s = 0; s < 2; s++)
                    legacy[a, s] = ToKeyCode(a, s);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static bool Held(Act a) { var c0 = ctl[(int)a, 0]; var c1 = ctl[(int)a, 1]; return (c0 != null && c0.isPressed) || (c1 != null && c1.isPressed); }
        static bool Down(Act a) { var c0 = ctl[(int)a, 0]; var c1 = ctl[(int)a, 1]; return (c0 != null && c0.wasPressedThisFrame) || (c1 != null && c1.wasPressedThisFrame); }
#endif

        /// <summary>Pendant une capture : nom de la touche enfoncée à cette frame, "" pour Échap (annuler), null sinon.</summary>
        public static string CaptureKey()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return null;
            if (kb.escapeKey.wasPressedThisFrame) return "";
            foreach (var c in kb.allKeys)
            {
                if (c == null || !c.wasPressedThisFrame) continue;
                var k = c.keyCode;
                if (k == Key.None || k == Key.Escape || k == Key.F11 || k == Key.LeftWindows || k == Key.RightWindows) continue;
                if (k >= Key.Digit1 && k <= Key.Digit6) continue;   // réservées aux emplacements rapides
                return k.ToString();
            }
#endif
            return null;
        }

        // ------------------------------------------------------------------ lecture

        public static void Update()
        {
            Vector2 mv = Vector2.zero;
            bool atk = false, inter = false, dash = false, sprint = false, item = false, spell = false, cyc = false,
                 menu = false, pause = false, conf = false, canc = false, map = false, sn = false, sp = false, any = false, clr = false;
            bool navU = false, navD = false, navL = false, navR = false;
            SlotKey = -1;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != ctlKeyboard) RefreshControls();   // clavier branché / débranché
            if (kb != null && !Capturing)
            {
                if (Held(Act.Up)) mv.y += 1;
                if (Held(Act.Down)) mv.y -= 1;
                if (Held(Act.Left)) mv.x -= 1;
                if (Held(Act.Right)) mv.x += 1;
                navU = kb.upArrowKey.isPressed; navD = kb.downArrowKey.isPressed;
                navL = kb.leftArrowKey.isPressed; navR = kb.rightArrowKey.isPressed;
                atk = Down(Act.Attack);
                dash = Down(Act.Dash);
                sprint = Held(Act.Sprint);
                inter = Down(Act.Interact);
                item = Down(Act.Item);
                spell = Down(Act.Spell);
                cyc = Down(Act.SpellCycle);
                menu = kb.escapeKey.wasPressedThisFrame;   // Échap : quitter le jeu (avec confirmation)
                pause = Down(Act.Menu);                    // Tab (rebindable) : menu pause
                conf = inter || atk || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                canc = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame || dash;
                clr = kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                map = Down(Act.Map);
                sn = Down(Act.SlotNext);
                if (kb.digit1Key.wasPressedThisFrame) SlotKey = 0;
                if (kb.digit2Key.wasPressedThisFrame) SlotKey = 1;
                if (kb.digit3Key.wasPressedThisFrame) SlotKey = 2;
                if (kb.digit4Key.wasPressedThisFrame) SlotKey = 3;
                if (kb.digit5Key.wasPressedThisFrame) SlotKey = 4;
                if (kb.digit6Key.wasPressedThisFrame) SlotKey = 5;
                if (kb.f11Key.wasPressedThisFrame) Settings.ToggleFullscreen();
                any = kb.anyKey.wasPressedThisFrame;
                if (any) UsingGamepad = false;
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!Capturing)
            {
                Vector2 lv = Vector2.zero;
                if (LHeld(Act.Up)) lv.y += 1;
                if (LHeld(Act.Down)) lv.y -= 1;
                if (LHeld(Act.Left)) lv.x -= 1;
                if (LHeld(Act.Right)) lv.x += 1;
                if (mv == Vector2.zero) mv = lv;
                navU |= Input.GetKey(KeyCode.UpArrow); navD |= Input.GetKey(KeyCode.DownArrow);
                navL |= Input.GetKey(KeyCode.LeftArrow); navR |= Input.GetKey(KeyCode.RightArrow);
                bool lAtk = LDown(Act.Attack), lInter = LDown(Act.Interact), lDash = LDown(Act.Dash);
                atk |= lAtk; inter |= lInter; dash |= lDash;
                sprint |= LHeld(Act.Sprint);
                item |= LDown(Act.Item); spell |= LDown(Act.Spell); cyc |= LDown(Act.SpellCycle);
                bool esc = Input.GetKeyDown(KeyCode.Escape), bks = Input.GetKeyDown(KeyCode.Backspace);
                menu |= esc;
                pause |= LDown(Act.Menu);
                conf |= lAtk || lInter || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                canc |= esc || bks || lDash;
                clr |= Input.GetKeyDown(KeyCode.Delete) || bks;
                map |= LDown(Act.Map);
                sn |= LDown(Act.SlotNext);
                for (int k = 0; k < 6; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) SlotKey = k;
                if (Input.GetKeyDown(KeyCode.F11) && !(kb != null && kb.f11Key.wasPressedThisFrame)) Settings.ToggleFullscreen();
                bool lany = Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);
                if (lany && !any) UsingGamepad = false;
                any |= lany;
            }
#endif
            var gp = Gamepad.current;
            if (gp != null && !Capturing)
            {
                Vector2 st = gp.leftStick.ReadValue();
                if (st.magnitude < 0.25f) st = Vector2.zero;
                st += gp.dpad.ReadValue();
                if (st != Vector2.zero) { mv = st; UsingGamepad = true; }
                atk |= gp.buttonWest.wasPressedThisFrame;
                inter |= gp.buttonSouth.wasPressedThisFrame;
                conf |= gp.buttonSouth.wasPressedThisFrame;
                dash |= gp.buttonEast.wasPressedThisFrame;
                canc |= gp.buttonEast.wasPressedThisFrame;
                item |= gp.buttonNorth.wasPressedThisFrame;
                spell |= gp.rightShoulder.wasPressedThisFrame;
                cyc |= gp.leftShoulder.wasPressedThisFrame;
                sprint |= gp.leftStickButton.isPressed || gp.rightTrigger.ReadValue() > 0.5f;
                sn |= gp.leftTrigger.wasPressedThisFrame;
                pause |= gp.startButton.wasPressedThisFrame;   // Start : menu pause (Échap manette = annuler)
                map |= gp.selectButton.wasPressedThisFrame;
                bool gany = gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame;
                if (gany) UsingGamepad = true;
                any |= gany;
            }
#else
            if (!Capturing)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) mv.y += 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) mv.y -= 1;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) mv.x -= 1;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) mv.x += 1;
                atk = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Space);
                dash = Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.LeftControl);
                sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                inter = Input.GetKeyDown(KeyCode.E);
                item = Input.GetKeyDown(KeyCode.F);
                spell = Input.GetKeyDown(KeyCode.R);
                cyc = Input.GetKeyDown(KeyCode.T);
                menu = Input.GetKeyDown(KeyCode.Escape);
                pause = Input.GetKeyDown(KeyCode.Tab);
                conf = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J);
                canc = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.K);
                clr = Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace);
                map = Input.GetKeyDown(KeyCode.M);
                sn = Input.GetKeyDown(KeyCode.C);
                for (int k = 0; k < 6; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + k)) SlotKey = k;
                if (Input.GetKeyDown(KeyCode.F11)) Settings.ToggleFullscreen();
                any = Input.anyKeyDown;
            }
#endif
            Vector2 mpos = Vector2.zero; bool click = false, held = false;
#if ENABLE_INPUT_SYSTEM
            var ms = Mouse.current;
            if (ms != null) { mpos = ms.position.ReadValue(); click = ms.leftButton.wasPressedThisFrame; held = ms.leftButton.isPressed; }
#if ENABLE_LEGACY_INPUT_MANAGER
            // même filet de sécurité que pour le clavier (pavé tactile, bureau à distance, clics simulés)
            // la position reste celle de l'Input System (exacte avec la mise à l'échelle de Windows) ;
            // l'ancien gestionnaire sert seulement de secours pour le clic et s'il n'y a pas de souris
            if (ms == null) mpos = Input.mousePosition;
            click |= Input.GetMouseButtonDown(0);
            held |= Input.GetMouseButton(0);
#endif
#else
            mpos = Input.mousePosition; click = Input.GetMouseButtonDown(0); held = Input.GetMouseButton(0);
#endif
            if (qClick && !Capturing) click = true;
            if (qConfirm && !Capturing) conf = true;
            clickSeenThisFrame = click; confirmSeenThisFrame = conf;
            qClick = false; qConfirm = false;
            Click = click && !Capturing; MouseHeld = held && !Capturing;
            MouseUI = new Vector2((mpos.x - Gfx.Offset.x) / Mathf.Max(0.01f, Gfx.ScaleX), (Screen.height - mpos.y - Gfx.Offset.y) / Mathf.Max(0.01f, Gfx.ScaleY));
            if (mv.sqrMagnitude > 1f) mv.Normalize();
            Move = mv;
            Attack = atk; Interact = inter; Dash = dash; Sprint = sprint; Item = item; Spell = spell; SpellCycle = cyc;
            Menu = menu; Pause = pause; Confirm = conf; Cancel = canc; Map = map; SlotNext = sn; SlotPrev = sp; AnyKey = any; ClearKey = clr;

            // navigation de menus avec répétition (déplacement + flèches, toujours actives)
            Vector2 nav = new Vector2(Mathf.Abs(mv.x) > 0.5f ? Mathf.Sign(mv.x) : 0, Mathf.Abs(mv.y) > 0.5f ? Mathf.Sign(mv.y) : 0);
            if (navU) nav.y = 1; else if (navD) nav.y = -1;
            if (navL) nav.x = -1; else if (navR) nav.x = 1;
            NavUp = NavDown = NavLeft = NavRight = false;
            bool fire = false;
            if (nav != lastNav) { fire = nav != Vector2.zero; navTimer = 0.38f; }
            else if (nav != Vector2.zero)
            {
                navTimer -= Time.unscaledDeltaTime;
                if (navTimer <= 0) { fire = true; navTimer = 0.11f; }
            }
            if (fire)
            {
                if (nav.y > 0) NavUp = true; else if (nav.y < 0) NavDown = true;
                if (nav.x < 0) NavLeft = true; else if (nav.x > 0) NavRight = true;
            }
            else if (qNav != Vector2.zero && !Capturing)
            {
                // appui bref rattrapé par l'événement de fenêtre
                if (qNav.y > 0) NavUp = true; else if (qNav.y < 0) NavDown = true;
                if (qNav.x < 0) NavLeft = true; else if (qNav.x > 0) NavRight = true;
            }
            navSeenThisFrame = fire;
            qNav = Vector2.zero;
            lastNav = nav;
        }

        /// <summary>Consomme les actions ponctuelles (après une ouverture de menu par ex.).</summary>
        public static void Eat()
        {
            Attack = Interact = Dash = Item = Spell = SpellCycle = Menu = Pause = Confirm = Cancel = Map = SlotNext = SlotPrev = Click = ClearKey = false;
            NavUp = NavDown = NavLeft = NavRight = false;
            SlotKey = -1;
        }
    }
}
