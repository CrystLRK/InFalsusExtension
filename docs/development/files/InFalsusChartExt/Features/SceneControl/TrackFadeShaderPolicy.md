# TrackFadeShaderPolicy.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/TrackFadeShaderPolicy.cs`
> SHA256：`A2DC9BB9AECB39F59B679AF1CE633630D06A42E3D1BD6D3893A86F1C5FDC3C56`
> 代码行数：169

## 2026-12-01 当前三项统一修订

TryAdmit新增只读AdmissionView；仅对3个已核Shader的未声明残留名且当前LocalKeyword.isValid=false时，从判断数组剔除；同名有效/未知关键词保持并交旧Supports严格检查。Getter数组、源与克隆material实际关键词不写；资产SHA/API/原生hash和真实已编译pass/stage合同保持。方法IsVerifiedResidual只描述已核残留集合，不能扩展未知程序。首次准入线性遍历，需剔除时才创建List，无帧扫描。8现场组合及有效/未知反例，实际GPU待验。

以下旧窗口/旧入口细节仅作历史，当前以本节为准。


## 当前职责与入口（四项修复）

已核当前D3D11实际forward VS/PS组合，Lit使用_Surface动态alpha，保留原shader与有效关键词。

入口：BeginVerification、ResourcesReady、TryAdmit、Supports、Prepare。

## 状态、所有权和性能

三个原版资产一次后台SHA验证；没有持续采样/读回/写盘。未知组合在赋材质前拒绝，拒绝不当成功。

## 原生与测试边界

F03/T07；TRACK_SHADER_INVENTORY、当前DXBC与40检查。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F03：后台一次验证三个当前资产；当前D3D11/原生SHA和真实forward组合准入。Lit保留空或_LIGHT_COOKIES并用_Surface动态alpha，其它Shader逐类合同；自有混合参数完整准备，未知拒绝，原Shader/RGB/光照不改。无帧内文件哈希，任务缓存固定。

## 2026-11-30 四项修复实施

F03：为资源创建者提供只读准备状态，pending时不分配Unity对象；当前失败字符串沿必要ASCII日志出口，固定任务不轮询磁盘。

## 2026-11-30 四项修复实施

F03：显式提供pending状态，拒绝缓存不把正在校验当永久不支持；固定资源任务不重复启动。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `TrackFadeShaderPolicy`。轨道淡化独立于公共 SCREEN 授权，仍需材质资源、D3D11 和前向通道匹配。

## 2026-12-14 启动映射

原后台验证改读 TrackAssets 两个文件名及独立摘要。只允许文件名，保持公共资源与图形后端检查。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

新轨道包按两份 bundle 与全局资源哈希验证，Lit 和 matid_edgeglow 仅允许实包中存在的空关键字组合。校验结果沿用异步缓存。
