# OwnedCustomLibraryMenuFlow.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/OwnedCustomLibraryMenuFlow.cs`
> SHA256：`B2BB5B1BD29CF162655CA345566DDE4318AB273E49757FE7018ECC0CB432F459`
> 代码行数：387

## 目标完整流程

仅由设置手动重载发起，支持真实Hub/SongSelect来源实例、scene handle/name与request所有权。复制Core flags3卸载优先流程：关闭设置及消费原回调并等OnDisable/输入释放；专属Core输入锁、鼠标状态/提示、音频淡出/三角遮罩、原存档请求、源注册身份与卸载回调/真实handle事件、延迟cleanup、准备发布回调、教程显示清理、目标加载/根组件/ready、流媒体清理/原生过渡GC与渲染清理/音效遮罩打开、目标完成根展示、独立曲包动画、原进度快照/当前场景通知及输入解锁。GC仅保留原流程必要阶段，不新增周期或性能掩盖GC。

Run/Unload/Load/Reveal/Recover各自保存请求回调和原参数；真实_GPA注册键与来源handle必须一致，不能把类型名当Unity事件GUID。OnLoaded仅接受本次目标返回SceneInstance及唯一SongSelect根，不GetSceneByName/Span；InputHeadIs/InputContains直接读实际backing数组/有效head/Owner。Readiness由真实_DVA/Animator/输入归属完成，不固定延时；60s超时仅失败，绝不推断成功。

BeginRecovery只允许一次；等待或拒绝未收束的原生加载，卸载失败新场景后恢复数据/资源并重建旧库菜单。再次失败保留锁与恢复状态需重启，不循环。Dispose退订事件/归还uploadSlice；不能把未收束操作误作成功解锁或释放晚回调根。

## 性能、证据与验证

源流程证据为当前Steam0314/infalsus107 Core1178行、加载回调、_Gc和Pack_Lc全文；复制_Hc方法名已按当前dump纠正。音频QFA在汇编核0→0.5秒；时间/三角动画阈值保留。普通菜单/设置方法不Hook，只有目标事务写Core全局切换状态。回调/事件有请求所有者，帧内只推进当前小状态，不全库扫描。尚待编译、完整故障注入/真实Unity/两个loader验收；不称已可用。回退901daede/before/publisher_before，当前不部署/远程/启动游戏。

取消任务暴露IsDisposalComplete，协调器在晚到释放续接完成前拒绝新准备，防第三代。菜单每个卸载/加载回调捕获单调operation generation，旧回调不能覆盖恢复轮；即使新场景根组件缺失也先保存实际SceneInstance供卸载，设置关闭同时等待gameplayPanel的输入释放。T11/T12/T13追加这些负例。

故障自查：成绩按实际文件长度8倍+实际原生条目计入联合分配预留，不再固定96MiB；每次只读/提交都限制在已批准长度，外部变大在分配前拒绝。菜单请求即使尚未取得有效handle，已提交未收束也拒绝盲恢复二次加载；成功/失败回调明确loadFinished，根缺失场景仍按实际handle退役。真实原生/Unity待验。

新目标ready前及等待期间验证SongData/PackData/文字表三原生owner与来源一致，拒绝Addressables重载后目标使用另一套数据对象却把旧对象发布当成功。保留DataAccess强根；故障目标仍先记实际SceneInstance用于安全卸载。

最终自查补齐：从设置关闭开始，每次Tick统一核验操作异常及60秒截止；恢复轮重置截止，所有动画等待也会失败收束。父迭代器以using持有卸载/发布/加载/揭幕/曲包子迭代器，失败或恢复时Dispose逐层释放音效等finally资源，保留尚未完成的原生回调根。原生流程参数与顺序保持，真实Unity超时/资源释放仍待实机。

实机崩溃修订：Unload注册场景读取使用ContainsKey与get_Item已装箱返回，再核非空/真实handle；禁用SceneInstance的生成泛型out读取。实际两版TryGetValue只预留8字节而原生结构16字节，转储链已定位在该调用。改动只读且仅单次卸载，不改变注册表/正常菜单。后续原生菜单实机仍待验，回退7709903与部署完整前像。

本轮完整回调修订：Unload/Load分别使用OwnedCustomLibrarySceneUnload/Load，不再构造含非blittable值类型的托管委托；真实dispatch/operation状态替代watchedHandle推断，恢复若成功加载但根查找失败先保存实际Result供卸载。Stage用于仅失败日志定位。设置/遮罩/音频/发布/真实ready/输入/曲包动画顺序保持；根与句柄/owner门禁不放宽。

## 2026-11-30 本轮变更

自有完整事务的目标与恢复统一改HubScene，三来源/数据owner/真实scene handle保持，移除SongSelect pack展开阶段。按匹配IDA确认Hub Awake取得输入，_DVA常true/_eVA空，完成需真实Hub控件/输入栈及合法子层或Core.UiModal，不抹正常弹窗；锁释放后再校验才Commit。设置关闭/遮幕/卸载前复核LinkPlay防争用。原版流程不改，待状态生命周期回归及真实Hub/网络验收。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。
