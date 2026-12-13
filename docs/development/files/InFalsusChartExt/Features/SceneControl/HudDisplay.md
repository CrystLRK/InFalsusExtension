# HudDisplay.cs

> 源码：`InFalsusChartExt/Features/SceneControl/HudDisplay.cs`
> SHA256：`BB15511386AA640770BC64B23110A39B6E1EB0CB838A60A066AED1A1211AD9B4`
> 代码行数：137

## 2026-12-13 HUD、自由地键和自动游玩

解析模式 7。每组按时间与源序建立过渡，二分求当前透明度。按场景绑定渲染器，保留歌名遮罩，恢复满值或换局释放。

每代 Prepare 先释放旧层，再与 SCREEN 共用 CustomPreparedBindingScope.SuppressOwnedScreen。仅限制演出，不删除事件或改变谱尾。
