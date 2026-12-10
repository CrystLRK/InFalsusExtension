# SkynoteVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/Skynote/SkynoteVisualRuntime.cs`
> SHA256：`DCC809E9BEF1B32A8850202E86E4933FCA10025EF9052EC2DB84E64263312114`
> 代码行数：261

## 现行职责（2026-12-01 视觉退役与深色边框）

沿定稿实施失效plan完整退役、Assigned/Pool存活检查、异常逐项清理与同owner失败锁存。独立检查补齐回池事务：从Assigned移除后若隐藏/入池失败，局部先Retire再上抛到自有catch，不能让已摘除实例漏出清理集合；两类日志计数到5停止递增，无计数溢出。常规视觉/光效/原版保持，无新增正常帧分配。

## 测试、边界与恢复

当前生产源直接链接生命周期/资源故障夹具及原视觉回归；Unity/native边界模拟，不等同实机。只处理自有Skynote资源，原版模板/共享入口/判定/计分/音效/Shader和打击光效保持。常规不新增分配或绘制，退役按已有实例逐项执行；原生资源销毁若失败须有限报告，不承诺模拟替代实际资源验证。回退backups/skynote_lifecycle_border_20261201/implementation-before及80e530f完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 视觉退役与深色边框）

Tick将失效plan分支纳入自有try并以finally完整退役皮肤/池；CurrentPlan/未就绪/空谱无条件访问旧对象的缺口关闭。Assigned及Pool复用前检查自有Skin完整存活，已毁条目清理移除并可重新创建；回池前也核存活。主catch只释放实例不清owner身份或_failed锁存，下一有效owner/代次才Prepare，已提交光效先Tick不受皮肤失败阻断。Retire逐个隔离清理异常，ReleaseVisuals及Reset用finally清集合/身份，主错与清理错各最多5条英文报告，日志失败也不逃出原生回调。普通窗口扫描/位姿/显隐/记录判定保持，常规只常数存活检查，无新帧分配。

## 测试、边界与恢复

当前生产源直接链接生命周期/资源故障夹具及原视觉回归；Unity/native边界模拟，不等同实机。只处理自有Skynote资源，原版模板/共享入口/判定/计分/音效/Shader和打击光效保持。常规不新增分配或绘制，退役按已有实例逐项执行；原生资源销毁若失败须有限报告，不承诺模拟替代实际资源验证。回退backups/skynote_lifecycle_border_20261201/implementation-before及80e530f完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 可见姿态锁定与亮度）

现有音符呈现不变，在完成显示/可见性判断后发布实例几何数值快照。

## 入口、数据流、状态与生命周期

每Visual保存Pose，只有完整pass提交_completedPass后可查询；TryGetPresentedPose核plan/谱代/source/native身份、Track/parent实例和时钟；回池失活/异常/owner改变使快照失效。效果入口仍先运行，不受皮肤失败封死。

## 所有权、原生边界与性能

不新增全谱姿态历史；快照随现有Visual分配，发布读实例局部变换，不读Mesh顶点。覆盖同帧/隔帧、早晚输入、无可见姿态、部分失败、复用/重进/暂停和实际alterego。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）

## 现行职责（2026-12-01 三角光效同步）

Skynote网格与命中光效共用本次Track视觉frame。

## 数据流、所有权及生命周期

TrackMove/SceneControl已由原调用者刷新；只捕获一次frame，先调用独立光效Tick，再执行皮肤状态；皮肤失败不阻断效果，失效plan清光效。

## 性能、边界与测试映射

S01共享frame与两种先后；L01隐藏/皮肤失败/换谱；当前网格几何和既有运动公式不变。

仅自有Skynote视觉，不改变原生正常音符/计分/材质/对象池。实机待用户验收，离线模拟与双构建不替代实机。修改前像backups/skynote_triangle_sync_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F04：保持既有Skynote网格运行体，位置公式提取至SkynoteVisualPose并驱动独立命中光效Tick。

## 入口、数据流、所有权及生命周期

光效先按当前plan/owner核验，原网格显隐/noinput/noclip/hidegroup与池仍独立；网格和光效使用同一LocalPosition公式，不缓存命中记录或回写原生状态。

## 性能、原生边界与测试映射

T04/T05位姿等价、hidegroup命中反馈、平面/3D运动与切谱；只额外推进最多256光效，网格可见范围和原生pool保持。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 当前职责与入口（四项修复）

root横向直接使用作者Center；只有同代同源已ready的Skynote编译才绘制。

入口：Tick、Prepare、ResetForChartSwitch；SkynoteRuntime.IsVisualCurrent。

## 状态、所有权和性能

保留独立组时钟/3D接近偏移/高度与原可见性；中心补偿在Skin；不改变判定范围。foreign时停旧自有显示，切谱回收。

## 原生与测试边界

F01/F02/T01-T06；233几何/菜单检查，实际画面待用户。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 当前职责、数据流与所有权

仍按自有组时钟二分可见窗口、池化和hide/noinput/noclip处理；替换固定0.16高度整图Quad为SkynoteFlickSkin。位置使用右模板对应边缘锚点，最终范围居于作者中心，根缩放与层级沿模板基准，宽度由独立_N变形处理。普通输入/判定/组运动不改；切谱统一Dispose每个皮肤所有者。

## 证据和验证

当前原生_n/_N全文及实际模板材质/网格见output/analysis/skynote_exact50_visual_tap_20261129和统一候选flick-materials.json；新增运行体待双构建/宽度数值对照及后续实机，不能凭静态编译宣称画面通过。imagegen预览因画布不保真未入生产，实际使用原编码图和独立中性层改制。回退901daede及before完整源码包。

## 2026-11-30 本轮变更

完整复制现有独立3D Flick的高度映射与X后Y轨迹偏移旋转，范围仅Skynote；高度NaN使用天空平面，所有组角度按原0.1度。现有signed积分/池/消失/alpha保持，判定无需纵向，无遮挡/原版Hook。待正负速/高度/角度/复用验证。

## 2026-11-30 本轮变更

补齐现有完整3D Flick流程末尾的renderer bounds可见性检查，只作用有高度的Skynote；按真实mesh bounds检查而非扩隐藏范围，无判定改动。屏幕外目标当帧隐藏，下帧仍可恢复，池与正负速扫描不变；待源码/几何/生命周期回归与实机。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。

## 2026-11-30 四项修复实施

F01：root横向落点直接使用作者Center，半宽不再参与位置；完整皮肤补偿由Skin完成，原组角度/高度/变速/可见性不变。

## 2026-11-30 四项修复实施

F02：渲染仅消费同代、同源、已就绪编译；异谱/预备编译时先停自有显示，避免旧视觉借新局track；仅遍历已有活动实例，不扫描全谱。F01中心修正保持。

先沿原 author 时钟的可见窗口，再以逻辑组号在有候选的组采样 GroupAlphaAt。仅将原 fade × 因子传给自有 Sprite 皮肤，因子 1 直接传原值。在现有 Sprites/Default 的单 pass 由 shader 对 RGB 预乘最终 a，ZWrite Off。透明不改变对象存活、hidegroup 分流、判定光效或姿态记录；复用在激活前用当前谱值重写。新增每活跃组一次纯查询，无新材质、渲染提交、每帧分配或 native Hook。

## 2026-12-10 回放定位与 SETCOLOR

预览替换当前天空点对象的展示，原组定义和实例池仍归所属回放。
