using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Only authored special-screen state; no native controller or gameplay writes.</summary>
    internal sealed class SpecialScreenTimeline
    {
        internal sealed class State
        {
            internal readonly SpecialScreenCatalog.Effect Effect;
            internal readonly float[] Start = new float[4], Target = new float[4], Value = new float[4];
            internal bool Active;
            internal long Order;
            internal double StartMs, DurationMs;
            internal State(SpecialScreenCatalog.Effect effect) { Effect = effect; Stop(); }
            internal void Evaluate(double timeMs)
            {
                if (!Active) return;
                double progress = DurationMs == 0 ? 1 : Math.Clamp((timeMs - StartMs) / DurationMs, 0, 1);
                float eased = (float)(progress * progress * (3 - 2 * progress));
                for (int i = 0; i < Effect.Parameters.Length; i++)
                    Value[i] = Start[i] + (Target[i] - Start[i]) * eased;
            }
            internal void Stop()
            {
                Active = false;
                Array.Clear(Start, 0, 4); Array.Clear(Target, 0, 4); Array.Clear(Value, 0, 4);
                for (int i = 0; i < Effect.Parameters.Length; i++)
                    Start[i] = Target[i] = Value[i] = Effect.Parameters[i].Default;
            }
        }

        internal readonly Dictionary<int, State> States = new Dictionary<int, State>();
        private long _order;
        internal long CommonOrder { get; private set; }
        internal bool CommonActive => States[2000].Active || States[2004].Active || States[2006].Active || States[2008].Active;
        internal State Common(int id) => States[id];
        internal SpecialScreenTimeline()
        {
            foreach (var effect in SpecialScreenCatalog.Effects.Values)
                if (effect.Family == "common") States.Add(effect.Id, new State(effect));
        }

        internal void Apply(ChartExtState.SceneControlEntry entry)
        {
            if (entry.ScreenEffect == 10)
            {
                if (entry.DurationMs != 0) throw new InvalidOperationException("新screen clear必须即时");
                Clear(); return;
            }
            if (!SpecialScreenCatalog.Effects.TryGetValue(entry.ScreenEffect, out var effect))
                throw new InvalidOperationException("旧或未知screen模式，请从源谱迁移");
            if (entry.ScreenOperation != 0 && entry.ScreenOperation != 1)
                throw new InvalidOperationException("专属screen操作无效");
            if (!States.TryGetValue(effect.Id, out var state))
            {
                state = new State(effect); States.Add(effect.Id, state);
            }
            if (entry.ScreenOperation == 1)
            {
                if (entry.DurationMs != 0) throw new InvalidOperationException("screen stop必须即时");
                state.Stop();
                if (effect.Family == "common")
                {
                    int main = SpecialScreenCatalog.CommonMain(effect.Id);
                    if (main == effect.Id)
                        foreach (var config in States.Values)
                            if (SpecialScreenCatalog.CommonMain(config.Effect.Id) == main) config.Stop();
                    if (!CommonActive) CommonOrder = 0;
                }
                return;
            }
            for (int i = 0; i < effect.Parameters.Length; i++)
                SpecialScreenCatalog.Validate(effect, i, Parameter(entry, i), entry.DurationMs);
            if (entry.DurationMs < 0) throw new InvalidOperationException("screen过渡时间不能为负数");
            foreach (State other in States.Values)
            {
                if (!other.Active || other == state) continue;
                bool backgroundConflict = effect.UsesBackground && other.Effect.UsesBackground && effect.Family != other.Effect.Family;
                bool modeConflict = effect.Family == other.Effect.Family && effect.Channel == other.Effect.Channel &&
                    Array.IndexOf(effect.ExclusiveKeywords, other.Effect.Keyword) >= 0;
                if (backgroundConflict || modeConflict) other.Stop();
            }
            // Evaluate at the exact event time, even when several events fall between frames.
            state.Evaluate(entry.TimeMs);
            if (effect.Family == "common" && SpecialScreenCatalog.CommonMain(effect.Id) == effect.Id && !CommonActive)
                CommonOrder = ++_order;
            if (!state.Active) state.Order = ++_order;
            for (int i = 0; i < effect.Parameters.Length; i++)
            {
                state.Start[i] = state.Value[i];
                state.Target[i] = Parameter(entry, i);
            }
            state.StartMs = entry.TimeMs; state.DurationMs = entry.DurationMs; state.Active = true;
            state.Evaluate(entry.TimeMs);
        }

        private static float Parameter(ChartExtState.SceneControlEntry e, int i) => i switch {
            0 => e.ScreenStrength, 1 => e.ScreenAux0, 2 => e.ScreenAux1, 3 => e.ScreenAux2,
            _ => throw new ArgumentOutOfRangeException(nameof(i))
        };
        internal void Evaluate(double timeMs)
        {
            if (!double.IsFinite(timeMs)) return;
            foreach (State state in States.Values) state.Evaluate(timeMs);
        }
        internal void Clear()
        {
            foreach (State state in States.Values) state.Stop();
            _order = 0;
            CommonOrder = 0;
        }
    }
}
