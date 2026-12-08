# PracticeSelectionLease.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSelectionLease.cs`
> SHA256：`00B527B7E4AD5434B2A5F7EA146C9C221D27C1E977146112356DBBF464E6F961`
> 代码行数：143

选曲输入栈首部必须是同一活动 SongSelectScene。只创建独占 UIModalStandalone 实例，借其 Take/Release 合同。禁用事件标记仅写自有实例，旧选择页对象保持。通过控制器、声道和实际 Sound 三重身份暂停与恢复现有选曲试听。关闭失败返回、源场景退役、输入换主均释放自有句柄。

试听读取使用与练习音频相同的安装模块 fmodstudio.dll。
