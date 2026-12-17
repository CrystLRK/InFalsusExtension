# SongLibraryInstaller.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongLibraryInstaller.cs`
> SHA256：`EB2C45DD35E167A7E641F026D9243159AD5C9A860D7577D5A08CA08FEE796272`
> 代码行数：733

## custom一次性原生安装与模板绑定

Tick等待迁移/单次启动验证、DataAccess三份资源和CustomSong能力，按原有重试时间推进；空库也在DataAccess可用时建立OfficialBaseline再MarkInstalled。Install在首次追加前记录官方边界，校验ID/ushort容量与Jacket hook，用官方SongInfo结构模板构建custom四难度SongInfo及PackInfo、封面逻辑/Parser别名和所有权；SongSelect已缓存时拒绝late resize。写入前原SongDataInstallSnapshot保护引用/文字长度，按既有顺序更新文字和两个封面缓存、native数据反序列化，登记封面、发布验证库后初始化Mod成绩。FindTemplateSong/BuildSong/FindTemplateChart/BuildPack/AppendJackets/AssignChartTemplates仍原算法；普通原版不改。ReapplyDisplayMetadata防递归，ApplyPackAssets独立局部失败；UpdatePreviewForChart/Selection只改当前自制SongInfo片段。ResetInstalledSongInfo同时清本Mod模板索引与会话官方边界；不会把旧数据对象身份带入重新启用。此安装器仍只用于首次安装，不作为热重载发布体、不把其仅截断文字快照当整库回滚。

## 生命周期、性能和验证

仅custom启动/明确事务使用，原生数组/模板由实际数据对象持有，自有索引由Mod会话清理。三项：按全部已安装计划/空库/重复进入适用；不改原版方法，未知所有者拒绝；初始O(n)数据构建/验证，正常帧不重复全库扫描。测试映射热重载T01/T05/T06/T07/T10/U03；新边界待隔离检查/双构建，IL2CPP运行与实机未通过。源码/文档同批；完整回退901daede/before ZIP/bundle，无实际游戏/缓存/部署/远程写入。

## 目标重载绑定

新增ReloadBinding只由整代事务构造/调用，捕获旧自有运行引用/字典，提前建新代索引。Publish核原所有者后同代替换，Restore归还旧映射；不触Generations提交/原版算法或普通启动。Runtime同时保存原validated/prepared/plan/installed/report及Mod选择；Installer保留官方基线，不调用ResetInstalledSongInfo清除它。只有最终菜单就绪才能提交资源代，任何中途错误需逐项恢复。O(n)在主动准备，纳入外层综合预算；T13/T14原生及所有权故障仍待验。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0053`, `IfceRef0054`, `IfceRef0055`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

新谱师字段使用字符串数组，空槽建空数组，有署名时建立单元素数组，旧版沿用字符串。初始化和候选库一致。
