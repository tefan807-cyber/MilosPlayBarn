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
                Point(7.1f, 14.1f), Point(3.6f, 16.1f), Point(-8.7f, 16), Point(-10, 18.9f),
                Point(-19, 17.4f), Point(-28.3f, 16.2f), Point(-29.1f, 11), Point(-29.2f, 7.5f),
                Point(-10, 5), Point(3.5f, 12.1f)),
            new MascotPatrol(Mascot.Pip, 1.42f, 3.66f, 22, 1.27f, 7.1f, 8.9f, 1.85f,
                Point(22.7f, 9.9f), Point(26.4f, 9.9f), Point(41.5f, 5.2f), Point(46, 5.6f),
                Point(54.2f, 4.8f), Point(58.1f, 4.4f), Point(58.1f, 17.3f), Point(55.6f, 16.4f),
                Point(45.6f, 18.1f), Point(41.2f, 17.2f), Point(24.3f, 12.5f)),
            new MascotPatrol(Mascot.Hollow, 0.93f, 2.92f, 14, 0.93f, 9.7f, 15.1f, 3.15f,
                Point(19.7f, 13.7f), Point(25, 13.8f), Point(21.85f, 18.9f), Point(7.4f, 33.35f),
                Point(8.4f, 34.35f), Point(7.6f, 42.1f), Point(8.75f, 43.1f), Point(22.45f, 33.7f),
                Point(13.1f, 49), Point(15.4f, 52.8f), Point(13, 53.3f)),
            new MascotPatrol(Mascot.Milo, 1.21f, 3.28f, 19, 1.17f, 8.2f, 11.6f, 2.75f,
                Point(43.5f, 19), Point(45.6f, 16), Point(54.4f, 18.9f), Point(57.6f, 19.4f),
                Point(59.2f, 25.5f), Point(55, 26.8f), Point(49.3f, 26.1f), Point(42.7f, 26.5f),
                Point(35.3f, 26.2f), Point(32.5f, 26.8f))
        };

        private static Vector3 Point(float x, float z) => new Vector3(x, 0, z);
    }
}
