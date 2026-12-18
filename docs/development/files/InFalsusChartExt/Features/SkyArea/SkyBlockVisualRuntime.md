# SkyBlockVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyBlockVisualRuntime.cs`
> SHA256：`7F4E99199E39AB51BC955E284972B030D53819A010EEADF680DBFD175A563624`
> 代码行数：1557

## 2026-12-02 持续数学与编辑链修订

自有SkyBlock每谱构建ContinuousVisualPath缓存及全段W极值窗口，正常成功消费按authored时间和原判定状态，Miss/Bomb保留规则不变。自有Band/Shadow各自拥有OwnedSkyContinuousMesh，替换旧_KZ调用而不触碰普通原生对象；池重用重新绑定路径，切谱/销毁先释放Mesh。TryGetVisualTiming允许有符号/净零积分，不再回退或交换端点。发光横向范围改用authored形状进度与判定状态，不改判定/计分/记录。测试映射：Echoes四段、折返/停速、成功/未接中/Bomb、首尾相接、hidegroup和暂停/回拖/重试；当前接线待专项/双构建。

## 2026-12-06 自有普通 SkyBlock 尾缘修订

UpdateEntry/UpdateOwnedMesh 仅给 SkyBlockMode.Normal 的 BandMesh 传入有符号末端资格。BombArea 与 ShadowMesh 沿原路径。正常成功消费、未接中保留整条、IsFirst/IsLast 和 GetRenderRange 均作为原输入传给自己的网格。测试映射为普通块真接缝、非目标负对照、切谱前释放材质和路径。

组角度只进入自有带/地影的几何提交。现有头根和每个作者采样深度沿同一轨道飞行轴，带本体用完整轴，地影使用它在原地平面的投影，方括号沿已移位的原本体头根。保持既有分组、合并、裁切、过线、UV、signed mode 及判定；所附 Mesh 仍属原实例。无角度时沿原根与顶点赋值。仅带角度实例在原几何更新上多算轴/法线及逐截面平移，未新增 Mesh 或材质；实机帧耗与像素待验。

## 2026-12-08 非主组普通非尾段连续透明度

`TrackTickPatch` 驱动的 `Tick` 消费 `SkyBlockPlan.VisualMembers`，`UpdateEntry` 在普通非主组且有显式 Alpha 目标的自有 Entry 上按 `rawNowMs` 采样一次 `GroupAlphaAt(member.TimingGroup, rawNowMs)`。本体透明度从该时间组单独取得，在已着色的片元输出处生效。已成功绑定 signed 的本体详见网格文档。地影的 `Unlit/StenciledUnlitSprite` 队列 3006 消费 `_Color.a`，括号的透明 `Universal Render Pipeline/Unlit` 队列 3012 消费 `_BaseColor.a`。两类都在原自有材料的基准 A 上乘一次，不累乘上帧值。附层由 SkyAreaOpacity 持有，只写已登记的独占单材质槽。原括号可见条件保持，目标只为当前应出现的括号在本体提交前做惰性准备，无括号时不要求两个槽。

无 signed 输出或未知附层合同的分数值沿中性材质，已发生的附层应用失败同帧尝试恢复到 1。持续写入或恢复失败仍待覆盖。沿基线的完全透明输出根处理零值，包括 fallback 和独占深度，实际分数值由材质混合。复用 Entry 会重新采样，归一恢复各基础色。出窗和换代沿现有池及销毁条件回收。范围限已具备签名路径资格的自有普通非尾段，尾段、原生判定和主组没有新增入口。

发光/无光 SETCOLOR、无 SETCOLOR、按原条件显示的地影和两个括号，共用同一当前组因子。运行期开销为一次时间线采样和固定三个附层槽，稳定值减少写入，无新绘制或整谱扫描。已有同代证据支持 RGB。含 Alpha 附件的目标 A、真实第 400 事件附件以及持久材质异常仍需交接。本轮未运行校验、构建或测试。

## 2026-12-08 分组透明度

已由扩展绘制的普通目标组成员，默认或有符号本体准备好后，使用同次作者谱时的 Alpha 更新本体、地影和当时可见括号。原连接、裁切、退役和判定沿既有入口。全透明只关闭该自有对象的提交。

## 2026-12-10 回放定位与 SETCOLOR

颜色样式由作者数据驱动，拖动时归还当前激活的天空段，保留曲内索引。

## 2026-12-13 启动立绘、时间组和连续渲染

无影组不创建或更新投影，alpha 仅检查主体，保留判定与颜色。

## 2026-12-14 性能优化收尾

AcquireEntry 从普通或透明度池取回独立本体后清除上一成员的材质写入缓存。原生池、判定和生成窗口不变。验证相同几何的连续成员和跨色复用。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0012`, `IfceRef0021`, `IfceRef0022`, `IfceRef0024`, `IfceRef0028`, `IfceRef0222`, `IfceRef0223`, `IfceRef0369`, `IfceRef0370`, `IfceRef0371`, `IfceRef0372`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-18 镜像、头部方括号与面板输入

UpdateEntry 通过当前图表 HasBracket 查询时间组内的头部资格，仍应用原 5 ms 及预卷限制。原网格首尾及范围、判定、着色和退场不变。无新原生访问。验证同组断开、跨组同号、重试与退出。
