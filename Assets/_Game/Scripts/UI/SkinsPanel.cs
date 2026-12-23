using KngChak.Combat;
using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The ship skins screen (#80), opened from the settings: a card for each skin in Cosmetics.Catalogue, with a picture
    /// and a button to put it on or take it off. A skin that isn't earned yet says how to earn it instead.
    /// SettingsPanel adds and builds it, so no scene or prefab needs it.
    /// </summary>
    public class SkinsPanel : MonoBehaviour
    {
        private const float CardWidth = 620f;
        private const float CardHeight = 560f;
        private const float CardGap = 60f;
        private const float DragonSize = 420f;
        private const float TailStart = 100f;   // where the flame starts, from the dragon's centre: under the tail
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private class Card
        {
            public Skin Skin;
            public GameObject Button;
            public Text ButtonText;
            public Text Hint;
        }

        private GameObject _root;
        private Card[] _cards;

        public bool IsOpen => _root != null && _root.activeSelf;

        private void OnEnable() => Cosmetics.Changed += Refresh;
        private void OnDisable() => Cosmetics.Changed -= Refresh;

        public void Open()
        {
            Refresh();
            _root.SetActive(true);
        }

        public void Close() => _root.SetActive(false);

        /// <summary>The button's text on a skin's card, or how to earn the skin while it's locked.</summary>
        public string CardText(string skinId)
        {
            Card card = System.Array.Find(_cards, c => c.Skin.Id == skinId);
            return card.Button.activeSelf ? card.ButtonText.text : card.Hint.text;
        }

        /// <summary>What a card's button does (public so tests can press it).</summary>
        public void Press(Skin skin)
        {
            Cosmetics.Toggle(skin);
            Refresh();
        }

        public void Refresh()
        {
            if (_root == null) return;
            foreach (Card card in _cards)
            {
                bool earned = Cosmetics.IsUnlocked(card.Skin.Id);
                card.Button.SetActive(earned);
                card.ButtonText.text = Cosmetics.IsWorn(card.Skin) ? "TAKE OFF" : "WEAR";
                card.Hint.gameObject.SetActive(!earned);
            }
        }

        // ── Building the UI ─────────────────────────────────────────

        public void Build(Font displayFont, Font uiFont)
        {
            if (_root != null) return;
            var canvas = UiBuild.Canvas(transform, "SkinsCanvas", 120);   // over the settings (110)
            var back = UiBuild.Image(canvas, "Skins", UiBuild.Space);
            UiBuild.Stretch(back.rectTransform);
            _root = back.gameObject;
            var root = back.rectTransform;

            var heading = UiBuild.Text(root, "Heading", "SHIP SKINS", displayFont, 96, UiBuild.Ice);
            UiBuild.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(1200f, 130f)).anchoredPosition = new Vector2(0f, -85f);

            var art = FindFirstObjectByType<ShipArt>(FindObjectsInactive.Include);
            var flame = FindFirstObjectByType<FlameView>(FindObjectsInactive.Include);
            Skin[] skins = Cosmetics.Catalogue;
            _cards = new Card[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                float x = (i - (skins.Length - 1) * 0.5f) * (CardWidth + CardGap);
                _cards[i] = BuildCard(root, skins[i], x, uiFont, art, flame);
            }

            var close = UiBuild.Button(root, "Back", "BACK", uiFont, 52, Close);
            UiBuild.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(420f, 110f)).anchoredPosition = new Vector2(0f, 85f);   // level with the settings' Back
            _root.SetActive(false);
        }

        private Card BuildCard(RectTransform root, Skin skin, float x, Font font, ShipArt art, FlameView flame)
        {
            var box = UiBuild.Image(root, skin.Id, UiBuild.Panel).rectTransform;
            UiBuild.Place(box, Middle, new Vector2(CardWidth, CardHeight)).anchoredPosition = new Vector2(x, 0f);
            var card = new Card { Skin = skin };

            // the dragon flies to the right, with its flame behind it
            var picture = UiBuild.Place(UiBuild.Rect(box, "Picture"), Middle, Vector2.zero);
            picture.anchoredPosition = new Vector2(80f, 90f);
            picture.localRotation = Quaternion.Euler(0f, 0f, -90f);
            if (flame != null && flame.Shader != null)
            {
                var fire = UiBuild.Place(UiBuild.Rect(picture, "Flame"), Middle, new Vector2(10f, 10f)).gameObject.AddComponent<UiFlame>();
                bool magenta = skin.Id == Cosmetics.MagentaFlame;
                fire.Set(flame.Shader, magenta ? flame.MagentaColors : flame.SoftColors, 50f, 330f, TailStart);
            }
            if (art != null)
            {
                var dragon = UiBuild.Image(picture, "Dragon", Color.white);
                dragon.sprite = art.Portrait(gold: skin.Id == Cosmetics.GoldNose);
                dragon.raycastTarget = false;
                UiBuild.Place(dragon.rectTransform, Middle, new Vector2(DragonSize, DragonSize));
            }

            var name = UiBuild.Text(box, "Name", skin.Name, font, 48, UiBuild.Ice);
            UiBuild.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(CardWidth, 60f)).anchoredPosition = new Vector2(0f, 180f);

            var button = UiBuild.Button(box, "Wear", "WEAR", font, 44, () => Press(skin));
            UiBuild.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(340f, 110f)).anchoredPosition = new Vector2(0f, 80f);
            card.Button = button.gameObject;
            card.ButtonText = button.GetComponentInChildren<Text>();

            card.Hint = UiBuild.Text(box, "Hint", Cosmetics.HowToEarn(skin.EarnedBy), font, 34, UiBuild.Muted);
            UiBuild.Place(card.Hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(CardWidth - 40f, 110f)).anchoredPosition = new Vector2(0f, 80f);
            return card;
        }
    }
}
