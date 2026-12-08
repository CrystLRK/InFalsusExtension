# ReplayLibrary.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayLibrary.cs`
> SHA256：`EC2B25C439B23E2AF38721A0967D61891BDF4EFF2FE510ACD14CF125FFF02D69`
> 代码行数：79

管理两加载器共享的插件回放目录 Replays。列表保留最近 256 条并分页显示。导入接受本地绝对文件路径，复用 ReplayFile 的格式和输入载荷读取，成功后使用同目录的原子发布。普通局后续保存复用同一目录。目录、文件或兼容问题返回界面文字。
