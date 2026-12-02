using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class DemoCourtBuilder
{
    private const float BeachWaterLevel = -0.61f;

    [MenuItem("Basketball Demo/Rebuild Sunset Beach")]
    public static void RebuildBeach()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(PreviewFolder);
            AssetDatabase.Refresh();
            MakeBeach();
            AssetDatabase.SaveAssets();
            RenderBeachPreview();
            AssetDatabase.Refresh();
        }
        finally
        {
            RestoreSetup(previousSetup);
        }
    }

    private static void MakeBeach()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Vector3 sunset = new Vector3(-0.96f, 0.086f, 0.275f).normalized;
        Vector3 scoreboard = new Vector3(-11.76f, 3.06f, 7f);
        Material court = Toon("Beach Court Teal", "417E83", "5B6F88");
        Material lane = Toon("Beach Key Coral", "B86B57", "685B72");
        Material promenade = Toon("Beach Paving", "939D9E", "737F91");
        Material concreteJoint = Toon("Beach Concrete Joint", "68747A", "5D6880");
        Material wood = Toon("Beach Weathered Wood", "A57858", "69506B");
        Material trim = Toon("Beach Timber Edge", "544353", "594E6B");
        Material cream = Toon("Beach Canvas Cream", "F2D6AC", "99778C");
        Material nearSand = Toon("Beach Dry Sand", "D9AC80", "9A7383");
        Material dunes = Toon("Beach Dune Sand", "E1B58A", "9A7383");
        Material dampSand = Toon("Beach Damp Sand", "B9846A", "8D6270");
        Material wetSand = Toon("Beach Wet Sand", "987471", "7E616F");

        MakePresentation(court, 0.45f, scoreboard, cameraFraming: new Vector3(19.2f, 7.05f, 0.22f),
            ambienceClip: "Assets/Audio/Worlds/WavesAmbience.wav");
        Material sky = CreateBeachSky(sunset);
        Vector3 keyDirection = new Vector3(sunset.x, 0.12f, sunset.z);
        Vector3 keyAngles = Quaternion.LookRotation(-keyDirection, Vector3.up).eulerAngles;
        SetLighting("Low coastal sun", keyAngles, "FFF1D9", 1.24f, "C69799", 72f, 235f, sky);
        RenderSettings.sun.shadowStrength = 0.58f;
        RenderSettings.ambientSkyColor = ColorFromHex("CAB6E2");
        RenderSettings.ambientEquatorColor = ColorFromHex("B28F9D");
        RenderSettings.ambientGroundColor = ColorFromHex("705A79");
        Light fill = new GameObject("Soft blue light from open sky").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = ColorFromHex("B5D4EF");
        fill.intensity = 0.64f;
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.LookRotation(new Vector3(-0.88f, -0.48f, -0.16f));

        Transform shore = new GameObject("Sand and breaking surf").transform;
        CreateBeachShore(shore, new[] { dunes, nearSand, dampSand, wetSand }, CreateBeachWater(sunset));

        Transform deck = new GameObject("Court promenade").transform;
        BuildBeachConcreteApron(deck, promenade, concreteJoint);
        Cube(deck, "Boardwalk support", new Vector3(-12.28f, -0.23f, 7f), new Vector3(4.65f, 0.42f, 54f), trim);
        CreateBeachBoardwalk(deck, wood, trim);
        CreateBeachRail(deck, trim, cream);
        AddScoreboardPosts(deck, scoreboard, trim);
        AddLanePaint(deck, lane);
        Prefab(deck, "Bench", new Vector3(-11.55f, 0f, -1f), 90f, Vector3.one);
        Prefab(deck, "Bench", new Vector3(-11.55f, 0f, 15f), 90f, Vector3.one);

        Transform palms = new GameObject("Wind-swept palms").transform;
        Material bark = Toon("Beach Palm Bark", "9A6A51", "61475C");
        Material bands = Toon("Beach Palm Growth Rings", "745647", "594559");
        Material frond = Toon("Beach Palm Frond", "367961", "28565C");
        Material frondLight = Toon("Beach Palm Frond Light", "6E956A", "415E65");
        Material frondFold = Toon("Beach Palm Fold", "315953", "294850");
        BeachMesh palmMesh = new BeachMesh(5);
        AddBeachPalm(palmMesh, new Vector3(-15.2f, -0.36f, -7.2f), 6.7f, new Vector2(1.05f, 0.78f), 18f);
        AddBeachPalm(palmMesh, new Vector3(-18.5f, -0.37f, -9.8f), 5.3f, new Vector2(-0.9f, -0.51f), 44f);
        AddBeachPalm(palmMesh, new Vector3(-17.3f, -0.35f, 0.3f), 5.4f, new Vector2(0.54f, -0.91f), -13f);
        AddBeachPalm(palmMesh, new Vector3(-15.7f, -0.35f, 19.1f), 7.0f, new Vector2(0.61f, 0.96f), 31f);
        AddBeachPalm(palmMesh, new Vector3(-17.8f, -0.36f, 23.6f), 5.9f, new Vector2(0.68f, -0.35f), -29f);
        AddBeachPalm(palmMesh, new Vector3(-20.2f, -0.43f, 28.1f), 4.7f, new Vector2(-0.51f, 0.64f), 57f);
        palmMesh.Place(palms, "Beach palm groves", bark, bands, frond, frondLight, frondFold);

        Transform amenities = new GameObject("Beach umbrellas and chairs").transform;
        Material stripedCoral = Toon("Beach Umbrella Coral", "C45B54", "775266");
        Material stripedTeal = Toon("Beach Umbrella Teal", "4D8C88", "555F7A");
        BeachMesh canopies = new BeachMesh(3);
        AddBeachUmbrella(canopies, amenities, new Vector3(-20.1f, -0.42f, -5.3f), 1.55f, 1, trim);
        AddBeachUmbrella(canopies, amenities, new Vector3(-20.9f, -0.47f, 18.4f), 1.7f, 2, trim);
        AddBeachUmbrella(canopies, amenities, new Vector3(-19.8f, -0.42f, 25.8f), 1.36f, 1, trim);
        canopies.Place(amenities, "Striped canvas canopies", cream, stripedCoral, stripedTeal);
        AddBeachChair(amenities, new Vector3(-19.8f, -0.4f, -3.8f), wood, cream);
        AddBeachChair(amenities, new Vector3(-20.1f, -0.46f, 17.1f), wood, stripedTeal);
        AddBeachChair(amenities, new Vector3(-20.3f, -0.46f, 19.6f), wood, cream);

        AddVolume("Beach Volume", "Assets/Settings/BeachSunsetVolume.asset");
        Save(scene, BeachPath);
    }

    private static void BuildBeachConcreteApron(Transform deck, Material concrete, Material joint)
    {
        Cube(deck, "Raised concrete apron", new Vector3(1f, -0.215f, 7f),
            new Vector3(25.4f, 0.37f, 23f), concrete);

        const float jointHeight = -0.028f;
        foreach (float side in new[] { -8.72f, 8.72f })
        {
            Cube(deck, "Concrete expansion joint", new Vector3(side, jointHeight, 7f),
                new Vector3(0.028f, 0.002f, 22.95f), joint).shadowCastingMode = ShadowCastingMode.Off;
        }

        foreach (float end in new[] { -2.35f, 16.35f })
        {
            Cube(deck, "Concrete expansion joint", new Vector3(1.82f, jointHeight, end),
                new Vector3(23.71f, 0.002f, 0.028f), joint).shadowCastingMode = ShadowCastingMode.Off;
        }

        foreach (float z in new[] { 2.3f, 7f, 11.7f })
        {
            Cube(deck, "Sideline slab joint", new Vector3(11.2f, jointHeight, z),
                new Vector3(4.96f, 0.002f, 0.028f), joint).shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private static Material CreateBeachSky(Vector3 sun)
    {
        Material sky = GetMaterial("Beach Sunset Sky", "And1/BeachSkybox");
        sky.SetColor("_TopColor", ColorFromHex("605E8A"));
        sky.SetColor("_MiddleColor", ColorFromHex("BF7191"));
        sky.SetColor("_HorizonColor", ColorFromHex("D999A2"));
        sky.SetColor("_WarmHorizon", ColorFromHex("FFBE94"));
        sky.SetVector("_SunDirection", sun);
        sky.SetColor("_SunColor", new Color(2.1f, 1.45f, 0.83f));
        EditorUtility.SetDirty(sky);
        return sky;
    }

    private static Material CreateBeachWater(Vector3 sun)
    {
        Material water = GetMaterial("Beach Ocean", "And1/BeachOcean");
        water.SetColor("_ShallowColor", ColorFromHex("4EADB1"));
        water.SetColor("_DeepColor", ColorFromHex("345B7D"));
        water.SetColor("_HorizonColor", ColorFromHex("D999A2"));
        water.SetColor("_WarmHorizon", ColorFromHex("FFBE94"));
        water.SetColor("_FoamColor", ColorFromHex("FFE4D4"));
        water.SetVector("_SunDirection", sun);
        EditorUtility.SetDirty(water);
        return water;
    }

    private static void CreateBeachShore(Transform root, Material[] sand, Material water)
    {
        BeachMesh ocean = new BeachMesh(1);
        ocean.Quad(0, new Vector3(-925f, BeachWaterLevel, -1150f),
            new Vector3(-925f, BeachWaterLevel, 1150f), new Vector3(-23f, BeachWaterLevel, 1150f),
            new Vector3(-23f, BeachWaterLevel, -1150f));
        ocean.Place(root, "Beach open ocean", water).shadowCastingMode = ShadowCastingMode.Off;

        BeachMesh beach = new BeachMesh(sand.Length);
        for (int strip = -38; strip < 38; strip++)
        {
            float from = strip * 4f + 7f;
            float to = from + 4f;
            for (int band = 0; band < 4; band++)
            {
                beach.Quad(band, ShorePoint(band + 1, from), ShorePoint(band + 1, to),
                    ShorePoint(band, to), ShorePoint(band, from));
            }
        }
        beach.Place(root, "Faceted beach and tideline", sand);
    }

    private static Vector3 ShorePoint(int band, float z)
    {
        float coastline = -26.5f + Mathf.Sin(z * 0.14f) * 0.74f + Mathf.Sin(z * 0.37f + 1.14f) * 0.4f;
        switch (band)
        {
            case 0: return new Vector3(44f, -0.34f, z);
            case 1: return new Vector3(-16f, -0.33f + Mathf.Sin(z * 0.16f) * 0.035f, z);
            case 2: return new Vector3(coastline + 4.1f, -0.48f, z);
            case 3: return new Vector3(coastline + 1.12f, -0.555f, z);
            default: return new Vector3(coastline - 1.8f, -0.83f, z);
        }
    }

    private static void CreateBeachBoardwalk(Transform deck, Material wood, Material trim)
    {
        Material fadedWood = Toon("Beach Sun Faded Planks", "B38665", "734F62");
        Material shadedWood = Toon("Beach Dark Planks", "956C58", "65495C");
        BeachMesh planks = new BeachMesh(3);
        const int count = 112;
        for (int i = 0; i < count; i++)
        {
            float z = -20f + i * (54f / count);
            float end = z + 54f / count - 0.037f;
            planks.Quad((i * 11 + i / 7) % 3, new Vector3(-14.62f, -0.009f, z),
                new Vector3(-14.62f, -0.009f, end), new Vector3(-9.95f, -0.009f, end),
                new Vector3(-9.95f, -0.009f, z));
        }
        planks.Place(deck, "Weathered boardwalk planks", wood, fadedWood, shadedWood);
        Cube(deck, "Seaward deck trim", new Vector3(-14.61f, -0.035f, 7f), new Vector3(0.11f, 0.13f, 54f), trim);
        Cube(deck, "Inland deck trim", new Vector3(-9.97f, -0.05f, 7f), new Vector3(0.085f, 0.10f, 54f), wood);
    }

    private static void CreateBeachRail(Transform deck, Material trim, Material cream)
    {
        for (int section = 0; section < 3; section++)
        {
            float start = -13f + section * 14f;
            for (int post = 0; post < 5; post++)
            {
                Cube(deck, "Boardwalk rail post", new Vector3(-14.25f, 0.45f, start + post * 2.9f),
                    new Vector3(0.11f, 0.91f, 0.11f), trim);
            }
            Cube(deck, "Pale boardwalk handrail", new Vector3(-14.25f, 0.90f, start + 5.80f),
                new Vector3(0.11f, 0.085f, 11.65f), cream);
            Cube(deck, "Lower boardwalk rail", new Vector3(-14.25f, 0.54f, start + 5.8f),
                new Vector3(0.065f, 0.07f, 11.65f), trim);
        }
    }

    private static void AddBeachPalm(BeachMesh mesh, Vector3 basePoint, float height, Vector2 lean, float rotation)
    {
        const int sides = 7;
        const int levels = 10;
        Vector3 top = basePoint + new Vector3(lean.x, height, lean.y);
        for (int level = 0; level < levels; level++)
        {
            float t = (float)level / levels;
            float next = (float)(level + 1) / levels;
            for (int side = 0; side < sides; side++)
            {
                mesh.Quad(level % 3 == 1 || side % 4 == 2 ? 1 : 0,
                    PalmTrunkPoint(basePoint, height, lean, t, side, sides),
                    PalmTrunkPoint(basePoint, height, lean, next, side, sides),
                    PalmTrunkPoint(basePoint, height, lean, next, side + 1, sides),
                    PalmTrunkPoint(basePoint, height, lean, t, side + 1, sides));
            }
        }

        float crown = Mathf.Clamp(height * 0.47f, 2.5f, 3.32f);
        for (int frond = 0; frond < 10; frond++)
        {
            float angle = (rotation + frond * 137.5f) * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float length = crown * (0.75f + frond * 13 % 7 * 0.045f);
            float sag = frond < 6 ? 1.05f : 0.58f;
            AddBeachFrond(mesh, top, direction, length, sag, frond < 6 ? 2 : 3);
        }
    }

    private static Vector3 PalmTrunkPoint(Vector3 origin, float height, Vector2 lean, float progress, int side, int count)
    {
        float angle = side * 2f * Mathf.PI / count;
        float radius = Mathf.Lerp(0.245f, 0.115f, progress);
        float bend = progress * progress;
        return origin + new Vector3(lean.x * bend + Mathf.Cos(angle) * radius,
            height * progress, lean.y * bend + Mathf.Sin(angle) * radius);
    }

    private static void AddBeachFrond(BeachMesh mesh, Vector3 top, Vector3 direction, float length, float sag, int color)
    {
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        const int steps = 7;
        for (int segment = 0; segment < steps; segment++)
        {
            float start = (float)segment / steps;
            float end = (float)(segment + 1) / steps;
            Vector3 current = FrondPoint(top, direction, length, sag, start);
            Vector3 next = FrondPoint(top, direction, length, sag, end);
            float width = FrondWidth(length, start, segment);
            float nextWidth = FrondWidth(length, end, segment + 1);
            Vector3 currentEdge = Vector3.down * (width * 0.27f);
            Vector3 nextEdge = Vector3.down * (nextWidth * 0.27f);
            mesh.DoubleSidedQuad(color, current, next, next + side * nextWidth + nextEdge,
                current + side * width + currentEdge);
            mesh.DoubleSidedQuad(color == 3 ? 2 : 4, current, current - side * width + currentEdge,
                next - side * nextWidth + nextEdge, next);
        }
    }

    private static Vector3 FrondPoint(Vector3 top, Vector3 direction, float length, float sag, float progress)
    {
        return top + direction * (length * progress)
            + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 0.63f - progress * progress * sag);
    }

    private static float FrondWidth(float length, float progress, int segment)
    {
        return Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(progress * Mathf.PI))) * length * (segment % 2 == 0 ? 0.16f : 0.115f);
    }

    private static void AddBeachUmbrella(BeachMesh mesh, Transform group, Vector3 position, float radius, int color, Material wood)
    {
        Cube(group, "Parasol stem", position + Vector3.up * 1.12f, new Vector3(0.055f, 2.25f, 0.055f), wood);
        Vector3 peak = position + Vector3.up * 2.26f;
        const int panels = 12;
        for (int i = 0; i < panels; i++)
        {
            float a = i * 2f * Mathf.PI / panels;
            float b = (i + 1) * 2f * Mathf.PI / panels;
            Vector3 left = position + new Vector3(Mathf.Cos(a) * radius, 1.62f, Mathf.Sin(a) * radius);
            Vector3 right = position + new Vector3(Mathf.Cos(b) * radius, 1.62f, Mathf.Sin(b) * radius);
            int colorIndex = i % 2 == 0 ? 0 : color;
            mesh.Triangle(colorIndex, peak, right, left);
            mesh.Triangle(colorIndex, peak, left, right);
            mesh.DoubleSidedQuad(colorIndex, left, right, right + Vector3.down * 0.12f, left + Vector3.down * 0.12f);
        }
    }

    private static void AddBeachChair(Transform group, Vector3 position, Material wood, Material fabric)
    {
        Cube(group, "Low lounger frame", position + Vector3.up * 0.22f, new Vector3(1.5f, 0.14f, 0.55f), wood);
        Cube(group, "Lounger seat", position + new Vector3(-0.12f, 0.30f, 0f), new Vector3(1.1f, 0.065f, 0.48f), fabric);
        Renderer back = Cube(group, "Angled lounger back", position + new Vector3(0.54f, 0.46f, 0f),
            new Vector3(0.58f, 0.07f, 0.48f), fabric);
        back.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
    }

    private sealed class BeachMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int>[] triangles;

        public BeachMesh(int materialCount)
        {
            triangles = new List<int>[materialCount];
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = new List<int>();
            }
        }

        public void Triangle(int material, Vector3 a, Vector3 b, Vector3 c)
        {
            List<int> indices = triangles[material];
            indices.Add(vertices.Count);
            indices.Add(vertices.Count + 1);
            indices.Add(vertices.Count + 2);
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        public void Quad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(material, a, b, c);
            Triangle(material, a, c, d);
        }

        public void DoubleSidedQuad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Quad(material, a, b, c, d);
            Quad(material, d, c, b, a);
        }

        public Renderer Place(Transform parent, string name, params Material[] materials)
        {
            string path = $"{MaterialFolder}/Beach{name.Replace(" ", "")}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++)
            {
                mesh.SetTriangles(triangles[i], i, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            GameObject item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            Renderer renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }
    }
}
