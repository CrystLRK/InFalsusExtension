# OwnedHoldIntervalFlight

> 源码：`InFalsusExtension/InFalsusChartExt/Features/TimingGroups/OwnedHoldIntervalFlight.cs`
> SHA256：`8CBFEA090C7CBA25AE2FC2E9D60A77F3D6E69262F463927E586CC158D9845171`
> 代码行数：149

## 层级与状态

`TryCreate` 只消费本次负速 interval 克隆的序列化 Front/Middle/Back Transform 和左右 Guide 引用。验证 ABC 与 Guide 共用段组、段组及其直属克隆的父级均为活动且仅平移，且其下只有已登记成员。复制体上的 Guide 改挂现有克隆根，合并原祖先平移以保留根空间的姿态、有效性和原 `_AZ` 设置引用。guide 锚点沿下游原始包络低端，而非重新判断作者头尾。

## 几何与性能

`PlaceRoot` 复用 `GroupPointFlight` 的 X 后 Y / signed depth。将已由 `_cZ` 生成的三片在轨道坐标中按 `x·right + y·up + z·axis` 变换，保持每个横截面、原长度时序、顶点、UV、材质与渲染层。纵向基替换由两层已有父 Transform 表示；带符号缩放保留反轴，`ApplyBody` 仅在首次或原车道旋转换代时更新。无新 Unity 对象、Mesh、材质、数组或逐帧扫描，额外字段随现有 Entry 销毁。拓扑验证失败时完整沿旧路径。

## 核对

三套 Unity 根、ABC 和 guide 数据均来自 Steam 1.0.7 已校验模板。外置测试采用真实 Unity Transform 以及实际模板顶点，核对中性、侧轨、反向、停速和原版材质之外的基本背面剔除。真正游戏材质、密集谱和加载器现场仍待验。
