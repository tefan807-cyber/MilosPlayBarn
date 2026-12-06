using UnityEngine;

namespace PlayBarn
{
    internal sealed class ShiftAmbience
    {
        private const float DangerRadius = 8f;
        private readonly BarnGame game;
        private readonly AudioSource hum;
        private readonly Animatronic[] mascots;
        private readonly Vector3[] cabinetSources;
        private readonly Vector3[] metalSources;
        internal float NextNoiseAt { get; private set; }
        private bool quiet;

        internal ShiftAmbience(BarnGame game, AudioSource hum, bool alternate)
        {
            this.game = game;
            this.hum = hum;
            mascots = game.World.Root.GetComponentsInChildren<Animatronic>();
            cabinetSources = alternate
                ? new[] { new Vector3(-11, 1, -13), new Vector3(11, 1, -4), new Vector3(0, 1, -17) }
                : new[] { new Vector3(8, 1, 6), new Vector3(20, 1, 10), new Vector3(6, 1, 15) };
            metalSources = alternate
                ? new[] { new Vector3(-27, 1, 17), new Vector3(1, 4, 9), new Vector3(27, 1, 20) }
                : new[] { new Vector3(15, 1, 28), new Vector3(14, 1, 44), new Vector3(8, 1, 18) };
            Schedule(Time.time);
        }

        internal void Tick(float now)
        {
            Vector3 listener = game.Player.transform.position;
            bool near = false;
            foreach (Animatronic mascot in mascots)
                if ((mascot.transform.position - listener).sqrMagnitude < DangerRadius * DangerRadius)
                {
                    near = true;
                    break;
                }

            if (near != quiet)
            {
                quiet = near;
                if (quiet)
                    hum.Pause();
                else
                    hum.UnPause();
            }
            if (now < NextNoiseAt)
                return;

            Schedule(now);
            bool metal = Random.value < 0.5f;
            Vector3[] sources = metal ? metalSources : cabinetSources;
            Vector3 source = sources[Random.Range(0, sources.Length)];
            game.Audio.Play(metal ? BarnCues.DistantMetal : BarnCues.CabinetCrack, source, 0.46f,
                Random.Range(0.89f, 1.08f), maxDistance: 42);
        }

        private void Schedule(float now) => NextNoiseAt = now + Random.Range(15f, 40f);
    }
}
