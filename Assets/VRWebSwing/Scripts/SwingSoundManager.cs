using UnityEngine;

namespace VRWebSwing
{
    // Two 2D (both-ear) sounds: a wind loop that swells and brightens with speed, and a short "thwip" when a web attaches.
    // Clips are optional; empty slots get short procedural clips generated once at startup.
    public sealed class SwingSoundManager : MonoBehaviour
    {
        public SwingMotor motor;
        public WebRope rope;

        [Header("Wind (speed)")]
        [Tooltip("Looping wind clip. Empty = generated noise.")] public AudioClip windClip;
        [Tooltip("Speed in m/s where the wind starts to be heard.")] [Min(0)] public float windMinSpeed = 10;
        [Tooltip("Speed in m/s where the wind reaches full volume, pitch and brightness.")] [Min(0.1f)] public float windMaxSpeed = 35;
        [Range(0, 1)] public float windMaxVolume = 0.6f;
        [Tooltip("Pitch at the minimum (x) and maximum (y) speed.")] public Vector2 windPitch = new Vector2(0.8f, 1.4f);
        [Tooltip("Low-pass cutoff in Hz at the minimum (x) and maximum (y) speed. Opening it up makes the rising whoosh.")] public Vector2 windCutoff = new Vector2(500, 7000);
        [Tooltip("Seconds to follow a speed change; smooths frame-to-frame jitter.")] [Min(0.01f)] public float windResponse = 0.2f;

        [Header("Web attach")]
        [Tooltip("One-shot clip played when a web attaches. Empty = generated.")] public AudioClip attachClip;
        [Range(0, 1)] public float attachVolume = 0.8f;
        [Tooltip("Stereo pan toward the hand that fired (0 = centre, 1 = that ear only).")] [Range(0, 1)] public float attachPan = 0.35f;
        [Tooltip("Random pitch variation (±) so repeated shots do not sound identical.")] [Range(0, 0.3f)] public float attachPitchJitter = 0.08f;

        AudioSource wind, attach;
        AudioLowPassFilter windFilter;
        float level;
        int lastShots;

        void Awake()
        {
            int rate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            if (!windClip) windClip = CreateWindClip(rate);
            if (!attachClip) attachClip = CreateAttachClip(rate);
            // A low-pass filter affects every source on its GameObject, so each sound gets its own child.
            wind = CreateSource("Wind", windClip, true);
            windFilter = wind.gameObject.AddComponent<AudioLowPassFilter>();
            attach = CreateSource("Web Attach", attachClip, false);
            wind.volume = 0;
            wind.Play();
        }

        void Start() => lastShots = rope ? rope.SuccessfulShots : 0;

        AudioSource CreateSource(string sourceName, AudioClip clip, bool loop)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.clip = clip; source.loop = loop; source.playOnAwake = false;
            source.spatialBlend = 0; // 2D: heard in both ears regardless of head position
            return source;
        }

        void Update()
        {
            if (motor)
            {
                float speed = motor.Paused ? 0 : motor.Velocity.magnitude;
                float target = Mathf.InverseLerp(windMinSpeed, Mathf.Max(windMinSpeed + 0.1f, windMaxSpeed), speed);
                level = Mathf.Lerp(level, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime / windResponse));
                wind.volume = windMaxVolume * level * level; // squared so low speeds stay quiet
                wind.pitch = Mathf.Lerp(windPitch.x, windPitch.y, level);
                windFilter.cutoffFrequency = Mathf.Lerp(windCutoff.x, windCutoff.y, level);
            }
            if (rope && rope.SuccessfulShots != lastShots)
            {
                lastShots = rope.SuccessfulShots;
                attach.panStereo = rope.Owner == SwingHand.Left ? -attachPan : attachPan;
                attach.pitch = 1 + Random.Range(-attachPitchJitter, attachPitchJitter);
                attach.PlayOneShot(attachClip, attachVolume);
            }
        }

        // Filtered noise with two slow gusts per loop. The tail is cross-faded into the head so the loop has no click.
        static AudioClip CreateWindClip(int rate)
        {
            int length = rate * 3, fade = rate / 2;
            var raw = new float[length + fade];
            var random = new System.Random(7);
            float low = 0, lower = 0;
            for (int i = 0; i < raw.Length; ++i)
            {
                float white = (float)(random.NextDouble() * 2 - 1);
                low += (white - low) * 0.12f;
                lower += (low - lower) * 0.35f;
                float gust = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * 2 * (i % length) / length);
                raw[i] = lower * gust;
            }
            var data = new float[length];
            for (int i = 0; i < length; ++i)
            {
                float t = i < fade ? (float)i / fade : 1;
                data[i] = raw[i] * t + (i < fade ? raw[length + i] * (1 - t) : 0);
            }
            return CreateClip("Generated Wind", data, rate);
        }

        // A bright noise burst plus a fast downward chirp: a short "thwip".
        static AudioClip CreateAttachClip(int rate)
        {
            var data = new float[(int)(rate * 0.25f)];
            var random = new System.Random(11);
            float low = 0, phase = 0;
            for (int i = 0; i < data.Length; ++i)
            {
                float time = (float)i / rate;
                float envelope = Mathf.Min(1, time / 0.003f) * Mathf.Exp(-time / 0.045f);
                float white = (float)(random.NextDouble() * 2 - 1);
                low += (white - low) * 0.25f;
                float hiss = white - low; // high-passed noise
                phase += 2 * Mathf.PI * Mathf.Lerp(2600, 500, Mathf.Clamp01(time / 0.08f)) / rate;
                float chirp = Mathf.Sin(phase) * Mathf.Exp(-time / 0.03f);
                data[i] = hiss * envelope + 0.35f * chirp;
            }
            return CreateClip("Generated Web Attach", data, rate);
        }

        static AudioClip CreateClip(string clipName, float[] data, int rate)
        {
            float peak = 0.0001f;
            foreach (float sample in data) peak = Mathf.Max(peak, Mathf.Abs(sample));
            for (int i = 0; i < data.Length; ++i) data[i] *= 0.9f / peak;
            var clip = AudioClip.Create(clipName, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
