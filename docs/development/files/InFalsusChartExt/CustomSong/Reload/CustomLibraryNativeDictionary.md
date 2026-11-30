# CustomLibraryNativeDictionary.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNativeDictionary.cs`
> SHA256：`A8837C491DB37A370D559B2865AC184ABA5D99FEE47C63DED4443D8D78BC45EF`
> 代码行数：169

## 职责和原生访问

仅为完整热重载候选容器操作已有封闭AOT Dictionary值键/值数据；构造从实际字典对象取得class，验证Dictionary`2、Add两个参数均原生值类型，按真实metadata取已有.ctor/Add/GetEnumerator/get_Count。CreateEmpty分配同一class的新字典并调用构造，不改变原容器。

Count用runtime_invoke返回的Int32盒验证真实原生大小4并单次拆箱；Add检查键/值class与实际参数一致后各拆箱一次，调用已有Add，完整保留引用字段/原生写屏障，避免宿主泛型自动封送嵌套值类型。ReadEntries先核调用者的上限，原生枚举MoveNext的Boolean盒大小1、Current为值类型KeyValuePair，使用其get_Key/get_Value取已装箱值；不凭偏移手拷贝引用字段。终结必须调用实际枚举Dispose，Count/枚举版本变动或形状不符直接拒绝候选。

## 生命周期、预算与失败

所有字典/枚举/entry盒由Il2CppSystem.Object强引用保持，在使用原生指针期间GC.KeepAlive；不保存裸指针当所有者。方法返回空值只允许明确void调用，任何IL2CPP异常由RaiseExceptionIfNecessary传播至目标重载事务。此模块不自行写highscores/history/导航字段，不调用TryUpdate，不创建未存在的原生泛型实例。调用者需先将容器和副本/盒规模加入综合预算并传maximum，最多200万结构保护不代表512MiB准入已满足。

## 证据、测试、三项与回退

已有匹配GameAssembly及score-container-methods.json确认GameResultKey/GameResultV4字典及枚举AOT方法；当前为桥源码，实际双loader runtime_invoke尚未执行。需在后续事务中验证官方值/引用字段保持、全部发布点故障恢复、原生枚举/类型不符局部失败。通用性按已有封闭值字典，耦合限重载桥，不改原容器/原版方法；仅手动准备O(n)复制，无帧扫描，容器预算由外层约束。完整回退901daede及before ZIP/bundle；未部署/游戏启动。

完整自查增加候选准备期间变更门禁：native reference写集在退役前/发布前校验原owner；DLC可用表、导航、highscores原字典版本也核同实例原位修改，拒绝覆盖最新官方状态。字典ReadEntries同时核首末Count/version；导航副本EstimatedBytes、实际四文字行数及授权表条目计入联合账本，再交给成绩预留，不再分别漏算并存副本。退役标志区分准备失败与已销毁旧运行纹理的恢复。T10/T13/T14/T15追加版本变化/联合超额。
