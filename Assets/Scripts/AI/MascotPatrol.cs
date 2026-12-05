using UnityEngine;

namespace PlayBarn
{
    public sealed class MascotPatrol
    {
        public readonly Mascot Id;
        public readonly Vector3[] Stops;
        public readonly float Walk;
        public readonly float Run;
        public readonly float Hearing;
        public readonly float Gain;
        public readonly float Torch;
        public readonly float Persistence;
        public readonly float CallInterval;
        public bool ChecksHiding => Id == Mascot.Barnaby;

        private MascotPatrol(Mascot id, float walk, float run, float hearing, float gain, float torch,
            float persistence, float callInterval, params Vector3[] stops)
        {
            Id = id;
            Walk = walk;
            Run = run;
            Hearing = hearing;
            Gain = gain;
            Torch = torch;
            Persistence = persistence;
            CallInterval = callInterval;
            Stops = stops;
        }

        public static MascotPatrol[] Arcade() => new[]
        {
            new MascotPatrol(Mascot.Barnaby, 1.13f, 3.42f, 17, 1.10f, 8.7f, 13, 2.3f,
                Point(7.08f, 19.9f, 0.19f), Point(5.5f, 14.8f), Point(2.5f, 10.5f),
                Point(3.4f, 5.0f), Point(6.7f, 7.7f), Point(8.4f, 14.8f)),
            new MascotPatrol(Mascot.Pip, 1.42f, 3.66f, 22, 1.27f, 7.1f, 8.9f, 1.85f,
                Point(15.2f, 8.5f), Point(15.8f, 4.0f), Point(18.2f, 2.15f), Point(24.2f, 4.5f),
                Point(24.4f, 8.7f), Point(18.0f, 10.1f), Point(14.1f, 9.4f)),
            new MascotPatrol(Mascot.Hollow, 0.93f, 2.92f, 14, 0.93f, 9.7f, 15.1f, 3.15f,
                Point(25.5f, 14.5f), Point(28.1f, 15.05f), Point(28.5f, 19.0f), Point(23.4f, 20.5f),
                Point(21.7f, 18.55f), Point(22.8f, 13.4f)),
            new MascotPatrol(Mascot.Milo, 1.21f, 3.28f, 19, 1.17f, 8.2f, 11.6f, 2.75f,
                Point(13.9f, 19.3f), Point(18.4f, 19.7f), Point(17.1f, 14.6f), Point(12.8f, 13.05f),
                Point(9.1f, 11.59f), Point(7.97f, 13.9f), Point(9.1f, 16.4f))
        };

        private static Vector3 Point(float x, float z, float y = 0) => new Vector3(x, y, z);
    }
}
