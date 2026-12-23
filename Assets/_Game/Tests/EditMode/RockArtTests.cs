using System.Linq;
using System.Reflection;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Rocks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The real rock prefab with the real rock types.</summary>
    public class RockArtTests
    {
        private static readonly string[] Types = { "Shard", "Rock", "Comet", "Iron", "Cluster", "Golden" };

        private Rock _rock;

        [TearDown]
        public void TearDown()
        {
            if (_rock != null) Object.DestroyImmediate(_rock.gameObject);
            foreach (var piece in Pieces()) Object.DestroyImmediate(piece.gameObject);
        }

        [TestCaseSource(nameof(Types))]
        public void Every_sprite_has_cracks_on_the_same_canvas_and_an_offset_per_piece(string typeName)
        {
            var type = LoadType(typeName);

            Assert.AreEqual(3, type.Sprites.Length);
            Assert.AreEqual(type.Sprites.Length, type.Looks.Length);
            foreach (Sprite sprite in type.Sprites)
            {
                RockLook look = type.LookFor(sprite);
                Assert.AreEqual(sprite.name + "_prime", look.Prime.name);
                Assert.AreEqual(sprite.rect.size, look.Prime.rect.size);
                Assert.AreEqual(look.Pieces.Length, look.PieceOffsets.Length);
                Assert.IsTrue(look.Pieces.All(p => p != null && p.name.StartsWith(sprite.name + "_piece")));
            }
        }

        [TestCaseSource(nameof(Types))]
        public void Final_art_keeps_the_rocks_size_and_hit_circle(string typeName)
        {
            Spawn(typeName);
            float scale = _rock.transform.localScale.x;

            Assert.That(_rock.GetComponent<SpriteRenderer>().bounds.size.x, Is.EqualTo(2f * _rock.RockType.Size).Within(1e-3f));
            Assert.That(_rock.GetComponent<CircleCollider2D>().radius * scale, Is.EqualTo(_rock.RockType.Size).Within(1e-3f));
        }

        [TestCaseSource(nameof(Types))]
        public void Final_art_keeps_its_own_colours(string typeName)
        {
            Spawn(typeName).Shatter();

            Assert.AreEqual(Color.white, _rock.GetComponent<SpriteRenderer>().color);
            foreach (RockPiece piece in Pieces()) Assert.AreEqual(Color.white, piece.GetComponent<SpriteRenderer>().color);
        }

        [Test]
        public void Prime_lights_the_cracks_and_leaves_the_stone_alone()
        {
            var art = Spawn("Rock");
            var body = _rock.GetComponent<SpriteRenderer>();
            Assert.IsFalse(art.Cracks.enabled);

            _rock.Prime(5f);
            var glow = _rock.gameObject.AddComponent<PrimeGlow>();
            Call(glow, "Awake"); // doesn't run by itself in edit mode
            Call(glow, "Update");

            Assert.IsTrue(art.Cracks.enabled);
            Assert.AreEqual(Color.white, body.color);

            _rock.TickPrime(5f);
            Call(glow, "Update");
            Assert.IsFalse(art.Cracks.enabled);
        }

        [Test]
        public void Cracks_follow_the_sprite_when_it_changes()
        {
            var art = Spawn("Rock");
            foreach (Sprite sprite in _rock.RockType.Sprites)
            {
                _rock.GetComponent<SpriteRenderer>().sprite = sprite;
                Assert.AreSame(_rock.RockType.LookFor(sprite).Prime, art.Cracks.sprite);
            }
        }

        [TestCase("Shard", 2)]
        [TestCase("Rock", 4)]
        [TestCase("Comet", 3)]
        [TestCase("Iron", 3)]
        [TestCase("Golden", 3)]
        [TestCase("Cluster", 0)] // splits into real shards instead
        public void Breaking_leaves_the_types_pieces(string typeName, int count)
        {
            Spawn(typeName).Shatter();

            Assert.AreEqual(count, Pieces().Length);
        }

        [Test]
        public void Pieces_fly_away_from_the_centre_and_fade()
        {
            Spawn("Rock").Shatter();
            Vector3 centre = _rock.transform.position;

            foreach (RockPiece piece in Pieces())
            {
                float before = Vector2.Distance(piece.transform.position, centre);
                piece.Tick(0.4f);
                Assert.Greater(Vector2.Distance(piece.transform.position, centre), before);
                Assert.That(piece.GetComponent<SpriteRenderer>().color.a, Is.EqualTo(0.5f).Within(1e-3f));
            }
        }

        [Test]
        public void Only_the_comet_has_a_tail_and_it_points_away_from_the_planet()
        {
            Spawn("Comet");
            Transform tail = _rock.transform.Find("Tail");
            Assert.Greater(Vector2.Dot(tail.up, Vector2.right), 0.999f); // the rock is to the right of the planet
            Assert.Greater(tail.position.x, _rock.transform.position.x);

            foreach (string other in Types.Where(t => t != "Comet"))
            {
                Object.DestroyImmediate(_rock.gameObject);
                Spawn(other);
                Assert.IsNull(_rock.transform.Find("Tail"), other);
            }
        }

        private RockArt Spawn(string typeName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<Rock>("Assets/_Game/Prefabs/Rock.prefab");
            _rock = Object.Instantiate(prefab, new Vector3(20f, 0f, 0f), Quaternion.identity);
            _rock.Init(LoadType(typeName));
            var art = _rock.GetComponent<RockArt>();
            art.Dress();
            return art;
        }

        private static RockTypeDefinition LoadType(string typeName) =>
            AssetDatabase.LoadAssetAtPath<RockTypeDefinition>($"Assets/_Game/Data/Rocks/RockType_{typeName}.asset");

        private static RockPiece[] Pieces() => Object.FindObjectsByType<RockPiece>(FindObjectsSortMode.None);

        private static void Call(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
    }
}
