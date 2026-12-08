using System;
using System.Globalization;

public sealed class GameEconomy
{
    public const int AdCoins = 100;
    public const int SidebarCoins = 500;
    public const int ClearCoins = 30;
    public const int HintPrice = 30;
    public const int FreeDailyAttempts = 3;
    public const int DailyAttemptPrice = 30;
    public const int DefaultStaminaRecoveryMinutes = 30;

    private readonly UserData m_data;
    private readonly Action m_save;
    private readonly Func<DateTimeOffset> m_utcNow;
    private readonly long m_recoveryIntervalMs;
    public int StaminaCapacity { get; }
    public int Stamina => m_data.stamina;
    public bool CampaignChallengeActive => m_data.campaignChallengeActive;
    public long Coins => m_data.coin;
    public event Action Changed;

    public GameEconomy(UserData data, int staminaCapacity, Action save,
        int staminaRecoveryMinutes = DefaultStaminaRecoveryMinutes, Func<DateTimeOffset> utcNow = null)
    {
        m_data = data;
        m_save = save;
        m_utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        m_recoveryIntervalMs = Math.Max(1, staminaRecoveryMinutes) * 60000L;
        StaminaCapacity = Math.Max(1, staminaCapacity);
        m_data.coin = Math.Max(0, m_data.coin);
        m_data.stamina = m_data.economyVersion == 0 ? StaminaCapacity : Math.Max(0, Math.Min(StaminaCapacity, m_data.stamina));
        m_data.economyVersion = Math.Max(2, m_data.economyVersion);
        RefreshStamina();
    }

    public long? SecondsUntilNextStamina
    {
        get
        {
            if (Stamina >= StaminaCapacity || m_data.staminaRecoveryStartedUtcMs <= 0)
            {
                return null;
            }

            long elapsed = Math.Max(0, m_utcNow().ToUnixTimeMilliseconds() - m_data.staminaRecoveryStartedUtcMs);
            long remaining = Math.Max(0, m_recoveryIntervalMs - elapsed);
            return (remaining + 999) / 1000;
        }
    }

    public void RefreshStamina()
    {
        if (ApplyStaminaRecovery(m_utcNow().ToUnixTimeMilliseconds()))
        {
            Notify(true);
        }
    }

    public void CreditCoins(int amount, bool save = true)
    {
        if (amount <= 0)
        {
            return;
        }
        m_data.coin = Math.Min(long.MaxValue - amount, m_data.coin) + amount;
        Notify(save);
    }

    // 购买机会、开始关卡与对应对局由调用方一起保存。
    public bool TrySpendHintCoins()
    {
        if (Coins < HintPrice)
        {
            return false;
        }
        m_data.coin -= HintPrice;
        Notify(false);
        return true;
    }

    public int DailyAttempts(DateTime date)
    {
        return ClaimedOnOrAfter(m_data.dailyAttemptsDate, date)
            ? Math.Max(0, m_data.dailyAttemptsRemaining)
            : FreeDailyAttempts;
    }

    public bool TrySpendDailyAttempt(DateTime date)
    {
        int remaining = DailyAttempts(date);
        if (remaining == 0)
        {
            return false;
        }
        SetDailyAttempts(date, remaining - 1, save: false);
        return true;
    }

    public bool TryBuyDailyAttempt(DateTime date)
    {
        if (DailyAttempts(date) != 0 || Coins < DailyAttemptPrice)
        {
            return false;
        }
        m_data.coin -= DailyAttemptPrice;
        SetDailyAttempts(date, 1, save: true);
        return true;
    }

    public void CreditDailyAdAttempt(DateTime date)
    {
        // 跨零点播放完毕的奖励也发到当前日。
        int remaining = DailyAttempts(date);
        if (remaining < int.MaxValue)
        {
            SetDailyAttempts(date, remaining + 1, save: true);
        }
    }

    private void SetDailyAttempts(DateTime date, int remaining, bool save)
    {
        if (!ClaimedOnOrAfter(m_data.dailyAttemptsDate, date))
        {
            m_data.dailyAttemptsDate = date.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
        }
        m_data.dailyAttemptsRemaining = remaining;
        Notify(save);
    }

    public bool TrySpendStamina()
    {
        long now = m_utcNow().ToUnixTimeMilliseconds();
        bool recovered = ApplyStaminaRecovery(now);
        if (Stamina == 0)
        {
            if (recovered)
            {
                Notify(true);
            }
            return false;
        }
        if (Stamina == StaminaCapacity)
        {
            m_data.staminaRecoveryStartedUtcMs = now;
        }
        m_data.stamina--;
        Notify(false);
        return true;
    }

    // 闯关跨关卡持续，结束记录、体力和当前进度一起保存。
    public bool TryBeginCampaignChallenge()
    {
        if (CampaignChallengeActive)
        {
            return true;
        }
        RefreshStamina();
        if (Stamina == 0)
        {
            return false;
        }
        m_data.campaignChallengeActive = true;
        return true;
    }

    public bool EndCampaignChallenge()
    {
        if (!CampaignChallengeActive)
        {
            return false;
        }
        m_data.campaignChallengeActive = false;
        TrySpendStamina();
        return true;
    }

    public bool RestoreOneStamina()
    {
        bool recovered = ApplyStaminaRecovery(m_utcNow().ToUnixTimeMilliseconds());
        if (Stamina >= StaminaCapacity)
        {
            if (recovered)
            {
                Notify(true);
            }
            return false;
        }
        m_data.stamina++;
        if (Stamina == StaminaCapacity)
        {
            m_data.staminaRecoveryStartedUtcMs = 0;
        }
        Notify(true);
        return true;
    }

    private bool ApplyStaminaRecovery(long now)
    {
        long start = m_data.staminaRecoveryStartedUtcMs;
        if (Stamina == StaminaCapacity)
        {
            m_data.staminaRecoveryStartedUtcMs = 0;
            return start != 0;
        }
        if (start <= 0 || start > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
        {
            m_data.staminaRecoveryStartedUtcMs = now;
            return true;
        }

        long recovered = Math.Min(StaminaCapacity - Stamina, Math.Max(0, now - start) / m_recoveryIntervalMs);
        if (recovered == 0)
        {
            return false;
        }

        m_data.stamina += (int)recovered;
        m_data.staminaRecoveryStartedUtcMs = Stamina == StaminaCapacity ? 0 : start + recovered * m_recoveryIntervalMs;
        return true;
    }

    public bool SidebarClaimed(DateTime date) => ClaimedOnOrAfter(m_data.lastGetSideBarGiftTime, date);

    public bool ClaimSidebar(DateTime date)
    {
        if (SidebarClaimed(date))
        {
            return false;
        }
        m_data.lastGetSideBarGiftTime = date.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
        CreditCoins(SidebarCoins);
        return true;
    }

    public bool CreditFirstClear(string levelId, bool daily)
    {
        if (daily)
        {
            if (!levelId.StartsWith("daily-", StringComparison.Ordinal)
                || !DateTime.TryParseExact(levelId.Substring(6), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || ClaimedOnOrAfter(m_data.lastGetDailyGiftTime, date))
            {
                return false;
            }
            m_data.lastGetDailyGiftTime = date.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
        }
        CreditCoins(ClearCoins, false);
        return true;
    }

    private static bool ClaimedOnOrAfter(string stamp, DateTime date)
    {
        return DateTime.TryParseExact(stamp, "yyyy.MM.dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var previous) && previous.Date >= date.Date;
    }

    private void Notify(bool save)
    {
        if (save)
        {
            m_save();
        }
        Changed?.Invoke();
    }
}
