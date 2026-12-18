# LayerCanvasNames.json

> 源码：`InFalsusChartExt/Binding/LayerCanvasNames.json`
> SHA256：`F79BE9728DAE225F3B9C026D5DFDFC9765EF564D39FA020307918FFCA308E25B`
> 代码行数：603

## 2026-12-17 Steam 1.5 首轮

构建时独立展开两套命名表。BepInEx 传入 LayerCanvasInteropDir 后以新包装程序集额外编译 IFCE.LayerCanvas。仅编译选中的条件分支，运行时仍严格校验实际引用和输入重写。

## 2026-12-17 1.5 包内列表、界面与加载页

仅新模板补充包内列表入口、设置输入、模态、过渡和街机查询。BepInEx 664 项。保留游戏与元数据双哈希、旧 Profile 及尚未放开的 SCREEN。用三套实装包装接口回绑。

## 2026-12-17 1.5 进谱闪退修复

1.5 移除 IfceLookup0157，保留 IfceRef0131 和 IfceRef0406 正向调用。BepInEx 模板表 663 项。核对生成表及三版投影，旧模板两表不变。配置与 DLL 同步替换。

## 2026-12-18 判定字和界面输入

为自有 LayerCanvasButton 的限制组登记、滚轮回调属性和委托类型增加编译标识，按两档原生包装器签名验证。
