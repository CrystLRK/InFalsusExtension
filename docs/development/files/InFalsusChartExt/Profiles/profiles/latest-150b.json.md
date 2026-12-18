# latest-150b.json

> 源码：`InFalsusChartExt/Profiles/profiles/latest-150b.json`
> SHA256：`B19C21BCED5074E2D789D357D4DD12EDC0DC1EB13B9DDB086D07C25DF60F713C`
> 代码行数：4723

## 2026-12-18 Steam 1.5.0b 与 SCREEN 复测

Steam 构建 27494335 使用 LayerCanvas 和 BepInEx 的 663 个绑定。按声明类型更新进谱结构末尾字段读写，核对 38 个入口、备用泛型和重演路由。12 组 SCREEN 依赖共 30 个包。1.5.0b 未验证 MelonLoader。

## 2026-12-18 Steam 1.5.0b 五项修订

按 Steam 27494335 重取 Availability.bodyHash 以及 Replay 的 measure、integrate、begin、take、end、sort、loot。保留列表访问位置、真实档位过滤、回放存档保护及前导校验。仅本档临时打开 traceTrackMoveFeedback，复测后撤掉。

## 2026-12-18 判定字和界面输入

按当前包装器为界面注册补充限制组方法、滚轮委托和属性共三项映射。保留所有已有绑定和地址，验证模板精确匹配。判定字临时采样已结束。
