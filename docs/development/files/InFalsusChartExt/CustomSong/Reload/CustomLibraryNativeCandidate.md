# CustomLibraryNativeCandidate.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNativeCandidate.cs`
> SHA256：`EEB84DF0B08489CB85E22223B002AA9856DEC08CD4AF161263C1B14DBF4F1F86`
> 代码行数：447

## 完整私有原生候选构建

完整复制本Mod首次安装的模板选择、四难度SongInfo、PackInfo、逻辑/Parser封面别名生成与模板绑定方法，来源SHA与复制边界见native-candidate-copy-origin.json。新候选只写私有ScriptableObject SongData与新数组，不触活跃data、installed索引、成绩或文字。官方前缀取当前对象值并按初始边界与所有者验证，不能倒回启动进度；旧custom别名数量/每行索引必须与LibraryOwnership一致，未知所有者拒绝。构造新runtimeID不改原图的源语义；AppendJackets唯一复制边界变化为Ownership绑定真实目标data指针，而非临时scratch指针。Dispose只销毁私有ScriptableObject，已发布数组必须由外层真实data/候选强根持有。构造先按官方前缀/歌曲/难度/曲包规模做综合预算准入，仅建立惰性步骤；Advance按2ms调度目标在每首/包/数组复制批次间让出。单次原生对象/数组动作不可中断，2ms不是硬实时承诺。尚未接生产调用。

## 验证、三项和回退

测试映射T01/T04/T06/T07/T10/U03：官方对象/别名保护、同长度换库、每难度模板、未知所有者拒绝及失败无活跃写入。当前只实现待双构建/真实IL2CPP验证，不能称整库已发布。通用性按全部歌曲/别名和代次，无谱名特判；边界只自有新对象；性能需外层512MiB账本与2ms调度约束，实际尚未测。完整回退901daede/before ZIP/bundle，未改游戏/部署/远程。

## 2026-11-30 分阶段推进与线性别名数组

Build是自有受控迭代器，保留完整模板/ID/四难度与别名语义，Advance有明确IsComplete/Dispose终态；取消或异常运行finally销毁私有scratch，正常完成保留至外层明确释放。8192字节/新歌、1024/难度与曲包、256/官方行的保守结构预留连同活动/候选冻结和256MiB临时预留一并检查；其它文字/成绩副本仍由外层另计，不把此估算冒称整个进程上界。

AppendJackets用托管列表收集完整相同顺序的selector/chart别名，最后各分配一个原生数组，去掉逐别名Append导致的平方临时数组；四个官方模板条目先查一次缓存，ID冲突/重复Parser别名规则保持。FindChartJacket接只读列表，原字段构造和所有权索引对应最终数组位置。Copy-origin差异已更新，接入前需语义对照/隔离检查和实际双loader验证。

## 2026-12-17 Steam 1.5 首轮

新谱师字段使用字符串数组，空槽建空数组，有署名时建立单元素数组，旧版沿用字符串。初始化和候选库一致。
