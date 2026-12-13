# TimingGroupVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/TimingGroupVisualRuntime.cs`
> SHA256：`BAB25617982DCCEB0D0C707311470835CD6A1CCF27472FA495C674CD09B747BA`
> 代码行数：766

## 当前职责与入口（四项修复）

自有组Tap分别复制单宽、宽幅、左右侧四模板，创建/ApplyFlip均按lane/width选型，移除首个活体模板捕获。

入口：PrepareTapTemplates、BuildTemplate、TemplateKind、TemplateFor、CreateEntry、ApplyFlip、Tick、DestroyTemplates。

## 状态、所有权和性能

track/谱代改变释放自有模板/材质/entry；类别变化重建；每类准备失败限一次并负缓存。普通空路径不分配，原组运动/alpha/判定不变。

## 原生与测试边界

F04/T09-T12；完整生产运行体105检查（Unity模拟）。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F04：独立单宽/宽幅/左右侧四模板；创建和ApplyFlip同按lane/width选型；取消首个活体捕获；track或谱代切换释放全部自有资源，entry模板类别变化重建。原组运动/alpha/类型恢复事务保持，原生Tap池不改。

## 2026-11-30 四项修复实施

F04自查：模板准备只在确有扩展组目标时触发，不为普通官谱空列表创建模板，原版普通路径零新增对象。

## 2026-11-30 四项修复实施

F04失败边界自查：每track四类模板失败分别负缓存并必要提示一次，失败不按帧反复Instantiate；缺宽幅模板仍不会以单宽顶替或隐藏原生目标，切谱/换track可重新准备。

具名组 Tap 的已有克隆在姿态提交中按 TGA 改变有符号飞行分量。中心及两侧分别使用现有原点，保留已有分组速度、近端裁切、朝向、材质和对象池生命周期。只改 Mod 克隆的最终平移。

Extension 1.0.0：普通时间组 Tap 仍沿已有独立绘制对象提交。中央、左轨、右轨共用 OwnedTapAlpha 处理自有 Tap 材质，同一时间组值同时作用到本体和侧轨的两片引导。仅绑定显式 Alpha 目标，原判定入口和原生池没有新增分流。

## 2026-12-10 回放定位与 SETCOLOR

交给独立预览时隐藏当前自绘组内 Tap，下一正常回放帧再次发布。

## 2026-12-13 HUD、自由地键和自动游玩

跳过已有独立视觉 ID 的重复外观，时间组和判定继续由既有路径负责。
