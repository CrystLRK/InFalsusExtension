# SkynoteHitGlowResources.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteHitGlowResources.cs`
> SHA256：`93EFB277B685CC124FBD6E3B3BCCCC5380C6C24CCD51CF48E3F03FA8E7A7D1AE`
> 代码行数：165

## 现行职责（2026-12-01 直接材质Shader引用）

仅新增HaloGain=2f并作用于Tint RGB，等比例提高自有加法外圈光能，允许HDR分量大于1；不改变原alpha、独立20ms起亮/220ms淡出包络。透明内区/几何/范围/定位/原材质/Shader直接引用和失败清理均保持；无新资源/draw/分配，GPU实际亮度/重叠饱和待用户。当前来源链用户已确认可见，亮度尚待本轮验收。

## 所有权、性能与测试

只读当前Flick模板字段，不改原版组件或材质；Geometry/定位/判定/计分/音效不变。至多16来源检查一次、每owner成功取证最多2条，验证后移除成功取证、保留失败提示；共享有限资源和双层owner清理保持。对应实际生产源码链接检查/Find空负对照/原材质不变/来源隔离/原几何位置回归/双构建；Unity原生与GPU仍待用户。回退本轮implementation-before及完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 直接材质Shader引用）

从当前Flick模板otherStandardMeshRenderers最多16项只读取源sharedMaterial，校验同预制体归属、Shader支持性/属性/pass/透明关键词及唯一Shader身份，完整new Material(source)再配置自有加法材质；不再Shader.Find、不按全局名字匹配、不加载原bundle。分空源/不支持/合同失败日志，原材质和Shader只读。每owner一次准备/失败负缓存，成功ready及首次实际非零Renderer提交各一条可退役ASCII取证，不宣称GPU像素通过。Reset清自有资源/取证，不销毁源Material/Shader；原UV/包络/几何/范围不变。

## 所有权、性能与测试

只读当前Flick模板字段，不改原版组件或材质；Geometry/定位/判定/计分/音效不变。至多16来源检查一次、每owner成功取证最多2条，验证后移除成功取证、保留失败提示；共享有限资源和双层owner清理保持。对应实际生产源码链接检查/Find空负对照/原材质不变/来源隔离/原几何位置回归/双构建；Unity原生与GPU仍待用户。回退本轮implementation-before及完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 Shader加法外圈快亮慢灭）

独立拥有URP/Unlit透明加法材质、256x1白RGB/alpha渐变纹理和121共享外圈Mesh；逐属性/4pass/透明LocalKeyword核验，RGB SrcAlpha/One、目标alpha Zero/One、ZWrite/Cull关闭，仅自有材质禁DepthOnly/DepthNormalsOnly/MotionVectors。DXBC不读顶点色，因此外圈只提供UV并用MaskU映射纹素中心，颜色由_BaseColor青蓝提供。一次准备/owner内负缓存，失败销毁部分资源并限频英文提示；Reset成对清mesh/material/texture，不改原材质/相机，GPU实机仍待验。

## 隔离与验证

仅自有成功Skynote反馈，判定截面/3D作者高度/输入/计分/音效/皮肤保持；不改原版Shader资产/材质/相机。资源有限共享，Unity/GPU实机仍待用户，不以模拟代替。修改前像backups/skynote_additive_halo_20261201/implementation-before。测试映射为本轮实际源码双层/Shader合同/年龄/池/清理/1296位置回归、双构建和范围外IL。

## 历史（冲突以现行职责为准）
