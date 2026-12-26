using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace TrophyRoom
{
    internal enum Cue { Door, Cloth, Light, Fanfare, Trombone, Message, Peel, Crawl }

    /// <summary>Computed here, except the poster and the crawl: those are recordings, prepared by tools/sound/wayin.py.</summary>
    internal static class Sound
    {
        const int Hz = 24000;
        static readonly float[] lengths = { .7f, 1.7f, .16f, 1.05f, 1.35f, .6f };
        static readonly AudioClip[] clips = new AudioClip[8];
        static readonly AudioSource[] voices = new AudioSource[8];
        static AudioSource flat;
        static int next;

        // A small out-of-tune brass band: note, start, length.
        static readonly double[][] fanfare = { new[] { 392d, 0, .13 }, new[] { 392d, .15, .11 }, new[] { 523.3, .28, .14 }, new[] { 656d, .44, .58 } };
        static readonly double[][] trombone = { new[] { 233d, 0, .27 }, new[] { 220d, .3, .27 }, new[] { 207.7, .6, .27 }, new[] { 193d, .9, .43 } };

        static double Brass(double[][] notes, double t, double detune, double wobble)
        {
            double sum = 0;
            foreach (var n in notes)
            {
                double u = t - n[1];
                if (u < 0 || u > n[2]) continue;
                double f = n[0] * detune, p = 2 * Math.PI * f * u + wobble * Math.Sin(2 * Math.PI * 5.5 * u) * u;
                double env = Math.Min(1, u * 45) * Math.Min(1, (n[2] - u) * 22);
                sum += env * (Math.Sin(p) + .55 * Math.Sin(2 * p) + .34 * Math.Sin(3 * p) + .18 * Math.Sin(4 * p)) * .3;
            }
            return sum;
        }

        internal static float[] Samples(Cue cue)
        {
            int id = (int)cue;
            var s = new float[(int)(Hz * lengths[id])];
            var noise = new System.Random(210 + id);
            double phase = 0, low = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / Hz, u = t / lengths[id], rnd = noise.NextDouble() * 2 - 1, v;
                switch (cue)
                {
                    case Cue.Door:
                        // Creak, then the latch.
                        phase += 2 * Math.PI * (170 + 60 * Math.Sin(t * 13) + 95 * u) / Hz;
                        double creak = Math.Pow(Math.Max(0, Math.Sin(phase * .24)), 6) * Math.Sin(phase * 3) * Math.Max(0, 1 - u * 1.5) * .3;
                        double latch = t > .52 ? (rnd * .5 + Math.Sin(2 * Math.PI * 96 * t)) * Math.Exp(-(t - .52) * 34) * .55 : 0;
                        v = creak + latch;
                        break;
                    case Cue.Cloth:
                        // The pull, then the heap landing.
                        low += (rnd - low) * (.07 + .14 * Math.Exp(-Math.Pow((t - .72) / .3, 2)));
                        v = low * (1.15 * Math.Exp(-Math.Pow((t - .68) / .3, 2)) * Math.Min(1, t * 8) + (t > 1.22 ? .9 * Math.Min(1, (t - 1.22) * 40) * Math.Exp(-(t - 1.22) * 11) : 0));
                        break;
                    case Cue.Light:
                        v = (rnd * .5 + Math.Sin(2 * Math.PI * 1150 * t) * .4) * Math.Exp(-t * 95) + Math.Sin(2 * Math.PI * 100 * t) * .07 * (1 - u);
                        break;
                    case Cue.Fanfare: v = Brass(fanfare, t, 1, .4) * .6 + Brass(fanfare, t, 1.013, -.7) * .4; break;
                    case Cue.Trombone: v = Brass(trombone, t, 1 - .012 * u, 2.4) * .72; break;
                    default:
                        v = (Math.Sin(2 * Math.PI * 784 * t) * Math.Exp(-t * 9) + (t > .1 ? Math.Sin(2 * Math.PI * 1174.7 * t) * Math.Exp(-(t - .1) * 8) : 0)) * .3 * Math.Min(1, (1 - u) * 8);
                        break;
                }
                s[i] = (float)Math.Max(-1, Math.Min(1, v));
            }
            return s;
        }

        internal static float[] Recording(Stream file, out int rate)
        {
            using (var r = new BinaryReader(new GZipStream(file, CompressionMode.Decompress)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMS1") throw new InvalidDataException("sound");
                rate = r.ReadInt32();
                var s = new float[r.ReadInt32()];
                short v = 0;
                for (int i = 0; i < s.Length; i++) s[i] = (v = unchecked((short)(v + r.ReadInt16()))) / 32768f;
                return s;
            }
        }

        // The game's sliders start at 75%, which takes 3 dB off twice (effects, then master). This gives them back.
        const float Boost = 1.99f;

        /// <summary>Louder samples. Peaks above 0.7 are rounded off instead of clipped.</summary>
        static float[] Loud(float[] samples, float boost)
        {
            var louder = new float[samples.Length];
            for (int i = 0; i < louder.Length; i++)
            {
                float x = samples[i] * boost, size = Math.Abs(x);
                louder[i] = size <= .7f ? x : Math.Sign(x) * (.7f + .3f * (float)Math.Tanh((size - .7f) / .3f));
            }
            return louder;
        }

        static AudioClip Clip(Cue cue)
        {
            int id = (int)cue;
            if (clips[id]) return clips[id];
            int rate = Hz;
            var data = cue == Cue.Peel ? Recording(Model.Stream("sound_peel.bin.gz"), out rate) : cue == Cue.Crawl ? Recording(Model.Stream("sound_crawl.bin.gz"), out rate) : Samples(cue);
            var clip = AudioClip.Create("TrophyRoom." + cue, data.Length, 1, rate, false);
            clip.SetData(Loud(data, Boost), 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clips[id] = clip;
        }

        static AudioSource Source(bool world)
        {
            var s = Model.Child(null, "Trophy Room sound").gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.dopplerLevel = 0;
            s.spatialBlend = world ? 1 : 0;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2;
            s.maxDistance = 14;
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) s.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup; // follows the game's volume settings
            return s;
        }

        internal static void Play(Cue cue, Vector3 pos, float gain = 1)
        {
            if (ModConfig.Volume.Value <= 0) return;
            int i = next++ % voices.Length;
            if (!voices[i]) voices[i] = Source(true);
            voices[i].transform.position = pos;
            Start(voices[i], cue, gain);
        }

        internal static void PlayFlat(Cue cue, float gain)
        {
            if (ModConfig.Volume.Value <= 0) return;
            if (!flat) flat = Source(false);
            Start(flat, cue, gain);
        }

        static void Start(AudioSource s, Cue cue, float gain)
        {
            s.volume = gain * ModConfig.Volume.Value;
            s.clip = Clip(cue);
            s.Play();
        }
    }
}
