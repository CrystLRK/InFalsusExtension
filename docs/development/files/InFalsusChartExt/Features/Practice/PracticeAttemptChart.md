# PracticeAttemptChart.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeAttemptChart.cs`
> SHA256：`C16E9A551252287B55A30226A0B2B54469423D043A5156A62B5CF83DAF23F137`
> 代码行数：57

## 职责与入口

练习数据源的 PrepareAttempt 为本次定位实例化私有谱面。原生音符从同代已验证的 128 字节值列读取，NOINPUT 和 NOCLIP 从既有 VisualChart 分区读取。按作者 Hold 头部做准入，定位前和区间右端及之后开始的 Hold 不返回。头部等于本次定位点保留。独立判定记录和绘制消费者须用同一准入入口，因判定身体点可能晚于定位点，不能按单点可见时间决定源 Hold 是否参加。这里只提供过滤过的读口和原 AUDIOOFFSET，尚未接独立判定生成器与真正画面。

维持已编译行索引、值及视觉描述的身份，不改谱面、原生数组、临时分组或原始事件。原生数量和视觉数量是原批索引上界，TryGet 返回 false 可以表示该位置的 Hold 被排除。单次查询为常数成本、无数组拷贝、无状态发布。尝试切换后原独立视图随使用者释放，普通游戏不经过这条数据路径。
