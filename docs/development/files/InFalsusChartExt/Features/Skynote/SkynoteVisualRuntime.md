# SkynoteVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteVisualRuntime.cs`
> SHA256：`7BC038006BF34A7F66538E487E6E1DB2038E8A3D88B953D618E040F65F0BDE21`
> 代码行数：157

## 当前职责、数据流与所有权

仍按自有组时钟二分可见窗口、池化和hide/noinput/noclip处理；替换固定0.16高度整图Quad为SkynoteFlickSkin。位置使用右模板对应边缘锚点，最终范围居于作者中心，根缩放与层级沿模板基准，宽度由独立_N变形处理。普通输入/判定/组运动不改；切谱统一Dispose每个皮肤所有者。

## 证据和验证

当前原生_n/_N全文及实际模板材质/网格见output/analysis/skynote_exact50_visual_tap_20261129和统一候选flick-materials.json；新增运行体待双构建/宽度数值对照及后续实机，不能凭静态编译宣称画面通过。imagegen预览因画布不保真未入生产，实际使用原编码图和独立中性层改制。回退901daede及before完整源码包。

## 2026-11-30 本轮变更

完整复制现有独立3D Flick的高度映射与X后Y轨迹偏移旋转，范围仅Skynote；高度NaN使用天空平面，所有组角度按原0.1度。现有signed积分/池/消失/alpha保持，判定无需纵向，无遮挡/原版Hook。待正负速/高度/角度/复用验证。

## 2026-11-30 本轮变更

补齐现有完整3D Flick流程末尾的renderer bounds可见性检查，只作用有高度的Skynote；按真实mesh bounds检查而非扩隐藏范围，无判定改动。屏幕外目标当帧隐藏，下帧仍可恢复，池与正负速扫描不变；待源码/几何/生命周期回归与实机。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。
