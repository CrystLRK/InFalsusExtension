# InFalsusChartExt.csproj

> 源码：`InFalsusChartExt/InFalsusChartExt.csproj`
> SHA256：`23747C4A50BB3961E427D04F53664E9E78E1226F275777F7DED027E3F9AB6D8D`
> 代码行数：160

## 职责、边界与生命周期

单一Mod程序集的构建配置。仅把BuildRoot定位到工作区output/build、BepInEx核心和interop定位到references/sdk；Loader条件、引用身份、编译项、资源LogicalName及复制目标保持。没有新增原生入口、运行状态、资源所有者或每帧处理；命令行传入GameDir仍是必需的游戏版本输入。

## 验证与回退

新目录双加载器零警告零错误构建，与迁移前全部编译类型/方法解析IL和资源清单比较。源码路径调整不改变安装目录或profile读取位置。回退使用本地dev迁移前提交7c5f292及工作区迁移清单。
