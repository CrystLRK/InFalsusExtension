# InFalsusChartExt.csproj

> 源码：`InFalsusChartExt/InFalsusChartExt.csproj`
> SHA256：`2D32B3EF863C057A4DB871A072A0CC06727F27289B4B9E2AA2F059260D70C546`
> 代码行数：232

## 当前职责与入口

同一net6工程双Loader构建，新增Iced编译引用分别来自已有Melon/net6与Bep/core，Private=false，不随发行新增第三方程序集。其余参数、版本、资源与输出保持。复制体在安装事件做固定内存分配，游戏内无逐帧Iced解码。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。


<!-- glow-v2-current-start -->
## 本轮glow同代修订（2026-12-05）

SETCOLOR使用glow-fill-alpha-v2：作者Alpha覆写基础填充；glow关闭移除边缘与Arch/Dot/Noise，仅留颜色块和原几何裁剪。旧edgeglow位置参数与新glow同义，不新增具名语法。SkyColorRuntime只对作者目标生成颜色克隆并登记实际对象样式，BombArea独立染色保留旧路径。SkyColorMaterials显式持有嵌入Bundle→Shader→目标Material；游戏资源只用UV0～2与每对象均匀参数，不使用编辑器合链UV3/4。原生_KZ仍更新+0x40缓存材质，目标绘制消费其当前参数；池换Note归属/失去目标/退役先恢复原材质，切谱恢复所有目标后释放Bundle。原连续Mesh已经拥有的Material只在目标期间切Shader，当前颜色写完再应用作者Alpha，Dispose恢复。资源构建Unity6000.3.9f1、Falsum6000.3.26f1；编译/资源检查不代表用户GPU支持或画面已验收。解析语义同代后按可信源全量重新生成，不修改原if/媒体/存档，不混用新DLL旧资源。

- `InFalsusChartExt/InFalsusChartExt.csproj`：`8D5053B381E37B5C37F6FC4F6606FD00844610615EDF8C57D4DBB3724CB587FA`，167行。
<!-- glow-v2-current-end -->

## 2026-12-08 分组透明度

两种加载器嵌入相同的 Hold 与 SkyArea 透明度 Shader 包，原颜色 Shader 包保留。两个资源只由已命中当前 Steam 版本、D3D11 和目标绘制合同的独立输出加载。

## 片头画幅、内嵌音轨与重演界面

双加载器按各自现有互操作程序集引用 Lowiro.UI.Projection 与 Unity.Mathematics，使用真实画布尺寸，发行包不新增程序集。

## 回放与设置输入（2026-12-10）

两加载器显式引用各自游戏包装的 PhysicsModule，以使用原生设置按钮的 BoxCollider 与投影核对。

## 2026-12-10 回放定位与 SETCOLOR

两加载器以安装版本已有的 Game.NativeTime 包装读取原生音频时钟。

## 2026-12-13 普通 Auto 中线与外置字库

两种加载器都将 assets/fonts/song-title 下未修改的思源黑体及其完整 OFL 许可用 None 和 CopyToOutputDirectory 复制到 InFalsusChartExt/resources/fonts。文件名分别为 font.otf 和 SourceHanSans-LICENSE.txt。部署以游戏根为起点，共用一份资源，不把字体和许可嵌进 DLL，不在运行时覆盖用户替换的字库。其他嵌入资源和 profile 保持原输出。交付核对双版资源哈希与程序集资源清单。

## 2026-12-14 本轮变更与验证

仅 Melon 编译引用其已有 Mono.Cecil，安装不复制额外依赖。验证两种加载器编译及引用隔离。

## 2026-12-14 启动映射

构建优先生成 ProfileTool，再以 Csc 编译独立运行时，模板化后嵌入单个宿主 DLL。两加载器分目录输出，正式配置共用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

构建时独立展开两套命名表。BepInEx 传入 LayerCanvasInteropDir 后以新包装程序集额外编译 IFCE.LayerCanvas。仅编译选中的条件分支，运行时仍严格校验实际引用和输入重写。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

LayerCanvas 根据 Loader 选择 Game/Il2CppGame 和 Data 引用，沿用双模板，校验引用并传递加载器名称。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
