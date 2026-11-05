using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System;
using System.Collections.Generic;
using System.Threading;
using Common.Level;
using Core;
using Cysharp.Threading.Tasks;
using MainScene.BattlePart;
using MainScene.BattlePart.Configs;
using MainScene.BattlePart.Manager;
using MainScene.BattlePart.Shikaku;
using MainScene.BattlePart.UI;
using UnityEngine;

namespace MainScene
{
    public class MainSceneGameMode : GameModeBase
    {
        private BattleManager m_battleManager;
        public BattleManager BattleManager => m_battleManager;

        [SerializeField]
        private BattleSettings m_battleSettings = null;
        public BattleSettings BattleSettings => m_battleSettings;

        [SerializeField]
        private ShikakuController m_shikakuController = null;
        public ShikakuController ShikakuController => m_shikakuController;

        [SerializeField]
        private LevelConfig m_testLevelConfig = null;
        [SerializeField]
        private LevelConfig[] m_levels = null;
        [SerializeField]
        private bool m_autoResume = true;
        private List<ShikakuLevelData> m_campaign;
        private CancellationTokenSource m_lifetime;
        private BattleHUD m_hud;
        private AsyncOperationHandle<LevelDatabase> m_databaseHandle;
        public BattleHUD HUD => m_hud;

        public void AttachHUD(BattleHUD hud)
        {
            m_hud = hud;
            m_hud.Bind(this);
        }
        public GameAudio Audio { get; private set; }
        public bool IsDailyChallenge { get; private set; }

        private int m_campaignIndex;
        public IReadOnlyList<ShikakuLevelData> Campaign => m_campaign;
        public int CurrentLevelIndex { get; private set; }
        public bool IsPlaytesting { get; private set; }

        public bool IsValidationRun
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool("Shikaku.ValidationRunning", false);
#else
                return false;
#endif
            }
        }

        private bool m_isStarting;
        public override async UniTask Init()
        {
            UILoading.Report(.4f, "正在读取关卡");
            m_lifetime = CancellationTokenSource.CreateLinkedTokenSource(Application.exitCancellationToken);
            await UniTask.Yield(m_lifetime.Token);
            m_campaign = new List<ShikakuLevelData>();
            LevelConfig playtest = null;
#if UNITY_EDITOR
            string playtestPath = UnityEditor.SessionState.GetString("Shikaku.PlaytestLevel", "");
            if (!string.IsNullOrEmpty(playtestPath))
            {
                playtest = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelConfig>(playtestPath);
            }

#endif
            IsPlaytesting = playtest != null;
            if (playtest != null)
            {
                m_campaign.Add(playtest.ToData());
            }
            else if (m_levels != null && m_levels.Length > 0)
            {
                foreach (var level in m_levels)
                {
                    if (!level)
                    {
                        throw new ArgumentException("关卡列表包含空资源。");
                    }

                    m_campaign.Add(level.ToData());
                }
            }
            else if (m_testLevelConfig && m_testLevelConfig.HasOrders)
            {
                m_campaign.Add(m_testLevelConfig.ToData());
            }
            else
            {
                m_databaseHandle = Addressables.LoadAssetAsync<LevelDatabase>("Shikaku/LevelDatabase");
                var database = await m_databaseHandle;
                if (database != null && database.Levels.Count > 0)
                {
                    foreach (var level in database.Levels)
                    {
                        if (level == null)
                        {
                            throw new ArgumentException("关卡列表包含空资源。");
                        }

                        m_campaign.Add(level.ToData());
                    }
                }
                else
                {
                    m_campaign = ShikakuCampaign.CreateDefault();
                }
            }

            var ids = new HashSet<string>();
            foreach (var level in m_campaign)
            {
                if (!ids.Add(level.id))
                {
                    throw new ArgumentException("关卡 ID 重复：" + level.id);
                }
            }

            Audio = gameObject.AddComponent<GameAudio>();
            UILoading.Report(.6f, "正在准备音效");
            await Audio.Init();
            m_battleManager = new BattleManager();
            m_battleManager.Init(this);
            if (m_battleSettings && m_battleSettings.ShowFallbackHUD)
            {
                UILoading.Report(.75f, "正在展开军师营帐");
                await BattleScreenID.OpenAsync(this);
            }

            CurrentLevelIndex = 0;
            bool hasResume = false;
            if (m_autoResume && m_battleManager.Progress.Data.resume != null)
            {
                int index = m_campaign.FindIndex(x => x.id == m_battleManager.Progress.Data.resume.levelId);
                if (index >= 0 && IsUnlocked(index))
                {
                    CurrentLevelIndex = index;
                    hasResume = true;
                }
            }

            if (m_autoResume && !hasResume)
            {
                for (int i = 0; i < m_campaign.Count; i++)
                {
                    if (!IsUnlocked(i))
                    {
                        break;
                    }

                    CurrentLevelIndex = i;
                    if (m_battleManager.Progress.Stars(m_campaign[i].id) == 0)
                    {
                        break;
                    }
                }
            }

            await StartLevelAsync(CurrentLevelIndex, m_autoResume && !IsPlaytesting);
            UILoading.Report(.95f, "正在整理布阵进度");
            if (!IsPlaytesting)
            {
                m_hud?.ShowHome();
            }
        }

        public void NormalGameStart()
        {
            StartLevel(CurrentLevelIndex, false);
        }

        public void StartLevel(int index, bool resume = false)
        {
            StartLevelAsync(index, resume).Forget(exception => Debug.LogException(exception, this));
        }

        private async UniTask StartLevelAsync(int index, bool resume)
        {
            if (m_isStarting || m_battleManager == null || index < 0 || index >= m_campaign.Count || !IsUnlocked(index))
            {
                return;
            }

            m_isStarting = true;
            try
            {
                IsDailyChallenge = false;
                CurrentLevelIndex = index;
                m_campaignIndex = index;
                await m_battleManager.NormalGameStart(m_campaign[index], m_shikakuController, m_lifetime.Token, resume);
                m_hud?.Refresh();
            }
            finally
            {
                m_isStarting = false;
            }
        }

        public bool IsUnlocked(int index)
        {
            return m_campaign != null && index >= 0 && index < m_campaign.Count && m_battleManager.CampaignProgress.IsUnlocked(m_campaign, index);
        }

        public void RestartLevel()
        {
            if (IsDailyChallenge)
            {
                StartDailyChallenge(false);
            }
            else
            {
                StartLevel(CurrentLevelIndex, false);
            }
        }

        public void StartDailyChallenge(bool restore = true)
        {
            StartDailyAsync(restore).Forget(exception => Debug.LogException(exception, this));
        }

        private async UniTask StartDailyAsync(bool restore)
        {
            if (m_isStarting || IsPlaytesting)
            {
                return;
            }

            m_isStarting = true;
            try
            {
                var data = ShikakuCampaign.CreateDaily(DateTime.Now);
                IsDailyChallenge = true;
                await m_battleManager.NormalGameStart(data, m_shikakuController, m_lifetime.Token, restore, true);
                m_hud?.Refresh();
            }
            finally
            {
                m_isStarting = false;
            }
        }

        public void ReturnToCampaign()
        {
            if (IsDailyChallenge)
            {
                StartLevel(m_campaignIndex, true);
            }
        }

        public void NextLevel()
        {
            if (!IsDailyChallenge && m_battleManager.ShikakuModel?.Status == E_ShikakuPlayStatus.Won)
            {
                StartLevel(CurrentLevelIndex + 1);
            }
        }

        public void TogglePause()
        {
            if (m_battleManager.ShikakuModel?.Status == E_ShikakuPlayStatus.Paused)
            {
                m_battleManager.EnterGameplay();
            }
            else
            {
                m_battleManager.OpenMenu();
            }
        }

        public override void Tick()
        {
            m_battleManager?.Tick();
        }

        public override void Cleanup()
        {
            if (m_hud)
            {
                if (Core.UI.UIManager.Instance)
                {
                    BattleScreenID.CloseAllInstances();
                }
                m_hud = null;
            }

            m_battleManager?.Clear();
            if (m_databaseHandle.IsValid())
            {
                Addressables.Release(m_databaseHandle);
                m_databaseHandle = default;
            }
            if (Audio)
            {
                Destroy(Audio);
                Audio = null;
            }

            if (m_lifetime != null)
            {
                m_lifetime.Cancel();
                m_lifetime.Dispose();
                m_lifetime = null;
            }

            MainGameInstance.MessagingSystem?.UnsubscribeAll(this);
        }

        private void Start()
        {
            if (MainGameInstance.Instance == null)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("BootScene");
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                m_battleManager?.OpenMenu();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                m_battleManager?.OpenMenu();
            }
        }

        private void OnApplicationQuit()
        {
            m_battleManager?.Save();
        }
    }
}
