using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace KngChak.EditorTools
{
    /// <summary>
    /// Kng Chak → Build Font Assets: makes the TextMeshPro SDF assets for Jost (UI and numbers) and
    /// Atomic Age (display text) next to their .ttf and OFL licence in Fonts/, and makes Jost the
    /// default TMP font so the HUD and new text use it. Safe to run again: it rebuilds both assets.
    /// Needs TMP Essential Resources (Window → TextMeshPro → Import TMP Essential Resources).
    /// </summary>
    public static class FontAssetBuilder
    {
        private const string JostTtf = "Assets/_Game/Fonts/Jost/Jost[wght].ttf";
        private const string JostAsset = "Assets/_Game/Fonts/Jost/Jost SDF.asset";
        private const string AtomicTtf = "Assets/_Game/Fonts/AtomicAge/AtomicAge-Regular.ttf";
        private const string AtomicAsset = "Assets/_Game/Fonts/AtomicAge/AtomicAge SDF.asset";

        // Printable ASCII plus the symbols the HUD, callouts and cards use.
        // Glyphs a font doesn't have (→ ● ○ in both fonts) come from the fallback font instead.
        private const string Extra = "×→●○…–—·°";

        private const int SamplingSize = 90;
        private const int Padding = 9;
        private const int AtlasSize = 1024;

        [MenuItem("Kng Chak/Build Font Assets")]
        public static void Build()
        {
            if (TMP_Settings.instance == null)
            {
                EditorUtility.DisplayDialog("Build Font Assets",
                    "TextMeshPro's essential resources aren't in the project yet.\n\n" +
                    "Import them first: Window → TextMeshPro → Import TMP Essential Resources, then run this again.",
                    "OK");
                return;
            }

            string chars = Characters();
            var fallback = TMP_Settings.defaultFontAsset;   // LiberationSans SDF from the essentials, before we replace it
            if (fallback != null && (fallback.name.StartsWith("Jost") || fallback.name.StartsWith("AtomicAge")))
                fallback = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

            var report = new List<string>();
            var jost = Make(JostTtf, JostAsset, chars, fallback, report);
            Make(AtomicTtf, AtomicAsset, chars, fallback, report);

            if (jost != null) SetDefaultFont(jost);
            AssetDatabase.SaveAssets();

            string message = string.Join("\n", report);
            Debug.Log("[Fonts] " + message.Replace("\n", " | "));
            EditorUtility.DisplayDialog("Build Font Assets", message, "OK");
        }

        private static TMP_FontAsset Make(string ttfPath, string assetPath, string chars, TMP_FontAsset fallback, List<string> report)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                report.Add($"Missing {ttfPath}");
                return null;
            }

            // rebuild from scratch, so a second run doesn't keep stale glyphs or sub-assets
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);

            var asset = TMP_FontAsset.CreateFontAsset(font, SamplingSize, Padding, GlyphRenderMode.SDFAA,
                AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            string name = Path.GetFileNameWithoutExtension(assetPath);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, assetPath);

            // the atlas texture and material live inside the font asset
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            asset.TryAddCharacters(chars, out string missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;   // ship a fixed atlas; no font file lookups at runtime

            if (fallback != null)
                asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

            EditorUtility.SetDirty(asset);
            report.Add(string.IsNullOrEmpty(missing)
                ? $"{name}: every character"
                : $"{name}: not in the font, from {(fallback != null ? fallback.name : "no fallback")}: {Describe(missing)}");
            return asset;
        }

        // Jost becomes the font for the HUD (#20) and any new TMP text
        private static void SetDefaultFont(TMP_FontAsset jost)
        {
            var settings = new SerializedObject(TMP_Settings.instance);
            var prop = settings.FindProperty("m_defaultFontAsset");
            if (prop == null)
            {
                Debug.LogWarning("[Fonts] Couldn't find TMP Settings' default font; set it to Jost SDF by hand.");
                return;
            }
            prop.objectReferenceValue = jost;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(TMP_Settings.instance);
        }

        private static string Characters()
        {
            var sb = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) sb.Append(c);
            sb.Append(Extra);
            return sb.ToString();
        }

        private static string Describe(string chars)
        {
            var parts = new List<string>();
            foreach (char c in chars) parts.Add($"{c} (U+{(int)c:X4})");
            return string.Join(", ", parts);
        }
    }
}
