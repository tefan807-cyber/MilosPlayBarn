using UnityEngine;

namespace PlayBarn
{
    internal sealed class OfficePhone : Interactable
    {
        internal const int LineSeconds = 4;
        private const double RingPeriod = 3.2;
        private BarnGame game;
        private AudioSource speaker;
        private MeshRenderer indicator;
        private Material lit;
        private Material unlit;
        private double playbackAt = double.PositiveInfinity;
        private double firstRing;
        private double nextPulse;
        private bool ringSecond;
        private bool officeCall;
        internal bool Available { get; private set; }
        internal bool Ringing { get; private set; }
        internal double PlaybackAt => playbackAt;
        internal int Lines => officeCall ? 6 : 8;
        internal string Caption => game.IsPlaying ? LineAt(Time.timeAsDouble) : string.Empty;

        public override string Prompt => Words.Get(Ringing ? "phone.answer" : "phone.replay");

        internal static OfficePhone Place(Building world, Transform desk, Vector3 at)
        {
            BarnArt art = world.Art;
            Transform mount = BarnArt.Node("Office telephone", desk, at);
            mount.gameObject.layer = BarnLayers.Device;
            art.Box("Telephone base", mount, new Vector3(0, 0.067f, 0),
                new Vector3(0.39f, 0.134f, 0.275f), art.Charcoal, true).gameObject.layer = BarnLayers.Device;
            art.Box("Handset grip", mount, new Vector3(0, 0.15f, 0),
                new Vector3(0.27f, 0.045f, 0.084f), art.Trim);
            foreach (int side in new[] { -1, 1 })
                art.Box("Handset cap", mount, new Vector3(side * 0.147f, 0.155f, 0),
                    new Vector3(0.077f, 0.071f, 0.104f), art.Charcoal);
            for (int i = 0; i < 6; i++)
                art.Box("Dial button", mount, new Vector3(-0.055f + (i % 3) * 0.045f, 0.137f, -0.039f - (i / 3) * 0.038f),
                    new Vector3(0.027f, 0.008f, 0.024f), art.Trim);
            Transform lamp = art.Box("Telephone indicator", mount, new Vector3(0.12f, 0.105f, -0.14f),
                new Vector3(0.036f, 0.021f, 0.008f), art.Trim);
            var phone = mount.gameObject.AddComponent<OfficePhone>();
            phone.game = world.Game;
            phone.indicator = lamp.GetComponent<MeshRenderer>();
            phone.lit = art.Brass;
            phone.unlit = art.Trim;
            phone.speaker = BarnAudio.CreateSource("Telephone speaker", mount, mount.position, true);
            phone.speaker.maxDistance = 12f;
            return phone;
        }

        internal void PrepareCall(bool seated, bool ring)
        {
            Available = true;
            officeCall = seated;
            Ringing = ring;
            firstRing = nextPulse = Time.timeAsDouble;
            ringSecond = false;
            if (seated)
                Use(game.Player);
        }

        public override void Use(FirstPerson player)
        {
            if (!Available || !game.IsPlaying)
                return;
            Ringing = false;
            playbackAt = Time.timeAsDouble;
            PlayCue("static", 0.55f, 1f);
        }

        internal void SetTestElapsed(double elapsed) => playbackAt = Time.timeAsDouble - elapsed;

        internal string LineAt(double now)
        {
            double elapsed = now - playbackAt;
            if (elapsed < 0 || elapsed >= Lines * LineSeconds)
                return string.Empty;
            int line = (int)(elapsed / LineSeconds);
            if (!officeCall && line == 5)
                return Words.Format("phone.call.1.5", WingDoor.ReadBarSeconds(game.World?.NearestWingDoor(transform.position)));
            return Words.Get($"phone.call.{(officeCall ? 2 : 1)}.{line}");
        }

        private void Update()
        {
            if (!game.IsPlaying || !Available)
                return;
            double now = Time.timeAsDouble;
            if (Ringing && now >= nextPulse)
            {
                PlayCue(BarnCues.DistantMetal, 0.68f, 1.75f);
                nextPulse = ringSecond ? firstRing + RingPeriod : now + 0.43;
                if (ringSecond)
                    firstRing = nextPulse;
                ringSecond = !ringSecond;
            }
            Material material = Ringing && (now - firstRing + RingPeriod) % RingPeriod < 0.85 ? lit : unlit;
            if (indicator.sharedMaterial != material)
                indicator.sharedMaterial = material;
        }

        private void PlayCue(string key, float gain, float pitch)
        {
            speaker.Stop();
            speaker.clip = game.Audio.Clip(key);
            speaker.volume = gain * game.Save.settings.effects;
            speaker.pitch = pitch;
            BarnAudio.PlayConfigured(speaker);
        }
    }
}
