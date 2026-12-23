using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BaskiKralligi
{
    public enum Wave { Triangle, Sine, Square }

    /// <summary>Kısa sesleri çalışırken üretir, ses dosyası gerekmez.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        readonly Dictionary<(int, int, int, Wave), AudioClip> clips = new();
        AudioSource src;
        public bool On = true;

        void Awake() { src = GetComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0; }

        public void Blip(float freq, float dur = .08f, Wave wave = Wave.Triangle, float vol = .12f, float slideTo = 0)
        {
            if (!On || !src) return;
            var key = (Mathf.RoundToInt(freq / 20) * 20, Mathf.RoundToInt(dur * 1000), (int)slideTo, wave);
            if (!clips.TryGetValue(key, out var clip) || !clip) clips[key] = clip = Make(key.Item1, dur, wave, slideTo);
            src.PlayOneShot(clip, Mathf.Min(1, vol * 2.5f));
        }

        static AudioClip Make(float f, float dur, Wave wave, float slideTo)
        {
            var d = new float[(int)(Rate * dur)];
            float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / d.Length;
                ph = Mathf.Repeat(ph + (slideTo > 0 ? f * Mathf.Pow(slideTo / f, t) : f) / Rate, 1);
                float w = wave == Wave.Sine ? Mathf.Sin(ph * Mathf.PI * 2) : wave == Wave.Square ? (ph < .5f ? 1 : -1) : 1 - 4 * Mathf.Abs(ph - .5f);
                d[i] = w * Mathf.Pow(.01f, t) * Mathf.Min(1, i / 40f) * (1 - t);
            }
            var c = AudioClip.Create("blip", d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        public void Fanfare() => Run(new float[] { 523, 659, 784, 1047 }, .08f, .18f, Wave.Triangle, .15f);
        public void Cash() => Run(new float[] { 900, 1040, 1180, 1320 }, .045f, .09f, Wave.Sine, .11f);
        void Run(float[] notes, float gap, float dur, Wave w, float vol) { if (On && isActiveAndEnabled) StartCoroutine(Play(notes, gap, dur, w, vol)); }
        IEnumerator Play(float[] notes, float gap, float dur, Wave w, float vol)
        {
            foreach (float f in notes) { Blip(f, dur, w, vol); yield return new WaitForSecondsRealtime(gap); }
        }
    }
}
