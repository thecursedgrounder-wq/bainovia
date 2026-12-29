using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central registry of the game's key bindings. Input systems register their
/// actual KeyCode values here at startup, so a controls panel can read them
/// without duplicating the list by hand.
/// </summary>
public static class KeyBindingRegistry
{
    public struct Binding { public string Action; public KeyCode Key; }
    private static readonly List<Binding> _bindings = new List<Binding>();

    public static void Register(string action, KeyCode key)
    {
        // Avoid duplicates from multiple instances.
        foreach (var b in _bindings)
            if (b.Action == action && b.Key == key) return;
        _bindings.Add(new Binding { Action = action, Key = key });
    }

    public static IReadOnlyList<Binding> GetAll() => _bindings;

    public static void Clear() => _bindings.Clear();

    public static string FormatKey(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.LeftShift: return "Shift";
            case KeyCode.RightShift: return "Shift";
            case KeyCode.LeftControl: return "Ctrl";
            case KeyCode.RightControl: return "Ctrl";
            case KeyCode.Return: return "Enter";
            case KeyCode.KeypadEnter: return "Enter";
            case KeyCode.Escape: return "Esc";
            case KeyCode.Tab: return "Tab";
            case KeyCode.Space: return "Space";
            case KeyCode.Alpha0: return "0";
            case KeyCode.Alpha1: return "1";
            case KeyCode.Alpha2: return "2";
            case KeyCode.Alpha3: return "3";
            case KeyCode.Alpha4: return "4";
            case KeyCode.Alpha5: return "5";
            case KeyCode.Alpha6: return "6";
            case KeyCode.Alpha7: return "7";
            case KeyCode.Alpha8: return "8";
            case KeyCode.Alpha9: return "9";
            default: return k.ToString();
        }
    }
}