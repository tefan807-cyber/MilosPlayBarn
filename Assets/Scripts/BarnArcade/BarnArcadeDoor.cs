using BarnArcade.Environment;
using UnityEngine;

namespace PlayBarn
{
    [RequireComponent(typeof(BarnManualDoor))]
    public sealed class BarnArcadeDoor : Interactable
    {
        private BarnManualDoor door;
        private BarnGame game;
        private float barredUntil;
        private float lastPry = float.NegativeInfinity;
        private float pryStart;

        public bool IsBarred => barredUntil > Time.time;
        public override string Prompt => Words.Get(IsBarred ? "door.barred" :
            door.TargetOpen ? "door.close" : "door.open");
        public override string AlternatePrompt => IsBarred ? string.Empty : Words.Get("door.bar");

        public void Install(BarnGame owner)
        {
            game = owner;
            door = GetComponent<BarnManualDoor>();
        }

        public override void Use(FirstPerson player)
        {
            if (!IsBarred)
                MoveDoor(!door.TargetOpen, NoiseKind.Door);
        }

        public override void Alternate(FirstPerson player)
        {
            if (IsBarred || !game.Tools.ConsumeBar())
                return;
            barredUntil = Time.time + WingDoor.DefaultBarSeconds;
            lastPry = float.NegativeInfinity;
            door.SetOpen(false);
            game.Audio.Play("bar", transform.position, 0.96f);
            game.Noise.Emit(transform.position + Vector3.up, 20, NoiseKind.Door);
            game.Say("tool.braced", 2.4f);
        }

        internal void OpenForTest()
        {
            barredUntil = 0;
            door.SetImmediate(true);
        }

        internal void AllowMascotThrough(Vector3 position, float braceDelay)
        {
            if (door.TargetOpen || (position - transform.position).sqrMagnitude >= 4)
                return;
            if (IsBarred)
            {
                if (braceDelay >= WingDoor.DefaultBarSeconds)
                    return;
                if (Time.time - lastPry > 0.85f)
                    pryStart = Time.time;
                lastPry = Time.time;
                if (Time.time - pryStart < braceDelay)
                    return;
                barredUntil = 0;
            }
            MoveDoor(true);
        }

        private void MoveDoor(bool open, NoiseKind noise = NoiseKind.Other)
        {
            door.SetOpen(open);
            if (door.slideAudio != null)
                door.slideAudio.volume = game.Save.settings.effects * game.Save.settings.master * 0.65f;
            game.Noise.Emit(transform.position + Vector3.up, 7.8f, noise);
        }
    }
}
