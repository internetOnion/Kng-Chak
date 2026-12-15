using System.Collections.Generic;
using KngChak.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>Makes upgrade and pool assets in memory for the upgrade tests, and cleans them up.</summary>
    internal class UpgradeTestUtil
    {
        private readonly List<Object> _made = new List<Object>();

        public UpgradeDefinition Card(string name, UpgradeFamily family, int maxStacks = 2, params StatModifier[] mods)
        {
            var card = ScriptableObject.CreateInstance<UpgradeDefinition>();
            card.name = name;
            _made.Add(card);

            var so = new SerializedObject(card);
            Prop(so, "<DisplayName>k__BackingField").stringValue = name;
            Prop(so, "<Family>k__BackingField").intValue = (int)family;
            Prop(so, "<MaxStacks>k__BackingField").intValue = maxStacks;
            var list = Prop(so, "<Modifiers>k__BackingField");
            list.arraySize = mods.Length;
            for (int i = 0; i < mods.Length; i++)
            {
                var el = list.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("<Stat>k__BackingField").intValue = (int)mods[i].Stat;
                el.FindPropertyRelative("<Op>k__BackingField").intValue = (int)mods[i].Op;
                el.FindPropertyRelative("<Value>k__BackingField").floatValue = mods[i].Value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        public UpgradePool Pool(params UpgradeDefinition[] cards)
        {
            var pool = ScriptableObject.CreateInstance<UpgradePool>();
            _made.Add(pool);
            var so = new SerializedObject(pool);
            var list = Prop(so, "<Upgrades>k__BackingField");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return pool;
        }

        public T Track<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        public void Cleanup()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private static SerializedProperty Prop(SerializedObject so, string name)
        {
            var prop = so.FindProperty(name);
            Assert.IsNotNull(prop, $"no serialized field {name} on {so.targetObject.GetType().Name}");
            return prop;
        }
    }
}
