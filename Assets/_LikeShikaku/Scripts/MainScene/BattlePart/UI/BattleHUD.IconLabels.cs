using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed partial class BattleHUD
    {
        private static readonly Color32 ChipBackground = new Color32(249, 245, 222, 240);
        private static readonly Color32 ChipText = new Color32(45, 76, 60, 255);

        private static RectTransform MakeHudRect(Transform parent, string name, params System.Type[] components)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.layer = parent.gameObject.layer;
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            foreach (var component in components)
            {
                node.AddComponent(component);
            }
            return rect;
        }

        private static void PlaceHudRect(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static HudIcon AddHudIcon(Transform parent, string name, string[] pixels, Color32 accent)
        {
            var rect = MakeHudRect(parent, name);
            var icon = rect.gameObject.AddComponent<HudIcon>();
            icon.SetPixels(pixels, accent);
            return icon;
        }

        private static HorizontalLayoutGroup AddCenteredRow(Transform parent, string name, float spacing)
        {
            var rect = MakeHudRect(parent, name, typeof(HorizontalLayoutGroup));
            var row = rect.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = spacing;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            return row;
        }

        private static HudIcon AddFixedIcon(Transform parent, string[] pixels, Color32 accent, float size)
        {
            var icon = AddHudIcon(parent, "Icon", pixels, accent);
            var layout = icon.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.minHeight = size;
            return icon;
        }

        private static HudIcon AddButtonIcon(Button button, string[] pixels, Color32 accent, float size)
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            var row = AddCenteredRow(button.transform, "IconLabel", 8);
            PlaceHudRect((RectTransform)row.transform, 0, 0, 1, 1);
            var icon = AddFixedIcon(row.transform, pixels, accent, size);
            label.rectTransform.SetParent(row.transform, false);
            label.enableWordWrapping = false;
            return icon;
        }

        private static Transform AddDetailChips(TextMeshProUGUI detail, string name)
        {
            var row = AddCenteredRow(detail.transform.parent, name, 12);
            row.transform.SetSiblingIndex(detail.transform.GetSiblingIndex());
            row.gameObject.AddComponent<LayoutElement>().minHeight = 64;
            return row.transform;
        }

        private static TextMeshProUGUI AddChip(Transform row, string name, TextMeshProUGUI template, Sprite background,
            string[] pixels, Color32 accent, out HudIcon icon)
        {
            var chip = AddCenteredRow(row, name, 9);
            chip.padding = new RectOffset(18, 18, 6, 6);
            var plate = chip.gameObject.AddComponent<Image>();
            plate.sprite = background;
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 1.5f;
            plate.color = ChipBackground;
            plate.raycastTarget = false;

            icon = AddFixedIcon(chip.transform, pixels, accent, 41);
            var label = Instantiate(template, chip.transform, false);
            label.name = "Label";
            label.gameObject.SetActive(true);
            label.color = ChipText;
            label.fontSize = 38;
            label.enableAutoSizing = false;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }
    }
}
