using System;
using UnityEngine;

namespace MainScene.BattlePart.Shikaku
{
    public partial class ShikakuController
    {
        private static readonly Color s_guideGold = new Color32(155, 80, 12, 255);
        private static readonly Color s_guideWarning = new Color32(171, 54, 35, 255);
        private static readonly Color s_guideTeal = new Color32(24, 120, 110, 255);
        private Transform m_tutorialGuide;
        private LineRenderer m_guideBounds, m_guideGuard, m_guideEdge, m_guideArrow, m_guideStartRing, m_guideTouch;
        private TutorialStep m_guidedStep;
        private int m_guidedRevision;
        private bool m_guideHasGesture, m_guideHasPath;
        private float m_guideStarted;
        private Vector3 m_guideStart, m_guideEnd;

        private void SyncTutorialGuide(ShikakuModel model, bool reducedMotion)
        {
            var step = model.CurrentLesson;
            bool show = step != null && step.guide != E_TutorialGuide.None && model.Status == E_ShikakuPlayStatus.Playing
                && !model.HintRectangle.HasValue && !model.ErrorRectangle.HasValue;
            if (!show)
            {
                if (m_tutorialGuide)
                {
                    m_tutorialGuide.gameObject.SetActive(false);
                }
                m_guidedStep = null;
                return;
            }

            if (m_guidedStep != step || m_guidedRevision != model.Revision)
            {
                if (!m_tutorialGuide)
                {
                    CreateTutorialGuide();
                }
                m_guidedStep = step;
                m_guidedRevision = model.Revision;
                m_guideStarted = Time.unscaledTime;
                BuildTutorialGuide(model, step);
            }

            // 拖动时保留目的地的边框，收起手势以免和实际框选混淆。
            m_guideArrow.enabled = m_guideHasPath && !model.IsSelecting;
            m_guideStartRing.enabled = m_guideHasGesture && !model.IsSelecting;
            m_guideTouch.enabled = m_guideHasGesture && !model.IsSelecting && (!reducedMotion || !m_guideHasPath);
            if (m_guideTouch.enabled)
            {
                float phase = reducedMotion ? 0 : Mathf.Repeat(Time.unscaledTime - m_guideStarted, 2.35f);
                float travel = Mathf.SmoothStep(0, 1, Mathf.Clamp01((phase - .3f) / .95f));
                m_guideTouch.transform.localPosition = Vector3.Lerp(m_guideStart, m_guideEnd, travel);
                float pulse = reducedMotion ? 0 : Mathf.Sin(Mathf.Clamp01((phase - 1.2f) / .55f) * Mathf.PI);
                m_guideTouch.transform.localScale = Vector3.one * (1 + pulse * .45f);
            }
        }

        private void CreateTutorialGuide()
        {
            m_tutorialGuide = new GameObject("TutorialGuide").transform;
            m_tutorialGuide.SetParent(m_mapRoot, false);
            m_guideBounds = MakeGuideLine("Target", .055f, true);
            m_guideGuard = MakeGuideLine("Guard", .052f, true);
            m_guideEdge = MakeGuideLine("SharedEdge", .105f);
            m_guideArrow = MakeGuideLine("Direction", .045f);
            m_guideStartRing = MakeGuideLine("Start", .037f, true);
            m_guideTouch = MakeGuideLine("Touch", .067f, true);
            var ring = new Vector3[24];
            for (int i = 0; i < ring.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / ring.Length;
                ring[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (m_blockSpacing * .117f);
            }
            m_guideStartRing.positionCount = m_guideTouch.positionCount = ring.Length;
            m_guideStartRing.SetPositions(ring);
            m_guideTouch.SetPositions(ring);
            SetGuideColor(m_guideTouch, new Color32(255, 244, 204, 255));
            m_guideTouch.sortingOrder++;
        }

        private LineRenderer MakeGuideLine(string name, float width, bool loop = false)
        {
            var line = CreateBoardLine(m_tutorialGuide, name, 35);
            line.startWidth = line.endWidth = width * m_blockSpacing;
            line.loop = loop;
            return line;
        }

        private void BuildTutorialGuide(ShikakuModel model, TutorialStep step)
        {
            m_guideHasGesture = m_guideHasPath = false;
            m_guideGuard.enabled = m_guideEdge.enabled = false;
            ShikakuRect? target = null;
            ShikakuRect? guard = null;
            GridCell from = step.target;
            GridCell to = from;
            var color = s_guideGold;
            switch (step.action)
            {
                case E_TutorialAction.Deploy when step.hasTarget && model.RegionAt(from) < 0:
                    var solved = ShikakuSolver.Solve(m_level, model.Regions, 1, 4000);
                    if (solved.solutions.Count > 0)
                    {
                        var layout = solved.solutions[0];
                        target = layout.Find(rect => rect.Contains(step.target));
                        if (step.guide == E_TutorialGuide.SharedEdge)
                        {
                            foreach (var rect in layout)
                            {
                                if (target.Value.SharesEdge(rect) && ShikakuRules.IsGuard(m_level.clues.Find(order => rect.Contains(order.cell)).unit))
                                {
                                    guard = rect;
                                    break;
                                }
                            }
                        }
                        var area = target.Value;
                        int row = from.row == area.bottom ? area.bottom : area.top;
                        int col = from.col == area.right ? area.right : area.left;
                        from = new GridCell(row, col);
                        to = new GridCell(row == area.top ? area.bottom : area.top, col == area.left ? area.right : area.left);
                        m_guideHasGesture = true;
                    }
                    else
                    {
                        target = ShikakuRect.Between(from, from);
                    }
                    break;
                case E_TutorialAction.Remove when step.hasTarget:
                    int region = model.RegionAt(from);
                    if (region >= 0)
                    {
                        target = model.Regions[region];
                        m_guideHasGesture = true;
                    }
                    break;
                case E_TutorialAction.InvalidSubmission when step.expectedFailure == E_ShikakuRuleFailure.MultipleClues:
                    target = FindMultipleOrderExample(model, step, out from, out to);
                    m_guideHasGesture = target.HasValue;
                    color = s_guideWarning;
                    break;
            }

            m_tutorialGuide.gameObject.SetActive(target.HasValue);
            if (!target.HasValue)
            {
                return;
            }
            DrawGuideBounds(m_guideBounds, target.Value, color);
            if (guard.HasValue)
            {
                DrawGuideBounds(m_guideGuard, guard.Value, s_guideTeal);
                DrawGuideEdge(target.Value, guard.Value);
            }

            var offset = Vector3.down * (m_blockSpacing * .2f);
            m_guideStart = CellLocal(from.row, from.col) + offset;
            m_guideEnd = CellLocal(to.row, to.col) + offset;
            m_guideStartRing.transform.localPosition = m_guideStart;
            SetGuideColor(m_guideStartRing, color);
            m_guideHasPath = m_guideHasGesture && !from.Equals(to);
            if (m_guideHasPath)
            {
                var direction = (m_guideEnd - m_guideStart).normalized;
                var side = new Vector3(-direction.y, direction.x, 0) * (.10f * m_blockSpacing);
                var tip = m_guideEnd + direction * (.10f * m_blockSpacing);
                var neck = tip - direction * (.20f * m_blockSpacing);
                SetGuideLine(m_guideArrow, color, m_guideStart + direction * (.13f * m_blockSpacing), tip, neck + side, tip, neck - side);
            }
        }

        private ShikakuRect? FindMultipleOrderExample(ShikakuModel model, TutorialStep step, out GridCell from, out GridCell to)
        {
            from = to = default;
            ShikakuRect? best = null;
            for (int i = 0; i < m_level.clues.Count; i++)
            {
                var a = m_level.clues[i].cell;
                for (int j = i + 1; j < m_level.clues.Count; j++)
                {
                    var b = m_level.clues[j].cell;
                    var area = ShikakuRect.Between(a, b);
                    if ((!best.HasValue || area.Area < best.Value.Area) && (!step.hasTarget || area.Contains(step.target))
                        && ShikakuRules.Validate(m_level, area, model.Regions).failure == step.expectedFailure)
                    {
                        best = area;
                        from = a;
                        to = b;
                    }
                }
            }
            return best;
        }

        private void DrawGuideBounds(LineRenderer line, ShikakuRect rect, Color color)
        {
            var center = CardCenter(rect);
            var half = CardSize(rect) * .5f;
            SetGuideLine(line, color, center + new Vector3(-half.x, -half.y),
                center + new Vector3(-half.x, half.y), center + new Vector3(half.x, half.y), center + new Vector3(half.x, -half.y));
        }

        private void DrawGuideEdge(ShikakuRect a, ShikakuRect b)
        {
            float extension = m_blockSpacing * .36f;
            if (a.right + 1 == b.left || b.right + 1 == a.left)
            {
                int col = Math.Min(a.right, b.right);
                var upper = CellLocal(Math.Max(a.top, b.top), col) + Vector3.right * (m_blockSpacing * .5f);
                var lower = CellLocal(Math.Min(a.bottom, b.bottom), col) + Vector3.right * (m_blockSpacing * .5f);
                SetGuideLine(m_guideEdge, s_guideTeal, upper + Vector3.up * extension, lower - Vector3.up * extension);
            }
            else
            {
                int row = Math.Min(a.bottom, b.bottom);
                var left = CellLocal(row, Math.Max(a.left, b.left)) + Vector3.down * (m_blockSpacing * .5f);
                var right = CellLocal(row, Math.Min(a.right, b.right)) + Vector3.down * (m_blockSpacing * .5f);
                SetGuideLine(m_guideEdge, s_guideTeal, left - Vector3.right * extension, right + Vector3.right * extension);
            }
        }

        private static void SetGuideLine(LineRenderer line, Color color, params Vector3[] points)
        {
            line.enabled = true;
            SetGuideColor(line, color);
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        private static void SetGuideColor(LineRenderer line, Color color) => line.startColor = line.endColor = color;

        private void ClearTutorialGuide()
        {
            if (m_tutorialGuide)
            {
                m_tutorialGuide.gameObject.SetActive(false);
                Destroy(m_tutorialGuide.gameObject);
                m_tutorialGuide = null;
            }
            m_guidedStep = null;
        }
    }
}
