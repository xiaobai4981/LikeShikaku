using System;
using System.IO;
using MainScene.BattlePart.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LikeShikaku.Editor
{
    // 只在菜单或请求时制作资源，运行时 UI 布局完全来自预制体。
    [InitializeOnLoad]
    public static class ShikakuLoadingSetup
    {
        private const string Folder = "Assets/_LikeShikaku/Content/MainScene/BattlePart/Prefabs/";
        private const string Request = "Temp/ShikakuLoadingSetup.request";
        private static readonly Color Ink = new Color(.12f, .23f, .19f);
        private static readonly Color Gold = new Color(.96f, .81f, .46f);

        static ShikakuLoadingSetup()
        {
            EditorApplication.update += CheckRequest;
        }

        private static void CheckRequest()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
            File.Delete(Request);
            try
            {
                Create();
                File.WriteAllText("Temp/ShikakuLoadingSetup.result", "OK");
            }
            catch (Exception exception)
            {
                File.WriteAllText("Temp/ShikakuLoadingSetup.result", exception.ToString());
                Debug.LogException(exception);
            }
        }

        [MenuItem("Tools/军师八阵图/补齐加载界面与侧栏轮播")]
        public static void Create()
        {
            CreateLoading();
            AddLoadingNotice();
            CreateGuide();
            AssetDatabase.SaveAssets();
            ShikakuFontBaker.Bake();
        }

        private static void CreateLoading()
        {
            string path = Folder + "UILoading.prefab";
            if (File.Exists(path))
            {
                return;
            }
            var root = Rect("UILoading", null, Vector2.zero, Vector2.one);
            try
            {
                var background = root.gameObject.AddComponent<Image>();
                background.color = Ink;
                var art = Picture("Background", root, "Assets/_LikeShikaku/Art/KingdomFormation/07_Backgrounds/training_ground_day.png",
                    Vector2.zero, Vector2.one);
                art.color = new Color(.4f, .48f, .42f);
                var shade = Rect("Shade", root, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                shade.color = new Color(.05f, .12f, .1f, .65f);
                Label("Title", root, "军师八阵图", 56, Gold, new Vector2(.08f, .8f), new Vector2(.92f, .9f));
                Label("Subtitle", root, "运筹帷幄 · 方寸布阵", 26, Gold, new Vector2(.08f, .74f), new Vector2(.92f, .8f));
                Picture("Advisor", root, "Assets/_LikeShikaku/Art/KingdomFormation/01_Characters/ZhugeLiang/zhuge_think.png",
                    new Vector2(.2f, .34f), new Vector2(.8f, .71f));
                var progress = Rect("Progress", root, new Vector2(.12f, .075f), new Vector2(.88f, .093f));
                progress.gameObject.AddComponent<Image>().color = new Color(.07f, .12f, .1f);
                var fill = Rect("Fill", progress, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                fill.color = Gold;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = 0;
                fill.fillAmount = 0;
                Label("Percentage", root, "0%", 28, Gold, new Vector2(.12f, .035f), new Vector2(.88f, .07f));
                Label("Stage", root, "正在准备军阵", 26, Color.white, new Vector2(.08f, .1f), new Vector2(.92f, .135f));
                Label("Tip", root, "每块军阵恰含一道军令，格数须与军令相同", 22, Gold,
                    new Vector2(.08f, .325f), new Vector2(.92f, .36f));
                Label("HealthTitle", root, "《健康游戏忠告》", 28, Gold, new Vector2(.05f, .2732f), new Vector2(.95f, .31f));
                var advice = Label("HealthAdvice", root,
                    "抵制不良游戏，拒绝盗版游戏。注意自我保护，谨防受骗上当\n适度游戏益脑，沉迷游戏伤身。合理安排时间，享受健康生活",
                    22, Color.white, new Vector2(.05f, .2012f), new Vector2(.95f, .2732f));
                advice.enableAutoSizing = true;
                advice.fontSizeMin = 16;
                advice.fontSizeMax = 22;
                Label("Copyright", root, "著作权人：\n认证号：", 22, Color.white, new Vector2(.05f, .15f), new Vector2(.95f, .2012f));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root.gameObject);
            }
        }

        private static void AddLoadingNotice()
        {
            string path = Folder + "UILoading.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.Find("HealthTitle")) { return; }
                var title = Label("HealthTitle", root.transform, "《健康游戏忠告》", 28, Gold,
                    new Vector2(.05f, .2732f), new Vector2(.95f, .31f));
                var advice = Label("HealthAdvice", root.transform,
                    "抵制不良游戏，拒绝盗版游戏。注意自我保护，谨防受骗上当\n适度游戏益脑，沉迷游戏伤身。合理安排时间，享受健康生活", 22, Color.white,
                    new Vector2(.05f, .2012f), new Vector2(.95f, .2732f));
                advice.enableAutoSizing = true;
                advice.fontSizeMin = 16;
                advice.fontSizeMax = 22;
                if (!root.transform.Find("Copyright"))
                {
                    Label("Copyright", root.transform, "著作权人：\n认证号：", 22, Color.white,
                        new Vector2(.05f, .15f), new Vector2(.95f, .2012f));
                }
                void Move(string name, float left, float bottom, float right, float top)
                {
                    var rect = (RectTransform)root.transform.Find(name);
                    rect.anchorMin = new Vector2(left, bottom);
                    rect.anchorMax = new Vector2(right, top);
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                }
                Move("Progress", .12f, .075f, .88f, .093f);
                Move("Percentage", .12f, .035f, .88f, .07f);
                Move("Stage", .08f, .1f, .92f, .135f);
                Move("Tip", .08f, .325f, .92f, .36f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CreateGuide()
        {
            string path = Folder + "UISideBar.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var panel = (RectTransform)root.transform.Find("Parchment");
                var content = panel.Find("Viewport/Content");
                var oldGuide = content.Find("Guide");
                if (oldGuide && new SerializedObject(oldGuide.GetComponent<GuideImagePlay>()).FindProperty("m_pages").arraySize > 0)
                {
                    return;
                }
                if (oldGuide) { UnityEngine.Object.DestroyImmediate(oldGuide.gameObject); }
                panel.anchorMin = new Vector2(.05f, .3f);
                panel.anchorMax = new Vector2(.95f, .7f);
                panel.GetComponent<ScrollRect>().horizontal = false;
                var guide = Rect("Guide", content, Vector2.zero, Vector2.one);
                guide.SetSiblingIndex(1);
                var layout = guide.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = 240;
                layout.preferredHeight = 270;
                var hitArea = guide.gameObject.AddComponent<Image>();
                hitArea.color = new Color(0, 0, 0, 0);
                var caption = Label("Caption", guide, "", 22, Ink, Vector2.zero, new Vector2(1, .16f));
                var player = guide.gameObject.AddComponent<GuideImagePlay>();
                var serialized = new SerializedObject(player);
                serialized.FindProperty("m_caption").objectReferenceValue = caption;
                string[] captions = { "打开抖音首页", "点击左上角侧边栏菜单", "找到最近玩过的军师八阵图", "点击游戏返回并领取奖励" };
                var frames = serialized.FindProperty("m_pages");
                var texts = serialized.FindProperty("m_captions");
                frames.arraySize = texts.arraySize = captions.Length;
                for (int i = 0; i < captions.Length; i++)
                {
                    var page = Rect("Step" + (i + 1), guide, new Vector2(0, .18f), Vector2.one);
                    var group = page.gameObject.AddComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    if (i < 2)
                    {
                        Picture("Screenshot", page, $"Assets/_LikeShikaku/Art/KingdomFormation/UI/Sidebar/{i + 1}.png", Vector2.zero, Vector2.one);
                    }
                    else
                    {
                        page.gameObject.AddComponent<Image>().color = new Color(.94f, .95f, .94f);
                        Label("SidebarTitle", page, "抖音侧边栏 · 最近玩过", 24, Ink, new Vector2(.02f, .76f), new Vector2(.98f, 1));
                        Picture("GameIcon", page, "Assets/_LikeShikaku/Art/KingdomFormation/01_Characters/ZhugeLiang/zhuge_think.png",
                            new Vector2(.08f, .17f), new Vector2(.38f, .75f));
                        Label("GameName", page, "军师八阵图", 30, Ink, new Vector2(.4f, .42f), new Vector2(.95f, .7f));
                        Label("Action", page, i == 2 ? "最近玩过" : "点击进入 ›", 24, Ink, new Vector2(.4f, .15f), new Vector2(.95f, .4f));
                        Label("Example", page, "操作示意", 16, Ink, new Vector2(.72f, 0), new Vector2(.98f, .15f));
                    }
                    group.alpha = i == 0 ? 1 : 0;
                    page.gameObject.SetActive(i == 0);
                    frames.GetArrayElementAtIndex(i).objectReferenceValue = group;
                    texts.GetArrayElementAtIndex(i).stringValue = captions[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.layer = 5;
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Picture(string name, Transform parent, string path, Vector2 min, Vector2 max)
        {
            var image = Rect(name, parent, min, max).gameObject.AddComponent<Image>();
            image.sprite = path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string value, float size, Color color, Vector2 min, Vector2 max)
        {
            var text = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_LikeShikaku/Content/Campaign/StaticGameFont.asset");
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
