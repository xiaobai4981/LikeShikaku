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
            s_instance.m_target = Mathf.Max(s_instance.m_target, Mathf.Clamp01(progress));
            s_instance.m_stage.text = stage;
            s_instance.m_tween?.Kill();
            s_instance.m_tween = DOTween.To(() => s_instance.m_progress.fillAmount,
                s_instance.SetProgress, s_instance.m_target, .25f).SetUpdate(true);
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
            Report(1, "军阵就绪");
            await UniTask.Delay(300, ignoreTimeScale: true, cancellationToken: ct);
            ID.CloseAllInstances();
        }

        protected override void OnClose()
        {
            m_tween?.Kill();
            m_tween = null;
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
