using UnityEngine;

namespace TheLastCall.Audio
{
    public static class ProceduralSounds
    {
        private const int SampleRate = 44100;
        private const int FootstepVariantCount = 4;

        private static AudioClip _rainLoop;
        private static AudioClip _thunder;
        private static AudioClip[] _footstepWoodVariants;
        private static AudioClip _doorCreak;
        private static AudioClip _doorSlam;
        private static AudioClip _distantThump;
        private static AudioClip _entityStep;
        private static AudioClip _heartbeat;
        private static AudioClip _lowDrone;
        private static AudioClip _phoneRing;

        public static AudioClip RainLoop
        {
            get
            {
                if (_rainLoop == null)
                {
                    _rainLoop = CreateRainLoop();
                }
                return _rainLoop;
            }
        }

        public static AudioClip Thunder
        {
            get
            {
                if (_thunder == null)
                {
                    _thunder = CreateThunder();
                }
                return _thunder;
            }
        }

        public static AudioClip DoorCreak
        {
            get
            {
                if (_doorCreak == null)
                {
                    _doorCreak = CreateDoorCreak();
                }
                return _doorCreak;
            }
        }

        public static AudioClip DoorSlam
        {
            get
            {
                if (_doorSlam == null)
                {
                    _doorSlam = CreateDoorSlam();
                }
                return _doorSlam;
            }
        }

        public static AudioClip DistantThump
        {
            get
            {
                if (_distantThump == null)
                {
                    _distantThump = CreateDistantThump();
                }
                return _distantThump;
            }
        }

        public static AudioClip EntityStep
        {
            get
            {
                if (_entityStep == null)
                {
                    _entityStep = CreateEntityStep();
                }
                return _entityStep;
            }
        }

        public static AudioClip Heartbeat
        {
            get
            {
                if (_heartbeat == null)
                {
                    _heartbeat = CreateHeartbeat();
                }
                return _heartbeat;
            }
        }

        public static AudioClip LowDrone
        {
            get
            {
                if (_lowDrone == null)
                {
                    _lowDrone = CreateLowDrone();
                }
                return _lowDrone;
            }
        }

        public static AudioClip PhoneRing
        {
            get
            {
                if (_phoneRing == null)
                {
                    _phoneRing = CreatePhoneRing();
                }
                return _phoneRing;
            }
        }

        public static AudioClip GetFootstepWood()
        {
            EnsureFootstepVariants();
            int index = Random.Range(0, _footstepWoodVariants.Length);
            return _footstepWoodVariants[index];
        }

        public static AudioClip GetFootstepWoodVariant(int index)
        {
            EnsureFootstepVariants();
            return _footstepWoodVariants[Mathf.Clamp(index, 0, _footstepWoodVariants.Length - 1)];
        }

        private static void EnsureFootstepVariants()
        {
            if (_footstepWoodVariants != null && _footstepWoodVariants.Length == FootstepVariantCount && _footstepWoodVariants[0] != null)
            {
                return;
            }

            _footstepWoodVariants = new AudioClip[FootstepVariantCount];
            for (int i = 0; i < FootstepVariantCount; i++)
            {
                _footstepWoodVariants[i] = CreateFootstepWood(i);
            }
        }

        private static float OnePoleAlpha(float cutoffHz)
        {
            return 1.0f - Mathf.Exp(-2.0f * Mathf.PI * cutoffHz / SampleRate);
        }

        private static AudioClip CreateRainLoop()
        {
            const float duration = 8.0f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            int fadeSamples = Mathf.RoundToInt(0.8f * SampleRate);
            int totalSamples = sampleCount + fadeSamples;

            System.Random rng = new System.Random(1001);
            float[] raw = new float[totalSamples];

            float lpMain1 = 0.0f;
            float lpMain2 = 0.0f;
            float lpBandHi = 0.0f;
            float lpBandLo = 0.0f;

            float aMain1 = OnePoleAlpha(4800.0f);
            float aMain2 = OnePoleAlpha(4200.0f);
            float aBandHi = OnePoleAlpha(2200.0f);
            float aBandLo = OnePoleAlpha(450.0f);

            for (int i = 0; i < totalSamples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Soft low-passed rain bed (4-5 kHz cutoff) avoids harsh high hiss.
                lpMain1 += aMain1 * (white - lpMain1);
                lpMain2 += aMain2 * (lpMain1 - lpMain2);

                // Quieter mid-band layer gives gentle warm patter character.
                lpBandHi += aBandHi * (white - lpBandHi);
                lpBandLo += aBandLo * (lpBandHi - lpBandLo);
                float bandLayer = lpBandHi - lpBandLo;

                // Gentle slow modulation using exact integer cycles across the loop.
                float phase = (2.0f * Mathf.PI * i) / sampleCount;
                float mod = 0.94f + (0.04f * Mathf.Sin(phase)) + (0.02f * Mathf.Sin(phase * 2.0f));

                raw[i] = ((lpMain2 * 0.72f) + (bandLayer * 0.28f)) * mod;
            }

            // Sprinkle sparse soft droplet clicks across the raw buffer.
            int dropletCount = Mathf.RoundToInt((duration + 0.8f) * 6.0f);
            for (int d = 0; d < dropletCount; d++)
            {
                int start = rng.Next(0, totalSamples - 1024);
                int length = rng.Next(Mathf.RoundToInt(0.008f * SampleRate), Mathf.RoundToInt(0.020f * SampleRate));
                float freq = 850.0f + (float)(rng.NextDouble() * 1250.0);
                float amp = 0.04f + (float)(rng.NextDouble() * 0.07);
                float decayRate = 220.0f + (float)(rng.NextDouble() * 180.0);

                for (int j = 0; j < length && (start + j) < totalSamples; j++)
                {
                    float t = j / (float)SampleRate;
                    float env = Mathf.Exp(-t * decayRate) * Mathf.Clamp01(t / 0.0012f);
                    raw[start + j] += Mathf.Sin(2.0f * Mathf.PI * freq * t) * env * amp;
                }
            }

            // Equal-power crossfade tail into head for a seamless loop.
            float[] loopSamples = new float[sampleCount];
            System.Array.Copy(raw, loopSamples, sampleCount);
            for (int i = 0; i < fadeSamples; i++)
            {
                float t = i / (float)fadeSamples;
                float fadeIn = Mathf.Sin(t * Mathf.PI * 0.5f);
                float fadeOut = Mathf.Cos(t * Mathf.PI * 0.5f);
                loopSamples[i] = (raw[i] * fadeIn) + (raw[sampleCount + i] * fadeOut);
            }

            Normalize(loopSamples, 0.45f);
            return BuildClip("Placeholder_RainLoop", loopSamples);
        }

        private static AudioClip CreateThunder()
        {
            const float duration = 4.2f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(2002);

            float lpBody = 0.0f;
            float lpSubOut = 0.0f;
            float lpCrack = 0.0f;
            float lpCrackLow = 0.0f;

            float aBody = OnePoleAlpha(360.0f);
            float aSubOut = OnePoleAlpha(70.0f);
            float aCrack = OnePoleAlpha(1100.0f);
            float aCrackLow = OnePoleAlpha(180.0f);

            float phase1 = 0.0f;
            float phase2 = 0.0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Mid-low rolling noise (70-360 Hz) so laptop speakers reproduce thunder clearly.
                lpBody += aBody * (white - lpBody);
                lpSubOut += aSubOut * (lpBody - lpSubOut);
                float rumbleNoise = (lpBody - lpSubOut) * 2.8f;

                // Initial crack/snap transient (180-1100 Hz).
                lpCrack += aCrack * (white - lpCrack);
                lpCrackLow += aCrackLow * (lpCrack - lpCrackLow);
                float crack = (lpCrack - lpCrackLow) * Mathf.Exp(-t * 10.5f) * Mathf.Clamp01(t / 0.015f) * 1.4f;

                // Tonal rumble layers centered in 90-220 Hz.
                float f1 = 115.0f - (25.0f * (t / duration)) + (8.0f * Mathf.Sin(t * 7.1f));
                float f2 = 210.0f - (45.0f * (t / duration)) + (14.0f * Mathf.Sin(t * 11.4f));
                phase1 += (2.0f * Mathf.PI * f1) / SampleRate;
                phase2 += (2.0f * Mathf.PI * f2) / SampleRate;
                float tonalBody = (Mathf.Sin(phase1) * 0.22f) + (Mathf.Sin(phase2) * 0.14f);

                float attack = Mathf.Clamp01(t / 0.12f);
                float decay = Mathf.Exp(-t * 0.68f);
                float swell = 0.7f + (0.3f * Mathf.Sin((t * 4.5f) + 0.4f)) + (0.18f * Mathf.Sin(t * 10.7f));
                float fadeOut = Mathf.Clamp01((duration - t) / 1.1f);

                samples[i] = ((rumbleNoise + tonalBody) * attack * decay * Mathf.Max(0.25f, swell) + crack) * fadeOut;
            }

            Normalize(samples, 0.85f);
            return BuildClip("Placeholder_Thunder", samples);
        }

        private static AudioClip CreateFootstepWood(int variantIndex)
        {
            float duration = 0.13f + (variantIndex * 0.012f);
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(3000 + variantIndex);

            float startFreq = 165.0f + (variantIndex * 11.0f);
            float endFreq = 82.0f + (variantIndex * 4.0f);
            float lpNoise = 0.0f;
            float aNoise = OnePoleAlpha(1400.0f);
            float phase = 0.0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)sampleCount;

                float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Sqrt(u));
                phase += (2.0f * Mathf.PI * freq) / SampleRate;

                float bodyEnv = Mathf.Exp(-t * 34.0f) * Mathf.Clamp01(t / 0.003f);
                float body = (Mathf.Sin(phase) + (0.35f * Mathf.Sin(phase * 1.9f))) * bodyEnv;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += aNoise * (white - lpNoise);
                float scuffEnv = Mathf.Exp(-t * 55.0f) * Mathf.Clamp01(t / 0.002f);
                float scuff = lpNoise * scuffEnv * 0.7f;

                samples[i] = body + scuff;
            }

            Normalize(samples, 0.75f);
            return BuildClip($"Placeholder_FootstepWood_{variantIndex}", samples);
        }

        private static AudioClip CreateDoorCreak()
        {
            const float duration = 1.15f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(4004);

            float phase = 0.0f;
            float lp = 0.0f;
            float aLp = OnePoleAlpha(1800.0f);

            for (int i = 0; i < sampleCount; i++)
            {
                float u = i / (float)sampleCount;
                float t = i / (float)SampleRate;

                float arch = Mathf.Sin(u * Mathf.PI);
                float freq = 185.0f + (210.0f * arch) + (18.0f * Mathf.Sin(t * 21.0f));
                phase += (2.0f * Mathf.PI * freq) / SampleRate;

                float chatter = 0.55f + (0.45f * Mathf.Sin((t * 34.0f) + (1.5f * arch)));
                float tone = Mathf.Sin(phase) + (0.45f * Mathf.Sin(phase * 2.03f)) + (0.2f * Mathf.Sin(phase * 3.01f));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.12f;

                float raw = (tone * chatter * 0.35f) + noise;
                lp += aLp * (raw - lp);

                float env = Mathf.Sin(u * Mathf.PI);
                samples[i] = lp * env;
            }

            Normalize(samples, 0.5f);
            return BuildClip("Placeholder_DoorCreak", samples);
        }

        private static AudioClip CreateDoorSlam()
        {
            const float duration = 0.45f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(5005);

            float phaseLow = 0.0f;
            float phaseMid = 0.0f;
            float lpHi = 0.0f;
            float lpLo = 0.0f;
            float aHi = OnePoleAlpha(1600.0f);
            float aLo = OnePoleAlpha(220.0f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)sampleCount;

                // Strong 85-320 Hz impact body audible on small speakers.
                float fLow = Mathf.Lerp(165.0f, 82.0f, Mathf.Pow(u, 0.45f));
                float fMid = Mathf.Lerp(320.0f, 130.0f, Mathf.Pow(u, 0.4f));
                phaseLow += (2.0f * Mathf.PI * fLow) / SampleRate;
                phaseMid += (2.0f * Mathf.PI * fMid) / SampleRate;

                float thud = (Mathf.Sin(phaseLow) * Mathf.Exp(-t * 12.0f)) + (Mathf.Sin(phaseMid) * Mathf.Exp(-t * 20.0f) * 0.65f);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpHi += aHi * (white - lpHi);
                lpLo += aLo * (lpHi - lpLo);
                float slap = (lpHi - lpLo) * Mathf.Exp(-t * 34.0f) * 1.4f;

                float tail = Mathf.Sin(2.0f * Mathf.PI * 105.0f * t) * Mathf.Exp(-t * 7.5f) * 0.25f;
                samples[i] = (thud + slap + tail) * Mathf.Clamp01(t / 0.002f);
            }

            Normalize(samples, 0.88f);
            return BuildClip("Placeholder_DoorSlam", samples);
        }

        private static AudioClip CreateDistantThump()
        {
            const float duration = 0.38f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(6006);

            float phaseLow = 0.0f;
            float phaseMid = 0.0f;
            float lpHi = 0.0f;
            float lpLo = 0.0f;
            float aHi = OnePoleAlpha(650.0f);
            float aLo = OnePoleAlpha(140.0f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)sampleCount;

                // Strong 80-400 Hz knock + thud body so laptop speakers clearly hear upstairs steps.
                float fLow = Mathf.Lerp(130.0f, 80.0f, Mathf.Sqrt(u));
                float fMid = Mathf.Lerp(290.0f, 145.0f, Mathf.Sqrt(u));
                phaseLow += (2.0f * Mathf.PI * fLow) / SampleRate;
                phaseMid += (2.0f * Mathf.PI * fMid) / SampleRate;

                float attack = Mathf.Clamp01(t / 0.008f);
                float body = (Mathf.Sin(phaseLow) * Mathf.Exp(-t * 11.0f)) + (Mathf.Sin(phaseMid) * Mathf.Exp(-t * 22.0f) * 0.7f);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpHi += aHi * (white - lpHi);
                lpLo += aLo * (lpHi - lpLo);
                float knock = (lpHi - lpLo) * Mathf.Exp(-t * 40.0f) * 1.5f;

                samples[i] = (body + knock) * attack;
            }

            Normalize(samples, 0.85f);
            return BuildClip("Placeholder_DistantThump", samples);
        }

        private static AudioClip CreateEntityStep()
        {
            const float duration = 0.24f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(7007);

            float phaseLow = 0.0f;
            float phaseMid = 0.0f;
            float lpHi = 0.0f;
            float lpLo = 0.0f;
            float aHi = OnePoleAlpha(900.0f);
            float aLo = OnePoleAlpha(160.0f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)sampleCount;

                // Heavier, lower-pitched stride than player footsteps, with 85-260 Hz punch for laptop speakers.
                float fLow = Mathf.Lerp(118.0f, 64.0f, Mathf.Sqrt(u));
                float fMid = Mathf.Lerp(240.0f, 110.0f, Mathf.Sqrt(u));
                phaseLow += (2.0f * Mathf.PI * fLow) / SampleRate;
                phaseMid += (2.0f * Mathf.PI * fMid) / SampleRate;

                float attack = Mathf.Clamp01(t / 0.005f);
                float body = (Mathf.Sin(phaseLow) * Mathf.Exp(-t * 16.0f)) + (Mathf.Sin(phaseMid) * Mathf.Exp(-t * 28.0f) * 0.55f);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpHi += aHi * (white - lpHi);
                lpLo += aLo * (lpHi - lpLo);
                float scuff = (lpHi - lpLo) * Mathf.Exp(-t * 36.0f) * 1.1f;

                samples[i] = (body + scuff) * attack;
            }

            Normalize(samples, 0.85f);
            return BuildClip("Placeholder_EntityStep", samples);
        }

        private static AudioClip CreateHeartbeat()
        {
            // ~1 s seamless double-thump ("lub-dub") with mid-low harmonics so it reads on laptop speakers.
            const float duration = 1.0f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float lub = HeartbeatPulse(t, 0.06f, 0.11f, 88.0f, 140.0f, 1.0f);
                float dub = HeartbeatPulse(t, 0.30f, 0.09f, 76.0f, 122.0f, 0.72f);
                samples[i] = lub + dub;
            }

            Normalize(samples, 0.82f);
            return BuildClip("Placeholder_Heartbeat", samples);
        }

        private static float HeartbeatPulse(float t, float start, float width, float freqLow, float freqHigh, float gain)
        {
            float dt = t - start;
            if (dt < 0.0f || dt > width * 2.5f)
            {
                return 0.0f;
            }

            float attack = Mathf.Clamp01(dt / 0.012f);
            float decay = Mathf.Exp(-dt / (width * 0.45f));
            float env = attack * decay * gain;
            float s = Mathf.Sin(2.0f * Mathf.PI * freqLow * dt) + (0.45f * Mathf.Sin(2.0f * Mathf.PI * freqHigh * dt));
            return s * env;
        }

        private static AudioClip CreateLowDrone()
        {
            // 8 s seamless loop using detuned low sines with exact integer cycle counts.
            const float duration = 8.0f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];

            // Integer cycle counts over 8 s guarantee a click-free loop seam.
            float f1 = 73.0f;     // 584 cycles
            float f2 = 73.5f;     // 588 cycles (slow 0.5 Hz beating)
            float f3 = 109.75f;   // 878 cycles (fifth harmonic for tension & speaker audibility)
            float f4 = 110.25f;   // 882 cycles
            float lfoFreq = 0.25f; // 2 cycles

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float lfo = 0.78f + (0.22f * Mathf.Sin(2.0f * Mathf.PI * lfoFreq * t));
                float voice =
                    (Mathf.Sin(2.0f * Mathf.PI * f1 * t) * 0.42f) +
                    (Mathf.Sin(2.0f * Mathf.PI * f2 * t) * 0.38f) +
                    (Mathf.Sin(2.0f * Mathf.PI * f3 * t) * 0.22f) +
                    (Mathf.Sin(2.0f * Mathf.PI * f4 * t) * 0.18f);
                samples[i] = voice * lfo;
            }

            Normalize(samples, 0.55f);
            return BuildClip("Placeholder_LowDrone", samples);
        }

        private static AudioClip CreatePhoneRing()
        {
            // Classic two-tone landline ring (440 + 480 Hz) with 18 Hz mechanical Warble, 2 s on / 2 s silent.
            const float duration = 4.0f;
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                if (t > 1.85f)
                {
                    samples[i] = 0.0f;
                    continue;
                }

                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((1.85f - t) / 0.04f);
                float warble = 0.55f + (0.45f * Mathf.Sin(2.0f * Mathf.PI * 18.0f * t));
                float tone = (Mathf.Sin(2.0f * Mathf.PI * 440.0f * t) + Mathf.Sin(2.0f * Mathf.PI * 480.0f * t)) * 0.5f;
                samples[i] = tone * warble * env;
            }

            Normalize(samples, 0.72f);
            return BuildClip("Placeholder_PhoneRing", samples);
        }

        private static void Normalize(float[] samples, float targetPeak)
        {
            float maxAbs = 0.0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float abs = Mathf.Abs(samples[i]);
                if (abs > maxAbs)
                {
                    maxAbs = abs;
                }
            }

            if (maxAbs <= 0.0001f)
            {
                return;
            }

            float scale = targetPeak / maxAbs;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= scale;
            }
        }

        private static AudioClip BuildClip(string clipName, float[] samples)
        {
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
