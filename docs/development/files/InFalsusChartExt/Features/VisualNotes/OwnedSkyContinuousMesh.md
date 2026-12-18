# OwnedSkyContinuousMesh.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyColorRuntime.cs`
> SHA256：`F14095263AA4E2384A956112155CBAC219A0C4E0A1AAB70AAF2171FB1DB0D6E8`
> 代码行数：545

## 2026-12-02 持续数学与编辑链修订

独立复制SkySafeArea._KZ材质准备/颜色平方插值与_lA._aB四顶点六索引/三UV通道。仅自有GameObject实例使用自有Mesh及已克隆Material；逐段原始u求左右缓动，纵坐标映射有符号W。保留MissingRange、首尾标志、配色/阴影与原形状进度。每个实例随池重绑定路径，销毁释放Mesh不释放调用方Material；纯数学路径按谱代缓存。裁切行变化时重建缓冲，下一步性能自查需消除每行切换分配。测试映射：原生恒速几何/UV参照、跨速四段、净零折返、配色/阴影和池复用；尚未构建或GPU验证。 缓冲已改为固定行容量，已消费区间退化到精确裁切边界，不随每次裁行分配。


<!-- glow-v2-current-start -->
## 本轮glow同代修订（2026-12-05）

SETCOLOR使用glow-fill-alpha-v2：作者Alpha覆写基础填充；glow关闭移除边缘与Arch/Dot/Noise，仅留颜色块和原几何裁剪。旧edgeglow位置参数与新glow同义，不新增具名语法。SkyColorRuntime只对作者目标生成颜色克隆并登记实际对象样式，BombArea独立染色保留旧路径。SkyColorMaterials显式持有嵌入Bundle→Shader→目标Material；游戏资源只用UV0～2与每对象均匀参数，不使用编辑器合链UV3/4。原生_KZ仍更新+0x40缓存材质，目标绘制消费其当前参数；池换Note归属/失去目标/退役先恢复原材质，切谱恢复所有目标后释放Bundle。原连续Mesh已经拥有的Material只在目标期间切Shader，当前颜色写完再应用作者Alpha，Dispose恢复。资源构建Unity6000.3.9f1、Falsum6000.3.26f1；编译/资源检查不代表用户GPU支持或画面已验收。解析语义同代后按可信源全量重新生成，不修改原if/媒体/存档，不混用新DLL旧资源。

- `InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`：`4848F489DEEA00B03B96C4EFE7952C36CE63E260C067469D52F473C8B3A17066`，172行。
- `InFalsusChartExt/Features/SkyArea/SkyColorRuntime.cs`：`87EC99B5B7EA4EC3730F4B8DA0B22F09A499FFBEC669487CFB55FAD0595A78A8`，991行。
- `InFalsusChartExt/Features/SkyArea/SkyColorMaterials.cs`：`A97B8B1A1EB06E47C6918C897B60F7D692D278AC2BDDAF6FB151F7E46C2FB613`，121行。
- `InFalsusChartExt/CustomSong/Launch/PreparedCustomChartState.cs`：`402ABB0D71C39C9C783FF152F314C7966FA4FFC1DBF4D6C9554C5D37D08A0921`，121行。
- `assets/Mods/InFalsusChartExt/SkyAreaColor.shader`：`DFE9583B8EA689A59C7CB2FDDCCF9E3D30BB9093FE947FF202DBFBA6B1A4619A`，323 行。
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

## 2026-12-07 signed 资源获取与回退

只有已拥有独立网格且通过有符号路径、原模板、游戏版本和 D3D11 验证的本体可以加载 bundle。每谱代首次合格请求核对 Unity 的两个 ICall 原名；固定托管 byte[] 和 UTF-16 资产名，回读 ManagedSpanWrapper 的地址和长度，再调用公开的 LoadFromMemory_Internal_Injected 和 LoadAsset_Internal_Injected。对象 self 由原 Unity marshaller 提供，返回值经 UnmarshalUnityObject 解封送。只查 assets/skyareasigned.shader，并核对 Shader 身份、支持状态、Forward、DepthNormalsOnly 和端点参数。失败缓存沿谱代保存，卸载前继续持有有效 bundle 与 Shader。

嵌入包字节保持 8FAEF24C…。普通 SETCOLOR 的 Prepare/ApplyNative/ApplyOwned 在查资源前统一返回 LegacyForwardUnavailable。旧资产只有空的 SubShader 且无实编 Forward。原生 ColorDetails、既有警告色、括号及判定线链继续执行。signed 支持原作者 Alpha 和 glow；失败回旧 Shader、队列、pass 与三路 UV 后，也照同一旧资产门禁决定换材质。

signed 日志按谱代与阶段限次，异常包括完整堆栈。只在原 Band 私有 MeshFilter 上，切换 Shader 前先摘下自有 Mesh，匹配的布局和材质参数成功后再挂回并记录 submitted。失败时恢复整对旧输入；恢复本身失败时不交出旧 UV 与新 Shader 的组合。下一次 Update 可重试恢复一次，其后由原 Dispose/Reset 收尾。Reset 在卸载前根据绑入时保存的原生 EntityId 确认对象是否仍存活，已销毁对象即使其包装仍被持有也退役。若 Unload 抛异常且包仍有效，资源所有者保留状态并阻止重开，避免同包并行或重复卸载。常规帧无新增装包、查找、固定内存或资源遍历。

局部验证覆盖两种请求顺序、旧 Shader 可支持却缺 Forward、封送与上传故障、旧 UV 已存在时的赋值校验及恢复双失败、真实销毁语义下的退役、关闭和再开，以及原默认色与作者 Alpha。真实 ICall 解析和用户引擎的资源绑定、生命周期、像素仍由实机验收。

- `InFalsusChartExt/Features/SkyArea/SkyColorMaterials.cs`：`18DB376F29F13499EBF85B5A11A8D1E2625624F5B5EA0DDFE13D04D8839424D0`，404 行。
- `InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`：`524FB4EA4D8AD4201321008553F0F3102F223C3D03D079DE226557E5926A4A31`，350 行。

## 2026-12-07 相接端的横向 UV

WriteRow 的 TEXCOORD0.x 沿原版 _b._lA._aB 写逐顶点绝对横坐标。左顶点写 left + center，右顶点写 right + center。原版与有符号材质从插值后的 X 查询 _MissingRange。原首尾标志、连接范围、端点距离、SETCOLOR 输入和配套 Shader 包沿最近签名候选。

## 1.0.0 自制谱 SCREEN

安装时随既有绑定作用域存储本局模式。完整发布 SceneControls 供所有既有消费者使用，保留 GameplayStateGuard 使用的作者尾端时刻。自有 SCREEN 时间线另按模式决定是否收集其操作。

组角度只进入自有带/地影的几何提交。现有头根和每个作者采样深度沿同一轨道飞行轴，带本体用完整轴，地影使用它在原地平面的投影，方括号沿已移位的原本体头根。保持既有分组、合并、裁切、过线、UV、signed mode 及判定；所附 Mesh 仍属原实例。无角度时沿原根与顶点赋值。仅带角度实例在原几何更新上多算轴/法线及逐截面平移，未新增 Mesh 或材质；实机帧耗与像素待验。

## 2026-12-08 SETCOLOR 与组透明度

Track 的自有 SkyBlock 在同一作者时刻求值时间组透明度。本体先按原路径得出颜色、边光和透明度，再由网格独立写 _IFGroupAlpha。写入记录在该网格上，重新绑定材质时会重新提交。它仅乘最终 Forward 片元的 Alpha，保留 SETCOLOR 的原色值、透明度输入和有光/无光分支。默认色也走同一透明度控制。该变体在零值舍弃自己的深度片元。

`IFCE.SkyAreaColor.bundle` 复用已存在的同代 D3D11 编译产物 B74688D8…，通过同一 `assets/skyareasigned.shader` 与原资源所有者载入。已有版本、设备、材质与负向路径门槛继续适用，并要求同包具有乘数属性。其它自有网格调用缺省因子 1。恢复到原材质时以因子 1 准备原路径，附层写入失败时同次尝试只将本体的时间组透明度还原为 1。乘数缓存随签名材质绑定退役，未增加 shader pass 或逐帧托管分配。实装包的真实资源绑定及 GPU 未在本轮运行。

当前绑定文件

- `InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`，SHA256 `24595C5EDA6E938D0CC9B5FA8E6C7BDC2CE360796C61170B48F2609A025BB2C6`，392 行。
- `InFalsusChartExt/Features/SkyArea/SkyColorMaterials.cs`，SHA256 `5380A2B7799221834B50925A1A03B3FCCDE54CFBE6159687C73E6BE163E08A2D`，406 行。
- `assets/Mods/InFalsusChartExt/SkyAreaSigned.shader`，SHA256 `6AC32981E2B2CC0A88592262C79592CFB33AD9579217BF092900E205001B5B18`，407 行。
- `assets/Mods/InFalsusChartExt/ifce-skyarea-color.bundle`，SHA256 `B74688D838BE9CB3FFF6A91D6C301C82AF8BAC271E5320FA6D6F2624723C246A`，0 行。

## 2026-12-08 分组透明度

自有本体按实际绘制程序选择已有 signed 末端 Alpha 或同代原样式副本，原速度积分、UV 和颜色先正常更新，随后在最终输出乘组值。几何与材质仍随当前实例和已有池生命周期。

## 2026-12-10 回放定位与 SETCOLOR

按作者色组和有效时刻选样式。负时间为默认，六位保留原透明度，独立边光通过克隆色表生效。

## 2026-12-13 启动立绘、时间组和连续渲染

保持真实 5ms 行和全部 UV。几何变化全建，裁切恢复前边界，只更新当前段，按索引范围提交。销毁时汇总长条计算量和耗时。

## 2026-12-14 性能优化收尾

UpdateMaterial 仅在普通独占材质上按最终数值精确去重，进度总是更新。材质着色器、路径、复用和透明度绑定变动或未完成写入会刷新，显式样式及折返着色器保留完整写入。Fill 只在重建、裁切边界或当前段绕序变化时提交索引，顶点、UV 和边界包围盒不变。移除旧网格计时。验证重进、反向裁切、红光和样式还原。

## 2026-12-18 天空区光纹总开关

正速正文仅在取得关闭 glow 的克隆样式时使用 SkyAreaColor。含逆向区间的路径仍使用独立端点时间窗和 Signed。换样式、组透明度和路径时恢复原材质，失败沿用解绑及重试，Dispose 收束。稳定帧复用绑定，保留警告混色及最终组透明度。

普通顶点布局保留 UV0–2，Forward 在纯色分支保留几何裁剪，输出乘一次组透明度。两种材质均包含 DepthNormalsOnly。正速与折返通过组件切换用例，实机以 PRISM 第一档 16、20、24 秒为准。

- 资源 assets/Mods/InFalsusChartExt/SkyAreaColor.shader · 392 行 · SHA256 4445A505EF617741C47F7F450766D29F8158CB754A5D32C2673125B12C675AD4
- 资源 assets/Mods/InFalsusChartExt/ifce-skyarea-color.bundle · 0 行 · SHA256 99A7D3366FAA39F8C370BDCC22A9199062458B02475C36705A006D46F93EB40B

## 2026-12-18 天空区底色与 SCREEN

SkyAreaColor 和 SkyAreaSigned 的纯色分支通过 IF_BaseCoverage 复制底色噪声。六位继承输入，八位显式覆盖，最终再乘裁剪及组透明度。两个 shader 与内嵌 bundle 同步。无新对象。WARP 对照原版去装饰输出及开光纹回归。 复测 PRISM 四档、倒退、切谱和关闭。

## 2026-12-18 rc2 独立天空区显示

HasSubmission只确认当前网格写入与挂接状态。TryRetire仅供游玩免判私有对象，核对挂接、私有材质及恢复状态，退还前恢复透明度、纯色和有符号材质，释放路径与缓存引用。复借后由Update重新检测路径、重建几何和材质，保留定长数组；失败由调用者销毁。检查正负速互换、alpha、残影、异常与退出。无额外原生偏移。
