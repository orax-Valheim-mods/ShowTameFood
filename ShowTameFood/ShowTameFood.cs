using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace ShowTameFood;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
internal class ShowTameFood : BaseUnityPlugin
{
    public const string PluginGUID = "orax.ShowTameFood";
    public const string PluginName = "ShowTameFood";
    public const string PluginVersion = "0.1.0";

    internal static ManualLogSource Log;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<KeyboardShortcut> ToggleKey;
    internal static ConfigEntry<bool> ShowText;
    internal static ConfigEntry<float> TextFontSize;
    internal static ConfigEntry<bool> ShowIcons;
    internal static ConfigEntry<float> IconSize;
    internal static ConfigEntry<string> DisplayAnchor;
    internal static ConfigEntry<float> OffsetX;
    internal static ConfigEntry<float> OffsetY;
    internal static ConfigEntry<bool> ButtonEnabled;
    internal static ConfigEntry<string> ButtonAnchor;
    internal static ConfigEntry<float> ButtonOffsetX;
    internal static ConfigEntry<float> ButtonOffsetY;
    internal static ConfigEntry<bool> ButtonShowShortcut;
    internal static ConfigEntry<bool> MenuEntryEnabled;
    internal static ConfigEntry<bool> MenuEntryShowShortcut;

    private static readonly string[] AnchorNames =
    {
        "TopLeft",
        "TopCenter",
        "TopRight",
        "MiddleLeft",
        "MiddleCenter",
        "MiddleRight",
        "BottomLeft",
        "BottomCenter",
        "BottomRight",
    };

    // Kept for the explicit save on toggle: BepInEx does not write the file on quit.
    private static ConfigFile _config;

    private void Awake()
    {
        Log = Logger;
        Log.LogInfo("ShowTameFood has landed");
        _config = Config;

        Enabled = Config.Bind("General", "Enabled", true, "Master switch of the food display.");
        ToggleKey = Config.Bind(
            "General",
            "ToggleKey",
            KeyboardShortcut.Empty,
            "Key or key combination (e.g. LeftControl + F7) that turns the mod on or off. Leave it Not set to disable it."
        );
        ShowText = Config.Bind("Text", "Enabled", true, "Show the accepted food as text.");
        TextFontSize = Config.Bind("Text", "FontSize", 20f, "Size of the food text.");
        ShowIcons = Config.Bind("Icons", "Enabled", true, "Show an icon for each accepted food.");
        IconSize = Config.Bind("Icons", "Size", 20f, "Size of each food icon.");
        DisplayAnchor = Config.Bind(
            "Display",
            "Anchor",
            "MiddleLeft",
            new ConfigDescription(
                "Screen point the display hangs on. The offsets are measured from it.",
                new AcceptableValueList<string>(AnchorNames)
            )
        );
        OffsetX = Config.Bind(
            "Display",
            "OffsetX",
            10f,
            new ConfigDescription(
                "Horizontal offset of the display from the anchor (positive = to the right).",
                new AcceptableValueRange<float>(-4000f, 4000f)
            )
        );
        OffsetY = Config.Bind(
            "Display",
            "OffsetY",
            0f,
            new ConfigDescription(
                "Vertical offset of the display from the anchor (positive = upward).",
                new AcceptableValueRange<float>(-4000f, 4000f)
            )
        );
        ButtonEnabled = Config.Bind(
            "Button",
            "Enabled",
            true,
            "Show the toggle button while the pause menu is open."
        );
        ButtonAnchor = Config.Bind(
            "Button",
            "Anchor",
            "TopLeft",
            new ConfigDescription(
                "Screen point the toggle button hangs on (shown while the pause menu is open). The offsets are measured from it.",
                new AcceptableValueList<string>(AnchorNames)
            )
        );
        ButtonOffsetX = Config.Bind(
            "Button",
            "OffsetX",
            0f,
            new ConfigDescription(
                "Horizontal offset of the toggle button from the anchor (positive = to the right).",
                new AcceptableValueRange<float>(-4000f, 4000f)
            )
        );
        ButtonOffsetY = Config.Bind(
            "Button",
            "OffsetY",
            0f,
            new ConfigDescription(
                "Vertical offset of the toggle button from the anchor (positive = downward).",
                new AcceptableValueRange<float>(-4000f, 4000f)
            )
        );
        ButtonShowShortcut = Config.Bind(
            "Button",
            "ShowShortcut",
            true,
            "Write the keyboard shortcut on the toggle button."
        );
        MenuEntryEnabled = Config.Bind(
            "MenuEntry",
            "Enabled",
            true,
            "Add the ShowTameFood entry to the pause menu list, right below Continue."
        );
        MenuEntryShowShortcut = Config.Bind(
            "MenuEntry",
            "ShowShortcut",
            false,
            "Write the keyboard shortcut on the pause menu entry."
        );

        gameObject.AddComponent<TameFoodOverlay>();
        gameObject.AddComponent<TameFoodToggle>();
    }

    // Flipped by the keyboard shortcut, the pause menu HUD button and the pause menu
    // list entry.
    internal static void Toggle()
    {
        Enabled.Value = !Enabled.Value;
        _config.Save();
        Log.LogInfo($"food display {(Enabled.Value ? "enabled" : "disabled")}");
    }

    // Normalized screen point (0..1) of an anchor name, shared by the display and the
    // HUD button. An unknown name (hand edited config) falls back to the center.
    internal static Vector2 AnchorPoint(string anchor)
    {
        float x = anchor.EndsWith("Left")
            ? 0f
            : anchor.EndsWith("Right")
                ? 1f
                : 0.5f;
        float y = anchor.StartsWith("Top")
            ? 1f
            : anchor.StartsWith("Bottom")
                ? 0f
                : 0.5f;
        return new Vector2(x, y);
    }
}
