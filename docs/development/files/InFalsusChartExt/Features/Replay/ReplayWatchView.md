# ReplayWatchView.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayWatchView.cs`
> SHA256：`97E923B5D2DE850A69705424924E28AD0D1FCC16AE97AFEE5D017B4C6B9552D9`
> 代码行数：231

## 回放计分与界面（2026-12-09）

使用 Autoplay 同款 Canvas 工具构建观看退出按钮、临时提示和只读结算。界面按需建立，分数、连击与各类判定来自已录摘要，只有内容变化时写入文本。按同样的屏幕坐标规则接收点击，退场销毁 Canvas。

## 回放原生结果（2026-12-10）

观看期退出按钮及提示仍使用 Autoplay Canvas。结算画面现在由独立原生结算路径提供。

## 2026-12-10 回放定位与 SETCOLOR

持久回放画布复用 Autoplay 控件，实现退出、展开、定位、播放及毫秒时间标签。
## 回放控制栏与末尾停留（2026-12-10）

底部全宽时间轴和下排控件沿用 Autoplay RuntimeCanvasUi，右侧中点持有展开入口。播放切换、连续目标和五秒跳步交给观看会话。处理及完成提示仅在展开状态显示于下排，收起后用独立消息显示。
