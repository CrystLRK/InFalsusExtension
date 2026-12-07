# ArcVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SkyArea/ArcVisualRuntime.cs`
> SHA256：`A906F71874F6ADDAF9AAF6E1FCBC44A40735588AFE0AE083C059F49BA283F482`
> 代码行数：1011

现有内部 arc 的本体/投影与裁切生命周期由本模块拥有。对原渲染持有的网格应用现有逻辑组 flight，保持原有截面、时钟和渲染分支。原生谱面判定保持由既有载体所有者管理。

TGA 在当前自有 prism/影子根使用已有的有符号裁切锚；按每样本深度平移其整个截面，影子只用地平面分量。角度加入现有网格缓存，零角保持原坐标、渲染材质、SETCOLOR 和判定。只有已有网格重写增加截面计算，不增加网格、条目和分配。离线合同及实机边界见外置 group-visuals。

同逻辑组 Alpha 同时提交可证的自有本体和地影。本体沿 Line 自有共享材质的最终 MPB；影子独立克隆、单通道 Stenciled，加有界每对象 MPB，归一清回 Arc 原地影提交。任一在场层未证实装着色/深度契约时成对走现有原绘制。没有新增绘制与共享材质改写。
