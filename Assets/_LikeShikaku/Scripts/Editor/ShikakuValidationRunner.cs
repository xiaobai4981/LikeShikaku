using System;
using System.IO;
using System.Linq;
using Common.Level;
using MainScene;
using MainScene.BattlePart.Shikaku;
using MainScene.BattlePart.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Reflection;
using MainScene.BattlePart;
using MainScene.BattlePart.Input;

namespace LikeShikaku.Editor
{
    // 编辑器内执行场景冒烟检查，不覆盖正式进度，不修改用户关卡。
    [InitializeOnLoad]
    public static partial class ShikakuValidationRunner
    {
        private const string RequestPath = "Temp/ShikakuValidation.request";
        private const string ResultPath = "Temp/ShikakuValidation.json";
        private const string ActiveKey = "Shikaku.ValidationRunning";
        private static bool m_leavingPlayMode;
        [Serializable]
        private class Result
        {
            public bool success;
            public int completedLevels;
            public string message;
            public string errors;
        }

        static ShikakuValidationRunner()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Tools/军师八阵图/运行场景冒烟检查")]
        public static void Request()
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(RequestPath, "smoke");
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false))
            {
                if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    return;
                }

                var sourceTime = Directory.GetFiles("Assets/_LikeShikaku/Scripts", "*.cs", SearchOption.AllDirectories).Max(File.GetLastWriteTimeUtc);
                var compiledTime = new[]
                {
                    "Library/ScriptAssemblies/Assembly-CSharp.dll",
                    "Library/ScriptAssemblies/Assembly-CSharp-Editor.dll"
                }.Where(File.Exists).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();
                if (sourceTime > compiledTime)
                {
                    AssetDatabase.Refresh();
                    return;
                }

                string request = File.ReadAllText(RequestPath).Trim();
                bool singleLevel = request == "playtest";
                File.Delete(RequestPath);
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                {
                    Finish(false, "请先退出运行并保存当前场景，再进行冒烟检查。");
                    return;
                }

                try
                {
                    if (request == "build")
                    {
                        ShikakuBuildTools.BuildLocalReview();
                        return;
                    }

                    ShikakuProjectSetup.EnsureAssets();
                    CheckEditorTools();
                    if (!ShikakuReleaseAudit.Validate(out string auditMessage))
                    {
                        throw new Exception(auditMessage);
                    }

                    var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(ShikakuProjectSetup.DatabasePath);
                    if (database == null || database.Levels.Count == 0)
                    {
                        throw new Exception("未生成可编辑题库。");
                    }

                    foreach (var config in database.Levels)
                    {
                        var solved = ShikakuSolver.Solve(config.ToData(), null, 1);
                        if (solved.solutions.Count == 0)
                        {
                            throw new Exception("关卡无解：" + config.name);
                        }
                    }

                    SessionState.SetString("Shikaku.ValidationOriginalScene", EditorSceneManager.GetActiveScene().path);
                    SessionState.SetBool("Shikaku.ValidationSingle", singleLevel);
                    SessionState.SetString("Shikaku.PlaytestLevel", singleLevel ? AssetDatabase.GetAssetPath(database.Levels[Math.Min(14, database.Levels.Count - 1)]) : "");
                    SessionState.SetString("Shikaku.ValidationErrors", "");
                    SessionState.SetInt("Shikaku.ValidationLevel", 0);
                    SessionState.SetInt("Shikaku.ValidationPhase", 0);
                    SessionState.SetBool("Shikaku.GameplayCaptured", false);
                    SessionState.SetBool("Shikaku.TutorialCaptured", false);
                    SessionState.SetBool("Shikaku.LoadingCaptured", false);
                    SessionState.SetBool("Shikaku.GameplaySettled", false);
                    SessionState.SetBool("Shikaku.ReleaseSettingsClosed", false);
                    SessionState.SetFloat("Shikaku.ValidationStart", (float)EditorApplication.timeSinceStartup);
                    SessionState.SetInt("Shikaku.ReleasePhase", 0);
                    SessionState.SetInt("Shikaku.ReleaseCapturedPhase", -1);
                    SessionState.SetString("Shikaku.FormalSaveBefore", PlayerPrefs.GetString("Shikaku.KingdomFormation.Save.v1", ""));
                    SessionState.SetString("Shikaku.DailySaveBefore", PlayerPrefs.GetString("Shikaku.KingdomFormation.Daily.v1", ""));
                    SessionState.SetBool(ActiveKey, true);
                    EditorSceneManager.OpenScene("Assets/BootScene.unity");
                    EditorApplication.isPlaying = true;
                }
                catch (Exception exception)
                {
                    Finish(false, exception.ToString());
                }

                return;
            }

            if (m_leavingPlayMode || !EditorApplication.isPlaying)
            {
                return;
            }

            try
            {
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.ValidationStart", 0) > 240)
                {
                    throw new Exception("场景检查超时。");
                }

                if (Core.UI.UIManager.Instance && MainScene.BattlePart.UI.UILoading.ID.IsOpen())
                {
                    if (!SessionState.GetBool("Shikaku.LoadingCaptured", false))
                    {
                        var loading = Core.UI.UIManager.Instance.GetComponentsInChildren<UnityEngine.UI.Image>()
                            .FirstOrDefault(image => image.name == "Fill" && image.transform.parent?.parent?.name == "UILoading");
                        if (loading && loading.fillAmount > .35f)
                        {
                            ScreenCapture.CaptureScreenshot("Temp/Shikaku-Loading.png");
                            SessionState.SetBool("Shikaku.LoadingCaptured", true);
                        }
                    }
                    return;
                }

                var mode = UnityEngine.Object.FindAnyObjectByType<MainSceneGameMode>();
                if (mode == null || mode.BattleManager == null || mode.BattleManager.ShikakuModel == null)
                {
                    return;
                }

                if (SessionState.GetBool("Shikaku.ValidationSingle", false) && (!mode.IsPlaytesting || mode.Campaign.Count != 1))
                {
                    throw new Exception("编辑器试玩未隔离为单关。");
                }

                if (SessionState.GetInt("Shikaku.ValidationPhase", 0) == 0)
                {
                    if (!SessionState.GetBool("Shikaku.LoadingCaptured", false))
                    {
                        throw new Exception("启动时没有显示加载界面。");
                    }
                    if (!SessionState.GetBool("Shikaku.ValidationSingle", false))
                    {
                        ScreenCapture.CaptureScreenshot("Temp/Shikaku-Home.png");
                    }

                    SessionState.SetFloat("Shikaku.CaptureTime", (float)EditorApplication.timeSinceStartup);
                    SessionState.SetInt("Shikaku.ValidationPhase", 5);
                    return;
                }

                if (SessionState.GetInt("Shikaku.ValidationPhase", 0) == 5)
                {
                    if (EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.CaptureTime", 0) < 1)
                    {
                        return;
                    }

                    var hud = mode.HUD;
                    if (hud == null)
                    {
                        throw new Exception("未创建操作界面。");
                    }

                    hud.StartPlaying();
                    if (mode.BattleManager.ShikakuModel.Status != E_ShikakuPlayStatus.Playing)
                    {
                        return;
                    }
                    var wallet = MainGameInstance.Instance.Economy;
                    if (!mode.IsPlaytesting && (!wallet.CampaignChallengeActive || wallet.Stamina != wallet.StaminaCapacity))
                    {
                        throw new Exception("开始闯关时应记录本次挑战，体力应保持原值。");
                    }

                    SessionState.SetInt("Shikaku.ValidationPhase", 1);
                    SessionState.SetFloat("Shikaku.CaptureTime", (float)EditorApplication.timeSinceStartup);
                }

                int index = SessionState.GetInt("Shikaku.ValidationLevel", 0);
                if (index >= mode.Campaign.Count)
                {
                    if (!SessionState.GetBool("Shikaku.ValidationSingle", false) && !CheckReleaseFlows(mode))
                    {
                        return;
                    }

                    string errors = SessionState.GetString("Shikaku.ValidationErrors", "");
                    if (!SessionState.GetBool("Shikaku.ValidationSingle", false))
                    {
                        ScreenCapture.CaptureScreenshot("Temp/Shikaku-Smoke.png");
                    }

                    Finish(string.IsNullOrEmpty(errors), "已从 BootScene 启动并完成 " + index + " 关，检查撤销、暂停、界面和结算。");
                    return;
                }

                if (index == 60 && mode.CurrentLevelIndex == 59)
                {
                    if (EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.CaptureTime", 0) < 1.25f)
                    {
                        return;
                    }
                    var next = mode.HUD.transform.Find("Result").GetComponentsInChildren<UnityEngine.UI.Button>()
                        .FirstOrDefault(button => button.name == "Next" && button.IsInteractable());
                    if (!next)
                    {
                        throw new Exception("第 60 关结算缺少下一关按钮。");
                    }
                    next.onClick.Invoke();
                    if (mode.BattleManager.ShikakuModel.Level.id != "campaign-61")
                    {
                        throw new Exception("第 60 关结算未进入第 61 关。");
                    }
                    return;
                }

                if (mode.CurrentLevelIndex != index)
                {
                    mode.StartLevel(index);
                    return;
                }

                var model = mode.BattleManager.ShikakuModel;
                if (model.Level.id != mode.Campaign[index].id)
                {
                    return;
                }

                var solution = ShikakuSolver.Solve(model.Level, null, 1).solutions[0];
                var first = solution[0];
                if (!mode.IsPlaytesting && (index < 4 || index == 6))
                {
                    if (index == 0 && !SessionState.GetBool("Shikaku.TutorialCaptured", false))
                    {
                        if (EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.CaptureTime", 0) < .6f)
                        {
                            return;
                        }
                        mode.ShikakuController.Sync(model);
                        ScreenCapture.CaptureScreenshot("Temp/Shikaku-Tutorial.png");
                        SessionState.SetBool("Shikaku.TutorialCaptured", true);
                        return;
                    }
                    CheckTutorialGuide(mode, model, solution, index);
                }
                if (index == 14 && !SessionState.GetBool("Shikaku.GameplayCaptured", false))
                {
                    var backdrop = mode.ShikakuController.GameCamera.transform.Find("BattleBackdrop");
                    if (!backdrop || !backdrop.GetComponent<SpriteRenderer>().sprite || backdrop.GetComponent<Collider2D>())
                    {
                        throw new Exception("战斗背景缺失或存在棋盘碰撞。");
                    }
                    model.Submit(first);
                    mode.BattleManager.Tick();
                    var sky = ReadSkyMotion(mode);
                    SessionState.SetFloat("Shikaku.SkyMotionX", sky.x);
                    SessionState.SetFloat("Shikaku.SkyMotionY", sky.y);
                    ScreenCapture.CaptureScreenshot("Temp/Shikaku-GameplaySkyStart.png");
                    SessionState.SetBool("Shikaku.GameplayCaptured", true);
                    SessionState.SetFloat("Shikaku.CaptureTime", (float)EditorApplication.timeSinceStartup);
                    return;
                }

                if (index == 14)
                {
                    if (EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.CaptureTime", 0) < 1)
                    {
                        return;
                    }

                    if (!SessionState.GetBool("Shikaku.GameplaySettled", false))
                    {
                        var sky = ReadSkyMotion(mode);
                        if (GamePreferences.ReducedMotion ? sky != Vector4.zero
                            : sky.z <= 0 || (sky.x == SessionState.GetFloat("Shikaku.SkyMotionX", 0)
                                && sky.y == SessionState.GetFloat("Shikaku.SkyMotionY", 0)))
                        {
                            throw new Exception("战斗云雾未按减少动画设置更新。");
                        }
                        var card = mode.ShikakuController.MapRoot.Find("FormationCards/FormationCard");
                        float spacing = mode.BattleSettings.BlockSpacing;
                        var center = new Vector3((first.left + first.right - model.ColCount + 1) * .5f * spacing,
                            (model.RowCount - 1 - first.top - first.bottom) * .5f * spacing, 0);
                        if (!card || (card.localPosition - center).sqrMagnitude > .000001f
                            || card.localScale.x < .93f || card.localScale.y < .93f
                            || card.localScale.x > 1 || card.localScale.y > 1)
                        {
                            throw new Exception("落位后军阵的轻动效超出格线范围。");
                        }
                        if (GamePreferences.ReducedMotion)
                        {
                            if (card.localScale != Vector3.one)
                            {
                                throw new Exception("开启减少动画时军阵不应播放呼吸动效。");
                            }
                        }
                        else
                        {
                            if (card.localScale == Vector3.one)
                            {
                                if (EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.CaptureTime", 0) < 5.5)
                                {
                                    return;
                                }
                                throw new Exception("军阵落位后未播放呼吸动效。");
                            }

                            model.BeginSelection(new Vector2Int(first.top, first.left));
                            mode.ShikakuController.Sync(model);
                            if (card.localScale != Vector3.one)
                            {
                                throw new Exception("拖动框选时应暂停已部署军阵的呼吸动效。");
                            }
                            model.CancelSelection();
                            mode.ShikakuController.Sync(model);
                        }
                        ScreenCapture.CaptureScreenshot("Temp/Shikaku-Gameplay.png");
                        SessionState.SetBool("Shikaku.GameplaySettled", true);
                        SessionState.SetFloat("Shikaku.CaptureTime", (float)EditorApplication.timeSinceStartup);
                        return;
                    }

                    if (model.Regions.Count > 0)
                    {
                        model.Undo();
                    }
                }

                if (model.Status == E_ShikakuPlayStatus.Paused)
                {
                    mode.BattleManager.EnterGameplay();
                }

                model.Submit(first);
                if (model.Status == E_ShikakuPlayStatus.Playing)
                {
                    if (!model.Undo() || model.Regions.Count != 0)
                    {
                        throw new Exception("撤销失败。");
                    }

                    mode.TogglePause();
                    if (model.Status != E_ShikakuPlayStatus.Paused)
                    {
                        throw new Exception("暂停失败。");
                    }

                    mode.TogglePause();
                }

                foreach (var rect in solution)
                {
                    if (model.Regions.Contains(rect))
                    {
                        continue;
                    }

                    var simulation = mode.BattleManager.ShikakuSimulation;
                    var controller = mode.ShikakuController;
                    var resolver = new ShikakuInputTransform(controller.GameCamera, controller.MapRoot, controller.CellLayer);
                    Vector3 CellWorld(int row, int col) => controller.MapRoot.TransformPoint(new Vector3((col - (model.ColCount - 1) * .5f) * mode.BattleSettings.BlockSpacing, ((model.RowCount - 1) * .5f - row) * mode.BattleSettings.BlockSpacing, 0));
                    var down = resolver.Resolve(new BattleInputFrame { PressDown = true, ScreenPosition = controller.GameCamera.WorldToScreenPoint(CellWorld(rect.top, rect.left)) });
                    var up = resolver.Resolve(new BattleInputFrame { PressUp = true, ScreenPosition = controller.GameCamera.WorldToScreenPoint(CellWorld(rect.bottom, rect.right)) });
                    if (!down.HasCell || !up.HasCell)
                    {
                        throw new Exception("相机射线未命中棋盘格。");
                    }

                    simulation.Tick(down, .016f);
                    simulation.Tick(up, .016f);
                }

                mode.BattleManager.Tick();
                if (model.Status != E_ShikakuPlayStatus.Won)
                {
                    throw new Exception("无法完成关卡 " + model.Level.id);
                }
                var campaignWallet = MainGameInstance.Instance.Economy;
                if (!mode.IsPlaytesting && (!campaignWallet.CampaignChallengeActive || campaignWallet.Stamina != campaignWallet.StaminaCapacity))
                {
                    throw new Exception("通关与进入下一关不应消耗体力。");
                }

                var restored = new ShikakuModel(model.Level);
                var resume = JsonUtility.FromJson<ShikakuResume>(JsonUtility.ToJson(model.Capture()));
                if (!restored.Restore(resume) || restored.Status != E_ShikakuPlayStatus.Won)
                {
                    throw new Exception("局面序列化失败。");
                }

                SessionState.SetInt("Shikaku.ValidationLevel", index + 1);
                if (index == 59)
                {
                    SessionState.SetFloat("Shikaku.CaptureTime", (float)EditorApplication.timeSinceStartup);
                }
                else if (index + 1 < mode.Campaign.Count)
                {
                    mode.NextLevel();
                }
            }
            catch (Exception exception)
            {
                Finish(false, exception.ToString());
            }
        }

        private static void CheckTutorialGuide(MainSceneGameMode mode, ShikakuModel model,
            System.Collections.Generic.List<ShikakuRect> solution, int index)
        {
            var controller = mode.ShikakuController;
            var simulation = mode.BattleManager.ShikakuSimulation;
            var original = model.Capture();
            var step = model.CurrentLesson;
            controller.Sync(model);
            var guide = controller.MapRoot.Find("TutorialGuide");
            if (!guide || !guide.gameObject.activeSelf || guide.GetComponentsInChildren<Collider2D>().Length != 0)
            {
                throw new Exception("教学步骤缺少棋盘引导，或引导遮挡棋盘输入。");
            }

            var arrow = guide.Find("Direction").GetComponent<LineRenderer>();
            var touch = guide.Find("Touch").GetComponent<LineRenderer>();
            void Press(GridCell cell, bool down)
            {
                simulation.Tick(new ShikakuInputFrame
                {
                    HasCell = true, CellPosition = new Vector2Int(cell.row, cell.col), PressDown = down, PressUp = !down
                }, .016f);
                controller.Sync(model);
            }

            if (!arrow.enabled || touch.enabled == GamePreferences.ReducedMotion)
            {
                throw new Exception("拖拽教学应显示方向，并尊重减少动画设置。");
            }
            if (index == 2)
            {
                Press(model.Level.clues[0].cell, true);
                Press(model.Level.clues[1].cell, false);
                if (model.Errors != original.errors || model.LessonIndex != 1 || guide.gameObject.activeSelf)
                {
                    throw new Exception("错误示范应先显示反馈，进入下一教学步骤且不扣容错。");
                }
                model.AdvanceTime(model.ErrorDuration);
                controller.Sync(model);
                step = model.CurrentLesson;
            }
            if (index == 6 && (!guide.Find("Guard").GetComponent<LineRenderer>().enabled
                || !guide.Find("SharedEdge").GetComponent<LineRenderer>().enabled))
            {
                throw new Exception("弓阵教学缺少护卫区域或共边标记。");
            }

            var target = solution.Find(rect => rect.Contains(step.target));
            Press(new GridCell(target.top, target.left), true);
            if (arrow.enabled || touch.enabled || !guide.gameObject.activeSelf)
            {
                throw new Exception("操作时应收起演示手势并保留目标框。");
            }
            Press(new GridCell(target.bottom, target.right), false);
            if (index == 3)
            {
                if (model.CurrentLesson?.action != E_TutorialAction.Remove || !touch.enabled || arrow.enabled)
                {
                    throw new Exception("布阵后应切到点按撤回的教学。");
                }
                Press(step.target, true);
                Press(step.target, false);
                if (model.CurrentLesson?.action != E_TutorialAction.Deploy || !arrow.enabled || model.Regions.Count != 0)
                {
                    throw new Exception("点按撤回应切回拖拽教学。");
                }
                model.SkipLesson();
                controller.Sync(model);
            }
            if (model.InLesson || guide.gameObject.activeSelf || model.HintsUsed != original.hintsUsed)
            {
                throw new Exception("完成或跳过教学后应关闭引导，且不消耗提示。");
            }
            if (!model.Restore(original))
            {
                throw new Exception("教学验证后无法恢复关卡初始状态。");
            }
            controller.Sync(model);
        }

        private static Vector4 ReadSkyMotion(MainSceneGameMode mode)
        {
            var renderer = mode.ShikakuController.GameCamera.transform.Find("BattleBackdrop").GetComponent<SpriteRenderer>();
            if (!renderer.sharedMaterial.HasProperty("_SkyMotion"))
            {
                throw new Exception("战斗背景动效材质未加载。");
            }
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            if (properties.GetTexture("_MainTex") != renderer.sprite.texture)
            {
                throw new Exception("战斗动效材质没有绑定背景贴图。");
            }
            return properties.GetVector("_SkyMotion");
        }

        private static void CheckEditorTools()
        {
            var config = ScriptableObject.CreateInstance<LevelConfig>();
            var defaults = ShikakuCampaign.CreateDefault();
            config.SetData(defaults[4]);
            var window = ScriptableObject.CreateInstance<ShikakuLevelEditor>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            string path = "Assets/__ShikakuEditorRoundTrip.asset";
            try
            {
                window.SetLevel(config);
                typeof(ShikakuLevelEditor).GetField("m_number", flags).SetValue(window, 6);
                typeof(ShikakuLevelEditor).GetField("m_hideArea", flags).SetValue(window, true);
                var brushType = typeof(ShikakuLevelEditor).GetNestedType("Brush", BindingFlags.NonPublic);
                var paint = typeof(ShikakuLevelEditor).GetMethod("Paint", flags);
                void Paint(string brush) => paint.Invoke(window, new object[] { new GridCell(0, 0), Enum.Parse(brushType, brush) });
                Paint("将令");
                if (!Array.Exists(config.cellDatas, x => x.position == Vector2Int.zero && x.number == 6 && x.hideArea))
                {
                    throw new Exception("关卡画板将令写入失败。");
                }

                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                if (!Array.Exists(config.cellDatas, x => x.position == Vector2Int.zero && x.number == 4 && !x.hideArea))
                {
                    throw new Exception("关卡画板撤销失败。");
                }

                Paint("擦除");
                if (Array.Exists(config.cellDatas, x => x.position == Vector2Int.zero))
                {
                    throw new Exception("将令擦除失败。");
                }

                config.SetData(defaults[6]);
                config.levelId = "editor-round-trip";
                AssetDatabase.CreateAsset(config, path);
                AssetDatabase.SaveAssets();
                var restored = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
                if (restored == null || restored.ToData().id != "editor-round-trip" || !restored.requireArcherSupport || restored.formation != E_FormationTheme.中军 || ShikakuSolver.Solve(restored.ToData(), null, 1).solutions.Count == 0)
                {
                    throw new Exception("关卡保存读取失败。");
                }
            }
            finally
            {
                window.SetLevel(null);
                UnityEngine.Object.DestroyImmediate(window);
                Undo.ClearUndo(config);
                if (File.Exists(path))
                {
                    AssetDatabase.DeleteAsset(path);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(config);
                }
            }
        }

        private static void Finish(bool success, string message)
        {
            Directory.CreateDirectory("Temp");
            string path = SessionState.GetBool("Shikaku.ValidationSingle", false) ? "Temp/ShikakuPlaytestValidation.json" : ResultPath;
            File.WriteAllText(path, JsonUtility.ToJson(new Result { success = success, completedLevels = SessionState.GetInt("Shikaku.ValidationLevel", 0), message = message, errors = SessionState.GetString("Shikaku.ValidationErrors", "") }, true));
            if (EditorApplication.isPlaying)
            {
                m_leavingPlayMode = true;
                EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
            }
            else
            {
                SessionState.SetBool(ActiveKey, false);
            }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (SessionState.GetBool(ActiveKey, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            {
                SessionState.SetString("Shikaku.ValidationErrors", SessionState.GetString("Shikaku.ValidationErrors", "") + message + "\n" + stack + "\n");
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            bool wasValidation = SessionState.GetBool(ActiveKey, false);
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetString("Shikaku.PlaytestLevel", "");
            m_leavingPlayMode = false;
            if (!wasValidation)
            {
                return;
            }

            string scene = SessionState.GetString("Shikaku.ValidationOriginalScene", "");
            if (!string.IsNullOrEmpty(scene) && File.Exists(scene))
            {
                EditorApplication.delayCall += () => EditorSceneManager.OpenScene(scene);
            }
        }
    }
}
