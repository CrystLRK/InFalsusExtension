# SpecialScreenRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/SpecialScreenRuntime.cs`
> SHA256：`321C4EA5DC042E670ADBC88E09EECB190168DB3106F4131B4DA9331FA6DDAAB4`
> 代码行数：175

## 1.0.0 自制谱异象

Ensure 更新谱代与源计数后检查已安装的自有门控。关闭异象的标记谱跳过全部 SCREEN Set、Stop、Clear 的时间线收集与资源预热。所有作者条目仍交起曲和玩法尾端等既有读者。正常谱沿原排序、退役和回跳逻辑，无新增每帧扫描。

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。

## 2026-12-18 天空区底色与 SCREEN

Ensure 保留新语句和异象门控。Tick 在校验来源发生变化时重放有效状态，保留当前时钟、互斥及顺序。退出 DropOutputs 先注销图再释放资源。 复测 PRISM 四档、倒退、切谱和关闭。

1.5 无后处理的谱无需注册图。注册或图提交失败单独停用后处理，背景资源照常释放。

## 2026-12-18 Steam 1.5.0b 与 SCREEN 复测

限 1.5 系自制绑定。对 chronophobia.crash 和 memoire.crash 按谱代各留一次结果，时间线推进后读取目标，清空或退场时交代未提交状态。临时诊断在复测取证后撤除。

## 2026-12-18 Steam 1.5.0b 五项修订

结束两项 crash 临时验收记录，释放时不再输出 ScreenCrash。时间线重放、来源准入与退场清理保持。
