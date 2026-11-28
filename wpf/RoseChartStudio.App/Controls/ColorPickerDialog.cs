using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using RoseChartStudio.Core.Palettes;
using RoseChartStudio.Rendering;
using Forms = System.Windows.Forms;

namespace RoseChartStudio.App.Controls;

/// <summary>Color selection with system mixing, hex input and recently used colors.</summary>
public sealed class ColorPickerDialog : Window
{
    private sealed record NativeOwner(IntPtr Handle) : Forms.IWin32Window;

    public string SelectedHex { get; private set; }
    public bool SaveToPalette { get; private set; }

    public ColorPickerDialog(string initialHex, string title, IReadOnlyList<string> recent, string? paletteName = null)
    {
        Title = title;
        Width = 392;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = (Brush)(Application.Current?.FindResource("Panel") ?? Brushes.White);
        SelectedHex = ColorMath.IsHexColor(initialHex) ? ColorMath.NormalizeHex(initialHex) : "#334155";
        var root = new StackPanel { Margin = new Thickness(20) };

        root.Children.Add(new TextBlock
        {
            Text = "十六进制颜色",
            FontSize = 12,
            Foreground = (Brush)(Application.Current?.FindResource("Muted") ?? Brushes.Gray),
            Margin = new Thickness(0, 0, 0, 6),
        });
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var preview = new Border
        {
            Width = 36,
            Height = 32,
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = (Brush)(Application.Current?.FindResource("Hairline") ?? Brushes.LightGray),
            Background = new SolidColorBrush(ColorUtil.ToColor(SelectedHex, Colors.Gray)),
            Margin = new Thickness(0, 0, 10, 0),
        };
        var hexBox = new TextBox { Text = SelectedHex, Width = 160, VerticalContentAlignment = VerticalAlignment.Center };
        row.Children.Add(preview);
        row.Children.Add(hexBox);
        var mix = new Button { Content = "更多颜色…", Margin = new Thickness(8, 0, 0, 0) };
        mix.Click += (_, _) =>
        {
            var hex = ColorMath.IsHexColor(hexBox.Text) ? ColorMath.NormalizeHex(hexBox.Text) : SelectedHex;
            using var picker = new Forms.ColorDialog
            {
                FullOpen = true,
                AnyColor = true,
                Color = System.Drawing.ColorTranslator.FromHtml(hex),
                CustomColors = recent.Where(ColorMath.IsHexColor).Take(12).Select(color => System.Drawing.ColorTranslator.ToWin32(
                    System.Drawing.ColorTranslator.FromHtml(color))).ToArray(),
            };
            if (picker.ShowDialog(new NativeOwner(new WindowInteropHelper(this).Handle)) == Forms.DialogResult.OK)
                hexBox.Text = $"#{picker.Color.R:X2}{picker.Color.G:X2}{picker.Color.B:X2}";
        };
        row.Children.Add(mix);
        root.Children.Add(row);

        var presets = new[]
        {
            "#0F766E", "#182230", "#334155", "#5C6B7F",
            "#B42318", "#B45309", "#6AFFFF", "#E0A6E5",
            "#EBE082", "#16A34A", "#2563EB", "#7C3AED",
        };
        void AddSwatches(string heading, IEnumerable<string> swatches)
        {
            root.Children.Add(new TextBlock { Text = heading, Margin = new Thickness(0, 14, 0, 6) });
            var wrap = new WrapPanel();
            foreach (var hex in swatches)
            {
                var button = new Button
                {
                    Width = 24, Height = 24, MinWidth = 0, MinHeight = 0,
                    Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(0),
                    Background = new SolidColorBrush(ColorUtil.ToColor(hex, Colors.Gray)),
                    BorderBrush = Brushes.DarkGray, BorderThickness = new Thickness(1),
                    Cursor = System.Windows.Input.Cursors.Hand, ToolTip = hex,
                };
                System.Windows.Automation.AutomationProperties.SetName(button, hex);
                button.Click += (_, _) => hexBox.Text = hex;
                wrap.Children.Add(button);
            }
            root.Children.Add(wrap);
        }
        if (recent.Count > 0)
            AddSwatches("最近使用", recent);
        AddSwatches("常用颜色", presets);
        var scope = new CheckBox
        {
            Content = $"在「{paletteName}」调色盘中记住此类别的颜色",
            Margin = new Thickness(0, 14, 0, 0),
        };
        if (paletteName is not null)
            root.Children.Add(scope);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 18, 0, 0),
        };
        var cancel = new Button { Content = "取消", IsCancel = true, Width = 72, Margin = new Thickness(0, 0, 8, 0) };
        var ok = new Button { Content = "确定", Width = 72, IsDefault = true };
        hexBox.TextChanged += (_, _) =>
        {
            ok.IsEnabled = ColorMath.IsHexColor(hexBox.Text);
            if (ok.IsEnabled)
                preview.Background = new SolidColorBrush(ColorUtil.ToColor(ColorMath.NormalizeHex(hexBox.Text), Colors.Gray));
        };
        ok.Click += (_, _) =>
        {
            SelectedHex = ColorMath.NormalizeHex(hexBox.Text);
            SaveToPalette = scope.IsChecked == true;
            DialogResult = true;
        };
        actions.Children.Add(cancel);
        actions.Children.Add(ok);
        root.Children.Add(actions);
        Content = root;
    }
}
