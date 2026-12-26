using System;
using System.Threading.Tasks;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>The room's waltz: a tired music box, a soft piano and a bass, computed once in the background and looped.</summary>
    internal static class Music
    {
        internal const int Hz = 24000;
        const double Beat = 60d / 88;
        const int Bars = 32;

        // One entry per bar: bass note, then the chord played on beats two and three.
        static readonly int[][] chords =
        {
            C(36, 55, 60, 64), C(35, 55, 59, 64), C(33, 57, 60, 64), C(41, 57, 60, 65), C(36, 55, 60, 64), C(38, 54, 60, 62), C(43, 53, 59, 62), C(31, 53, 59, 62),
            C(36, 55, 60, 64), C(34, 55, 58, 64), C(33, 57, 60, 65), C(32, 56, 60, 65), C(31, 55, 60, 64), C(43, 53, 59, 62), C(36, 55, 60, 64), C(31, 53, 57, 59),
            C(33, 57, 60, 64), C(32, 56, 59, 62), C(33, 57, 60, 64), C(38, 54, 57, 60), C(38, 57, 62, 65), C(41, 56, 60, 65), C(36, 55, 60, 64), C(33, 55, 61, 64),
            C(38, 57, 62, 65), C(43, 53, 59, 62), C(40, 55, 59, 64), C(33, 55, 61, 64), C(38, 54, 60, 62), C(43, 53, 59, 62), C(36, 55, 60, 64), C(31, 53, 59, 62)
        };

        // Melody, one group per bar: note, or note:beats. It starts on the notes of the unveiling fanfare.
        const string melody =
            "67 72 76|79:2 76|72:2 71|69:3|67 72 76|78:2 74|77:2 74|71:3|" +
            "67 72 76|82:2 79|81:2 77|80:2 77|79 76 72|74:2 71|72:3|-|" +
            "76:2 72|71 68 76|72:3|74 78 81|77:2 74|80:2 77|79 76 72|73:3|" +
            "74 77 81|79:2 77|76 79 83|81:2 79|78 74 72|71 74 77|72:3|-";

        static int[] C(params int[] notes) => notes;

        /// <summary>The whole loop. Note tails wrap around to the start, so the seam cannot be heard.</summary>
        internal static float[] Samples()
        {
            var dry = new double[(int)(Bars * 3 * Beat * Hz)];
            var luck = new System.Random(1911);
            // Nobody winds this thing evenly: every note lands a few milliseconds off.
            double Off() => luck.NextDouble() * .022;
            for (int bar = 0; bar < Bars; bar++)
            {
                double at = bar * 3 * Beat;
                Note(dry, at + Off(), chords[bar][0], 2.2, .15, bass);
                for (int beat = 1; beat < 3; beat++)
                    for (int n = 1; n < chords[bar].Length; n++) Note(dry, at + beat * Beat + Off() + n * .008, chords[bar][n], 1.1, beat == 1 ? .05 : .042, felt);
            }
            var lines = melody.Split('|');
            for (int bar = 0; bar < Bars; bar++)
            {
                double beat = 0;
                foreach (var word in lines[bar].Split(' '))
                {
                    if (word == "-") continue;
                    var part = word.Split(':');
                    Note(dry, (bar * 3 + beat) * Beat + Off(), int.Parse(part[0]), 2.6, .135 + luck.NextDouble() * .03, box);
                    beat += part.Length > 1 ? int.Parse(part[1]) : 1;
                }
            }

            // Slow wobble of a worn motor, a small room, then a light crackle.
            int length = dry.Length;
            var mix = new double[length];
            for (int i = 0; i < length; i++)
            {
                double u = 2 * Math.PI * i / length, p = i + 20 * Math.Sin(u * 31) + 5 * Math.Sin(u * 211) + length;
                int k = (int)p;
                double f = p - k;
                mix[i] = dry[k % length] * (1 - f) + dry[(k + 1) % length] * f;
            }
            var result = new float[length];
            double pop = 0, low = 0;
            for (int i = 0; i < length; i++)
            {
                double v = mix[i] + .24 * mix[(i - 1511 + length) % length] + .17 * mix[(i - 2903 + length) % length] + .1 * mix[(i - 5227 + length) % length];
                if (luck.NextDouble() < 2.2 / Hz) pop = (luck.NextDouble() - .5) * .05;
                pop *= -.72;
                low += (v - low) * .85;
                result[i] = (float)Math.Tanh(low * 1.15 + pop);
            }
            return result;
        }

        // Partials: ratio, level, decay per second.
        static readonly double[][] box = { new[] { 1d, 1, 1.9 }, new[] { 2d, .38, 3.2 }, new[] { 4.1, .24, 7 }, new[] { 6.9, .1, 18 } };
        static readonly double[][] felt = { new[] { 1d, 1, 2.6 }, new[] { 2.002, .42, 4 }, new[] { 3.006, .16, 6.5 } };
        static readonly double[][] bass = { new[] { 1d, 1, 1.5 }, new[] { 2d, .5, 2.4 }, new[] { 3d, .2, 4.5 } };

        static void Note(double[] into, double at, int key, double seconds, double level, double[][] voice)
        {
            double pitch = 440 * Math.Pow(2, (key - 69) / 12d) * (1 + ((key * 7) % 5 - 2) * .0011);
            int start = (int)(at * Hz), count = (int)(seconds * Hz);
            foreach (var p in voice)
            {
                double w = 2 * Math.PI * pitch * p[0] / Hz;
                for (int i = 0; i < count; i++)
                {
                    double t = (double)i / Hz, edge = Math.Min(1, t * 260) * Math.Min(1, (seconds - t) * 12);
                    into[(start + i) % into.Length] += Math.Sin(w * i) * p[1] * level * Math.Exp(-t * p[2]) * edge;
                }
            }
        }

        static Task<float[]> work;
        static AudioSource source;
        static AudioClip clip;
        static float gain;

        /// <summary>Called every frame, also when there is no room, so the music always fades out.</summary>
        internal static void Tick(bool inside, bool busy)
        {
            float volume = ModConfig.MusicVolume.Value * .8f;
            float target = inside && volume > 0 ? busy ? .4f : 1 : 0;
            if (gain == target && target == 0) return;
            if (!clip)
            {
                if (target == 0) return;
                if (work == null) work = Task.Run(Samples);
                if (!work.IsCompleted) return;
                if (work.IsFaulted) return;
                var data = work.Result;
                clip = AudioClip.Create("TrophyRoom.Waltz", data.Length, 1, Hz, false);
                clip.SetData(data, 0);
                clip.hideFlags = HideFlags.HideAndDontSave;
                work = null;
            }
            if (!source)
            {
                source = Model.Child(null, "Trophy Room music").gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0;
                source.clip = clip;
                // The game's own music slider applies too.
                if (AudioManager.instance) source.outputAudioMixerGroup = AudioManager.instance.MusicMasterGroup;
                gain = 0;
            }
            if (!source.isPlaying && target > 0) source.Play();
            gain = Mathf.MoveTowards(gain, target, Time.unscaledDeltaTime * (target > gain ? .45f : 1.4f));
            source.volume = gain * volume;
            if (gain == 0) source.Stop();
            Hush(target > 0 || gain > 0 ? Mathf.Clamp01(1 - gain * 2.5f) : 1);
        }

        static AudioSource shop;
        static float shopVolume;

        /// <summary>The shop's own tune plays everywhere: it steps back while the waltz plays, and returns on the way out.</summary>
        static void Hush(float left)
        {
            var now = ConstantMusic.instance ? ConstantMusic.instance.GetComponent<AudioSource>() : null;
            if (now != shop)
            {
                // Before it starts, its volume is not set yet.
                if (now && !now.isPlaying) return;
                shop = now;
                shopVolume = now ? now.volume : 0;
            }
            if (shop) shop.volume = shopVolume * left;
        }
    }
}
