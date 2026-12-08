# ReplayPrivateChartWatch.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPrivateChartWatch.cs`
> SHA256：`EDB0CE04331C7EB728BDBC92849370CD91F160D85B679C4E944E3FC5748A751C`
> 代码行数：317

F8 本地回放选择条目后，捕获实际选曲栈顶的自制曲难度。文件后台比对冻结谱、当前构建规则、玩法参数和输入行，成功后向 PracticeRuntime 申请独立访问。私有访问准备全段原速 Tap/Hold、FMOD、画面和输入令牌；每个记录相位在私有谱时推进，按键沿、持续与释放分别送入拥有者。播放到达音频时钟范围尾且游标耗尽才显示结束。退出归还选曲控制，不创建正式场景或成绩。当前只接连续地面流，需源端明确提供 GroundParameters 合同及同代版本。包含其他判定类型、重锚或时钟越界时拒绝。
