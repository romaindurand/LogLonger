using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LogLonger;

internal sealed class NotificationStack
{
    private const float RowSpacing = 4f;
    private const float IconSpacing = 6f;
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);
    private readonly TMP_Text textTemplate;
    private readonly Image iconTemplate;
    private readonly RectTransform root;
    private readonly List<Row> rows = new List<Row>();
    private float layoutWidth = -1f;
    private bool layoutDirty;

    internal NotificationStack(TMP_Text textTemplate, Image iconTemplate)
    {
        this.textTemplate = textTemplate;
        this.iconTemplate = iconTemplate;

        RectTransform anchor = textTemplate.rectTransform;
        root = new GameObject("LogLonger notifications", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(anchor.parent, false);
        root.anchorMin = anchor.anchorMin;
        root.anchorMax = anchor.anchorMax;
        root.pivot = anchor.pivot;
        root.sizeDelta = anchor.sizeDelta;
        root.anchoredPosition3D = anchor.anchoredPosition3D;
        root.localScale = anchor.localScale;
        root.localRotation = anchor.localRotation;
    }

    internal void Add(Notification notification, Sprite sprite, double now)
    {
        if (notification.ItemKey != null && TryRefreshPickup(notification, now))
            return;

        TMP_Text text = Object.Instantiate(textTemplate, root, false);
        text.text = notification.DisplayText;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.canvasRenderer.SetAlpha(1f);

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = TopLeft;
        textRect.anchorMax = TopRight;
        textRect.pivot = TopLeft;

        Image icon = null;
        if (sprite)
        {
            icon = Object.Instantiate(iconTemplate, root, false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.canvasRenderer.SetAlpha(1f);

            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = TopLeft;
            iconRect.anchorMax = TopLeft;
            iconRect.pivot = TopLeft;
        }

        rows.Add(new Row(text, icon, notification));
        layoutDirty = true;
    }

    private bool TryRefreshPickup(Notification notification, double now)
    {
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            Row row = rows[i];
            if (!row.Notification.TryMergePickup(notification, now, out Notification merged))
                continue;

            row.Notification = merged;
            row.Text.text = merged.DisplayText;
            rows.RemoveAt(i);
            rows.Add(row);
            layoutDirty = true;
            return true;
        }

        return false;
    }

    internal void Update(double now)
    {
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            Row row = rows[i];
            float opacity = row.Notification.Lifetime.OpacityAt(now);
            if (opacity <= 0f)
            {
                row.Destroy();
                rows.RemoveAt(i);
                layoutDirty = true;
                continue;
            }

            row.Text.canvasRenderer.SetAlpha(opacity);
            if (row.Icon)
                row.Icon.canvasRenderer.SetAlpha(opacity);
        }

        float width = root.rect.width;
        if (!layoutDirty && width == layoutWidth)
            return;

        layoutDirty = false;
        layoutWidth = width;
        float rowTop = 0f;
        float minimumHeight = textTemplate.rectTransform.rect.height;
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            Row row = rows[i];
            float inset = row.Icon ? minimumHeight + IconSpacing : 0f;
            float textWidth = Mathf.Max(1f, width - inset);
            float height = Mathf.Max(minimumHeight, row.Text.GetPreferredValues(textWidth, float.PositiveInfinity).y);
            row.Text.rectTransform.sizeDelta = new Vector2(textWidth - width, height);
            row.Text.rectTransform.anchoredPosition = new Vector2(inset, -rowTop);
            if (row.Icon)
            {
                row.Icon.rectTransform.sizeDelta = Vector2.one * minimumHeight;
                row.Icon.rectTransform.anchoredPosition = new Vector2(0f, -rowTop);
            }

            rowTop += height + RowSpacing;
        }
    }

    internal void Clear()
    {
        foreach (Row row in rows)
            row.Destroy();
        rows.Clear();
    }

    internal void Dispose()
    {
        if (root)
            Object.Destroy(root.gameObject);
        rows.Clear();
    }

    private sealed class Row
    {
        internal readonly TMP_Text Text;
        internal readonly Image Icon;
        internal Notification Notification;

        internal Row(TMP_Text text, Image icon, Notification notification)
        {
            Text = text;
            Icon = icon;
            Notification = notification;
        }

        internal void Destroy()
        {
            Object.Destroy(Text.gameObject);
            if (Icon)
                Object.Destroy(Icon.gameObject);
        }
    }
}
