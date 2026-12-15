using System.Collections.Generic;
using KngChak.Data;
using KngChak.Rocks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class RockSpriteTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void A_rock_takes_its_types_shape()
        {
            var shape = MakeSprite();
            var rock = MakeRock(MakeSprite());

            rock.Init(MakeType(shape));

            Assert.AreSame(shape, rock.GetComponent<SpriteRenderer>().sprite);
        }

        [Test]
        public void A_type_with_several_looks_picks_one_of_them()
        {
            var a = MakeSprite();
            var b = MakeSprite();
            var type = MakeType(a, b);

            for (int i = 0; i < 20; i++)
            {
                var rock = MakeRock(MakeSprite());
                rock.Init(type);
                CollectionAssert.Contains(new[] { a, b }, rock.GetComponent<SpriteRenderer>().sprite);
            }
        }

        [Test]
        public void A_type_without_sprites_keeps_the_prefabs_sprite()
        {
            var prefabSprite = MakeSprite();
            var rock = MakeRock(prefabSprite);

            rock.Init(MakeType());

            Assert.AreSame(prefabSprite, rock.GetComponent<SpriteRenderer>().sprite);
        }

        private Rock MakeRock(Sprite sprite)
        {
            var go = Make(new GameObject("Rock"));
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            return go.AddComponent<Rock>();
        }

        private RockTypeDefinition MakeType(params Sprite[] sprites)
        {
            var type = Make(ScriptableObject.CreateInstance<RockTypeDefinition>());
            var so = new SerializedObject(type);
            so.FindProperty("<Size>k__BackingField").floatValue = 1f;
            so.FindProperty("<Tint>k__BackingField").colorValue = Color.white;
            var list = so.FindProperty("<Sprites>k__BackingField");
            list.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return type;
        }

        private Sprite MakeSprite()
        {
            var tex = Make(new Texture2D(4, 4));
            return Make(Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));
        }

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }
    }
}
