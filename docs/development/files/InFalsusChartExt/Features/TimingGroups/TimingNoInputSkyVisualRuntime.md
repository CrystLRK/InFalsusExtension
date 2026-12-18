# TimingNoInputSkyVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/TimingNoInputSkyVisualRuntime.cs`
> SHA256：`6A72892849DC17402AA6408C40F1893AE3DD5531EF0C15B212B99DC00B2DE2B2`
> 代码行数：1195

## 2026-12-02 持续数学与编辑链修订

noinput/noclip Sky仅自有实例迁移至OwnedSkyContinuousMesh，完整配色/首尾/阴影与括号阶段保留。加载时路径按全段W极值建立区间索引，净零/反向可见，不再端点拒绝或改原生mesh；noinput按authored消费和结束，noclip整条保留并按原后方距离窗口退出。旧负长MirrorArea与缓存字段写入及其诊断退役。路径按谱代、mesh按Entry，切谱统一清理；当前仍需生命周期/几何/双构建检查，不宣称实机通过。

## 2026-12-06 自有 SkyArea 尾缘修订

UpdateEntry 仅给独立 BandMesh 传入有符号尾缘资格，ShadowMesh 沿原布局。目标实际负向区间与端点窗口由 OwnedSkyContinuousMesh 检查。同一条已编译的普通负速天空与作者 NOINPUT/NOCLIP 沿各自原裁切、资源、范围和退役条件。BuildRanges 的首尾连接/范围、括号、隐藏和时钟保持。测试映射为 Acid God 原作正反例、两类视觉生命周期、暂停恢复和换代。

组角度只进入自有带/地影的几何提交。现有头根和每个作者采样深度沿同一轨道飞行轴，带本体用完整轴，地影使用它在原地平面的投影，方括号沿已移位的原本体头根。保持既有分组、合并、裁切、过线、UV、signed mode 及判定；所附 Mesh 仍属原实例。无角度时沿原根与顶点赋值。仅带角度实例在原几何更新上多算轴/法线及逐截面平移，未新增 Mesh 或材质；实机帧耗与像素待验。

## 2026-12-08 分组透明度

纯视觉 SkyArea 从显式目标组单独取同次 Alpha。颜色、原飞行与括号形状照常更新，本体与地影、括号共同淡化。没有可用通道时保持原可见样式，零值抑制自有提交。退场随现有 Entry 释放。

## 2026-12-10 回放定位与 SETCOLOR

独立天空使用新的颜色样式，预览期间只归还实际可见的天区、括号和影子。

## 2026-12-12 练习预览与继续原局

CapturePreviewRanges 用 BuildRanges 构造单独的全谱连接、分组速度与边界数据。PreviewSky 持有独立场景对象，沿游玩 TryGetGroupMotion、UpdateEntry、UpdateBrackets、ApplyOpacity 并在 Dispose 释放，无判定访问。检查 noinput 过线及过尾、noclip 保形、隐藏和透明度。正常游玩保留原索引与实例集合。

## 2026-12-12 练习预览和预设输入

PreviewSky 按本帧实际可见性显示本体和地影，只有状态变化时才调用 SetActive。保留原括号、组透明度与独立长段更新。

## 2026-12-13 启动立绘、时间组和连续渲染

NOINPUT 和预览投影可空，保留本体和透明度。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0022`, `IfceRef0369`, `IfceRef0371`, `IfceRef0372`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-18 镜像、头部方括号与面板输入

BuildRanges 以本局独立负速登记、成员、组和起尾时间识别可判定天区。RangeInfo.IsHead 与几何 IsFirst 分开，装饰只按同类同时间组查相邻。Tick 和 PreviewSky 传递 JudgedSky，UpdateBrackets 对可判定目标取视觉距离绝对值，沿用 5 ms 和最大可见距离。装饰保留隐藏设置与界内检查。沿用原节点池及销毁时机，额外查找限建表，逐帧仅判断距离。验证跨组、折返、装饰开关、预览和回收。

## 2026-12-18 rc2 独立天空区显示

本节更新此前显示流程。BuildRanges保留所有连接和ById，真实装饰原始时长不足2毫秒时SkipDrawing排除显示索引。保留可判定独立条带。Tick在CollectActiveRanges按组时钟、两侧实际窗口查询，Path.Intersects终筛后先退还离窗对象。TrackView一次读取轨道宽度、比例、位置与旋转，GroupView复用方向和透明度，PresentSky按首尾W及当前时间计算，直接使用描述符头宽，不再写临时原生记录。PreviewSky使用同一PresentSky。UpdateBrackets以谱面时刻限制可判定和noinput头部，noclip穿线不变。游玩按1到64段、透明度、寿命、投影分配闲置桶，总限512，活动不封顶。Retire停用并清理，Rent重绑，异常销毁，单个网格释放报错限量记录并继续清理；DestroyAll同时释放活动和闲置，Track或代切换、退出统一回收。覆盖折返、倒拖、同组连接、负速头、重入、预览隔离、超限、材质重置与离窗。无计分或原生池修改。

## 2026-12-18 免判组首方括号

DecorationHeads.Include 按寿命、时间组和低32位作者组取起时、尾时、VisualId 最小者，早于 SkipDrawing 和窗口过滤。BuildRanges 的原几何边仍可否决首条，Owns 不让后段递补，不改 IsFirst/Last。BeforeSlice 在裁前排除可判定负速成员，保存完整首条与可能衔接的已裁尾段。Owns 对裁掉的尾端按同组镜像、交叠、2 ms 和视觉排序复核。按实例建表，整谱每组一项，裁切额外存边界尾；不加每帧遍历。正常和回放共用。核对同刻、跨组、负速、隐藏、越界、裁首、跨边界和倒拖。
