# StorySkipMenu.cs

> 源码：`InFalsusChartExt/Features/StorySkip/StorySkipMenu.cs`
> SHA256：`5DAEA0E5657683D135CEBAF6E1CF11A6F78F973FDC8FCD0566326F4EB502177C`
> 代码行数：345

## 2026-12-17 Steam 1.5 首轮

旧剧情界面扩展未在 LayerCanvas 开放，不接管原版剧情控制。

## 2026-12-17 1.5 包内列表、界面与加载页

在原生展开菜单保留未读和视频跳过。按 LayerCanvas 双按钮确认，再等同一剧情、视频和接收者恢复才执行。选项、取消、超时、自然结束均撤销。

## 2026-12-18 判定字和界面输入

Register 只给自有剧情及视频按钮副本设置消费和悬停标记。释放时检查发送者和焦点，Tick 再核按钮可见与原生确认窗，退场清队列。剧情原控件和进度不改。
