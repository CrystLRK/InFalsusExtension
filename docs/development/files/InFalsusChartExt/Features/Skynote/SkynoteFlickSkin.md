# SkynoteFlickSkin.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteFlickSkin.cs`
> SHA256：`9F7609F11D3557820AE128DE6EBA40D3803BF562B356FCDB8BCFB91FCB0EEC99`
> 代码行数：129

## 当前职责、数据流与所有权

只读当前Flick模板的长/短编码纹理、克隆网格和材质，在自有GameObject内完整复制准备、左右顶点宽度变形、0.49切换、Scale/Opacity与资源释放。原纹理是shader通道掩码，保留其尺寸/UV编码不作为普通RGBA拉伸；自有青白无方向几何替代箭头层，原模板、共享材质/纹理和原生池不写。没有原生Flick组件/Start或判定回调。宽度未变不重建网格；仅可见池所有者创建，切谱销毁自有mesh/material，借用纹理不销毁。

## 证据和验证

当前原生_n/_N全文及实际模板材质/网格见output/analysis/skynote_exact50_visual_tap_20261129和统一候选flick-materials.json；新增运行体待双构建/宽度数值对照及后续实机，不能凭静态编译宣称画面通过。imagegen预览因画布不保真未入生产，实际使用原编码图和独立中性层改制。回退901daede及before完整源码包。
