# CustomLibraryPublishSnapshot.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryPublishSnapshot.cs`
> SHA256：`29E782FD36A585717CBF9972E410CBDF0759AEB4A468533F96E552136C046D9A`
> 代码行数：269

## 完整写集和阶段

只为目标手动热重载准备/发布/恢复；NativeCandidate必须完整且属同一ValidatedGeneration。构造捕获SongData三数组+五缓存、PackData数组/关系/可用表、文字四表+派发表，保存旧封面所有权，预建Mod运行/安装索引绑定。Advance用2ms调度目标推进完整私有缓存、文字候选、导航、无历史副作用成绩及包可用表；原native API仅用于已核字段/容器原语，不调用重置DLC的_tkA。

RetireOldRuntimeResources仅实际源卸载/延迟清理完成后调用，先恢复旧marker描述符再销毁已解码自有纹理；Publish对无消费者目标写完整引用集/新缓存，发布同代Mod/成绩/导航并注册本代封面。Restore逐项尝试新资源退役、成绩/导航/安装/运行引用与全部原生字段，恢复封面缓存并按旧镜像重建旧封面，聚合全部失败供会话禁用/重启提示，不能吞错说恢复成功。Pack样式由新/恢复菜单Awake沿当前计划重建，不放回已销毁材质数组。

Commit须菜单就绪且输入归属确认后，由外层最后调用：验证活动代、持久化成绩，再提交资源代。之后清理失败只延迟，不能回滚已提交存储。Dispose只释放准备枚举器，资源代归事务/Store，不能自行销毁活跃代。

## 授权和边界

曲包DLC要求表保持，若旧custom出现在受保护购买集合拒绝事务。候选可用字典只去旧custom派生键，保留最新官方/其它原生键，缺表/缺项沿原版默认允许；不调用授权初始化。来源完整性/输入锁/设置和真实菜单生命周期由外层闭合，本文件尚未接设置，不称热重载可交付。

## 性能、验证和恢复

候选容器预估计入512MiB，迭代分批不代表硬2ms：单次文本/原生分配/成绩文件仍不可拆。T02/T04/T13/T14/T15覆盖同数量/空库、逐写点失败、删除再加/官方历史和重复资源收敛，实际IL2CPP/Unity尚待验证。无普通游玩帧扫描/源文件改写，完整回退901daede/before/publisher_before；禁止部署/远程/启动游戏。

静态SongSelect._xr在无启动请求门禁下，捕获完整440字节字段复制体；发布新无选择载荷采用已证_IKA默认卡MissingCard/选项3/状态-1，同时移除旧SongInfo避免新ID串歌，失败归还原payload。未调用原重载按钮/清教程位。

完整自查增加候选准备期间变更门禁：native reference写集在退役前/发布前校验原owner；DLC可用表、导航、highscores原字典版本也核同实例原位修改，拒绝覆盖最新官方状态。字典ReadEntries同时核首末Count/version；导航副本EstimatedBytes、实际四文字行数及授权表条目计入联合账本，再交给成绩预留，不再分别漏算并存副本。退役标志区分准备失败与已销毁旧运行纹理的恢复。T10/T13/T14/T15追加版本变化/联合超额。

恢复授权保护：NativeState.Restore允许明确排除_gYA，先从实际当前授权表保留所有非本Mod拥有的最新行，再恢复旧custom派生行；用同一已存在AOT字典，不重跑DLC初始化。任何准备/恢复布局或预算失败都报告需重启，不盲写旧官方授权。旧运行资源退役若中途失败记录失败，不把仅重注册封面当完整恢复。T13增加退役失败/加载期间官方授权变化。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0063`, `IfceLookup0064`, `IfceLookup0098`, `IfceLookup0099`, `IfceLookup0100`, `IfceLookup0101`, `IfceLookup0102`, `IfceLookup0103`, `IfceRef0008`, `IfceRef0012`, `IfceRef0064`, `IfceRef0117`, `IfceRef0119`, `IfceRef0120`, `IfceRef0121`, `IfceRef0122`, `IfceRef0123`, `IfceRef0126`, `IfceRef0146`, `IfceRef0167`, `IfceRef0182`, `IfceRef0183`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
