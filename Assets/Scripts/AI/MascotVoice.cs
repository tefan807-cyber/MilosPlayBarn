using UnityEngine;

namespace PlayBarn
{
    [RequireComponent(typeof(AudioSource))]
    internal sealed class MascotVoice : MonoBehaviour
    {
        internal const float HearingRange = 25f;
        private const float Cooldown = 8f;
        private BarnGame game;
        private AudioClip speech;
        private AudioClip scream;
        private bool pendingScream;
        private bool cinematic;
        private float nextSpeech;
        private float nextScream;
        private float gain;
        private bool footstep;

        internal AudioSource Source { get; private set; }
        internal bool CanPlayCue => !cinematic && !pendingScream && !Source.isPlaying;

        internal void Install(BarnGame owner, Mascot mascot)
        {
            game = owner;
            var library = Resources.Load<MascotVoiceLibrary>("BarnArcade/MascotVoices");
            speech = VoiceClip(library?.speech, mascot, "");
            scream = VoiceClip(library?.screams, mascot, "sc_");

            Source = GetComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.spatialBlend = 1;
            Source.rolloffMode = AudioRolloffMode.Logarithmic;
            Source.minDistance = 2;
            Source.maxDistance = HearingRange;
            Source.dopplerLevel = 0;
            Refresh();
        }

        private static AudioClip VoiceClip(AudioClip[] clips, Mascot id, string prefix)
        {
            int index = (int)id;
            AudioClip clip = clips != null && index < clips.Length ? clips[index] : null;
            return BarnAudio.CheckClip(clip, "BarnArcade/Audio/" + prefix + id.ToString().ToLowerInvariant());
        }

        internal void BeginEncounter()
        {
            if (cinematic || pendingScream || Time.time < nextSpeech ||
                Time.time < nextScream || Source.clip == scream && Source.isPlaying)
                return;

            nextSpeech = Time.time + Cooldown;
            if (speech == null)
            {
                TryScream();
                return;
            }
            pendingScream = true;
            Play(speech, 0.96f);
        }

        internal void Cue(string id, float volume, float pitch = 1, bool isFootstep = false)
        {
            if (CanPlayCue)
                Play(game.Audio.Clip(id), volume, pitch, isFootstep);
        }

        internal void Silence()
        {
            pendingScream = false;
            Source.Stop();
        }

        internal void MountForScare(Transform mouth)
        {
            cinematic = true;
            pendingScream = false;
            Source.Stop();
            transform.SetParent(mouth, false);
            Source.ignoreListenerPause = true;
            Refresh();
        }

        internal void PlayScareCue() => Play(scream, 0.90f);

        private void TryScream()
        {
            if (Time.time < nextScream)
                return;
            nextScream = Time.time + Cooldown;
            nextSpeech = Mathf.Max(nextSpeech, nextScream);
            Play(scream, 0.90f);
        }

        private void Update()
        {
            if (game == null || (!game.IsPlaying && !cinematic))
                return;
            Refresh();
            if (pendingScream && !Source.isPlaying)
            {
                pendingScream = false;
                TryScream();
            }
        }

        private void Play(AudioClip clip, float volume, float pitch = 1, bool isFootstep = false)
        {
            if (clip == null)
                return;
            Source.Stop();
            Source.clip = clip;
            Source.pitch = pitch;
            gain = volume;
            footstep = isFootstep;
            Refresh();
            Source.Play();
        }

        private void Refresh()
        {
            Source.volume = gain * game.Save.settings.effects * (footstep ? game.Listening.FootstepGain : 1f);
            Source.mute = (transform.position - game.Player.Eyes).sqrMagnitude >= HearingRange * HearingRange;
        }
    }
}
