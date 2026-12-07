using System;
using System.IO;
using System.Linq;
using Common.Level;
using MainScene.BattlePart.Configs;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace LikeShikaku.Editor
{
    [InitializeOnLoad]
    public static class ShikakuFontBaker
    {
        private const string Source = "Assets/Res/Fonts/NewFont.ttf";
        private const string FontPath = "Assets/_LikeShikaku/Content/Campaign/StaticGameFont.asset";
        private const string ScriptsFolder = "Assets/_LikeShikaku/Scripts";
        private const string PrefabFolder = "Assets/_LikeShikaku/Content/MainScene/BattlePart/Prefabs/";
        private const string SettingsPath = "Assets/_LikeShikaku/Content/MainScene/BattlePart/Config/BattleSettings.asset";
        private const string Request = "Temp/ShikakuFontBake.request";

        static ShikakuFontBaker()
        {
            EditorApplication.update += CheckRequest;
        }

        private static void CheckRequest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request))
            {
                return;
            }
            string operation = File.ReadAllText(Request).Trim();
            File.Delete(Request);
            if (operation == "build-addressables")
            {
                UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(out var result);
                File.WriteAllText("Temp/ShikakuFontAddressables.result", string.IsNullOrEmpty(result.Error) ? "OK" : result.Error);
                return;
            }
            Bake();
        }

        [MenuItem("Tools/军师八阵图/重新烘焙静态字体")]
        public static void Bake()
        {
            try
            {
                BakeAssets();
                File.WriteAllText("Temp/ShikakuFontBake.result", "OK");
            }
            catch (Exception exception)
            {
                File.WriteAllText("Temp/ShikakuFontBake.result", exception.ToString());
                Debug.LogException(exception);
            }
        }

        private static void BakeAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] prefabs = { PrefabFolder + "BattleHUD.prefab", PrefabFolder + "UISideBar.prefab", PrefabFolder + "UILoading.prefab" };
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(ShikakuProjectSetup.DatabasePath);
            var characters = new System.Collections.Generic.SortedSet<char>(Enumerable.Range(32, 95).Select(x => (char)x));
            void Add(string value)
            {
                foreach (char character in value ?? "")
                {
                    if (character >= 32 && !char.IsControl(character) && !char.IsSurrogate(character))
                    {
                        characters.Add(character);
                    }
                }
            }
            Add("★☆›×·：，。！？；（）【】—");
            var runtimeScripts = Directory.EnumerateFiles(ScriptsFolder, "*.cs")
                .Concat(Directory.EnumerateFiles(ScriptsFolder + "/MainScene", "*.cs", SearchOption.AllDirectories));
            foreach (string path in runtimeScripts)
            {
                Add(File.ReadAllText(path));
            }
            foreach (var config in database.Levels)
            {
                var level = config.ToData();
                Add(level.title);
                Add(level.briefing);
                foreach (var step in level.lessons)
                {
                    Add(step.text);
                }
            }
            foreach (string path in prefabs)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var text in root.GetComponentsInChildren<Text>(true)) { Add(text.text); }
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) { Add(text.text); }
                foreach (var guide in root.GetComponentsInChildren<MainScene.BattlePart.UI.GuideImagePlay>(true))
                {
                    var captions = new SerializedObject(guide).FindProperty("m_captions");
                    for (int i = 0; i < captions.arraySize; i++) { Add(captions.GetArrayElementAtIndex(i).stringValue); }
                }
            }

            var font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Source), 40, 4,
                GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            font.name = Path.GetFileNameWithoutExtension(FontPath);
            if (!font.TryAddCharacters(new string(characters.ToArray()), out string missing))
            {
                throw new InvalidOperationException("静态字库缺字：" + missing);
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            var serialized = new SerializedObject(font);
            foreach (string propertyName in new[] { "m_SourceFontFile", "m_SourceFontFile_EditorRef" })
            {
                var property = serialized.FindProperty(propertyName);
                if (property != null) { property.objectReferenceValue = null; }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var atlas = font.atlasTextures[0];
            var material = font.material;
            atlas.name = "MiSans Static Atlas";
            material.name = "MiSans Static Material";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing)
            {
                var existingAtlas = existing.atlasTextures[0];
                var existingMaterial = existing.material;
                EditorUtility.CopySerialized(atlas, existingAtlas);
                material.mainTexture = existingAtlas;
                EditorUtility.CopySerialized(material, existingMaterial);
                font.atlasTextures[0] = existingAtlas;
                font.material = existingMaterial;
                EditorUtility.CopySerialized(font, existing);
                UnityEngine.Object.DestroyImmediate(font);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(atlas);
                font = existing;
                EditorUtility.SetDirty(existingAtlas);
                EditorUtility.SetDirty(existingMaterial);
            }
            else
            {
                AssetDatabase.CreateAsset(font, FontPath);
                AssetDatabase.AddObjectToAsset(material, font);
                AssetDatabase.AddObjectToAsset(atlas, font);
            }
            EditorUtility.SetDirty(font);

            foreach (string path in prefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = false;
                    foreach (var legacy in root.GetComponentsInChildren<Text>(true))
                    {
                        var node = legacy.gameObject;
                        string value = legacy.text;
                        var color = legacy.color;
                        int size = legacy.fontSize;
                        var align = legacy.alignment;
                        bool raycast = legacy.raycastTarget;
                        bool wrap = legacy.horizontalOverflow == HorizontalWrapMode.Wrap;
                        bool richText = legacy.supportRichText;
                        UnityEngine.Object.DestroyImmediate(legacy);
                        var text = node.AddComponent<TextMeshProUGUI>();
                        text.text = value;
                        text.color = color;
                        text.fontSize = size;
                        text.alignment = new[] { TextAlignmentOptions.TopLeft, TextAlignmentOptions.Top, TextAlignmentOptions.TopRight,
                            TextAlignmentOptions.Left, TextAlignmentOptions.Center, TextAlignmentOptions.Right,
                            TextAlignmentOptions.BottomLeft, TextAlignmentOptions.Bottom, TextAlignmentOptions.BottomRight }[(int)align];
                        text.raycastTarget = raycast;
                        text.enableWordWrapping = wrap;
                        text.richText = richText;
                        changed = true;
                    }
                    foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        if (text.font != font || text.fontSharedMaterial != font.material)
                        {
                            text.font = font;
                            text.fontSharedMaterial = font.material;
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            var settings = AssetDatabase.LoadAssetAtPath<BattleSettings>(SettingsPath);
            if (settings.boardFont != font)
            {
                settings.boardFont = font;
                EditorUtility.SetDirty(settings);
            }
            AssetDatabase.SaveAssets();
            if (AssetDatabase.GetDependencies(prefabs.Append(SettingsPath).ToArray(), true).Contains(Source))
            {
                throw new InvalidOperationException("游戏界面或棋盘仍然依赖原始字体。");
            }
            Debug.Log($"静态字体烘焙完成，共 {characters.Count} 个字符。");
        }
    }
}
