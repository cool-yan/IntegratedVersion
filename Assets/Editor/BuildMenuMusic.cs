using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Writes the main menu's background music. There is no recorded track in the project,
// so this synthesises one: a slow lo-fi loop in A minor, swept soft pads under a broken
// electric-piano figure, a round bass, brushed noise and a long reverb. It is generated
// once into Assets/Audio/Music/MainMenuChill.wav, so you can swap in your own track
// simply by replacing the clip on the MenuMusic object in the MainMenu scene.
public static class BuildMenuMusic
{
    const int SR = 44100;
    const float Bpm = 68f;

    const string WavPath = "Assets/Audio/Music/MainMenuChill.wav";

    [MenuItem("Tools/Build Menu Music")]
    static void Build()
    {
        float beat = 60f / Bpm;
        int bars = 8;                       // four chords, two times round
        int totalBeats = bars * 4;
        int L = Mathf.RoundToInt(totalBeats * beat * SR);
        float loopSeconds = L / (float)SR;

        var dry = new float[L];

        // Am9 -> Fmaj7 -> Cmaj7 -> G6, one bar each
        int[][] chords =
        {
            new[] { 45, 48, 52, 55, 59 },   // A2 C3 E3 G3 B3
            new[] { 41, 45, 48, 52, 57 },   // F2 A2 C3 E3 A3
            new[] { 48, 52, 55, 59, 64 },   // C3 E3 G3 B3 E4
            new[] { 43, 50, 55, 59, 64 },   // G2 D3 G3 B3 E4
        };
        int[] bassNote = { 33, 29, 36, 31 };      // A1 F1 C2 G1

        for (int bar = 0; bar < bars; bar++)
        {
            int ci = bar % 4;
            float barStart = bar * 4 * beat;
            int[] chord = chords[ci];

            // ---- pad: the whole chord, breathing in under everything ----
            foreach (int n in chord)
                Pad(dry, barStart, 4f * beat + 1.2f, Midi(n), 0.052f, 1.1f, 1.6f);

            // a fifth an octave up, very quiet, to give the chord some air
            Pad(dry, barStart, 4f * beat + 1.2f, Midi(chord[2] + 12), 0.016f, 1.6f, 2.0f);

            // ---- bass: root on 1 and 3 ----
            Pluck(dry, barStart + 0.02f, Midi(bassNote[ci]), 1.5f, 0.17f, 1.25f, 0.2f);
            Pluck(dry, barStart + 2f * beat, Midi(bassNote[ci]), 1.2f, 0.13f, 1.6f, 0.2f);

            // ---- electric piano: a lazy figure over the bar ----
            float[] hits = { 0f, 1.5f, 2f, 3f, 3.5f };
            int[] pick = { 2, 4, 1, 3, 0 };
            for (int h = 0; h < hits.Length; h++)
            {
                int note = chord[pick[h] % chord.Length] + 12;
                float vel = 0.075f - h * 0.006f;
                if (h == 4) vel *= 0.6f;
                EP(dry, barStart + hits[h] * beat, Midi(note), vel);
            }

            // ---- a brushed tap on 2 and 4 ----
            Brush(dry, barStart + 1f * beat, 0.030f);
            Brush(dry, barStart + 3f * beat, 0.026f);

            // ---- now and then, a bell up high ----
            if (bar % 2 == 1)
                Bell(dry, barStart + 2.5f * beat, Midi(chord[3] + 24 + (bar % 4 == 1 ? 3 : 0)), 0.030f);
        }

        // ---- room tone: a quiet bed so the loop never feels empty ----
        var rnd = new System.Random(5150);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < L; i++)
        {
            float t = i / (float)SR;
            float n = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (n - lp) * 0.02f;
            lp2 += (lp - lp2) * 0.02f;
            float swell = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI / (loopSeconds * 0.5f));
            dry[i] += lp2 * 0.55f * swell;
        }

        // ---- reverb, once per channel with a slightly different room ----
        var wetL = Reverb(dry, 1.00f);
        var wetR = Reverb(dry, 1.03f);

        var left = new float[L];
        var right = new float[L];
        float peak = 0f;
        for (int i = 0; i < L; i++)
        {
            left[i] = dry[i] * 0.80f + wetL[i] * 0.42f;
            right[i] = dry[i] * 0.80f + wetR[i] * 0.42f;
            peak = Mathf.Max(peak, Mathf.Abs(left[i]), Mathf.Abs(right[i]));
        }
        float gain = peak > 0.0001f ? 0.66f / peak : 1f;
        for (int i = 0; i < L; i++) { left[i] *= gain; right[i] *= gain; }

        // ---- mellow it off: two one-pole low passes, which take the edge off the
        //      synthesised harmonics without making it dull ----
        LowPass(left, 5200f);
        LowPass(right, 5200f);
        LowPass(left, 5200f);
        LowPass(right, 5200f);

        // ---- close the loop ----
        // The notes wrap around the buffer on their own, but the reverb and the filters
        // do not, so the last sample does not meet the first. Lay the tail over the head
        // and drop the overlap: that turns the join into a short crossfade instead of a
        // tick every time the menu music comes round.
        int fade = (int)(0.30f * SR);
        int outLen = L - fade;
        var fadeL = new float[outLen];
        var fadeR = new float[outLen];
        for (int i = 0; i < outLen; i++)
        {
            if (i >= fade) { fadeL[i] = left[i]; fadeR[i] = right[i]; continue; }
            float w = i / (float)fade;                  // 0 = tail, 1 = head
            fadeL[i] = left[i] * w + left[outLen + i] * (1f - w);
            fadeR[i] = right[i] * w + right[outLen + i] * (1f - w);
        }

        WriteWav(WavPath, fadeL, fadeR);
        AssetDatabase.ImportAsset(WavPath, ImportAssetOptions.ForceUpdate);
        var imp = (AudioImporter)AssetImporter.GetAtPath(WavPath);
        if (imp != null)
        {
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            imp.defaultSampleSettings = s;
            imp.forceToMono = false;
            imp.loadInBackground = false;
            imp.SaveAndReimport();
        }
        Debug.Log("Menu music written: " + WavPath + " (" + (outLen / (float)SR).ToString("F1") + "s loop)");
    }

    // ================= voices =================

    // A soft, slowly opening pad. Written into the buffer circularly, so the tail of the
    // last note flows into the first sample and the loop has no seam.
    static void Pad(float[] buf, float start, float dur, float f, float amp, float attack, float release)
    {
        int n = (int)(dur * SR);
        int s0 = (int)(start * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = (1f - Mathf.Exp(-t / Mathf.Max(0.001f, attack))) * Mathf.Exp(-t / release);
            if (env < 1e-4f) continue;
            float drift = 1f + 0.0015f * Mathf.Sin(2f * Mathf.PI * 0.07f * t);
            float v = Mathf.Sin(2f * Mathf.PI * f * drift * t)
                    + 0.20f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)
                    + 0.055f * Mathf.Sin(2f * Mathf.PI * f * 3f * t)
                    + 0.11f * Mathf.Sin(2f * Mathf.PI * f * 1.003f * t);
            Add(buf, s0 + i, v * amp * env);
        }
    }

    // A round bass note.
    static void Pluck(float[] buf, float start, float f, float dur, float amp, float decay, float attack)
    {
        int n = (int)(dur * SR);
        int s0 = (int)(start * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = (1f - Mathf.Exp(-t / Mathf.Max(0.001f, attack))) * Mathf.Exp(-t / decay);
            float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.22f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
            Add(buf, s0 + i, v * amp * env);
        }
    }

    // Electric piano: two-operator FM with a decaying index. That is what gives the bell
    // at the attack and the warm body after it.
    static void EP(float[] buf, float start, float f, float amp)
    {
        float dur = 2.6f;
        int n = (int)(dur * SR);
        int s0 = (int)(start * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = (1f - Mathf.Exp(-t / 0.004f)) * Mathf.Exp(-t / 0.75f);
            float index = 1.35f * Mathf.Exp(-t / 0.16f);
            float mod = Mathf.Sin(2f * Mathf.PI * f * 2f * t) * index;
            float v = Mathf.Sin(2f * Mathf.PI * f * t + mod);
            // a touch of the tine, mostly at the attack
            v += 0.16f * Mathf.Sin(2f * Mathf.PI * f * 4f * t) * Mathf.Exp(-t / 0.10f);
            Add(buf, s0 + i, v * amp * env);
        }
    }

    // A brushed tap: filtered noise, gone almost as soon as it arrives.
    static void Brush(float[] buf, float start, float amp)
    {
        var rnd = new System.Random(start.GetHashCode());
        int n = (int)(0.16f * SR);
        int s0 = (int)(start * SR);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.35f;
            float env = Mathf.Exp(-t / 0.035f) * (1f - Mathf.Exp(-t / 0.002f));
            Add(buf, s0 + i, lp * amp * env);
        }
    }

    static void Bell(float[] buf, float start, float f, float amp)
    {
        float dur = 3.4f;
        int n = (int)(dur * SR);
        int s0 = (int)(start * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = (1f - Mathf.Exp(-t / 0.01f)) * Mathf.Exp(-t / 0.9f);
            float v = Mathf.Sin(2f * Mathf.PI * f * t)
                    + 0.30f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t / 0.35f);
            Add(buf, s0 + i, v * amp * env);
        }
    }

    // wraps, so anything ringing past the end of the loop continues at its start
    static void Add(float[] buf, int i, float v)
    {
        int L = buf.Length;
        i %= L;
        if (i < 0) i += L;
        buf[i] += v;
    }

    static float Midi(int note) { return 440f * Mathf.Pow(2f, (note - 69) / 12f); }

    // ================= reverb =================

    // Schroeder: four parallel comb filters into two allpasses. The input is periodic in
    // L, so the filter is run for two loops and only the second is kept; by then its
    // state has settled and the tail wraps cleanly around the loop point.
    static float[] Reverb(float[] dry, float scale)
    {
        int L = dry.Length;
        var output = new float[L];

        float[] combMs = { 29.7f, 37.1f, 41.1f, 43.7f };
        var combs = new float[4][];
        var combPos = new int[4];
        var combStore = new float[4];
        for (int c = 0; c < 4; c++)
        {
            int len = Mathf.Max(2, (int)(combMs[c] * scale * 0.001f * SR));
            combs[c] = new float[len];
        }
        float[] apMs = { 5.0f, 1.7f };
        var aps = new float[2][];
        var apPos = new int[2];
        for (int a = 0; a < 2; a++)
        {
            int len = Mathf.Max(2, (int)(apMs[a] * scale * 0.001f * SR));
            aps[a] = new float[len];
        }

        const float feedback = 0.86f;
        const float damp = 0.30f;

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < L; i++)
            {
                float input = dry[i];
                float sum = 0f;
                for (int c = 0; c < 4; c++)
                {
                    var line = combs[c];
                    float read = line[combPos[c]];
                    // one-pole damping inside the feedback, so the tail darkens as it dies
                    combStore[c] += (read - combStore[c]) * (1f - damp);
                    line[combPos[c]] = input * 0.25f + combStore[c] * feedback;
                    combPos[c] = (combPos[c] + 1) % line.Length;
                    sum += read;
                }
                for (int a = 0; a < 2; a++)
                {
                    var line = aps[a];
                    float bufOut = line[apPos[a]];
                    float outp = sum + bufOut * 0.5f;
                    line[apPos[a]] = outp;
                    apPos[a] = (apPos[a] + 1) % line.Length;
                    sum = bufOut - outp * 0.5f;
                }
                output[i] = sum;
            }
        }
        return output;
    }

    static void LowPass(float[] buf, float hz)
    {
        float dt = 1f / SR;
        float rc = 1f / (2f * Mathf.PI * hz);
        float k = dt / (rc + dt);
        float y = buf[0];
        for (int i = 0; i < buf.Length; i++)
        {
            y += (buf[i] - y) * k;
            buf[i] = y;
        }
    }

    // ================= wav =================

    static void WriteWav(string path, float[] left, float[] right)
    {
        int n = Mathf.Min(left.Length, right.Length);
        int dataBytes = n * 2 * 2;
        var bytes = new byte[44 + dataBytes];

        void I32(int at, int v) { bytes[at] = (byte)v; bytes[at + 1] = (byte)(v >> 8); bytes[at + 2] = (byte)(v >> 16); bytes[at + 3] = (byte)(v >> 24); }
        void I16(int at, int v) { bytes[at] = (byte)v; bytes[at + 1] = (byte)(v >> 8); }

        bytes[0] = (byte)'R'; bytes[1] = (byte)'I'; bytes[2] = (byte)'F'; bytes[3] = (byte)'F';
        I32(4, 36 + dataBytes);
        bytes[8] = (byte)'W'; bytes[9] = (byte)'A'; bytes[10] = (byte)'V'; bytes[11] = (byte)'E';
        bytes[12] = (byte)'f'; bytes[13] = (byte)'m'; bytes[14] = (byte)'t'; bytes[15] = (byte)' ';
        I32(16, 16);
        I16(20, 1);              // PCM
        I16(22, 2);              // stereo
        I32(24, SR);
        I32(28, SR * 2 * 2);     // byte rate
        I16(32, 4);              // block align
        I16(34, 16);             // bits
        bytes[36] = (byte)'d'; bytes[37] = (byte)'a'; bytes[38] = (byte)'t'; bytes[39] = (byte)'a';
        I32(40, dataBytes);

        int o = 44;
        for (int i = 0; i < n; i++)
        {
            I16(o, Mathf.Clamp(Mathf.RoundToInt(left[i] * 32767f), -32768, 32767)); o += 2;
            I16(o, Mathf.Clamp(Mathf.RoundToInt(right[i] * 32767f), -32768, 32767)); o += 2;
        }

        string full = Path.Combine(Directory.GetCurrentDirectory(), path);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, bytes);
    }
}
