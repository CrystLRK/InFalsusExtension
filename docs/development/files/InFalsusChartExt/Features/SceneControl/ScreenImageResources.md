# ScreenImageResources.cs

> 源码：`InFalsusChartExt/Features/SceneControl/ScreenImageResources.cs`
> SHA256：`50FD9B51216D669B70622539DDC08C674BAED6C2A5CB7498AA23E1DCCD62DF46`
> 代码行数：281

## 2026-12-17 曲目列表、场景身份与失败提示

新模板 Tick 渲染自制启动失败与 SCREEN 不可用提示。两条消息分别管理，后者最多排队八次，重试、卸载或原持有者释放时清理，旧版沿用原显示入口。测试无重复 GUI 异常、超时撤销及切场。
