// =====================================================================
// LAND OF THE BLOOM — audio chiptune sintetis (tanpa file audio)
// Ganti dengan AudioClip buatanmu kapan saja: isi field di AudioHub.
// =====================================================================
using System.Collections.Generic;
using UnityEngine;

namespace LandOfTheBloom
{
    public class AudioHub : MonoBehaviour
    {
        public static AudioHub I;
        const int SR = 22050;
        AudioSource music; readonly List<AudioSource> fx = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> sfx = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, AudioClip> tracks = new Dictionary<string, AudioClip>();
        string current;

        void Awake()
        {
            I = this;
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false;
            for (int i = 0; i < 8; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; fx.Add(s); }
            BuildSfx();
        }
        public void SetVolumes() { music.volume = Settings.Music * 0.35f; }

        // ---------------------------------------------------------------- synth
        enum W { Square, Tri, Saw, Noise }
        static float Osc(W w, float ph)
        {
            float p = ph - Mathf.Floor(ph);
            switch (w)
            {
                case W.Square: return p < 0.5f ? 0.6f : -0.6f;
                case W.Tri: return 4f * Mathf.Abs(p - 0.5f) - 1f;
                case W.Saw: return 2f * p - 1f;
                default: return Random.value * 2f - 1f;
            }
        }
        static void Tone(float[] buf, float t0, W w, float f0, float f1, float dur, float vol)
        {
            int a = (int)(t0 * SR), n = (int)(dur * SR); float ph = 0;
            for (int i = 0; i < n && a + i < buf.Length; i++)
            {
                float k = i / (float)n, f = f0 * Mathf.Pow(f1 / f0, k);
                ph += f / SR;
                buf[a + i] += Osc(w, ph) * vol * Mathf.Pow(0.001f, k);
            }
        }
        static AudioClip Make(string name, float dur, System.Action<float[]> fill)
        {
            var buf = new float[(int)(dur * SR) + 1]; fill(buf);
            var c = AudioClip.Create(name, buf.Length, 1, SR, false); c.SetData(buf, 0); return c;
        }
        void BuildSfx()
        {
            sfx["jump"] = Make("jump", 0.14f, b => Tone(b, 0, W.Square, 260, 520, 0.12f, 0.25f));
            sfx["swing"] = Make("swing", 0.1f, b => Tone(b, 0, W.Noise, 1, 1, 0.08f, 0.2f));
            sfx["hit"] = Make("hit", 0.12f, b => { Tone(b, 0, W.Square, 220, 80, 0.1f, 0.3f); Tone(b, 0, W.Noise, 1, 1, 0.06f, 0.2f); });
            sfx["hurt"] = Make("hurt", 0.32f, b => Tone(b, 0, W.Saw, 300, 60, 0.3f, 0.3f));
            sfx["coin"] = Make("coin", 0.2f, b => { Tone(b, 0, W.Square, 990, 990, 0.06f, 0.2f); Tone(b, 0.06f, W.Square, 1320, 1320, 0.12f, 0.2f); });
            sfx["ok"] = Make("ok", 0.22f, b => { Tone(b, 0, W.Square, 660, 660, 0.08f, 0.2f); Tone(b, 0.08f, W.Square, 990, 990, 0.12f, 0.2f); });
            sfx["select"] = Make("select", 0.06f, b => Tone(b, 0, W.Square, 440, 440, 0.05f, 0.15f));
            sfx["blip"] = Make("blip", 0.04f, b => Tone(b, 0, W.Square, 620, 600, 0.03f, 0.07f));
            sfx["thud"] = Make("thud", 0.32f, b => { Tone(b, 0, W.Tri, 120, 40, 0.3f, 0.6f); Tone(b, 0, W.Noise, 1, 1, 0.2f, 0.3f); });
            sfx["rumble"] = Make("rumble", 1.25f, b => { Tone(b, 0, W.Noise, 1, 1, 1.2f, 0.3f); Tone(b, 0, W.Saw, 50, 30, 1.2f, 0.25f); });
            sfx["die"] = Make("die", 0.36f, b => Tone(b, 0, W.Square, 400, 50, 0.35f, 0.25f));
            sfx["shoot"] = Make("shoot", 0.13f, b => Tone(b, 0, W.Tri, 800, 300, 0.12f, 0.2f));
            sfx["summon"] = Make("summon", 0.16f, b => Tone(b, 0, W.Square, 330, 660, 0.15f, 0.2f));
            sfx["clink"] = Make("clink", 0.09f, b => Tone(b, 0, W.Square, 1500, 1200, 0.08f, 0.15f));
            sfx["lever"] = Make("lever", 0.16f, b => Tone(b, 0, W.Square, 200, 400, 0.15f, 0.25f));
            sfx["item"] = Make("item", 0.5f, b => { float[] f = { 523, 659, 784, 1046 }; for (int i = 0; i < 4; i++) Tone(b, i * 0.1f, W.Square, f[i], f[i], 0.14f, 0.2f); });
            sfx["splash"] = Make("splash", 0.3f, b => { Tone(b, 0, W.Noise, 1, 1, 0.25f, 0.25f); Tone(b, 0, W.Tri, 500, 150, 0.2f, 0.15f); });
            sfx["boom"] = Make("boom", 0.5f, b => { Tone(b, 0, W.Noise, 1, 1, 0.45f, 0.4f); Tone(b, 0, W.Square, 160, 40, 0.4f, 0.25f); });
            sfx["dash"] = Make("dash", 0.14f, b => { Tone(b, 0, W.Noise, 1, 1, 0.12f, 0.2f); Tone(b, 0, W.Tri, 300, 900, 0.1f, 0.12f); });
            sfx["clear"] = Make("clear", 0.9f, b => { float[] f = { 523, 659, 784, 659, 784, 1046 }; for (int i = 0; i < 6; i++) Tone(b, i * 0.13f, W.Square, f[i], f[i], 0.18f, 0.2f); });
        }

        public void Play(string name)
        {
            if (!sfx.TryGetValue(name, out var c)) return;
            foreach (var s in fx) if (!s.isPlaying) { s.volume = Settings.Sfx * 0.6f; s.clip = c; s.Play(); return; }
            fx[0].Stop(); fx[0].clip = c; fx[0].volume = Settings.Sfx * 0.6f; fx[0].Play();
        }

        // ---------------------------------------------------------------- musik
        struct Track { public float bpm; public int baseNote; public bool minor; public int[] prog; public int[] lead; public W wave; public bool drum; }
        static readonly Dictionary<string, Track> T = new Dictionary<string, Track>
        {
            { "menu",     new Track { bpm = 92,  baseNote = 60, prog = new[] { 0, 5, 7, 5 },   lead = new[] { 0, -1, 1, 2, 3, -1, 2, 1 }, wave = W.Tri } },
            { "village",  new Track { bpm = 110, baseNote = 60, prog = new[] { 0, 5, 7, 0 },   lead = new[] { 0, 1, 2, 1, 3, 2, 1, -1 } } },
            { "forest",   new Track { bpm = 96,  baseNote = 57, minor = true, prog = new[] { 0, 8, 3, 10 }, lead = new[] { 0, -1, 2, 1, -1, 3, 2, -1 } } },
            { "mountain", new Track { bpm = 128, baseNote = 62, minor = true, prog = new[] { 0, 0, 10, 8 }, lead = new[] { 0, 0, 2, 0, 3, 0, 2, 1 }, drum = true } },
            { "ruins",    new Track { bpm = 84,  baseNote = 64, minor = true, prog = new[] { 0, 1, 0, 10 }, lead = new[] { 2, -1, 1, -1, 0, -1, -1, -1 }, wave = W.Tri } },
            { "citadel",  new Track { bpm = 120, baseNote = 55, minor = true, prog = new[] { 0, 1, 6, 1 },  lead = new[] { 0, 2, 1, 2, 0, 3, 1, -1 }, drum = true } },
            { "boss",     new Track { bpm = 150, baseNote = 57, minor = true, prog = new[] { 0, 0, 1, 10 }, lead = new[] { 0, 2, 0, 3, 0, 2, 4, 3 }, drum = true } },
            { "final",    new Track { bpm = 156, baseNote = 55, minor = true, prog = new[] { 0, 8, 10, 7 }, lead = new[] { 0, 2, 3, 2, 4, 3, 2, 1 }, drum = true } },
            { "ending",   new Track { bpm = 80,  baseNote = 60, prog = new[] { 0, 7, 9, 5 },   lead = new[] { 2, -1, 1, -1, 0, 1, 2, -1 }, wave = W.Tri } },
        };
        static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

        AudioClip BuildTrack(string name)
        {
            var tr = T[name]; float spb = 60f / tr.bpm / 2f; int steps = tr.prog.Length * 8;
            return Make("music_" + name, steps * spb + 0.05f, b =>
            {
                for (int s = 0; s < steps; s++)
                {
                    float t = s * spb; int root = tr.baseNote + tr.prog[s / 8];
                    int[] chord = { 0, tr.minor ? 3 : 4, 7 };
                    if (s % 2 == 0) Tone(b, t, W.Tri, Midi(root - 12), Midi(root - 12), spb * 1.8f, 0.4f);
                    int ln = tr.lead[s % tr.lead.Length];
                    if (ln >= 0) { int deg = chord[ln % 3] + 12 * (ln / 3); Tone(b, t, tr.wave, Midi(root + deg + 12), Midi(root + deg + 12), spb * 0.9f, 0.14f); }
                    if (tr.drum && s % 4 == 2) Tone(b, t, W.Noise, 1, 1, 0.05f, 0.12f);
                }
            });
        }
        public void Music(string name)
        {
            if (name == current || name == null || !T.ContainsKey(name)) return;
            current = name;
            if (!tracks.TryGetValue(name, out var c)) { c = BuildTrack(name); tracks[name] = c; }
            music.clip = c; SetVolumes(); music.Play();
        }
        public void StopMusic() { music.Stop(); current = null; }
    }
}
