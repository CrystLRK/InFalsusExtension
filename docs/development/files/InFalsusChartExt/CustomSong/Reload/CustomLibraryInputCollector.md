# CustomLibraryInputCollector.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryInputCollector.cs`
> SHA256：`0AC539F379137A18B4EF78B9403D4237BA9AD2BA9651274AA93538A8899AAE3B`
> 代码行数：163

## 1.0.0 自制谱异象片头

纳入已识别难度的合法异象 MP4，按现有集合去重，跟踪合法缺失路径。镜像、完整性、回退和世代清理由既有快照负责。

## 职责和所有权

准备期只读枚举正式作者根下pack.json/歌曲if元数据，调用原独立启动发现器获取现有认可的引用；收集音频/预览/封面/背景/包素材、SPC/文字边车与screen三图片槽的清单内文件。不复制全目录或第三方资源；坏screen元数据保留原效果失败，系统IO/取消传播。Snapshot保留原相对文件名，比较发现期配置摘要与最终镜像字节，ValidateLayout检测增删元数据；后续准备任务还须完整ValidateSources。

托管准备线程运行，不操作Unity/FMOD；只处理当前库引用和1MiB清单上限/32图片。源目录/路径越界或重解析点拒绝；作者文件不改。当前新模块尚未接入启动/事务，未来测试覆盖同路径更新/清单引用/配置变动与失败。源码/文档绑定同提交，原901daede和before包可回退。

## 2026-11-30 边车范围补齐

正式引用镜像同时收录每份谱面同stem的.scene.json（包含缺失身份检测），不改SceneProgram校验、语义或启用条件。原SceneProgram.Load的定义/载荷指纹绑定保持；新增资源类型不得未核验就扩扫整个目录。
