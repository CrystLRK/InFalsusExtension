# SkynoteVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteVisualRuntime.cs`
> SHA256：`51019A59E271CF854B3715610EC03D5C31C37F6ABCDA552594361341015449C6`
> 代码行数：147

## 当前职责、数据流与所有权

仍按自有组时钟二分可见窗口、池化和hide/noinput/noclip处理；替换固定0.16高度整图Quad为SkynoteFlickSkin。位置使用右模板对应边缘锚点，最终范围居于作者中心，根缩放与层级沿模板基准，宽度由独立_N变形处理。普通输入/判定/组运动不改；切谱统一Dispose每个皮肤所有者。

## 证据和验证

当前原生_n/_N全文及实际模板材质/网格见output/analysis/skynote_exact50_visual_tap_20261129和统一候选flick-materials.json；新增运行体待双构建/宽度数值对照及后续实机，不能凭静态编译宣称画面通过。imagegen预览因画布不保真未入生产，实际使用原编码图和独立中性层改制。回退901daede及before完整源码包。
