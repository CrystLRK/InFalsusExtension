# PracticeOfficialSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialSelection.cs`
> SHA256：`9651C5F8598F83FD8167D075398B22FCD1EBEEE0E27E5A1AD778215D52C81640`
> 代码行数：90

仅在匹配 GameAssembly 和 metadata 的当前原版、实际选曲输入栈顶、非自制曲、真实四槽且原 _sN 允许播放时提供练习。令牌绑定选曲实例、场景、曲 ID、BaseName 和槽，读前后重认身份。过期则放弃并释放未移交的私有读取结果。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `PracticeOfficialSelection`。仅决定是否允许读取官谱选曲，槽位与自制曲目排除规则不变。
