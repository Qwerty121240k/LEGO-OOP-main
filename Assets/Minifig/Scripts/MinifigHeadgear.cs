using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put this on the root of the minifig prefab. Must live in MinifigHeadgear.cs:
/// Unity only lets you attach the MonoBehaviour whose class name matches the file name.
///
/// Expected hierarchy:
///   hat_loc
///     hair_mount    (HeadgearMount: Hair)
///       Shell       (MeshFilter + MeshRenderer)
///     hat_mount     (HeadgearMount: Hat)
///       Shell
///   head_loc
///     beard_mount   (HeadgearMount: Beard)
///       Shell
/// </summary>
[DisallowMultipleComponent]
public class MinifigHeadgear : MonoBehaviour
{
    [Header("Catalog")]
    [SerializeField] private HeadgearCatalog catalog;

    [Header("Fallbacks")]
    [SerializeField] private Material fallbackMaterial;

    [Header("Initial selection")]
    [SerializeField] private string initialHairId;
    [SerializeField] private string initialHatId;
    [SerializeField] private string initialBeardId;

    [Header("Options")]
    [SerializeField] private bool applyCatalogTransform = true;
    [SerializeField] private bool createShellIfMissing = true;

    private sealed class ShellBinding
    {
        public Transform mount;
        public MeshFilter filter;
        public MeshRenderer renderer;
        public Mesh originalMesh;
        public Material originalMaterial;
        public Material tintMaterial;
    }

    private readonly Dictionary<HeadgearSlot, ShellBinding> bindings = new();

    private void Awake()
    {
        CacheMounts();
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(initialHairId))
            SetHair(initialHairId);

        if (!string.IsNullOrEmpty(initialHatId))
            SetHat(initialHatId);

        if (!string.IsNullOrEmpty(initialBeardId))
            SetBeard(initialBeardId);
    }

    private void OnDestroy()
    {
        foreach (var binding in bindings.Values)
        {
            if (binding.tintMaterial != null)
                Destroy(binding.tintMaterial);
        }
    }

    /// <summary>
    /// Finds all HeadgearMount components once, then caches the Shell
    /// MeshFilter/MeshRenderer under each mount.
    /// </summary>
    public void CacheMounts()
    {
        bindings.Clear();

        var mounts = GetComponentsInChildren<HeadgearMount>(true);

        foreach (var mount in mounts)
        {
            if (mount == null)
                continue;

            var filter = mount.GetComponentInChildren<MeshFilter>(true);
            var renderer = mount.GetComponentInChildren<MeshRenderer>(true);

            if (filter == null || renderer == null)
            {
                if (!createShellIfMissing)
                {
                    Debug.LogWarning(
                        $"MinifigHeadgear: no Shell MeshFilter/MeshRenderer found under {mount.name}",
                        mount);
                    continue;
                }

                var shellGo = new GameObject("Shell");
                shellGo.transform.SetParent(mount.transform, false);

                filter = shellGo.AddComponent<MeshFilter>();
                renderer = shellGo.AddComponent<MeshRenderer>();

                if (fallbackMaterial != null)
                    renderer.sharedMaterial = fallbackMaterial;
            }

            bindings[mount.slot] = new ShellBinding
            {
                mount = mount.transform,
                filter = filter,
                renderer = renderer,
                originalMesh = filter.sharedMesh,
                originalMaterial = renderer.sharedMaterial
            };
        }
    }

    public void SetHair(string id) => Apply(HeadgearSlot.Hair, id);
    public void SetHat(string id) => Apply(HeadgearSlot.Hat, id);
    public void SetBeard(string id) => Apply(HeadgearSlot.Beard, id);

    public void ClearHair() => Clear(HeadgearSlot.Hair);
    public void ClearHat() => Clear(HeadgearSlot.Hat);
    public void ClearBeard() => Clear(HeadgearSlot.Beard);

    public bool Apply(HeadgearSlot slot, string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Equals("none", System.StringComparison.OrdinalIgnoreCase))
        {
            Clear(slot);
            return true;
        }

        if (catalog == null)
        {
            Debug.LogWarning("MinifigHeadgear: no HeadgearCatalog assigned.", this);
            return false;
        }

        var entry = catalog.Find(slot, id);
        if (entry == null)
        {
            Debug.LogWarning($"MinifigHeadgear: no catalog entry for {slot} '{id}'.", this);
            return false;
        }

        if (entry.shell == null)
        {
            Debug.LogWarning($"MinifigHeadgear: entry '{id}' has no Shell mesh.", this);
            return false;
        }

        if (!bindings.TryGetValue(slot, out var binding))
        {
            Debug.LogWarning($"MinifigHeadgear: no HeadgearMount found for {slot}.", this);
            return false;
        }

        binding.filter.sharedMesh = entry.shell;

        if (entry.material != null)
            binding.renderer.sharedMaterial = entry.material;
        else if (binding.originalMaterial != null)
            binding.renderer.sharedMaterial = binding.originalMaterial;

        if (applyCatalogTransform)
        {
            var scale = entry.localScale == Vector3.zero ? Vector3.one : entry.localScale;
            binding.filter.transform.localPosition = entry.localPosition;
            binding.filter.transform.localEulerAngles = entry.localEulerAngles;
            binding.filter.transform.localScale = scale;
        }

        binding.renderer.enabled = true;
        return true;
    }

    public void Clear(HeadgearSlot slot)
    {
        if (!bindings.TryGetValue(slot, out var binding))
            return;

        binding.renderer.enabled = false;
    }

    /// <summary>
    /// Optional per-character tint. Uses a material instance so each minifig
    /// can have a different hair/hat/beard colour.
    /// </summary>
    public void SetTint(HeadgearSlot slot, Color color)
    {
        if (!bindings.TryGetValue(slot, out var binding))
            return;

        var source = binding.renderer.sharedMaterial;
        if (source == null)
            return;

        if (binding.tintMaterial == null)
            binding.tintMaterial = new Material(source);

        binding.tintMaterial.color = color;

        // URP Lit uses _BaseColor; this keeps both built-in and URP working.
        if (binding.tintMaterial.HasProperty("_BaseColor"))
            binding.tintMaterial.SetColor("_BaseColor", color);

        binding.renderer.sharedMaterial = binding.tintMaterial;
    }

    public void ResetTint(HeadgearSlot slot)
    {
        if (!bindings.TryGetValue(slot, out var binding))
            return;

        if (binding.tintMaterial != null)
        {
            Destroy(binding.tintMaterial);
            binding.tintMaterial = null;
        }

        if (binding.originalMaterial != null)
            binding.renderer.sharedMaterial = binding.originalMaterial;
    }
}
