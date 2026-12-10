# ReplayVersions.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayVersions.cs`
> SHA256：`9E52B20518200214BEA4F1C5CC8E4E6C904C70251F149EB8A02EDC5AD2959543`
> 代码行数：115

从选中难度的已验证库快照生成回放身份。谱指纹含难度槽、实际源谱、if、该槽 BGM、所选文本与 SCREEN sidecar、scene 及异象媒体的冻结内容摘要，以及解析键。可选输入有显式缺省标记；可恢复库缺失或冻结源和编译凭据不一致时返回失败。参与者互不利用文件路径、库代次、原生地址或运行时 ID 作为版本字段。

判定指纹独立绑定 GameAssembly、metadata 和扩展判定／输入规则的三个摘要。后者由经验证的消费者提供，配合回放游标的逐字节玩法参数门禁。方法在准备时读取已有摘要，成本与快照输入数线性相关，无磁盘 I/O。仅接出自制谱版本合同；正式谱来源和完整判定适配仍须验证。

独立地面观看使用当前运行规则模块的版本 ID 摘要，同时比对 Steam GameAssembly、metadata 和冻结谱。规则模块构建不同（含加载器变体）时可能拒绝交叉播放。

v2 使用明确的输入判定合同版本，结合原生代码和 metadata 验证；v1 沿既有 MVID 规则。
