# OwnedSkyContinuousMesh.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`
> SHA256：`4E8A412F06DDC1C7354BD33530BCBDBE14AA9BB87A889816B531DB74D315FAB1`
> 代码行数：294


## 2026-12-02 持续数学与编辑链修订

独立复制SkySafeArea._KZ材质准备/颜色平方插值与_lA._aB四顶点六索引/三UV通道。仅自有GameObject实例使用自有Mesh及已克隆Material；逐段原始u求左右缓动，纵坐标映射有符号W。保留MissingRange、首尾标志、配色/阴影与原形状进度。每个实例随池重绑定路径，销毁释放Mesh不释放调用方Material；纯数学路径按谱代缓存。裁切行变化时重建缓冲，下一步性能自查需消除每行切换分配。测试映射：原生恒速几何/UV参照、跨速四段、净零折返、配色/阴影和池复用；尚未构建或GPU验证。 缓冲已改为固定行容量，已消费区间退化到精确裁切边界，不随每次裁行分配。


<!-- glow-v2-current-start -->
## 本轮glow同代修订（2026-12-05）

SETCOLOR使用glow-fill-alpha-v2：作者Alpha覆写基础填充；glow关闭移除边缘与Arch/Dot/Noise，仅留颜色块和原几何裁剪。旧edgeglow位置参数与新glow同义，不新增具名语法。SkyColorRuntime只对作者目标生成颜色克隆并登记实际对象样式，BombArea独立染色保留旧路径。SkyColorMaterials显式持有嵌入Bundle→Shader→目标Material；游戏资源只用UV0～2与每对象均匀参数，不使用编辑器合链UV3/4。原生_KZ仍更新+0x40缓存材质，目标绘制消费其当前参数；池换Note归属/失去目标/退役先恢复原材质，切谱恢复所有目标后释放Bundle。原连续Mesh已经拥有的Material只在目标期间切Shader，当前颜色写完再应用作者Alpha，Dispose恢复。资源构建Unity6000.3.9f1、Falsum6000.3.26f1；编译/资源检查不代表用户GPU支持或画面已验收。解析语义同代后按可信源全量重新生成，不修改原if/媒体/存档，不混用新DLL旧资源。

- `InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`：`4848F489DEEA00B03B96C4EFE7952C36CE63E260C067469D52F473C8B3A17066`，172行。
- `InFalsusChartExt/Features/SkyArea/SkyColorRuntime.cs`：`87EC99B5B7EA4EC3730F4B8DA0B22F09A499FFBEC669487CFB55FAD0595A78A8`，991行。
- `InFalsusChartExt/Features/SkyArea/SkyColorMaterials.cs`：`A97B8B1A1EB06E47C6918C897B60F7D692D278AC2BDDAF6FB151F7E46C2FB613`，121行。
- `InFalsusChartExt/CustomSong/Launch/PreparedCustomChartState.cs`：`4EAD1C0E321D6CDF21E565CD4B6B7211E7B693DAD25AB5A93DE02182E734E93E`，119行。
- `assets/Mods/InFalsusChartExt/SkyAreaColor.shader`：`DFE9583B8EA689A59C7CB2FDDCCF9E3D30BB9093FE947FF202DBFBA6B1A4619A`，323行。
- `assets/Mods/InFalsusChartExt/ifce-skyarea-color.bundle`：`D6478B74C0C7FC88A2460EC11F960980F536B4040E42BEC1F9A3C7027137D4D2`，0行。
<!-- glow-v2-current-end -->

## 2026-12-06 有符号天空带首尾遮罩

运行时只在已有天空带本体被调用者明确标记、W 有实际负向区间，且当前图形 API、原版材料和 bundle 合同时启用。原三个 Mesh UV 通道中的有符号纹理深度与形状保持，目标 UV3.y 写到真实末端的非负临时几何距离，UV4 的 x/y 分别给作者已过及剩余毫秒。路径换绑时检测折返、停速和等深穿越，真实首尾各使用受保护的局部窗口。内部点在 Shader 的两端分量上是中性的，侧边、作者裁切、保留整条带和原生缝边仍走既有输入。

Signed Shader 绑定现有独立 material。默认着色按实装 D3D11 的采样、噪声、边色和混合验证；作者样式沿旧源码配色与 RGBA 分支。原颜色、警告插值与作者 Alpha 的写入次序保持，输出 Alpha 仍由当前遮罩参与计算。阴影使用旧的完整 Mesh 布局。单独 bundle 加载只尝试一次，原 SETCOLOR 资产的已装序列化形态保持。已发现旧资产缺少 D3D11 Forward 编译程序，旧路径的这个结果留作追溯，新本体不依赖该程序可用。

Fill 仅在布局切换时释放旧顶点声明。新声明或材质绑定失败恢复旧 Mesh/材质成对输入，记录一次失败。实例销毁恢复材质或切谱共同卸载前退役，避免保留旧色、路径或引用。对应覆盖为 Acid God 原曲、接缝、两种 glow 与原 Alpha、阴影、反向和停速、布局切换与异常恢复。软件离屏不代替实机窗口验收。

- `InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`：`4E8A412F06DDC1C7354BD33530BCBDBE14AA9BB87A889816B531DB74D315FAB1`，294 行。
- `InFalsusChartExt/Features/SkyArea/SkyColorMaterials.cs`：`A744408C6AC5CC8EF1488E9C2C78A948722F627B97719C572142107530B9901C`，250 行。
- `assets/Mods/InFalsusChartExt/SkyAreaSigned.shader`：`1D887C7DE50ABD11BEB859B52375DD86D75B1259A8928E8BA6D5ACCFF4F77354`，375 行。
- `assets/Mods/InFalsusChartExt/ifce-skyarea-color.bundle`：`8FAEF24CE9BA1FC31223827DB853377FCCD8FCF9C1366A0D159C5B012B4D024F`，0 行。
