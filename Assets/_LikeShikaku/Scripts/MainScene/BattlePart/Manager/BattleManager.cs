using System;
using System.Collections.Generic;
using System.Threading;
using Common.Level;
using Cysharp.Threading.Tasks;
using MainScene.BattlePart.Input;
using MainScene.BattlePart.Shikaku;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MainScene.BattlePart.Manager
{
    /// <summary>战斗流程管理：组织数据、逻辑和输入，规则与表现各自独立。</summary>
    public class BattleManager
    {
        private MainSceneGameMode m_gameMode;
        private BattleInputManager m_battleInputManager;
        private ShikakuInputTransform m_shikakuInputTransform;
        private ShikakuModel m_shikakuModel;
        private ShikakuSimulation m_shikakuSimulation;
        private ShikakuController m_shikakuController;
        private ShikakuProgressStore m_progress;
        private ShikakuProgressStore m_campaignProgress;
        private ShikakuProgressStore m_dailyProgress;
        private int m_notifiedVersion = -1;
        private bool m_finishNotified;
        private readonly List<RaycastResult> m_uiHits = new List<RaycastResult>();
        public BattleInputManager BattleInputManager => m_battleInputManager;
        public ShikakuModel ShikakuModel => m_shikakuModel;
        public ShikakuSimulation ShikakuSimulation => m_shikakuSimulation;
        public ShikakuProgressStore Progress => m_progress;
        public ShikakuProgressStore CampaignProgress => m_campaignProgress;
        public ShikakuProgressStore DailyProgress => m_dailyProgress;

        public E_BattleStatus battleStatus = E_BattleStatus.Home;
        public event Action<BattleChangedEvent> Changed;
        public event Action<BattleFinishedEvent> Finished;
        public void Init(MainSceneGameMode gameMode)
        {
            m_gameMode = gameMode;
            m_campaignProgress = new ShikakuProgressStore(gameMode.IsPlaytesting || gameMode.IsValidationRun);
            m_dailyProgress = new ShikakuProgressStore(gameMode.IsPlaytesting || gameMode.IsValidationRun, "Shikaku.KingdomFormation.Daily.v1");
            m_progress = m_campaignProgress;
        }

        public UniTask NormalGameStart(LevelConfig config, ShikakuController controller, CancellationToken ct)
        {
            return NormalGameStart(config.ToData(), controller, ct, true);
        }

        public UniTask NormalGameStart(ShikakuLevelData data, ShikakuController controller, CancellationToken ct, bool restore = false, bool prepareOnly = false)
        {
            ct.ThrowIfCancellationRequested();
            // 先验证下一关的数据，再清理当前关卡。
            var nextModel = new ShikakuModel(data);
            var saved = restore ? m_campaignProgress.Data.resume : null;
            bool restored = saved != null && nextModel.Restore(saved);
            OpenBattle(nextModel, controller, m_campaignProgress, restored, prepareOnly);
            return UniTask.CompletedTask;
        }

        public bool TryStartDaily(ShikakuLevelData data, ShikakuController controller, CancellationToken ct, DateTime date, bool restore)
        {
            ct.ThrowIfCancellationRequested();
            var nextModel = new ShikakuModel(data);
            bool restored = restore && nextModel.Restore(m_dailyProgress.Data.resume);
            if (!restored && MainGameInstance.Instance.Economy.DailyAttempts(date) == 0)
            {
                return false;
            }
            OpenBattle(nextModel, controller, m_dailyProgress, restored, false, restored ? (DateTime?)null : date);
            return true;
        }

        private void OpenBattle(ShikakuModel nextModel, ShikakuController controller, ShikakuProgressStore nextProgress,
            bool restored, bool prepareOnly, DateTime? dailyAttemptDate = null)
        {
            var data = nextModel.Level;
            Clear();
            m_progress = nextProgress;
            battleStatus = E_BattleStatus.Loading;
            try
            {
                m_shikakuModel = nextModel;
                m_shikakuController = controller;
                if (!controller)
                {
                    throw new ArgumentException("ShikakuController 未赋值。");
                }

                m_shikakuController.Init(m_gameMode, data);
                m_shikakuInputTransform = new ShikakuInputTransform(controller.GameCamera, controller.MapRoot, controller.CellLayer);
                m_shikakuSimulation = new ShikakuSimulation(nextModel);
                m_battleInputManager = new BattleInputManager();
                m_battleInputManager.Init();
                m_battleInputManager.EnterGameplay();
                m_finishNotified = false;
                m_notifiedVersion = -1;
                string notice = restored ? "已恢复上次布阵。" : data.briefing ?? "依将令列阵。";
                string hiddenTip = ShikakuNames.HiddenAreaTip(data);
                nextModel.SetNotice(hiddenTip == null ? notice : notice + "\n" + hiddenTip);
                if (prepareOnly)
                {
                    nextModel.Pause(true);
                }
                SyncPresentation();
                if (dailyAttemptDate is DateTime attemptDate && !MainGameInstance.Instance.Economy.TrySpendDailyAttempt(attemptDate))
                {
                    throw new InvalidOperationException("每日挑战次数不足。");
                }
                if (!prepareOnly && IsCampaignBattle && !m_gameMode.IsPlaytesting
                    && (nextModel.Status == E_ShikakuPlayStatus.Playing || nextModel.Status == E_ShikakuPlayStatus.Paused)
                    && !MainGameInstance.Instance.Economy.TryBeginCampaignChallenge())
                {
                    throw new InvalidOperationException("体力不足，无法开始闯关。");
                }
                NotifyIfChanged();
            }
            catch
            {
                ClearBattleObjects();
                throw;
            }
        }

        public void EnterGameplay()
        {
            if (m_shikakuModel == null)
            {
                return;
            }

            m_shikakuModel.Pause(false);
            NotifyIfChanged();
        }

        public void OpenMenu()
        {
            if (m_shikakuModel == null)
            {
                return;
            }

            m_shikakuSimulation.CancelSelection();
            m_shikakuModel.Pause(true);
            NotifyIfChanged();
        }

        public void Undo()
        {
            if (m_shikakuModel == null)
            {
                return;
            }

            m_shikakuSimulation.CancelSelection();
            m_shikakuModel.Undo();
            NotifyIfChanged();
            SyncPresentation();
        }

        public void SkipTutorial()
        {
            if (m_shikakuModel == null || m_shikakuModel.Status != E_ShikakuPlayStatus.Playing)
            {
                return;
            }

            m_shikakuModel.SkipLesson();
            NotifyIfChanged();
            SyncPresentation();
        }

        public void Hint()
        {
            var model = m_shikakuModel;
            if (model == null || model.Status != E_ShikakuPlayStatus.Playing || model.RemainingHints == 0 || model.HintRectangle.HasValue)
            {
                return;
            }

            m_shikakuSimulation.CancelSelection();
            var solved = ShikakuSolver.Solve(model.Level, model.Regions, 1, 50000);
            if (solved.solutions.Count == 0)
            {
                model.SetNotice(solved.budgetExceeded ? "推演达到计算上限，暂时无法确认。" : model.Level.requireArcherSupport ? "当前布阵无法同时完成覆盖与护卫。请撤回或撤销阵地，为弓阵留出步阵或枪阵共边的位置。" : "当前布阵无法完成棋盘，请撤回或撤销一块阵地后再推演。");
                NotifyIfChanged();
                return;
            }

            foreach (var rect in solved.solutions[0])
            {
                // 求解时已保留玩家的军阵，只提示还未部署的矩形。
                if (model.RegionAt(new GridCell(rect.top, rect.left)) >= 0)
                {
                    continue;
                }
                if (model.UseHint())
                {
                    model.SetHint(rect, "已标出一个可行矩形，请自行拖动部署。");
                    NotifyIfChanged();
                    SyncPresentation();
                }
                return;
            }
        }

        public void Tick()
        {
            if (m_shikakuModel == null || m_shikakuSimulation == null)
            {
                return;
            }

            if (battleStatus == E_BattleStatus.InBattle)
            {
                m_battleInputManager.Tick();
                var raw = m_battleInputManager.CurrentFrame;
                if (raw.Cancelled)
                {
                    m_shikakuSimulation.CancelSelection();
                }

                var input = m_shikakuInputTransform.Resolve(raw);
                if (raw.Cancelled)
                {
                    input = default;
                }

                if (raw.PressDown && IsOverUI(raw.ScreenPosition))
                {
                    input.PressDown = false;
                }

                if (raw.PressUp && IsOverUI(raw.ScreenPosition))
                {
                    input.HasCell = false;
                }

                m_shikakuSimulation.Tick(input, Time.deltaTime);
            }
            else
            {
                m_shikakuModel.AdvanceTime(Time.deltaTime);
            }

            NotifyIfChanged();
            SyncPresentation();
        }

        private bool IsOverUI(Vector2 screenPosition)
        {
            if (!EventSystem.current)
            {
                return false;
            }

            m_uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, m_uiHits);
            foreach (var hit in m_uiHits)
            {
                if (hit.module is GraphicRaycaster)
                {
                    return true;
                }
            }

            return false;
        }

        private void NotifyIfChanged()
        {
            var model = m_shikakuModel;
            if (model == null)
            {
                return;
            }

            var next = model.Status == E_ShikakuPlayStatus.Playing ? E_BattleStatus.InBattle : model.Status == E_ShikakuPlayStatus.Paused ? E_BattleStatus.InMenu : E_BattleStatus.Over;
            if (battleStatus != next)
            {
                battleStatus = next;
                if (next == E_BattleStatus.InBattle)
                {
                    m_battleInputManager?.EnterGameplay();
                }
                else
                {
                    m_battleInputManager?.OpenMenu();
                }
            }

            if (m_notifiedVersion == model.ResultVersion)
            {
                return;
            }

            m_notifiedVersion = model.ResultVersion;
            Save();
            Changed?.Invoke(new BattleChangedEvent(model));
            if (!m_finishNotified && (model.Status == E_ShikakuPlayStatus.Won || model.Status == E_ShikakuPlayStatus.Lost))
            {
                m_finishNotified = true;
                Finished?.Invoke(new BattleFinishedEvent(model));
            }
        }

        private void SyncPresentation()
        {
            if (m_shikakuController && m_shikakuModel != null)
            {
                m_shikakuController.Sync(m_shikakuModel);
            }
        }

        private bool IsCampaignBattle => m_progress == m_campaignProgress;

        public void ExitCampaignChallenge()
        {
            if (IsCampaignBattle && !m_gameMode.IsPlaytesting && MainGameInstance.Instance.Economy.EndCampaignChallenge())
            {
                Save();
            }
        }

        public void Save()
        {
            if (m_shikakuModel != null)
            {
                if (IsCampaignBattle && !m_gameMode.IsPlaytesting && m_shikakuModel.Status == E_ShikakuPlayStatus.Lost)
                {
                    MainGameInstance.Instance.Economy.EndCampaignChallenge();
                }
                m_progress?.Save(m_shikakuModel);
            }
        }

        public void Clear()
        {
            Save();
            ClearBattleObjects();
        }

        private void ClearBattleObjects()
        {
            m_shikakuSimulation?.CancelSelection();
            m_battleInputManager?.Clear();
            m_shikakuController?.ClearMap();
            m_battleInputManager = null;
            m_shikakuInputTransform = null;
            m_shikakuModel = null;
            m_shikakuSimulation = null;
            m_shikakuController = null;
            battleStatus = E_BattleStatus.Home;
        }
    }
}
