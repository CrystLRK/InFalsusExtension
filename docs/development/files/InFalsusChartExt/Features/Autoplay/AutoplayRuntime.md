# AutoplayRuntime.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplayRuntime.cs`
> SHA256：`44C44FCF82F252949D7A3C2ECEB26A828C2A587697863D4F4CDB6D52F501ED60`
> 代码行数：589

会话 All/Ground/Sky 互斥范围叠在 Off/Auto/Engine 上。Sky 进入或退出仅在 RD、Engine 自有地面槽均无成功写入待收尾时处理；忙时不改范围。Sky 不调用旧整表释放，Auto outcome 在读取原生槽前只允许 Type 4/5，managed 独占天空仍由原所有者。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。

ENGINE 接管天空输入时向扩展设备动作订阅清理缓存。只有从该状态进入或退出时执行，GROUND ONLY 保留玩家控制，其他自动档保持各自取输入方式。此处只完成扩展 Skynote 动作入口。

ENGINE 全量和 SKY ONLY 先取得当前 GameScene 的键盘接收器租约，才合成输入或扩展自动结果。GROUND ONLY 沿原输入路线。局切换及模式关闭释放租约。

回放局的天空判定不启用自动游玩的输入。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-13 HUD、自由地键和自动游玩

传递本次判定时钟给游标，区分更新和判定入口。保留模式和回放分流。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0012`, `IfceRef0021`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0084`, `IfceRef0222`, `IfceRef0223`, `IfceRef0224`, `IfceRef0233`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-14 自制评级

Enabled 或 Mode 开启 Auto / ENGINE 即取消当前评级资格，关闭不恢复旧资格，不影响原计分选项。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。

## 2026-12-17 Steam 1.5 首轮

按新包装器映射判定时钟，读取秒值并保留调用方的毫秒换算，原有状态和退出清理不变。

## 2026-12-18 本机临时性能诊断（仅 IFCE_LOCAL_PROBE + BEPINEX + LAYER_CANVAS，复测后撤下）

ApplyInputs 两入口按 judgePass 分计，包含门禁返回。只计时，不采集输入或判定结果。核对普通 Auto 与菜单阶段。
