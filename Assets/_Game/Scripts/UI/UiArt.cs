using UnityEngine;

namespace KngChak.UI
{
    /// <summary>
    /// The final UI sprites (#94), in one asset: Resources/UiArt. The screens build themselves from code, so they
    /// take their art from here instead of each prefab holding its own list.
    /// Every sprite may be empty: the screens then fall back to their flat shapes and text.
    /// Sizes and import settings are in Docs/ui/README.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Kng Chak/UI Art")]
    public class UiArt : ScriptableObject
    {
        [Header("Buttons (sliced)")]
        [field: SerializeField] public Sprite Button { get; private set; }
        [field: SerializeField] public Sprite ButtonMain { get; private set; }

        [Header("Icons")]
        [field: SerializeField] public Sprite Play { get; private set; }
        [field: SerializeField] public Sprite Settings { get; private set; }
        [field: SerializeField] public Sprite Plus { get; private set; }
        [field: SerializeField] public Sprite Minus { get; private set; }

        [Header("Pause button")]
        [field: SerializeField] public Sprite Pause { get; private set; }
        [field: SerializeField] public Sprite PausePressed { get; private set; }

        [Header("How to Play")]
        [field: SerializeField] public Sprite Mouse { get; private set; }
        [field: SerializeField] public Sprite Phone { get; private set; }

        [Header("HUD")]
        [field: SerializeField] public Sprite HpFrame { get; private set; }
        [field: SerializeField] public Sprite HpFill { get; private set; }     // greys, tinted by HpBar
        [field: SerializeField] public Sprite HpShield { get; private set; }   // tiled
        [field: SerializeField] public Sprite HpMarks { get; private set; }
        [field: SerializeField] public Sprite RadarFrame { get; private set; }

        [Header("Logo, back to front")]
        [field: SerializeField] public Sprite LogoEye { get; private set; }
        [field: SerializeField] public Sprite LogoBlade { get; private set; }
        [field: SerializeField] public Sprite LogoFire { get; private set; }
        [field: SerializeField] public Sprite LogoName { get; private set; }

        private static UiArt s_loaded;

        /// <summary>The project's UI art. Never null: an asset with no sprites when Resources/UiArt is missing.</summary>
        public static UiArt Current
        {
            get
            {
                if (s_loaded == null) s_loaded = Resources.Load<UiArt>("UiArt");
                if (s_loaded == null) s_loaded = CreateInstance<UiArt>();
                return s_loaded;
            }
        }
    }
}
