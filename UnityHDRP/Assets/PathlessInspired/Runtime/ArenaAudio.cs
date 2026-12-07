using UnityEngine;

namespace Canyon
{
    /// <summary>Small synthesized feedback clips; does not require external audio files.</summary>
    public sealed class ArenaAudio : MonoBehaviour
    {
        AudioSource source;
        AudioClip attack, hit, ability;
        float nextHit;
        public bool SoundEnabled = true;
        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0;
            source.volume = .28f;
            attack = Tone("Attack", 320, 190, .09f);
            hit = Tone("Hit", 160, 75, .12f);
            ability = Tone("Ability", 260, 560, .22f);
        }
        static AudioClip Tone(string name, float start, float end, float duration)
        {
            const int rate = 44100;
            int count = Mathf.CeilToInt(duration * rate);
            float[] data = new float[count]; float phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                phase += (start + (end - start) * t) / rate;
                data[i] = Mathf.Sin(phase * 2 * Mathf.PI) * (1 - t) * .7f;
            }
            var clip = AudioClip.Create(name, count, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        public void Attack() { if (SoundEnabled && source) source.PlayOneShot(attack); }
        public void Hit()
        {
            if (!SoundEnabled || !source || Time.unscaledTime < nextHit) return;
            nextHit = Time.unscaledTime + .08f; source.PlayOneShot(hit);
        }
        public void Ability() { if (SoundEnabled && source) source.PlayOneShot(ability); }
        void OnDestroy() { if (attack) Destroy(attack); if (hit) Destroy(hit); if (ability) Destroy(ability); }
    }
}
