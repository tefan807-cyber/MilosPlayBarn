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

        internal void Register(AudioClip clip) => clips.Add(clip.name, clip);

        public AudioClip Clip(string id)
        {
            if (!clips.TryGetValue(id, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + id);
                if (clip == null)
                    throw new System.InvalidOperationException("Missing audio resource " + id);
                clips.Add(id, clip);
            }
            return clip;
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
            source.clip = Clip(id);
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
