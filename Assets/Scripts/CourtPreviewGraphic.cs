using UnityEngine;
using UnityEngine.UI;

public sealed class CourtPreviewGraphic : MaskableGraphic
{
    private int court;
    private Rect bounds;

    public void SetCourt(int index)
    {
        useLegacyMeshGeneration = false;
        court = index;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        bounds = GetPixelAdjustedRect();
        switch (court)
        {
            case 1: DrawRooftop(mesh); break;
            case 2: DrawBeach(mesh); break;
            default: DrawOriginal(mesh); break;
        }

        DrawCourt(mesh);
    }

    private void DrawOriginal(VertexHelper mesh)
    {
        Gradient(mesh, new Color32(73, 55, 82, 255), new Color32(10, 22, 38, 255));
        Disc(mesh, .73f, .78f, .042f, new Color32(209, 223, 221, 255), 15);
        City(mesh, 0.40f, new Color32(47, 52, 74, 255), new Color32(27, 35, 51, 255),
            new Color32(179, 142, 99, 255));
        Fence(mesh, .08f, .58f, new Color32(101, 116, 126, 255));
        Segment(mesh, .15f, .44f, .15f, .83f, .009f, new Color32(27, 35, 51, 255));
        Segment(mesh, .15f, .83f, .22f, .83f, .010f, new Color32(27, 35, 51, 255));
        Block(mesh, .195f, .811f, .235f, .830f, new Color32(251, 198, 119, 255));
    }

    private void DrawRooftop(VertexHelper mesh)
    {
        Gradient(mesh, new Color32(226, 127, 112, 255), new Color32(87, 70, 110, 255));
        Disc(mesh, .31f, .72f, .084f, new Color32(255, 204, 132, 255), 20);
        City(mesh, .42f, new Color32(119, 88, 115, 255), new Color32(65, 69, 99, 255),
            new Color32(173, 123, 128, 255));
        Block(mesh, 0f, .435f, 1f, .48f, new Color32(95, 70, 91, 255));
        Fence(mesh, .05f, .587f, new Color32(141, 105, 123, 255));
    }

    private void DrawBeach(VertexHelper mesh)
    {
        Gradient(mesh, new Color32(255, 151, 88, 255), new Color32(91, 76, 139, 255));
        Disc(mesh, .52f, .621f, .074f, new Color32(255, 221, 136, 255), 22);
        Block(mesh, 0f, .445f, 1f, .589f, new Color32(73, 113, 139, 255));
        Segment(mesh, 0f, .587f, 1f, .587f, .0025f, new Color32(251, 173, 143, 255));
        for (int line = 0; line < 7; line++)
        {
            float level = line / 6f;
            float width = Mathf.Lerp(.018f, .074f, level);
            float center = .52f + (line * 3 % 5 - 2) * .005f;
            Segment(mesh, center - width, .579f - level * .085f, center + width, .579f - level * .085f,
                .0035f, new Color32(248, 179, 136, 255));
        }
        Shape(mesh, new Color32(223, 165, 110, 255), new Vector2(0f, .442f), new Vector2(1f, .442f),
            new Vector2(1f, .493f), new Vector2(.68f, .469f), new Vector2(.33f, .463f), new Vector2(0f, .509f));
        Palm(mesh, .115f, .752f, .093f);
        Palm(mesh, .204f, .687f, .073f);
        Palm(mesh, .899f, .764f, .080f);
    }

    private void DrawCourt(VertexHelper mesh)
    {
        Color ground = court == 2 ? new Color32(64, 93, 108, 255)
            : court == 1 ? new Color32(72, 77, 105, 255) : new Color32(38, 56, 68, 255);
        Color paint = new Color32(234, 224, 194, 255);
        Color courtKey = court == 2 ? new Color32(133, 86, 101, 255)
            : court == 1 ? new Color32(121, 85, 92, 255) : new Color32(53, 93, 98, 255);

        Block(mesh, 0f, 0f, 1f, .445f, ground);
        Shape(mesh, courtKey, new Vector2(.55f, .272f), new Vector2(.88f, .272f),
            new Vector2(.89f, .42f), new Vector2(.69f, .42f));
        Segment(mesh, .18f, .397f, .90f, .397f, .004f, paint);
        Segment(mesh, .18f, .397f, .018f, .05f, .005f, paint);
        Segment(mesh, .90f, .397f, .99f, .05f, .005f, paint);
        Segment(mesh, .018f, .05f, .99f, .05f, .006f, paint);
        Segment(mesh, .69f, .397f, .56f, .278f, .004f, paint);
        Segment(mesh, .56f, .278f, .88f, .278f, .004f, paint);
        Segment(mesh, .88f, .278f, .87f, .397f, .004f, paint);
        Arc(mesh, .725f, .28f, .166f, .044f, 180f, 360f, .004f, paint);
        Arc(mesh, .76f, .397f, .43f, .235f, 180f, 302f, .005f, paint);
        DrawHoop(mesh);
        DrawBall(mesh);
    }

    private void DrawHoop(VertexHelper mesh)
    {
        Color pole = new Color32(25, 39, 46, 255);
        Color board = new Color32(234, 231, 207, 255);
        Color backboardInset = new Color32(114, 134, 131, 255);
        Color rim = new Color32(238, 125, 71, 255);
        Segment(mesh, .859f, .352f, .859f, .651f, .015f, pole);
        Segment(mesh, .859f, .634f, .78f, .674f, .012f, pole);
        Shape(mesh, board, new Vector2(.646f, .573f), new Vector2(.826f, .589f),
            new Vector2(.826f, .732f), new Vector2(.646f, .711f));
        Shape(mesh, backboardInset, new Vector2(.703f, .601f), new Vector2(.776f, .608f),
            new Vector2(.776f, .666f), new Vector2(.703f, .658f));
        Shape(mesh, board, new Vector2(.709f, .606f), new Vector2(.770f, .612f),
            new Vector2(.770f, .661f), new Vector2(.709f, .653f));
        Segment(mesh, .701f, .596f, .714f, .535f, .004f, board);
        Segment(mesh, .753f, .596f, .741f, .535f, .004f, board);
        Segment(mesh, .710f, .561f, .744f, .561f, .003f, board);
        Segment(mesh, .714f, .535f, .741f, .535f, .003f, board);
        Arc(mesh, .726f, .597f, .036f, .014f, 0f, 360f, .008f, rim);
    }

    private void DrawBall(VertexHelper mesh)
    {
        Color seam = new Color32(103, 60, 56, 255);
        Disc(mesh, .245f, .156f, .088f, new Color32(181, 93, 62, 255), 16);
        Disc(mesh, .231f, .169f, .071f, new Color32(242, 156, 79, 255), 15);
        Arc(mesh, .25f, .158f, .078f, .075f * bounds.width / bounds.height, 202f, 302f, .004f, seam);
        Arc(mesh, .275f, .16f, .052f, .077f * bounds.width / bounds.height, 98f, 272f, .004f, seam);
        Segment(mesh, .172f, .14f, .312f, .215f, .004f, seam);
    }

    private void City(VertexHelper mesh, float horizon, Color far, Color near, Color window)
    {
        for (int i = 0; i < 16; i++)
        {
            float left = i * .064f;
            float height = ((i * 11) % 17) * .009f + .075f;
            Block(mesh, left, horizon, left + .042f, horizon + height, far);
        }

        for (int i = 0; i < 11; i++)
        {
            float left = .013f + i * .09f;
            float height = ((i * 13) % 10) * .016f + .050f;
            Block(mesh, left, horizon, left + .060f, horizon + height, near);
            for (int row = 0; row < Mathf.FloorToInt(height / .044f); row++)
            {
                float y = horizon + .027f + row * .044f;
                Block(mesh, left + .013f, y, left + .022f, y + .009f, window);
                if ((row + i) % 3 != 0) Block(mesh, left + .037f, y, left + .046f, y + .009f, window);
            }
        }
    }

    private void Fence(VertexHelper mesh, float start, float height, Color rail)
    {
        Segment(mesh, start, height, .96f, height, .003f, rail);
        Segment(mesh, start, .454f, .96f, .454f, .003f, rail);
        for (int i = 0; i < 8; i++)
        {
            float x = Mathf.Lerp(start, .96f, i / 7f);
            Segment(mesh, x, .443f, x, height + .009f, .003f, rail);
        }

        rail.a = .55f;
        for (int i = 0; i < 22; i++)
        {
            float x = Mathf.Lerp(start, .88f, i / 21f);
            Segment(mesh, x, .454f, x + .075f, height, .0011f, rail);
            Segment(mesh, x, height, x + .075f, .454f, .0011f, rail);
        }
    }

    private void Palm(VertexHelper mesh, float x, float crown, float size)
    {
        Color silhouette = new Color32(50, 48, 63, 255);
        Shape(mesh, silhouette, new Vector2(x - .006f, .471f), new Vector2(x + .008f, .471f),
            new Vector2(x - .002f, crown - .108f), new Vector2(x + .022f, crown), new Vector2(x + .015f, crown + .009f),
            new Vector2(x - .014f, crown - .102f));
        for (int i = 0; i < 6; i++)
        {
            float swing = Mathf.Lerp(-1f, 1f, i / 5f);
            float lift = Mathf.Sin(i * Mathf.PI / 5f) * .081f;
            float center = x + .02f;
            Shape(mesh, silhouette, new Vector2(center, crown), new Vector2(center + swing * size * .6f, crown + lift + .035f),
                new Vector2(center + swing * size, crown + lift - .049f),
                new Vector2(center + swing * size * .51f, crown + lift + .009f));
        }
    }

    private void Gradient(VertexHelper mesh, Color bottom, Color top)
    {
        AddVertex(mesh, Vector2.zero, bottom);
        AddVertex(mesh, Vector2.right, bottom);
        AddVertex(mesh, Vector2.one, top);
        AddVertex(mesh, Vector2.up, top);
        mesh.AddTriangle(0, 2, 1);
        mesh.AddTriangle(0, 3, 2);
    }

    private void Block(VertexHelper mesh, float xMin, float yMin, float xMax, float yMax, Color color)
    {
        Shape(mesh, color, new Vector2(xMin, yMin), new Vector2(xMax, yMin),
            new Vector2(xMax, yMax), new Vector2(xMin, yMax));
    }

    private void Disc(VertexHelper mesh, float x, float y, float radius, Color color, int sides)
    {
        Vector2[] outline = new Vector2[sides];
        for (int i = 0; i < sides; i++)
        {
            float angle = i * 2f * Mathf.PI / sides;
            outline[i] = new Vector2(x + Mathf.Cos(angle) * radius,
                y + Mathf.Sin(angle) * radius * bounds.width / bounds.height);
        }

        Shape(mesh, color, outline);
    }

    private void Arc(VertexHelper mesh, float x, float y, float width, float height,
        float start, float end, float thickness, Color color)
    {
        Vector2 last = new Vector2(x + Mathf.Cos(start * Mathf.Deg2Rad) * width,
            y + Mathf.Sin(start * Mathf.Deg2Rad) * height);
        for (int i = 1; i <= 16; i++)
        {
            float angle = Mathf.Lerp(start, end, i / 16f) * Mathf.Deg2Rad;
            Vector2 next = new Vector2(x + Mathf.Cos(angle) * width, y + Mathf.Sin(angle) * height);
            Segment(mesh, last.x, last.y, next.x, next.y, thickness, color);
            last = next;
        }
    }

    private void Segment(VertexHelper mesh, float x1, float y1, float x2, float y2, float thickness, Color color)
    {
        Vector2 a = new Vector2(x1, y1);
        Vector2 b = new Vector2(x2, y2);
        Vector2 normal = Vector2.Perpendicular(b - a).normalized * (thickness * .5f);
        Shape(mesh, color, a - normal, b - normal, b + normal, a + normal);
    }

    private void Shape(VertexHelper mesh, Color color, params Vector2[] points)
    {
        int first = mesh.currentVertCount;
        foreach (Vector2 point in points) AddVertex(mesh, point, color);
        for (int i = 1; i < points.Length - 1; i++) mesh.AddTriangle(first, first + i + 1, first + i);
    }

    private void AddVertex(VertexHelper mesh, Vector2 point, Color32 color)
    {
        mesh.AddVert(new Vector3(bounds.xMin + point.x * bounds.width, bounds.yMin + point.y * bounds.height),
            color, Vector2.zero);
    }
}
