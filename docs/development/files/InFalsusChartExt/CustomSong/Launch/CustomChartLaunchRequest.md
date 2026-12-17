# CustomChartLaunchRequest.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/CustomChartLaunchRequest.cs`
> SHA256：`782649B7B0F417B16ABA8B318E070C251C186FC698092AEDEAE742744941F26C`
> 代码行数：140

## 1.0.0 自制谱异象片头

可选异象媒体必须属于本次蓝图及本次有效镜像谱代，开关关闭或缓存回落不打开视频。判定 SCREEN 模式保持与媒体结果独立。

## 1.0.0 自制谱异象

自制请求创建时固化异象模式，并交独立的谱面准备副本。媒体状态与此值无关。确认、提交、失败和 native model 生命周期仍由原有 phase 管理。

## 当前职责与入口（四项修复）

保持每次开始/重开的独立请求，在原Install完成后登记实际_R列表与native key。

入口：Install；SkynoteRuntime.InstallOwnedSource。

## 状态、所有权和性能

来源强引用由SkynoteBindingSource持有至谱退役，不依赖request.Complete后临时_model；不变更phase/模型初始化顺序。

## 原生与测试边界

F02/T04-T05；14请求生命周期与47绑定检查。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 职责与状态

每局自制谱请求绑定库代次、源组件实例和真实scene身份，实例化冻结蓝图/独立原生模型；Confirm/Submit/Install/Complete/Cancel/Fail约束交接与释放，回调根有24项上限。HasNativeOwnership为热重载提供只读拒绝条件，不能仅凭Failed终态推断原生交接已退出。

新增完整热重载只读门禁：请求HasNativeOwnership包含hand-off/model/prepared，Routes.HasReloadBlocker保护非终态及仍有原生根的失败请求；Lifecycle.IsSceneCleanupPending暴露实际延迟清理状态。不主动取消正常请求/不修改原清理算法，按钮需等真实根与pending收束，不能只等三帧。无新扫描/状态改写，验证T01/T11/T12/T13。

验证：本轮双loader编译通过；真实原生调用/菜单与失败恢复待实机。回退901daede/before。

## 2026-11-30 四项修复实施

F02：现有Install后登记本请求实际_R和native key，绑定来源持有原生列表根至本谱退役，request完成释放不使来源消失；不移动_install/_qk顺序。

## 2026-12-10 回放定位与 SETCOLOR

回放倒退可在旧局内以现有原生模型分批方式准备独立的新谱请求。

## 2026-12-13 启动立绘、时间组和连续渲染

仅在本次私有模型加载时建立作用域。

## 2026-12-14 字形及录制诊断

完成后允许正常退场，取消、放弃和失败仅撤销本请求的绑定。测试旧请求晚到、新请求身份不受影响。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0062`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
