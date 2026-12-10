# RuntimeCanvasUi.cs

> 源码：`InFalsusChartExt/Bootstrap/RuntimeCanvasUi.cs`
> SHA256：`4051DE5C7E32F7BD48B6B0FB553399F3C4411CC5D75B39C4EB73948C41D1D856`
> 代码行数：275

## 回放计分与界面（2026-12-09）

提供 Autoplay 样式的屏幕覆盖 Canvas、面板、文字和按钮。回放使用共享的鼠标点击边沿和有效按钮矩形命中，优先读 Input System，读取不到点击时走既有 Input 兼容路径。

## 回放与设置输入（2026-12-10）

增加共享鼠标进行中查询，供模态回放在按下及松手完成后交回输入。
