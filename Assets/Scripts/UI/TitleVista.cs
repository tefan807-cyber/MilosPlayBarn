using UnityEngine;

namespace PlayBarn
{
    internal sealed class TitleVista
    {
        private readonly Transform stage;
        private readonly Transform camera;
        private readonly float openedAt;

        internal TitleVista(Building world, Camera view)
        {
            BarnArt art = world.Art;
            stage = BarnArt.Node("Distant farm exterior", world.Root, new Vector3(0, 26, 0));
            camera = view.transform;
            openedAt = Time.unscaledTime;

            art.Box("Farmland", stage, new Vector3(0, -0.3f, 8), new Vector3(125, 0.56f, 88), art.Green);
            var barn = BarnArt.Node("Farm building", stage, new Vector3(7, 0, 13));
            art.Box("Barn siding", barn, new Vector3(0, 2.4f, 0), new Vector3(15, 4.8f, 11), art.Wood);
            art.Box("Sliding barn doors", barn, new Vector3(0, 1.97f, -5.53f), new Vector3(5.2f, 3.94f, 0.13f), art.Charcoal);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Box("Roof slope", barn, new Vector3(side * 3.95f, 6.08f, 0),
                    new Vector3(8.95f, 0.24f, 12.4f), art.Trim).localRotation = Quaternion.Euler(0, 0, -side * 25);
                art.Box("Gable wall", barn, new Vector3(side * 1.91f, 5.72f, -5.4f),
                    new Vector3(4.2f, 2.05f, 10.8f), art.Wood).localRotation = Quaternion.Euler(0, 0, -side * 25);
                art.Box("Boarded window", barn, new Vector3(side * 5.1f, 2.57f, -5.56f),
                    new Vector3(1.17f, 1.08f, 0.14f), art.Trim);
            }
            art.Box("Window ember", barn, new Vector3(0, 4.17f, -5.56f),
                new Vector3(0.92f, 0.52f, 0.08f), art.Material(null, 0xb98351, 0, 0.22f));
            art.Shape("Old silo", stage, PrimitiveType.Cylinder, new Vector3(18, 3.2f, 19),
                new Vector3(3.0f, 3.2f, 3.0f), art.Metal);
            art.Shape("Silo cap", stage, PrimitiveType.Sphere, new Vector3(18, 6.3f, 19),
                new Vector3(3.45f, 1.8f, 3.45f), art.Trim);

            for (int post = 0; post < 13; post++)
            {
                float x = post * 2.16f - 18;
                if (x > -1 && x < 4)
                    continue;
                art.Box("Fence post", stage, new Vector3(x, 0.61f, 0), new Vector3(0.15f, 1.22f, 0.19f), art.Wood);
                if (post < 12)
                    art.Box("Fence rail", stage, new Vector3(x + 1.08f, 0.83f, 0),
                        new Vector3(2.16f, 0.11f, 0.12f), art.Wood);
            }

            AddLight("Clouded moon", new Vector3(3, 15, 4), 0xa8cbd4, 3.5f, 40);
            AddLight("Lantern spill", new Vector3(7.8f, 3.9f, 6.1f), 0xb98351, 1.5f, 12);
            view.backgroundColor = BarnArt.Color(0x191e22);
            Frame(openedAt);
        }

        internal void Frame(float now)
        {
            float t = now - openedAt;
            Vector3 at = stage.TransformPoint(new Vector3(-7.4f + Mathf.Sin(t * 0.19f) * 0.8f,
                2.04f + Mathf.Sin(t * 0.21f) * 0.10f, -16.5f - Mathf.Sin(t * 0.11f) * 0.48f));
            Vector3 look = stage.TransformPoint(new Vector3(0.2f + Mathf.Sin(t * 0.12f) * 0.3f, 3.25f, 12));
            camera.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
        }

        private void AddLight(string name, Vector3 at, uint color, float intensity, float range)
        {
            Light light = BarnArt.Node(name, stage, at).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = BarnArt.Color(color);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
