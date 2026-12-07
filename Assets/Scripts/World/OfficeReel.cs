using UnityEngine;

namespace PlayBarn
{
    internal static class ReelAnomalies
    {
        internal const int Count = 3;
        internal const int All = (1 << Count) - 1;
        internal const int ShowEnds = 22 * 60;
        internal const int TapeEnds = 28 * 60 + 10;
        private const int Window = 17;
        private static readonly int[] Timecodes = { 3 * 60 + 12, 11 * 60 + 40, 27 * 60 + 40 };

        internal static int Timecode(int cue) => Timecodes[cue];
        internal static string Clock(float seconds)
        {
            int position = Mathf.FloorToInt(seconds);
            return $"{position / 60:00}:{position % 60:00}";
        }

        internal static int At(float seconds)
        {
            for (int cue = 0; cue < Count; cue++)
                if (Mathf.Abs(seconds - Timecodes[cue]) <= Window)
                    return cue;
            return -1;
        }

        internal static string ArchiveEntry(int cue) =>
            Words.Format("reel.entry", Clock(Timecode(cue)), Words.Get($"reel.evidence.{cue}"));
    }

    internal sealed class OfficeReel
    {
        private const float FastPlayback = 36f;
        private const float DetailPlayback = 9f;
        internal const float ScrubSpeed = 112f;
        private readonly BarnGame game;

        internal OfficeReel(BarnGame game) => this.game = game;

        internal bool Inserted { get; private set; }
        internal bool Playing { get; private set; }
        internal float Position { get; private set; }
        internal bool Ready => Inserted && game.Save.ArcadeReelUnlocked;
        internal int Candidate => ReelAnomalies.At(Position);
        internal bool CanPin => Inserted && !Playing && !Ready && Candidate >= 0 && !game.Save.HasReelPin(Candidate);

        internal void Use()
        {
            if (!Inserted)
            {
                if (!game.Objectives.Complete)
                {
                    game.Say("reel.need_evidence", 3.2f);
                    return;
                }

                Inserted = true;
                Playing = !Ready;
                return;
            }

            if (Ready)
                return;
            if (!Playing && Position >= ReelAnomalies.TapeEnds)
                Position = 0;
            Playing = !Playing;
        }

        internal void Advance(float seconds)
        {
            if (Playing)
                SetPosition(Position + seconds * (Candidate < 0 ? FastPlayback : DetailPlayback));
        }

        internal void Scrub(float direction, float seconds)
        {
            if (!Inserted || Ready || direction == 0)
                return;

            Playing = false;
            SetPosition(Position + direction * seconds * ScrubSpeed);
        }

        internal bool Pin()
        {
            if (!CanPin)
                return false;

            int cue = Candidate;
            game.Save.PinReelFrame(cue);
            Position = ReelAnomalies.Timecode(cue);
            if (Ready)
            {
                game.Save.WatchTape(game.EvidenceSlot);
                game.ReelFiled();
            }
            else
                game.Say("reel.frame_saved", 2.4f);
            game.Store();
            return true;
        }

        private void SetPosition(float next)
        {
            Position = Mathf.Clamp(next, 0, ReelAnomalies.TapeEnds);
            if (Position >= ReelAnomalies.TapeEnds)
                Playing = false;
        }
    }
}
