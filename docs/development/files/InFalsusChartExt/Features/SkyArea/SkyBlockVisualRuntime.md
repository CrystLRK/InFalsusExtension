# SkyBlockVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyBlockVisualRuntime.cs`
> SHA256：`9DC4CC6C1BAB10D76F66E92905E7EBC907BA3960E28A81C1DC9B92CEF59AF7BC`
> 代码行数：1445


## 2026-12-02 持续数学与编辑链修订

自有SkyBlock每谱构建ContinuousVisualPath缓存及全段W极值窗口，正常成功消费按authored时间和原判定状态，Miss/Bomb保留规则不变。自有Band/Shadow各自拥有OwnedSkyContinuousMesh，替换旧_KZ调用而不触碰普通原生对象；池重用重新绑定路径，切谱/销毁先释放Mesh。TryGetVisualTiming允许有符号/净零积分，不再回退或交换端点。发光横向范围改用authored形状进度与判定状态，不改判定/计分/记录。测试映射：Echoes四段、折返/停速、成功/未接中/Bomb、首尾相接、hidegroup和暂停/回拖/重试；当前接线待专项/双构建。
