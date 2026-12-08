using System;
using System.Collections.Generic;

namespace MainScene.BattlePart.Shikaku
{
    public static partial class ShikakuCampaign
    {
        private const int DailySize = 10;
        private const int DailyQuestions = 3;
        private const int DailySearchBudget = 6000;
        private const int DailyMinimumSearchNodes = 40;

        private static readonly string[] s_chapters =
        {
            "初入校场", "八阵入门", "变阵演武", "山河推演", "诸军相援", "军师会试",
            "山河再演", "中军变阵", "两翼合围", "纵深连营", "八阵相援", "军师再试"
        };

        public static string Chapter(int index)
        {
            return index >= CampaignLevelCount ? "自编阵图" : s_chapters[Math.Max(0, index / 10)];
        }

        private static ShikakuLevelData CreateExpansion(int number)
        {
            int chapter = (number - 61) / 10;
            int size = 8 + (chapter + 1) / 2;
            int columns = size + (number % 3 == 0 ? 1 : 0);
            int orders = 14 + chapter * 2 + number % 3;
            bool support = chapter >= 3 || number % 10 != 1;
            var level = CreatePuzzle(271531 + number * 10391, size, columns, orders, support);
            level.id = "campaign-" + number.ToString("D2");
            level.title = $"第 {number} 关 · {Chapter(number - 1)}";
            level.maximumErrors = number >= 111 ? 3 : number >= 91 ? 4 : 0;
            level.briefing = support
                ? ShikakuNames.FormationIdea(level.formation) + " 弓阵须与步阵或枪阵共边。"
                : "从边角将令出发，先确定长宽选择较少的军阵。";
            if (number % 10 is 3 or 8)
            {
                level.clues[number % level.clues.Count].hideArea = true;
            }
            return level;
        }

        private static ShikakuLevelData CreateAdvanced(int number)
        {
            int size = number <= 30 ? 6 : number <= 40 ? 7 : number <= 50 ? 8 : 9;
            var level = CreatePuzzle(82171 + number * 7919, size, size + number % 2, 9 + (number - 21) / 4, number > 30);
            level.id = "campaign-" + number.ToString("D2");
            level.title = $"第 {number} 关 · {Chapter(number - 1)}";
            level.maximumErrors = number > 50 ? 3 : 0;
            level.briefing = level.requireArcherSupport ? "兼顾因数与接应，让每支弓阵都得到步阵或枪阵护卫。" : "从边角将令出发，利用数字的因数组合逐步推演。";
            if (number == 21 || number == 31 || number == 51)
            {
                Teach(level, number == 21 ? "进入进阶推演。先看只有少数长宽组合的将令，再利用已成军阵压缩周边空间。" : number == 31 ? "协同推演：步阵与枪阵可以接应弓阵。不要只顾面积，也要给护卫留下共边位置。" : "会试每局只有三次容错。预览、取消和撤回不扣次数，必要时用提示标出一块可布阵的区域。", E_TutorialAction.Deploy, level.clues[0].cell);
            }

            return level;
        }

        // 相同日期生成相同题目，已经开始的旧版当日对局仍可继续。
        public static ShikakuLevelData CreateDaily(DateTime date, ShikakuResume saved = null)
        {
            string id = "daily-" + date.ToString("yyyyMMdd");
            if (saved?.levelId == id && (saved.regions?.Count > 0 || saved.hintsUsed > 0 || saved.errors > 0))
            {
                var legacy = CreateLegacyDaily(date);
                if (legacy.Fingerprint() == saved.fingerprint)
                {
                    return legacy;
                }
            }

            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var level = CreateExpertDaily(seed);
            level.id = id;
            level.title = "每日推演 · " + date.ToString("MM月dd日");
            level.maximumErrors = 2;
            level.briefing = "高难推演：弓阵需有护卫。每日推演不消耗体力。";
            return level;
        }

        internal static ShikakuLevelData CreateLegacyDaily(DateTime date)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var level = CreatePuzzle(seed, 7, 7, 11, true, 1);
            level.id = "daily-" + date.ToString("yyyyMMdd");
            level.title = "每日推演 · " + date.ToString("MM月dd日");
            level.briefing = "今日一局：一阵一令，弓阵需有护卫。每日推演不消耗体力。";
            level.clues[seed % level.clues.Count].hideArea = true;
            return level;
        }

        private static ShikakuLevelData CreateExpertDaily(int seed)
        {
            var random = new Random(seed);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var level = CreatePuzzle(random.Next(1, 100000000), DailySize, DailySize, 21 + seed % 3, true, 3);
                var possible = level.clues.FindAll(clue => clue.area > 2);
                if (possible.Count < DailyQuestions)
                {
                    continue;
                }
                var fixedClues = ShikakuSolver.Solve(level, null, 2, DailySearchBudget);
                if (fixedClues.solutions.Count != 1 || fixedClues.budgetExceeded)
                {
                    continue;
                }
                if (TryHideDailyOrders(level, possible, random))
                {
                    return level;
                }
            }

            return CreateDailyReserve(random.Next(8));
        }

        private static bool TryHideDailyOrders(ShikakuLevelData level, List<ArmyOrder> possible, Random random)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                for (int i = 0; i < DailyQuestions; i++)
                {
                    int next = random.Next(i, possible.Count);
                    (possible[i], possible[next]) = (possible[next], possible[i]);
                    possible[i].hideArea = true;
                }

                // 只用玩家能看到的线索验解，排除必须猜隐藏格数的盘面。
                var visibleClues = ShikakuSolver.SolveVisibleClues(level, DailySearchBudget);
                if (!visibleClues.budgetExceeded && visibleClues.solutions.Count == 1
                    && visibleClues.visitedNodes >= DailyMinimumSearchNodes)
                {
                    return true;
                }
                for (int i = 0; i < DailyQuestions; i++)
                {
                    possible[i].hideArea = false;
                }
            }
            return false;
        }

        internal static ShikakuLevelData CreateDailyReserve(int symmetry)
        {
            // 生成次数用完时，用已验解的问号题及其旋转、镜像版本。
            var level = CreatePuzzle(59776832, DailySize, DailySize, 23, true, 3);
            level.clues[4].hideArea = level.clues[2].hideArea = level.clues[21].hideArea = true;
            foreach (var clue in level.clues)
            {
                int row = clue.cell.row;
                int col = clue.cell.col;
                if ((symmetry & 1) != 0)
                {
                    (row, col) = (col, row);
                }
                clue.cell = new GridCell((symmetry & 2) == 0 ? row : DailySize - 1 - row,
                    (symmetry & 4) == 0 ? col : DailySize - 1 - col);
            }
            return level;
        }

        private static ShikakuLevelData CreatePuzzle(int seed, int rows, int cols, int count, bool support, int maximumAttempts = 24)
        {
            var random = new Random(seed);
            var regions = new List<ShikakuRect>
            {
                new ShikakuRect(0, rows - 1, 0, cols - 1)
            };
            while (regions.Count < count)
            {
                int largest = 0;
                for (int i = 1; i < regions.Count; i++)
                {
                    if (regions[i].Area > regions[largest].Area)
                    {
                        largest = i;
                    }
                }

                var rect = regions[largest];
                if (rect.Area <= 2)
                {
                    break;
                }

                bool horizontal = rect.Height > 1 && (rect.Width == 1 || random.Next(2) == 0);
                if (horizontal)
                {
                    int cut = random.Next(rect.top + 1, rect.bottom + 1);
                    regions[largest] = new ShikakuRect(rect.top, cut - 1, rect.left, rect.right);
                    regions.Add(new ShikakuRect(cut, rect.bottom, rect.left, rect.right));
                }
                else
                {
                    int cut = random.Next(rect.left + 1, rect.right + 1);
                    regions[largest] = new ShikakuRect(rect.top, rect.bottom, rect.left, cut - 1);
                    regions.Add(new ShikakuRect(rect.top, rect.bottom, cut, rect.right));
                }
            }

            var level = new ShikakuLevelData
            {
                id = "generated-" + seed,
                title = "军阵推演",
                rows = rows,
                cols = cols,
                formation = support ? (E_FormationTheme)(1 + seed % 8) : E_FormationTheme.操练,
                requireArcherSupport = support
            };
            for (int i = 0; i < regions.Count; i++)
            {
                level.clues.Add(new ArmyOrder { area = regions[i].Area, unit = (E_ArmyType)(1 + i % 4) });
            }

            // 保证构造解里的每个弓阵都有护卫，不指定玩家必须选择哪一个护卫。
            for (int i = 0; support && i < regions.Count; i++)
            {
                if (level.clues[i].unit != E_ArmyType.Archer)
                {
                    continue;
                }

                int guard = regions.FindIndex(x => regions[i].SharesEdge(x) && level.clues[regions.IndexOf(x)].unit != E_ArmyType.Archer);
                if (guard < 0)
                {
                    guard = regions.FindIndex(x => regions[i].SharesEdge(x));
                }

                if (guard >= 0)
                {
                    level.clues[guard].unit = E_ArmyType.Spearman;
                }
            }

            // 移动将令以减少歧义。无法证明唯一时保留合法多解，绝不依赖隐藏答案判错。
            for (int attempt = 0; attempt < maximumAttempts; attempt++)
            {
                for (int i = 0; i < regions.Count; i++)
                {
                    var r = regions[i];
                    level.clues[i].cell = new GridCell(random.Next(r.top, r.bottom + 1), random.Next(r.left, r.right + 1));
                }

                var solved = ShikakuSolver.Solve(level, null, 2, 30000);
                if (solved.solutions.Count == 1 && !solved.budgetExceeded)
                {
                    break;
                }
            }

            return level;
        }
    }
}
