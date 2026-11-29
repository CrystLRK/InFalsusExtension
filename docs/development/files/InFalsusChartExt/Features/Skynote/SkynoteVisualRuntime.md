# SkynoteVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteVisualRuntime.cs`
> SHA256：`BAD82B9D7E322BF162B24F03195EFDE11EB4C2CF5ECF937A25C55DE939D26EBA`
> 代码行数：211

## Skynote 当前实现（2026-11-29）

完整Skynote视觉所有者。自有贴图网格为XY立面，下沿置于Sky高度、identity局部旋转，对照当前Steam Flick模板主要XY面与0.16高度；横向仍按作者宽度×轨宽，立面高度0.16。此处只修朝向，不改天空判定/高度/组轨迹。原图/UV和透明材质保持。按组W(start)排序、二分可见区，不逐帧全谱扫描；隐藏/noinput/noclip、负速/停速和预卷时钟保持。共享纹理/材质/网格与峰值复用池由本模块持有；切谱先停用全部自有物件再销毁，普通Flick/Tap对象池不改。资源失败停用本代并限量英文日志。测试映射XY几何/宽度/天空下沿静态核验、Motion视觉与暂停/返回/重进实机；图形效果仍待验。
