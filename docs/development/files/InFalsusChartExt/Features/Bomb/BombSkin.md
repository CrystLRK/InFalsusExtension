# 普通 Bomb 自有姿态

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Bomb/BombSkin.cs`
> SHA256：`570C173D5287E93E115645E393352C79692BEAD2603B1015A86A80A4DA8043F1`
> 代码行数：885

BombPlan 在现有判定载体之外拥有四套可见模板。CollectActive 先按原计划、判定终态和现有速度窗口选择请求，然后以原中心或侧轨锚及现有飞行距离调用 GroupPointFlight.Apply。只提交自有 Position，保留原角度、缩放、_ybA、材质、原选择/计分与回池。零角和零深沿原结果。原 span<0 的可见门仍由既有 Bomb 合同负责。

热路径只给已经可见的 Bomb 增一次组姿态查询，使用值类型；无额外扫描、对象或材质创建。验证覆盖中心单/宽和双侧、非零组、零角/零深、同组与普通对象及退出重进。真实帧耗和像素纳入全版用户验收。
