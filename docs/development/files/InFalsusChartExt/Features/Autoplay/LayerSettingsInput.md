# LayerSettingsInput.cs

> 源码：`InFalsusChartExt/Features/Autoplay/LayerSettingsInput.cs`
> SHA256：`2AD023D9DCA20A071103668439C4452E9343EF19A5EBD259C73B20A5AC95E24C`
> 代码行数：406

## 2026-12-17 1.5 包内列表、界面与加载页

1.5 不注册旧设置面板补丁。以当前游玩页、原始共享接收器和相机反投影四角，给独立按钮注册 LayerGroup 和确认、悬停、取消。库和 B30 单独阻挡输入，退页失焦撤键与组。测试不同分辨率与下拉。

## 2026-12-18 判定字和界面输入

Build 先登记边距接收组，再登记按钮，最后登记同矩形的原生过滤组，列出自有接收组和按钮。原生先移除过滤命中，真实按钮无过滤表。消费按下、悬停与滚轮，导航按命中与捕获，侧栏放行 Esc。视口与焦点失效释放。静止时不重复查询手势归属。验证中心、边距和关闭。

## 2026-12-18 镜像、头部方括号与面板输入

1.5 系 Build 通过 ProjectBounds 取当前按钮和面板的投影，Margins 按行扣除按钮并合并边距。只给空白分区接收组，按钮回调独立，过滤组只限制后方，首槽仅注册一次导航。空目标保留全视口窗口。重建或退出 Dispose 释放节点与导航。布局计算限创建时，控件固定上限随现有面板。验证 B30 开关、逆序命中、失焦、失败清理、滚轮、拖出、Esc。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 Il2Cppifapp.Game.Input, Il2Cppifapp.Game.Scenes, Il2Cppifapp.Game.UI.LayerCanvas, Il2CppLowiro.LayerCanvas, Receiver, Button, ButtonFlags，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
