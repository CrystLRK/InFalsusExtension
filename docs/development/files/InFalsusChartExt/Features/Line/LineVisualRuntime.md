# LineVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Line/LineVisualRuntime.cs`
> SHA256：`77C70160E96EE993AC562F06E075A275E93376B51810B39C5F5B8E9F05CA1BFD`
> 代码行数：989

## 当前职责与入口（四项修复）

原line网格/时钟/色彩/绘制参数保持，只移除无条件透明关键词，改用已核组合准入。

入口：EnsureResources、ResetForChartSwitch；TrackFadeShaderPolicy。

## 状态、所有权和性能

资源验证pending时不创建对象；失败销毁本次自有纹理/材质并负缓存；无有效材质时切谱可重试。

## 原生与测试边界

F03/T07-T08、T11；实际首选Shader空关键词程序证据。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F03：Line保留原Shader候选与绘制参数，只按当前实际VS/PS组合准入决定透明关键词；首选StenciledUnlitSprite空关键词保持，不无条件开无用/不支持组合。无line语义/网格/速度/外观更改。

## 2026-11-30 四项修复实施

F03自查：后台验证pending在创建纹理/材质前返回；真实创建/准入失败销毁本次自有资源并负缓存至切谱，防重复分配和泄漏。不增加line遮盖或改绘制公式。

## 2026-11-30 四项修复实施

F03自查：仅当无有效共享材质时在切谱清除失败负缓存，已就绪资源仍按原边界复用，避免一次失败永久禁用或每帧重建。
