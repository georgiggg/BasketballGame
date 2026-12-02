using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The simulated points stay local to the rim so the same net works on every court.
public sealed class BasketballNet : MonoBehaviour
{
    private const int Segments = 12;
    private const int Rings = 5;
    private const float Height = 0.56f;
    private const float ReturnStiffness = 48f;
    private const float LinkStiffness = 138f;
    private const float Damping = 7.4f;
    private const int VerticesPerLink = 6;

    private static readonly Color32 CordColor = new Color32(234, 232, 219, 255);

    private readonly struct Connection
    {
        public readonly int A;
        public readonly int B;
        public readonly float Length;

        public Connection(int a, int b, Vector3[] rest)
        {
            A = a;
            B = b;
            Length = Vector3.Distance(rest[a], rest[b]);
        }
    }

    private Vector3[] rest;
    private Vector3[] points;
    private Vector3[] velocities;
    private Vector3[] forces;
    private Connection[] connections;
    private Vector3[] cordVertices;
    private int[] cordTriangles;
    private Color32[] cordColors;
    private Mesh mesh;
    private Material material;
    private float rimRadius;
    private float ballRadius;
    private bool moving;
    private bool needsRedraw;
    private int lastShot = -1;
    private Vector3 lastBallPosition;

    public static BasketballNet Create(Transform rim, float rimRadius, float ballRadius)
    {
        // Use the rim's sibling space so the rim mesh's scale doesn't enlarge the net twice.
        var netObject = new GameObject("Basketball Net");
        netObject.transform.SetParent(rim.parent, false);
        netObject.transform.SetPositionAndRotation(rim.position, rim.rotation);
        BasketballNet net = netObject.AddComponent<BasketballNet>();
        net.Initialize(rimRadius, ballRadius);
        return net;
    }

    private void Initialize(float rimSize, float ballSize)
    {
        rimRadius = Mathf.Max(0.1f, rimSize);
        ballRadius = Mathf.Max(0.02f, ballSize);
        rest = new Vector3[Segments * Rings];
        for (int ring = 0; ring < Rings; ring++)
        {
            float depth = (float)ring / (Rings - 1);
            float radius = Mathf.Lerp(rimRadius * 0.98f, ballRadius * 0.71f, Mathf.Pow(depth, 0.82f));
            for (int column = 0; column < Segments; column++)
            {
                float turn = (column + (ring % 2) * 0.5f) * (2f * Mathf.PI / Segments);
                rest[PointAt(ring, column)] = new Vector3(
                    Mathf.Cos(turn) * radius, -0.013f - Height * depth, Mathf.Sin(turn) * radius);
            }
        }

        points = (Vector3[])rest.Clone();
        velocities = new Vector3[rest.Length];
        forces = new Vector3[rest.Length];
        var links = new List<Connection>(Segments * Rings * 2);
        for (int column = 0; column < Segments; column++)
        {
            links.Add(new Connection(PointAt(0, column), PointAt(0, column + 1), rest));
            links.Add(new Connection(PointAt(Rings - 1, column), PointAt(Rings - 1, column + 1), rest));
            for (int ring = 0; ring < Rings - 1; ring++)
            {
                int adjacent = ring % 2 == 0 ? column - 1 : column + 1;
                links.Add(new Connection(PointAt(ring, column), PointAt(ring + 1, column), rest));
                links.Add(new Connection(PointAt(ring, column), PointAt(ring + 1, adjacent), rest));
            }
        }
        connections = links.ToArray();

        Shader shader = Shader.Find("Sprites/Default");
        material = new Material(shader) { name = "Basketball net strands", color = Color.white };
        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        mesh = new Mesh { name = "Simulated basketball net" };
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        PrepareMesh();
        DrawNet();
        mesh.triangles = cordTriangles;
        mesh.colors32 = cordColors;
    }

    // A made shot adds a small directional impulse to the same points that ball contact displaces.
    public void ReactToBasket(Vector3 position, Vector3 velocity, bool cleanSwish)
    {
        if (points == null)
            return;

        Vector3 contact = transform.InverseTransformPoint(position);
        Vector3 direction = transform.InverseTransformDirection(velocity);
        Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
        Vector3 side = new Vector3(contact.x, 0f, contact.z);
        if (side.sqrMagnitude < 0.001f)
            side = flatDirection;
        side.Normalize();
        float pull = Mathf.Clamp(-direction.y * 0.20f, 0.85f, 1.65f);
        for (int i = Segments; i < points.Length; i++)
        {
            float depth = (float)(i / Segments) / (Rings - 1);
            Vector3 radial = new Vector3(rest[i].x, 0f, rest[i].z).normalized;
            float influence = cleanSwish ? 1f : 0.34f * Mathf.Max(0f, Vector3.Dot(radial, side));
            velocities[i] += (Vector3.down * pull + flatDirection * 0.07f + radial * 0.14f)
                * (depth * influence);
        }
        moving = true;
    }

    private void FixedUpdate()
    {
        if (points == null)
            return;

        BallController ball = GameManager.instance != null ? GameManager.instance.Ball : null;
        bool contacted = ball != null && FollowBall(ball);
        if (!moving && !contacted)
            return;

        float fixedStep = Time.fixedDeltaTime;
        int steps = Mathf.Max(1, Mathf.CeilToInt(fixedStep / 0.0084f));
        for (int i = 0; i < steps; i++)
            AdvanceSprings(fixedStep / steps);

        moving = contacted;
        for (int i = Segments; i < points.Length && !moving; i++)
        {
            moving = (points[i] - rest[i]).sqrMagnitude > 0.000001f || velocities[i].sqrMagnitude > 0.00004f;
        }
        if (!moving)
        {
            Array.Copy(rest, points, rest.Length);
            Array.Clear(velocities, 0, velocities.Length);
        }
        needsRedraw = true;
    }

    private bool FollowBall(BallController ball)
    {
        if (ball.GetHolder() != null)
        {
            lastShot = -1;
            return false;
        }

        Vector3 position = ball.PhysicsPosition;
        Vector3 velocity = ball.Velocity;
        Vector3 previous = lastShot == ball.ShotSequence && (position - lastBallPosition).sqrMagnitude < 0.56f
            ? lastBallPosition : position - velocity * Time.fixedDeltaTime;
        lastBallPosition = position;
        lastShot = ball.ShotSequence;
        if (velocity.sqrMagnitude < 0.09f)
            return false;

        Vector3 to = transform.InverseTransformPoint(position);
        Vector3 from = transform.InverseTransformPoint(previous);
        float reach = ballRadius + 0.035f;
        if (Mathf.Max(from.y, to.y) < -Height - reach || Mathf.Min(from.y, to.y) > reach)
            return false;

        Vector3 step = to - from;
        float stepLength = Mathf.Max(0.00001f, step.sqrMagnitude);
        Vector3 transport = transform.InverseTransformDirection(velocity) * 0.095f;
        float speed = velocity.magnitude;
        bool hit = false;
        for (int i = Segments; i < points.Length; i++)
        {
            float along = Mathf.Clamp01(Vector3.Dot(points[i] - from, step) / stepLength);
            Vector3 offset = points[i] - (from + along * step);
            if (offset.sqrMagnitude >= reach * reach)
                continue;

            float influence = 1f - offset.magnitude / reach;
            Vector3 outward = new Vector3(offset.x, 0f, offset.z).normalized;
            velocities[i] += (outward * (0.50f + 0.095f * speed) + transport) * influence;
            points[i] += outward * (0.022f * influence);
            hit = true;
        }
        return hit;
    }

    private void AdvanceSprings(float timeStep)
    {
        for (int i = 0; i < points.Length; i++)
            forces[i] = (rest[i] - points[i]) * ReturnStiffness - velocities[i] * Damping;

        foreach (Connection link in connections)
        {
            Vector3 delta = points[link.B] - points[link.A];
            float length = delta.magnitude;
            if (length < 0.00001f)
                continue;

            Vector3 force = delta * (LinkStiffness * (length - link.Length) / length);
            forces[link.A] += force;
            forces[link.B] -= force;
        }

        // Skip the first ring so changing forces never moves its anchors.
        for (int i = Segments; i < points.Length; i++)
        {
            velocities[i] += forces[i] * timeStep;
            points[i] += velocities[i] * timeStep;
        }
    }

    private void LateUpdate()
    {
        if (needsRedraw)
            DrawNet();
    }

    private void PrepareMesh()
    {
        int cordCount = connections.Length * VerticesPerLink;
        cordVertices = new Vector3[cordCount];
        cordColors = new Color32[cordCount];
        for (int i = 0; i < cordCount; i++)
            cordColors[i] = CordColor;

        var faces = new List<int>(connections.Length * 18);
        for (int link = 0; link < connections.Length; link++)
        {
            int start = link * VerticesPerLink;
            for (int side = 0; side < 3; side++)
            {
                int first = start + side;
                int next = start + (side + 1) % 3;
                faces.Add(first);
                faces.Add(next);
                faces.Add(next + 3);
                faces.Add(first);
                faces.Add(next + 3);
                faces.Add(first + 3);
            }
        }
        cordTriangles = faces.ToArray();
    }

    private void DrawNet()
    {
        Vector3[] vertices = cordVertices;
        float width = 0.009f;
        for (int i = 0; i < connections.Length; i++)
        {
            Vector3 from = points[connections[i].A];
            Vector3 to = points[connections[i].B];
            Vector3 axis = (to - from).normalized;
            Vector3 across = Vector3.Cross(axis, Vector3.up);
            across = across.sqrMagnitude < 0.0001f ? Vector3.right : across.normalized;
            Vector3 tangent = Vector3.Cross(axis, across);
            int start = i * VerticesPerLink;
            for (int side = 0; side < 3; side++)
            {
                float angle = side * (2f * Mathf.PI / 3f);
                Vector3 offset = width * (across * Mathf.Cos(angle) + tangent * Mathf.Sin(angle));
                vertices[start + side] = from + offset;
                vertices[start + side + 3] = to + offset;
            }
        }
        mesh.vertices = vertices;
        mesh.bounds = new Bounds(Vector3.down * Height * 0.5f, new Vector3(1.7f, Height + 0.85f, 1.7f));
        needsRedraw = false;
    }

    private static int PointAt(int ring, int column) => ring * Segments + (column + Segments) % Segments;

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
        if (material != null)
            Destroy(material);
    }
}
