using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShowTameFood;

// Master switch: the configured keyboard shortcut, a HUD button and an entry in the
// pause menu list, each of the two buttons independently optional.
internal class TameFoodToggle : MonoBehaviour
{
    private const float ButtonWidth = 240f;
    private const float ButtonHeight = 30f;
    private const float ButtonPadding = 20f;
    private const string EntryName = "ShowTameFoodEntry";

    private Button _menuEntry;
    private TMP_Text _menuEntryLabel;

    // Late, so the key is read after Valheim has pumped its own input for this frame.
    private void LateUpdate()
    {
        if (Player.m_localPlayer != null && !IsBusy() && ShowTameFood.ToggleKey.Value.IsDown())
        {
            ShowTameFood.Toggle();
        }

        UpdateMenuEntry();
    }

    // HUD toggle button drawn only while the pause menu is open, placed by the
    // Button/Anchor config. The game frees the cursor when the menu shows, so the
    // button is clickable exactly when it is visible.
    private void OnGUI()
    {
        if (!ShowTameFood.ButtonEnabled.Value)
        {
            return;
        }

        Menu menu = Menu.instance;
        if (
            menu == null
            || !menu.m_root.gameObject.activeSelf
            || Player.m_localPlayer == null
            || IsBusy()
        )
        {
            return;
        }

        string label = ToggleLabel(ShowTameFood.ButtonShowShortcut.Value);
        // With a gamepad active the menu keeps the cursor locked: report the state
        // only, the shortcut still works.
        bool clickable = Cursor.lockState == CursorLockMode.None;
        GUIStyle style = clickable ? GUI.skin.button : GUI.skin.box;

        // A long shortcut must not overflow the button, so the base size grows to fit
        // the label.
        Vector2 labelSize = style.CalcSize(new GUIContent(label));
        float width = Mathf.Max(ButtonWidth, labelSize.x + ButtonPadding);
        float height = Mathf.Max(ButtonHeight, labelSize.y + ButtonPadding);

        Vector2 anchor = ShowTameFood.AnchorPoint(ShowTameFood.ButtonAnchor.Value);
        // IMGUI y grows downward, so the anchor's vertical value is flipped.
        Rect rect = new Rect(
            anchor.x * (Screen.width - width) + ShowTameFood.ButtonOffsetX.Value,
            (1f - anchor.y) * (Screen.height - height) + ShowTameFood.ButtonOffsetY.Value,
            width,
            height
        );

        if (!clickable)
        {
            GUI.Box(rect, label);
            return;
        }

        if (GUI.Button(rect, label))
        {
            ShowTameFood.Toggle();
        }
    }

    // Entry cloned from the Continue button, shown right below it in the pause menu
    // list while the MenuEntry/Enabled option is on.
    private void UpdateMenuEntry()
    {
        Menu menu = Menu.instance;
        if (
            !ShowTameFood.MenuEntryEnabled.Value
            || menu == null
            || menu.m_continueButton == null
            || Player.m_localPlayer == null
        )
        {
            RemoveMenuEntry(menu);
            return;
        }

        if (_menuEntry == null)
        {
            CreateMenuEntry(menu);
        }

        if (!menu.m_root.gameObject.activeSelf)
        {
            return;
        }

        // Rewritten every frame: the menu re-localizes its own texts behind our back.
        if (_menuEntryLabel != null)
        {
            _menuEntryLabel.text = ToggleLabel(ShowTameFood.MenuEntryShowShortcut.Value);
        }

        SpliceNavigation(menu);
    }

    private void CreateMenuEntry(Menu menu)
    {
        Button continueButton = menu.m_continueButton;
        // The entry lives in the menu, not in the plugin object, so it survives a plugin
        // reload. Reuse the clone of the previous instance instead of adding a second one.
        _menuEntry = FindMenuEntry(menu);
        if (_menuEntry == null)
        {
            _menuEntry = Instantiate(continueButton, continueButton.transform.parent, false);
            _menuEntry.name = EntryName;
            _menuEntry.transform.SetSiblingIndex(continueButton.transform.GetSiblingIndex() + 1);
        }
        // The clone would inherit Continue's action, which closes the menu.
        _menuEntry.onClick = new Button.ButtonClickedEvent();
        _menuEntry.onClick.AddListener(ShowTameFood.Toggle);
        Navigation navigation = _menuEntry.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        _menuEntry.navigation = navigation;
        _menuEntryLabel = _menuEntry.GetComponentInChildren<TMP_Text>(true);
        if (_menuEntryLabel != null)
        {
            // The entry keeps the width of Continue, so a long shortcut shrinks the text
            // to fit instead of overflowing the button.
            _menuEntryLabel.enableAutoSizing = true;
            _menuEntryLabel.fontSizeMax = _menuEntryLabel.fontSize;
            _menuEntryLabel.fontSizeMin = _menuEntryLabel.fontSize * 0.5f;
        }
    }

    // The vanilla menu rebuilds its explicit navigation without knowing our entry, so
    // the splice is redone every frame; it is a no-op while it still holds.
    private void SpliceNavigation(Menu menu)
    {
        Button continueButton = menu.m_continueButton;
        Navigation continueNavigation = continueButton.navigation;
        if (continueNavigation.selectOnDown == _menuEntry)
        {
            return;
        }

        Selectable next = continueNavigation.selectOnDown;
        Navigation entryNavigation = _menuEntry.navigation;
        entryNavigation.selectOnUp = continueButton;
        entryNavigation.selectOnDown = next;
        _menuEntry.navigation = entryNavigation;

        continueNavigation.selectOnDown = _menuEntry;
        continueButton.navigation = continueNavigation;

        if (next != null)
        {
            Navigation nextNavigation = next.navigation;
            nextNavigation.selectOnUp = _menuEntry;
            next.navigation = nextNavigation;
        }
    }

    // The entry is found by name: a reload loses the field, but not the clone in the menu.
    private static Button FindMenuEntry(Menu menu)
    {
        if (menu == null || menu.m_continueButton == null)
        {
            return null;
        }

        Transform found = menu.m_continueButton.transform.parent.Find(EntryName);
        return found != null ? found.GetComponent<Button>() : null;
    }

    private void OnDestroy()
    {
        RemoveMenuEntry(Menu.instance);
    }

    private void RemoveMenuEntry(Menu menu)
    {
        if (_menuEntry == null)
        {
            _menuEntry = FindMenuEntry(menu);
        }

        if (_menuEntry == null)
        {
            return;
        }

        // Take the entry out of the navigation chain before it goes away, so the
        // vanilla buttons do not keep pointing at a destroyed object.
        if (menu != null && menu.m_continueButton != null)
        {
            Navigation continueNavigation = menu.m_continueButton.navigation;
            if (continueNavigation.selectOnDown == _menuEntry)
            {
                Selectable next = _menuEntry.navigation.selectOnDown;
                continueNavigation.selectOnDown = next;
                menu.m_continueButton.navigation = continueNavigation;
                if (next != null)
                {
                    Navigation nextNavigation = next.navigation;
                    nextNavigation.selectOnUp = menu.m_continueButton;
                    next.navigation = nextNavigation;
                }
            }
        }

        Destroy(_menuEntry.gameObject);
        _menuEntry = null;
        _menuEntryLabel = null;
    }

    // The shortcut is optional: each button has its own setting, and a key set to None
    // is never written.
    private static string ToggleLabel(bool showShortcut)
    {
        KeyboardShortcut shortcut = ShowTameFood.ToggleKey.Value;
        string state = $"ShowTameFood: {(ShowTameFood.Enabled.Value ? "ON" : "OFF")}";
        if (!showShortcut || shortcut.MainKey == KeyCode.None)
        {
            return state;
        }
        return $"{state} [{shortcut}]";
    }

    // Typing contexts swallow the shortcut (a letter key bound as the shortcut would
    // toggle on every chat message), and the pointer-owning UIs are left out so a
    // click on the HUD button does not land on the game UI as well.
    private static bool IsBusy()
    {
        return Console.IsVisible()
            || TextInput.IsVisible()
            || InventoryGui.IsVisible()
            || Minimap.IsOpen()
            || (Chat.instance != null && Chat.instance.IsChatDialogWindowVisible());
    }
}
