# CustomLibraryNavigation.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNavigation.cs`
> SHA256：`C3D9C494DF487D0520CBFC3FE298474E25861F1ED8574E6B7C41A29BC3B5C1A2`
> 代码行数：200

仅为手动重载重新绑定GeneralSaveState的LastSelectedPackId和PackIdToSelectedSongId；读取真实metadata和已有封闭原生值字典，不调用缺键会写入的导航getter。构造复制非旧custom项，custom包/歌按已安装逻辑ID映射新runtime ID，删除项采用原版Invalid。保存旧两字段强根，不冻结其它一般存档。Publish验证save owner/两字段未变，以新读取GeneralSaveState盒写两项后写回，保留官方最新无关字段；Restore重新读取当前值再只还原两项，故不回滚教程、DLC、角色或设置。

原生字段/ushort大小和ID class严格检查，单次拆箱；错误传播事务，不吞恢复失败。复制前计入512MiB综合预算，手动O(n)，无帧扫描。T13/T14覆盖保存所有者变更、同ID重排、删除/空库和写失败回滚；真实IL2CPP待用户验证。完整回退901daede/before；目前未接生产发布，不改实际存档/游戏。

完整自查增加候选准备期间变更门禁：native reference写集在退役前/发布前校验原owner；DLC可用表、导航、highscores原字典版本也核同实例原位修改，拒绝覆盖最新官方状态。字典ReadEntries同时核首末Count/version；导航副本EstimatedBytes、实际四文字行数及授权表条目计入联合账本，再交给成绩预留，不再分别漏算并存副本。退役标志区分准备失败与已销毁旧运行纹理的恢复。T10/T13/T14/T15追加版本变化/联合超额。

## 2026-11-30 引用字段 ABI 纠正

当前 GameAssembly 的 il2cpp_field_set_value 引用分支直接接收对象指针，不接收指针缓冲地址；getter 则必须接收输出缓冲。引用写入已改为 (void*)pointer，保留类型/owner/写屏障/强根/回读和全写集恢复门禁。PackId 与 GeneralSaveState 仍传实际拆箱值缓冲，不套引用参数规则。

独立核验：当前 PE 未修改 setter/getter 机器码隔离仿真26项通过（五类非泛型引用与Int32/Int64）；正确合同夹具先复现旧代码失败，再验证实际发布源码。导航由实际双版候选IL区分引用/值缓冲，模拟不等同Unity/GC或真实导航执行。局部纠错无新循环/分配，原谱/语义不变；实机重载与往返待验。6b8a116/ADA024AB是已知失败前像，仅用于追溯；完整正式安全资产和消费者备份仍保留。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0012`, `IfceRef0043`, `IfceRef0044`, `IfceRef0180`, `IfceRef0181`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

读取新版 SingleFileSaveDataV4 导航上下文，保留原有选中状态处理范围。

## 2026-12-18 失效选曲与 TRACKMOVE 临时诊断

准备阶段从 OfficialBaseline.Packs 建实际 ID 集合，特殊列表 PackId.Invalid 保留。RequireCustomId 拒绝官方或保留编号碰撞。KeepOtherSelection 仅复制现存官方及特殊列表，拒绝官方选自制歌，失效包不迁移到复用编号。只在构造候选时增加按包计预算，保留旧计划按逻辑身份映射、发布前版本与归属校验、失败回滚。验证稀疏包号、无自制包、残留键、真实冲突及发布取消。
