using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    internal sealed partial class ArcadeStatue
    {
        // Ordered feed stops. The last one is the office hall.
        private static readonly int[] ClawFeeds = { 0, 3, 4 };
        private static readonly int[] SwitchFeeds = { 1, 2, 4 };
        private float nextAppearance;
        private float pressure;
        private float exposure;
        private int officeStop;
        private int previousFeed = -1;
        private bool previouslyWatched;
        private bool watchedBefore;
        private bool officeVisible;
        private bool breached;
        private Vector3 officeDestination;
        private Vector3 feedOrigin;
        internal bool AtOfficeDoor => Kind == ArcadeStatueKind.Claw && breached;

        internal static ArcadeStatue PlaceOffice(Building world, ArcadeStatueKind kind)
        {
            var node = BarnArt.Node(kind.ToString(), world.Root, new Vector3(4.5f, 0, 3.25f));
            var actor = node.gameObject.AddComponent<ArcadeStatue>();
            actor.world = world;
            actor.Tuning = ArcadeThreatSettings.Load();
            actor.Kind = kind;
            actor.agent = node.GetComponent<NavMeshAgent>();
            actor.agent.enabled = false;
            actor.nextAppearance = actor.Tuning.firstAppearanceSeconds;
            actor.BindPresentation();
            actor.model.Show(false, OfficeCameras.FigureLayer);
            return actor;
        }

        internal void TickOffice(OfficeShift office, float seconds)
        {
            bool active = office.Elapsed >= nextAppearance;
            if (!active || world.Game.TestMode)
            {
                model.Show(false, OfficeCameras.FigureLayer);
                SetTell(false, false, 0);
                AnimateAndSound(0, seconds);
                return;
            }

            int[] feeds = Kind == ArcadeStatueKind.Claw ? ClawFeeds : SwitchFeeds;
            int channel = feeds[officeStop];
            bool watching = office.TabletUp && office.Powered && office.Cameras.Channel == channel && !breached;
            if (!officeVisible)
            {
                officeVisible = true;
                SetFeedPosition(office, channel);
            }
            bool inHall = Kind == ArcadeStatueKind.Claw && officeStop == feeds.Length - 1;
            if (watching || breached || inHall && !office.TabletUp)
            {
                if (world.Game.TeachOfficeMascot(Kind))
                    Cue(Kind == ArcadeStatueKind.Claw ? "claw_creak" : "switch_arc", 0.38f);
                SayOnce(1);
            }

            if (Kind == ArcadeStatueKind.Claw)
                TickOfficeClaw(office, seconds, watching);
            else
                TickOfficeSwitch(office, seconds, watching);

            // Re-evaluate visibility after a step so the actor never flashes onto the old feed.
            bool onFeed = office.TabletUp && office.Powered && office.Cameras.Channel == feeds[officeStop];
            bool inRoomView = breached || Kind == ArcadeStatueKind.Claw && officeStop == feeds.Length - 1 && !office.TabletUp;
            model.Show(officeVisible && (inRoomView || onFeed), inRoomView ? BarnLayers.Mascot : OfficeCameras.FigureLayer);
            Vector3 before = transform.position;
            transform.position = Vector3.MoveTowards(before, officeDestination, Tuning.chaseSpeed * seconds);
            AnimateAndSound(seconds > 0 ? Vector3.Distance(before, transform.position) / seconds : 0,
                seconds, Kind == ArcadeStatueKind.Claw || !watchedBefore);
        }

        private void TickOfficeClaw(OfficeShift office, float seconds, bool watching)
        {
            bool handheld = officeStop == ClawFeeds.Length - 1 && !office.TabletUp && world.Game.Player.Torch.Covers(model.Face.position) &&
                MascotBrain.Clear(world.Game.Player.Eyes, model.Face.position);
            bool lit = handheld || watching && office.Cameras.TorchOn;
            SetTell(lit, true, 1);
            if (handheld)
            {
                SayOnce(4);
                officeDestination = feedOrigin + Vector3.forward * Tuning.handRetreatMetres;
            }
            if (lit)
            {
                exposure += seconds;
                if (exposure >= Tuning.clawLightSeconds)
                {
                    Cue("claw_hiss", 0.58f);
                    SayOnce(2);
                    nextAppearance = office.Elapsed + Tuning.clawResetSeconds;
                    officeVisible = breached = false;
                    officeStop = 0;
                    pressure = exposure = 0;
                    SetTell(false, true, 0);
                }
                return;
            }
            exposure = 0;
            pressure += seconds;
            if (breached)
            {
                officeDestination = new Vector3(3.84f, 0, -0.53f);
                if (office.DoorClosed)
                    office.ReleaseDoor();
                if (pressure >= Tuning.clawOfficeSeconds)
                    world.Game.Caught(this);
                return;
            }
            if (pressure < Tuning.clawFeedSeconds)
                return;
            pressure = 0;
            if (officeStop < ClawFeeds.Length - 1)
            {
                officeStop++;
                SetFeedPosition(office, ClawFeeds[officeStop]);
                PlayStep();
                if (officeStop == ClawFeeds.Length - 1)
                    SayOnce(3);
                return;
            }
            breached = true;
            feedOrigin = new Vector3(3.74f, 0, 0.6f);
            SetOfficePosition(feedOrigin);
            PlayStep();
            Cue("switch_static", 0.43f);
        }

        private void TickOfficeSwitch(OfficeShift office, float seconds, bool watching)
        {
            int feed = office.TabletUp && office.Powered ? office.Cameras.Channel : -1;
            if (previouslyWatched && feed != previousFeed && pressure > 0)
                SayOnce(3);
            previouslyWatched = watching;
            watchedBefore |= watching;
            previousFeed = feed;
            if (!watching)
            {
                SetTell(false, false, 0);
                officeDestination = transform.position;
                return;
            }
            pressure += seconds;
            float fraction = Mathf.Clamp01(pressure / Tuning.switchWatchSeconds);
            SetTell(true, false, fraction);
            officeDestination = feedOrigin + office.Cameras.FeedApproach(feedOrigin) * (fraction * Tuning.watchedStepMetres);
            if (pressure < Tuning.switchWatchSeconds)
                return;
            pressure = 0;
            if (officeStop == SwitchFeeds.Length - 1)
            {
                world.Game.Caught(this);
                return;
            }
            officeStop++;
            SetFeedPosition(office, SwitchFeeds[officeStop]);
            PlayStep();
            SetTell(false, false, 0);
            Cue("switch_slam", 0.49f);
            Cue("switch_static", 0.37f);
            model.MoveSwitch(officeStop % 2 == 0);
            office.PulseSwitchInterference();
            if (officeStop == SwitchFeeds.Length - 1)
                SayOnce(2);
        }

        internal void StopCameraTell() => SetTell(false, false, 0);

        private void SetFeedPosition(OfficeShift office, int channel)
        {
            feedOrigin = office.Cameras.FeedMark(channel);
            SetOfficePosition(feedOrigin);
        }

        internal void ClearOfficeThreat()
        {
            pressure = exposure = 0;
            officeStop = 0;
            officeVisible = breached = previouslyWatched = false;
            nextAppearance = world.Game.Office.Elapsed + Tuning.firstAppearanceSeconds;
            Silence();
        }

        private void SetOfficePosition(Vector3 point)
        {
            officeDestination = point;
            transform.position = point;
            Vector3 facing = world.Game.Player.Eyes - transform.position;
            facing.y = 0;
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(facing);
        }
    }
}
