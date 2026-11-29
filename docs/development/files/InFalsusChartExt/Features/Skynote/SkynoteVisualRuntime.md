# SkynoteVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteVisualRuntime.cs`
> SHA256：`60DC24964942A2B7121BAFF0004218D4973F2A9528865F6EAB4995421086E9F9`
> 代码行数：209

## Skynote 当前实现（2026-11-29）

完整Skynote视觉所有者：按组W(start)排序/二分可见区，不逐帧扫描全谱；固定天空平面，支持隐藏/noinput/noclip与预卷负速时钟。自有共享纹理/材质/网格和峰值复用池，嵌入透明图经已验证Unity原生解码封送读取，白色顶点/透明材质。切谱先同步停用所有本模块物件再延迟销毁并释放共享资源，避免重进同帧残影；不动原版对象池。失败停用当前代并限量英文日志。测试映射资源回读/三首运动测试/暂停返回/双loader；实际画面性能仍待实机。

## 类型、方法与配置入口

- 第9行：`internal static class SkynoteVisualRuntime`
- 第11行：`private sealed class Group`
- 第14行：`internal readonly List<Entry> Entries = new();`
- 第16行：`private sealed class Entry`
- 第21行：`private sealed class Visual`
- 第31行：`private static readonly List<Group> Groups = new();`
- 第32行：`private static readonly Dictionary<long, Visual> Assigned = new();`
- 第33行：`private static readonly List<long> Dead = new();`
- 第34行：`private static readonly Stack<Visual> Pool = new();`
- 第41行：`private static readonly int ColorId = Shader.PropertyToID("_Color");`
- 第42行：`private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");`
- 第44行：`internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)`
- 第117行：`private static void Prepare(SkynotePlan plan, IntPtr track)`
- 第135行：`private static int LowerBound(List<Entry> values, double time)`
- 第146行：`private static void EnsureResources()`
- 第184行：`private static Visual Create(Transform parent)`
- 第197行：`internal static void ResetForChartSwitch()`
