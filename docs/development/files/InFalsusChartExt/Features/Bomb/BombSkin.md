# 普通 Bomb 自有姿态

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Bomb/BombSkin.cs`
> SHA256：`1266DA259872297F46B46B8439E55312291DAAE8666BEBBD9B2F8F3FC88482C9`
> 代码行数：892

BombPlan 在现有判定载体之外拥有四套可见模板。CollectActive 先按原计划、判定终态和现有速度窗口选择请求，然后以原中心或侧轨锚及现有飞行距离调用 GroupPointFlight.Apply。只提交自有 Position，保留原角度、缩放、_ybA、材质、原选择/计分与回池。零角和零深沿原结果。原 span<0 的可见门仍由既有 Bomb 合同负责。

热路径只给已经可见的 Bomb 增一次组姿态查询，使用值类型；无额外扫描、对象或材质创建。验证覆盖中心单/宽和双侧、非零组、零角/零深、同组与普通对象及退出重进。真实帧耗和像素纳入全版用户验收。

普通中央 Bomb 的现有 _ybA 沿该类原有的 Tap 模板透明度接口 OwnedTapAlpha 提交。逻辑组 0 保持原 TapState。游戏侧的侧轨 Bomb 与纯视觉 Bomb 暂无连续 Alpha，普通 Tap 的侧轨实现不改变 Bomb 的渲染资源或判定。
