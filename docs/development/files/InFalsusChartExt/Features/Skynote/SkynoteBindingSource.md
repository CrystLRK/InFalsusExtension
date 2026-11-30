# SkynoteBindingSource.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteBindingSource.cs`
> SHA256：`3777ED3C1CE69029E6B7120753DA050F6566D1A6D30C34E922EAB5814DE4B927`
> 代码行数：120

## 当前职责与入口（四项修复）

仅当前frame/key/generation的来源凭据；自有_R用实际列表身份，旧解析用最终原生稳定内容精确比较。

入口：两个构造器、Matches、IsInstalled、SideView。

## 状态、所有权和性能

当前32字节tuple/字段先验证；源根随谱退役；仅编译期全量比较，运行快路径不扫描源。side Memory index/length/count完整范围检查。

## 原生与测试边界

F02/T04-T05；匹配IDA/dump、47原生内存夹具检查。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F02：当前frame/key/代次来源凭据；自有_R强引用列表身份，旧解析入口以最终原生载荷稳定字段精确比较。32字节tuple与字段布局先验证，只读原生字段；side视图完整校验非零Memory index/count/length。无每帧全谱比较，来源随谱退役。

## 2026-11-30 四项修复实施

F02独立自查：side Memory偏移使用64位乘法，避免大capacity/index下int溢出，既有边界检查和零分配快路径保持。
