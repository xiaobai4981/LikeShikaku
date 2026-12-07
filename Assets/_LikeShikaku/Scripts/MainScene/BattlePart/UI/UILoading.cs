using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed class UILoading : ScreenController
    {
        public sealed class ID : ScreenID<ID, UILoading>
        {
            public override ScreenType GetScreenType() => ScreenType.FullScreen;
            public override ScreenLayer GetScreenLayer() => ScreenLayer.Loading;
            public override bool ShouldKeepCached() => true;
            public override string GetPrefabPath() => "Assets/_LikeShikaku/Content/MainScene/BattlePart/Prefabs/UILoading.prefab";
        }

        private static UILoading s_instance;
        private Image m_progress;
        private TextMeshProUGUI m_percentage;
        private TextMeshProUGUI m_stage;
        private Tween m_tween;
        private MenuMotion m_motion;
        private UniTaskCompletionSource m_closing;
        private float m_target;

        protected override void OnSetup()
        {
            s_instance = this;
            m_progress = GetRoot().Find("Progress/Fill").GetComponent<Image>();
            m_percentage = GetRoot().Find("Percentage").GetComponent<TextMeshProUGUI>();
            m_stage = GetRoot().Find("Stage").GetComponent<TextMeshProUGUI>();
        }

        public override void OnOpen(object data)
        {
            var root = GetRoot();
            m_motion = MenuMotion.Play(root, null, 0, 1, root.Find("Title"), root.Find("Advisor"), root.Find("Progress"));
            m_target = 0;
            SetProgress(0);
            m_stage.text = "正在准备军阵";
        }

        public static void Report(float progress, string stage)
        {
            if (s_instance == null || !ID.IsOpen())
            {
                return;
            }
            var loading = s_instance;
            loading.m_target = Mathf.Max(loading.m_target, Mathf.Clamp01(progress));
            loading.m_stage.text = stage;
            loading.m_tween?.Kill();
            if (GamePreferences.ReducedMotion)
            {
                loading.SetProgress(loading.m_target);
                return;
            }
            loading.m_tween = DOTween.To(() => loading.m_progress.fillAmount,
                loading.SetProgress, loading.m_target, .22f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        private void SetProgress(float value)
        {
            m_progress.fillAmount = value;
            m_percentage.text = Mathf.FloorToInt(value * 100) + "%";
        }

        public static async UniTask Complete(CancellationToken ct)
        {
            if (s_instance == null || !ID.IsOpen())
            {
                return;
            }
            var loading = s_instance;
            Report(1, "军阵就绪");
            if (!GamePreferences.ReducedMotion)
            {
                await UniTask.Delay(230, ignoreTimeScale: true, cancellationToken: ct);
            }
            if (!ID.IsOpen())
            {
                return;
            }

            var closing = new UniTaskCompletionSource();
            loading.m_closing = closing;
            loading.m_motion.Exit(loading.Close);
            await closing.Task.AttachExternalCancellation(ct);
        }

        protected override void OnClose()
        {
            m_tween?.Kill();
            m_tween = null;
            m_closing?.TrySetResult();
            m_closing = null;
        }

        protected override void OnCleanup()
        {
            OnClose();
            if (s_instance == this)
            {
                s_instance = null;
            }
        }
    }
}
