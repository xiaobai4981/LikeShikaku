using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Common.Level;
using MainScene.BattlePart.Configs;
using MainScene.BattlePart.Shikaku;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LikeShikaku.Editor
{
    // 构建只验证本体，不引入平台 SDK，也不自动修改平台账号或上传。
    public sealed class ShikakuReleaseAudit : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        [Serializable]
        private sealed class Audit
        {
            public string date;
            public string unity;
            public int levels;
            public int unique;
            public int multiple;
            public List<string> errors = new List<string>();
            public List<string> notes = new List<string>();
        }

        [MenuItem("Tools/军师八阵图/发布前检查（不含平台SDK）")]
        public static void Run()
        {
            bool passed = Validate(out var message);
            if (passed)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
        }

        public static bool Validate(out string message)
        {
            var audit = new Audit
            {
                date = DateTime.Now.ToString("s"),
                unity = Application.unityVersion
            };
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(ShikakuProjectSetup.DatabasePath);
            var ids = new HashSet<string>();
            if (!database || database.Levels.Count == 0)
            {
                audit.errors.Add("正式关卡列表为空。");
            }
            else
            {
                foreach (var config in database.Levels)
                {
                    try
                    {
                        if (!config)
                        {
                            throw new Exception("列表包含空引用。");
                        }

                        var data = config.ToData();
                        if (!ids.Add(data.id))
                        {
                            throw new Exception("关卡 ID 重复：" + data.id);
                        }

                        var solved = ShikakuSolver.Solve(data, null, 2, 200000);
                        if (solved.budgetExceeded)
                        {
                            throw new Exception("搜索达到预算，请在编辑器检查：" + data.id);
                        }

                        if (solved.solutions.Count == 0)
                        {
                            throw new Exception("关卡无解：" + data.id);
                        }

                        if (solved.solutions.Count == 1)
                        {
                            audit.unique++;
                        }
                        else
                        {
                            audit.multiple++;
                        }

                        var model = new ShikakuModel(data);
                        foreach (var rect in solved.solutions[0])
                        {
                            if (!model.Submit(rect).IsValid)
                            {
                                throw new Exception("参考解无法提交：" + data.id);
                            }
                        }

                        if (model.Status != E_ShikakuPlayStatus.Won)
                        {
                            throw new Exception("参考解无法通关：" + data.id);
                        }

                        audit.levels++;
                    }
                    catch (Exception exception)
                    {
                        audit.errors.Add((config ? config.name : "空关卡") + "：" + exception.Message);
                    }
                }
            }

            var settings = AssetDatabase.LoadAssetAtPath<BattleSettings>("Assets/_LikeShikaku/Content/MainScene/BattlePart/Config/BattleSettings.asset");
            if (!settings || !settings.boardFont || !settings.groundSprite)
            {
                audit.errors.Add("美术或中文字体配置不完整。");
            }
            else
            {
                for (int i = 1; i <= 4; i++)
                {
                    if (!settings.Unit((E_ArmyType)i) || !settings.Flag((E_ArmyType)i))
                    {
                        audit.errors.Add("兵种图片缺失：" + i);
                    }
                }
            }

            if (settings && settings.boardFont && settings.boardFont.atlasPopulationMode != TMPro.AtlasPopulationMode.Static)
            {
                audit.errors.Add("棋盘字体必须使用静态 TMP 图集。");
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
                    audit.errors.Add("声音资源缺失：" + cue);
                }
            }

            var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).ToArray();
            if (scenes.Length < 2 || scenes[0].path != "Assets/BootScene.unity" || !scenes.Any(x => x.path.EndsWith("/MainScene.unity")))
            {
                audit.errors.Add("Build Settings 需要 BootScene 第一，且包含 MainScene。");
            }

            audit.notes.Add("本报告不包含抖音 SDK、平台转换、真机性能、提审和上线认证。");
            audit.notes.Add("多解按合法划分通关，不以固定答案判断。");
            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/ReleaseAudit.json", JsonUtility.ToJson(audit, true));
            message = audit.errors.Count == 0 ? $"游戏本体检查通过：{audit.levels} 关（唯一解 {audit.unique}，多解 {audit.multiple}）。报告：Docs/ReleaseAudit.json" : string.Join("\n", audit.errors);
            return audit.errors.Count == 0;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!Validate(out string message))
            {
                throw new BuildFailedException(message);
            }
        }

        [MenuItem("Tools/军师八阵图/应用竖屏游玩设置")]
        public static void ApplyPortraitSettings()
        {
            PlayerSettings.productName = "军师八阵图";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
            Debug.Log("已应用游戏本体竖屏设置；未设置平台 AppID、SDK 或平台转换参数。");
        }
    }
}
