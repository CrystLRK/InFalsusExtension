# PracticeOfficialSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialSelection.cs`
> SHA256：0405B0580F480A6B8C1A581A671F33AA984BBE4AC4DC3F100D4B52B975FE1F73D
> 代码行数：93

仅在匹配 GameAssembly 和 metadata 的当前原版、实际选曲输入栈顶、非自制曲、真实四槽且原 _sN 允许播放时提供练习。令牌绑定选曲实例、场景、曲 ID、BaseName 和槽，读前后重认身份。过期则放弃并释放未移交的私有读取结果。
