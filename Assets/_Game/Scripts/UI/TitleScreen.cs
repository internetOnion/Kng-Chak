using KngChak.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The title screen: the logo, planet select (locked planets shown locked), endless once unlocked, and Play.
    /// Shows while GameFlow is on Start, and turns off GameFlow's tap-anywhere start so only Play begins a run.
    /// Builds its own canvas from code, so the prefab only needs this component and the fonts.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [Tooltip("Atomic Age (the .ttf): the logo. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): buttons and labels. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private const float CardWidth = 300f;
        private const float CardHeight = 170f;
        private const float CardGap = 36f;

        private GameObject _root;
        private Button[] _planetCards;
        private Text[] _planetStatus;
        private Image[] _planetRims;
        private Button _endlessCard;
        private Text _endlessStatus;
        private Image _endlessRim;

        public bool IsShowing => _root != null && _root.activeSelf;

        /// <summary>"SELECTED", "LOCKED" or "" for each planet card, left to right.</summary>
        public string PlanetStatus(int i) => _planetStatus[i].text;
        public bool PlanetInteractable(int i) => _planetCards[i].interactable;
        public bool EndlessInteractable => _endlessCard.interactable;

        private void Awake()
        {
            if (_flow == null) _flow = FindFirstObjectByType<GameFlow>();
            if (_flow != null) _flow.TapToStart = false;
            UiBuild.EnsureEventSystem();
            Build();
        }

        private void OnEnable()
        {
            if (_flow != null) _flow.StateChanged += Show;
            Show(_flow != null ? _flow.Current : GameFlow.State.Start);
        }

        private void OnDisable()
        {
            if (_flow != null) _flow.StateChanged -= Show;
        }

        public void Show(GameFlow.State state)
        {
            Build();
            _root.SetActive(state == GameFlow.State.Start);
            if (state == GameFlow.State.Start) Refresh();
        }

        /// <summary>Redraws the cards from Progress: locked, open or selected.</summary>
        public void Refresh()
        {
            Build();
            for (int i = 0; i < _planetCards.Length; i++)
            {
                bool open = Progress.IsUnlocked(i);
                bool selected = open && !Progress.EndlessSelected && Progress.Selected == i;
                _planetCards[i].interactable = open;
                _planetStatus[i].text = selected ? "SELECTED" : open ? "" : "LOCKED";
                _planetRims[i].enabled = selected;
            }
            _endlessCard.interactable = Progress.EndlessUnlocked;
            _endlessStatus.text = Progress.EndlessSelected ? "SELECTED" : Progress.EndlessUnlocked ? "" : "LOCKED";
            _endlessRim.enabled = Progress.EndlessSelected;
        }

        public void SelectPlanet(int i)
        {
            if (Progress.Select(i)) Refresh();
        }

        public void SelectEndless()
        {
            if (Progress.SelectEndless()) Refresh();
        }

        // ── Building the UI ─────────────────────────────────────────

        public void Build()
        {
            if (_root != null) return;
            var canvas = UiBuild.Canvas(transform, "TitleCanvas", 50);
            var dim = UiBuild.Image(canvas, "Title", new Color(UiBuild.Space.r, UiBuild.Space.g, UiBuild.Space.b, 0.72f));
            UiBuild.Stretch(dim.rectTransform);   // also keeps taps off the game
            _root = dim.gameObject;
            var root = dim.rectTransform;

            var logo = UiBuild.Text(root, "Logo", "KNG CHAK", _displayFont, 190, UiBuild.Ice);
            UiBuild.Place(logo.rectTransform, new Vector2(0.5f, 0.76f), new Vector2(1400f, 230f));

            // planet cards in a row, then endless
            int n = Progress.Planets.Length;
            _planetCards = new Button[n];
            _planetStatus = new Text[n];
            _planetRims = new Image[n];
            float total = (n + 1) * CardWidth + n * CardGap;
            for (int i = 0; i <= n; i++)
            {
                bool endless = i == n;
                string name = endless ? "ENDLESS" : Progress.Planets[i];
                int index = i;
                var card = MakeCard(root, name, endless ? (UnityEngine.Events.UnityAction)SelectEndless : () => SelectPlanet(index),
                    -total / 2f + CardWidth / 2f + i * (CardWidth + CardGap), out var status, out var rim);
                if (endless)
                {
                    _endlessCard = card;
                    _endlessStatus = status;
                    _endlessRim = rim;
                }
                else
                {
                    _planetCards[i] = card;
                    _planetStatus[i] = status;
                    _planetRims[i] = rim;
                }
            }

            var play = UiBuild.Button(root, "Play", "PLAY", _uiFont, 64, () => { if (_flow != null) _flow.Play(); });
            UiBuild.Place((RectTransform)play.transform, new Vector2(0.5f, 0.17f), new Vector2(460f, 130f));

            // settings: top-right, out of the way of the thumbs
            var settings = UiBuild.Button(root, "Settings", "SETTINGS", _uiFont, 36, SettingsPanel.OpenInScene);
            var s = UiBuild.Place((RectTransform)settings.transform, new Vector2(1f, 1f), new Vector2(280f, 96f));
            s.anchoredPosition = new Vector2(-40f - 140f, -40f - 48f);
        }

        private Button MakeCard(RectTransform root, string name, UnityEngine.Events.UnityAction onClick, float x, out Text status, out Image rim)
        {
            // the rim is a slightly larger cyan panel behind the card, shown on the selected one
            rim = UiBuild.Image(root, name + "Rim", UiBuild.Atmos);
            UiBuild.Place(rim.rectTransform, new Vector2(0.5f, 0.47f), new Vector2(CardWidth + 12f, CardHeight + 12f));
            rim.rectTransform.anchoredPosition = new Vector2(x, 0f);
            rim.raycastTarget = false;

            var card = UiBuild.Button(root, name, null, _uiFont, 0, onClick);
            var rt = UiBuild.Place((RectTransform)card.transform, new Vector2(0.5f, 0.47f), new Vector2(CardWidth, CardHeight));
            rt.anchoredPosition = new Vector2(x, 0f);
            var label = UiBuild.Text(rt, "Name", name, _uiFont, 44, UiBuild.Ice);
            UiBuild.Place(label.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(CardWidth, 60f));
            status = UiBuild.Text(rt, "Status", "", _uiFont, 26, UiBuild.Muted);
            UiBuild.Place(status.rectTransform, new Vector2(0.5f, 0.28f), new Vector2(CardWidth, 40f));
            return card;
        }
    }
}
