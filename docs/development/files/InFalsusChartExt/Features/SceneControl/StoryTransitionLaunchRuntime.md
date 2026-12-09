# StoryTransitionLaunchRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/StoryTransitionLaunchRuntime.cs`
> SHA256：`6D5E748EA71BE63EA19CBF918AF5A93C5CA9300D4C182DEE084A8CB30B0502B3`
> 代码行数：1082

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
