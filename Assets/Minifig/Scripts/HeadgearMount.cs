using UnityEngine;

public enum HeadgearSlot
{
    Hair,
    Hat,
    Beard
}

/// <summary>
/// Put this on the empty hair_mount / hat_mount / beard_mount objects.
/// Must live in HeadgearMount.cs: Unity only lets you attach the MonoBehaviour
/// whose class name matches the file name.
/// </summary>
[DisallowMultipleComponent]
public class HeadgearMount : MonoBehaviour
{
    public HeadgearSlot slot;
}
