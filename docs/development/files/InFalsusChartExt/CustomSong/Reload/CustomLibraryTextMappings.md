# CustomLibraryTextMappings.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryTextMappings.cs`
> SHA256：`5CD53C76DA38D2C533C50087226DCA5E6686FF13D5F35F750509A03D1A9AA172`
> 代码行数：159

## 职责、数据流和方法

只为目标完整重载复制四个显示表：包标题、曲名、作者、封面作者。构造从旧已安装Plan取得明确custom RuntimeId集合，拒绝重复身份；Clone在新StringTypeMapping对象中复制所有非旧custom行，原表对象、Ids/IdValues/IdStr及原derived Mapping不动。列表数量/上界不符拒绝事务。IdStr为空的可选辅助列表从同一保留值English建立完整候选列表，完整原值表则逐项保留，null仍null；旧快照不变。

ReadTextValue用真实已有List<TextMappingValues>.get_Item及runtime_invoke取得已装箱原生值，核class后只用指针包装一次，避免嵌套值类型连续装箱。写候选IdValues时Bep走已验证BepInExValueTypeListBridge，Melon沿原Add。原Ids枚举值为实际blittable PackId/SongId，字符串只借用不可变引用。新对象_TZA只建自己的derived Mapping。

Publish只通过预先完整捕获的NativeState替换四个引用，再调用既有DisplayMetadataInstaller写本代新行；不能先发布其中一表就称换库完成。外层还需捕获DynamicStringMapping派生_pAb及所有原生写集、全阶段回滚和新菜单重建，当前未接生产事务。

## 所有权、性能、验证和回退

四候选对象持有自己的列表/derived字典，旧原生对象有快照GC根；所有失败传播给目标事务。每表最多10万行只作结构保护，外层仍须把四份副本规模纳入512MiB综合账本。通用性覆盖同ID文本修改、语言与删除/新增；只处理本Mod拥有ID，不改其它表/源文件；O(n)发生在主动准备，不逐帧复制。验证T04/T06/T07/T10/U03及两loader真实装箱/保存恢复待后续，当前仅源码。完整回退901daede/before ZIP/bundle，没有实际游戏/缓存/部署/远程写入。

## 目标完整派发表与候选填充

已新核当前原生OnAfterDeserialize完整254行（0x48ADE0），派发表固定16槽，四目标槽为1标题/2作者/6曲包/14插画。准备时复制原16槽，仅换四候选，未重跑所有表的_TZA以免修改未拥有表。私有ScriptableObject承载四个新mapping供完整现有DisplayMetadataInstaller.Apply填新行，finally销毁scratch；候选对象有独立强根。Publish只写预捕获四表+_pAb，无原位改旧表，不通过普通反序列化Hook重放旧plan。Prepare调用现有Apply仍有多次索引重建成本，不能宣称硬2ms，后续预算/性能自查需列出。

性能修订：撤去私有scratch/逐行重建Apply路线，完整复制原新行语言取值/loader写入分支为自有AddText；旧custom已滤去后新ID仅允许追加，HashSet拒绝未知所有者撞ID，四derived映射每表一次重建。语言回退/IdStr/null/真实TextMappingValues插入保持，避免IndexOf和每行_TZA平方成本。正文旧scratch描述为中间历史，以本节为准，当前真实代码已移除scratch。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0103`, `IfceRef0052`, `IfceRef0185`, `IfceRef0186`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
