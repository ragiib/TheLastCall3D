#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheLastCall.EditorTools.Art
{
    public static class ArtFallbackTextures
    {
        public const string TexturesRoot = "Assets/_Project/Art/Textures";
        private const int Resolution = 512; // Fast, crisp, low VRAM; importer cap 1024.

        private enum PatternType
        {
            WoodPlanks,
            DarkWood,
            Plaster,
            Wallpaper,
            KitchenTile,
            CeilingPlaster,
            Fabric,
            PorchStone,
            GroundDirt
        }

        private struct TextureSetSpec
        {
            public string Folder;
            public PatternType Pattern;
            public Color BaseA;
            public Color BaseB;
            public float RoughnessMin;
            public float RoughnessMax;
            public float NormalStrength;
            public int Seed;

            public TextureSetSpec(string folder, PatternType pattern, Color a, Color b, float rMin, float rMax, float nStr, int seed)
            {
                Folder = folder;
                Pattern = pattern;
                BaseA = a;
                BaseB = b;
                RoughnessMin = rMin;
                RoughnessMax = rMax;
                NormalStrength = nStr;
                Seed = seed;
            }
        }

        public static readonly string[] CategoryFolders =
        {
            "floor_wood",
            "dark_wood",
            "wall_plaster",
            "wallpaper",
            "kitchen_tile",
            "ceiling_plaster",
            "fabric",
            "porch_stone",
            "ground"
        };

        private static readonly TextureSetSpec[] Specs =
        {
            new TextureSetSpec("floor_wood", PatternType.WoodPlanks, new Color(0.24f, 0.16f, 0.11f), new Color(0.14f, 0.09f, 0.06f), 0.65f, 0.86f, 2.2f, 101),
            new TextureSetSpec("dark_wood", PatternType.DarkWood, new Color(0.16f, 0.11f, 0.08f), new Color(0.08f, 0.05f, 0.04f), 0.62f, 0.82f, 1.8f, 202),
            new TextureSetSpec("wall_plaster", PatternType.Plaster, new Color(0.32f, 0.33f, 0.34f), new Color(0.21f, 0.22f, 0.24f), 0.82f, 0.96f, 1.6f, 303),
            new TextureSetSpec("wallpaper", PatternType.Wallpaper, new Color(0.28f, 0.30f, 0.27f), new Color(0.20f, 0.22f, 0.20f), 0.84f, 0.95f, 1.2f, 404),
            new TextureSetSpec("kitchen_tile", PatternType.KitchenTile, new Color(0.34f, 0.35f, 0.36f), new Color(0.13f, 0.14f, 0.15f), 0.48f, 0.88f, 2.6f, 505),
            new TextureSetSpec("ceiling_plaster", PatternType.CeilingPlaster, new Color(0.27f, 0.28f, 0.30f), new Color(0.20f, 0.21f, 0.23f), 0.88f, 0.98f, 1.1f, 606),
            new TextureSetSpec("fabric", PatternType.Fabric, new Color(0.24f, 0.22f, 0.26f), new Color(0.14f, 0.13f, 0.16f), 0.86f, 0.98f, 2.0f, 707),
            new TextureSetSpec("porch_stone", PatternType.PorchStone, new Color(0.26f, 0.27f, 0.29f), new Color(0.16f, 0.17f, 0.19f), 0.78f, 0.95f, 2.4f, 808),
            new TextureSetSpec("ground", PatternType.GroundDirt, new Color(0.12f, 0.13f, 0.11f), new Color(0.06f, 0.07f, 0.06f), 0.85f, 0.98f, 2.8f, 909)
        };

        [MenuItem("TheLastCall/Art/0 Generate Fallback Textures")]
        public static void GenerateFallbackMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before running this menu item.");
                return;
            }

            int generated = GenerateAll(onlyMissing: false);
            AssetDatabase.Refresh();
            Debug.Log($"[Art Fallback] Generated {generated} tileable procedural PBR texture set(s) in '{TexturesRoot}'.");
        }

        public static int GenerateAll(bool onlyMissing)
        {
            int count = 0;
            for (int i = 0; i < Specs.Length; i++)
            {
                TextureSetSpec spec = Specs[i];
                string folder = $"{TexturesRoot}/{spec.Folder}";
                string diffPath = $"{folder}/{spec.Folder}_diffuse.png";
                string normPath = $"{folder}/{spec.Folder}_normal.png";
                string roughPath = $"{folder}/{spec.Folder}_roughness.png";

                if (onlyMissing && File.Exists(diffPath) && File.Exists(normPath))
                {
                    continue;
                }

                Directory.CreateDirectory(folder);
                GenerateSet(spec, diffPath, normPath, roughPath);
                ConfigureTextureImporter(diffPath, isNormal: false, isSRGB: true);
                ConfigureTextureImporter(normPath, isNormal: true, isSRGB: false);
                ConfigureTextureImporter(roughPath, isNormal: false, isSRGB: false);
                count++;
            }

            return count;
        }

        public static void ConfigureTextureImporter(string assetPath, bool isNormal, bool isSRGB)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormal && isSRGB;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        private static void GenerateSet(TextureSetSpec spec, string diffPath, string normPath, string roughPath)
        {
            float[] height = new float[Resolution * Resolution];
            Color[] diffuse = new Color[Resolution * Resolution];
            Color[] rough = new Color[Resolution * Resolution];

            for (int y = 0; y < Resolution; y++)
            {
                float v = y / (float)Resolution;
                for (int x = 0; x < Resolution; x++)
                {
                    float u = x / (float)Resolution;
                    float h = SamplePattern(spec.Pattern, u, v, spec.Seed, out float colorBlend);
                    int idx = (y * Resolution) + x;
                    height[idx] = h;

                    float tintJitter = 0.92f + (0.16f * TileableNoise(u * 4.0f, v * 4.0f, 4, spec.Seed + 17));
                    diffuse[idx] = Color.Lerp(spec.BaseB, spec.BaseA, Mathf.Clamp01(colorBlend)) * tintJitter;
                    diffuse[idx].a = 1.0f;

                    float rVal = Mathf.Lerp(spec.RoughnessMax, spec.RoughnessMin, Mathf.Clamp01(h));
                    rough[idx] = new Color(rVal, rVal, rVal, 1.0f);
                }
            }

            SavePng(diffPath, diffuse);
            SavePng(roughPath, rough);
            SaveNormalFromHeight(normPath, height, spec.NormalStrength);
        }

        private static float SamplePattern(PatternType pattern, float u, float v, int seed, out float colorBlend)
        {
            switch (pattern)
            {
                case PatternType.WoodPlanks:
                {
                    int planks = 6;
                    float plankV = v * planks;
                    int plankIdx = Mathf.FloorToInt(plankV);
                    float localV = plankV - plankIdx;
                    float seamV = Mathf.Min(localV, 1.0f - localV);
                    float offsetU = (plankIdx * 0.37f) % 1.0f;
                    float plankU = (u + offsetU) % 1.0f;
                    float seamU = Mathf.Min(plankU, 1.0f - plankU);
                    float groove = Mathf.Clamp01(Mathf.Min(seamV / 0.03f, seamU / 0.01f));
                    float grain = TileableNoise(u * 3.0f, v * 28.0f + plankIdx * 1.3f, 28, seed);
                    float variation = 0.35f + (0.5f * ((plankIdx * 0.618f) % 1.0f));
                    colorBlend = (grain * 0.45f + variation * 0.55f) * groove;
                    return (0.25f + (0.55f * grain)) * groove;
                }
                case PatternType.DarkWood:
                {
                    float grain = TileableNoise(u * 4.0f, v * 24.0f, 24, seed);
                    float streak = 0.5f + (0.5f * Mathf.Sin((v * 20.0f + grain * 2.4f) * Mathf.PI * 2.0f));
                    colorBlend = Mathf.Lerp(grain, streak, 0.4f);
                    return colorBlend;
                }
                case PatternType.Plaster:
                case PatternType.CeilingPlaster:
                {
                    float n1 = TileableNoise(u * 5.0f, v * 5.0f, 5, seed);
                    float n2 = TileableNoise(u * 13.0f, v * 13.0f, 13, seed + 11);
                    float n3 = TileableNoise(u * 29.0f, v * 29.0f, 29, seed + 23);
                    float h = (n1 * 0.5f) + (n2 * 0.32f) + (n3 * 0.18f);
                    colorBlend = h;
                    return h;
                }
                case PatternType.Wallpaper:
                {
                    float stripe = 0.5f + (0.5f * Mathf.Sin(u * 16.0f * Mathf.PI * 2.0f));
                    float wear = TileableNoise(u * 7.0f, v * 7.0f, 7, seed);
                    float fine = TileableNoise(u * 22.0f, v * 22.0f, 22, seed + 5);
                    colorBlend = (stripe * 0.35f) + (wear * 0.45f) + (fine * 0.2f);
                    return (wear * 0.6f) + (fine * 0.4f);
                }
                case PatternType.KitchenTile:
                {
                    const int tiles = 4;
                    float tu = (u * tiles) % 1.0f;
                    float tv = (v * tiles) % 1.0f;
                    float edge = Mathf.Min(Mathf.Min(tu, 1.0f - tu), Mathf.Min(tv, 1.0f - tv));
                    float grout = Mathf.Clamp01((edge - 0.015f) / 0.03f);
                    float wear = TileableNoise(u * 8.0f, v * 8.0f, 8, seed);
                    int checker = (Mathf.FloorToInt(u * tiles) + Mathf.FloorToInt(v * tiles)) % 2;
                    float tileTone = checker == 0 ? 0.85f : 0.65f;
                    colorBlend = grout * tileTone * (0.8f + (0.2f * wear));
                    return grout * (0.75f + (0.25f * wear));
                }
                case PatternType.Fabric:
                {
                    float warp = 0.5f + (0.5f * Mathf.Sin(u * 64.0f * Mathf.PI * 2.0f));
                    float weft = 0.5f + (0.5f * Mathf.Sin(v * 64.0f * Mathf.PI * 2.0f));
                    float weave = Mathf.Max(warp * 0.7f, weft * 0.7f);
                    float soft = TileableNoise(u * 9.0f, v * 9.0f, 9, seed);
                    colorBlend = (weave * 0.6f) + (soft * 0.4f);
                    return weave;
                }
                case PatternType.PorchStone:
                {
                    float n1 = TileableNoise(u * 6.0f, v * 6.0f, 6, seed);
                    float n2 = TileableNoise(u * 18.0f, v * 18.0f, 18, seed + 7);
                    float slabs = Mathf.Min((u * 2.0f) % 1.0f, (v * 2.0f) % 1.0f);
                    float seam = Mathf.Clamp01(slabs / 0.02f);
                    float h = ((n1 * 0.6f) + (n2 * 0.4f)) * (0.35f + (0.65f * seam));
                    colorBlend = h;
                    return h;
                }
                default: // GroundDirt
                {
                    float n1 = TileableNoise(u * 6.0f, v * 6.0f, 6, seed);
                    float n2 = TileableNoise(u * 16.0f, v * 16.0f, 16, seed + 13);
                    float n3 = TileableNoise(u * 32.0f, v * 32.0f, 32, seed + 31);
                    float h = (n1 * 0.45f) + (n2 * 0.35f) + (n3 * 0.2f);
                    colorBlend = h;
                    return h;
                }
            }
        }

        private static float TileableNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = x - x0;
            float ty = y - y0;
            tx = tx * tx * (3.0f - (2.0f * tx));
            ty = ty * ty * (3.0f - (2.0f * ty));

            int px0 = Mod(x0, period);
            int px1 = Mod(x0 + 1, period);
            int py0 = Mod(y0, period);
            int py1 = Mod(y0 + 1, period);

            float c00 = Hash(px0, py0, seed);
            float c10 = Hash(px1, py0, seed);
            float c01 = Hash(px0, py1, seed);
            float c11 = Hash(px1, py1, seed);

            float nx0 = Mathf.Lerp(c00, c10, tx);
            float nx1 = Mathf.Lerp(c01, c11, tx);
            return Mathf.Lerp(nx0, nx1, ty);
        }

        private static int Mod(int value, int period)
        {
            int r = value % period;
            return r < 0 ? r + period : r;
        }

        private static float Hash(int x, int y, int seed)
        {
            int n = (x * 374761393) + (y * 668265263) + (seed * 1442695041);
            n = (n ^ (n >> 13)) * 1274126177;
            n = n ^ (n >> 16);
            return (n & 0x7FFFFFFF) / (float)0x7FFFFFFF;
        }

        private static void SaveNormalFromHeight(string path, float[] height, float strength)
        {
            Color[] normals = new Color[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            {
                int ym = Mod(y - 1, Resolution);
                int yp = Mod(y + 1, Resolution);
                for (int x = 0; x < Resolution; x++)
                {
                    int xm = Mod(x - 1, Resolution);
                    int xp = Mod(x + 1, Resolution);

                    float dx = (height[(y * Resolution) + xp] - height[(y * Resolution) + xm]) * strength;
                    float dy = (height[(yp * Resolution) + x] - height[(ym * Resolution) + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1.0f).normalized;
                    normals[(y * Resolution) + x] = new Color((n.x * 0.5f) + 0.5f, (n.y * 0.5f) + 0.5f, (n.z * 0.5f) + 0.5f, 1.0f);
                }
            }

            SavePng(path, normals);
        }

        private static void SavePng(string path, Color[] pixels)
        {
            Texture2D tex = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
