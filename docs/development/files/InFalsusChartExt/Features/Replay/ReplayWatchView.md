# ReplayWatchView.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayWatchView.cs`
> SHA256：`5465DCCD03215144DF43930DE64A5F2B796146B95D10B50CFFAE864910755CFE`
> 代码行数：184

## 回放计分与界面（2026-12-09）

使用 Autoplay 同款 Canvas 工具构建观看退出按钮、临时提示和只读结算。界面按需建立，分数、连击与各类判定来自已录摘要，只有内容变化时写入文本。按同样的屏幕坐标规则接收点击，退场销毁 Canvas。

## 回放原生结果（2026-12-10）

观看期退出按钮及提示仍使用 Autoplay Canvas。结算画面现在由独立原生结算路径提供。

## 2026-12-10 回放定位与 SETCOLOR

持久回放画布复用 Autoplay 控件，实现退出、展开、定位、播放及毫秒时间标签。
