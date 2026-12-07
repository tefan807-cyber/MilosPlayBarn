using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace PlayBarn
{
    public sealed class BarnTextures : IDisposable
    {
        private const int Size = 64;
        private const int Seed = 1986;
        private readonly Dictionary<string, Texture2D> surfaces = new Dictionary<string, Texture2D>();

        private readonly Dictionary<string, Texture2D> details = new Dictionary<string, Texture2D>();

        public Texture2D Get(string name, out Texture2D detail)
        {
            details.TryGetValue(name, out detail);
            if (surfaces.TryGetValue(name, out Texture2D texture))
                return texture;

            string surface = name switch
            {
                "Plaster" => "Concrete",
                "Terrazzo" => "Checker",
                "Steel" => "Rust",
                "Fabric" or "Carpet" => "Fabric",
                _ => null
            };
            if (surface != null)
            {
                string path = "BarnArcade/Atmosphere/" + surface;
                detail = Resources.Load<Texture2D>(path + "Detail");
                return Resources.Load<Texture2D>(path);
            }

            // Same seed per material makes load order irrelevant.
            var random = new Random(Seed);
            float[] height = name switch
            {
                "Plaster" => Plaster(random),
                "Terrazzo" => Terrazzo(random),
                "Carpet" => Carpet(random),
                "Wood" => Wood(random),
                "Steel" => Steel(random),
                "Fabric" => Fabric(random),
                "Rubber" => Fill((x, y) => 0.33f + 0.045f * Signed(random)),
                "Paper" => Paper(random),
                "Noise" => Fill((x, y) => Unit(random)),
                _ => null
            };
            if (height == null)
                return Resources.Load<Texture2D>("Art/" + name);

            var albedo = new Color32[height.Length];
            bool hasDetail = name != "Noise";
            var packed = hasDetail ? new Color32[height.Length] : null;
            var finish = Finish(name);
            Color low = BarnArt.Color(finish.Low);
            Color high = BarnArt.Color(finish.High);
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int index = Pixel(x, y);
                float value = Mathf.Clamp01(height[index]);
                albedo[index] = hasDetail
                    ? Color.Lerp(low, high, value)
                    : new Color(value, value, value);
                if (!hasDetail)
                    continue;

                float dx = height[Pixel(x + 1, y)] - height[Pixel(x - 1, y)];
                float dy = height[Pixel(x, y + 1)] - height[Pixel(x, y - 1)];
                Vector3 normal = new Vector3(-dx * finish.Relief, -dy * finish.Relief, 1).normalized;
                float smoothness = Mathf.Clamp(finish.Smoothness + (value - 0.55f) * 0.14f, 0.20f, 0.40f);
                packed[index] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f,
                    normal.z * 0.5f + 0.5f, 1 - smoothness);
            }

            texture = Upload(name + " albedo", albedo, false);
            surfaces.Add(name, texture);
            if (hasDetail)
            {
                detail = Upload(name + " normal and roughness", packed, true);
                details.Add(name, detail);
            }
            return texture;
        }

        private static Texture2D Upload(string name, Color32[] pixels, bool linear)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear)
            {
                name = name,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static (uint Low, uint High, float Relief, float Smoothness) Finish(string name) => name switch
        {
            "Wood" => (0x482a1a, 0xb68a55, 1.30f, 0.27f),
            "Steel" => (0x354149, 0x9eadaf, 0.55f, 0.36f),
            "Plaster" => (0x82735e, 0xcfc5ae, 0.90f, 0.25f),
            "Terrazzo" => (0x515253, 0xc1b49f, 0.60f, 0.31f),
            "Carpet" => (0x3f2827, 0x937465, 1.20f, 0.24f),
            "Fabric" => (0x584146, 0xa88d78, 1.00f, 0.24f),
            "Rubber" => (0x242a27, 0x6b7062, 0.78f, 0.26f),
            _ => (0x84735a, 0xe0d0ab, 0.55f, 0.25f)
        };

        public void Dispose()
        {
            foreach (Texture2D texture in surfaces.Values)
                UnityEngine.Object.Destroy(texture);
            foreach (Texture2D texture in details.Values)
                UnityEngine.Object.Destroy(texture);
            surfaces.Clear();
            details.Clear();
        }

        private static float[] Plaster(Random random)
        {
            float[,] broad = Grid(4, 4, random);
            float[,] fine = Grid(8, 8, random);
            float[] pixels = Fill((x, y) => 0.65f + 0.40f * (ValueNoise(broad, x / 16f, y / 16f) - 0.5f)
                + 0.21f * (ValueNoise(fine, x / 8f, y / 8f) - 0.5f) + 0.027f * Signed(random));

            for (int crack = 0; crack < 7; crack++)
            {
                var start = new Vector2(random.Next(Size), random.Next(Size));
                float angle = Unit(random) * Mathf.PI * 2;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var perpendicular = new Vector2(-direction.y, direction.x);
                int length = random.Next(7, 24);
                for (int distance = 0; distance < length; distance++)
                {
                    Vector2 point = start + direction * distance + perpendicular * Mathf.Sin(distance * 0.24f);
                    int index = Pixel(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y));
                    pixels[index] = Mathf.Min(pixels[index], 0.38f + 0.09f * Unit(random));
                }
            }
            return pixels;
        }

        private static float[] Terrazzo(Random random)
        {
            float[] pixels = Fill((x, y) => 0.52f + 0.049f * Signed(random));
            for (int chip = 0; chip < 300; chip++)
            {
                int x = random.Next(Size);
                int y = random.Next(Size);
                int length = random.Next(2, 5);
                int direction = random.Next(2) == 0 ? -1 : 1;
                float stone = 0.68f + 0.29f * Unit(random);
                for (int part = 0; part < length; part++)
                    pixels[Pixel(x + direction * (part % 2), y + part / 2)] = stone;
            }
            return pixels;
        }

        private static float[] Carpet(Random random)
        {
            float[,] fibres = Grid(Size / 4, Size, random);
            return Fill((x, y) =>
            {
                float nap = ValueNoise(fibres, x / 4f, y);
                float weave = x % 4 == 0 || y % 4 == 0 ? -0.056f : 0.032f;
                return 0.38f + 0.19f * (nap - 0.5f) + weave + 0.023f * Signed(random);
            });
        }

        private static float[] Wood(Random random)
        {
            var knots = new Vector2[3];
            for (int index = 0; index < knots.Length; index++)
                knots[index] = new Vector2(10 + index * 21, random.Next(8, Size - 8));

            return Fill((x, y) =>
            {
                float grain = y + 2 * Mathf.Sin(x * Mathf.PI / 32);
                float darkness = 0;
                foreach (Vector2 knot in knots)
                {
                    float dx = Mathf.Abs(x - knot.x) * 0.48f;
                    float dy = Mathf.Abs(y - knot.y);
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float weight = Mathf.Max(0, 1 - radius / 7);
                    grain += 3 * weight * Mathf.Sin(radius * 1.8f);
                    darkness += 0.29f * weight * weight;
                }
                float bands = Mathf.Sin(grain * Mathf.PI / 4) + 0.34f * Mathf.Sin(grain * Mathf.PI * 0.75f);
                return 0.62f + 0.157f * bands - darkness + 0.035f * Signed(random);
            });
        }

        private static float[] Steel(Random random)
        {
            float[,] flecks = Grid(8, Size, random);
            var rows = new float[Size];
            for (int row = 0; row < rows.Length; row++)
                rows[row] = 0.56f + 0.23f * Signed(random);

            return Fill((x, y) => rows[y] + 0.14f * (ValueNoise(flecks, x / 8f, y) - 0.5f));
        }

        private static float[] Fabric(Random random) => Fill((x, y) =>
        {
            bool warp = x % 3 == 0;
            bool weft = y % 3 == 0;
            float thread = warp && weft ? 0.16f : warp ? 0.054f : weft ? 0.093f : -0.062f;
            return 0.59f + thread + 0.067f * Signed(random);
        });

        private static float[] Paper(Random random)
        {
            float[] pixels = Fill((x, y) => 0.90f + 0.05f * Signed(random));
            for (int fibre = 0; fibre < 120; fibre++)
            {
                int x = random.Next(Size);
                int y = random.Next(Size);
                float shade = 0.63f + 0.17f * Unit(random);
                pixels[Pixel(x, y)] = shade;
                pixels[Pixel(x + 1, y + random.Next(2))] = shade + 0.04f;
            }
            return pixels;
        }

        private static float[] Fill(Func<int, int, float> sample)
        {
            var pixels = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[x + y * Size] = sample(x, y);
            return pixels;
        }

        private static float[,] Grid(int width, int height, Random random)
        {
            var grid = new float[width, height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                grid[x, y] = Unit(random);
            return grid;
        }

        private static float ValueNoise(float[,] grid, float x, float y)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            int x1 = (x0 + 1) % grid.GetLength(0);
            int y1 = (y0 + 1) % grid.GetLength(1);
            float u = Mathf.SmoothStep(0, 1, x - x0);
            float v = Mathf.SmoothStep(0, 1, y - y0);
            return Mathf.Lerp(Mathf.Lerp(grid[x0, y0], grid[x1, y0], u),
                Mathf.Lerp(grid[x0, y1], grid[x1, y1], u), v);
        }

        private static int Pixel(int x, int y) => (x & (Size - 1)) + (y & (Size - 1)) * Size;
        private static float Unit(Random random) => (float)random.NextDouble();
        private static float Signed(Random random) => 2 * Unit(random) - 1;
    }
}
