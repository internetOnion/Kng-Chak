using KngChak.Data;
using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The How to Play screen, on the real MenuScreens prefab, so a missing reference shows up here.</summary>
    public class HowToPlayTests
    {
        private GameObject _go;
        private HowToPlayPanel _panel;

        [SetUp]
        public void SetUp()
        {
            _go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/MenuScreens.prefab"));
            _panel = _go.GetComponent<HowToPlayPanel>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        private Transform Page(string title) => _go.transform.Find("HowToPlayCanvas/HowToPlay/" + title);

        [Test]
        public void Opens_on_the_first_page_and_closes()
        {
            Assert.IsFalse(_panel.IsOpen);
            _panel.Open(touch: true);
            _panel.NextPage();
            _panel.Close();
            Assert.IsFalse(_panel.IsOpen);

            _panel.Open(touch: true);
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("CONTROLS", _panel.Title);
        }

        [Test]
        public void Pages_stop_at_both_ends()
        {
            _panel.Open(touch: true);
            Transform root = _go.transform.Find("HowToPlayCanvas/HowToPlay");
            _panel.PreviousPage();
            Assert.AreEqual(0, _panel.Page);
            Assert.IsFalse(root.Find("Previous").gameObject.activeSelf);

            for (int i = 0; i < _panel.PageCount + 2; i++) _panel.NextPage();
            Assert.AreEqual(_panel.PageCount - 1, _panel.Page);
            Assert.IsFalse(root.Find("Next").gameObject.activeSelf);
            Assert.IsTrue(root.Find("Previous").gameObject.activeSelf);
        }

        [Test]
        public void Buttons_are_centred_on_every_page_and_next_stays_put()
        {
            _panel.Open(touch: true);
            Transform root = _go.transform.Find("HowToPlayCanvas/HowToPlay");
            var next = (RectTransform)root.Find("Next");
            float firstNext = next.anchoredPosition.x;
            for (int page = 0; page < _panel.PageCount; page++)
            {
                float left = float.PositiveInfinity, right = float.NegativeInfinity;
                foreach (string name in new[] { "Previous", "Close", "Next" })
                {
                    var button = (RectTransform)root.Find(name);
                    if (!button.gameObject.activeSelf) continue;
                    left = Mathf.Min(left, button.anchoredPosition.x - button.sizeDelta.x * 0.5f);
                    right = Mathf.Max(right, button.anchoredPosition.x + button.sizeDelta.x * 0.5f);
                }
                Assert.AreEqual(0f, left + right, 0.01f, "page " + page);
                // a tap in the middle of page 1's Next hits Next on the later pages too
                if (next.gameObject.activeSelf) Assert.Less(Mathf.Abs(firstNext - next.anchoredPosition.x), next.sizeDelta.x * 0.5f, "page " + page);
                _panel.NextPage();
            }
        }

        [Test]
        public void Controls_match_the_device()
        {
            _panel.Open(touch: true);
            Assert.IsTrue(_panel.ShowsTouchControls);
            Assert.IsFalse(Page("CONTROLS/Mouse").gameObject.activeSelf);

            _panel.Open(touch: false);
            Assert.IsFalse(_panel.ShowsTouchControls);
            Assert.IsTrue(Page("CONTROLS/Mouse").gameObject.activeSelf);
        }

        [TestCase(true, "Phone")]
        [TestCase(false, "MouseBody")]
        public void Controls_point_at_a_picture_of_the_device(bool touch, string device)
        {
            _panel.Open(touch);
            Transform controls = Page(touch ? "CONTROLS/Touch" : "CONTROLS/Mouse");
            Assert.IsNotNull(controls.Find(device).GetComponent<UnityEngine.UI.Image>().sprite, "no picture in UiArt");
            foreach (string action in new[] { "STEER", "BOOST", "BRAKE", "PAUSE" })
            {
                Assert.IsNotNull(controls.Find(action), action);
                Assert.IsNotNull(controls.Find(action + "Dot"), action);
            }
        }

        [Test]
        public void Prefab_has_its_pictures_and_all_five_rocks()
        {
            _panel.Open(touch: true);

            foreach (string picture in new[] { "HEAT, TURN, BOOST/Step1", "HEAT, TURN, BOOST/Step3", "ORBIT AND SLINGSHOT" })
            {
                Assert.IsNotNull(Page(picture + "/Ship"), picture);
                Transform flame = Page(picture + "/Flame");
                Assert.IsNotNull(flame, picture);
                Assert.IsNotNull(flame.GetComponent<CanvasRenderer>(), picture + ": the flame can't be drawn");
            }
            Assert.IsNotNull(Page("HEAT, TURN, BOOST/Step1/Cracks"));
            Assert.AreEqual(5, Page("ROCKS").childCount);
            foreach (Transform card in Page("ROCKS")) Assert.IsNotNull(card.Find("Rock"), card.name);
        }

        [Test]
        public void Break_table_follows_the_config()
        {
            var combat = ScriptableObject.CreateInstance<CombatConfig>();
            try
            {
                foreach (BreakKind kind in new[] { BreakKind.Ram, BreakKind.PushBreak, BreakKind.DiveBreak, BreakKind.Perfect })
                {
                    Assert.AreEqual("×" + combat.ScoreFor(1, kind, 0), HowToPlayText.Score(combat, kind));
                    Assert.AreEqual(kind == BreakKind.Ram ? "RESETS" : "+1", HowToPlayText.Combo(kind));
                }
                Assert.AreEqual("0", HowToPlayText.Heal(combat, BreakKind.Ram));
                Assert.AreEqual($"+{combat.PerfectHeal}%", HowToPlayText.Heal(combat, BreakKind.Perfect));
            }
            finally { Object.DestroyImmediate(combat); }
        }

        [Test]
        public void Rock_notes_follow_the_rock_types()
        {
            Assert.AreEqual("Breaks cold or hot", Note("Rock"));
            StringAssert.Contains("Heat it first", Note("Comet"));
            StringAssert.Contains("Stuns you if cold", Note("Iron"));
            var cluster = Load("Cluster");
            StringAssert.Contains($"Splits into {cluster.SplitCount}", HowToPlayText.RockNote(cluster));
        }

        private static string Note(string rock) => HowToPlayText.RockNote(Load(rock));

        private static RockTypeDefinition Load(string rock) =>
            AssetDatabase.LoadAssetAtPath<RockTypeDefinition>($"Assets/_Game/Data/Rocks/RockType_{rock}.asset");
    }
}
