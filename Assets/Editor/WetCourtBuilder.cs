using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class WetCourtBuilder
{
    private const string MaterialPath = "Assets/Materials/CourtThemes/WetCourtAsphalt.mat";
    private const string CubemapPath = "Assets/Materials/CourtThemes/OriginalCourtReflection.exr";
    private const string ProbeName = "Wet Asphalt Reflection Probe";

    [MenuItem("Basketball Demo/Set up wet asphalt")]
    public static void Install()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Scene original = EditorSceneManager.OpenScene(CourtPresentation.GameplayPath, OpenSceneMode.Single);
            GameObject court = original.GetRootGameObjects().Single(root => root.name == "Court");
            MeshRenderer floor = court.transform.Find("CourtSurface").GetComponent<MeshRenderer>();
            ReflectionProbe probe = GetOrCreateProbe(court.transform);
            probe.customBakedTexture = CaptureReflection(original, probe);

            Material asphalt = GetSurfaceMaterial();
            asphalt.SetTexture("_CourtReflection", probe.customBakedTexture);
            asphalt.SetVector("_CourtReflectionDecode", probe.textureHDRDecodeValues);
            Vector3 position = probe.transform.position;
            asphalt.SetVector("_CourtProbePosition", new Vector4(position.x, position.y, position.z, 1f));
            asphalt.SetVector("_CourtProbeMin", probe.bounds.min);
            asphalt.SetVector("_CourtProbeMax", probe.bounds.max);
            EditorUtility.SetDirty(asphalt);
            floor.sharedMaterial = asphalt;
            if (!floor.TryGetComponent(out WetCourtSurface wetSurface))
                wetSurface = floor.gameObject.AddComponent<WetCourtSurface>();

            var settings = new SerializedObject(wetSurface);
            settings.FindProperty("courtProbe").objectReferenceValue = probe;
            settings.ApplyModifiedProperties();
            EditorUtility.SetDirty(probe);
            EditorSceneManager.MarkSceneDirty(original);
            if (!EditorSceneManager.SaveScene(original))
                throw new InvalidOperationException("Failed to save wet asphalt in the Original Court scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("Wet asphalt installed in Original Court. Press V in a match to toggle.");
        }
        finally
        {
            if (previous.Length > 0 && previous.All(scene => !string.IsNullOrWhiteSpace(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    private static ReflectionProbe GetOrCreateProbe(Transform court)
    {
        Transform existing = court.Find(ProbeName);
        var probeObject = existing != null ? existing.gameObject : new GameObject(ProbeName);
        probeObject.transform.SetParent(court, false);
        probeObject.transform.position = new Vector3(-2.1f, 0.3f, 6.7f);
        if (!probeObject.TryGetComponent(out ReflectionProbe probe))
            probe = probeObject.AddComponent<ReflectionProbe>();

        probe.mode = ReflectionProbeMode.Custom;
        probe.renderDynamicObjects = true;
        probe.hdr = true;
        probe.resolution = 256;
        probe.clearFlags = ReflectionProbeClearFlags.Skybox;
        probe.nearClipPlane = 0.035f;
        probe.farClipPlane = 145f;
        probe.shadowDistance = 35f;
        probe.boxProjection = true;
        // The far wall sets the projection plane so the sign aligns with its reflection.
        probe.size = new Vector3(48f, 16f, 37f);
        probe.center = new Vector3(2.14f, 6.9f, 7f) - probeObject.transform.position;
        probe.blendDistance = 0f;
        probe.intensity = 1f;
        return probe;
    }

    private static Texture CaptureReflection(Scene original, ReflectionProbe probe)
    {
        GameObject[] playersAndBall = original.GetRootGameObjects()
            .Where(root => root.activeSelf && (root.name == "Player" || root.name == "Opponent"
                || root.TryGetComponent<BallController>(out _))).ToArray();
        try
        {
            foreach (GameObject character in playersAndBall)
                character.SetActive(false);

            if (!Lightmapping.BakeReflectionProbe(probe, CubemapPath))
                throw new InvalidOperationException("Failed to capture the Original Court reflection probe.");
        }
        finally
        {
            foreach (GameObject character in playersAndBall)
                character.SetActive(true);
        }

        AssetDatabase.ImportAsset(CubemapPath, ImportAssetOptions.ForceSynchronousImport);
        if (!(AssetImporter.GetAtPath(CubemapPath) is TextureImporter importer))
            throw new InvalidOperationException("Failed to import the Original Court reflection cubemap.");

        importer.textureShape = TextureImporterShape.TextureCube;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        Cubemap reflection = AssetDatabase.LoadAssetAtPath<Cubemap>(CubemapPath);
        return reflection != null ? reflection
            : throw new InvalidOperationException("Original Court reflection was not imported as a cubemap.");
    }

    private static Material GetSurfaceMaterial()
    {
        Shader asphalt = Shader.Find("And1/Wet Court Asphalt");
        if (asphalt == null)
            throw new InvalidOperationException("Wet court asphalt shader is missing.");

        Material surface = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (surface != null)
            return surface;

        Material original = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Toon/Court.mat");
        surface = new Material(asphalt);
        surface.SetColor("_BaseColor", original.GetColor("_BaseColor"));
        surface.SetColor("_ShadowColor", original.GetColor("_ShadowColor"));
        surface.SetFloat("_ShadowSoftness", original.GetFloat("_ShadowSoftness"));
        AssetDatabase.CreateAsset(surface, MaterialPath);
        return surface;
    }
}
