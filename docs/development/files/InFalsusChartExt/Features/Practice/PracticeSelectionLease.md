# PracticeSelectionLease.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSelectionLease.cs`
> SHA256：`44B384D110866208C57D7EE401E3C40A7B2B3AD6A39D11288F420E049F23D521`
> 代码行数：143

选曲输入栈首部必须是同一活动 SongSelectScene。只创建独占 UIModalStandalone 实例，借其 Take/Release 合同。禁用事件标记仅写自有实例，旧选择页对象保持。通过控制器、声道和实际 Sound 三重身份暂停与恢复现有选曲试听。关闭失败返回、源场景退役、输入换主均释放自有句柄。

试听读取使用与练习音频相同的安装模块 fmodstudio.dll。
