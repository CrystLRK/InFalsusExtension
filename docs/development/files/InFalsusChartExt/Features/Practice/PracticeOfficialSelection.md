# PracticeOfficialSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialSelection.cs`
> SHA256：03A3325AE9A3EF0863C02E4255C8C66C60A0CB5C7EFFE92687AA4CED7098BFBA6
> 代码行数：92

仅在匹配 GameAssembly 和 metadata 的当前原版、实际选曲输入栈顶、非自制曲、真实四槽且原 _sN 允许播放时提供练习。令牌绑定选曲实例、场景、曲 ID、BaseName 和槽，读前后重认身份。过期则放弃并释放未移交的私有读取结果。
