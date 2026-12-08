using System;
using System.IO;
using System.Text.RegularExpressions;
using MainScene.BattlePart.Shikaku;
using MainScene.BattlePart.Shikaku.Tests;
using UnityEngine;

internal static class Program
{
    private static void Assert(bool condition, string text)
    {
        if (!condition)
        {
            throw new Exception(text);
        }
    }

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 2 && args[0] == "--export-campaign")
            {
                File.WriteAllText(args[1], System.Text.Json.JsonSerializer.Serialize(ShikakuCampaign.CreateDefault(), new System.Text.Json.JsonSerializerOptions { IncludeFields = true }));
                return 0;
            }

            foreach (var text in ShikakuChecks.Run())
            {
                Console.WriteLine("PASS " + text);
            }

            CheckPackagedLevels();
            var legacyDate = new DateTime(2026, 12, 8);
            var legacy = ShikakuCampaign.CreateLegacyDaily(legacyDate);
            var legacyAttempt = new ShikakuModel(legacy);
            Assert(legacyAttempt.Submit(ShikakuSolver.Solve(legacy, null, 1).solutions[0][0]).IsValid, "Legacy daily fixture must accept a move");
            var saved = legacyAttempt.Capture();
            Assert(new ShikakuModel(ShikakuCampaign.CreateDaily(legacyDate, saved)).Restore(saved),
                "An in-progress legacy daily remains available for the corresponding date");
            Assert(ShikakuCampaign.CreateDaily(legacyDate).rows == 10, "A fresh daily uses the new board");
            for (int variant = 0; variant < 8; variant++)
            {
                var reserve = ShikakuCampaign.CreateDailyReserve(variant);
                var visible = ShikakuSolver.SolveVisibleClues(reserve, 6000);
                Assert(visible.solutions.Count == 1 && !visible.budgetExceeded
                    && reserve.clues.FindAll(order => order.hideArea).Count == 3, "Reserve daily must be deducible from visible clues");
            }

            var firstDate = new DateTime(2026, 12, 15);
            var fingerprints = new System.Collections.Generic.HashSet<string>();
            var visibleLayouts = new System.Collections.Generic.HashSet<string>();
            for (int day = 0; day < 400; day++)
            {
                var date = firstDate.AddDays(day);
                var daily = ShikakuCampaign.CreateDaily(date);
                var later = ShikakuCampaign.CreateDaily(date.AddHours(23));
                string Layout(ShikakuLevelData puzzle) => string.Join("|", puzzle.clues.ConvertAll(order => $"{order.cell.row},{order.cell.col},{order.AreaLabel()},{order.unit}"));
                Assert(daily.rows == 10 && daily.cols == 10 && daily.clues.Count >= 21 && daily.requireArcherSupport
                    && daily.clues.FindAll(x => x.hideArea && x.area > 2).Count == 3,
                    "New daily must use the high-difficulty board and three hidden orders");
                string layout = Layout(daily);
                Assert(layout == Layout(later), "Visible daily layout must stay the same throughout the date");
                visibleLayouts.Add(layout);
                Assert(daily.Fingerprint() == later.Fingerprint(), "Daily puzzle must be deterministic within a date");
                Assert(fingerprints.Add(daily.Fingerprint()), "Daily puzzle must change across dates");
                var solved = ShikakuSolver.SolveVisibleClues(daily, 6000);
                Assert(solved.solutions.Count == 1 && !solved.budgetExceeded,
                    $"Daily puzzle {daily.id} must have a unique solution using visible clues (budget={solved.budgetExceeded})");
                var session = new ShikakuModel(daily);
                foreach (var rect in solved.solutions[0])
                {
                    Assert(session.Submit(rect).IsValid, "Daily solution submission");
                }

                Assert(session.Status == E_ShikakuPlayStatus.Won, "Daily puzzle completion");
                Assert(!new ShikakuModel(ShikakuCampaign.CreateDaily(date.AddDays(1))).Restore(session.Capture()), "Daily saves must not restore into another date");
            }

            Assert(visibleLayouts.Count >= 395, "Daily boards must remain varied across the test window");
            Console.WriteLine("PASS 400 expert daily challenges across month/year boundaries: 3 hidden orders, uniquely deducible, completable and date-isolated");
            var level = ShikakuCampaign.CreateDefault()[0];
            var model = new ShikakuModel(level);
            var sim = new ShikakuSimulation(model);
            sim.Tick(new ShikakuInputFrame { PressDown = true, HasCell = true, CellPosition = new Vector2Int(0, 0) }, .016f);
            sim.Tick(new ShikakuInputFrame { Pressing = true, HasCell = true, CellPosition = new Vector2Int(0, 2) }, .016f);
            sim.Tick(new ShikakuInputFrame { PressUp = true, HasCell = false }, .016f);
            Assert(model.Regions.Count == 0 && !model.IsSelecting && model.Errors == 0, "Release outside must cancel");
            sim.Tick(new ShikakuInputFrame { PressDown = true, HasCell = true, CellPosition = new Vector2Int(0, 0) }, .016f);
            sim.Tick(new ShikakuInputFrame { PressUp = true, HasCell = true, CellPosition = new Vector2Int(0, 2) }, .016f);
            Assert(model.Regions.Count == 1 && !model.IsSelecting && model.LastResult == MainScene.BattlePart.E_ShikakuSelectResult.Success, "Submit through original Simulation");
            sim.Tick(new ShikakuInputFrame { PressDown = true, HasCell = true, CellPosition = new Vector2Int(0, 1) }, .016f);
            sim.Tick(new ShikakuInputFrame { PressUp = true, HasCell = true, CellPosition = new Vector2Int(1, 1) }, .016f);
            Assert(model.Regions.Count == 0 && !model.IsSelecting, "Removal gesture must not submit a new rectangle");
            model.BeginSelection(new Vector2Int(0, 0));
            model.Pause(true);
            Assert(!model.IsSelecting, "Pause cancels current drag");
            Console.WriteLine("PASS original Simulation submission, off-board cancellation, removal gesture and pause");
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
    }

    // Check the actual Unity YAML resources as well as the fallback campaign.
    private static void CheckPackagedLevels()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "Assets", "_LikeShikaku")))
        {
            root = root.Parent;
        }

        Assert(root != null, "Cannot locate project resources");
        foreach (var expected in ShikakuCampaign.CreateDefault())
        {
            string path = Path.Combine(root.FullName, "Assets", "_LikeShikaku", "Content", "Campaign", "Levels", expected.id + ".asset");
            string yaml = File.ReadAllText(path).Replace("\r\n", "\n");
            Assert(!Regex.IsMatch(yaml, @"^  (boundaries|special):", RegexOptions.Multiline), expected.id + " retired serialized rules");
            var size = Regex.Match(yaml, @"determinant: \{x: (\d+), y: (\d+)\}");
            var errors = Regex.Match(yaml, @"maximumErrors: (\d+)");
            var level = new ShikakuLevelData
            {
                id = expected.id,
                rows = int.Parse(size.Groups[1].Value),
                cols = int.Parse(size.Groups[2].Value),
                maximumErrors = int.Parse(errors.Groups[1].Value),
                formation = (E_FormationTheme)int.Parse(Regex.Match(yaml, @"formation: (\d+)").Groups[1].Value),
                requireArcherSupport = Regex.Match(yaml, @"requireArcherSupport: (\d+)").Groups[1].Value == "1"
            };
            foreach (Match cell in Regex.Matches(yaml, @"- position: \{x: (\d+), y: (\d+)\}\n    cellType: (\d+)\n    number: (\d+)\n    armyType: (\d+)(?:\n    hideArea: ([01]))?"))
            {
                Assert(cell.Groups[3].Value == "0", expected.id + " retired blocked cell");
                level.clues.Add(new ArmyOrder { cell = new GridCell(int.Parse(cell.Groups[1].Value), int.Parse(cell.Groups[2].Value)), area = int.Parse(cell.Groups[4].Value), unit = (E_ArmyType)int.Parse(cell.Groups[5].Value), hideArea = cell.Groups[6].Value == "1" });
            }

            Assert(level.Inspect().Count == 0, expected.id + " packaged configuration");
            Assert(level.formation == expected.formation && level.requireArcherSupport == expected.requireArcherSupport, expected.id + " packaged formation rules");
            Assert(level.clues.Count == expected.clues.Count && level.rows == expected.rows && level.cols == expected.cols, expected.id + " packaged board dimensions");
            for (int i = 0; i < level.clues.Count; i++)
            {
                Assert(level.clues[i].cell.Equals(expected.clues[i].cell) && level.clues[i].area == expected.clues[i].area
                    && level.clues[i].unit == expected.clues[i].unit && level.clues[i].hideArea == expected.clues[i].hideArea,
                    expected.id + " packaged orders match fallback");
            }

            var solved = ShikakuSolver.Solve(level, null, 1);
            Assert(solved.solutions.Count == 1 && !solved.budgetExceeded, expected.id + " packaged solution");
            var session = new ShikakuModel(level);
            foreach (var rect in solved.solutions[0])
            {
                Assert(session.Submit(rect).IsValid, expected.id + " packaged submission");
            }

            Assert(session.Status == E_ShikakuPlayStatus.Won && session.CoveredArea == level.rows * level.cols, expected.id + " packaged full coverage");
        }

        Console.WriteLine($"PASS all {ShikakuCampaign.CampaignLevelCount} packaged Unity levels match fallback data and complete the full board");
    }
}
