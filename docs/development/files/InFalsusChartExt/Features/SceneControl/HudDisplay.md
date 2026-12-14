# HudDisplay.cs

> 源码：`InFalsusChartExt/Features/SceneControl/HudDisplay.cs`
> SHA256：`55D24DD20EF18E400780C66A8A3328F2868B4DBD5ED2343133A7992B44C16F8E`
> 代码行数：137

## 2026-12-13 HUD、自由地键和自动游玩

解析模式 7。每组按时间与源序建立过渡，二分求当前透明度。按场景绑定渲染器，保留歌名遮罩，恢复满值或换局释放。

每代 Prepare 先释放旧层，再与 SCREEN 共用 CustomPreparedBindingScope.SuppressOwnedScreen。仅限制演出，不删除事件或改变谱尾。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0034`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
