# LinkPlayVersionCompatibility.cs

## 2026-12-02 原生兼容识别

在旧加载器属性门禁前，只读检查真实GetSong所调用的程序集定位方法及其IL：AppDomain.GetAssemblies、SingleOrDefault<Assembly>、Assembly.GetName().Name与InFalsusChartExt的精确比较。验证当前Extension的数据/启动反射合同后，新结构只记录原生兼容，不安装Harmony补丁、不调用第三方查询或启动。旧Melon/Bep门禁继续走既有完整结构匹配，不按LinkPlay版本号分流。

识别状态按程序集持有，重复安装及第二个程序集拒绝；卸载同时清空原生识别和旧补丁归属。反射仅装载时执行，帧内无扫描/分配。测试映射：真实0.3.19与0.3.16、旧Bep、未知定位结构/错误程序集名/多程序集、卸载重装；实际联机仍由用户验收。

> 源码：`InFalsusExtension/InFalsusChartExt/Compatibility/LinkPlayVersionCompatibility.cs`
> SHA256：`556E685D96F3EA84923A774ED79C56BE2CC4B7B5EE35BB0C6DE2710E2F6E4F1F`
> 代码行数：373

## 职责、数据流和生命周期

独立兼容模块仅替换LinkPlay自身版本谓词的唯一字符串相等调用。按实际程序集/适配器/属性来源/完整IL结构识别，不按LinkPlay版本号、文件hash或lambda编号；Melon程序集属性与Bep插件类型属性分别校验。原精确相等行为保留，只有实际0.5.0/期望0.4.0且合同通过时兼容。初始化先订阅AssemblyLoad再枚举，专属Harmony所有者与同步门禁处理晚加载、重复和卸载；不匹配或冲突局部拒绝，动态值走英文ASCII日志。不写原DLL/真实属性/曲库，不接管GetSong/启动。反射与IL仅初始化，Compare常数工作；实际真实样本/负例/双构建待验证。

## 所有权、性能和测试

只持有本模块目标/补丁/订阅，失败不卸载他人补丁；完整回退原901daede及本轮before。LinkPlay L01—L12/统一组合回归为测试映射，目前实现待验证，非实机通过。源码和此文档同提交，README/Converter/第三方DLL不改。

结构匹配另核三个拒绝分支的真实目标、属性参数来源及局部变量数据流；不因操作码外形相似就误补。Read将原始分支偏移解析为指令身份，Transpiler从Label重建同一关系，名称/token/局部编号不作为白名单。

跨编译器支持已核验的false尾块折叠为一个或两个两种同语义布局；所有拒绝分支仍必须指向明确的false返回块。ConstructorArguments的Count/Item声明类型严格为对应泛型集合。

## 2026-11-30 卸载隔离边界

Uninstall在先禁用比较、撤销AssemblyLoad后，局部捕获专属Harmony清理异常并输出必要失败日志，finally释放本模块引用；不把兼容清理失败传播为整个Mod卸载失败，也不卸载他人的补丁。即使原补丁未撤成功，Compare在_compatible=false时保持原精确比较。故障测试需覆盖清理失败分支。

## 1.0.0 与历史版本适配

原生发现合同照旧识别。历史 0.5.0 → 0.4.0 的属性比较补丁在 1.0.0 保持停用。原有比较继续由 LinkPlay 自己执行。

## 2026-12-14 启动映射

查询宿主的版本属性，业务类型仍从绑定后的运行时读取。未变更外部模组版本要求，未验收第三方联机。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
