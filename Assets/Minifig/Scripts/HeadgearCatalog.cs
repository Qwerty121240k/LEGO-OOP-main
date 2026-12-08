using System;
using UnityEngine;

[Serializable]
public class HeadgearEntry
{
    public string id;                 // e.g. "hair/m85974"
    public string label;              // e.g. "Classic bob"

    public Mesh shell;                // the mesh sub-asset inside the FBX
    public Material material;         // optional; null keeps the Shell's current material

    public Vector3 localPosition;
    public Vector3 localEulerAngles;
    public Vector3 localScale = Vector3.one;
}

/// <summary>
/// Must live in HeadgearCatalog.cs so CreateAssetMenu can create the asset.
/// </summary>
[CreateAssetMenu(menuName = "Minifig/Headgear Catalog", fileName = "HeadgearCatalog")]
public class HeadgearCatalog : ScriptableObject
{
    public HeadgearEntry[] hair = Array.Empty<HeadgearEntry>();
    public HeadgearEntry[] hats = Array.Empty<HeadgearEntry>();
    public HeadgearEntry[] beards = Array.Empty<HeadgearEntry>();

    public HeadgearEntry Find(HeadgearSlot slot, string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var list = slot switch
        {
            HeadgearSlot.Hair => hair,
            HeadgearSlot.Hat => hats,
            HeadgearSlot.Beard => beards,
            _ => null
        };

        if (list == null)
            return null;

        foreach (var entry in list)
        {
            if (entry == null)
                continue;

            if (string.Equals(entry.id, id, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.label, id, StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }
        }

        return null;
    }
}
