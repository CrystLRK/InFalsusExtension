using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Chart-clock driven screen effects. Each effect owns one independent
    /// channel and at most one active target per channel. The native renderer
    /// access object is used when present. Unavailable renderer features are
    /// skipped once rather than approximated by a screen overlay.
    /// </summary>
    internal static class SceneScreenRuntime
    {
        internal const int Blur = 1;
        internal const int Crt = 2;
        internal const int Chromatic = 3;
        internal const int Glass = 4;
        internal const int AnalogGlitch = 5;
        internal const int Vignette = 6;
        internal const int FilmGrain = 7;
        internal const int ColorAdjust = 8;
        internal const int Bloom = 9;
        internal const int Clear = 10;

        private sealed class Channel
        {
            internal float Start;
            internal float Target;
            internal float Current;
            internal double StartMs;
            internal double DurationMs;
            internal float P0;
            internal float P1;
            internal float P2;
            internal float P3;
            internal float P4;
            internal float S0;
            internal float S1;
            internal float S2;
            internal float S3;
            internal float S4;
            internal float T0;
            internal float T1;
            internal float T2;
            internal float T3;
            internal float T4;
        }

        private static readonly Dictionary<int, Channel>
            Channels = new Dictionary<int, Channel>();
        private static readonly List<ChartExtState.SceneControlEntry>
            Events = new List<ChartExtState.SceneControlEntry>();
        private static readonly List<int> ExpiredChannels =
            new List<int>(16);
        private static readonly List<int> ClearScratch =
            new List<int>(16);
        private static int _generation = -1;
        private static int _cursor;
        private static double _lastNow = double.NaN;
        private static ulong _appliedBlur = ulong.MaxValue;
        private static ulong _appliedCrt = ulong.MaxValue;
        private static ulong _appliedChromatic = ulong.MaxValue;
        private static ulong _appliedGlass = ulong.MaxValue;
        private static ulong _appliedGlitch = ulong.MaxValue;
        private static object _nativeInstance;
        private static MethodInfo _setBlur;
        private static MethodInfo _setChromatic;
        private static MethodInfo _setCrt;
        private static MethodInfo _setGlass;
        private static MethodInfo _setGlitch;
        private static object _nativeLayer;
        private static object _nativeSharedEffectLayer;
        private static Type _nativeLayerType;
        private static bool _postStateLogged;
        private static bool _nativeResolved;
        private static bool _nativeUnavailableLogged;
        private static bool _appliedReset;
        private static int _errors;
        private static int _lastReportedEffect = -1;
        private static string _lastReportedError;
        private static bool _nativeStateLogged;
        private static readonly bool[] ChannelFailed =
            new bool[16];

        internal static void EnsureTimeline()
        {
            int generation = ChartExtState.ChartGeneration;
            if (_generation == generation)
                return;
            _generation = generation;
            Events.Clear();
            Channels.Clear();
            _cursor = 0;
            _lastNow = double.NaN;
            for (int i = 0;
                 i < ChartExtState.SceneControls.Count;
                 i++)
            {
                ChartExtState.SceneControlEntry entry =
                    ChartExtState.SceneControls[i];
                if (entry.Mode == ChartExtState.SceneScreen)
                    Events.Add(entry);
            }
            Events.Sort((a, b) =>
            {
                int c = a.TimeMs.CompareTo(b.TimeMs);
                return c != 0
                    ? c
                    : a.SourceOrder.CompareTo(b.SourceOrder);
            });
        }

        internal static bool HasEvents => SpecialScreenRuntime.ContractEnabled ? SpecialScreenRuntime.HasEvents : Events.Count > 0;

        internal static void ApplyExternal(
            ChartExtState.SceneControlEntry entry)
        {
            if (SpecialScreenRuntime.ContractEnabled) { SpecialScreenRuntime.ApplyExternal(entry); return; }
            if (!BuildProfile.Supports(
                    NativeCapability.SceneControl))
                return;
            try
            {
                LogNativeStateOnce();
                ApplyEvent(entry);
                Advance(entry.TimeMs);
                ApplyNative();
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] story screen projection failed: " +
                        e.Message);
            }
        }

        internal static void Tick(double nowMs)
        {
            if (SpecialScreenRuntime.ContractEnabled) { SpecialScreenRuntime.Tick(nowMs); return; }
            if (!BuildProfile.Supports(
                    NativeCapability.SceneControl) ||
                double.IsNaN(nowMs) || double.IsInfinity(nowMs))
                return;
            try
            {
                EnsureTimeline();
                if (Events.Count == 0) return;
                LogNativeStateOnce();
                if (!double.IsNaN(_lastNow) &&
                    nowMs + 0.5 < _lastNow)
                {
                    Channels.Clear();
                    _cursor = 0;
                }
                while (_cursor < Events.Count &&
                       Events[_cursor].TimeMs <= nowMs)
                {
                    ApplyEvent(Events[_cursor++]);
                }
                _lastNow = nowMs;
                Advance(nowMs);
                ApplyNative();
            }
            catch (Exception e)
            {
                Exception root = e;
                while (root.InnerException != null)
                    root = root.InnerException;
                string details = root.GetType().FullName +
                    ": " + root.Message;
                if (_lastReportedEffect == 2 &&
                    string.Equals(
                        _lastReportedError,
                        details,
                        StringComparison.Ordinal))
                    return;
                _lastReportedEffect = 2;
                _lastReportedError = details;
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] scenecontrol screen failed: " +
                        details);
            }
        }

        private static void ApplyEvent(
            ChartExtState.SceneControlEntry entry)
        {
            if (entry.ScreenEffect == Clear)
            {
                if (entry.DurationMs > 0)
                {
                    BeginClearTransition(
                        entry.TimeMs, entry.DurationMs);
                    InvalidateAppliedForAll();
                    return;
                }
                Channels.Clear();
                ApplyNativeImmediate();
                return;
            }
            int type = entry.ScreenEffect;
            if (type < Blur || type > AnalogGlitch)
                return;
            if (!Channels.TryGetValue(type, out Channel channel))
            {
                channel = new Channel();
                Channels[type] = channel;
            }
            channel.Start = channel.Current;
            channel.Target = Mathf.Clamp(
                entry.ScreenStrength, 0f, 1f);
            channel.StartMs = entry.TimeMs;
            channel.DurationMs = Math.Max(
                0, entry.DurationMs);
            channel.S0 = channel.P0;
            channel.S1 = channel.P1;
            channel.S2 = channel.P2;
            channel.S3 = channel.P3;
            channel.S4 = channel.P4;
            channel.T0 = entry.ScreenAux0;
            channel.T1 = entry.ScreenAux1;
            channel.T2 = entry.ScreenAux2;
            channel.T3 = entry.ScreenAux3;
            channel.T4 = entry.ScreenAux4;
            if (channel.DurationMs <= 0)
            {
                channel.Current = channel.Target;
                channel.P0 = channel.T0;
                channel.P1 = channel.T1;
                channel.P2 = channel.T2;
                channel.P3 = channel.T3;
                channel.P4 = channel.T4;
            }
            InvalidateApplied(type);
        }

        private static void InvalidateAppliedForAll()
        {
            _appliedBlur = ulong.MaxValue;
            _appliedCrt = ulong.MaxValue;
            _appliedChromatic = ulong.MaxValue;
            _appliedGlass = ulong.MaxValue;
            _appliedGlitch = ulong.MaxValue;
        }

        private static void BeginClearTransition(
            double startMs, double durationMs)
        {
            if (Channels.Count == 0) return;
            ClearScratch.Clear();
            foreach (int effect in Channels.Keys)
                ClearScratch.Add(effect);
            for (int i = 0; i < ClearScratch.Count; i++)
            {
                int effect = ClearScratch[i];
                Channel channel = Channels[effect];
                channel.Start = channel.Current;
                channel.Target = 0f;
                channel.StartMs = startMs;
                channel.DurationMs = Math.Max(0, durationMs);
                channel.S0 = channel.P0;
                channel.S1 = channel.P1;
                channel.S2 = channel.P2;
                channel.S3 = channel.P3;
                channel.S4 = channel.P4;
                channel.T0 = channel.T1 = channel.T2 = 0f;
                channel.T3 = channel.T4 = 0f;
                if (channel.DurationMs <= 0)
                {
                    channel.Current = 0f;
                    channel.P0 = channel.P1 = channel.P2 = 0f;
                    channel.P3 = channel.P4 = 0f;
                }
            }
        }

        private static void Advance(double nowMs)
        {
            foreach (Channel channel in Channels.Values)
            {
                if (channel.DurationMs <= 0)
                {
                    channel.Current = channel.Target;
                    continue;
                }
                float u = Mathf.Clamp01(
                    (float)((nowMs - channel.StartMs) /
                            channel.DurationMs));
                float eased = u * u * (3f - 2f * u);
                channel.Current = Mathf.Lerp(
                    channel.Start, channel.Target, eased);
                channel.P0 = Mathf.Lerp(
                    channel.S0, channel.T0, eased);
                channel.P1 = Mathf.Lerp(
                    channel.S1, channel.T1, eased);
                channel.P2 = Mathf.Lerp(
                    channel.S2, channel.T2, eased);
                channel.P3 = Mathf.Lerp(
                    channel.S3, channel.T3, eased);
                channel.P4 = Mathf.Lerp(
                    channel.S4, channel.T4, eased);
            }
            ExpiredChannels.Clear();
            foreach (KeyValuePair<int, Channel> pair in Channels)
            {
                Channel channel = pair.Value;
                if (channel.Target > 0.0001f ||
                    channel.Current > 0.0001f)
                    continue;
                if (channel.DurationMs > 0 &&
                    nowMs < channel.StartMs + channel.DurationMs)
                    continue;
                ExpiredChannels.Add(pair.Key);
            }
            for (int i = 0; i < ExpiredChannels.Count; i++)
            {
                int effect = ExpiredChannels[i];
                Channels.Remove(effect);
            }
        }

        private static float Value(int effect)
            => Channels.TryGetValue(effect, out Channel channel)
                ? Mathf.Clamp01(channel.Current)
                : 0f;

        private static float Aux(int effect, int index)
        {
            if (!Channels.TryGetValue(effect, out Channel channel))
                return 0f;
            switch (index)
            {
                case 0: return channel.P0;
                case 1: return channel.P1;
                case 2: return channel.P2;
                case 3: return channel.P3;
                default: return channel.P4;
            }
        }

        private static void InvalidateApplied(int effect)
        {
            switch (effect)
            {
                case Blur: _appliedBlur = ulong.MaxValue; break;
                case Crt: _appliedCrt = ulong.MaxValue; break;
                case Chromatic: _appliedChromatic = ulong.MaxValue; break;
                case Glass: _appliedGlass = ulong.MaxValue; break;
                case AnalogGlitch: _appliedGlitch = ulong.MaxValue; break;
            }
        }

        private static ulong Signature(int effect)
        {
            if (_appliedReset)
                return 0UL;
            if (!Channels.TryGetValue(effect, out Channel channel))
                return 0UL;
            if (channel.Current <= 0.0001f)
                return 1UL;
            return unchecked((ulong)HashCode.Combine(
                channel.Current, channel.P0, channel.P1,
                channel.P2, channel.P3, channel.P4));
        }

        private static void ApplyNative()
        {
            if (!ResolveNative()) return;
            _appliedReset = false;
            ApplyNativeChannel(
                Blur, ref _appliedBlur, blur => {
                    _setBlur.Invoke(
                        _nativeInstance,
                        new object[] {
                            _nativeLayer, blur * 8f, false });
                });
            ApplyNativeChannel(
                Crt, ref _appliedCrt, crt => {
                    _setCrt.Invoke(
                        _nativeInstance,
                        new object[] {
                            _nativeSharedEffectLayer, crt });
                });
            ApplyNativeChannel(
                Chromatic, ref _appliedChromatic, chromatic => {
                    _setChromatic.Invoke(
                        _nativeInstance,
                        new object[]
                        {
                            _nativeSharedEffectLayer,
                            chromatic,
                            new Vector2(
                                Aux(Chromatic, 0),
                                Aux(Chromatic, 1)),
                            Aux(Chromatic, 2)
                        });
                });
            ApplyNativeChannel(
                Glass, ref _appliedGlass, glass => {
                    _setGlass.Invoke(
                        _nativeInstance,
                        new object[]
                        {
                            _nativeSharedEffectLayer,
                            Aux(Glass, 1),
                            Aux(Glass, 0),
                            Aux(Glass, 2),
                            Aux(Glass, 3),
                            Aux(Glass, 4),
                            false
                        });
                });
            ApplyNativeChannel(
                AnalogGlitch, ref _appliedGlitch, glitch => {
                    _setGlitch.Invoke(
                        _nativeInstance,
                        new object[]
                        {
                            _nativeSharedEffectLayer,
                            Aux(AnalogGlitch, 0),
                            Aux(AnalogGlitch, 1),
                            Aux(AnalogGlitch, 2),
                            Aux(AnalogGlitch, 3),
                            Aux(AnalogGlitch, 4)
                        });
                });
        }

        internal static void LogNativeStateOnce()
        {
            if (_nativeStateLogged ||
                !BuildProfile.Supports(
                    NativeCapability.SceneControl))
                return;
            _nativeStateLogged = true;
            if (!ResolveNative())
            {
                ChartExtMod.Log.Warning(
                    "[ChartExt] screen native renderer unavailable");
                return;
            }
            ChartExtMod.Log.Msg(
                "[ChartExt] screen native renderer resolved");
            LogDisabledPostProcessOnce();
        }

        private static void LogDisabledPostProcessOnce()
        {
            if (_postStateLogged)
                return;
            _postStateLogged = true;
            ChartExtMod.Log.Msg(
                "[ChartExt] story screen: four non-native post-process " +
                "effects are syntax-only and disabled");
        }

        private static void LogMemberValue(
            object instance, string name)
        {
            PropertyInfo property = instance.GetType().GetProperty(
                name,
                BindingFlags.Instance |
                BindingFlags.Public);
            if (property == null)
                return;
            ChartExtMod.Log.Msg(
                "[ChartExt] screen " +
                instance.GetType().Name + "." + name +
                "=" + property.GetValue(instance));
        }

        private static void ApplyNativeChannel(
            int effect, ref ulong applied,
            Action<float> apply)
        {
            try
            {
                if (effect > 0 &&
                    effect < ChannelFailed.Length &&
                    ChannelFailed[effect])
                {
                    if (Value(effect) > 0.0001f)
                        ChannelFailed[effect] = false;
                    else
                        return;
                }
                if (!ShouldApply(effect, applied)) return;
                ulong pending = NextApplied(effect, applied);
                apply(Value(effect));
                applied = pending;
            }
            catch (Exception e)
            {
                if (effect > 0 &&
                    effect < ChannelFailed.Length)
                    ChannelFailed[effect] = true;
                if (_errors++ < 20)
                {
                    Exception root = e;
                    while (root.InnerException != null)
                        root = root.InnerException;
                    string details = root.GetType().FullName +
                        ": " + root.Message +
                        " (target=" +
                        (root.TargetSite?.DeclaringType?.FullName ??
                         "unknown") + "." +
                        (root.TargetSite?.Name ?? "unknown") +
                        ")";
                    if (_lastReportedEffect == effect &&
                        string.Equals(
                            _lastReportedError,
                            details,
                            StringComparison.Ordinal))
                        return;
                    _lastReportedEffect = effect;
                    _lastReportedError = details;
                    ChartExtMod.Log.Warning(
                        "[ChartExt] screen renderer feature failed for " +
                        effect + ": " + details);
                }
            }
        }

        private static bool ShouldApply(
            int effect, ulong applied)
        {
            if (Channels.ContainsKey(effect))
                return Signature(effect) != applied;
            return applied != ulong.MaxValue;
        }

        private static ulong NextApplied(
            int effect, ulong applied)
        {
            ulong signature = Signature(effect);
            return Channels.ContainsKey(effect)
                ? signature
                : ulong.MaxValue;
        }

        private static void ApplyNativeImmediate()
        {
            _appliedBlur = ulong.MaxValue;
            _appliedCrt = ulong.MaxValue;
            _appliedChromatic = ulong.MaxValue;
            _appliedGlass = ulong.MaxValue;
            _appliedGlitch = ulong.MaxValue;
            _appliedReset = true;
            if (_nativeResolved)
            {
                try
                {
                    SetClearChannelState();
                    _appliedReset = false;
                    MethodInfo clear = _nativeInstance.GetType()
                        .GetMethod("ClearAllEffects",
                            BindingFlags.Instance |
                            BindingFlags.Public,
                            null,
                            Type.EmptyTypes,
                            null);
                    clear?.Invoke(_nativeInstance, null);
                }
                catch { }
            }
        }

        private static void SetClearChannelState()
        {
            _appliedBlur = 1UL;
            _appliedCrt = 1UL;
            _appliedChromatic = 1UL;
            _appliedGlass = 1UL;
            _appliedGlitch = 1UL;
        }

        private static bool ResolveNative()
        {
            if (_nativeResolved)
                return _nativeInstance != null;
            _nativeResolved = true;
            try
            {
                Type type = null;
                foreach (Assembly assembly in AppDomain.CurrentDomain
                             .GetAssemblies())
                {
                    type =
                        assembly.GetType(
                            "Il2Cppifapp.Game.Common.Rendering." +
                            "RuntimeRendererFeaturesAccess", false)
                        ?? assembly.GetType(
                            "ifapp.Game.Common.Rendering." +
                            "RuntimeRendererFeaturesAccess", false);
                    if (type != null) break;
                }
                if (type == null) return false;
                FieldInfo instanceField = type.GetField(
                    "Instance",
                    BindingFlags.Public |
                    BindingFlags.Static);
                PropertyInfo instanceProperty = type.GetProperty(
                    "Instance",
                    BindingFlags.Public |
                    BindingFlags.Static);
                _nativeInstance =
                    instanceField?.GetValue(null) ??
                    instanceProperty?.GetValue(null);
                if (_nativeInstance == null) return false;
                _setBlur = type.GetMethod("SetBlur");
                _setChromatic = type.GetMethod(
                    "SetChromaticAberration");
                _setCrt = type.GetMethod("SetCrtEffect");
                _setGlass = type.GetMethod("SetGlassEffect");
                _setGlitch = type.GetMethod(
                    "SetAnalogGlitchEffect");
                if (type.Assembly.GetName().Name !=
                    "Il2CppGame.Common.Rendering")
                {
                    _nativeInstance = null;
                    return false;
                }
                _nativeLayerType = type.GetNestedType(
                    "IfceLookup0127", BindingFlags.Public);
                if (_nativeLayerType == null)
                    _nativeLayerType = type.GetNestedType(
                        "IfceLookup0127",
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                if (_nativeLayerType == null)
                {
                    foreach (Assembly assembly in AppDomain.CurrentDomain
                                 .GetAssemblies())
                    {
                        _nativeLayerType = assembly.GetType(
                            "IfceLookup0128.IfceLookup0127", false)
                            ?? assembly.GetType("IfceLookup0129.IfceLookup0127", false);
                        if (_nativeLayerType != null) break;
                    }
                }
                if (_nativeLayerType == null ||
                    _setBlur == null ||
                    _setChromatic == null ||
                    _setCrt == null ||
                    _setGlass == null ||
                    _setGlitch == null)
                {
                    _nativeInstance = null;
                    return false;
                }
                _appliedBlur = 1UL;
                _appliedCrt = 1UL;
                _appliedChromatic = 1UL;
                _appliedGlass = 1UL;
                _appliedGlitch = 1UL;
                _appliedReset = false;
                int blurLayer = NativeArrayLayer(
                    type, "blurRendererFeature");
                int sharedEffectLayer = NativeArrayLayer(
                    type, "crtRendererFeature");
                if (blurLayer < 0 || sharedEffectLayer < 0)
                {
                    _nativeInstance = null;
                    return false;
                }
                _nativeLayer = Enum.ToObject(
                    _nativeLayerType, blurLayer);
                _nativeSharedEffectLayer = Enum.ToObject(
                    _nativeLayerType, sharedEffectLayer);
                return true;
            }
            catch
            {
                _nativeInstance = null;
                return false;
            }
        }

        private static int NativeArrayLayer(
            Type accessType, string propertyName)
        {
            PropertyInfo property = accessType.GetProperty(
                propertyName,
                BindingFlags.Instance |
                BindingFlags.Public);
            object array = property?.GetValue(_nativeInstance);
            if (array == null)
                return -1;
            PropertyInfo lengthProperty =
                array.GetType().GetProperty("Length");
            if (lengthProperty == null)
                return -1;
            int length = Convert.ToInt32(
                lengthProperty.GetValue(array));
            return length > 0 ? length - 1 : -1;
        }

        internal static void ResetForChartSwitch()
        {
            if (SpecialScreenRuntime.ContractEnabled) { SpecialScreenRuntime.Reset(); return; }
            Events.Clear();
            Channels.Clear();
            try
            {
                ApplyNativeImmediate();
            }
            catch { }
            _generation = -1;
            _cursor = 0;
            _lastNow = double.NaN;
            _nativeInstance = null;
            _nativeResolved = false;
            _appliedBlur = ulong.MaxValue;
            _appliedCrt = ulong.MaxValue;
            _appliedChromatic = ulong.MaxValue;
            _appliedGlass = ulong.MaxValue;
            _appliedGlitch = ulong.MaxValue;
            _appliedReset = true;
            _lastReportedEffect = -1;
            _lastReportedError = null;
            _nativeStateLogged = false;
            _postStateLogged = false;
            Array.Clear(
                ChannelFailed, 0, ChannelFailed.Length);
            _errors = 0;
        }

    }
}
