using System;
using System.IO;
using UnityEngine;

namespace PlayBarn
{
    [Serializable]
    public sealed class BarnSettings
    {
        public float master = 0.82f;
        public float music = 0.66f;
        public float effects = 0.9f;
        public float sensitivity = 1f;
        public bool invertY;
        public bool fullscreen;
    }

    [Serializable]
    public sealed class SaveGame
    {
        public int unlockedNight = 1;
        public bool openingAdvertSeen;

        internal bool CanShowOpeningAdvert => !openingAdvertSeen && unlockedNight == 1 &&
            (testimonies | tapes | tapesUnlocked | camcorderClues | clearedNights | endings |
             filedEvidence | reelPins | mascotApproaches | mascotCaptures | approaches | catches) == 0;
        public int testimonies;
        public int tapes;
        public int tapesUnlocked;
        public int camcorderClues;
        public int clearedNights;
        public int endings;
        public int filedEvidence;
        public int reelPins;
        public int mascotApproaches;
        public int mascotCaptures;
        public int approaches, catches;
        public BarnSettings settings = new BarnSettings();

        internal bool FileMascotEncounter(Mascot mascot, bool caught)
        {
            ref int recorded = ref (caught ? ref mascotCaptures : ref mascotApproaches);
            int bit = 1 << (int)mascot;
            if ((recorded & bit) != 0)
                return false;
            recorded |= bit;
            return true;
        }

        internal bool HasMascotEncounter(Mascot mascot, bool caught) =>
            ((caught ? mascotCaptures : mascotApproaches) & (1 << (int)mascot)) != 0;

        internal bool ArcadeReelUnlocked => (reelPins & ReelAnomalies.All) == ReelAnomalies.All;
        internal bool ArcadeTestimoniesFiled => (endings & 1) != 0;
        internal void FileArcadeTestimonies() => endings |= 1;
        internal bool OfficeEvidenceFiled => (endings & 2) != 0;
        internal void FileOfficeEvidence() => endings |= 2;
        internal bool HasReelPin(int cue) => (reelPins & (1 << cue)) != 0;
        internal void PinReelFrame(int cue) => reelPins |= 1 << cue;

        private static string SavePath => Path.Combine(Application.persistentDataPath, "watchman.json");

        public bool HasTestimony(int night) => (testimonies & Bit(night)) != 0;
        public bool HasTape(int night) => (tapes & Bit(night)) != 0;
        public void UnlockTape(int night) => tapesUnlocked |= Bit(night);
        public bool TapeUnlocked(int night) => (tapesUnlocked & Bit(night)) != 0;
        public void WatchTape(int night)
        {
            UnlockTape(night);
            tapes |= Bit(night);
        }
        internal void FileEvidence(int slot, Evidence item) => filedEvidence |= EvidenceBit(slot, item);

        internal bool HasFiledEvidence(int slot, Evidence item) =>
            (filedEvidence & EvidenceBit(slot, item)) != 0 || (clearedNights & Bit(slot)) != 0 ||
            item == Evidence.Tape && TapeUnlocked(slot);

        private static int EvidenceBit(int slot, Evidence item) =>
            1 << ((slot - 1) * ObjectiveTracker.Total + (int)item);

        internal bool HasRecording(int shift, int index) => (camcorderClues & RecordingBit(shift, index)) != 0;

        internal void RecordClue(int shift, int index) => camcorderClues |= RecordingBit(shift, index);

        internal int RecordingCount(int shift)
        {
            int count = 0;
            for (int i = 0; i < 3; i++)
                if (HasRecording(shift, i))
                    count++;
            return count;
        }

        private static int RecordingBit(int shift, int index) => 1 << ((shift - 1) * 3 + index);

        public void ClearNight(int night, int maximum)
        {
            clearedNights |= Bit(night);
            unlockedNight = Mathf.Max(unlockedNight, Mathf.Min(night + 1, maximum));
        }

        private static int Bit(int night) => 1 << (night - 1);

        public static SaveGame Load(string file = null)
        {
            file ??= SavePath;
            foreach (string candidate in new[] { file, file + ".bak" })
            {
                try
                {
                    if (!File.Exists(candidate))
                        continue;
                    var save = new SaveGame();
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(candidate), save);
                    save.settings ??= new BarnSettings();
                    save.tapesUnlocked |= save.tapes;
                    save.mascotApproaches |= save.approaches;
                    save.mascotCaptures |= save.catches;
                    save.approaches = save.catches = 0;
                    save.unlockedNight = Mathf.Clamp(save.unlockedNight, 1, 6);
                    save.settings.master = Mathf.Clamp01(save.settings.master);
                    save.settings.music = Mathf.Clamp01(save.settings.music);
                    save.settings.effects = Mathf.Clamp01(save.settings.effects);
                    save.settings.sensitivity = Mathf.Clamp(save.settings.sensitivity, 0.25f, 2.5f);
                    return save;
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                    exception is ArgumentException)
                {
                    Debug.LogWarning(exception.Message);
                }
            }

            return new SaveGame();
        }

        public void Write(string file = null)
        {
            file ??= SavePath;
            string temporary = file + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(temporary, JsonUtility.ToJson(this, true));
                if (File.Exists(file))
                    File.Replace(temporary, file, file + ".bak");
                else
                    File.Move(temporary, file);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning(exception.Message);
            }
        }
    }
}
