using TMPro;
using System;
using System.Linq;
using MainScene;
using MainScene.BattlePart.Shikaku;
using MainScene.BattlePart.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace LikeShikaku.Editor
{
    public static partial class ShikakuValidationRunner
    {
        private static bool CheckReleaseFlows(MainSceneGameMode mode)
        {
            var hud = mode.HUD;
            int phase = SessionState.GetInt("Shikaku.ReleasePhase", 0);
            bool Wait(float duration)
            {
                return EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.ReleaseTime", 0) < duration;
            }

            void Next()
            {
                SessionState.SetInt("Shikaku.ReleasePhase", phase + 1);
                SessionState.SetFloat("Shikaku.ReleaseTime", (float)EditorApplication.timeSinceStartup);
            }

            void Click(string caption)
            {
                var button = hud.GetComponentsInChildren<Button>().FirstOrDefault(x => x.gameObject.activeInHierarchy && x.GetComponentInChildren<TextMeshProUGUI>()?.text == caption);
                if (!button || !button.interactable)
                {
                    throw new Exception("菜单按钮不可用：" + caption);
                }

                Canvas.ForceUpdateCanvases();
                var position = RectTransformUtility.WorldToScreenPoint(null, button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
                if (hits.Count == 0 || (hits[0].gameObject != button.gameObject && !hits[0].gameObject.transform.IsChildOf(button.transform)))
                {
                    throw new Exception("菜单按钮被遮挡或不在可点击区域：" + caption + "；最上层：" + (hits.Count == 0 ? "无" : hits[0].gameObject.name));
                }

                button.onClick.Invoke();
            }

            if (phase == 0)
            {
                Next();
                return false;
            }

            if (phase == 1)
            {
                if (Wait(1.7f))
                {
                    return false;
                }

                if (hud.transform.Find("Result")?.gameObject.activeInHierarchy != true)
                {
                    throw new Exception("成阵后未显示结算。");
                }

                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Result.png");
                Next();
                return false;
            }

            if (phase == 2)
            {
                if (Wait(.2f))
                {
                    return false;
                }

                hud.ShowHome();
                Next();
                return false;
            }

            if (phase == 3)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                if (!SessionState.GetBool("Shikaku.ReleasePickerOpened", false))
                {
                    Click("选择关卡");
                    SessionState.SetBool("Shikaku.ReleasePickerOpened", true);
                    SessionState.SetFloat("Shikaku.ReleaseTime", (float)EditorApplication.timeSinceStartup);
                    return false;
                }

                if (!SessionState.GetBool("Shikaku.ReleasePickerCaptured", false))
                {
                    ScreenCapture.CaptureScreenshot("Temp/Shikaku-Chapters.png");
                    SessionState.SetBool("Shikaku.ReleasePickerCaptured", true);
                    SessionState.SetFloat("Shikaku.ReleaseTime", (float)EditorApplication.timeSinceStartup);
                    return false;
                }

                int navigation = SessionState.GetInt("Shikaku.ReleasePickerNavigation", 0);
                if (navigation < 2)
                {
                    Click(navigation == 0 ? "上一章" : "下一章");
                    SessionState.SetInt("Shikaku.ReleasePickerNavigation", navigation + 1);
                    SessionState.SetFloat("Shikaku.ReleaseTime", (float)EditorApplication.timeSinceStartup);
                    return false;
                }

                Click("返回布阵");
                hud.ShowHome();
                hud.ShowSettings();
                Next();
                return false;
            }

            if (phase == 4)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                if (hud.GetComponentsInChildren<Button>().Count(x => x.gameObject.activeInHierarchy && (x.name == "Sound" || x.name == "Music" || x.name == "Motion")) != 3)
                {
                    throw new Exception("设置选项不完整。");
                }

                foreach (string cue in new[]
                {
                    "Camp",
                    "Click",
                    "Deploy",
                    "Remove",
                    "Error",
                    "Hint",
                    "Victory",
                    "Defeat"
                }

                )
                {
                    if (!AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_LikeShikaku/Content/Campaign/Audio/" + cue + ".wav"))
                    {
                        throw new Exception("声音未随包加载：" + cue);
                    }
                }

                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Settings.png");
                Next();
                return false;
            }

            if (phase == 5)
            {
                if (Wait(.2f))
                {
                    return false;
                }

                Click("返回");
                SessionState.SetString("Shikaku.CampaignBeforeDaily", JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data));
                Click("每日推演");
                Next();
                return false;
            }

            if (phase == 6)
            {
                if (Wait(.5f))
                {
                    return false;
                }

                if (!mode.IsDailyChallenge || !mode.BattleManager.ShikakuModel.Level.id.StartsWith("daily-"))
                {
                    throw new Exception("未进入每日挑战。");
                }

                var model = mode.BattleManager.ShikakuModel;
                var solved = ShikakuSolver.Solve(model.Level, null, 1).solutions[0];
                model.Submit(solved[0]);
                mode.BattleManager.Tick();
                if (JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data) != SessionState.GetString("Shikaku.CampaignBeforeDaily", ""))
                {
                    throw new Exception("每日挑战覆盖闯关进度。");
                }

                mode.RestartLevel();
                if (!mode.IsDailyChallenge || mode.BattleManager.ShikakuModel.Regions.Count != 0)
                {
                    throw new Exception("每日重试没有正确重置。");
                }

                Next();
                return false;
            }

            if (phase == 7)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                var model = mode.BattleManager.ShikakuModel;
                var solved = ShikakuSolver.Solve(model.Level, null, 1).solutions[0];
                model.Submit(solved[0]);
                mode.BattleManager.Tick();
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Daily.png");
                Next();
                return false;
            }

            if (phase == 8)
            {
                if (Wait(.7f))
                {
                    return false;
                }

                var model = mode.BattleManager.ShikakuModel;
                foreach (var rect in ShikakuSolver.Solve(model.Level, model.Regions, 1).solutions[0])
                {
                    if (!model.Regions.Contains(rect))
                    {
                        model.Submit(rect);
                    }
                }

                mode.BattleManager.Tick();
                if (model.Status != E_ShikakuPlayStatus.Won)
                {
                    throw new Exception("每日挑战无法完成。");
                }

                Next();
                return false;
            }

            if (phase == 9)
            {
                if (Wait(1.7f))
                {
                    return false;
                }

                hud.ShowHome();
                if (mode.IsDailyChallenge || !mode.BattleManager.ShikakuModel.Level.id.Equals(mode.Campaign[mode.CurrentLevelIndex].id))
                {
                    throw new Exception("返回首页未恢复闯关。");
                }

                if (JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data) != SessionState.GetString("Shikaku.CampaignBeforeDaily", ""))
                {
                    throw new Exception("返回闯关时进度变化。");
                }

                if (PlayerPrefs.GetString("Shikaku.KingdomFormation.Save.v1", "") != SessionState.GetString("Shikaku.FormalSaveBefore", "") || PlayerPrefs.GetString("Shikaku.KingdomFormation.Daily.v1", "") != SessionState.GetString("Shikaku.DailySaveBefore", ""))
                {
                    throw new Exception("自动检查写入了玩家正式存档。");
                }

                Next();
                return false;
            }
            if (phase == 10)
            {
                if (Wait(.4f)) { return false; }
                Click("侧栏礼");
                Next();
                return false;
            }
            if (phase == 11)
            {
                if (Wait(.7f)) { return false; }
                var popup = Core.UI.UIManager.Instance.GetComponentsInChildren<RectTransform>()
                    .FirstOrDefault(x => x.name == "UISideBar");
                if (!popup) { throw new Exception("侧边栏礼包未打开。"); }
                var guide = popup.GetComponentInChildren<GuideImagePlay>();
                if (!guide) { throw new Exception("侧边栏缺少轮播引导。"); }
                var pages = new SerializedObject(guide).FindProperty("m_pages");
                if (pages.arraySize != 4) { throw new Exception("侧边栏轮播步骤不完整。"); }
                SessionState.SetString("Shikaku.SidebarCaption", guide.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text);
                var reward = popup.Find("Parchment/Viewport/Content/Reward").GetComponent<Button>();
                var caption = reward.GetComponentInChildren<TextMeshProUGUI>();
                var game = MainGameInstance.Instance;
                var oldStamp = game.LocalUserData.lastGetSideBarGiftTime;
                var onShow = typeof(MainGameInstance).GetMethod("OnSidebarShow",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                void Simulate(params string[] fields)
                {
                    var options = new Dictionary<string, object>();
                    for (int i = 0; i < fields.Length; i += 2) { options[fields[i]] = fields[i + 1]; }
                    onShow.Invoke(game, new object[] { options });
                }
                try
                {
                    game.LocalUserData.lastGetSideBarGiftTime = "";
                    Simulate();
                    if (caption.text != "去到侧边栏") { throw new Exception("侧边栏跳转状态不正确。"); }
                    Simulate("scene", "021036", "launch_from", "homepage", "location", "sidebar_card");
                    if (caption.text != "领取奖励" || !reward.interactable) { throw new Exception("侧边栏返回状态不正确。"); }
                    game.LocalUserData.lastGetSideBarGiftTime = DateTime.Today.ToString("yyyy.MM.dd", System.Globalization.CultureInfo.InvariantCulture);
                    Simulate();
                    if (caption.text != "今日已领取" || reward.interactable) { throw new Exception("侧边栏重复领取保护未生效。"); }
                }
                finally
                {
                    game.LocalUserData.lastGetSideBarGiftTime = oldStamp;
                    Simulate();
                }
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Sidebar.png");
                Next();
                return false;
            }
            if (phase == 12)
            {
                if (Wait(3.2f)) { return false; }
                var guide = Core.UI.UIManager.Instance.GetComponentInChildren<GuideImagePlay>();
                if (!guide || guide.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text == SessionState.GetString("Shikaku.SidebarCaption", ""))
                {
                    throw new Exception("侧边栏图片没有自动轮播。");
                }
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Sidebar-Next.png");
                var close = Core.UI.UIManager.Instance.GetComponentsInChildren<Button>()
                    .FirstOrDefault(x => x.name == "Back" && x.GetComponentInChildren<TextMeshProUGUI>()?.text == "关闭");
                if (!close) { throw new Exception("侧边栏缺少关闭按钮。"); }
                close.onClick.Invoke();
                Next();
                return false;
            }
            if (phase == 13)
            {
                if (Wait(.35f)) { return false; }
                if (UISideBar.ID.IsOpen()) { throw new Exception("侧边栏未关闭。"); }
                Next();
            }
            return phase >= 13;
        }
    }
}
