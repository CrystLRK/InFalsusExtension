# OwnedLoadingChartCredit.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedLoadingChartCredit.cs`
> SHA256：`3540D4E94AB3E3B7C4DC834B924BFC477C232AEC629FD6D78BAAA6535F4CF6F9`
> 代码行数：356

## 1.0.0 自制加载谱师

用实装 1.0.7 游戏和 metadata 摘要门控。从原画师所在的 CenterContainer 克隆一份私有节点，镜像 C2D 锚、偏移、左右对齐及背板，保持原字号、原色、纵向位置、父级遮罩与层序。按请求槽读取既有 charter，用 Str 实际枚举映射本地化。无谱师时无分配。等待原生 FastText 布局后按单行宽约束显示；只在该请求存活时观测 layer 原相位并跟随画师容器透明度。正常出场归零与异常、换实例或卸载时释放自有对象。原共享字体、材质和贴图只读，原画师节点保持原生所有权。外置第 7 项生命周期、镜像、双加载器和用户测试与此版源码绑定。
