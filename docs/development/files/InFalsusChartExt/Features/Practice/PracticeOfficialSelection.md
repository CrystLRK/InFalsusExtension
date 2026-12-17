# PracticeOfficialSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialSelection.cs`
> SHA256：`0A3CE51D115C12904131A7CA30BA06E998D5F57B403EFD4F22B036D6D0E61AB5`
> 代码行数：91

仅在匹配 GameAssembly 和 metadata 的当前原版、实际选曲输入栈顶、非自制曲、真实四槽且原 _sN 允许播放时提供练习。令牌绑定选曲实例、场景、曲 ID、BaseName 和槽，读前后重认身份。过期则放弃并释放未移交的私有读取结果。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `PracticeOfficialSelection`。仅决定是否允许读取官谱选曲，槽位与自制曲目排除规则不变。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0069`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
