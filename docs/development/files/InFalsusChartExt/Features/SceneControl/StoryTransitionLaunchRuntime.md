# StoryTransitionLaunchRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/StoryTransitionLaunchRuntime.cs`
> SHA256：`7F6406D9592FF6B42923DEB287E3F485C1E942F444F4E9A9BE9EDD5145FDA0D2`
> 代码行数：1100

## 自制谱原生重演接入

自制谱在已有重演入口内使用同一个原生 CoreScene 挂载真实重演场景。请求附加曲库代次和实际 BaseName，原 StoryIdentifier 保持空、对决清空。原 Loaded 回调捕获唯一控制器，沿现有入口验证按下开始实际传回的最终负载，旧原谱重演身份仍为原 StoryId。

本地媒体由 OwnedCustomReplayIntro 管理。准备期间检查选曲身份，提交 _pP／Core _cj 时仅在持有视频的请求中订阅一次原生场景加载事件，以此次负载和原加载句柄验证 Start 接管资格。正式 Loaded、异常和重演退出会清除订阅。

剧情重演独立请求所有者：按明确自制谱和已确认重演开关复制原挑战/辅助游玩/剧情退出返回流程，保存请求源handle/实例与完整payload，保留视频/BGA、原模式与玩家操作权，晚回调核本请求。各TryStartReplay/TryHandleChallengePlay/Key/ResultsLeave、TryClaimReturn、Tick与Reset按原合同负责接入/输入恢复/原生根清理，不全局改正常剧情。

本轮只新增只读HasReloadBlocker=_current!=null，供完整重载入口保护仍有重演请求，不取消/清空或改写正常重演。请求未收束时按钮拒绝；T01/T11交叉验证。无新帧扫/状态写入，before/901daede完整回退。当前尚未实际验证新热重载/菜单，不改游戏安装。

## 本轮显示修订

真实自制重演场景回调确认请求和曲库后建立两份独立外观。重演 Tick 只对持有的难度页更新谱师，卸载或请求释放即回收配色及谱师。

## 大卡数字与重演补字

自制重演请求在同一场景归属检查中准备标题及片头，原已就绪标记保护较晚的字体补救。卸载或取消只归还本请求的字体引用。
场景观察注册失败时，原版重演加载仍继续，标题可在真实场景就绪后按当前曲目补字。

## 片头画幅、内嵌音轨与重演界面

从已核验的目标 sceneLoaded 提前准备右栏，保留已加载回调补偿。当前自制请求在原重演难度刷新时局部发布角标，退场统一释放。

既有重演请求接入原版曲目的分档署名。界面、播放与返回继续由现有重演状态处理。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0008`, `IfceRef0009`, `IfceRef0012`, `IfceRef0033`, `IfceRef0035`, `IfceRef0043`, `IfceRef0044`, `IfceRef0056`, `IfceRef0057`, `IfceRef0063`, `IfceRef0064`, `IfceRef0065`, `IfceRef0066`, `IfceRef0067`, `IfceRef0068`, `IfceRef0069`, `IfceRef0070`, `IfceRef0071`, `IfceRef0072`, `IfceRef0073`, `IfceRef0075`, `IfceRef0076`, `IfceRef0077`, `IfceRef0078`, `IfceRef0079`, `IfceRef0080`, `IfceRef0081`, `IfceRef0082`, `IfceRef0083`, `IfceRef0084`, `IfceRef0085`, `IfceRef0086`, `IfceRef0087`, `IfceRef0088`, `IfceRef0097`, `IfceRef0109`, `IfceRef0116`, `IfceRef0117`, `IfceRef0126`, `IfceRef0134`, `IfceRef0135`, `IfceRef0146`, `IfceRef0147`, `IfceRef0157`, `IfceRef0173`, `IfceRef0174`, `IfceRef0176`, `IfceRef0357`, `IfceRef0358`, `IfceRef0359`, `IfceRef0360`, `IfceRef0361`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新版本场景与演出接口映射自制过渡调用，保持原有请求作用域。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
