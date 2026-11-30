# TrackFadeShaderPolicy.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/TrackFadeShaderPolicy.cs`
> SHA256：`C38AC02C2F774CDAE424DBDF71564C7BF6536C9421B4359499F9CC508D240D15`
> 代码行数：116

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
