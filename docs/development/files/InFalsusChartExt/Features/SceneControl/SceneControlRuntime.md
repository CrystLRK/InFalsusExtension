# SceneControlRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/SceneControlRuntime.cs`
> SHA256：`D7295D2C79AE11D933B41C548E1CC1CA88403CA47C4FD9AC5A860D50C25DD6B5`
> 代码行数：1279

## 当前职责与入口（四项修复）

自有trackdisplay复制材质按实际Shader合同准备；alpha1恢复，原生已换材质时不拿旧引用覆盖。

入口：ApplyRenderer、GetFadeMaterial、RestoreRendererMaterial、ClearTrackTint。

## 状态、所有权和性能

源材质不改，只有仍持有本Mod复制材质的renderer可恢复；成功/拒绝缓存每source有界，切谱清理。

## 原生与测试边界

F03/T07-T08、T12；8个实际材质方法40检查（Unity模拟）。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F03：复制前按实际Shader合同准入，Lit不添加缺失透明关键词；完整混合由自有Policy准备，失败按source限次。alpha1恢复自有替换，清理只恢复仍持有自有材质的renderer，原生替换不会被旧材质覆盖；源材质保持，缓存切谱释放。

## 2026-11-30 四项修复实施

F03性能自查：真实不支持source负缓存至本代退役，避免每帧重复读关键词/分配字符串数组；pending仅限次提示但仍可就绪后继续。正常材质克隆缓存和原生替换恢复合同保持。
