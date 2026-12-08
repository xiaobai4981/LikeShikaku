using MainScene.BattlePart.Shikaku;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed partial class BattleHUD
    {
        private TextMeshProUGUI m_cellsLeft;
        private TextMeshProUGUI m_ordersPlaced;
        private TextMeshProUGUI m_errorsLeft;
        private TextMeshProUGUI m_archersGuarded;
        private TextMeshProUGUI m_combatCoins;
        private TextMeshProUGUI m_combatStamina;
        private RectTransform m_combatProgressRow;
        private RectTransform m_combatWalletRow;
        private TextMeshProUGUI m_hintLabel;
        private TextMeshProUGUI m_pauseLabel;
        private HudIcon m_errorShield;
        private HudIcon m_pauseIcon;
        private Transform m_resultChips;
        private TextMeshProUGUI m_resultErrors;
        private TextMeshProUGUI m_resultHints;
        private TextMeshProUGUI m_resultCoins;

        private void PrepareCombatLabels()
        {
            var status = Node<TextMeshProUGUI>(m_chapter, "Status");
            m_combatProgressRow = AddCombatStatusRow("CombatStats", -139);
            m_combatWalletRow = AddCombatStatusRow("CombatWallet", -206);

            var plate = m_pause.image.sprite;
            m_cellsLeft = AddChip(m_combatProgressRow, "CellsLeft", status, plate, HudIcon.Tile, HudIcon.Gold, out _);
            m_ordersPlaced = AddChip(m_combatProgressRow, "OrdersPlaced", status, plate, HudIcon.Flag, HudIcon.Jade, out _);
            m_errorsLeft = AddChip(m_combatProgressRow, "ErrorsLeft", status, plate, HudIcon.Shield, HudIcon.Jade, out m_errorShield);
            m_archersGuarded = AddChip(m_combatWalletRow, "ArchersGuarded", status, plate, HudIcon.Bow, HudIcon.Gold, out _);
            m_combatCoins = AddChip(m_combatWalletRow, "CombatCoins", status, plate, HudIcon.Coin, HudIcon.Gold, out _);
            m_combatStamina = AddChip(m_combatWalletRow, "CombatStamina", status, plate, HudIcon.Stamina, HudIcon.Jade, out _);
            status.gameObject.SetActive(false);

            m_hintLabel = m_hint.GetComponentInChildren<TextMeshProUGUI>(true);
            m_pauseLabel = m_pause.GetComponentInChildren<TextMeshProUGUI>(true);
            AddButtonIcon(m_hint, HudIcon.Hint, HudIcon.Gold, 49);
            AddButtonIcon(m_undo, HudIcon.Undo, HudIcon.Jade, 38);
            m_pauseIcon = AddButtonIcon(m_pause, HudIcon.Pause, HudIcon.Jade, 38);

            var result = Node<RectTransform>(transform, "Result");
            var detail = Node<TextMeshProUGUI>(result, "Detail");
            m_resultChips = AddDetailChips(detail, "ResultStats");
            m_resultErrors = AddChip(m_resultChips, "Errors", detail, plate, HudIcon.Shield, HudIcon.Jade, out _);
            m_resultHints = AddChip(m_resultChips, "Hints", detail, plate, HudIcon.Hint, HudIcon.Gold, out _);
            m_resultCoins = AddChip(m_resultChips, "Coins", detail, plate, HudIcon.Coin, HudIcon.Gold, out _);
        }

        private RectTransform AddCombatStatusRow(string name, float topOffset)
        {
            var row = (RectTransform)AddCenteredRow(m_chapter, name, 15).transform;
            row.anchorMin = new Vector2(0, 1);
            row.anchorMax = new Vector2(1, 1);
            row.anchoredPosition = new Vector2(0, topOffset);
            row.sizeDelta = new Vector2(0, 60);
            return row;
        }

        private static void FitCombatRow(RectTransform row)
        {
            if (!row || !row.gameObject.activeInHierarchy)
            {
                return;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            float preferredWidth = Mathf.Max(1, LayoutUtility.GetPreferredWidth(row));
            float scale = Mathf.Clamp01(row.rect.width / preferredWidth);
            row.localScale = Vector3.one * scale;
        }

        private void RefreshCombatLabels(ShikakuModel model)
        {
            int tolerance = Mathf.Max(0, model.Level.ErrorLimit - model.Errors);
            m_cellsLeft.text = $"剩余 {model.Level.AvailableArea - model.CoveredArea} 格";
            m_ordersPlaced.text = $"将令 {model.Regions.Count}/{model.Level.clues.Count}";
            m_errorsLeft.text = $"容错 {tolerance}/{model.Level.ErrorLimit}";
            m_errorShield.SetPixels(HudIcon.Shield, tolerance == 0 ? HudIcon.Coral : tolerance == 1 ? HudIcon.Amber : HudIcon.Jade);
            m_archersGuarded.transform.parent.gameObject.SetActive(model.Level.requireArcherSupport);
            if (model.Level.requireArcherSupport)
            {
                int total = model.Level.clues.FindAll(order => order.unit == E_ArmyType.Archer).Count;
                m_archersGuarded.text = $"护卫 {ShikakuRules.SupportedArchers(model.Level, model.Regions)}/{total}";
            }

            m_hintLabel.text = $"提示 {model.RemainingHints}";
            m_hint.image.color = model.RemainingHints > 0 ? new Color32(32, 82, 62, 255) : new Color32(114, 74, 41, 255);
            bool paused = model.Status == E_ShikakuPlayStatus.Paused;
            m_pauseLabel.text = paused ? "继续" : "暂停";
            m_pauseIcon.SetPixels(paused ? HudIcon.Video : HudIcon.Pause, HudIcon.Jade);
            FitCombatRow(m_combatProgressRow);
            FitCombatRow(m_combatWalletRow);
        }

        private void RefreshResultLabels(Transform page, ShikakuModel model, bool won)
        {
            Node<TextMeshProUGUI>(page, "Detail").gameObject.SetActive(!won);
            m_resultChips.gameObject.SetActive(won);
            m_resultErrors.text = $"失误 {model.Errors}";
            m_resultHints.text = $"提示 {model.HintsUsed}";
            m_resultCoins.text = $"首通 +{model.ClearReward}";
            m_resultCoins.transform.parent.gameObject.SetActive(model.ClearReward > 0);
        }
    }
}
