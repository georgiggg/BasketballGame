using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class StreetMenuGraphic : RawImage
{
    internal enum Design { Wordmark, CourtLines, Brush, Spray, Tape }

    private static readonly Color LetterCream = new Color32(255, 237, 202, 255);
    private static readonly Color LetterOrange = new Color32(255, 135, 53, 255);
    private static readonly Color LetterTeal = new Color32(64, 155, 151, 255);
    private static readonly Color LetterOutline = new Color32(22, 21, 20, 255);

    private static readonly Dictionary<char, Vector2[][]> LetterStrokes = new()
    {
        ['A'] = new[] { Path(0, 0, .23f, .95f, .55f, 1, .83f, .05f), Path(.14f, .38f, .69f, .4f) },
        ['N'] = new[] { Path(.03f, 0, .05f, 1, .77f, .04f, .86f, .96f) },
        ['D'] = new[] { Path(.05f, .01f, .09f, .98f, .56f, .95f, .86f, .71f, .83f, .32f, .54f, .07f, .05f, .01f) },
        ['1'] = new[] { Path(.13f, .74f, .46f, .99f, .51f, .04f), Path(.19f, .04f, .8f, .04f) },
        ['H'] = new[] { Path(.05f, .02f, .06f, .96f), Path(.78f, 0, .8f, .99f), Path(.12f, .52f, .76f, .52f) },
        ['O'] = new[] { Path(.13f, .12f, .04f, .63f, .25f, .99f, .67f, .94f, .84f, .66f, .78f, .21f, .58f, .01f, .13f, .12f) },
        ['P'] = new[] { Path(.06f, .02f, .08f, .95f, .62f, .98f, .8f, .79f, .67f, .57f, .14f, .55f) },
        ['S'] = new[] { Path(.79f, .88f, .63f, .98f, .2f, .94f, .04f, .72f, .18f, .55f, .65f, .45f, .78f, .28f, .61f, .06f, .19f, .04f, .04f, .14f) }
    };

    private static Sprite concrete;
    private Rect bounds;
    private Design design;
    private Color paintTint;
    private Texture2D paint;
    private Vector2 paintedSize;
    private bool configured;

    internal static Sprite Concrete => concrete != null ? concrete : concrete = CreateConcrete();

    internal void Configure(Design kind, Color tint)
    {
        design = kind;
        paintTint = tint;
        raycastTarget = false;
        configured = true;
        RefreshPaint();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        if (configured)
            RefreshPaint();
    }

    protected override void OnDestroy()
    {
        if (paint != null)
            Destroy(paint);
        base.OnDestroy();
    }

    private void RefreshPaint()
    {
        Vector2 size = rectTransform.rect.size;
        if (size.x < 1f || size.y < 1f || (size - paintedSize).sqrMagnitude < 1f)
            return;

        paintedSize = size;
        bounds = new Rect(Vector2.zero, size);
        float scale = Mathf.Min(.85f, 1280f / size.x, 720f / size.y);
        int width = Mathf.Max(1, Mathf.RoundToInt(size.x * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(size.y * scale));
        using var mesh = new VertexHelper();
        DrawPaint(mesh);
        var triangles = new List<UIVertex>(mesh.currentIndexCount);
        mesh.GetUIVertexStream(triangles);
        var pixels = new Color32[width * height];
        Vector2 pixelScale = new Vector2(width / size.x, height / size.y);
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector2 a = Vector2.Scale(triangles[i].position, pixelScale);
            Vector2 b = Vector2.Scale(triangles[i + 1].position, pixelScale);
            Vector2 c = Vector2.Scale(triangles[i + 2].position, pixelScale);
            PaintTriangle(pixels, width, height, a, b, c, triangles[i].color);
        }

        if (paint != null)
            Destroy(paint);
        paint = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = design.ToString(),
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        paint.SetPixels32(pixels);
        paint.Apply(false, true);
        texture = paint;
    }

    private void DrawPaint(VertexHelper mesh)
    {
        switch (design)
        {
            case Design.Wordmark: DrawWordmark(mesh); break;
            case Design.CourtLines: DrawCourtLines(mesh); break;
            case Design.Brush: DrawBrush(mesh); break;
            case Design.Spray: DrawSpray(mesh); break;
            case Design.Tape: DrawTape(mesh); break;
        }
    }

    private void DrawWordmark(VertexHelper mesh)
    {
        Word(mesh, "AND1", .072f, .57f, .77f, .27f, LetterCream);
        Word(mesh, "HOOPS", .028f, .14f, .91f, .285f, LetterOrange);

        // A crown and two flicks sit outside the letterforms like a small hand-painted tag.
        Vector2[] crown = Path(.74f, .875f, .71f, .974f, .782f, .925f, .824f, .987f, .875f, .916f, .944f, .975f, .916f, .86f);
        for (int i = 1; i < crown.Length; i++)
            Stroke(mesh, crown[i - 1], crown[i], 4.6f, LetterOrange);
        Stroke(mesh, new Vector2(.75f, .861f), new Vector2(.907f, .843f), 4.6f, LetterOrange);
        Stroke(mesh, new Vector2(.45f, .016f), new Vector2(.91f, .069f), 7f, LetterTeal);
        Stroke(mesh, new Vector2(.72f, .004f), new Vector2(.949f, .037f), 3.5f, LetterTeal);
    }

    private void Word(VertexHelper mesh, string word, float x, float y, float width, float height, Color fill)
    {
        float advance = width / word.Length;
        float brush = bounds.height * .066f;
        for (int layer = 0; layer < 3; layer++)
        {
            Vector2 offset = layer == 0 ? new Vector2(.011f, -.03f) : Vector2.zero;
            float thickness = layer == 2 ? brush : brush + (layer == 0 ? 15f : 9f);
            Color layerColor = layer == 0 ? LetterTeal : layer == 1 ? LetterOutline : fill;
            for (int letter = 0; letter < word.Length; letter++)
            {
                Vector2 origin = new Vector2(x + letter * advance, y + (letter % 3 - 1) * .016f) + offset;
                foreach (Vector2[] path in LetterStrokes[word[letter]])
                {
                    Vector2 previous = LetterPoint(origin, path[0], advance, height);
                    for (int i = 1; i < path.Length; i++)
                    {
                        Vector2 point = LetterPoint(origin, path[i], advance, height);
                        Stroke(mesh, previous, point, thickness, layerColor, round: true);
                        previous = point;
                    }
                }
            }
        }
    }

    private static Vector2 LetterPoint(Vector2 origin, Vector2 point, float advance, float height) =>
        origin + new Vector2((point.x + point.y * .16f) * advance, point.y * height);

    private void DrawCourtLines(VertexHelper mesh)
    {
        // A fragment of a painted court anchors the texture near the screen edge.
        Vector2 center = new Vector2(.86f, .27f);
        float width = bounds.width;
        float height = bounds.height;
        float radius = Mathf.Min(width, height) * .4f;
        Arc(mesh, center, radius, 68f, 278f, 3.4f, paintTint);
        Arc(mesh, center, radius * .48f, 82f, 270f, 3.2f, paintTint);
        Stroke(mesh, new Vector2(.65f, .12f), new Vector2(.975f, .12f), 3.5f, paintTint);
        Stroke(mesh, new Vector2(.975f, .12f), new Vector2(.975f, .91f), 3.5f, paintTint);
        Stroke(mesh, new Vector2(.015f, .041f), new Vector2(.45f, .041f), 2.7f, paintTint);
        Stroke(mesh, new Vector2(.015f, .041f), new Vector2(.015f, .36f), 2.7f, paintTint);
    }

    private void DrawBrush(VertexHelper mesh)
    {
        // Broken edges and staggered bristles keep the strokes irregular at each size.
        Fill(mesh, paintTint, Path(.045f, .36f, .16f, .27f, .3f, .29f, .49f, .25f, .71f, .38f,
            .98f, .52f, .94f, .63f, .73f, .76f, .45f, .70f, .20f, .81f, .06f, .73f, .015f, .58f));
        uint seed = 17;
        for (int i = 0; i < 28; i++)
        {
            float x = Next(ref seed) * .84f;
            float y = i % 2 == 0 ? Mathf.Lerp(.17f, .4f, Next(ref seed)) : Mathf.Lerp(.65f, .89f, Next(ref seed));
            float length = Mathf.Lerp(.035f, .17f, Next(ref seed));
            Color streak = paintTint;
            streak.a *= Mathf.Lerp(.18f, .63f, Next(ref seed));
            Stroke(mesh, new Vector2(x, y), new Vector2(x + length, y + .02f), Mathf.Max(1f, bounds.height * .023f), streak);
        }
    }

    private void DrawSpray(VertexHelper mesh)
    {
        uint seed = 4289;
        for (int i = 0; i < 271; i++)
        {
            float angle = Next(ref seed) * Mathf.PI * 2f;
            float distance = Mathf.Sqrt(Next(ref seed));
            Vector2 position = new Vector2(.50f + Mathf.Cos(angle) * distance * .475f,
                .50f + Mathf.Sin(angle) * distance * .475f);
            float radius = Mathf.Lerp(.48f, 6.6f, Mathf.Pow(Next(ref seed), 2.8f)) * (1f - distance * .6f);
            Color dot = paintTint;
            dot.a *= (1f - distance * .89f) * Next(ref seed);
            Disc(mesh, ToPixels(position), radius, dot, 5);
        }
    }

    private void DrawTape(VertexHelper mesh)
    {
        Fill(mesh, paintTint, Path(.035f, .11f, .93f, .06f, .98f, .28f, .95f, .49f, 1, .69f,
            .95f, .91f, .04f, .96f, 0, .72f, .035f, .52f, .009f, .30f));
        Color fold = new Color(paintTint.r * .74f, paintTint.g * .74f, paintTint.b * .74f, paintTint.a * .36f);
        Stroke(mesh, new Vector2(.14f, .20f), new Vector2(.88f, .19f), .85f, fold);
        Stroke(mesh, new Vector2(.05f, .76f), new Vector2(.77f, .74f), .85f, fold);
    }

    private void Arc(VertexHelper mesh, Vector2 normalizedCenter, float radius, float start, float end, float size, Color tint)
    {
        Vector2 center = ToPixels(normalizedCenter);
        Vector2 previous = ArcPoint(center, radius, start);
        for (int i = 1; i <= 42; i++)
        {
            Vector2 point = ArcPoint(center, radius, Mathf.Lerp(start, end, i / 42f));
            StrokePixels(mesh, previous, point, size, tint);
            previous = point;
        }
    }

    private static Vector2 ArcPoint(Vector2 center, float radius, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
    }

    private void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color tint, bool round = false)
    {
        start = ToPixels(start);
        end = ToPixels(end);
        StrokePixels(mesh, start, end, width, tint);
        if (round)
        {
            Disc(mesh, start, width * .5f, tint, 8);
            Disc(mesh, end, width * .5f, tint, 8);
        }
    }

    private static void StrokePixels(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color tint)
    {
        Vector2 normal = Vector2.Perpendicular(end - start).normalized * (width * .5f);
        int index = mesh.currentVertCount;
        mesh.AddVert(start - normal, tint, Vector2.zero);
        mesh.AddVert(end - normal, tint, Vector2.zero);
        mesh.AddVert(end + normal, tint, Vector2.zero);
        mesh.AddVert(start + normal, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 2, index + 1);
        mesh.AddTriangle(index, index + 3, index + 2);
    }

    private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color tint, int sides)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        for (int i = 0; i < sides; i++)
            mesh.AddVert(ArcPoint(center, radius, i * 360f / sides), tint, Vector2.zero);
        for (int i = 0; i < sides; i++)
            mesh.AddTriangle(index, index + 1 + (i + 1) % sides, index + 1 + i);
    }

    private void Fill(VertexHelper mesh, Color tint, Vector2[] points)
    {
        int index = mesh.currentVertCount;
        foreach (Vector2 point in points)
            mesh.AddVert(ToPixels(point), tint, Vector2.zero);
        for (int i = 1; i < points.Length - 1; i++)
            mesh.AddTriangle(index, index + i + 1, index + i);
    }

    private static void PaintTriangle(Color32[] pixels, int width, int height, Vector2 a, Vector2 b, Vector2 c,
        Color32 tint)
    {
        float area = Edge(a, b, c);
        if (Mathf.Abs(area) < .001f || tint.a == 0)
            return;

        float direction = Mathf.Sign(area);
        int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)));
        int right = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)));
        int bottom = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)));
        int top = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)));
        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                var sample = new Vector2(x + .5f, y + .5f);
                if (Edge(a, b, sample) * direction < 0f || Edge(b, c, sample) * direction < 0f
                    || Edge(c, a, sample) * direction < 0f)
                    continue;

                int index = y * width + x;
                pixels[index] = BlendPaint(pixels[index], tint);
            }
        }
    }

    private static float Edge(Vector2 a, Vector2 b, Vector2 point)
    {
        return (b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x);
    }

    private static Color32 BlendPaint(Color32 background, Color32 foreground)
    {
        if (background.a == 0 || foreground.a == 255)
            return foreground;

        float visibleBackground = background.a * (1f - foreground.a / 255f);
        float alpha = foreground.a + visibleBackground;
        float coverage = foreground.a / alpha;
        return new Color32((byte)Mathf.Lerp(background.r, foreground.r, coverage),
            (byte)Mathf.Lerp(background.g, foreground.g, coverage),
            (byte)Mathf.Lerp(background.b, foreground.b, coverage), (byte)alpha);
    }

    private Vector2 ToPixels(Vector2 position) =>
        new Vector2(bounds.xMin + position.x * bounds.width, bounds.yMin + position.y * bounds.height);

    private static Vector2[] Path(params float[] coordinates)
    {
        var points = new Vector2[coordinates.Length / 2];
        for (int i = 0; i < points.Length; i++)
            points[i] = new Vector2(coordinates[i * 2], coordinates[i * 2 + 1]);
        return points;
    }

    private static float Next(ref uint state)
    {
        state = unchecked(state * 1664525u + 1013904223u);
        return (state >> 8) * (1f / 16777216f);
    }

    private static Sprite CreateConcrete()
    {
        const int width = 448;
        const int height = 256;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false)
        {
            name = "Concrete Paint Surface",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = new Color32[width * height];
        uint seed = 2801;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float stone = Mathf.PerlinNoise(17f + x * .024f, 7f + y * .031f);
                float pores = Mathf.PerlinNoise(x * .19f, 19f + y * .24f);
                float grain = Next(ref seed);
                float aggregate = grain < .09f ? -45f : (grain - .5f) * 18f;
                byte value = (byte)Mathf.Clamp(153f + stone * 57f + pores * 28f + aggregate, 85f, 255f);
                pixels[y * width + x] = new Color32(value, value, value, 255);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
