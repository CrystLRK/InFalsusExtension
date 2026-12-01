# SkynoteHitEffectRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteHitEffectRuntime.cs`
> SHA256：`39C071797E5F517053995C51725E3FDB74EBDD970D20AD3C7CCC56CD07ED09E6`
> 代码行数：248

## 现行职责（2026-12-01）

F04：独立成功命中青蓝扩散与弱中心光，240ms/256自有池上限。

## 入口、数据流、所有权及生命周期

成功提交后TrySpawn，plan/代次/track/parent完整归属；旧plan不能绑定新owner。每effect独立时钟，暂停冻结。资源准备失败在该owner内负缓存；激活/展示异常退役，停用失败仍尝试销毁自有对象。Reset清所有资源、去重及负缓存。

## 性能、原生边界与测试映射

T05实际完整源运行：成功去重/容量/姿态/时钟/暂停/旧plan/资源失败负缓存与激活异常清理；共享193顶点144三角网格，warm Tick0托管分配仅算法证据，真实硬件待用户。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F04：独立成功命中240ms青蓝扩散环与弱中心光，自有池上限256。

## 入口、数据流、所有权及生命周期

同plan同代遇新owner先退役并锁住该旧plan/代次，直到新plan/代次发布；每个effect记录命中时钟，避免新命中被累计命中前帧间隔。暂停更新时钟但不增长Age，切谱Reset销毁自有资源。光效仅在记录和反馈已提交后触发；失败隔离。

## 性能、原生边界与测试映射

T05时钟/暂停/旧plan新owner/256超限/中心环网格/生命周期；共享193顶点144三角网格、Material和复用PropertyBlock，无动画帧临时分配。真实Unity/硬件由用户验收。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F04：独立成功命中青蓝扩散光效，有界自有池，不影响判定。

## 入口、数据流、所有权及生命周期

TrySpawn只由成功提交grade6调用，同plan/代次/track/parent实例管理；实际世界pose快照，240ms环形扩散渐隐；Tick按谱时钟推进、暂停冻结、倒退退役。256容量满复用最早视觉；失败有界提示，切谱Reset清理自有资源及去重集合。

## 性能、原生边界与测试映射

T05成功单发/队列失败无光效、256容量/超限、暂停/重进/重载、消失/异常隔离、原生普通音符不变。共享网格材质，动画只写Transform与复用PropertyBlock，无逐帧新分配；Unity/GPU实机待用户。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
