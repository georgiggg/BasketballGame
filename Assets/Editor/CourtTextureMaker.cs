using System.IO;
using UnityEditor;
using UnityEngine;

// Makes the court floor textures from code (noise, grids and random cells), so we don't need any downloaded textures.
// The textures are mostly light grey detail; the court's material color tints them.
public static class CourtTextureMaker
{
    const int Size = 512;
    const string Folder = "Assets/Materials/Textures/Courts";

    [MenuItem("Basketball Demo/Make court textures")]
    public static void MakeAll()
    {
        Directory.CreateDirectory(Folder);
        Save("RubberTiles", RubberTiles());
        Save("SandyConcrete", SandyConcrete());
        Save("MetalPanels", MetalPanels(false));
        Save("MetalPanelsGlow", MetalPanels(true));
        Save("StonePavers", StonePavers());
        Save("ScratchedIce", ScratchedIce());
        AssetDatabase.Refresh();
    }

    // rooftop: rubber sport tiles in a grid, each tile a slightly different shade, with dark gaps and speckles
    static Color[] RubberTiles()
    {
        Color[] pixels = new Color[Size * Size];
        int tile = Size / 8;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int tileX = x / tile;
                int tileY = y / tile;
                float shade = 0.82f + 0.12f * Random01(tileX, tileY);
                bool gap = x % tile < 2 || y % tile < 2;
                float speckle = Random01(x, y) > 0.93f ? 0.08f : 0f;
                float value = gap ? 0.55f : shade + speckle - 0.04f * Noise(x, y, 40f);
                pixels[y * Size + x] = Grey(value);
            }
        }
        return pixels;
    }

    // beach: concrete with sand grains, faded paint patches and a few thin cracks
    static Color[] SandyConcrete()
    {
        Color[] pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float value = 0.86f + 0.1f * Noise(x, y, 90f) - 0.06f * Noise(x, y, 18f);
                if (Random01(x, y) > 0.9f) value -= 0.1f;
                if (Random01(x + 7, y + 3) > 0.97f) value += 0.1f;
                float crack = Mathf.Abs(Noise(x, y, 160f) - 0.5f);
                if (crack < 0.006f) value -= 0.25f;
                pixels[y * Size + x] = Grey(value);
            }
        }
        return pixels;
    }

    // space: big metal panels with dark seams and rivets. The glow version only has the seams, for the emission map.
    static Color[] MetalPanels(bool glowOnly)
    {
        Color[] pixels = new Color[Size * Size];
        int panel = Size / 4;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int px = x % panel;
                int py = y % panel;
                bool seam = px < 3 || py < 3;
                bool rivet = (px > 10 && px < 16 || px > panel - 16 && px < panel - 10)
                          && (py > 10 && py < 16 || py > panel - 16 && py < panel - 10);
                if (glowOnly)
                {
                    pixels[y * Size + x] = seam ? Color.white : Color.black;
                    continue;
                }
                // brushed metal: noise stretched along x
                float brushed = Noise(x * 0.1f, y * 4f, 6f);
                float value = 0.8f + 0.1f * brushed + 0.06f * Random01(x / panel, y / panel);
                if (seam) value = 0.4f;
                if (rivet) value = 1f;
                pixels[y * Size + x] = Grey(value);
            }
        }
        return pixels;
    }

    // underwater: stone pavers (random cells), sand in the gaps, small barnacle dots
    static Color[] StonePavers()
    {
        Color[] pixels = new Color[Size * Size];
        Vector2[] centers = new Vector2[40];
        for (int i = 0; i < centers.Length; i++)
        {
            centers[i] = new Vector2(Random01(i, 1) * Size, Random01(i, 2) * Size);
        }
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                // find the closest and second closest cell center (wrapping around the edges so it tiles)
                float closest = 99999f;
                float second = 99999f;
                int cell = 0;
                for (int i = 0; i < centers.Length; i++)
                {
                    float dx = Mathf.Abs(x - centers[i].x);
                    float dy = Mathf.Abs(y - centers[i].y);
                    dx = Mathf.Min(dx, Size - dx);
                    dy = Mathf.Min(dy, Size - dy);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distance < closest)
                    {
                        second = closest;
                        closest = distance;
                        cell = i;
                    }
                    else if (distance < second)
                    {
                        second = distance;
                    }
                }
                bool gap = second - closest < 5f;
                float value = gap ? 0.62f + 0.1f * Random01(x, y) : 0.8f + 0.12f * Random01(cell, 9) + 0.05f * Noise(x, y, 25f);
                if (!gap && Random01(x + 3, y + 11) > 0.985f) value = 0.98f;
                pixels[y * Size + x] = Grey(value);
            }
        }
        return pixels;
    }

    // ice: cloudy frost plus lots of thin curved skate scratches
    static Color[] ScratchedIce()
    {
        Color[] pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                pixels[y * Size + x] = Grey(0.82f + 0.12f * Noise(x, y, 120f) + 0.05f * Noise(x, y, 30f));
            }
        }
        for (int s = 0; s < 70; s++)
        {
            // each scratch is part of a big circle, like a skater turning
            Vector2 center = new Vector2(Random01(s, 4) * Size, Random01(s, 5) * Size);
            float radius = 60f + Random01(s, 6) * 300f;
            float start = Random01(s, 7) * 360f;
            float length = 20f + Random01(s, 8) * 50f;
            for (float angle = start; angle < start + length; angle += 0.1f)
            {
                float a = angle * Mathf.Deg2Rad;
                int x = Mathf.RoundToInt(center.x + Mathf.Cos(a) * radius);
                int y = Mathf.RoundToInt(center.y + Mathf.Sin(a) * radius);
                x = (x % Size + Size) % Size;
                y = (y % Size + Size) % Size;
                pixels[y * Size + x] = Grey(1f);
            }
        }
        return pixels;
    }

    static Color Grey(float value)
    {
        value = Mathf.Clamp01(value);
        return new Color(value, value, value, 1f);
    }

    // a repeatable random number between 0 and 1 for a pair of whole numbers
    static float Random01(float a, float b)
    {
        float n = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
        return n - Mathf.Floor(n);
    }

    // smooth noise that tiles: Unity's Perlin noise sampled around a circle in each direction
    static float Noise(float x, float y, float scale)
    {
        float u = x / Size * Mathf.PI * 2f;
        float v = y / Size * Mathf.PI * 2f;
        float r = Size / scale;
        return Mathf.PerlinNoise(Mathf.Cos(u) * r + Mathf.Sin(v) * r + 50f, Mathf.Sin(u) * r + Mathf.Cos(v) * r + 50f);
    }

    static void Save(string name, Color[] pixels)
    {
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGB24, true);
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(Folder + "/" + name + ".png", texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }
}
