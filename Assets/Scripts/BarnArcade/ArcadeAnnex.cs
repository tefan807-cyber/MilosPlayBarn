using System.Collections.Generic;
using BarnArcade.Environment;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    internal sealed class ArcadeAnnex
    {
        internal const float HallLeft = 0.86f;
        internal const float HallRight = 3.26f;
        internal const float EntranceZ = -13f;
        internal const int SiteCount = 3;
        private const float HallCenter = (HallLeft + HallRight) * 0.5f;
        private readonly Building world;
        private readonly Transform root;
        private readonly BarnManualDoor shutter;
        private readonly BarnManualDoor exit;
        private readonly Transform lever;
        private int recordings;
        internal ArcadeStatue[] Statues { get; private set; }
        internal int Recorded { get; private set; }
        internal PowerCircuit Circuit { get; }
        internal Vector3 Spawn => Point(new Vector3(0, 0, -25));
        internal float SpawnYaw => root.eulerAngles.y;
        internal Vector3 PowerPanel => Point(new Vector3(33, 0, 9));
        internal Vector3 ExitPoint => Point(new Vector3(27, 0, 29.71f));
        internal bool Open => shutter.TargetOpen;
        internal bool PassageClear => shutter.IsOpen;
        internal bool ExitOpen => exit.TargetOpen;
        internal bool ExitClear => exit.IsOpen;

        internal ArcadeAnnex(Building world)
        {
            this.world = world;
            root = BarnArt.Node("Linked Barn Arcade", world.Root, new Vector3(HallCenter, 0, EntranceZ - 30f), 180);
            world.Pools.AttachArcade(root.position);
            Circuit = new PowerCircuit(world.Game.Audio, world.Game.Save.settings, world.Pools, 4);
            new BarnArcadeLevel(world, root, Circuit);

            Transform hall = BarnArt.Node("Arcade lobby passage", world.Root, Vector3.zero);
            world.CrossWall(hall, HallLeft, EntranceZ, -7, world.Art.Green);
            world.CrossWall(hall, HallRight, EntranceZ, -7, world.Art.Green);
            world.Ceiling(hall, new Vector3(HallCenter, 3.5f, -10), new Vector3(2.66f, 0.28f, 6));
            world.Lamp(hall, new Vector3(HallCenter, 3.24f, -9.95f), BarnArt.Color(0x819465), 4f, 0);
            Light guide = BarnArt.Node("Lobby utility light", hall, new Vector3(HallCenter, 3.0f, -10)).gameObject.AddComponent<Light>();
            guide.type = LightType.Point;
            guide.color = BarnArt.Color(0x83956b);
            guide.range = 5f;
            guide.intensity = 1.3f;
            world.Power[0].Register(guide.gameObject);
            shutter = Gate(hall, "Lobby shutter", new Vector3(HallCenter, 0, -7.08f), 0, 2.48f, 2.68f, true);
            world.Sign(hall, "arcade.label.barn_arcade", new Vector3(HallCenter, 2.91f, -7.14f), 180, 2.4f, 0.32f);

            exit = Gate(root, "Locked arcade exit", new Vector3(27, 0, 29.71f), 0, 4.08f, 2.82f, false);
            world.Sign(root, "sign.exit", new Vector3(27, 3.49f, 29.48f), 0, 2.32f, 0.34f);
            var checkpoint = exit.gameObject.AddComponent<ArcadeExit>();
            checkpoint.Install(this);
            world.Art.Box("Exit handle", exit.transform, new Vector3(1.68f, 1.16f, -0.48f),
                new Vector3(0.22f, 0.52f, 0.18f), world.Art.Brass, true);

            Transform panel = BarnArt.Node("Linked arcade power panel", root, new Vector3(33, 1.42f, 9));
            world.Art.Box("Arcade electrical panel", panel, Vector3.zero,
                new Vector3(0.59f, 0.69f, 0.18f), world.Art.Metal);
            lever = BarnArt.Node("Arcade circuit lever", panel, new Vector3(-0.13f, 0, -0.12f));
            lever.gameObject.AddComponent<SwitchableFixture>();
            world.Art.Box("Breaker lever grip", lever, new Vector3(0, 0.08f, 0),
                new Vector3(0.10f, 0.21f, 0.13f), world.Art.Red);
            Transform indicator = world.Art.Box("Arcade power indicator", panel, new Vector3(0.13f, 0.1f, -0.102f),
                new Vector3(0.09f, 0.09f, 0.026f), world.Art.Mint);
            Circuit.Register(indicator.gameObject);
            world.Art.Type(panel, "wing.arcade", new Vector3(0, 0.25f, -0.105f), 0, 0.075f,
                BarnArt.Color(0xb6bf9e), 0.53f);

            for (int i = 0; i < SiteCount; i++)
            {
                Vector3 at = Camcorder.ArcadeSite(i);
                if (i == 0)
                    world.Art.Box("Filed arcade drawing", root, at + Vector3.forward * 0.028f,
                        new Vector3(0.34f, 0.41f, 0.026f), world.Art.Drawing);
                else if (i == 1)
                    world.Art.Box("Office monitor", root, at + Vector3.forward * 0.13f,
                        new Vector3(0.64f, 0.47f, 0.23f), world.Art.Screen);
                else
                    world.Art.Box("Fastened loft plate", root, at + Vector3.forward * 0.038f,
                        new Vector3(0.41f, 0.29f, 0.044f), world.Art.Metal);
                world.Art.Type(root, $"arcade.site.{i}", at + new Vector3(0, 0.32f, -0.045f), 0, 0.095f,
                    BarnArt.Color(0xe7c387), 1.55f);
            }
        }

        internal Vector3 Point(Vector3 local) => root.TransformPoint(local);
        internal bool Contains(Vector3 point) => point.z < EntranceZ;
        internal bool CrossedExit(Vector3 worldPosition)
        {
            Vector3 local = root.InverseTransformPoint(worldPosition);
            return ExitClear && local.z > 30.4f && local.x >= 24.9f && local.x <= 29.1f && local.y < 1.8f;
        }

        internal void FlipPower()
        {
            Circuit.SetPower(!Circuit.On);
            lever.localRotation = Quaternion.Euler(Circuit.On ? 0 : 158, 0, 0);
            world.Game.Audio.Play("switch", lever.position, 0.72f);
        }

        internal void SpawnStatues()
        {
            Statues = new[]
            {
                ArcadeStatue.Place(world, this, ArcadeStatueKind.Claw, new Vector3(0, 0, -3), new Vector3(0, 0, -15),
                    new Vector3(-14, 0, -11), new Vector3(-13, 0, 6), new Vector3(0, 0, 8)),
                ArcadeStatue.Place(world, this, ArcadeStatueKind.Switch, new Vector3(32, 0, 1), new Vector3(33, 0, 9),
                    new Vector3(30, 0, 10), new Vector3(25, 0, 6))
            };
        }

        internal IEnumerable<Vector3> GuardPoints()
        {
            yield return Point(new Vector3(0, 0, -27));
            yield return Point(new Vector3(27, 0, 27.5f));
            yield return Point(new Vector3(-18, 0, -16.28f));
            yield return Point(new Vector3(18, 0, -16.28f));
            foreach (HideSpot hide in world.Hides)
                if (Contains(hide.SearchPoint))
                    yield return hide.SearchPoint;
        }

        internal void OpenPassage(bool immediate = false)
        {
            if (immediate)
                shutter.SetImmediate(true);
            else
                shutter.SetOpen(true);
        }

        internal void OpenExit() => exit.SetOpen(true);
        internal bool HasRecording(int index) => (recordings & (1 << index)) != 0;

        internal bool Record(int index)
        {
            if (HasRecording(index))
                return false;
            recordings |= 1 << index;
            Recorded++;
            return Recorded == SiteCount;
        }

        private BarnManualDoor Gate(Transform parent, string name, Vector3 at, float yaw, float width, float height, bool lift)
        {
            Transform mount = BarnArt.Node(name, parent, at, yaw);
            var door = mount.gameObject.AddComponent<BarnManualDoor>();
            door.closedLocalPosition = Vector3.up * (height * 0.5f);
            door.openLocalPosition = door.closedLocalPosition + (lift ? Vector3.up * height : Vector3.right * (width + 0.10f));
            door.metresPerSecond = lift ? 2.3f : 2.9f;
            door.panel = BarnArt.Node("Moving shutter panel", mount, door.closedLocalPosition);
            door.panel.gameObject.AddComponent<SwitchableFixture>();
            Transform body = world.Art.Box("Corrugated metal", door.panel, Vector3.zero,
                new Vector3(width, height, 0.19f), world.Art.Metal, true);
            door.panelCollider = body.GetComponent<BoxCollider>();
            for (int i = 0; i < 12; i++)
                world.Art.Box("Shutter seam", door.panel, new Vector3(0, height * ((i + 0.5f) / 12 - 0.5f), -0.102f),
                    new Vector3(width, 0.025f, 0.023f), world.Art.Trim);
            var obstacle = door.panel.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(width, height, 0.32f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            door.obstacle = obstacle;
            var audio = BarnAudio.CreateSource("Shutter motor", mount, mount.position, true);
            audio.clip = BarnAudio.OptionalClip("BarnArcade/door_slide");
            audio.loop = true;
            audio.maxDistance = 18;
            audio.volume = world.Game.Save.settings.effects * 0.53f;
            door.slideAudio = audio;
            return door;
        }
    }

    internal sealed class ArcadeExit : Interactable
    {
        private ArcadeAnnex annex;
        internal void Install(ArcadeAnnex area) => annex = area;
        public override string Prompt => Words.Get(annex.ExitClear ? "exit.prompt" :
            annex.ExitOpen ? "arcade.exit_opening" : "arcade.exit_locked");

        public override void Use(FirstPerson player)
        {
            if (annex.ExitClear)
                player.Game.EndFromExit();
            else
                player.Game.Say(annex.ExitOpen ? "arcade.exit_opening" : "arcade.exit_locked", 3.8f);
        }
    }
}
