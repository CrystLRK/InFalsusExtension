using System;
using System.Collections.Generic;
using System.Text.Json;

namespace InFalsusChartExt
{
    /// <summary>Executor must own only this session's visual state and resources.</summary>
    internal interface ISceneActionExecutor
    {
        long InstanceEpoch(string id);
        bool InstanceReady(string id);
        void AdvanceTo(double logicalMs, ISceneSignalSnapshot signals);
        void Execute(SceneAction action, double authoredMs, long instanceEpoch);
    }

    internal readonly struct SceneRecordKey : IEquatable<SceneRecordKey>
    {
        internal readonly IntPtr Container;
        internal readonly int GlobalIndex, Generation;
        internal readonly long Revision;
        internal SceneRecordKey(IntPtr container, int index, int generation, long revision)
        { Container = container; GlobalIndex = index; Generation = generation; Revision = revision; }
        public bool Equals(SceneRecordKey other) => Container == other.Container && GlobalIndex == other.GlobalIndex && Generation == other.Generation && Revision == other.Revision;
        public override bool Equals(object obj) => obj is SceneRecordKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Container, GlobalIndex, Generation, Revision);
    }

    /// <summary>Fixed commands, exact-time delayed commands, and typed visual rules.
    /// No native read/write, camera access or original event queue consumption.</summary>
    internal sealed class SceneTimeline
    {
        private sealed class Rule
        {
            internal string Id, Trigger, Signal;
            internal int Priority, SourceOrder;
            internal SceneGraph Condition;
            internal SceneValue[] Buffer;
            internal SceneAction[] Actions;
            internal HashSet<SceneRecordKey> Seen;
            internal bool Enabled, Last, Latched;
        }
        private readonly struct Pending
        {
            internal readonly SceneAction Action;
            internal readonly double Time;
            internal readonly long Epoch;
            internal Pending(SceneAction action, double time, long epoch) { Action = action; Time = time; Epoch = epoch; }
        }
        private sealed class ClockSnapshot : ISceneSignalSnapshot
        {
            internal ISceneSignalSnapshot Source;
            internal double Time;
            internal readonly HashSet<string> ChartTimeIds = new HashSet<string>(StringComparer.Ordinal);
            public bool TryRead(string id, string field, out SceneValue value)
            {
                if (field == null && ChartTimeIds.Contains(id)) { value = SceneValue.Number(Time); return true; }
                return Source.TryRead(id, field, out value);
            }
        }
        private readonly SceneProgram _program;
        private readonly ISceneActionExecutor _executor;
        private readonly Rule[] _orderedRules;
        private readonly Dictionary<string, Rule> _rules = new Dictionary<string, Rule>(StringComparer.Ordinal);
        private readonly PriorityQueue<Pending, (double Time, int Priority, int Order, int Template, long Serial)> _pending;
        private readonly List<(Pending Item, (double, int, int, int, long) Key)> _deferred;
        private readonly ClockSnapshot _clock = new ClockSnapshot();
        private readonly int _pendingLimit, _recordLimit;
        private int _cursor;
        private long _serial;
        internal int DroppedOldEpoch { get; private set; }

        internal SceneTimeline(SceneProgram program, ISceneActionExecutor executor, int pendingLimit, int actualRecordLimit)
        {
            SceneJson.Require(pendingLimit > 0 && pendingLimit <= 1000000 && actualRecordLimit >= 0 && actualRecordLimit <= 1000000, "调度容量未确定/越界");
            _program = program; _executor = executor; _pendingLimit = pendingLimit; _recordLimit = actualRecordLimit;
            _pending = new PriorityQueue<Pending, (double, int, int, int, long)>(pendingLimit);
            _deferred = new List<(Pending, (double, int, int, int, long))>(pendingLimit);
            JsonElement signals = program.Definitions.GetProperty("signals");
            foreach (JsonProperty signal in signals.EnumerateObject())
                if (SceneJson.Text(signal.Value, "source") == "chart.timeMs") _clock.ChartTimeIds.Add(signal.Name);
            var ordered = new List<Rule>();
            foreach (JsonProperty entry in program.Definitions.GetProperty("rules").EnumerateObject())
            {
                JsonElement raw = entry.Value;
                var rule = new Rule { Id = entry.Name, Trigger = SceneJson.Text(raw, "trigger"),
                    Priority = SceneJson.Integer(raw.GetProperty("priority")), SourceOrder = SceneJson.Integer(raw.GetProperty("sourceOrder"), 0),
                    Condition = SceneGraph.Compile(raw.GetProperty("condition"), signals) };
                rule.Buffer = new SceneValue[rule.Condition.ValueCount];
                if (raw.TryGetProperty("signal", out JsonElement signal)) rule.Signal = signal.GetString();
                if (rule.Trigger == "perEvent")
                {
                    SceneJson.Require(actualRecordLimit > 0, "记录规则缺已验证的真实记录容量");
                    rule.Seen = new HashSet<SceneRecordKey>(actualRecordLimit);
                }
                JsonElement templates = raw.GetProperty("actions"); rule.Actions = new SceneAction[templates.GetArrayLength()];
                for (int i = 0; i < rule.Actions.Length; i++)
                {
                    JsonElement template = templates[i];
                    rule.Actions[i] = new SceneAction(i + 1, SceneJson.Number(template.GetProperty("delayMs"), 0), i,
                        SceneJson.Text(template, "domain"), SceneJson.Text(template, "operation"), template.GetProperty("args").Clone());
                }
                _rules.Add(rule.Id, rule); ordered.Add(rule);
            }
            ordered.Sort((a, b) => { int c = a.Priority.CompareTo(b.Priority); return c != 0 ? c : a.SourceOrder.CompareTo(b.SourceOrder); });
            _orderedRules = ordered.ToArray();
        }

        internal void AdvanceFixed(double nowMs, ISceneSignalSnapshot snapshot)
        {
            SceneJson.Require(double.IsFinite(nowMs), "调度时刻非有限");
            _clock.Source = snapshot;
            while (true)
            {
                bool fixedDue = _cursor < _program.Actions.Count && _program.Actions[_cursor].TimeMs <= nowMs;
                bool pendingDue = _pending.TryPeek(out Pending item, out var priority) && item.Time <= nowMs;
                if (!fixedDue && !pendingDue) break;
                if (fixedDue && (!pendingDue || _program.Actions[_cursor].TimeMs <= item.Time))
                {
                    SceneAction action = _program.Actions[_cursor++];
                    Execute(action, action.TimeMs, -1);
                }
                else
                {
                    _pending.Dequeue();
                    if (RequiresReady(item.Action) && !_executor.InstanceReady(item.Action.Text(0)) && item.Epoch == _executor.InstanceEpoch(item.Action.Text(0)))
                        _deferred.Add((item, priority));
                    else Execute(item.Action, item.Time, item.Epoch);
                }
            }
            foreach (var deferred in _deferred) _pending.Enqueue(deferred.Item, deferred.Key);
            _deferred.Clear(); _clock.Time = nowMs;
        }

        internal void EvaluateRules(double nowMs, ISceneSignalSnapshot snapshot)
        {
            _clock.Source = snapshot; _clock.Time = nowMs;
            foreach (Rule rule in _orderedRules)
            {
                if (!rule.Enabled || rule.Trigger == "perEvent") continue;
                bool current = rule.Condition.Evaluate(_clock, rule.Buffer).Bool;
                bool fire = rule.Trigger switch { "rise" => !rule.Last && current, "fall" => rule.Last && !current,
                    "change" => rule.Last != current, "onceWhenTrue" => current && !rule.Latched, _ => false };
                rule.Last = current;
                if (fire) { rule.Latched = true; Schedule(rule, nowMs); }
            }
            FlushRuleActions(nowMs);
            _clock.Time = nowMs; _executor.AdvanceTo(nowMs, _clock);
        }

        internal void AcceptRealRecordEvent(string signalId, SceneRecordKey key, double observedMs, ISceneSignalSnapshot eventSnapshot)
        {
            SceneJson.Require(key.Container != IntPtr.Zero && key.GlobalIndex >= 0 && double.IsFinite(observedMs), "缺真实记录身份/观测时刻");
            _clock.Source = eventSnapshot; _clock.Time = observedMs;
            foreach (Rule rule in _orderedRules)
            {
                if (!rule.Enabled || rule.Trigger != "perEvent" || rule.Signal != signalId || rule.Seen.Contains(key)) continue;
                SceneJson.Require(rule.Seen.Count < _recordLimit, "真实记录数量超出已验证容量");
                rule.Seen.Add(key);
                if (rule.Condition.Evaluate(_clock, rule.Buffer).Bool) Schedule(rule, observedMs);
            }
        }

        private void Schedule(Rule rule, double originMs)
        {
            foreach (SceneAction template in rule.Actions)
            {
                SceneJson.Require(_pending.Count + _deferred.Count < _pendingLimit, "演出待执行动作超出有界容量");
                double time = originMs + template.TimeMs;
                SceneJson.Require(double.IsFinite(time), "规则动作时刻溢出");
                long epoch = _executor.InstanceEpoch(template.Text(0));
                _pending.Enqueue(new Pending(template, time, epoch), (time, rule.Priority, rule.SourceOrder, template.SourceOrder, _serial++));
            }
        }

        private void FlushRuleActions(double nowMs)
        {
            while (_pending.TryPeek(out Pending item, out var key) && item.Time <= nowMs)
            {
                _pending.Dequeue();
                if (RequiresReady(item.Action) && !_executor.InstanceReady(item.Action.Text(0)) && item.Epoch == _executor.InstanceEpoch(item.Action.Text(0)))
                    _deferred.Add((item, key));
                else Execute(item.Action, item.Time, item.Epoch);
            }
            foreach (var deferred in _deferred) _pending.Enqueue(deferred.Item, deferred.Key);
            _deferred.Clear();
        }

        private static bool RequiresReady(SceneAction action) =>
            !(action.Domain == "instance" && (action.Operation == "prepare" || action.Operation == "release"));

        private void Execute(SceneAction action, double time, long expectedEpoch)
        {
            _clock.Time = time;
            if (action.Domain == "rule")
            {
                Rule rule = _rules[action.Text(0)];
                if (action.Operation == "disable") { rule.Enabled = false; return; }
                if (rule.Enabled) return;
                rule.Enabled = true; rule.Latched = false; rule.Seen?.Clear();
                if (rule.Trigger != "perEvent") rule.Last = rule.Condition.Evaluate(_clock, rule.Buffer).Bool;
                return;
            }
            long epoch = _executor.InstanceEpoch(action.Text(0));
            if (expectedEpoch >= 0 && expectedEpoch != epoch) { DroppedOldEpoch++; return; }
            if (RequiresReady(action) && !_executor.InstanceReady(action.Text(0)))
            {
                SceneJson.Require(_pending.Count + _deferred.Count < _pendingLimit, "准备等待动作超出容量");
                _deferred.Add((new Pending(action, time, epoch), (time, int.MinValue, action.SourceOrder, 0, _serial++)));
                return;
            }
            _executor.AdvanceTo(time, _clock);
            _executor.Execute(action, time, epoch);
        }

        internal void Clear()
        {
            _pending.Clear(); _deferred.Clear(); _cursor = 0; _serial = 0; _clock.Source = null;
            foreach (Rule rule in _orderedRules) { rule.Enabled = false; rule.Last = false; rule.Latched = false; rule.Seen?.Clear(); }
        }
    }
}
