using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class DemoCourtBuilder
{
    private const float RooftopStreetLevel = -58f;
    private const float RooftopDeckHalfWidth = 13.6f;
    private const float RooftopDeckHalfLength = 12.8f;
    private const float RooftopDeckCenter = 7f;

    private static void MakeRooftop()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Material surface = Toon("Rooftop Asphalt", "4B556B", "7A8EB0");
        Material deck = Toon("Roof Deck", "60677B", "788FB3");
        Material parapet = Toon("Roof Parapet", "747785", "777EA3");
        Material steel = Toon("Roof Steel", "414B62", "788CB6");
        Material lane = Toon("Rooftop Key Paint", "925B62", "8993BC");
        Material copper = Toon("Rooftop Safety Paint", "C99155", "93A2BE");
        Material roofShell = RooftopFacade("Court Tower Facade", "525C73", "344159", "627C9F", "EAC183",
            new Vector4(1.62f, 2.8f, 0.74f, 0.55f), 6f);

        Vector3 scoreboard = new Vector3(-11.8f, 3.8f, 7f);
        MakePresentation(surface, 0.18f, scoreboard, cameraFraming: new Vector3(19.5f, 8f, 0.13f));

        Vector3 sunDirection = new Vector3(-0.99f, 0.085f, -0.12f);
        Material sky = Sky("Rooftop Sky", "4C5D8E", "C4869D", "F1B496", sunDirection, 0.00085f);
        SetLighting("Last Light", new Vector3(18f, 83f, 0f), "FFE0BD", 1.48f, "AA8298", 49f, 242f, sky);
        RenderSettings.ambientGroundColor = ColorFromHex("555879");
        RenderSettings.ambientEquatorColor = ColorFromHex("AD87A2");
        Light fill = new GameObject("Cool evening fill").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(37f, -71f, 0);
        fill.color = ColorFromHex("ADBCEA");
        fill.intensity = 0.72f;
        fill.shadows = LightShadows.None;

        Transform roof = new GameObject("Full-height court tower").transform;
        float fasciaTop = -0.32f;
        Cube(roof, "Building shell to street level",
            new Vector3(0f, (RooftopStreetLevel + fasciaTop) * 0.5f, RooftopDeckCenter),
            new Vector3(RooftopDeckHalfWidth * 2f - 0.38f, fasciaTop - RooftopStreetLevel, RooftopDeckHalfLength * 2f - 0.38f), roofShell);
        Cube(roof, "Continuous roof deck", new Vector3(0f, -0.29f, RooftopDeckCenter),
            new Vector3(RooftopDeckHalfWidth * 2f, 0.55f, RooftopDeckHalfLength * 2f), deck);
        Cube(roof, "Continuous cornice", new Vector3(0f, -0.58f, RooftopDeckCenter),
            new Vector3(RooftopDeckHalfWidth * 2f + 0.2f, 0.19f, RooftopDeckHalfLength * 2f + 0.2f), steel);

        AddRooftopParapets(roof, parapet, steel);
        AddRooftopFence(roof, steel);
        AddScoreboardPosts(roof, scoreboard, steel);
        AddLanePaint(roof, lane);
        AddRoofPlant(roof, steel, parapet, copper);
        AddConnectedRooftopCity();
        AddVolume("Rooftop Volume", "Assets/Settings/RooftopSunsetVolume.asset");
        Save(scene, RooftopPath);
    }

    private static void AddRooftopParapets(Transform roof, Material concrete, Material cap)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            float edgeX = side * (RooftopDeckHalfWidth - 0.27f);
            float edgeZ = RooftopDeckCenter + side * (RooftopDeckHalfLength - 0.27f);
            Cube(roof, "Side parapet", new Vector3(edgeX, 0.23f, RooftopDeckCenter),
                new Vector3(0.54f, 0.47f, RooftopDeckHalfLength * 2f), concrete);
            Cube(roof, "End parapet", new Vector3(0f, 0.23f, edgeZ),
                new Vector3(RooftopDeckHalfWidth * 2f - 1.08f, 0.47f, 0.54f), concrete);
            Cube(roof, "Metal coping", new Vector3(edgeX, 0.49f, RooftopDeckCenter),
                new Vector3(0.63f, 0.07f, RooftopDeckHalfLength * 2f + 0.06f), cap);
            Cube(roof, "Metal coping", new Vector3(0f, 0.49f, edgeZ),
                new Vector3(RooftopDeckHalfWidth * 2f - 1.24f, 0.07f, 0.63f), cap);
        }
    }

    private static void AddRooftopFence(Transform roof, Material steel)
    {
        Material chainLink = Toon("Rooftop Chain Link", "596982", "8E9BAF");
        chainLink.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/Textures/ChainLink.png"));
        chainLink.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
        chainLink.SetFloat("_Cutoff", 0.5f);

        const float x = -10.45f;
        const float start = -4.4f;
        const float panelWidth = 2.85f;
        const float height = 2.5f;
        const int numberOfPanels = 8;
        Transform fence = new GameObject("Dark chain-link backstop").transform;
        fence.SetParent(roof, false);
        for (int i = 0; i <= numberOfPanels; i++)
        {
            float z = start + i * panelWidth;
            Cube(fence, "Fence post", new Vector3(x, height * 0.5f, z),
                new Vector3(0.09f, height, 0.09f), steel);
            if (i < numberOfPanels)
            {
                Cube(fence, "Chain-link panel", new Vector3(x, height * 0.5f, z + panelWidth * 0.5f),
                    new Vector3(0.025f, height - 0.13f, panelWidth - 0.05f), chainLink).shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        float middle = start + panelWidth * numberOfPanels * 0.5f;
        foreach (float y in new[] { 0.07f, height - 0.04f })
        {
            Cube(fence, "Fence rail", new Vector3(x, y, middle),
                new Vector3(0.07f, 0.07f, panelWidth * numberOfPanels), steel);
        }
    }

    private static void AddRoofPlant(Transform roof, Material steel, Material concrete, Material copper)
    {
        Cube(roof, "Stair access enclosure", new Vector3(-11.9f, 0.92f, -3.15f),
            new Vector3(2f, 1.84f, 3.6f), concrete);
        Cube(roof, "Stair access roof", new Vector3(-11.9f, 1.88f, -3.15f),
            new Vector3(2.2f, 0.14f, 3.83f), steel);
        Cube(roof, "Safety door", new Vector3(-10.89f, 0.85f, -3.2f),
            new Vector3(0.035f, 1.55f, 0.84f), steel);
        Cube(roof, "Handle", new Vector3(-10.83f, 0.81f, -2.93f),
            new Vector3(0.045f, 0.05f, 0.14f), copper);

        foreach (float z in new[] { 1.6f, 11.9f })
        {
            Cube(roof, "Vent housing", new Vector3(-11.73f, 0.35f, z),
                new Vector3(1.45f, 0.7f, 1.59f), steel);
            Cube(roof, "Vent cover", new Vector3(-11.73f, 0.73f, z),
                new Vector3(1.59f, 0.095f, 1.73f), concrete);
            for (int slat = 0; slat < 4; slat++)
            {
                Cube(roof, "Vent louver", new Vector3(-10.99f, 0.18f + slat * 0.12f, z),
                    new Vector3(0.055f, 0.04f, 1.04f), concrete);
            }
        }

        Vector3 tank = new Vector3(-11.95f, 2.28f, 16.7f);
        foreach (float x in new[] { -0.74f, 0.74f })
        {
            foreach (float z in new[] { -0.74f, 0.74f })
            {
                Cube(roof, "Water tank support", new Vector3(tank.x + x, 0.65f, tank.z + z),
                    new Vector3(0.16f, 1.3f, 0.16f), steel);
            }
        }
        Cube(roof, "Water tank platform", new Vector3(tank.x, 1.33f, tank.z),
            new Vector3(2.25f, 0.11f, 2.28f), concrete);
        RooftopCylinder(roof, "Water tank", tank, new Vector3(1.91f, 0.93f, 1.91f), steel);
        RooftopCylinder(roof, "Water tank cap", tank + Vector3.up * 0.96f, new Vector3(2.01f, 0.08f, 2.01f), concrete);
        foreach (float y in new[] { -0.61f, 0.51f })
        {
            RooftopCylinder(roof, "Copper tank hoop", tank + Vector3.up * y,
                new Vector3(1.95f, 0.037f, 1.95f), copper);
        }
    }

    private static void AddConnectedRooftopCity()
    {
        Transform city = new GameObject("Continuous city blocks").transform;
        Material street = Toon("Rooftop City Street", "626579", "665D73");
        Material block = Toon("Rooftop City Foundations", "777185", "746A7B");
        Material crown = Toon("Rooftop Cornice Stone", "848299", "81768B");
        Material accent = Toon("Rooftop Antenna Metal", "555A79", "7B7F95");
        Material[] walls =
        {
            RooftopFacade("City Blue Stone", "515972", "394460", "647EA0", "F2BD80", new Vector4(1.55f, 2.5f, 0.62f, 0.49f), 1f),
            RooftopFacade("City Clay Brick", "87616D", "543D59", "696486", "FBC289", new Vector4(1.72f, 2.6f, 0.51f, 0.50f), 2f),
            RooftopFacade("City Violet Glass", "626580", "464867", "697C9A", "FFC990", new Vector4(1.24f, 2.7f, 0.79f, 0.68f), 3f),
            RooftopFacade("City Sand Concrete", "9B7884", "67546A", "727392", "F9BE81", new Vector4(2.3f, 2.75f, 0.73f, 0.43f), 4f),
            RooftopFacade("City Slate Apartments", "615B76", "48415B", "707C9B", "F1B481", new Vector4(1.32f, 2.3f, 0.47f, 0.55f), 5f)
        };

        // The ground stays under the skyline past the fog distance, including views along the deck corners.
        CityCube(city, "City ground to horizon", new Vector3(-95f, RooftopStreetLevel - 1f, RooftopDeckCenter),
            new Vector3(810f, 2f, 840f), street);
        var random = new System.Random(59140);
        float[] cityRows = { -26f, -47f, -72f, -105f, -149f, -203f };
        for (int row = 0; row < cityRows.Length; row++)
        {
            float districtX = cityRows[row];
            float lotWidth = 9.4f + row * 1.5f;
            int gridRadius = 8 + row;
            for (int column = -gridRadius; column <= gridRadius; column++)
            {
                float z = RooftopDeckCenter + column * lotWidth + row * 1.8f;
                float x = districtX + Mathf.Lerp(-3f, 2.5f, (float)random.NextDouble());
                float depth = 6.7f + row * 1.25f + 4.4f * (float)random.NextDouble();
                float width = lotWidth * Mathf.Lerp(0.58f, 0.85f, (float)random.NextDouble());
                float profile = Mathf.Sin(column * 1.9f + row * 0.74f) * (6f + row * 0.65f);
                float top = -10.5f + profile + 19f * (float)random.NextDouble();
                float sunsetLane = Mathf.Abs((z - RooftopDeckCenter) / (20f - x) - 0.24f);
                if (sunsetLane < 0.14f)
                {
                    top = Mathf.Min(top, 1.6f + row * 0.35f);
                }

                Vector3 footprint = new Vector3(x, RooftopStreetLevel, z);
                Material wall = walls[random.Next(walls.Length)];
                if (row < 3)
                {
                    CityCube(city, "Sidewalk plinth", footprint + Vector3.up * 0.27f,
                        new Vector3(depth + 1.35f, 0.54f, width + 1.35f), block);
                }
                AddCityTower(city, footprint, top, depth, width, wall, crown, accent, row <= 3 ? random.Next(5) : -1);
            }
        }
        AddCityTower(city, new Vector3(-76f, RooftopStreetLevel, -16.9f), 21.6f, 10f, 9f,
            walls[2], crown, accent, 0);
        AddCityTower(city, new Vector3(-113f, RooftopStreetLevel, 44f), 22f, 10.5f, 12f,
            walls[0], crown, accent, 1);
    }

    private static void AddCityTower(Transform city, Vector3 basePosition, float top, float depth, float width,
        Material wall, Material crown, Material accent, int silhouette)
    {
        float height = top - basePosition.y;
        CityCube(city, "Street-to-roof tower", basePosition + Vector3.up * (height * 0.5f),
            new Vector3(depth, height, width), wall);
        CityCube(city, "Tower roofline", new Vector3(basePosition.x, top, basePosition.z),
            new Vector3(depth + 0.28f, silhouette < 0 ? 0.32f : 0.55f, width + 0.29f), crown);
        if (silhouette < 0)
        {
            return;
        }

        float capHeight = silhouette == 0 ? 4.5f : 2.3f;
        CityCube(city, "Roof setback", new Vector3(basePosition.x - depth * 0.12f, top + capHeight * 0.5f, basePosition.z),
            new Vector3(depth * 0.57f, capHeight, width * 0.62f), silhouette == 4 ? crown : wall);
        if (silhouette <= 1)
        {
            CityCube(city, "Penthouse crown", new Vector3(basePosition.x - depth * 0.12f, top + capHeight + 0.29f, basePosition.z),
                new Vector3(depth * 0.59f, 0.58f, width * 0.65f), crown);
            CityCube(city, "Broadcast mast", new Vector3(basePosition.x - depth * 0.12f, top + capHeight + 1.9f, basePosition.z),
                new Vector3(0.19f, 3.8f, 0.19f), accent);
        }
        else if (silhouette == 3)
        {
            CityCube(city, "Mechanical annex", new Vector3(basePosition.x, top + 0.63f, basePosition.z + width * 0.36f),
                new Vector3(depth * 0.48f, 1.26f, width * 0.21f), accent);
        }
    }

    private static Material RooftopFacade(string name, string masonry, string shade, string glass, string lit,
        Vector4 grid, float seed)
    {
        Material material = GetMaterial(name, "And1/Rooftop Facade");
        material.SetColor("_Masonry", ColorFromHex(masonry));
        material.SetColor("_Shade", ColorFromHex(shade));
        material.SetColor("_Glass", ColorFromHex(glass));
        material.SetColor("_LitWindow", ColorFromHex(lit));
        material.SetVector("_Bay", grid);
        material.SetFloat("_Seed", seed);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void CityCube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        Renderer renderer = Cube(parent, name, position, scale, material);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void RooftopCylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = position;
        cylinder.transform.localScale = scale;
        Object.DestroyImmediate(cylinder.GetComponent<Collider>());
        cylinder.GetComponent<Renderer>().sharedMaterial = material;
    }
}
