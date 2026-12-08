# PracticeCustomSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeCustomSelection.cs`
> SHA256：`F13A98DFE019D2F9C176BC27B0BF63C979760D9C45CB5F90AB9A5EEABD8D21FF`
> 代码行数：174

## 职责与入口

自制曲的独立练习入口通过当前选曲场景调用 TryCapture。要求选曲实例可用并拥有输入，选中行与当前歌曲 ID 一致，歌曲和实际难度归属当前已验证谱库。TryPrepare 在确认时重复核曲、难度、实例、场景和库代次，检查 BGM 文件可用后交给独立调用者。输入持有、谱面选择、教程、正式启动和预览播放不在此处修改。菜单若持有独立输入，必须先归还选曲页再提交这一路径。

## 生命周期与成本

ChartSource 保存该难度的正式 BGM 路径。在可恢复库中保留既有快照租约，避免切库时删除仍被练习解码的文件。正常启动的无快照回退允许使用同难度原路径，文件缺失则拒绝这次交接。每次练习尝试用 PrepareAttempt 从已验证蓝图实例化私有谱面，由 PracticeAttemptChart 提供原 AUDIOOFFSET 和 Hold 准入。练习消费者停止播放和使用谱面后释放资源租约；二次释放安全，释放后不能实例化。只在选择与请求确认时查找或分配，没有每帧工作。现阶段未接玩家按钮、原曲来源或独立判定/渲染。

只读可见条件为实际选曲输入栈与自制曲身份；正式点击仍复查选择和蓝图租约。
