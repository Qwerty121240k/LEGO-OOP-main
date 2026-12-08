using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ShowHidden
{
    const string k_menu = "LEGO Tools/Show Hidden Objects";
    static readonly Dictionary<Object, HideFlags> s_OriginalFlags = new Dictionary<Object, HideFlags>();
    static bool s_Showing;

    [MenuItem(k_menu)] static void ToggleShowHidden()
    {
        s_Showing = !s_Showing;
        if (s_Showing)
        {
            s_OriginalFlags.Clear(); int count = 0;
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                GameObject go = t.gameObject; if (!go.scene.IsValid()) continue;
                if ((t.hideFlags & HideFlags.HideInHierarchy) != 0) { s_OriginalFlags[t] = t.hideFlags; t.hideFlags &= ~HideFlags.HideInHierarchy; count++; }
                if ((go.hideFlags & HideFlags.HideInHierarchy) != 0) { s_OriginalFlags[go] = go.hideFlags; go.hideFlags &= ~HideFlags.HideInHierarchy; count++; }
            }
            Debug.Log("[ShowHidden] Un-hid " + count + " object(s).");
        }
        else { foreach (KeyValuePair<Object, HideFlags> e in s_OriginalFlags) if (e.Key != null) e.Key.hideFlags = e.Value; s_OriginalFlags.Clear(); }
        EditorApplication.DirtyHierarchyWindowSorting(); EditorApplication.RepaintHierarchyWindow();
    }
    [MenuItem(k_menu, true)] static bool Validate() { Menu.SetChecked(k_menu, s_Showing); return true; }
}
