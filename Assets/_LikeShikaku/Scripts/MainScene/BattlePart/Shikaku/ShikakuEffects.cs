using System.Collections.Generic;
using MainScene.BattlePart.UI;
using UnityEngine;

namespace MainScene.BattlePart.Shikaku
{
    // 有上限的复用粒子，不创建碰撞体，不影响框选与规则。
    public sealed class ShikakuEffects : MonoBehaviour
    {
        private sealed class Spark
        {
            public LineRenderer line;
            public Vector3 origin;
            public Vector3 velocity;
            public Color color;
            public float start;
            public float life;
        }

        private readonly List<Spark> m_sparks = new List<Spark>();
        private readonly HashSet<ShikakuRect> m_previous = new HashSet<ShikakuRect>();
        private ShikakuModel m_model;
        private MainSceneGameMode m_mode;
        private Material m_material;
        private float m_spacing;
        private int m_cursor;
        private int m_version = -1;
        private int m_revision = -1;
        private int m_sortingLayer;
        private int m_sortingOrder;
        private bool m_finished;
        public void Init(MainSceneGameMode mode, float spacing, SpriteRenderer renderer)
        {
            m_mode = mode;
            m_spacing = spacing;
            m_sortingLayer = renderer.sortingLayerID;
            m_sortingOrder = renderer.sortingOrder + 40;
            m_material = new Material(Shader.Find("Sprites/Default"));
        }

        private Vector3 Center(ShikakuRect rect)
        {
            return new Vector3(((rect.left + rect.right) * .5f - (m_model.ColCount - 1) * .5f) * m_spacing, ((m_model.RowCount - 1) * .5f - (rect.top + rect.bottom) * .5f) * m_spacing, -.2f);
        }

        public void Sync(ShikakuModel model)
        {
            if (m_model != model)
            {
                m_model = model;
                m_previous.Clear();
                foreach (var rect in model.Regions)
                {
                    m_previous.Add(rect);
                }

                m_version = model.ResultVersion;
                m_revision = model.Revision;
                m_finished = model.Status == E_ShikakuPlayStatus.Won || model.Status == E_ShikakuPlayStatus.Lost;
                return;
            }

            if (m_revision != model.Revision)
            {
                foreach (var rect in model.Regions)
                {
                    if (!m_previous.Contains(rect))
                    {
                        var order = model.Level.clues.Find(x => rect.Contains(x.cell));
                        Burst(Center(rect), m_mode.BattleSettings.UnitColor(order.unit), 12, .5f);
                    }
                }

                m_previous.Clear();
                foreach (var rect in model.Regions)
                {
                    m_previous.Add(rect);
                }

                m_revision = model.Revision;
            }

            if (m_version != model.ResultVersion)
            {
                m_version = model.ResultVersion;
                switch (model.LastResult)
                {
                    case E_ShikakuSelectResult.Success:
                        m_mode.Audio.Play(E_GameSound.Deploy);
                        break;
                    case E_ShikakuSelectResult.RegionCleared:
                    case E_ShikakuSelectResult.Undo:
                        m_mode.Audio.Play(E_GameSound.Remove);
                        break;
                    case E_ShikakuSelectResult.Hint:
                        m_mode.Audio.Play(E_GameSound.Hint);
                        break;
                    case E_ShikakuSelectResult.Overlap:
                    case E_ShikakuSelectResult.NoClue:
                    case E_ShikakuSelectResult.MultipleClues:
                    case E_ShikakuSelectResult.AreaMismatch:
                        m_mode.Audio.Play(E_GameSound.Error);
                        break;
                }
            }

            if (!m_finished && (model.Status == E_ShikakuPlayStatus.Won || model.Status == E_ShikakuPlayStatus.Lost))
            {
                m_finished = true;
                bool won = model.Status == E_ShikakuPlayStatus.Won;
                m_mode.Audio.Play(won ? E_GameSound.Victory : E_GameSound.Defeat);
                if (won)
                {
                    Burst(Center(new ShikakuRect(0, model.RowCount - 1, 0, model.ColCount - 1)), new Color(1, .77f, .25f), 48, 1.1f);
                }
            }
        }

        private void Burst(Vector3 origin, Color color, int count, float life)
        {
            if (GamePreferences.ReducedMotion)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Spark spark;
                if (m_sparks.Count < 72)
                {
                    var obj = new GameObject("FormationSpark");
                    obj.transform.SetParent(transform, false);
                    var line = obj.AddComponent<LineRenderer>();
                    line.sharedMaterial = m_material;
                    line.useWorldSpace = false;
                    line.positionCount = 2;
                    line.sortingLayerID = m_sortingLayer;
                    line.sortingOrder = m_sortingOrder;
                    spark = new Spark
                    {
                        line = line
                    };
                    m_sparks.Add(spark);
                }
                else
                {
                    spark = m_sparks[m_cursor++ % m_sparks.Count];
                }

                float angle = (i * 137.5f) * Mathf.Deg2Rad;
                spark.origin = origin;
                spark.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * m_spacing * (1 + i % 5 * .3f);
                spark.color = color;
                spark.start = Time.unscaledTime;
                spark.life = life;
                spark.line.startWidth = m_spacing * .035f;
                spark.line.endWidth = 0;
                spark.line.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            foreach (var spark in m_sparks)
            {
                if (!spark.line.gameObject.activeSelf)
                {
                    continue;
                }

                float age = Time.unscaledTime - spark.start;
                if (age >= spark.life || GamePreferences.ReducedMotion)
                {
                    spark.line.gameObject.SetActive(false);
                    continue;
                }

                var position = spark.origin + spark.velocity * age + Vector3.down * (age * age * m_spacing * .5f);
                var color = spark.color;
                color.a = 1 - age / spark.life;
                spark.line.startColor = spark.line.endColor = color;
                spark.line.SetPosition(0, position);
                spark.line.SetPosition(1, position - spark.velocity.normalized * m_spacing * .15f);
            }
        }

        private void OnDestroy()
        {
            if (m_material)
            {
                Destroy(m_material);
            }
        }
    }
}
