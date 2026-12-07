using System.Collections.Generic;
using UnityEngine;

namespace PlayBarn
{
    public sealed class PowerCircuit
    {
        private sealed class Speaker
        {
            public AudioSource Source;
            public float Gain;
        }

        private readonly BarnAudio audio;
        private readonly BarnSettings settings;
        private readonly BakedPools pools;
        private readonly List<GameObject> lights = new List<GameObject>();
        private readonly List<Speaker> speakers = new List<Speaker>();
        private readonly int wing;
        public bool On { get; private set; } = true;

        public PowerCircuit(BarnAudio audio, BarnSettings settings, BakedPools pools, int wing)
        {
            this.audio = audio;
            this.settings = settings;
            this.pools = pools;
            this.wing = wing;
        }

        public void Register(GameObject light)
        {
            light.AddComponent<SwitchableFixture>();
            lights.Add(light);
        }

        public void Register(AudioSource speaker, float gain)
        {
            audio.Configure(speaker, "showloop", gain, true, true);
            speakers.Add(new Speaker { Source = speaker, Gain = gain });
        }

        public void StartSpeakers()
        {
            if (!On)
                return;
            foreach (Speaker speaker in speakers)
                BarnAudio.PlayConfigured(speaker.Source);
        }

        public void Refresh()
        {
            foreach (Speaker speaker in speakers)
                speaker.Source.volume = settings.music * speaker.Gain * audio.MusicScale;
        }

        public void Cut() => SetPower(false);

        internal void SetPower(bool on)
        {
            if (On == on)
                return;

            On = on;
            pools.SetPower(wing, on);
            foreach (GameObject light in lights)
                light.SetActive(on);
            if (on)
                StartSpeakers();
            else
                foreach (Speaker speaker in speakers)
                    speaker.Source.Stop();
        }
    }

    public sealed class BreakerBox : Interactable
    {
        public PowerCircuit Circuit;
        public string Location;
        private BarnGame game;
        private GameObject indicator;
        internal bool AccessLampOn => indicator != null && indicator.activeSelf;
        public override string Prompt => AccessLampOn ? Words.Get("reel.enter_arcade") :
            Circuit.On ? Words.Format("breaker.cut", Words.Get(Location)) :
            Words.Get("breaker.spent");

        internal void SetupTransition(BarnGame owner, GameObject readyLamp)
        {
            game = owner;
            indicator = readyLamp;
            indicator.SetActive(false);
        }

        internal void SetReelReady() => indicator.SetActive(true);

        public override void Use(FirstPerson player)
        {
            if (AccessLampOn && game.TryOpenArcadePassage(this))
                return;
            if (!Circuit.On)
                return;

            Circuit.Cut();
            player.Game.Audio.Play("switch", transform.position, 0.82f);
            player.Game.Noise.Emit(transform.position, 10);
            player.Game.Say("tool.blackout", 3.6f);
        }
    }
}
