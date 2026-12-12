using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] AudioClip buttonClick;
        [SerializeField] AudioClip correctLetter;
        [SerializeField] AudioClip wrongLetter;
        [SerializeField] AudioClip wordComplete;
        [SerializeField] AudioClip gameOver;
        [SerializeField] AudioClip music;
        [SerializeField, Range(0f, 1f)] float effectsVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.09f;

        SaveData settings;
        AudioSource effectsSource;
        AudioSource musicSource;
        readonly List<AudioClip> generatedClips = new List<AudioClip>();

        public void Initialize(SaveData data)
        {
            settings = data ?? new SaveData();
            if (effectsSource == null)
            {
                effectsSource = gameObject.AddComponent<AudioSource>();
                effectsSource.playOnAwake = false;
                effectsSource.spatialBlend = 0f;
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
                musicSource.loop = true;
                buttonClick = buttonClick != null ? buttonClick : Tone("UI Click", 0.06f, 660f, 880f);
                correctLetter = correctLetter != null ? correctLetter : Tone("Correct Letter", 0.12f, 740f, 1040f);
                wrongLetter = wrongLetter != null ? wrongLetter : Tone("Wrong Letter", 0.2f, 220f, 120f);
                wordComplete = wordComplete != null ? wordComplete : Tone("Word Complete", 0.45f, 523f, 1047f);
                gameOver = gameOver != null ? gameOver : Tone("Game Over", 0.65f, 330f, 82f);
                music = music != null ? music : Ambient();
                musicSource.clip = music;
            }
            SettingsChanged();
        }

        public void SettingsChanged()
        {
            if (musicSource == null || settings == null) return;
            effectsSource.volume = effectsVolume;
            musicSource.volume = musicVolume;
            if (settings.musicEnabled && musicSource.clip != null)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else musicSource.Stop();
        }

        public void PlayButtonClick() => Play(buttonClick);
        public void PlayCorrectLetter() => Play(correctLetter);
        public void PlayWrongLetter() => Play(wrongLetter);
        public void PlayWordComplete() => Play(wordComplete);
        public void PlayGameOver() => Play(gameOver);
        public void VibrateCorrect() => Vibrate(18);
        public void VibrateWrong() => Vibrate(90);
        public void VibrateGameOver() => Vibrate(220);

        void Play(AudioClip clip)
        {
            if (settings != null && settings.soundEnabled && effectsSource != null && clip != null)
                effectsSource.PlayOneShot(clip);
        }

        void Vibrate(long milliseconds)
        {
            if (settings == null || !settings.vibrationEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                                vibrator.Call("vibrate", effect);
                        }
                        else vibrator.Call("vibrate", milliseconds);
                    }
                }
            }
            catch (Exception)
            {
                // Unity adds the vibration manifest permission for this fallback API.
                Handheld.Vibrate();
            }
#endif
        }

        AudioClip Tone(string clipName, float duration, float startFrequency, float endFrequency)
        {
            const int sampleRate = 22050;
            var samples = new float[Mathf.RoundToInt(duration * sampleRate)];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float progress = (float)i / samples.Length;
                phase += Mathf.Lerp(startFrequency, endFrequency, progress) * 2f * Mathf.PI / sampleRate;
                float envelope = Mathf.Min(progress * 40f, 1f) * Mathf.Pow(1f - progress, 1.4f);
                samples[i] = Mathf.Sin(phase) * envelope * 0.3f;
            }
            var clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            generatedClips.Add(clip);
            return clip;
        }

        AudioClip Ambient()
        {
            const int sampleRate = 22050;
            const int seconds = 8;
            var samples = new float[sampleRate * seconds];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float pulse = 0.55f + 0.45f * Mathf.Cos(2f * Mathf.PI * t / seconds);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 130.75f * t) * 0.4f +
                              Mathf.Sin(2f * Mathf.PI * 196f * t) * 0.25f +
                              Mathf.Sin(2f * Mathf.PI * 261.5f * t) * 0.15f) * pulse * 0.2f;
            }
            var clip = AudioClip.Create("Neon Ambient", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            generatedClips.Add(clip);
            return clip;
        }

        void OnDestroy()
        {
            for (int i = 0; i < generatedClips.Count; i++)
                if (generatedClips[i] != null) Destroy(generatedClips[i]);
            generatedClips.Clear();
        }
    }
}
