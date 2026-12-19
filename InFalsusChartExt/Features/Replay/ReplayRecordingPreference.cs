namespace InFalsusChartExt
{
    internal sealed class ReplayRecordingPreference
    {
        private readonly PluginConfigCategory _category;
        private readonly PluginConfigEntry<bool> _entry;

        internal static ReplayRecordingPreference Current { get; private set; }

        internal static void Bind(PluginConfigCategory category) =>
            Current = new ReplayRecordingPreference(category);

        internal ReplayRecordingPreference(PluginConfigCategory category)
        {
            _category = category;
            _entry = category.Bind("SaveLocalReplays", true, "自动保存本地回放",
                "在支持录制的玩家局自然完成后保存本地回放，默认开启。");
        }

        internal bool Enabled => _entry.Value;

        internal void Save(bool enabled)
        {
            if (enabled == Enabled)
                return;

            _entry.Value = enabled;
            _category.Save();
        }
    }
}
