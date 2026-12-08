using System;

[Serializable]
public class UserData
{
    public long score;                        // 用户每周分数
    public long coin;                         // 用户金币数量
    public string lastGetSideBarGiftTime;     // 用户上一次领取侧边栏奖励的时间
    public string lastGetDailyGiftTime;       // 已发放每日推演首通奖励的日期
    public string dailyAttemptsDate;
    public int dailyAttemptsRemaining;
    public int stamina;
    public long staminaRecoveryStartedUtcMs;    // 当前这 1 点体力的计时起点，满体力时为 0
    public bool campaignChallengeActive;
    public int economyVersion;

    public string campaignSaveJson;
    public string dailySaveJson;

    public UserData()
    {
        score = 0;
        coin = 0;
        lastGetSideBarGiftTime = "2022.12.12";
        lastGetDailyGiftTime = "2022.12.12";
    }

    public void Init()
    {
#if UNITY_EDITOR
        coin = 999999;
#else
        coin = 0;
#endif
    }

    public void UpdateData(UserData newUserData, bool isInit = false)
    {
        if (isInit == true)
        {
            DayOfWeek today = DateTime.Now.DayOfWeek;
            if (today == DayOfWeek.Monday)
            {
                score = 0;
            }
            else
            {
                score = newUserData.score;
            }
        }
        else
        {
            score = newUserData.score;
        }

        coin = newUserData.coin;
        if (newUserData.economyVersion > 0)
        {
            stamina = newUserData.stamina;
            staminaRecoveryStartedUtcMs = newUserData.staminaRecoveryStartedUtcMs;
            if (newUserData.economyVersion >= 2)
            {
                campaignChallengeActive = newUserData.campaignChallengeActive;
            }
            economyVersion = Math.Max(economyVersion, newUserData.economyVersion);
        }
        lastGetSideBarGiftTime = newUserData.lastGetSideBarGiftTime;
        lastGetDailyGiftTime = newUserData.lastGetDailyGiftTime;
        if (!string.IsNullOrEmpty(newUserData.dailyAttemptsDate))
        {
            dailyAttemptsDate = newUserData.dailyAttemptsDate;
            dailyAttemptsRemaining = newUserData.dailyAttemptsRemaining;
        }
        campaignSaveJson = newUserData.campaignSaveJson ?? campaignSaveJson;
        dailySaveJson = newUserData.dailySaveJson ?? dailySaveJson;
    }
}
