# latest-150b.json

> 源码：`InFalsusChartExt/Profiles/profiles/latest-150b.json`
> SHA256：`D62DE20CAE2B09C44F1130864A91AA6FCBBE638EA747B4A1107E1D194E9CDF1B`
> 代码行数：4721

## 2026-12-18 Steam 1.5.0b 与 SCREEN 复测

Steam 构建 27494335 使用 LayerCanvas 和 BepInEx 的 663 个绑定。按声明类型更新进谱结构末尾字段读写，核对 38 个入口、备用泛型和重演路由。12 组 SCREEN 依赖共 30 个包。1.5.0b 未验证 MelonLoader。

## 2026-12-18 Steam 1.5.0b 五项修订

按 Steam 27494335 重取 Availability.bodyHash 以及 Replay 的 measure、integrate、begin、take、end、sort、loot。保留列表访问位置、真实档位过滤、回放存档保护及前导校验。仅本档临时打开 traceTrackMoveFeedback，复测后撤掉。
