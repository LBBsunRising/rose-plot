using RoseChartStudio.Core.Formatting;
using RoseChartStudio.Core.Models;

namespace RoseChartStudio.Core.Geometry;

/// <summary>
/// Builds the renderer-agnostic chart scene: sector polygons, label positions
/// and formatted label text. All values are in v2 chart data coordinates, so
/// every renderer (screen, PNG, SVG, PDF) draws the exact same geometry.
/// </summary>
public static class ChartSceneBuilder
{
    private sealed class PendingLabel
    {
        public required string Label { get; init; }
        public int Value { get; init; }
        public double OuterRadius { get; init; }
        public double DirectionX { get; init; }
        public double DirectionY { get; init; }
        public double AnchorX { get; init; }
        public double AnchorY { get; init; }
        public int Side { get; init; }
        public double DesiredY { get; set; }
        public double LabelY { get; set; }
    }

    public static ChartScene Build(ChartSpec spec)
    {
        var style = spec.Style;
        var pairs = spec.ResolvePairs();
        if (pairs.Count == 0)
        {
            return new ChartScene
            {
                Style = style,
                Sectors = Array.Empty<SectorShape>(),
                Labels = Array.Empty<LabelShape>(),
                Total = 0,
                Maximum = 0,
                CenterText = null,
            };
        }

        var total = pairs.Sum(pair => pair.Value);
        var maximum = pairs.Max(pair => pair.Value);
        var sectors = new List<SectorShape>(pairs.Count);
        var pending = new List<PendingLabel>(pairs.Count);
        var startAngle = style.StartAngle;

        foreach (var pair in pairs)
        {
            var span = pair.Value / (double)total * 360.0;
            var endAngle = startAngle - span;
            var gap = Math.Min(style.GapMaxDegrees, span * style.GapRatio);
            double theta1, theta2;
            if (span > gap)
            {
                theta1 = endAngle + gap / 2.0;
                theta2 = startAngle - gap / 2.0;
            }
            else
            {
                theta1 = endAngle;
                theta2 = startAngle;
            }

            var outerRadius = style.InnerRadius +
                (style.OuterRadius - style.InnerRadius) * (pair.Value / (double)maximum);
            var fill = spec.FillColors.TryGetValue(pair.Label, out var fillColor)
                ? fillColor
                : "#CCCCCC";
            var points = RoseGeometry.RoundedAnnularSector(
                0.0, -0.05, style.InnerRadius, outerRadius, theta1, theta2, style.CornerRadius);

            var middle = (startAngle + endAngle) / 2.0;
            var radians = middle * Math.PI / 180.0;
            var directionX = Math.Cos(radians);
            var directionY = Math.Sin(radians);
            var anchorRadius = outerRadius + 0.012;
            var anchorX = directionX * anchorRadius;
            var anchorY = -0.05 + directionY * anchorRadius;
            var side = directionX >= 0.0 ? 1 : -1;

            sectors.Add(new SectorShape
            {
                Label = pair.Label,
                Value = pair.Value,
                Percent = pair.Value / (double)total * 100.0,
                FillColor = fill,
                OuterRadius = outerRadius,
                Theta1 = theta1,
                Theta2 = theta2,
                MidAngle = middle,
                DirectionX = directionX,
                DirectionY = directionY,
                Anchor = new PointD(anchorX, anchorY),
                Points = points,
            });

            pending.Add(new PendingLabel
            {
                Label = pair.Label,
                Value = pair.Value,
                OuterRadius = outerRadius,
                DirectionX = directionX,
                DirectionY = directionY,
                AnchorX = anchorX,
                AnchorY = anchorY,
                Side = side,
            });

            startAngle = endAngle;
        }

        var labelFontSize = SpreadLabels(pending, style);

        var labels = new List<LabelShape>(pending.Count);
        foreach (var item in pending)
        {
            var extension = (item.Side > 0 ? 0.15 : 0.65) * style.LabelWireScale;
            var elbowX = item.AnchorX + item.DirectionX * extension;
            var lineEndX = elbowX + item.Side * 0.35 * style.LabelWireScale;
            lineEndX = item.Side > 0 ? Math.Min(1.42, lineEndX) : Math.Max(-1.42, lineEndX);
            elbowX = item.Side > 0 ? Math.Min(elbowX, lineEndX - 0.04) : Math.Max(elbowX, lineEndX + 0.04);
            var fill = spec.FillColors.TryGetValue(item.Label, out var fillColor)
                ? fillColor
                : "#CCCCCC";
            var color = spec.LabelColors.TryGetValue(item.Label, out var labelColor)
                ? labelColor
                : fill;
            var percent = item.Value / (double)total * 100.0;

            var label = new LabelShape
            {
                Label = item.Label,
                Value = item.Value,
                Percent = percent,
                Side = item.Side,
                DirectionX = item.DirectionX,
                DirectionY = item.DirectionY,
                AnchorX = item.AnchorX,
                AnchorY = item.AnchorY,
                AutoY = item.LabelY,
                AutoLineEndX = lineEndX,
                AutoElbowX = elbowX,
                Y = item.LabelY,
                LineEndX = lineEndX,
                ElbowX = elbowX,
                Color = color,
                Lines = ChartText.LabelLines(style, item.Label, item.Value, percent),
                TextGap = style.LabelTextGap,
            };
            labels.Add(label);
        }

        var scene = new ChartScene
        {
            Style = style,
            Sectors = sectors,
            Labels = labels,
            Total = total,
            Maximum = maximum,
            CenterText = ChartText.CenterText(style, total, pairs.Count, maximum),
            LabelFontSize = labelFontSize,
        };
        ApplyOffsets(scene, spec.LayoutOffsets);
        return scene;
    }

    private static double SpreadLabels(List<PendingLabel> pending, ChartStyle style)
    {
        const double lower = -1.06;
        const double upper = 1.02;
        var columns = pending.GroupBy(item => item.Side).ToList();
        var maxCount = columns.Max(column => column.Count());
        var scale = Math.Min(style.FigureWidth * 0.96 / ChartScene.DataBounds.Width,
                             style.FigureHeight * 0.82 / ChartScene.DataBounds.Height);
        // Allow a full font line (including ascenders/descenders), spacing and an optional percent line.
        var lineHeights = style.ShowPercent && (style.ShowName || style.ShowValue) ? 2.8 : 1.65;
        var dataPerFontPoint = lineHeights / (Math.Max(0.001, scale) * 72);
        var availableGap = (upper - lower) / Math.Max(1, maxCount - 1);
        var fontSize = Math.Min(style.LabelFontSize, availableGap / dataPerFontPoint);
        var gap = Math.Min(availableGap, Math.Max(0.10, fontSize * dataPerFontPoint));
        foreach (var column in columns)
        {
            var items = column.ToList();
            foreach (var item in items)
            {
                item.DesiredY = -0.05 + item.DirectionY * (item.OuterRadius + 0.10);
            }
            items.Sort((left, right) => left.DesiredY.CompareTo(right.DesiredY));
            var nextY = lower;
            for (var index = 0; index < items.Count; index++)
            {
                var lastAvailableY = upper - (items.Count - index - 1) * gap;
                var y = Math.Min(Math.Max(items[index].DesiredY, nextY), lastAvailableY);
                items[index].LabelY = y;
                nextY = y + gap;
            }
        }
        return fontSize;
    }

    public static void MoveLabel(ChartScene scene, string label, double y, double lineEndX)
    {
        var shape = scene.FindLabel(label);
        if (shape is null)
        {
            return;
        }
        SetLabelPosition(shape, y, lineEndX, shape.ElbowX);
    }

    public static void MoveLeaderBend(LabelShape shape, double x, double y) =>
        SetLabelPosition(shape, y, shape.LineEndX, x);

    public static void SetLabelPosition(LabelShape shape, double y, double lineEndX, double elbowX)
    {
        shape.Y = Math.Clamp(y, -1.16, 1.14);
        shape.LineEndX = Math.Clamp(lineEndX, -1.46, 1.46);
        shape.ElbowX = Math.Clamp(elbowX, -1.62, 1.62);
    }

    public static void ResetLabel(ChartScene scene, string label)
    {
        var shape = scene.FindLabel(label);
        if (shape is null)
        {
            return;
        }
        ResetPosition(shape);
    }

    public static void ResetAllLabels(ChartScene scene)
    {
        foreach (var shape in scene.Labels)
        {
            ResetPosition(shape);
        }
    }

    private static void ResetPosition(LabelShape shape)
    {
        shape.Y = shape.AutoY;
        shape.LineEndX = shape.AutoLineEndX;
        shape.ElbowX = shape.AutoElbowX;
    }

    public static void ApplyOffsets(ChartScene scene, IReadOnlyDictionary<string, LayoutOffset> offsets)
    {
        foreach (var shape in scene.Labels)
        {
            if (offsets.TryGetValue(shape.Label, out var offset))
            {
                SetLabelPosition(shape, shape.AutoY + offset.Dy, shape.AutoLineEndX + offset.Dx,
                    shape.AutoElbowX + offset.ElbowDx);
            }
        }
    }

    public static Dictionary<string, LayoutOffset> CollectOffsets(ChartScene scene)
    {
        var result = new Dictionary<string, LayoutOffset>(StringComparer.Ordinal);
        foreach (var shape in scene.Labels)
        {
            var offset = shape.Offset;
            if (Math.Abs(offset.Dx) > 1e-4 || Math.Abs(offset.Dy) > 1e-4 || Math.Abs(offset.ElbowDx) > 1e-4)
            {
                result[shape.Label] = offset;
            }
        }
        return result;
    }
}
