using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
public sealed class WetCourtSurface : MonoBehaviour
{
    private static readonly int Wetness = Shader.PropertyToID("_Wetness");

    [SerializeField] private ReflectionProbe courtProbe;
    [SerializeField] private bool startsWet;

    private MeshRenderer courtRenderer;
    private MaterialPropertyBlock surfaceProperties;

    public bool IsWet { get; private set; }

    private void Awake()
    {
        if (SceneManager.GetActiveScene() != gameObject.scene)
        {
            // Beach and rooftop load the shared match additively and supply their own surfaces.
            if (courtProbe != null)
                courtProbe.enabled = false;
            enabled = false;
            return;
        }

        courtRenderer = GetComponent<MeshRenderer>();
        surfaceProperties = new MaterialPropertyBlock();
        SetWet(startsWet);
    }

    private void Update()
    {
        if (MenuManager.BlocksGameplayInput || Keyboard.current?.vKey.wasPressedThisFrame != true)
            return;

        SetWet(!IsWet);
        GameManager.instance?.ShowMessage(IsWet ? "WET ASPHALT" : "DRY ASPHALT");
    }

    private void SetWet(bool wet)
    {
        IsWet = wet;
        courtRenderer.GetPropertyBlock(surfaceProperties);
        surfaceProperties.SetFloat(Wetness, wet ? 1f : 0f);
        courtRenderer.SetPropertyBlock(surfaceProperties);
    }
}
