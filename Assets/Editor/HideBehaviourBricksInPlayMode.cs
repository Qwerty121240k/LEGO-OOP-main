using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

using Unity.LEGO.Behaviours;

public static class HideBehaviourBricksInPlayMode
{
    const string k_Menu = "LEGO Tools/Hide Behaviour Bricks In Play Mode";
    const string k_PrefKey = "LEGO.HideBehaviourBricksInPlayMode";

    static readonly List<KeyValuePair<Renderer, bool>> s_Hidden = new List<KeyValuePair<Renderer, bool>>();

    [MenuItem(k_Menu)]
    static void Toggle()
    {
        var value = !EditorPrefs.GetBool(k_PrefKey, false);
        EditorPrefs.SetBool(k_PrefKey, value);
        Menu.SetChecked(k_Menu, value);

        if (Application.isPlaying)
        {
            if (value)
                HideAll();
            else
                RestoreAll();
        }
    }

    [MenuItem(k_Menu, true)]
    static bool Validate()
    {
        Menu.SetChecked(k_Menu, EditorPrefs.GetBool(k_PrefKey, false));
        return true;
    }

    [InitializeOnLoadMethod]
    static void Init()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        var setting = EditorPrefs.GetBool(k_PrefKey, false);

        if (state == PlayModeStateChange.EnteredPlayMode && setting)
            HideAll();
        else if (state == PlayModeStateChange.ExitingPlayMode)
            RestoreAll();
    }

    static void HideAll()
    {
        RestoreAll();

        var count = 0;
        foreach (var behaviour in Object.FindObjectsOfType<LEGOBehaviour>(true))
        {
            foreach (var renderer in behaviour.GetComponentsInChildren<Renderer>(true))
            {
                s_Hidden.Add(new KeyValuePair<Renderer, bool>(renderer, renderer.enabled));
                renderer.enabled = false;
                count++;
            }
        }

        if (count > 0)
            Debug.Log("[HideBehaviourBricks] Hid " + count + " renderer(s) on behaviour bricks for play mode.");
    }

    static void RestoreAll()
    {
        foreach (var pair in s_Hidden)
        {
            if (pair.Key != null)
                pair.Key.enabled = pair.Value;
        }
        s_Hidden.Clear();
    }
}
