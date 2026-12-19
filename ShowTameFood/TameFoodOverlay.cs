using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShowTameFood;

internal class TameFoodOverlay : MonoBehaviour
{
    private const float RowSpacing = 4f;
    private const float IconSpacing = 6f;

    private readonly List<(string Name, Sprite Icon)> _food = new();

    private GameObject _content;
    private TMP_FontAsset _font;
    private Tameable _target;

    // Style of the rows on screen. Null forces a rebuild, e.g. after a new food list.
    private string _builtStyle;

    private void Update()
    {
        Tameable tameable = FindHoveredTameable();
        // A destroyed component compares equal to null, and a killed creature is
        // destroyed. The Unity operator would then see null on both sides and keep the
        // old list, so compare the references instead.
        if (!ReferenceEquals(tameable, _target))
        {
            _target = tameable;
            RefreshFood(tameable);
        }

        if (
            _food.Count == 0
            || (!ShowTameFood.ShowText.Value && !ShowTameFood.ShowIcons.Value)
            || Hud.instance == null
            || Hud.IsUserHidden()
        )
        {
            Hide();
            return;
        }

        EnsureCreated();

        // The rows are drawn from _food, so a new list or a new style needs a rebuild.
        // RefreshFood clears _builtStyle to ask for it.
        string style = StyleKey();
        if (style != _builtStyle)
        {
            _builtStyle = style;
            Rebuild();
        }

        _content.SetActive(true);
        RectTransform content = (RectTransform)_content.transform;
        Vector2 anchor = ShowTameFood.AnchorPoint(ShowTameFood.DisplayAnchor.Value);
        // Pivot on the anchor so the block grows away from the screen edge it hangs on.
        content.anchorMin = anchor;
        content.anchorMax = anchor;
        content.pivot = anchor;
        content.anchoredPosition = new Vector2(
            ShowTameFood.OffsetX.Value,
            ShowTameFood.OffsetY.Value
        );
    }

    private void OnDestroy()
    {
        if (_content != null)
        {
            Destroy(_content.transform.parent.gameObject);
        }
    }

    private static Tameable FindHoveredTameable()
    {
        if (!ShowTameFood.Enabled.Value || Player.m_localPlayer == null)
        {
            return null;
        }

        Character creature = Player.m_localPlayer.GetHoverCreature();
        // The hover ray also hits a creature that is already dead, and the corpse keeps
        // its Tameable until the game removes it. Character.IsDead() cannot do this,
        // because the base version always returns false.
        if (creature == null || creature.GetHealth() <= 0f)
        {
            return null;
        }

        Tameable tameable = creature.GetComponent<Tameable>();
        if (tameable == null)
        {
            tameable = creature.GetComponentInParent<Tameable>();
        }
        return tameable;
    }

    // Food the creature eats is also the food that tames it, see MonsterAI.UpdateConsumeItem.
    private void RefreshFood(Tameable tameable)
    {
        _food.Clear();
        _builtStyle = null;
        if (tameable == null)
        {
            return;
        }

        MonsterAI monsterAI = tameable.GetComponent<MonsterAI>();
        if (monsterAI == null || monsterAI.m_consumeItems == null)
        {
            return;
        }

        foreach (ItemDrop drop in monsterAI.m_consumeItems)
        {
            if (drop == null || drop.m_itemData == null)
            {
                continue;
            }
            _food.Add(
                (
                    Localization.instance.Localize(drop.m_itemData.m_shared.m_name),
                    drop.m_itemData.GetIcon()
                )
            );
        }
    }

    private static string StyleKey()
    {
        return string.Join(
            "|",
            ShowTameFood.ShowText.Value,
            ShowTameFood.TextFontSize.Value,
            ShowTameFood.ShowIcons.Value,
            ShowTameFood.IconSize.Value
        );
    }

    private void Hide()
    {
        if (_content != null && _content.activeSelf)
        {
            _content.SetActive(false);
        }
    }

    private void EnsureCreated()
    {
        if (_content != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("ShowTameFoodCanvas");
        DontDestroyOnLoad(canvasObject);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _content = new GameObject("ShowTameFoodDisplay", typeof(RectTransform));
        _content.transform.SetParent(canvasObject.transform, false);
        RectTransform content = (RectTransform)_content.transform;
        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = new Vector2(0.5f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);

        VerticalLayoutGroup rows = _content.AddComponent<VerticalLayoutGroup>();
        rows.childAlignment = TextAnchor.MiddleCenter;
        rows.childForceExpandWidth = true;
        rows.childForceExpandHeight = false;
        rows.spacing = RowSpacing;

        ContentSizeFitter fitter = _content.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TextMeshProUGUI hoverName = Hud.instance != null ? Hud.instance.m_hoverName : null;
        _font = hoverName != null ? hoverName.font : null;
        _content.SetActive(false);
    }

    private void Rebuild()
    {
        for (int i = _content.transform.childCount - 1; i >= 0; i--)
        {
            GameObject row = _content.transform.GetChild(i).gameObject;
            // Destroy is deferred to the end of the frame, hide the row so it does not linger.
            row.SetActive(false);
            Destroy(row);
        }

        bool showIcons = ShowTameFood.ShowIcons.Value;
        bool showText = ShowTameFood.ShowText.Value;
        foreach ((string name, Sprite icon) in _food)
        {
            CreateRow(name, icon, showIcons, showText);
        }
    }

    // One row per food: the icon sits on the left of the food name.
    private void CreateRow(string name, Sprite icon, bool showIcons, bool showText)
    {
        GameObject row = new GameObject("Row", typeof(RectTransform));
        row.transform.SetParent(_content.transform, false);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        // No width stretch: a stretched icon would no longer sit flush left.
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = IconSpacing;

        if (showIcons)
        {
            CreateIcon(row.transform, icon);
        }
        if (showText)
        {
            CreateLabel(row.transform, name);
        }
    }

    private void CreateIcon(Transform parent, Sprite icon)
    {
        GameObject iconObject = new GameObject("Icon", typeof(RectTransform));
        iconObject.transform.SetParent(parent, false);
        Image image = iconObject.AddComponent<Image>();
        image.sprite = icon;
        image.preserveAspect = true;
        LayoutElement element = iconObject.AddComponent<LayoutElement>();
        element.preferredWidth = ShowTameFood.IconSize.Value;
        element.preferredHeight = ShowTameFood.IconSize.Value;
    }

    private void CreateLabel(Transform parent, string text)
    {
        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(parent, false);
        TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
        if (_font != null)
        {
            label.font = _font;
        }
        label.fontSize = ShowTameFood.TextFontSize.Value;
        label.text = text;
        label.alignment = TextAlignmentOptions.Left;
        label.color = Color.white;
        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }
}
