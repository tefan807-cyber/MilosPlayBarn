using System.Collections.Generic;
using UnityEngine;

namespace PlayBarn
{
    public sealed class BarnAudio
    {
        private sealed class Slot
        {
            public AudioSource Source;
            public float Gain;
        }

        private const int Voices = 16;
        private static readonly HashSet<string> missing = new HashSet<string>();
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Slot[] slots = new Slot[Voices];
        private readonly BarnSettings settings;
        private readonly Transform root;
        private int cursor;
        internal float MusicScale { get; set; } = 1f;

        public BarnAudio(Transform root, BarnSettings settings)
        {
            this.root = root;
            this.settings = settings;
            for (int index = 0; index < slots.Length; index++)
                slots[index] = new Slot { Source = CreateSource("Transient " + index, root, Vector3.zero, true) };
            BarnCues.Install(this);
        }

        internal void Register(AudioClip clip)
        {
            if (clip != null)
                clips.TryAdd(clip.name, clip);
        }

        public AudioClip Clip(string id)
        {
            id ??= string.Empty;
            if (!clips.TryGetValue(id, out AudioClip clip))
            {
                clip = OptionalClip("Audio/" + id);
                clips[id] = clip;
            }
            return clip;
        }

        internal static AudioClip OptionalClip(string path) => CheckClip(Resources.Load<AudioClip>(path), path);

        internal static AudioClip CheckClip(AudioClip clip, string label)
        {
            if (clip == null && missing.Add(label))
                Debug.LogWarning("Missing audio clip: [" + label + "]");
            return clip;
        }

        internal static void PlayConfigured(AudioSource source)
        {
            if (source != null && source.clip != null)
                source.Play();
        }

        public static AudioSource CreateSource(string name, Transform parent, Vector3 position, bool spatial)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent);
            node.transform.position = position;
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.2f;
            source.maxDistance = 27f;
            return source;
        }

        public void Play(string id, Vector3 position, float gain = 0.65f, float pitch = 1f, bool spatial = true,
            float maxDistance = 27f)
        {
            AudioClip clip = Clip(id);
            if (clip == null)
                return;

            int index = cursor;
            for (int attempt = 0; attempt < slots.Length; attempt++)
            {
                int candidate = (cursor + attempt) % slots.Length;
                if (!slots[candidate].Source.isPlaying)
                {
                    index = candidate;
                    break;
                }
            }

            cursor = (index + 1) % slots.Length;
            Slot slot = slots[index];
            AudioSource source = slot.Source;
            source.Stop();
            source.transform.position = position;
            source.spatialBlend = spatial ? 1f : 0f;
            source.maxDistance = maxDistance;
            source.pitch = pitch;
            source.volume = gain * settings.effects;
            source.clip = clip;
            source.Play();
            slot.Gain = gain;
        }

        public void Configure(AudioSource source, string id, float gain, bool repeat, bool music)
        {
            source.clip = Clip(id);
            source.loop = repeat;
            source.volume = gain * (music ? settings.music * MusicScale : settings.effects);
        }

        public void Refresh()
        {
            AudioListener.volume = settings.master;
            foreach (Slot slot in slots)
                slot.Source.volume = slot.Gain * settings.effects;
        }

        public void StopEffects()
        {
            foreach (Slot slot in slots)
                slot.Source.Stop();
        }

        public AudioSource NewSource(string name, bool spatial) => CreateSource(name, root, root.position, spatial);
    }
}
