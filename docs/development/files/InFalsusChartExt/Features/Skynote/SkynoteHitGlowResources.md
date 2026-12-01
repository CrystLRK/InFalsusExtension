# SkynoteHitGlowResources.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteHitGlowResources.cs`
> SHA256：`D11DC6E2C6985CDD5F88E5D64B0019DE98C35F15B567B13225B58DE2483AD33A`
> 代码行数：117

## 现行职责（2026-12-01 Shader加法外圈快亮慢灭）

独立拥有URP/Unlit透明加法材质、256x1白RGB/alpha渐变纹理和121共享外圈Mesh；逐属性/4pass/透明LocalKeyword核验，RGB SrcAlpha/One、目标alpha Zero/One、ZWrite/Cull关闭，仅自有材质禁DepthOnly/DepthNormalsOnly/MotionVectors。DXBC不读顶点色，因此外圈只提供UV并用MaskU映射纹素中心，颜色由_BaseColor青蓝提供。一次准备/owner内负缓存，失败销毁部分资源并限频英文提示；Reset成对清mesh/material/texture，不改原材质/相机，GPU实机仍待验。

## 隔离与验证

仅自有成功Skynote反馈，判定截面/3D作者高度/输入/计分/音效/皮肤保持；不改原版Shader资产/材质/相机。资源有限共享，Unity/GPU实机仍待用户，不以模拟代替。修改前像backups/skynote_additive_halo_20261201/implementation-before。测试映射为本轮实际源码双层/Shader合同/年龄/池/清理/1296位置回归、双构建和范围外IL。

## 历史（冲突以现行职责为准）
