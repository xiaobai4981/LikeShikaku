using Common.Level;
using Core;
using System;
using System.Collections.Generic;
using MainScene.BattlePart.UI;
using TMPro;
using UnityEngine;

namespace MainScene.BattlePart.Shikaku
{
    public partial class ShikakuController : MonoBehaviour
    {
        // 场景引用沿用原字段。
        [SerializeField]
        private Transform m_mapRoot;
        [SerializeField]
        private Camera m_camera;
        [SerializeField]
        private LayerMask m_cellLayer;
        [SerializeField]
        private TMP_Text m_tipText = null;
        public Color normalColor = Color.white;
        public Color previewColor = Color.cyan;
        public Color errorColor = Color.red;
        private MainSceneGameMode m_gameMode;
        private readonly List<ShikakuCell> m_shikakuCells = new List<ShikakuCell>();
        private readonly List<LineRenderer> m_lines = new List<LineRenderer>();
        private readonly Dictionary<ShikakuRect, FormationCard> m_cards = new Dictionary<ShikakuRect, FormationCard>();
        private readonly Stack<FormationCard> m_unusedCards = new Stack<FormationCard>();
        private readonly HashSet<ShikakuRect> m_activeRegions = new HashSet<ShikakuRect>();
        private readonly List<ShikakuRect> m_removedRegions = new List<ShikakuRect>();
        private Transform m_cardRoot;
        private FormationCard m_previewCard;
        private Sprite m_cardShape;
        private SpriteRenderer m_backdrop;
        private static readonly int s_skyMotion = Shader.PropertyToID("_SkyMotion");
        private static readonly int s_backdropTexture = Shader.PropertyToID("_MainTex");
        private MaterialPropertyBlock m_backdropProperties;
        private bool m_backdropMoving;
        private float m_blockSpacing;
        private float m_cardGap;
        private ShikakuLevelData m_level;
        private int m_drawnRevision = -1;
        private ShikakuRect? m_drawnSelection;
        private enum PreviewKind { Drag, Hint, Error }
        private PreviewKind m_drawnPreview;
        private Rect m_oldRect;
        private float m_oldSize;
        private Vector3 m_oldCameraPosition;
        private bool m_hasCameraBackup;
        private Material m_lineMaterial;
        private ShikakuEffects m_effects;
        private Vector2 m_screenSize;
        private Rect m_cameraSafeArea;
        private float m_boardEntrance = -1;
        public Camera GameCamera => m_camera;
        public Transform MapRoot => m_mapRoot;
        public LayerMask CellLayer => m_cellLayer;

        public void Init(MainSceneGameMode gameMode, LevelConfig levelConfig)
        {
            Init(gameMode, levelConfig.ToData());
        }

        public void Init(MainSceneGameMode gameMode, ShikakuLevelData data)
        {
            ClearMap();
            m_boardEntrance = -1;
            m_gameMode = gameMode;
            m_level = data;
            if (!m_camera)
            {
                m_camera = Camera.main;
            }

            if (!m_camera)
            {
                throw new InvalidOperationException("ShikakuController：请配置棋盘相机。");
            }

            if (!m_mapRoot)
            {
                var root = new GameObject("ShikakuMapRoot");
                root.transform.SetParent(transform, false);
                m_mapRoot = root.transform;
            }

            if (!gameMode.BattleSettings)
            {
                throw new InvalidOperationException("MainSceneGameMode：BattleSettings 未赋值。");
            }

            m_blockSpacing = Mathf.Max(.1f, gameMode.BattleSettings.BlockSpacing);
            m_cardGap = m_blockSpacing * Mathf.Clamp(gameMode.BattleSettings.CellGapPercent, 4, 30) / 100f;
            if (m_cellLayer.value == 0)
            {
                m_cellLayer = 1;
            }

            var prefab = gameMode.BattleSettings.GetBlockByType(E_ShikakuCellType.Normal);
            if (!prefab || !prefab.GetComponent<ShikakuCell>())
            {
                throw new InvalidOperationException("BattleSettings 需要配置含 ShikakuCell 的 Normal Prefab。");
            }

            if (PoolManager.Instance == null)
            {
                throw new InvalidOperationException("请从原 BootScene 启动，先初始化 PoolManager。");
            }

            int layer = 0;
            while ((m_cellLayer.value & (1 << layer)) == 0 && layer < 31)
            {
                layer++;
            }

            for (int row = 0; row < data.rows; row++)
            {
                for (int col = 0; col < data.cols; col++)
                {
                    var chosen = prefab;
                    var obj = PoolManager.Instance.GetGameObject(chosen, Vector3.zero, Quaternion.identity);
                    if (!obj)
                    {
                        throw new InvalidOperationException("棋盘对象池分配失败，请检查实例数量上限。");
                    }

                    obj.transform.SetParent(m_mapRoot, false);
                    obj.transform.localPosition = CellLocal(row, col);
                    obj.transform.localRotation = Quaternion.identity;
                    obj.transform.localScale = chosen.transform.localScale;
                    obj.layer = layer;
                    var cell = obj.GetComponent<ShikakuCell>();
                    if (!cell)
                    {
                        PoolManager.Instance.ReleaseGameObject(obj);
                        throw new InvalidOperationException("格子 Prefab 缺少 ShikakuCell。");
                    }

                    m_shikakuCells.Add(cell);
                    cell.Init(row, col, normalColor);
                    cell.Configure(data, gameMode.BattleSettings, new Vector2(
                        m_blockSpacing / Mathf.Max(.001f, Mathf.Abs(obj.transform.localScale.x)),
                        m_blockSpacing / Mathf.Max(.001f, Mathf.Abs(obj.transform.localScale.y))));
                }
            }

            var reference = m_shikakuCells[0].GetComponent<SpriteRenderer>();
            if (gameMode.BattleSettings.battleBackdropSprite && m_camera.orthographic)
            {
                var backdrop = new GameObject("BattleBackdrop");
                backdrop.transform.SetParent(m_camera.transform, false);
                backdrop.transform.localPosition = Vector3.forward * (m_camera.nearClipPlane + 1);
                m_backdrop = backdrop.AddComponent<SpriteRenderer>();
                m_backdrop.sprite = gameMode.BattleSettings.battleBackdropSprite;
                var material = gameMode.BattleSettings.battleBackdropMaterial;
                if (material && material.shader.isSupported)
                {
                    m_backdrop.sharedMaterial = material;
                    m_backdropProperties ??= new MaterialPropertyBlock();
                    m_backdropProperties.SetTexture(s_backdropTexture, m_backdrop.sprite.texture);
                    m_backdropProperties.SetVector(s_skyMotion, Vector4.zero);
                    m_backdrop.SetPropertyBlock(m_backdropProperties);
                }
                else
                {
                    m_backdrop.sharedMaterial = reference.sharedMaterial;
                }
                m_backdrop.sortingLayerID = reference.sortingLayerID;
                m_backdrop.sortingOrder = reference.sortingOrder - 100;
            }
            m_cardRoot = new GameObject("FormationCards").transform;
            m_cardRoot.SetParent(m_mapRoot, false);
            m_cardShape = gameMode.BattleSettings.formationCardSprite ? gameMode.BattleSettings.formationCardSprite : reference.sprite;
            m_previewCard = FormationCard.Create(m_cardRoot, m_cardShape, reference, true);
            m_previewCard.gameObject.SetActive(false);

            var effectsObject = new GameObject("FormationEffects");
            effectsObject.transform.SetParent(m_mapRoot, false);
            m_effects = effectsObject.AddComponent<ShikakuEffects>();
            m_effects.Init(gameMode, m_blockSpacing, reference);
            Physics2D.SyncTransforms();
            FitCamera();
            if (m_tipText)
            {
                m_tipText.text = data.briefing;
            }
        }

        private Vector3 CellLocal(int row, int col)
        {
            return new Vector3((col - (m_level.cols - 1) * .5f) * m_blockSpacing, ((m_level.rows - 1) * .5f - row) * m_blockSpacing, 0);
        }

        public void Sync(ShikakuModel model)
        {
            if (model == null)
            {
                return;
            }

            if (m_screenSize != new Vector2(Screen.width, Screen.height) || m_cameraSafeArea != Screen.safeArea)
            {
                FitCamera();
            }

            bool reducedMotion = GamePreferences.ReducedMotion;
            UpdateBackdrop(reducedMotion);
            float entrance = reducedMotion || m_boardEntrance < 0 ? 1 : Time.unscaledTime - m_boardEntrance;
            foreach (var cell in m_shikakuCells)
            {
                cell.Sync(model, entrance, reducedMotion);
            }

            if (m_drawnRevision != model.Revision)
            {
                SyncCards(model);
                DrawSupportLinks(model);
                m_drawnRevision = model.Revision;
            }
            SyncPreview(model);
            SyncTutorialGuide(model, reducedMotion);
            bool playIdle = !reducedMotion && !model.IsSelecting && model.Status == E_ShikakuPlayStatus.Playing;
            float now = Time.unscaledTime;
            foreach (var card in m_cards.Values)
            {
                card.SyncIdleMotion(now, playIdle);
            }

            if (m_tipText)
            {
                if (model.IsSelecting)
                {
                    m_tipText.text = $"当前试划 {Mathf.Abs(model.EndCell.x - model.StartCell.x) + 1} 行 × {Mathf.Abs(model.EndCell.y - model.StartCell.y) + 1} 列";
                }
                else
                {
                    m_tipText.text = model.LastMessage;
                }
            }

            m_effects?.Sync(model);
        }

        public void PlayBoardEntrance()
        {
            m_boardEntrance = Time.unscaledTime;
        }

        private void FitCamera()
        {
            m_screenSize = new Vector2(Screen.width, Screen.height);
            m_cameraSafeArea = Screen.safeArea;
            var settings = m_gameMode.BattleSettings;
            if (!settings.AutoFitCamera || !m_camera.orthographic)
            {
                FitBackdrop();
                return;
            }

            if (!m_hasCameraBackup)
            {
                m_oldRect = m_camera.rect;
                m_oldSize = m_camera.orthographicSize;
                m_oldCameraPosition = m_camera.transform.position;
                m_hasCameraBackup = true;
            }

            var safe = m_cameraSafeArea;
            float screenHeight = Mathf.Max(1, Screen.height);
            float topInset = Mathf.Max(safe.height * .165f, screenHeight * .16f);
            float bottomInset = safe.height * .222f;
            float boardSpace = Mathf.Max(safe.height * .3f, safe.height - topInset - bottomInset);
            float height = Mathf.Min(Mathf.Clamp(settings.BoardViewportHeight, .35f, .9f), boardSpace / screenHeight);
            float boardCenter = (safe.yMin + bottomInset + boardSpace * .5f) / screenHeight;
            // 保持全屏清屏，通过相机中心偏移为下方界面留位置，避免弹窗关闭后残影。
            m_camera.rect = new Rect(0, 0, 1, 1);
            var bounds = new Bounds(m_mapRoot.TransformPoint(Vector3.zero), Vector3.zero);
            foreach (float x in new[]
            {
                -m_level.cols * m_blockSpacing * .5f,
                m_level.cols * m_blockSpacing * .5f
            }

            )
            {
                foreach (float y in new[]
                {
                    -m_level.rows * m_blockSpacing * .5f,
                    m_level.rows * m_blockSpacing * .5f
                }

                )
                {
                    bounds.Encapsulate(m_mapRoot.TransformPoint(new Vector3(x, y, 0)));
                }
            }

            float aspect = Mathf.Max(.1f, Screen.width / Mathf.Max(1f, Screen.height));
            m_camera.orthographicSize = Mathf.Max(bounds.extents.y / height, bounds.extents.x / (aspect * Mathf.Max(.1f, safe.width / Mathf.Max(1, Screen.width)))) + Mathf.Max(0, settings.CameraPadding);
            var p = m_camera.transform.position;
            m_camera.transform.position = new Vector3(bounds.center.x - (safe.center.x / Mathf.Max(1, Screen.width) * 2 - 1) * m_camera.orthographicSize * aspect, bounds.center.y - (boardCenter * 2 - 1) * m_camera.orthographicSize, p.z);
            FitBackdrop();
        }

        private void FitBackdrop()
        {
            if (!m_backdrop)
            {
                return;
            }

            var art = m_backdrop.sprite.bounds.size;
            float height = m_camera.orthographicSize * 2;
            m_backdrop.transform.localScale = new Vector3(height * m_camera.aspect / art.x, height / art.y, 1);
        }

        private void UpdateBackdrop(bool reducedMotion)
        {
            if (!m_backdrop || m_backdrop.sharedMaterial != m_gameMode.BattleSettings.battleBackdropMaterial
                || (reducedMotion && !m_backdropMoving))
            {
                return;
            }

            m_backdropMoving = !reducedMotion;
            float time = Time.unscaledTime;
            var sky = reducedMotion ? Vector4.zero : new Vector4(
                Mathf.Sin(time * .32f) * .025f, Mathf.Sin(time * .41f + .4f) * .034f, .075f, 0);
            m_backdropProperties.SetVector(s_skyMotion, sky);
            m_backdrop.SetPropertyBlock(m_backdropProperties);
        }

        private Vector3 CardCenter(ShikakuRect rect) =>
            (CellLocal(rect.top, rect.left) + CellLocal(rect.bottom, rect.right)) * .5f;

        private Vector2 CardSize(ShikakuRect rect) =>
            new Vector2(rect.Width, rect.Height) * m_blockSpacing - Vector2.one * m_cardGap;

        private void SyncCards(ShikakuModel model)
        {
            m_activeRegions.Clear();
            foreach (var rect in model.Regions)
            {
                m_activeRegions.Add(rect);
            }
            m_removedRegions.Clear();
            foreach (var pair in m_cards)
            {
                if (!m_activeRegions.Contains(pair.Key))
                {
                    pair.Value.gameObject.SetActive(false);
                    m_unusedCards.Push(pair.Value);
                    m_removedRegions.Add(pair.Key);
                }
            }
            foreach (var rect in m_removedRegions)
            {
                m_cards.Remove(rect);
            }

            var settings = m_gameMode.BattleSettings;
            var reference = m_shikakuCells[0].GetComponent<SpriteRenderer>();
            foreach (var rect in model.Regions)
            {
                if (m_cards.ContainsKey(rect))
                {
                    continue;
                }
                var card = m_unusedCards.Count > 0 ? m_unusedCards.Pop() : FormationCard.Create(m_cardRoot, m_cardShape, reference, false);
                var order = m_level.clues.Find(clue => rect.Contains(clue.cell));
                bool deployed = m_drawnRevision >= 0 && model.LastResult == E_ShikakuSelectResult.Success;
                card.Place(CardCenter(rect), CardSize(rect), m_blockSpacing, settings.UnitColor(order.unit), settings.Unit(order.unit), deployed);
                m_cards.Add(rect, card);
            }
        }

        private void SyncPreview(ShikakuModel model)
        {
            var kind = PreviewKind.Drag;
            ShikakuRect? selection;
            if (model.IsSelecting)
            {
                selection = ShikakuRect.Between(new GridCell(model.StartCell.x, model.StartCell.y),
                    new GridCell(model.EndCell.x, model.EndCell.y));
            }
            else if (model.ErrorRectangle.HasValue)
            {
                kind = PreviewKind.Error;
                selection = model.ErrorRectangle;
            }
            else
            {
                kind = PreviewKind.Hint;
                selection = model.HintRectangle;
            }

            if (m_drawnSelection.Equals(selection) && m_drawnPreview == kind)
            {
                return;
            }
            m_drawnSelection = selection;
            m_drawnPreview = kind;
            if (!selection.HasValue || selection.Value.Width < 1 || selection.Value.Height < 1
                || !m_level.InBounds(new GridCell(selection.Value.top, selection.Value.left))
                || !m_level.InBounds(new GridCell(selection.Value.bottom, selection.Value.right)))
            {
                m_previewCard.gameObject.SetActive(false);
                return;
            }

            var rect = selection.Value;
            Color color = kind == PreviewKind.Error ? errorColor : kind == PreviewKind.Hint ? new Color32(59, 126, 174, 255) : previewColor;
            if (kind == PreviewKind.Drag)
            {
                ArmyOrder order = null;
                foreach (var clue in m_level.clues)
                {
                    if (rect.Contains(clue.cell))
                    {
                        if (order != null)
                        {
                            order = null;
                            break;
                        }
                        order = clue;
                    }
                }
                if (order != null)
                {
                    color = m_gameMode.BattleSettings.UnitColor(order.unit);
                }
            }
            m_previewCard.Preview(CardCenter(rect), CardSize(rect), m_blockSpacing, color);
        }

        private void DrawSupportLinks(ShikakuModel model)
        {
            int used = 0;
            if (m_level.requireArcherSupport)
            {
                foreach (var archer in model.Regions)
                {
                    var order = m_level.clues.Find(x => archer.Contains(x.cell));
                    if (order.unit != E_ArmyType.Archer)
                    {
                        continue;
                    }

                    foreach (var guard in model.Regions)
                    {
                        if (!archer.SharesEdge(guard))
                        {
                            continue;
                        }
                        var guardOrder = m_level.clues.Find(x => guard.Contains(x.cell));
                        if (ShikakuRules.IsGuard(guardOrder.unit))
                        {
                            DrawSupportLink(ref used, archer, guard);
                        }
                    }
                }
            }

            for (int i = used; i < m_lines.Count; i++)
            {
                m_lines[i].gameObject.SetActive(false);
            }
        }

        private void DrawSupportLink(ref int used, ShikakuRect a, ShikakuRect b)
        {
            bool horizontal = a.right + 1 == b.left || b.right + 1 == a.left;
            var edge = (CellLocal(Math.Max(a.top, b.top), Math.Max(a.left, b.left))
                + CellLocal(Math.Min(a.bottom, b.bottom), Math.Min(a.right, b.right))) * .5f;
            var reach = (horizontal ? Vector3.right : Vector3.up) * (m_cardGap * .5f + m_blockSpacing * .095f);
            DrawLine(ref used, new[] { edge - reach, edge + reach }, .053f, new Color(.14f, .66f, .69f));
        }

        private void DrawLine(ref int used, Vector3[] points, float width, Color color)
        {
            LineRenderer line;
            if (used < m_lines.Count)
            {
                line = m_lines[used];
            }
            else
            {
                line = CreateBoardLine(m_mapRoot, "FormationBorder", 30);
                m_lines.Add(line);
            }

            used++;
            line.gameObject.SetActive(true);
            line.startWidth = line.endWidth = m_blockSpacing * width;
            line.startColor = line.endColor = color;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        private LineRenderer CreateBoardLine(Transform parent, string name, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.numCapVertices = 4;
            line.numCornerVertices = 3;
            if (!m_lineMaterial)
            {
                m_lineMaterial = new Material(Shader.Find("Sprites/Default"));
            }
            line.sharedMaterial = m_lineMaterial;
            var reference = m_shikakuCells[0].GetComponent<SpriteRenderer>();
            line.sortingLayerID = reference.sortingLayerID;
            line.sortingOrder = reference.sortingOrder + order;
            return line;
        }

        public void ClearMap()
        {
            ClearTutorialGuide();
            if (m_backdrop)
            {
                m_backdrop.enabled = false;
                Destroy(m_backdrop.gameObject);
                m_backdrop = null;
                m_backdropMoving = false;
            }
            if (m_effects)
            {
                m_effects.gameObject.SetActive(false);
                Destroy(m_effects.gameObject);
                m_effects = null;
            }

            foreach (var cell in m_shikakuCells)
            {
                if (cell)
                {
                    if (PoolManager.Instance != null)
                    {
                        PoolManager.Instance.ReleaseGameObject(cell.gameObject);
                    }
                    else
                    {
                        Destroy(cell.gameObject);
                    }
                }
            }

            m_shikakuCells.Clear();
            foreach (var line in m_lines)
            {
                if (line)
                {
                    line.gameObject.SetActive(false);
                    Destroy(line.gameObject);
                }
            }

            m_lines.Clear();
            if (m_cardRoot)
            {
                m_cardRoot.gameObject.SetActive(false);
                Destroy(m_cardRoot.gameObject);
                m_cardRoot = null;
            }
            m_cards.Clear();
            m_unusedCards.Clear();
            m_activeRegions.Clear();
            m_removedRegions.Clear();
            m_previewCard = null;
            m_drawnRevision = -1;
            m_drawnSelection = null;
            if (m_lineMaterial)
            {
                Destroy(m_lineMaterial);
                m_lineMaterial = null;
            }

            if (m_hasCameraBackup && m_camera)
            {
                m_camera.rect = m_oldRect;
                m_camera.orthographicSize = m_oldSize;
                m_camera.transform.position = m_oldCameraPosition;
            }

            m_hasCameraBackup = false;
            if (m_tipText)
            {
                m_tipText.text = "";
            }
        }
    }
}
