using System;
using UnityEngine;

namespace MainScene.BattlePart.UI
{
    // 仅保存本地设置。平台层可以订阅变化，不需要进入规则层。
    public static class GamePreferences
    {
        public static event Action Changed;
        public static bool Sound => PlayerPrefs.GetInt("Shikaku.Settings.Sound", 1) == 1;
        public static bool Music => PlayerPrefs.GetInt("Shikaku.Settings.Music", 1) == 1;
        public static bool ReducedMotion => PlayerPrefs.GetInt("Shikaku.Settings.ReducedMotion", 0) == 1;

        public static void SetSound(bool enabled)
        {
            Set("Sound", enabled);
        }

        public static void SetMusic(bool enabled)
        {
            Set("Music", enabled);
        }

        public static void SetReducedMotion(bool enabled)
        {
            Set("ReducedMotion", enabled);
        }

        private static void Set(string name, bool enabled)
        {
            PlayerPrefs.SetInt("Shikaku.Settings." + name, enabled ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
