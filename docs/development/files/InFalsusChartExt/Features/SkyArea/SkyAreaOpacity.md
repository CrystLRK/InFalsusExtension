# SkyAreaOpacity.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyAreaOpacity.cs`
> SHA256：`027637776FC0F2ACF99CDD5D624F367AC5D84B99A6946D357EF01481C8152AE7`
> 代码行数：115

地影和方括号各自记录创建时的基础透明度。SkyBlock 在绘制时传入目标组的当前透明度，附层只把自己的透明度乘上该数值。每个实例只写自己持有的材质，绑定改变时停止写入。回到全不透明时恢复自身基准。SkyArea 本体由自己的网格在最终画面输出处调透明度。该文件没有颜色事件、组成员选择、速度、角度或判定逻辑。
