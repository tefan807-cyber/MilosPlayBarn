using System;
using UnityEngine;

namespace PlayBarn
{
    public abstract class MascotBrain
    {
        protected readonly Animatronic Owner;
        protected readonly BarnGame Game;
        public float Walk { get; }
        public float Run { get; }
        public float CatchDistance { get; }
        public float Persistence { get; }
        public float TorchRange { get; }
        internal virtual float SpotAngle => 53;
        internal virtual float BraceDelay => float.PositiveInfinity;
        internal virtual bool OpensDoors => true;
        internal virtual bool ChecksHiding => false;
        protected virtual float ZoneLead => 0;
        private int zone = -1;
        private int announced = -1;
        private float nextTell;

        protected MascotBrain(Animatronic owner, BarnGame game, float walk, float run, float catchDistance,
            float persistence, float torchRange)
        {
            Owner = owner;
            Game = game;
            Walk = walk;
            Run = run;
            CatchDistance = catchDistance;
            Persistence = persistence;
            TorchRange = torchRange;
        }

        internal static MascotBrain Install(Animatronic owner, BarnGame game, Mascot id) => id switch
        {
            Mascot.Barnaby => new BarnabyBrain(owner, game),
            Mascot.Pip => new PipBrain(owner, game),
            Mascot.Hollow => new HollowBrain(owner, game),
            Mascot.Milo => new MiloBrain(owner, game),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        internal virtual bool Hears(NoiseEvent sound) => false;
        internal virtual float NoiseSpeed(NoiseEvent sound) => Walk;
        internal virtual void EndVisualChase() { }
        internal virtual float PatrolPause(int stop) => 0.85f;
        internal virtual bool CanInspect(HideSpot spot) => false;
        internal virtual bool Control(FirstPerson player, out bool caught)
        {
            caught = false;
            return false;
        }

        internal virtual bool CanCatch(FirstPerson player, bool visible, bool recentContact)
        {
            if (player.IsHidden || !WithinReach(player))
                return false;
            return visible || recentContact &&
                Clear(Owner.transform.position + Vector3.up * 0.75f, player.Eyes);
        }

        protected bool WithinReach(FirstPerson player) =>
            (player.transform.position - Owner.transform.position).sqrMagnitude <= CatchDistance * CatchDistance;

        internal static bool Clear(Vector3 origin, Vector3 point) =>
            !Physics.Linecast(origin, point, BarnLayers.Occlusion, QueryTriggerInteraction.Ignore);

        internal void Cue(float speed, Vector3 velocity)
        {
            Vector3 position = Owner.transform.position;
            int here = BakedPools.WingAt(position);
            if (here != zone)
            {
                zone = here;
                if (announced != here)
                    AnnounceZone(here);
            }
            if (ZoneLead > 0 && speed > 0.1f)
            {
                int ahead = BakedPools.WingAt(position + velocity * ZoneLead);
                if (ahead != here && ahead != announced)
                    AnnounceZone(ahead);
            }
            Ambient(speed);
        }

        private void AnnounceZone(int wing)
        {
            announced = wing;
            EnteredZone();
        }

        protected virtual void EnteredZone() { }
        protected virtual void Ambient(float speed) { }

        protected void LegacyTell(float speed, float interval)
        {
            if (speed < 0.33f || Time.time < nextTell)
                return;
            bool chasing = Owner.State == MascotState.Chase;
            Owner.Voice.Cue("tell_" + Owner.Id, chasing ? 0.68f : 0.52f, chasing ? 1.13f : 1);
            nextTell = Time.time + interval * (chasing ? 0.51f : 1);
        }
    }

    internal sealed class BarnabyBrain : MascotBrain
    {
        public BarnabyBrain(Animatronic owner, BarnGame game) : base(owner, game, 1.05f, 3.00f, 0.85f, 13, 8.7f) { }

        internal override bool ChecksHiding => true;
        protected override float ZoneLead => 1.5f;

        internal override bool Hears(NoiseEvent sound)
        {
            Vector3 ear = Owner.Rig.Face;
            return NoiseSystem.IsAudible(sound, ear, 24, 1.10f, Clear(ear, sound.Position) ? 1 : 0.50f);
        }

        internal override float NoiseSpeed(NoiseEvent sound) => sound.Radius >= 11 ? Run : Walk;
        internal override float PatrolPause(int stop) => stop % 3 == 0 ? 3.15f : 0.85f;
        internal override bool CanInspect(HideSpot spot) => spot.Kind == "locker";
        internal override bool CanCatch(FirstPerson player, bool visible, bool recentContact) =>
            !player.IsHidden && WithinReach(player) &&
            Clear(Owner.transform.position + Vector3.up * 0.75f, player.transform.position + Vector3.up * 0.75f);

        protected override void EnteredZone() => Owner.Voice.Cue(BarnCues.Knock, 0.42f);
    }

    internal sealed class PipBrain : MascotBrain
    {
        public PipBrain(Animatronic owner, BarnGame game) : base(owner, game, 1.70f, 4.10f, 1.05f, 8.9f, 13) { }

        internal override bool OpensDoors => false;
        internal override float SpotAngle => 64;
        internal override float PatrolPause(int stop) => 0;
    }

    internal sealed class HollowBrain : MascotBrain
    {
        private float nextDrag;
        private float nextFoot;

        public HollowBrain(Animatronic owner, BarnGame game) : base(owner, game, 0.95f, 2.60f, 1.25f, 30, 9.7f) { }

        internal override bool Hears(NoiseEvent sound)
        {
            if (sound.Kind != NoiseKind.Footstep && sound.Kind != NoiseKind.Door &&
                sound.Kind != NoiseKind.HideFidget)
                return false;
            Vector3 ear = Owner.Rig.Face;
            return NoiseSystem.IsAudible(sound, ear, 23, 1.35f, Clear(ear, sound.Position) ? 1f : 0.57f);
        }

        protected override void Ambient(float speed)
        {
            if (speed < 0.13f)
                return;
            if (Time.time >= nextDrag)
            {
                Owner.Voice.Cue(BarnCues.Drag, 0.40f);
                nextDrag = Time.time + 1.6f;
            }
            if (Time.time >= nextFoot)
            {
                Owner.StepSound(Surface.Steel, 0.45f, 0.56f);
                nextFoot = Time.time + 0.9f;
            }
        }
    }

    internal sealed class MiloBrain : MascotBrain
    {
        private static readonly float[] Fan = { 0, -23, 23, -46, 46, -70, 70 };
        private static readonly float[] Advances = { 7.5f, 6, 9 };
        private float nextAdvance;
        private float unwatchedNear = -1;
        private float litSince = -1;
        private float heldUntil;
        private float nextMusic;
        private bool moved;

        public MiloBrain(Animatronic owner, BarnGame game) : base(owner, game, 1.21f, 3.28f, 2.2f, 11.6f, 8.2f)
        {
            nextAdvance = Time.time + 4;
            nextMusic = Time.time + 5;
        }

        internal override bool OpensDoors => false;

        internal override bool Control(FirstPerson player, out bool caught)
        {
            caught = false;
            float now = Time.time;
            if (player.IsHidden)
            {
                UnseenTimer(now);
                litSince = -1;
                return true;
            }
            if (now < heldUntil)
                return true;

            Vector3 eye = Owner.Rig.Face;
            if (InView(player, eye))
            {
                UnseenTimer(now);
                if (!player.Torch.Covers(eye))
                    litSince = -1;
                else if (litSince < 0)
                    litSince = now;
                else if (now - litSince >= 3 && Retreat(player))
                {
                    moved = true;
                    heldUntil = now + 6;
                    nextAdvance = heldUntil;
                    litSince = -1;
                }
                return true;
            }

            litSince = -1;
            float distance = Horizontal(Owner.transform.position - player.transform.position).magnitude;
            if (distance <= 7)
            {
                if (unwatchedNear < 0)
                    unwatchedNear = now;
                else if (now - unwatchedNear >= 1.2f)
                {
                    Vector3 front = player.transform.position + ViewDirection(player) * CatchDistance;
                    caught = Owner.TryReposition(front, 0.36f, point => Clear(player.Eyes, point + Vector3.up * 1.6f));
                }
                return true;
            }

            unwatchedNear = -1;
            if (now >= nextAdvance)
            {
                Advance(player, distance);
                nextAdvance = now + 4;
                return true;
            }
            // In Barn Arcade, the clown walks his route between unseen advances.
            return !Game.IsArcadeWing(Owner.transform.position);
        }

        internal override void EndVisualChase()
        {
            UnseenTimer(Time.time);
            litSince = -1;
        }

        private void UnseenTimer(float now)
        {
            nextAdvance = now + 4;
            unwatchedNear = -1;
        }

        private void Advance(FirstPerson player, float distance)
        {
            Vector3 behind = -ViewDirection(player);
            Vector3 playerPosition = player.transform.position;
            foreach (float step in Advances)
            {
                float radius = distance - step;
                if (radius < 1.1f)
                    continue;
                foreach (float angle in Fan)
                {
                    Vector3 offset = Quaternion.Euler(0, angle, 0) * behind * radius;
                    if (Owner.TryReposition(playerPosition + offset, 0.48f,
                            point =>
                            {
                                float gained = distance - Horizontal(point - playerPosition).magnitude;
                                return gained >= 5.97f && gained <= 9.03f && !InView(player, point + Vector3.up * 1.7f);
                            }))
                    {
                        moved = true;
                        return;
                    }
                }
            }
        }

        private bool Retreat(FirstPerson player)
        {
            Vector3 position = Owner.transform.position;
            Vector3 away = Horizontal(position - player.transform.position).normalized;
            foreach (float angle in Fan)
            {
                Vector3 point = position + Quaternion.Euler(0, angle, 0) * away * 8;
                if (Owner.TryReposition(point, 0.60f))
                    return true;
            }
            return false;
        }

        private static bool InView(FirstPerson player, Vector3 point)
        {
            Vector3 screen = player.View.WorldToViewportPoint(point);
            return screen.z > 0 && screen.x >= 0 && screen.x <= 1 && screen.y >= 0 && screen.y <= 1 &&
                   Clear(player.Eyes, point);
        }

        private static Vector3 ViewDirection(FirstPerson player) =>
            Horizontal(player.View.transform.forward).normalized;

        private static Vector3 Horizontal(Vector3 vector) => Vector3.ProjectOnPlane(vector, Vector3.up);

        protected override void Ambient(float speed)
        {
            if (Time.time >= nextMusic)
            {
                Owner.Voice.Cue(BarnCues.Music, 0.33f);
                nextMusic = Time.time + 5;
            }
            LegacyTell(moved ? 1 : speed, 2.75f);
            moved = false;
        }
    }
}
