# SkyColorRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyColorRuntime.cs`
> SHA256：`20B3FD81A85ABB979BE769510C9EB91191FC4A256E5BB671854D5CA8F9BA922A`
> 代码行数：972

## 2026-12-13 天空镜像与自动判定

原生池雷区颜色核对 NativeNoteId 和实际自有克隆地址。对象换绑或回收时只恢复仍引用该克隆的材质，防止覆盖复用对象。验证碰雷、避开、退出再进和对象复用。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0346`, `IfceRef0347`, `IfceRef0349`, `IfceRef0350`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 天空区、Line 和 SHOWTEXT

BombArea 快速路径同时检查实际克隆指针，自有克隆默认及警告颜色对应当前判定反馈。退役仅还原仍持有本克隆的对象并清理颜色缓存。验证重绑、切歌和普通天空区复用。

## 2026-12-18 天空区光纹总开关

从 SkyArea 时间线取得当前事件后以 Glow && EdgeGlow 计算有效边光。保留原始事件和 Line 独立时间线。Tick 只把活动正文池且原生 ID 一致的目标交给纯色材质，提前退出同样结束本帧，未命中的旧副本归还。

## 2026-12-18 TRACKMOVE 反馈跟随

ApplyBracketAndCursorTints 查询区域前从当前 TRACKMOVE 会话取得主游标的显示坐标。仅当前帧且身份相符的游标使用该位置。保留原始 Transform 和原始着色规则。
