# SkynoteHitEffectRuntime.cs

> 源码：`InFalsusChartExt/Features/Skynote/SkynoteHitEffectRuntime.cs`
> SHA256：`E6A99B77144CD68F055F2A89FFE41404E457BFD3633AFAE4BEF29696A7BA7310`
> 代码行数：328

## 现行职责（2026-12-01 直接材质Shader引用）

仅在现有EnsureResources两处调用中传当前Track.flickRightNotePrefab作为明确资源来源；原Request/Owns/Spawn/判定截面/父级/几何/暂停/池与事务保持。Present沿原age设置独立PropertyBlock后调用一次受限非零提交取证；从实际已激活自有Renderer记录，而非资源ready假称GPU绘制。原shader失败仍只保留内区/限频失败提示，Reset成对释放；既有240ms/256上限/2ms共享帧及暖态零分配目标保持。

## 所有权、性能与测试

只读当前Flick模板字段，不改原版组件或材质；Geometry/定位/判定/计分/音效不变。至多16来源检查一次、每owner成功取证最多2条，验证后移除成功取证、保留失败提示；共享有限资源和双层owner清理保持。对应实际生产源码链接检查/Find空负对照/原材质不变/来源隔离/原几何位置回归/双构建；Unity原生与GPU仍待用户。回退本轮implementation-before及完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 Shader加法外圈快亮慢灭）

保持已通过TryAtJudgment/owner/代次/父级/判定事务入口。Effect新增同plane局部原点的外圈MeshRenderer/Filter及独立MaterialPropertyBlock，与透明内区同龄/同池/同暂停；Present只给该对象写_BaseColor alpha=HaloIntensity(age)，不写共享材质。两层共享mesh只初始化一次，原256活动上限/2ms选帧/240ms保持；外圈资源失败记录明确限频提示但仍保留内区，不影响判定。部分Create失败销毁子树，renderer/parent失效成对退役，Reset先清对象/Block引用再清两层资源；实际GPU与批次性能仍待用户。

## 隔离与验证

仅自有成功Skynote反馈，判定截面/3D作者高度/输入/计分/音效/皮肤保持；不改原版Shader资产/材质/相机。资源有限共享，Unity/GPU实机仍待用户，不以模拟代替。修改前像backups/skynote_additive_halo_20261201/implementation-before。测试映射为本轮实际源码双层/Shader合同/年龄/池/清理/1296位置回归、双构建和范围外IL。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 竖直判定截面与四倍柔光）

Request成功事件改为只调用TryAtJudgment并绑定owner/代次/父级，取消可见快照优先和无快照飞行位置回退。发射不再被早晚、组角度、隐藏/皮肤复用带离竖直判定截面；原256池/队列去重、共同父级、240ms暂停/恢复/清理和单Renderer资源路径保持。无新增运行对象或每帧分配。

## 原生边界、所有权与验证

仅自有Skynote反馈，无新原生字段/全局Hook；原判定/计分/音效/飞行和普通Flick保持。测试为本轮实际源码判定截面/早晚/组角度/复用/暂停/全121帧几何/暖态分配夹具，Unity/GPU仍需实机。修改前像backups/skynote_judgment_plane_20261201/implementation-before；具体定稿和中文流程在工作区internal-docs。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 可见姿态锁定与亮度）

成功事件携带冻结姿态，在共同parent下呈现独立三角，不按消费帧重新计算飞行。

## 入口、数据流、状态与生命周期

Request优先最近可见pass值快照，缺省TryAtHit仅登记时计算；Spawn核owner并消费局部中心/两级旋转缩放，中心只随共同父级整体运动；240ms/暂停/256/去重/负缓存保持，Reset使可见快照失效。

## 所有权、原生边界与性能

root+plane单Renderer，121共享Mesh/单材质；部分构造失败显式释放未挂接plane及root。无原生记录地址/判定计分音效改变，测试隔帧/延迟/同押/反射/非均匀缩放、owner失效/部分失败/满池清理。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）

## 现行职责（2026-12-01 可见姿态锁定与亮度）

成功事件携带冻结姿态，在共同parent下呈现独立三角，不按消费帧重新计算飞行。

## 入口、数据流、状态与生命周期

Request优先取最近可见pass值快照，否则TryAtHit仅登记时计算一次；Pending复制Pose。Spawn仅消费已核owner的局部中心/两级旋转缩放，局部中心固定，只随共同父级运动；240ms寿命/暂停/256容量/去重/负缓存保留。Reset使视觉快照失效。

## 所有权、原生边界与性能

独立root+plane、单Renderer；121共享Mesh/单材质，暖态值复制不创建Mesh/Material。无原生record裸地址、不改判定音效计分。测试两种Update先后、延迟/暂停、反射/非均匀缩放、失效owner、故障清理和满池。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）

## 现行职责（2026-12-01 三角光效同步）

成功单向命中登记、同帧Track姿态初生及三角共享动画缓存。

## 数据流、所有权及生命周期

Request只登记当前owner/谱代下256有界待办；Tick消费调用方同frame，在轨道更新后计算world；暂停冻结、首显起240ms，owner/parent变化或时钟回退清空；121网格/一个材质随owner释放，失败负缓存/激活故障退役。空owner/resources的Reset立即返回，不给普通曲每帧清数组。

## 性能、边界与测试映射

S01两种Update顺序/24旧缺口回归；L01暂停/串代/故障/容量/普通曲空清理；G01几何；P01暖态分配和初始化。

仅自有Skynote视觉，不改变原生正常音符/计分/材质/对象池。实机待用户验收，离线模拟与双构建不替代实机。修改前像backups/skynote_triangle_sync_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01 三角光效同步）

成功单向命中登记、同帧Track姿态初生及三角共享动画缓存。

## 数据流、所有权及生命周期

Request只登记当前owner/谱代下256有界待办；Tick消费调用方同frame，在轨道更新后计算world；暂停冻结、首显起240ms，owner/parent变化或时钟回退清空；121网格/一个材质随owner释放，失败负缓存/激活故障退役。

## 性能、边界与测试映射

S01两种Update顺序/24旧缺口场景回归；L01暂停/串代/故障/容量；G01几何阶段；P01暖态分配和缓存初始化。

仅自有Skynote视觉，不改变原生正常音符/计分/材质/对象池。实机待用户验收，离线模拟与双构建不替代实机。修改前像backups/skynote_triangle_sync_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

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

## 2026-12-10 回放定位与 SETCOLOR

预览接管时归还当前游标命中光和待播反馈，保留所用资源。
