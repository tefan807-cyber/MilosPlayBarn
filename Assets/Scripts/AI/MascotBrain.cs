using System;
using UnityEngine;

namespace PlayBarn
{
    internal enum MascotSense { None, Light, Player }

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
        internal virtual float BraceDelay => 16;
        internal virtual bool OpensDoors => true;
        internal virtual bool ChecksHiding => false;
        internal virtual bool RemembersHides => false;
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
        internal virtual MascotSense Sense(FirstPerson player) => MascotSense.None;
        internal virtual float PatrolPause(int stop) => 0.85f;
        internal virtual bool CanInspect(HideSpot spot, HideSpot lastSeen) => false;
        internal virtual bool Control(FirstPerson player, out bool caught)
        {
            caught = false;
            return false;
        }

        internal virtual bool CanCatch(FirstPerson player, MascotSense sense, bool recentSight)
        {
            if (player.IsHidden || !WithinReach(player))
                return false;
            return sense == MascotSense.Player || recentSight &&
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
            Game.Audio.Play("tell_" + Owner.Id, Owner.transform.position + Vector3.up * 1.27f,
                chasing ? 0.68f : 0.52f, chasing ? 1.13f : 1);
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
        internal override bool CanInspect(HideSpot spot, HideSpot lastSeen) => spot.Kind == "locker";
        internal override bool CanCatch(FirstPerson player, MascotSense sense, bool recentSight) =>
            !player.IsHidden && WithinReach(player) &&
            Clear(Owner.transform.position + Vector3.up * 0.75f, player.transform.position + Vector3.up * 0.75f);

        protected override void EnteredZone() => Game.Audio.Play(BarnCues.Knock, Owner.Rig.Face, 0.42f);
    }

    internal sealed class PipBrain : MascotBrain
    {
        private int zoneClicks;
        private float nextZoneClick;
        private float nextChaseClick;

        public PipBrain(Animatronic owner, BarnGame game) : base(owner, game, 1.70f, 4.10f, 1.05f, 8.9f, 13) { }

        internal override bool OpensDoors => false;
        internal override float SpotAngle => 64;
        internal override float PatrolPause(int stop) => 0;

        internal override MascotSense Sense(FirstPerson player)
        {
            if (player.IsHidden)
                return MascotSense.None;

            Transform torch = Owner.Rig.Spotlight;
            Vector3 target = player.Eyes - Vector3.up * 0.21f;
            Vector3 offset = target - torch.position;
            if (offset.sqrMagnitude <= 13 * 13 && Vector3.Dot(torch.forward, offset.normalized) >= 0.848f &&
                Clear(torch.position, target))
                return MascotSense.Player;

            Vector3 light = player.Torch.transform.position;
            return player.Torch.On && (light - torch.position).sqrMagnitude <= 18 * 18 && Clear(torch.position, light)
                ? MascotSense.Light : MascotSense.None;
        }

        protected override void EnteredZone()
        {
            zoneClicks = 8;
            nextZoneClick = Time.time;
        }

        protected override void Ambient(float speed)
        {
            while (zoneClicks > 0 && Time.time >= nextZoneClick)
            {
                Game.Audio.Play(BarnCues.Click, Owner.Rig.Face, 0.38f);
                zoneClicks--;
                nextZoneClick += 0.075f;
                nextChaseClick = Time.time + 0.5f;
            }

            if (Owner.State == MascotState.Chase && Time.time >= nextChaseClick)
            {
                Game.Audio.Play(BarnCues.Click, Owner.Rig.Face, 0.42f);
                nextChaseClick = Time.time + 0.5f;
            }

            LegacyTell(speed, 1.85f);
        }
    }

    internal sealed class HollowBrain : MascotBrain
    {
        private float nextDrag;
        private float nextFoot;

        public HollowBrain(Animatronic owner, BarnGame game) : base(owner, game, 0.95f, 2.60f, 1.25f, 30, 9.7f) { }

        internal override float BraceDelay => 6;
        internal override bool RemembersHides => true;
        internal override bool CanInspect(HideSpot spot, HideSpot lastSeen) => spot == lastSeen;

        internal override MascotSense Sense(FirstPerson player) =>
            !player.IsHidden && (player.transform.position - Owner.transform.position).sqrMagnitude <= 6 * 6 &&
            Clear(Owner.Rig.Face, player.Eyes - Vector3.up * 0.15f) ? MascotSense.Player : MascotSense.None;

        protected override void Ambient(float speed)
        {
            if (speed < 0.13f)
                return;
            if (Time.time >= nextDrag)
            {
                Game.Audio.Play(BarnCues.Drag, Owner.transform.position + Vector3.up * 0.20f, 0.40f, maxDistance: 40);
                nextDrag = Time.time + 1.6f;
            }
            if (Time.time >= nextFoot)
            {
                Game.Audio.Play("foot_Steel1", Owner.transform.position + Vector3.up * 0.14f, 0.45f, 0.56f, maxDistance: 40);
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
            return !Game.IsBarnArcade;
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
                Game.Audio.Play(BarnCues.Music, Owner.Rig.Face, 0.33f);
                nextMusic = Time.time + 5;
            }
            LegacyTell(moved ? 1 : speed, 2.75f);
            moved = false;
        }
    }
}
