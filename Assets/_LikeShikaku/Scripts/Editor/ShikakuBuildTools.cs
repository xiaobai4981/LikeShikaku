using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LikeShikaku.Editor
{
    public static class ShikakuBuildTools
    {
        [System.Serializable]
        private sealed class LocalBuildResult
        {
            public bool success;
            public string platform;
            public string path;
            public string message;
            public string date;
            public ulong bytes;
        }

        [MenuItem("Tools/军师八阵图/构建本地验证包（不含平台SDK）")]
        public static void BuildLocalReview()
        {
            var result = new LocalBuildResult
            {
                platform = EditorUserBuildSettings.activeBuildTarget.ToString(),
                date = System.DateTime.Now.ToString("s")
            };
            var originalCompression = PlayerSettings.WebGL.compressionFormat;
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                {
                    throw new System.InvalidOperationException("请先退出运行并等待编译完成。");
                }

                ShikakuProjectSetup.EnsureAssets();
                if (!ShikakuReleaseAudit.Validate(out string message))
                {
                    throw new System.InvalidOperationException(message);
                }

                var target = EditorUserBuildSettings.activeBuildTarget;
                if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                {
                    throw new System.InvalidOperationException("未安装目标平台构建模块。");
                }

                string folder = Path.GetFullPath("Builds/LocalReview/" + target);
                Directory.CreateDirectory(folder);
                AddressableAssetSettings.BuildPlayerContent(out var content);
                if (!string.IsNullOrEmpty(content.Error))
                {
                    throw new System.InvalidOperationException(content.Error);
                }

                result.path = target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows ? Path.Combine(folder, "KingdomFormation.exe") : target == BuildTarget.Android ? Path.Combine(folder, "KingdomFormation.apk") : target == BuildTarget.StandaloneOSX ? Path.Combine(folder, "KingdomFormation.app") : folder;
                // 本地验证使用压缩更快的 Gzip；正式构建仍沿用项目配置。
                if (target == BuildTarget.WebGL)
                {
                    PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                }

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(), locationPathName = result.path, target = target, options = BuildOptions.None });
                result.success = report.summary.result == BuildResult.Succeeded;
                result.bytes = report.summary.totalSize;
                result.message = report.summary.result + "，错误数 " + report.summary.totalErrors;
            }
            catch (System.Exception exception)
            {
                result.message = exception.ToString();
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = originalCompression;
            }

            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/LocalBuild.json", JsonUtility.ToJson(result, true));
            if (result.success)
            {
                Debug.Log("本地验证包已构建：" + result.path);
            }
            else
            {
                Debug.LogError("本地验证包构建失败：" + result.message);
            }
        }

        [MenuItem("Tools/军师八阵图/构建当前平台游玩版")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning("请先退出运行，等待编译完成。");
                return;
            }

            ShikakuProjectSetup.EnsureAssets();
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
            {
                Debug.LogError("尚未安装当前目标平台的 Unity 构建模块。");
                return;
            }

            string folder = EditorUtility.SaveFolderPanel("保存游玩版", "Builds", target.ToString());
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            Directory.CreateDirectory(folder);
            // 原框架通过 Addressables 加载界面和主场景，构建时同时生成对应内容。
            AddressableAssetSettings.BuildPlayerContent(out var content);
            if (!string.IsNullOrEmpty(content.Error))
            {
                Debug.LogError("Addressables 构建失败：" + content.Error);
                return;
            }

            string location = target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows ? Path.Combine(folder, "KingdomFormation.exe") : target == BuildTarget.Android ? Path.Combine(folder, "KingdomFormation.apk") : target == BuildTarget.StandaloneOSX ? Path.Combine(folder, "KingdomFormation.app") : folder;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(), locationPathName = location, target = target, options = BuildOptions.None });
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("游玩版构建成功：" + location);
            }
            else
            {
                Debug.LogError("构建失败，详见 Console：" + report.summary.result);
            }
        }
    }
}
