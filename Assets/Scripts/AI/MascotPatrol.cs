using UnityEngine;

namespace PlayBarn
{
    public sealed class MascotPatrol
    {
        public readonly Mascot Id;
        public readonly Vector3[] Stops;
        internal MascotPatrol(Mascot id, params Vector3[] stops)
        {
            Id = id;
            Stops = stops;
        }

        public static MascotPatrol[] Arcade() => new[]
        {
            new MascotPatrol(Mascot.Barnaby,
                Point(7.1f, 14.1f), Point(3.6f, 16.1f), Point(-8.7f, 16), Point(-10, 18.9f),
                Point(-19, 17.4f), Point(-28.3f, 16.2f), Point(-29.1f, 11), Point(-29.2f, 7.5f),
                Point(-10, 5), Point(3.5f, 12.1f)),
            new MascotPatrol(Mascot.Pip,
                Point(22.7f, 9.9f), Point(26.4f, 9.9f), Point(41.5f, 5.2f), Point(46, 5.6f),
                Point(54.2f, 4.8f), Point(58.1f, 4.4f), Point(58.1f, 17.3f), Point(55.6f, 16.4f),
                Point(45.6f, 18.1f), Point(41.2f, 17.2f)),
            new MascotPatrol(Mascot.Hollow,
                Point(19.7f, 13.7f), Point(25, 13.8f), Point(21.85f, 18.9f), Point(7.4f, 33.35f),
                Point(8.4f, 34.35f), Point(7.6f, 42.1f), Point(8.75f, 43.1f), Point(22.45f, 33.7f),
                Point(13.1f, 49), Point(15.4f, 52.8f), Point(13, 53.3f)),
            new MascotPatrol(Mascot.Milo,
                Point(43.5f, 19), Point(45.6f, 16), Point(54.4f, 18.9f), Point(57.6f, 19.4f),
                Point(59.2f, 25.5f), Point(55, 26.8f), Point(49.3f, 26.1f), Point(42.7f, 26.5f),
                Point(35.3f, 26.2f), Point(32.5f, 26.8f))
        };

        private static Vector3 Point(float x, float z) => new Vector3(x, 0, z);
    }
}
