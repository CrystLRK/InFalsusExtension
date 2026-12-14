# PracticeRuntime.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeRuntime.cs`
> SHA256：`9B74104074C9DCF978CD63F98F35F84DE90A85F94D39110E2E287C1BF778AE9A`
> 代码行数：369

实际选曲 Practice 按钮按现有节流提供自制或原曲访问。共用独立访问发布负责准备曲谱和音频、取得原选曲输入租约、调用访视工厂及失败清理。自制回放继续使用原 TryOpenSelectedChart 签名。原曲是按钮专用的新捕获类型；正式起曲与正式成绩保持其原有所有权。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习与回放游标、预览表演

只从当前原生练习会话发布预览和已呈现时间。

## 2026-12-12 练习区间、流速与可达分

仅由当前独立练习提供轨道计时、已应用的 Line 区间与分数显示归属。其它场景无此授权。

## 2026-12-12 练习控制四项反馈修订

ScrollFor 仅返回当前练习所属轨道的纹理状态。PresentScroll 由既有轨道帧入口调用，无练习实例直接返回。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0008`, `IfceRef0012`, `IfceRef0030`, `IfceRef0033`, `IfceRef0034`, `IfceRef0043`, `IfceRef0044`, `IfceRef0057`, `IfceRef0088`, `IfceRef0150`, `IfceRef0184`, `IfceRef0224`, `IfceRef0275`, `IfceRef0324`, `IfceRef0325`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
