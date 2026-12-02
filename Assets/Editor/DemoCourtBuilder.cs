using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class DemoCourtBuilder
{
    private const string MaterialFolder = "Assets/Materials/CourtThemes";
    private const string MenuPath = "Assets/Scenes/DemoMenu.unity";
    private const string RooftopPath = "Assets/Scenes/RooftopSunset.unity";
    private const string BeachPath = "Assets/Scenes/BeachSunset.unity";
    // these three were built by hand in the editor, the generator only renders their previews
    private const string SpacePath = "Assets/Scenes/SpaceTower.unity";
    private const string UnderwaterPath = "Assets/Scenes/Underwater.unity";
    private const string FrozenLakePath = "Assets/Scenes/FrozenLake.unity";
    private const string FencePath = "Assets/Prefabs/Environment/FencePanel.prefab";
    private const string PreviewFolder = "Assets/Resources/CourtPreviews";

    [MenuItem("Basketball Demo/Generate court scenes")]
    public static void Generate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            MakeMenu();
            MakeRooftop();
            MakeBeach();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(CourtPresentation.GameplayPath, true),
                new EditorBuildSettingsScene(RooftopPath, true),
                new EditorBuildSettingsScene(BeachPath, true),
                new EditorBuildSettingsScene(SpacePath, true),
                new EditorBuildSettingsScene(UnderwaterPath, true),
                new EditorBuildSettingsScene(FrozenLakePath, true)
            };
            AssetDatabase.SaveAssets();
        }
        finally
        {
            RestoreSetup(originalSetup);
        }
    }

    [MenuItem("Basketball Demo/Render court previews")]
    public static void RenderPreviews()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Directory.CreateDirectory(PreviewFolder);
            RenderPreview(CourtPresentation.GameplayPath, new Vector3(13f, 7.1f, 12.6f), new Vector3(-0.5f, 1.6f, 4.7f));
            RenderPreview(RooftopPath, new Vector3(14f, 7f, 12f), new Vector3(-0.4f, 2.3f, 6f));
            RenderBeachPreview();
            RenderPreview(SpacePath, new Vector3(15f, 7f, 11f), new Vector3(-6f, 4.5f, 3f));
            RenderPreview(UnderwaterPath, new Vector3(14.8f, 4.8f, 9.2f), new Vector3(-0.8f, 2.8f, 6.3f));
            RenderPreview(FrozenLakePath, new Vector3(14f, 6f, 12f), new Vector3(-0.4f, 3f, 6f));
            AssetDatabase.Refresh();
        }
        finally
        {
            RestoreSetup(originalSetup);
        }
    }

    public static void GenerateWithPreviews()
    {
        Generate();
        RenderPreviews();
    }

    private static void RenderBeachPreview()
    {
        RenderPreview(BeachPath, new Vector3(14.8f, 4.8f, 9.2f), new Vector3(-0.8f, 2.45f, 6.3f));
    }

    private static void MakeMenu()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject backdrop = new GameObject("Menu Backdrop") { tag = "MainCamera" };
        Camera camera = backdrop.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(17, 24, 28, 255);
        camera.cullingMask = 0;
        GameObject menu = new GameObject("Demo Menu");
        menu.AddComponent<AudioListener>();
        AudioSource audio = menu.AddComponent<AudioSource>();
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Court/MenuTap.wav");
        audio.playOnAwake = false;
        audio.volume = 0.55f;
        SerializedObject controller = new SerializedObject(menu.AddComponent<MenuManager>());
        controller.FindProperty("clickSound").objectReferenceValue = audio;
        controller.ApplyModifiedPropertiesWithoutUndo();
        Save(scene, MenuPath);
    }

    private static void AddLanePaint(Transform parent, Material material)
    {
        Cube(parent, "Painted key", new Vector3(0f, 0.0205f, 2.9f),
            new Vector3(4.88f, 0.001f, 5.78f), material).shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void AddScoreboardPosts(Transform parent, Vector3 position, Material material)
    {
        foreach (float offset in new[] { -1.3f, 1.3f })
        {
            Cube(parent, "Scoreboard post", new Vector3(position.x - 0.24f, position.y * 0.5f, position.z + offset),
                new Vector3(0.14f, position.y, 0.14f), material);
        }
    }

    private static void AddFenceRun(Transform parent, Vector3 center, float rotation, int width, float height)
    {
        Vector3 axis = Quaternion.Euler(0f, rotation, 0f) * Vector3.right;
        for (int i = 0; i < width; i++)
        {
            Vector3 position = center + axis * (3f * (i - (width - 1) * 0.5f));
            Prefab(parent, "FencePanel", position, rotation, new Vector3(1f, height, 1f));
        }
    }

    private static void MakePresentation(Material surface, float ambience, Vector3 scoreboard,
        Vector3? cameraFraming = null, string ambienceClip = null)
    {
        SerializedObject presentation = new SerializedObject(new GameObject("Shared court assembly").AddComponent<CourtPresentation>());
        presentation.FindProperty("scoreboardPosition").vector3Value = scoreboard;
        presentation.FindProperty("courtSurface").objectReferenceValue = surface;
        presentation.FindProperty("cityAmbienceVolume").floatValue = ambience;
        if (ambienceClip != null)
            presentation.FindProperty("ambienceClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ambienceClip);
        if (cameraFraming.HasValue)
        {
            presentation.FindProperty("overrideCameraFraming").boolValue = true;
            presentation.FindProperty("cameraFraming").vector3Value = cameraFraming.Value;
        }
        presentation.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLighting(string name, Vector3 angles, string color, float intensity, string fog,
        float fogStart, float fogEnd, Material sky)
    {
        Light sun = new GameObject(name).AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(angles);
        sun.color = ColorFromHex(color);
        sun.intensity = intensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
        sun.shadowBias = 0.055f;
        sun.shadowNormalBias = 0.32f;
        RenderSettings.sun = sun;
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sky.GetColor("_TopColor");
        RenderSettings.ambientEquatorColor = sky.GetColor("_MiddleColor") * 0.7f;
        RenderSettings.ambientGroundColor = ColorFromHex("4B515A");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColorFromHex(fog);
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
    }

    // bloom, tone mapping and color grading for one court (the profiles live in Assets/Settings)
    private static void AddVolume(string name, string profilePath)
    {
        Volume volume = new GameObject(name).AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
    }

    private static Material Sky(string name, string top, string middle, string horizon, Vector3 sunDirection,
        float sunSize)
    {
        Material material = GetMaterial(name, "And1/NightSkybox");
        material.SetColor("_TopColor", ColorFromHex(top));
        material.SetColor("_MiddleColor", ColorFromHex(middle));
        material.SetColor("_HorizonColor", ColorFromHex(horizon));
        material.SetVector("_MoonDirection", sunDirection);
        material.SetFloat("_MoonSize", sunSize);
        material.SetColor("_MoonColor", new Color(2.1f, 1.42f, 0.81f, 1f));
        material.SetFloat("_StarAmount", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Toon(string name, string color, string shadow)
    {
        Material material = GetMaterial(name, "And1/ToonLit");
        material.SetColor("_BaseColor", ColorFromHex(color));
        material.SetColor("_ShadowColor", ColorFromHex(shadow));
        material.SetFloat("_ShadowSoftness", 0.16f);
        material.SetFloat("_OutlineWidth", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material GetMaterial(string name, string shaderName)
    {
        string path = $"{MaterialFolder}/{name.Replace(" ", "")}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(shaderName)) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static Color ColorFromHex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    private static Renderer Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        Renderer renderer = cube.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static void Prefab(Transform parent, string name, Vector3 position, float rotation, Vector3 scale)
    {
        string path = name == "FencePanel" ? FencePath : $"Assets/Prefabs/Environment/{name}.prefab";
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
        instance.transform.localScale = scale;
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
        {
            collider.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }
    }

    private static void RenderPreview(string scenePath, Vector3 position, Vector3 lookAt)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (scenePath != CourtPresentation.GameplayPath)
        {
            Scene gameplay = EditorSceneManager.OpenScene(CourtPresentation.GameplayPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Object.FindFirstObjectByType<CourtPresentation>().ApplyPresentation(gameplay);
        }

        Camera camera = new GameObject("Preview Camera").AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.position = position;
        camera.transform.LookAt(lookAt);
        camera.fieldOfView = 53f;
        camera.farClipPlane = 1400f;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        const int width = 900;
        const int height = 480;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;
        Texture2D pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes($"{PreviewFolder}/{Path.GetFileNameWithoutExtension(scenePath)}.jpg", pixels.EncodeToJPG(88));
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(camera.gameObject);
        }
    }

    private static void Save(Scene scene, string path)
    {
        if (!EditorSceneManager.SaveScene(scene, path))
        {
            throw new IOException($"Failed to save {path}");
        }
    }

    private static void RestoreSetup(SceneSetup[] setup)
    {
        if (setup.Length != 0 && !string.IsNullOrEmpty(setup[0].path))
        {
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }
}
