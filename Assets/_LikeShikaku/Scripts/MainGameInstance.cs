using System;
using System.Collections.Generic;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
using TTSDK.UNBridgeLib.LitJson;
#endif
using Core;
using Cysharp.Threading.Tasks;
using UnityEngine;
using MainScene.BattlePart.UI;

public class MainGameInstance : GameInstance<MainGameInstance>
{
    private const string UserDataKey = "Shikaku.UserData.v1";
    private const string SdkSavingKey = "LikeShikaku";
#if UNITY_WEBGL && !UNITY_EDITOR
    private bool m_sdkReady;
    private bool m_sdkSaveReadable;
#endif
    private UserData m_localUserData;
    public UserData LocalUserData => m_localUserData;

    public bool IsSideBarEnter { get; private set; }
    public event Action SidebarChanged;
#if UNITY_WEBGL && !UNITY_EDITOR
    private bool m_sidebarListening;
#endif

    private void InitSidebar()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            TT.InitSDK();
            m_sdkReady = TT.s_ContainerEnv != null;
            if (TT.s_ContainerEnv == null)
            {
                return;
            }
            TT.GetAppLifeCycle().OnShow += OnSidebarShow;
            m_sidebarListening = true;
            var launch = TT.GetLaunchOptionsSync();
            UpdateSidebarEntry(launch?.Scene, TT.s_ContainerEnv.GetLaunchFrom(), TT.s_ContainerEnv.GetLocation());
        }
        catch (Exception exception)
        {
            Debug.LogWarning("侧边栏初始化失败：" + exception.Message);
        }
#endif
    }

    private void OnSidebarShow(Dictionary<string, object> options)
    {
        string Read(string key) => options != null && options.TryGetValue(key, out var value) ? value?.ToString() : null;
        UpdateSidebarEntry(Read("scene"), Read("launchFrom") ?? Read("launch_from"), Read("location"));
    }

    private void UpdateSidebarEntry(string scene, string launchFrom, string location)
    {
        IsSideBarEnter = scene == "021036" && launchFrom == "homepage" && location == "sidebar_card";
        SidebarChanged?.Invoke();
    }

    public void NavigateToSideBar(Action<bool> completed)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (m_sidebarListening)
        {
            try
            {
                TT.CheckScene(TTSideBar.SceneEnum.SideBar, supported =>
                {
                    if (!supported)
                    {
                        completed(false);
                        return;
                    }
                    var data = new JsonData { ["scene"] = "sidebar" };
                    TT.NavigateToScene(data, () => completed(true), () => { }, (code, message) => completed(false));
                }, () => { }, (code, message) => completed(false));
                return;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("侧边栏跳转失败：" + exception.Message);
            }
        }
#endif
        completed(false);
    }

    protected override async UniTask StartAsync()
    {
        var debugConsole = FindAnyObjectByType<IngameDebugConsole.DebugLogManager>(FindObjectsInactive.Include);
        if (debugConsole != null)
        {
            debugConsole.gameObject.SetActive(Debug.isDebugBuild && !Application.isEditor);
        }

        await base.StartAsync();
        if (Instance != this)
        {
            return;
        }

        QualitySettings.vSyncCount = 0;
        Application.runInBackground = Application.isEditor;

        InitSidebar();
        LoadUserData();

#if UNITY_EDITOR
        Application.targetFrameRate = -1;
#else
        TT.SetPreferredFramesPerSecond(30);
#endif

        LoadBattleScene();
    }

    public static void LoadBattleScene()
    {
        Instance.LoadScene("Assets/_LikeShikaku/Content/MainScene/MainScene.unity");
    }

    protected override async UniTask OnLoadingStarted(System.Threading.CancellationToken ct)
    {
        await UILoading.ID.OpenAsync();
        UILoading.Report(.1f, "正在调遣军阵资源");
        await UniTask.Yield(ct);
    }

    protected override UniTask OnLoadingComplete(System.Threading.CancellationToken ct)
    {
        return UILoading.Complete(ct);
    }

    private void LoadUserData()
    {
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (m_sdkReady)
            {
                m_localUserData = TT.LoadSaving<UserData>(SdkSavingKey);
                m_sdkSaveReadable = true;
            }
#endif
            if (m_localUserData == null)
            {
                string json = PlayerPrefs.GetString(UserDataKey, "");
                m_localUserData = string.IsNullOrEmpty(json) ? new UserData() : JsonUtility.FromJson<UserData>(json);
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("玩家存档读取失败：" + exception.Message);
        }
        m_localUserData ??= new UserData();
    }

    public void AddUploadQueue(UserData userData)
    {
        if (userData == null)
        {
            return;
        }

        m_localUserData ??= new UserData();
        m_localUserData.UpdateData(userData);
        SaveUserData();
    }

    public string ReadProgressSave(bool daily)
    {
        return daily ? m_localUserData.dailySaveJson : m_localUserData.campaignSaveJson;
    }

    public void SaveProgress(bool daily, string json)
    {
        if (daily)
        {
            m_localUserData.dailySaveJson = json;
        }
        else
        {
            m_localUserData.campaignSaveJson = json;
        }
        SaveUserData();
    }

    private void SaveUserData()
    {
        var nowUserData = m_localUserData;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (m_sdkReady)
        {
            if (!m_sdkSaveReadable)
            {
                throw new InvalidOperationException("SDK 存档尚未成功读取，无法安全保存。");
            }
            TT.Save(nowUserData, SdkSavingKey);
            return;
        }
#endif
        PlayerPrefs.SetString(UserDataKey, JsonUtility.ToJson(nowUserData));
        PlayerPrefs.Save();
    }

    protected override void OnApplicationQuit()
    {
        if (m_localUserData != null)
        {
            try
            {
                SaveUserData();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("退出时保存玩家数据失败：" + exception.Message);
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        if (m_sidebarListening)
        {
            TT.GetAppLifeCycle().OnShow -= OnSidebarShow;
        }
#endif
        base.OnApplicationQuit();
    }
}
