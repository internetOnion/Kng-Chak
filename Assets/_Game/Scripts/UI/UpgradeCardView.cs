using KngChak.Data;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// One upgrade card: family colour, icon, name, effect line, and stack pips or a ONCE tag.
    /// Placeholder frame until the card art (#94). Built by UpgradeCardScreen.
    /// </summary>
    public class UpgradeCardView : MonoBehaviour
    {
        public const float Width = 380f;    // reference pixels at 1920×1080
        public const float Height = 520f;   // ≈ 48% of the screen height: well over 2 cm on a phone

        public static readonly Color Flame = new Color32(0xff, 0x5a, 0x1f, 0xff);    // heat soft
        public static readonly Color Spear = new Color32(0xff, 0xe0, 0x8a, 0xff);    // heat boost, white-gold
        public static readonly Color Orbit = new Color32(0x7f, 0xe6, 0xff, 0xff);    // heat slingshot
        public static readonly Color General = new Color32(0x9a, 0xa3, 0xc7, 0xff);  // neutral
        private static readonly Color PipEmpty = new Color(1f, 1f, 1f, 0.22f);

        public UpgradeDefinition Definition { get; private set; }
        public RectTransform Rect { get; private set; }
        public CanvasGroup Group { get; private set; }
        public string NameLabel { get; private set; }
        public string StackLabel { get; private set; }

        public static Color FamilyColor(UpgradeFamily family)
        {
            switch (family)
            {
                case UpgradeFamily.Flame: return Flame;
                case UpgradeFamily.Spear: return Spear;
                case UpgradeFamily.Orbit: return Orbit;
                default: return General;
            }
        }

        /// <summary>
        /// The stack line: "ONCE" for a once-only card, else pips, filled for each stack already taken
        /// ("●○" = 1 of 2 taken, this pick would be the 2nd).
        /// </summary>
        public static string Stacks(int taken, int max) =>
            max <= 1 ? "ONCE" : new string('●', Mathf.Clamp(taken, 0, max)) + new string('○', max - Mathf.Clamp(taken, 0, max));

        public static UpgradeCardView Create(RectTransform parent, UpgradeDefinition card, int taken, Font nameFont, Font textFont)
        {
            Color family = FamilyColor(card.Family);
            var bg = UiBuild.Image(parent, "Card " + card.DisplayName, UiBuild.Panel);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Width, Height);

            var view = bg.gameObject.AddComponent<UpgradeCardView>();
            view.Definition = card;
            view.Rect = rt;
            view.Group = bg.gameObject.AddComponent<CanvasGroup>();

            // family band along the top
            var band = UiBuild.Image(rt, "Family", family);
            band.raycastTarget = false;
            band.rectTransform.anchorMin = new Vector2(0f, 1f);
            band.rectTransform.anchorMax = new Vector2(1f, 1f);
            band.rectTransform.pivot = new Vector2(0.5f, 1f);
            band.rectTransform.sizeDelta = new Vector2(0f, 18f);

            // icon, or a family-coloured square until the icons exist (#94)
            var icon = UiBuild.Image(rt, "Icon", card.Icon != null ? Color.white : family * new Color(1f, 1f, 1f, 0.35f));
            icon.sprite = card.Icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiBuild.Place(icon.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(150f, 150f));

            view.NameLabel = card.DisplayName;
            var name = UiBuild.Text(rt, "Name", card.DisplayName, nameFont, 44, UiBuild.Ice);
            name.fontStyle = FontStyle.Bold;   // Jost SemiBold until the TMP card (#94)
            UiBuild.Place(name.rectTransform, new Vector2(0.5f, 0.44f), new Vector2(Width - 30f, 60f));

            var effect = UiBuild.Text(rt, "Effect", card.Description, textFont, 30, UiBuild.Muted);
            effect.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiBuild.Place(effect.rectTransform, new Vector2(0.5f, 0.29f), new Vector2(Width - 50f, 90f));

            view.StackLabel = Stacks(taken, card.MaxStacks);
            if (card.MaxStacks <= 1)
            {
                var once = UiBuild.Text(rt, "Once", "ONCE", textFont, 28, family);
                UiBuild.Place(once.rectTransform, new Vector2(0.5f, 0.1f), new Vector2(200f, 40f));
            }
            else
            {
                // pips as round images: the fonts don't have ● and ○
                var knob = Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd");
                for (int i = 0; i < card.MaxStacks; i++)
                {
                    var pip = UiBuild.Image(rt, "Pip" + i, i < taken ? family : PipEmpty);
                    pip.sprite = knob;
                    pip.raycastTarget = false;
                    UiBuild.Place(pip.rectTransform, new Vector2(0.5f, 0.1f), new Vector2(26f, 26f));
                    pip.rectTransform.anchoredPosition = new Vector2((i - (card.MaxStacks - 1) / 2f) * 40f, 0f);
                }
            }
            return view;
        }
    }
}
