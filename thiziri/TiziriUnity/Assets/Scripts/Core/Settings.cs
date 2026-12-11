// =============================================================================
//  Settings.cs — réglages du joueur, mémorisés dans PlayerPrefs (indépendants
//  de la sauvegarde de partie) : son, affichage, luminosité. Les touches sont
//  gérées par GameInput (même mécanisme de mémorisation).
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    public static class Settings
    {
        // --- son (0..1)
        public static float Master = 1f, Music = 0.6f, Sfx = 0.8f, Voice = 0.7f, Ambient = 0.6f;
        public static bool MuteUnfocused = false;

        // --- affichage
        public static bool Fullscreen = false;
        /// <summary>0 = Remplir (garde les proportions), 1 = Pixels nets (échelle entière), 2 = Étirer.</summary>
        public static int ScaleMode = 0;
        /// <summary>-5..+5 ; 0 = neutre.</summary>
        public static int Brightness = 0;
        public static bool ScreenShake = true;
        public static bool VSync = true;
        public static bool SmoothCamera = true;
        /// <summary>Cycle jour/nuit de l'Ahaggar (désactivé : toujours le jour, les Kel Essuf restent visibles).</summary>
        public static bool DayNight = true;
        /// <summary>Animations de l'interface (cœur qui bat, gouttes de mana, cadres en fondu).</summary>
        public static bool UIMotion = true;
        public static int Zoom = 0;               // 0 proche (320x180), 1 moyen (384x216), 2 large (480x270)   // défilement au pixel d'écran (sinon par pas d'un pixel du monde)

        public static readonly string[] ScaleNames = { "Remplir l'écran", "Pixels nets (entier)", "Étirer" };

        /// <summary>Exposant appliqué aux couleurs du monde : &gt;1 éclaircit les tons moyens.</summary>
        public static float Gamma { get { return Mathf.Pow(1.14f, Brightness); } }

        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetFloat("tiziri_master", 1f);
            Music = PlayerPrefs.GetFloat("tiziri_music", 0.6f);
            Sfx = PlayerPrefs.GetFloat("tiziri_sfx", 0.8f);
            Voice = PlayerPrefs.GetFloat("tiziri_voice", 0.7f);
            Ambient = PlayerPrefs.GetFloat("tiziri_ambient", 0.6f);
            MuteUnfocused = PlayerPrefs.GetInt("tiziri_mute_unfocused", 0) == 1;
            Fullscreen = PlayerPrefs.GetInt("tiziri_fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            ScaleMode = Mathf.Clamp(PlayerPrefs.GetInt("tiziri_scale", 0), 0, 2);
            Brightness = Mathf.Clamp(PlayerPrefs.GetInt("tiziri_brightness", 0), -5, 5);
            ScreenShake = PlayerPrefs.GetInt("tiziri_shake", 1) == 1;
            VSync = PlayerPrefs.GetInt("tiziri_vsync", 1) == 1;
            SmoothCamera = PlayerPrefs.GetInt("tiziri_smoothcam", 1) == 1;
            Zoom = Mathf.Clamp(PlayerPrefs.GetInt("tiziri_zoom", 0), 0, 2);
            DayNight = PlayerPrefs.GetInt("tiziri_daynight", 1) == 1;
            UIMotion = PlayerPrefs.GetInt("tiziri_uimotion", 1) == 1;
            GameInput.LoadBindings();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("tiziri_master", Master);
            PlayerPrefs.SetFloat("tiziri_music", Music);
            PlayerPrefs.SetFloat("tiziri_sfx", Sfx);
            PlayerPrefs.SetFloat("tiziri_voice", Voice);
            PlayerPrefs.SetFloat("tiziri_ambient", Ambient);
            PlayerPrefs.SetInt("tiziri_mute_unfocused", MuteUnfocused ? 1 : 0);
            PlayerPrefs.SetInt("tiziri_fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("tiziri_scale", ScaleMode);
            PlayerPrefs.SetInt("tiziri_brightness", Brightness);
            PlayerPrefs.SetInt("tiziri_shake", ScreenShake ? 1 : 0);
            PlayerPrefs.SetInt("tiziri_vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("tiziri_smoothcam", SmoothCamera ? 1 : 0);
            PlayerPrefs.SetInt("tiziri_zoom", Zoom);
            PlayerPrefs.SetInt("tiziri_daynight", DayNight ? 1 : 0);
            PlayerPrefs.SetInt("tiziri_uimotion", UIMotion ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Volume réellement appliqué (coupé si la fenêtre n'a pas le focus et que l'option est active).</summary>
        public static float EffectiveMaster { get { return (MuteUnfocused && !Application.isFocused) ? 0f : Master; } }

        /// <summary>Applique le mode plein écran / fenêtré et la synchro verticale.</summary>
        public static void ApplyDisplay()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            if (Application.isEditor) return;   // dans l'éditeur, la vue Game gère sa propre taille
            if (Fullscreen)
            {
                int w = Display.main.systemWidth, h = Display.main.systemHeight;
                if (w <= 0 || h <= 0) { w = Screen.currentResolution.width; h = Screen.currentResolution.height; }
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            else if (Screen.fullScreenMode != FullScreenMode.Windowed)
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        public static void ToggleFullscreen()
        {
            Fullscreen = !Fullscreen;
            ApplyDisplay();
            Save();
        }

        public static void ResetAudio() { Master = 1f; Music = 0.6f; Sfx = 0.8f; Voice = 0.7f; Ambient = 0.6f; MuteUnfocused = false; Save(); }
        public static void ResetDisplay() { ScaleMode = 0; Brightness = 0; ScreenShake = true; VSync = true; SmoothCamera = true; Zoom = 0; if (Game.I != null) Game.I.ApplyZoom(); ApplyDisplay(); Save(); }
    }
}
