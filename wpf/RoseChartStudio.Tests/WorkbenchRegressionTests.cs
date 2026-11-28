using System.IO;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using RoseChartStudio.Core.Geometry;
using RoseChartStudio.Core.Models;
using RoseChartStudio.Core.Palettes;
using RoseChartStudio.Core.Parsing;
using RoseChartStudio.Core.Services;
using RoseChartStudio.Rendering;

namespace RoseChartStudio.Tests;

public sealed class WorkbenchRegressionTests
{
    [Fact]
    public void ExactColumnNamesWinOverCaseInsensitiveMatches()
    {
        var sheet = new SheetTable
        {
            SheetName = "data", Headers = ["Status", "status"],
            Rows = [["Done", "Open"], ["Done", "Blocked"]],
        };
        Assert.Equal(new[] { "Blocked", "Open" }, ColumnCounter.Count(sheet, "status").Select(item => item.Value));
        Assert.Equal(-1, sheet.IndexOf("STATUS"));
    }

    [Fact]
    public void ClipboardNotesContainingCommasPreserveTabSeparatedColumns()
    {
        var sheet = TabularDataParser.Parse("类别\t备注\nA\t甲,乙,丙\nB\t丁,戊,己").Table!;
        Assert.Equal(new[] { "类别", "备注" }, sheet.Headers);
        Assert.Equal("甲,乙,丙", sheet.Rows[0][1]);
    }

    [Fact]
    public void SavedPaletteEditsFollowSlotsAndRespectChartOverrides()
    {
        var original = PaletteLibrary.ById("legacy_status");
        var preferences = new PalettePreferences();
        preferences.Edit(original.Id).Slots[0] = "#abcdef";
        preferences.Edit(original.Id).Categories["new"] = "#123456";
        preferences.Remember("abc");
        preferences.Remember("#123456");
        preferences.Remember("#AABBCC");
        var restored = JsonSerializer.Deserialize<PalettePreferences>(JsonSerializer.Serialize(preferences))!;
        var palette = restored.Apply(original);
        var assigned = PaletteLibrary.AssignColors(palette, ["On-going", "new", "x"]);
        Assert.Equal("#ABCDEF", assigned["On-going"]);
        Assert.Equal("#ABCDEF", assigned["x"]);
        Assert.Equal("#123456", assigned["new"]);
        assigned = PaletteLibrary.AssignColors(palette, ["new"], new Dictionary<string, string> { ["new"] = "#222222" });
        Assert.Equal("#222222", assigned["new"]);
        Assert.Equal(new[] { "#AABBCC", "#123456" }, restored.RecentColors);
        Assert.NotEqual(palette.Colors[0], original.Colors[0]);
    }

    [Fact]
    public void DraggingTheBendMovesTheLabelVerticallyAndKeepsTwoSegments()
    {
        var spec = EqualCategories(3);
        var scene = ChartSceneBuilder.Build(spec);
        var shape = scene.Labels[0];
        var original = shape.LeaderPoints.ToArray();
        ChartSceneBuilder.MoveLeaderBend(shape, 0.62, 0.34);
        Assert.Equal(0.34, shape.Y, 6);
        Assert.Equal(shape.AutoLineEndX, shape.LineEndX);
        Assert.Equal(new[] { original[0], new PointD(0.62, 0.34), new PointD(shape.AutoLineEndX, 0.34) },
            shape.LeaderPoints.ToArray());
        var saved = JsonSerializer.Serialize(ChartSceneBuilder.CollectOffsets(scene));
        spec.LayoutOffsets = JsonSerializer.Deserialize<Dictionary<string, LayoutOffset>>(saved)!;
        scene = ChartSceneBuilder.Build(spec);
        shape = scene.Labels[0];
        Assert.Equal(3, shape.LeaderPoints.Count);
        Assert.Equal(0.62, shape.Bend.X, 6);
        Assert.Equal(0.34, shape.Bend.Y, 6);
        Assert.Equal(shape.Bend.Y, shape.LeaderPoints[^1].Y);
        ChartSceneBuilder.MoveLabel(scene, shape.Label, -0.22, 0.91);
        Assert.Equal(0.62, shape.Bend.X, 6);
        Assert.Equal(new[] { original[0], new PointD(shape.Bend.X, -0.22), new PointD(0.91, -0.22) },
            shape.LeaderPoints.ToArray());
        ChartSceneBuilder.ResetLabel(scene, shape.Label);
        Assert.Equal(original, shape.LeaderPoints.ToArray());
        Assert.Empty(ChartSceneBuilder.CollectOffsets(scene));
    }

    [Fact]
    public void OldBendHeightKeepsTheSavedLabelPositionAndExportsTwoSegments()
    {
        OnSta(() =>
        {
            var spec = EqualCategories(3);
            spec.LayoutOffsets[spec.Labels[0]] = JsonSerializer.Deserialize<LayoutOffset>(
                """{"Dx":0.02,"Dy":0.08,"ElbowDx":-0.10,"ElbowDy":0.35}""")!;
            var scene = ChartSceneBuilder.Build(spec);
            var shape = scene.Labels[0];
            Assert.Equal(shape.AutoY + 0.08, shape.Y, 6);
            Assert.Equal(shape.AutoLineEndX + 0.02, shape.LineEndX, 6);
            Assert.Equal(shape.AutoElbowX - 0.10, shape.Bend.X, 6);
            Assert.Equal(shape.Y, shape.Bend.Y);

            var path = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.svg");
            try
            {
                ChartExportService.ExportSvg(scene, new(), path);
                XNamespace svg = "http://www.w3.org/2000/svg";
                var lines = XDocument.Load(path).Descendants(svg + "polyline").ToList();
                Assert.Equal(scene.Labels.Count * 2, lines.Count); // Each line and its white underlay.
                foreach (var line in lines)
                {
                    var points = line.Attribute("points")!.Value.Split(' ');
                    Assert.Equal(3, points.Length);
                    Assert.Equal(points[1].Split(',')[1], points[2].Split(',')[1]);
                }
            }
            finally
            {
                File.Delete(path);
            }
        });
    }

    [Fact]
    public void FortyLabelsFitTheCanvasAndTheirColumn()
    {
        OnSta(() =>
        {
            var scene = ChartSceneBuilder.Build(EqualCategories(40));
            var mapper = new SceneMapper(scene.Style);
            foreach (var column in scene.Labels.GroupBy(label => label.Side))
            {
                var bottom = 0.0;
                foreach (var label in column.OrderByDescending(label => label.Y))
                {
                    var rect = ChartDrawing.MeasureLabel(scene, label, mapper).AngleRect;
                    Assert.InRange(rect.Top, bottom, scene.VirtualHeight);
                    Assert.InRange(rect.Bottom, rect.Top, scene.VirtualHeight);
                    Assert.InRange(rect.Left, 0, scene.VirtualWidth);
                    Assert.InRange(rect.Right, rect.Left, scene.VirtualWidth);
                    bottom = rect.Bottom;
                }
            }
        });
    }

    [Fact]
    public void PngDpiChangesPrintResolutionWithoutCroppingDrawing()
    {
        OnSta(() =>
        {
            var scene = ChartSceneBuilder.Build(EqualCategories(2));
            var normal = ChartExportService.CreatePngBitmap(scene, new() { Dpi = 96 });
            var print = ChartExportService.CreatePngBitmap(scene, new() { Dpi = 300 });
            Assert.Equal(normal.PixelWidth, print.PixelWidth);
            Assert.Equal(normal.PixelHeight, print.PixelHeight);
            Assert.Equal(300, print.DpiX, 2);
            var normalPixels = CountVisiblePixels(normal);
            Assert.True(normalPixels > 5000);
            Assert.InRange(CountVisiblePixels(print) / (double)normalPixels, 0.97, 1.03);
        });
    }

    [Fact]
    public void ExportsPreserveExistingFilesAndReturnDistinctNames()
    {
        OnSta(() =>
        {
            var dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N")));
            try
            {
                var scene = ChartSceneBuilder.Build(EqualCategories(2));
                var path = Path.Combine(dir.FullName, "Totals.svg");
                File.WriteAllText(path, "existing");
                var first = ChartExportService.ExportUnique(scene, new(), path);
                var second = ChartExportService.ExportUnique(scene, new(), path);
                Assert.Equal("existing", File.ReadAllText(path));
                Assert.Equal("Totals (2).svg", Path.GetFileName(first));
                Assert.Equal("Totals (3).svg", Path.GetFileName(second));
                Assert.Contains("<svg", File.ReadAllText(second));
            }
            finally
            {
                dir.Delete(recursive: true);
            }
        });
    }

    private static ChartSpec EqualCategories(int count) => new()
    {
        Labels = Enumerable.Range(1, count).Select(i => $"类别{i}").ToList(),
        Values = Enumerable.Repeat(1, count).ToList(),
        Style = new ChartStyle { Title = "" },
    };

    private static int CountVisiblePixels(BitmapSource bitmap)
    {
        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        var visible = 0;
        for (var alpha = 3; alpha < pixels.Length; alpha += 4)
        {
            if (pixels[alpha] > 0) visible++;
        }
        return visible;
    }

    private static void OnSta(Action action)
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ExceptionDispatchInfo.Capture(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }
}
