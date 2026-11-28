# 玫瑰图工坊 · Rose Plot

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

一个把 Excel 数据变成**南丁格尔玫瑰图**的桌面应用。当前主线是 **.NET 10 + WPF** 的 RoseChart Studio，旧版 Python/Tkinter 应用保留在 `rose/` 目录。

> **生成说明**：本项目由 **DeepSeek v4.1flash 1017** 通过 **DSH vibe coding** 生成。

![RoseChart Studio 的数据面板、玫瑰图和可编辑调色盘](wpf/_qa/shots/final/40_workspace.png)

## 当前版本：WPF v3.4 · 简笔风

- **简笔风纸墨界面**：暖白点阵纸背景、墨线卡片、手写体标题、红色小印记、旋转便签卡片和虚线分隔，图表工作室像一页手绘稿纸；
- 宽窗口按约 21% / 53% / 26% 分给数据、画布和属性。窄窗口可用左侧导航切换面板，画布始终可见。窗口会记住上次的尺寸。
- **任意 Excel 列**都可以生成玫瑰图，不再限制“项目/状态”两类统计；
- **无需 Excel 文件**：启动后中心显示空白表格，从 Excel / Google Sheets / 网页复制表格，点击表格按 Ctrl+V 粘贴；粘贴后单元格仍可编辑，确认后点击“生成图表”。
- 左侧真实表格预览：显示真实表头、Excel 行号和前 6 行数据，勾选表头列即可生成图表；
- 可编辑数据表支持添加/删除行、列：右键行号、列标题或单元格操作（与 Excel 习惯一致）；生成图表后仍可通过「编辑数据」继续修改再生成；
- 动态图表标签页：可同时打开多张图，支持添加、删除、切换；
- 每个图表独立保存配色、标签、排序、标签位置和标题；
- 图表标题支持在预览画布内直接点击编辑；
- 每条引出线只有两段，从扇区连到折点，再水平连到标签。左右拖动折点可调整尾段长度，上下拖动时标签一起移动。支持撤销、重做和双击复位。
- 在「配色」中点击当前方案的色块即可编辑调色盘。按类别选色时可以只应用到当前图，也可以让同一调色盘记住该类别。取色器保留最近使用的 12 种颜色。
- 导出 PNG / SVG / PDF，支持透明背景和自定义文件名模板；
- 导出后自动打开所在文件夹；
- Material Design 3 控件 + 简笔风线稿视觉，使用手写感标题与线性按钮。

## 目录

```text
rose/    旧版 Python/Tkinter 玫瑰图应用（保留对照）
wpf/     WPF/.NET 10 主线应用、测试、性能与 QA 证据
```

- WPF 说明：[wpf/README.md](wpf/README.md)
- QA 截图与证据：[wpf/_qa/README.md](wpf/_qa/README.md)
- 示例数据：`project_test_data.xlsx`

## 构建与运行

前置：Windows 10/11 x64、.NET 10 SDK。

```powershell
cd wpf
.\build.ps1
.\run.ps1 --sample
```

只运行已构建版本：

```powershell
wpf\RoseChartStudio.App\bin\Release\net10.0-windows\RoseChartStudio.exe
```

测试：

```powershell
wpf\test.ps1
```

## 旧版 Python 应用

```powershell
cd rose
python -m venv .venv
.\.venv\Scripts\pip install -r requirements.txt
python app.py
```

## 已知限制

- 当前统计方式仅支持按行数计数（数值求和等聚合尚未实现）；
- 仅支持 `.xlsx/.xlsm`，不支持旧 `.xls`；
- PDF 中文字为矢量轮廓，不能选中/搜索；
- 打包发布（self-contained 单文件 exe）尚未作为正式流程；
- 旧版 Python 代码保留但不再是主线。

## 开发验证

WPF 测试 **180/180 通过**，图表拖拽性能记录于 `wpf/_qa/perf/wpf_perf.json`。

## License

本项目采用 **MIT License**，详见 [LICENSE](LICENSE)。第三方依赖（ClosedXML、MaterialDesignThemes、SkiaSharp 等）保留各自许可证。

