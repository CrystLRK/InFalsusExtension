# 普通 Bomb 自有姿态

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Bomb/BombSkin.cs`
> SHA256：`B2948826B70E2844D1EB1F4ED29FA6205F775269084490D2407BF34891729D06`
> 代码行数：892

BombPlan 在现有判定载体之外拥有四套可见模板。CollectActive 先按原计划、判定终态和现有速度窗口选择请求，然后以原中心或侧轨锚及现有飞行距离调用 GroupPointFlight.Apply。只提交自有 Position，保留原角度、缩放、_ybA、材质、原选择/计分与回池。零角和零深沿原结果。原 span<0 的可见门仍由既有 Bomb 合同负责。

热路径只给已经可见的 Bomb 增一次组姿态查询，使用值类型；无额外扫描、对象或材质创建。验证覆盖中心单/宽和双侧、非零组、零角/零深、同组与普通对象及退出重进。真实帧耗和像素纳入全版用户验收。

普通中央 Bomb 的现有 _ybA 同步接入 OwnedCentralTapAlpha，按当前请求的非主逻辑组和同帧谱时从 ChartExtState.GroupAlphaAt 读因子。中心单宽/跨宽模板沿同一拥有者的实际视觉输出，重用 Popper 的单层材质门控。主组 0 直接提交原 TapState。左右侧翼及纯视觉所有者仍沿当前专有路径。此提交在 Popper 的 0437182/efd3933 之后合入。
