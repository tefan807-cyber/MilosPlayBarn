using System.Collections.Generic;
using UnityEngine;

namespace PlayBarn
{
    internal sealed class ArcadeVoiceDirector
    {
        private const string Folder = "Audio/ArcadeMascots/";
        private readonly BarnGame game;
        private readonly AudioSource capture;
        private readonly Queue<Kill> kills = new Queue<Kill>();
        private readonly int[] spoken = new int[2];
        private bool playingScare;
        internal string CaptureClip => capture.clip != null ? capture.clip.name : string.Empty;
        internal bool CapturePlaying => capture.isPlaying;

        internal ArcadeVoiceDirector(BarnGame owner)
        {
            game = owner;
            capture = BarnAudio.CreateSource("Arcade capture speech", game.transform, Vector3.zero, false);
            capture.ignoreListenerPause = true;
        }

        internal static AudioClip Clip(string name) => BarnAudio.OptionalClip(Folder + name);

        internal bool Available(ArcadeStatueKind kind, int line) => (spoken[(int)kind] & 1 << line) == 0;

        private AudioClip Take(ArcadeStatueKind kind, int line)
        {
            if (!Available(kind, line))
                return null;
            AudioClip clip = Clip(kind + "_v2_" + line);
            if (clip != null)
                spoken[(int)kind] |= 1 << line;
            return clip;
        }

        internal void Speak(AudioSource source, ArcadeStatueKind kind, int line)
        {
            if (source.isPlaying || !Available(kind, line))
                return;
            source.clip = Take(kind, line);
            source.volume = 0.44f * game.Save.settings.effects;
            BarnAudio.PlayConfigured(source);
        }

        internal void ResetNight()
        {
            System.Array.Clear(spoken, 0, spoken.Length);
        }

        internal void Catch(ArcadeStatueKind kind)
        {
            // Reserve the kill line when the catch occurs, independently of the earlier speech.
            AudioClip line = Take(kind, kind == ArcadeStatueKind.Claw ? 5 : 4);
            kills.Enqueue(new Kill(kind, line));
            Tick();
        }

        internal void Tick()
        {
            if (capture.isPlaying)
                return;
            if (playingScare)
            {
                playingScare = false;
                capture.clip = pendingLine;
                pendingLine = null;
                capture.volume = 0.44f * game.Save.settings.effects;
                BarnAudio.PlayConfigured(capture);
                if (capture.clip != null)
                    return;
            }
            if (kills.Count == 0)
                return;
            Kill kill = kills.Dequeue();
            capture.clip = Clip(kill.Kind == ArcadeStatueKind.Claw ? "Claw_Jumpscare" : "Switch_ElectricalScreech");
            capture.volume = game.Save.settings.effects;
            pendingLine = kill.Line;
            playingScare = true;
            BarnAudio.PlayConfigured(capture);
        }

        private AudioClip pendingLine;
        private readonly struct Kill
        {
            internal readonly ArcadeStatueKind Kind;
            internal readonly AudioClip Line;
            internal Kill(ArcadeStatueKind kind, AudioClip line) { Kind = kind; Line = line; }
        }
    }
}
