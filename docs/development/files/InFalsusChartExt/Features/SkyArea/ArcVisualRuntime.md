# ArcVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SkyArea/ArcVisualRuntime.cs`
> SHA256：`82D7EF4DF9EF3CA751DAC35438E049D51C0121356C4379746FC749A17389D533`
> 代码行数：973

现有内部 arc 的本体/投影与裁切生命周期由本模块拥有。对原渲染持有的网格应用现有逻辑组 flight，保持原有截面、时钟和渲染分支。原生谱面判定保持由既有载体所有者管理。

TGA 在当前自有 prism/影子根使用已有的有符号裁切锚；按每样本深度平移其整个截面，影子只用地平面分量。角度加入现有网格缓存，零角保持原坐标、渲染材质、SETCOLOR 和判定。只有已有网格重写增加截面计算，不增加网格、条目和分配。离线合同及实机边界见外置 group-visuals。
