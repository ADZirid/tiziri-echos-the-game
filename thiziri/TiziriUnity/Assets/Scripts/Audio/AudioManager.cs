// =============================================================================
//  AudioManager.cs — musiques (fondu enchaîné entre deux pistes) et bruitages.
//  Musiques : Resources/Audio/Music/<nom>  ·  Bruitages : Resources/Audio/Sfx/<nom>
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;
        public float musicVolume { get { return Settings.Music; } set { Settings.Music = Mathf.Clamp01(value); } }
        public float sfxVolume { get { return Settings.Sfx; } set { Settings.Sfx = Mathf.Clamp01(value); } }
        AudioSource[] music = new AudioSource[2];
        int cur;
        string curName = "";
        float fade = 1f, fadeT = 1f;
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource ambient;
        string ambientName = "";
        float stepT;
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        void Awake()
        {
            I = this;
            for (int i = 0; i < 2; i++)
            {
                music[i] = gameObject.AddComponent<AudioSource>();
                music[i].loop = true; music[i].playOnAwake = false; music[i].volume = 0;
            }
            ambient = gameObject.AddComponent<AudioSource>();
            ambient.loop = true; ambient.playOnAwake = false;
            for (int i = 0; i < 12; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool.Add(s);
            }
            Settings.Load();
        }

        public string CurrentMusic { get { return curName; } }

        public void PlayMusic(string name, float fadeTime = 1f)
        {
            if (name == curName) return;
            curName = name;
            int next = 1 - cur;
            var clip = string.IsNullOrEmpty(name) ? null : Res.Clip("Music/" + name);
            music[next].clip = clip;
            music[next].volume = 0;
            if (clip != null) music[next].Play();
            cur = next;
            fade = Mathf.Max(0.05f, fadeTime);
            fadeT = 0;
        }

        public void SetAmbient(string name)
        {
            if (name == ambientName) return;
            ambientName = name;
            var c = string.IsNullOrEmpty(name) ? null : Res.Clip("Sfx/" + name);
            ambient.clip = c;
            if (c != null) ambient.Play(); else ambient.Stop();
        }

        void Update()
        {
            fadeT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(fadeT / fade);
            music[cur].volume = k * musicVolume;
            music[1 - cur].volume = (1 - k) * music[1 - cur].volume;
            if (k >= 1 && music[1 - cur].isPlaying && music[1 - cur].volume < 0.01f) music[1 - cur].Stop();
            ambient.volume = Settings.Ambient * 0.5f;
            AudioListener.volume = Settings.EffectiveMaster;
        }

        public void Sfx(string name, float vol = 1f, float pitch = 1f, bool vary = true) { SfxRaw(name, vol * sfxVolume, pitch, vary); }

        void SfxRaw(string name, float vol, float pitch, bool vary)
        {
            if (string.IsNullOrEmpty(name)) return;
            float now = Time.unscaledTime, last;
            if (lastPlayed.TryGetValue(name, out last) && now - last < 0.04f) return;   // évite les doublons dans la même frame
            lastPlayed[name] = now;
            var c = Res.Clip("Sfx/" + name);
            if (c == null) return;
            foreach (var s in pool)
            {
                if (s.isPlaying) continue;
                s.clip = c;
                s.volume = vol;
                s.pitch = pitch * (vary ? Random.Range(0.94f, 1.06f) : 1f);
                s.Play();
                return;
            }
        }

        /// <summary>Petit « blip » de voix façon Pokémon pendant l'affichage du texte.</summary>
        public void Blip(string voice)
        {
            SfxRaw("voice_" + (string.IsNullOrEmpty(voice) ? "mid" : voice), 0.55f * Settings.Voice, 1f, true);
        }

        /// <summary>Bruit de pas selon le sol sous les pieds.</summary>
        public void Footstep(char tile, string biome, float interval)
        {
            stepT -= Time.deltaTime;
            if (stepT > 0) return;
            stepT = interval;
            string s = "step_stone";
            switch (tile)
            {
                case '~': s = "step_water"; break;
                case '=': s = "step_wood"; break;
                case ':': s = biome == "oasis" || biome == "desert" || biome == "ahaggar" ? "step_sand" : "step_stone"; break;
                case '_':
                    if (biome == "corniche") s = EchoWorld.TideRoom && EchoWorld.Tide > 0.5f ? "step_water" : "step_sand";
                    else s = biome == "atlas" ? "step_snow" : (biome == "oasis" ? "step_grass" : "step_sand");
                    break;
                default:
                    if (biome == "desert" || biome == "village" || biome == "corniche" || biome == "ahaggar") s = "step_sand";
                    else if (biome == "atlas") s = "step_snow";
                    else if (biome == "oasis") s = "step_grass";
                    else s = "step_stone";
                    break;
            }
            Sfx(s, 0.35f);
        }

        public void SaveVolumes() { Settings.Save(); }
    }
}
