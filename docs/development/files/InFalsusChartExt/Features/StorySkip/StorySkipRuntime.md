# StorySkipRuntime.cs

> 源码：`InFalsusChartExt/Features/StorySkip/StorySkipRuntime.cs`
> SHA256：`0335E1BB16E47C26A9C187D90AC5F3A346497689E2BD8D75D7D72667F625CDBC`
> 代码行数：286

## 2026-12-17 Steam 1.5 首轮

旧剧情界面扩展未在 LayerCanvas 开放，不接管原版剧情控制。

## 2026-12-17 曲目列表、场景身份与失败提示

1.5 未启用的旧入口同时排除无消费方的标志或回调清空，不创建新界面或注册输入。旧模板保留原始字段和清理。

## 2026-12-17 1.5 包内列表、界面与加载页

在原生展开菜单保留未读和视频跳过。按 LayerCanvas 双按钮确认，再等同一剧情、视频和接收者恢复才执行。选项、取消、超时、自然结束均撤销。
