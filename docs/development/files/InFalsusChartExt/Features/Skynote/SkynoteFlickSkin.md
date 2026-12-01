# SkynoteFlickSkin.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteFlickSkin.cs`
> SHA256：`2AB093FC874941AA34E8CB2231ADF31FC8BD39D48FA300FE3CB7296660720722`
> 代码行数：205

## 现行职责（2026-12-01 视觉退役与深色边框）

新增IsAlive只校验自有根/子对象/组件/材质存活，供Assigned与Pool复用前使用。Dispose逐步独立尝试隐藏、销毁根、释放共享网格引用和销毁自有材质，finally解除全部持有；保留首个失败并在全部清理尝试后上报，重复Dispose幂等。某原生销毁若真实失败仍报告，不宣称物理释放必然成功。构造/中心补偿/宽度计算/材质创建及TryPresentedPose保持。

## 测试、边界与恢复

当前生产源直接链接生命周期/资源故障夹具及原视觉回归；Unity/native边界模拟，不等同实机。只处理自有Skynote资源，原版模板/共享入口/判定/计分/音效/Shader和打击光效保持。常规不新增分配或绘制，退役按已有实例逐项执行；原生资源销毁若失败须有限报告，不承诺模拟替代实际资源验证。回退backups/skynote_lifecycle_border_20261201/implementation-before及80e530f完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 可见姿态锁定与亮度）

既有Mei皮肤不变，仅只读导出完成后的可见矩形中心与实例两级平面。

## 入口、数据流、状态与生命周期

Update在已有宽度切换时缓存_visibleCenter；TryPresentedPose读取实际root/backing局部变换并包含中心归零，不使用飞行公式或世界AABB作为期望。parent不符/资源失效返回false。

## 所有权、原生边界与性能

不改生成网格/材质颜色/高度；不每帧回读顶点。导出为值，数次Unity变换属性读；密谱开销和真实互操作待测试。测试真实可见中心、宽度、负缩放、非均匀缩放、中心标记与回池。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）

## 现行职责（2026-12-01）

F03：自有Skynote高度90%与精确原参考三角边长。

## 入口、数据流、所有权及生命周期

MeshKey保存未缩高原Flick上下界的double差作为ReferenceHeight，不用90%后float边界反推，避免浮点舍入使边长微变。原宽度端点/XYZ中心/朝向/材质alpha不变；共享Mesh键含参考高度。

## 性能、原生边界与测试映射

T04当前实际模板和多宽度共享引用/中心、90%bounds、原参考pitch；只宽度变化建网格，非每帧。原Flick资源完全保持。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F03：只将Skynote自有网格可见高度收为90%，原生Flick模板不改。

## 入口、数据流、所有权及生命周期

原生宽度端点流程不变，以原矩形中心±45%高建立MeshKey，几何传回原参考高度；完整XYZ中心归root及原朝向/材质/alpha保持。

## 性能、原生边界与测试映射

T04平面/3D及多宽度Transform中心、固定pitch/triangle、共享Mesh引用释放；仅宽度变化建网格，无逐帧新分配。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责

自有Mei三角皮肤的完整可见中心与资源生命周期。

## 入口、数据流、状态与生命周期

构造器只读真实Flick backing四顶点、材质及TRS，在自有根和backing建立Mesh/Material；Update随宽度求矩形上下/左右边界并切引用计数Mesh，再将backing完整TRS后的几何中心从自身位移扣除。故可见中心在root局部为0，任意root非零缩放/旋转后仍为root语句位置，平面与3D共用。

BuildMesh使用SkynoteSkinGeometry固定正三角边长与颜色；MeshKey/SharedMesh缓存不可变几何，ReleaseMesh在最后引用释放时销毁，Dispose清自有对象与材质。Update在宽度不变时仅更新alpha；原模板/共享材质/原网格不改。不挪判定面、root或运动轨迹。旧“只补X且保留原Y/Z锚点”是历史，不能作为现行合同。

## 原生与隔离边界

只借用已核Flick prefab资源，不调用原生Flick Start/判定、不改原生池。Bounds来自自有renderer；外观高度/长宽/固定三角边长与朝向保持。对象/自有Material为Skin所有，Mesh按键共享引用计数，离谱Dispose。

## 性能与验证映射

中心/资源/菜单233检查，真实资源数值和独立System.Numerics矩阵覆盖宽度反复变化、旋转与非均匀/负缩放、XYZ中心、模板原像与交换失败资源释放。Unity API模拟，实际画面与遮挡仍待用户。

本轮仅开发候选，尚未Git或部署；前像backups/skynote_record_center_warp_20261130。

## 历史说明（与上述冲突时以上述为准）

## 当前职责与入口（四项修复）

自有Mei三角皮肤；按完整backing/root TRS使最终边框中点对齐root父坐标X，保留原面高度/深度。

入口：构造器、Update、BuildMesh、ReleaseMesh、Dispose。

## 状态、所有权和性能

宽度变化才切不可变Mesh并更新补偿；同尺寸引用计数；原Flick资源只读；Mesh绑定失败退还新引用。

## 原生与测试边界

F01/T01-T02、T12；真实TRS/资源交换与菜单233检查。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 当前职责、数据流与所有权

只读当前Flick模板的长/短编码纹理、克隆网格和材质，在自有GameObject内完整复制准备、左右顶点宽度变形、0.49切换、Scale/Opacity与资源释放。原纹理是shader通道掩码，保留其尺寸/UV编码不作为普通RGBA拉伸；自有青白无方向几何替代箭头层，原模板、共享材质/纹理和原生池不写。没有原生Flick组件/Start或判定回调。宽度未变不重建网格；仅可见池所有者创建，切谱销毁自有mesh/material，借用纹理不销毁。

## 证据和验证

当前原生_n/_N全文及实际模板材质/网格见output/analysis/skynote_exact50_visual_tap_20261129和统一候选flick-materials.json；新增运行体待双构建/宽度数值对照及后续实机，不能凭静态编译宣称画面通过。imagegen预览因画布不保真未入生产，实际使用原编码图和独立中性层改制。回退901daede及before完整源码包。

## 2026-11-30 本轮变更

接入v5独立固定格距正三角网格与Mei青蓝/白色中心标记。沿当前Flick真实四顶点的上下沿、宽度端点计算和完整Transform，游戏内高度同Flick；自有Sprite材质与Mesh显式释放，不改原版mask/材质/Prefab。宽度不变仅更新透明度；数学/真实材质核验与双构建待执行，实际画面待用户。

## 2026-11-30 本轮变更

提供自有renderer bounds供完整3D可见性阶段消费，renderer与Object同生命周期，释放清引用，不读取或影响原版对象。无每帧新分配，待视觉边界回归。

## 2026-11-30 本轮变更

性能自查：同尺寸独立Skynote共享不可变Mesh并按几何键引用计数，宽度变化仅切换，最后引用释放即Destroy并移除缓存；曲谱reset逐Skin Dispose后无跨谱缓存。几何变化不改共享Mesh，原版模板/材质不变，避免同屏等宽音符逐个重复三角裁切。透明度仍独立Material，不引入逐帧网格分配；待共享/切宽/重进生命周期离线夹具。

## 2026-11-30 本轮变更

资源生命周期复核补齐MeshFilter绑定异常：新引用先尝试绑定，失败立即退还新引用，原持有引用不丢失，避免异常后缓存泄漏。只修自有资源交换事务，不影响原版或正常绘制；待故障注入验证。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。

## 2026-11-30 四项修复实施

F01：按真实backing与root完整TRS计算可见矩形中心，仅沿父坐标X补偿自有子层；保留原高度/深度/朝向。宽度变化才更新，不写共享模板，池切宽不累积偏移。

## 2026-11-30 当前记录池、完整中心与积分空间修订

现行合同：Update按宽度计算最终可见矩形中心，经过backing完整TRS求得root局部中心，令自有backing位移减去该中心；root的任意非零缩放/旋转后可见中心仍为root原点。平面/3D共用，不修改root语句坐标、轨迹、判定面或原Flick模板。旧“只补X、保留原Y/Z锚点”已被用户新要求替代；外观高度/网格尺寸/三角边长/透明度、引用计数与释放合同保持。仅宽度变化时重算中心，无新增逐帧分配。
