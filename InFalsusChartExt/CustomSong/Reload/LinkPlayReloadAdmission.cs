using System;
using System.Collections.Generic;
using System.Reflection;

namespace InFalsusChartExt
{
    /// <summary>Read-only LinkPlay admission. Cached structural contracts; no network or ready-state writes.</summary>
    internal static class LinkPlayReloadAdmission
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly object Sync = new();
        private static readonly Dictionary<Type, Dictionary<string, MemberInfo>> Members = new();
        private static FieldInfo _view;
        private static Assembly _assembly;
        private static bool _present, _unknown;

        static LinkPlayReloadAdmission()
        {
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) Observe(assembly);
        }
        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args) => Observe(args.LoadedAssembly);

        private static void Observe(Assembly assembly)
        {
            if (assembly.GetName().Name != "InFalsus.LinkPlay") return;
            lock (Sync)
            {
                if (_present) { if (!ReferenceEquals(_assembly, assembly)) _unknown = true; return; }
                _present = true;
                _assembly = assembly;
                try
                {
                    Type type = assembly.GetType("InFalsus.LinkPlay.TitleLinkPlay", true);
                    _view = type.GetField("inputView", BindingFlags.NonPublic | BindingFlags.Static);
                    if (_view == null || _view.FieldType != type) throw new MissingFieldException("LinkPlay input owner");
                    FieldInfo stage = type.GetField("previewStage", Instance);
                    if (stage == null || !stage.FieldType.IsEnum ||
                        Convert.ToInt32(Enum.Parse(stage.FieldType, "None")) != 0)
                        throw new MissingFieldException("LinkPlay preview state contract");
                    foreach (string name in new[] { "room", "roomProtocol", "previewStage", "requestedSelectionLaunch", "waitingRoomMounted", "onlineRound" })
                        Member(type, name);
                }
                catch { _unknown = true; }
            }
        }

        internal static bool Check(out bool waitingRoom, out string reason)
        {
            lock (Sync)
            {
                waitingRoom = false; reason = "";
                if (!_present) return true;
                if (_unknown) { reason = "当前 LinkPlay 结构不支持安全重载"; return false; }
                try
                {
                    object view = _view.GetValue(null);
                    if (view == null) { reason = "LinkPlay 正在初始化，请稍候"; return false; }
                    object room = Read(view, "room");
                    if (room == null) throw new InvalidOperationException("LinkPlay room owner unavailable");
                    bool inRoom = Bool(room, "InRoom");
                    bool inactive = Convert.ToInt32(Read(view, "previewStage")) == 0 && !Bool(view, "onlineRound") &&
                        Read(view, "requestedSelectionLaunch") is Guid id && id == Guid.Empty;
                    if (!inactive) { reason = "LinkPlay 正在选曲或开局，请结束后再重载"; return false; }
                    if (!inRoom)
                    {
                        if (Bool(room, "Busy")) { reason = "LinkPlay 正在连接，请稍候"; return false; }
                        return true;
                    }
                    object protocol = Read(view, "roomProtocol");
                    if (protocol == null || !Bool(protocol, "Connected"))
                    { reason = "LinkPlay 房间尚未稳定连接，请稍候"; return false; }
                    object state = Read(protocol, "State");
                    bool waiting = state != null && Read(state, "Phase")?.ToString() == "Voting" &&
                        Read(state, "SelectionLaunch") == null && !Bool(protocol, "AutoEntryQueued") &&
                        !Bool(protocol, "DifficultyPending") && Read(protocol, "LaunchDelay") == null;
                    if (!waiting) { reason = "LinkPlay 正在选曲、排队或倒计时，暂不能重载"; return false; }
                    waitingRoom = Bool(view, "waitingRoomMounted");
                    return true;
                }
                catch
                {
                    _unknown = true;
                    reason = "当前 LinkPlay 状态无法核实，已停用本次安全重载";
                    return false;
                }
            }
        }

        private static bool Bool(object owner, string name) => Read(owner, name) is bool value
            ? value : throw new InvalidOperationException("LinkPlay boolean contract mismatch: " + name);
        private static object Read(object owner, string name)
        {
            MemberInfo member = Member(owner.GetType(), name);
            return member is FieldInfo field ? field.GetValue(owner) : ((PropertyInfo)member).GetValue(owner);
        }
        private static MemberInfo Member(Type type, string name)
        {
            if (!Members.TryGetValue(type, out var members)) Members.Add(type, members = new());
            if (members.TryGetValue(name, out MemberInfo found)) return found;
            for (Type current = type; current != null; current = current.BaseType)
            {
                MemberInfo member = (MemberInfo)current.GetField(name, Instance | BindingFlags.DeclaredOnly) ??
                    current.GetProperty(name, Instance | BindingFlags.DeclaredOnly);
                if (member == null) continue;
                members.Add(name, member); return member;
            }
            throw new MissingMemberException(type.FullName, name);
        }
    }
}
