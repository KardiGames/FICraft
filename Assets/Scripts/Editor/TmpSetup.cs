using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FICraft.EditorTools
{
    public static class TmpSetup
    {
        const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        const string FontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        const string UiFontPath = "Assets/Resources/FICraftUiFont.asset";
        static double _deadline;

        [MenuItem("FICraft/Import TMP Essentials")]
        public static void Import()
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool imported = AssetDatabase.LoadAssetAtPath<Object>(SettingsPath) != null;

            Debug.Log(imported
                ? "TMP Essentials imported."
                : "TMP Essentials import is pending or failed.");
        }

        public static void ImportAndWait()
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            _deadline = EditorApplication.timeSinceStartup + 120.0;
            EditorApplication.update += Poll;
        }

        [MenuItem("FICraft/Create UI Font")]
        public static void CreateUiFont()
        {
            EnsureFolder("Assets/Resources");

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontPath) != null)
            {
                Debug.Log("FICraft UI font already exists: " + UiFontPath);
                return;
            }

            Font source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (source == null)
            {
                Debug.LogError("FICraft UI font: source font not found at " + FontPath);
                return;
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (font == null)
            {
                Debug.LogError("FICraft UI font: TMP_FontAsset.CreateFontAsset failed.");
                return;
            }

            font.name = "FICraftUiFont";
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.isMultiAtlasTexturesEnabled = true;

            AssetDatabase.CreateAsset(font, UiFontPath);

            if (font.atlasTextures != null)
            {
                for (int i = 0; i < font.atlasTextures.Length; i++)
                {
                    Texture2D atlas = font.atlasTextures[i];
                    if (atlas == null)
                        continue;

                    atlas.name = "FICraftUiFont Atlas " + i;
                    atlas.hideFlags = HideFlags.None;
                    AssetDatabase.AddObjectToAsset(atlas, font);
                }
            }

            if (font.material != null)
            {
                font.material.name = "FICraftUiFont Material";
                font.material.hideFlags = HideFlags.None;
                AssetDatabase.AddObjectToAsset(font.material, font);
            }

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("FICraft UI font created: " + UiFontPath);
        }

        static void Poll()
        {
            bool imported = AssetDatabase.LoadAssetAtPath<Object>(SettingsPath) != null;
            if (!imported && EditorApplication.timeSinceStartup < _deadline)
                return;

            EditorApplication.update -= Poll;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(imported ? "TMP Essentials imported." : "TMP Essentials import TIMEOUT.");
            EditorApplication.Exit(imported ? 0 : 1);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path);
            if (parent == null)
                return;

            parent = parent.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
