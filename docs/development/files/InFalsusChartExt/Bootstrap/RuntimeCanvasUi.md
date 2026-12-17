# RuntimeCanvasUi.cs

> 源码：`InFalsusChartExt/Bootstrap/RuntimeCanvasUi.cs`
> SHA256：`50CFDB78D82E5A609817C5D11E91DD187B8BA1B45379E6D01642042AED11F63B`
> 代码行数：287

## 回放计分与界面（2026-12-09）

提供 Autoplay 样式的屏幕覆盖 Canvas、面板、文字和按钮。回放使用共享的鼠标点击边沿和有效按钮矩形命中，优先读 Input System，读取不到点击时走既有 Input 兼容路径。

## 回放与设置输入（2026-12-10）

增加共享鼠标进行中查询，供模态回放在按下及松手完成后交回输入。

## 2026-12-14 字形及录制诊断

所有 Canvas 菜单复用 Unity 已有 LegacyRuntime 或 Arial，移除实装抛异常的工厂调用。动态路径和输入框使用同一实例，不修改 IME 或全局皮肤。测试中文预设、文件名、重开。

## 2026-12-17 曲目列表、场景身份与失败提示

CreateCanvas 将新建节点交给 InitializeCanvas。初始化抛错时释放尚未交给调用方的根节点并重新抛出。成功路径和消费方所有权不变。核对失败与重试无悬挂根节点。
