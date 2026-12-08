using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections;
using TTSDK;
#endif

namespace Douyin
{
    public class AdManager : MonoBehaviour
    {
        public bool CanShowInterstitialAd = true;

#if UNITY_WEBGL && !UNITY_EDITOR
        private TTRewardedVideoAd m_rewardedVideo;
        private TTInterstitialAd m_interstitial;
        private Action<bool, int> m_rewardClose;
        private Action m_interstitialClose;
        private float m_previousTimeScale;
        private string m_interstitialId;
        private Coroutine m_interstitialReload;
        private bool IsShowing => m_rewardClose != null || m_interstitialClose != null;
#endif

        public void CreateRewardedVideoAd(string adUnitId, bool multition = false, List<string> multitonRewardMsg = null,
            int multitonRewardTimes = 0, bool progressTip = false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(adUnitId) || m_rewardedVideo != null)
            {
                return;
            }

            try
            {
                m_rewardedVideo = TT.CreateRewardedVideoAd(new CreateRewardedVideoAdParam
                {
                    AdUnitId = adUnitId,
                    Multiton = multition,
                    MultitonRewardMsg = multitonRewardMsg,
                    MultitonRewardTimes = multitonRewardTimes,
                    ProgressTip = progressTip
                });
                if (m_rewardedVideo != null)
                {
                    m_rewardedVideo.OnError += OnRewardError;
                    m_rewardedVideo.OnClose += CompleteReward;
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("激励广告初始化失败：" + error.Message, this);
            }
#endif
        }

        public void ShowRewardedVideoAd(Action<bool, int> onClose)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (m_rewardedVideo != null && !IsShowing && onClose != null)
            {
                m_rewardClose = onClose;
                PauseTime();
                try
                {
                    m_rewardedVideo.Show();
                }
                catch (Exception error)
                {
                    Debug.LogWarning("激励广告播放失败：" + error.Message, this);
                    CompleteReward(false, 0);
                }
                return;
            }
#endif
            onClose?.Invoke(false, 0);
        }

        public void CreateInterstitialAd(string adUnitId)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(adUnitId) || m_interstitial != null)
            {
                return;
            }

            m_interstitialId = adUnitId;
            try
            {
                m_interstitial = TT.CreateInterstitialAd(new CreateInterstitialAdParam { InterstitialAdId = adUnitId });
                if (m_interstitial == null)
                {
                    Debug.LogWarning("[插屏广告] SDK 未返回广告实例。", this);
                    return;
                }
                m_interstitial.OnLoad += OnInterstitialLoad;
                m_interstitial.OnError += OnInterstitialError;
                m_interstitial.OnClose += OnInterstitialClose;
                m_interstitial.Load();
            }
            catch (Exception error)
            {
                Debug.LogWarning("[插屏广告] 初始化或预加载失败：" + error.Message, this);
                ReleaseInterstitial();
            }
#endif
        }

        public void ShowInterstitialAd(Action onClose)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (onClose == null)
            {
                return;
            }
            if (CanShowInterstitialAd && !IsShowing && m_interstitialReload == null && m_interstitial == null)
            {
                CreateInterstitialAd(m_interstitialId);
            }
            if (m_interstitial != null && CanShowInterstitialAd && m_interstitialReload == null && !IsShowing)
            {
                m_interstitialClose = onClose;
                PauseTime();
                try
                {
                    Debug.Log($"[插屏广告] 请求在失败重试时展示，已加载：{m_interstitial.IsLoaded()}。", this);
                    m_interstitial.Show();
                }
                catch (Exception error)
                {
                    Debug.LogWarning("[插屏广告] 请求展示失败：" + error.Message, this);
                    FinishInterstitial(2);
                }
                return;
            }
            string reason = !CanShowInterstitialAd ? "当前宿主未启用插屏"
                : IsShowing ? "已有广告正在展示"
                : m_interstitialReload != null ? "正在等待重新加载"
                : "广告实例不可用";
            Debug.Log($"[插屏广告] 跳过展示：{reason}。", this);
#endif
            onClose?.Invoke();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void PauseTime()
        {
            m_previousTimeScale = Time.timeScale;
            Time.timeScale = 0;
        }

        private void OnRewardError(int code, string message)
        {
            Debug.LogWarning($"激励广告错误 {code}：{message}", this);
            CompleteReward(false, 0);
        }

        private void CompleteReward(bool ended, int count)
        {
            var callback = m_rewardClose;
            if (callback == null)
            {
                return;
            }
            m_rewardClose = null;
            Time.timeScale = m_previousTimeScale;
            callback(ended, count);
        }

        private void OnInterstitialError(int code, string message)
        {
            Debug.LogWarning($"[插屏广告] SDK 错误 {code}：{message}", this);
            FinishInterstitial(code == 2001 ? 15 : code == 2002 ? 30 : 2);
        }

        private void OnInterstitialLoad() => Debug.Log("[插屏广告] 预加载完成。", this);

        private void OnInterstitialClose() => FinishInterstitial(.5f);

        private void FinishInterstitial(float reloadDelay)
        {
            if (m_interstitialReload == null && !string.IsNullOrWhiteSpace(m_interstitialId))
            {
                m_interstitialReload = StartCoroutine(ReloadInterstitial(reloadDelay));
            }
            var callback = m_interstitialClose;
            if (callback == null)
            {
                return;
            }
            m_interstitialClose = null;
            Time.timeScale = m_previousTimeScale;
            callback();
        }

        private IEnumerator ReloadInterstitial(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            ReleaseInterstitial();
            m_interstitialReload = null;
            CreateInterstitialAd(m_interstitialId);
        }

        private void ReleaseInterstitial()
        {
            if (m_interstitial == null)
            {
                return;
            }
            var ad = m_interstitial;
            m_interstitial = null;
            ad.OnLoad -= OnInterstitialLoad;
            ad.OnError -= OnInterstitialError;
            ad.OnClose -= OnInterstitialClose;
            try
            {
                ad.Destroy();
            }
            catch (Exception error)
            {
                Debug.LogWarning("[插屏广告] 销毁广告实例失败：" + error.Message, this);
            }
        }

        private void OnDestroy()
        {
            if (IsShowing)
            {
                Time.timeScale = m_previousTimeScale;
                m_rewardClose = null;
                m_interstitialClose = null;
            }
            if (m_rewardedVideo != null)
            {
                m_rewardedVideo.OnError -= OnRewardError;
                m_rewardedVideo.OnClose -= CompleteReward;
                m_rewardedVideo.Destroy();
            }
            ReleaseInterstitial();
        }
#endif
    }
}
