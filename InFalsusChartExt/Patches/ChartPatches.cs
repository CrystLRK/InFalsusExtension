using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace InFalsusChartExt
{
    /// <summary>
    /// Re-encodes a chart's ICP1 payload in place of the game's parse call: extension trackmove
    /// notes (type 3 + magic flag) are extracted, noinput sky areas are recognised by their own
    /// flags bit 0x8000 (new encoding) or by legacy noinput events (type 2, time=0 &amp; value2=0),
    /// and native BPM transition events (type 2) are preserved as-is.
    /// </summary>
    [HarmonyPatch]
    [HarmonyPriority(Priority.Low)]
    internal static class ChartParsePatch
    {
        // Keep rewritten span backing arrays alive only for the current _Gab call.
        private static readonly System.Collections.Generic.List<object> PinnedArrays = new System.Collections.Generic.List<object>();
        private static int _logged;
        private static string _lastKey;
        private static int _gabCallDepth;
        private sealed class GabCallScope
        {
            internal bool Completed;
        }

        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable("chartParse");

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony("chartParse");

        [HarmonyPrefix]
        private static void Prefix(ref Il2CppSystem.ReadOnlySpan<byte> __0, string __1, out GabCallScope __state)
        {
            __state = new GabCallScope();
            _gabCallDepth++;
            TransformSpan(ref __0, __1 ?? string.Empty, "GabPrefix");
        }

        [HarmonyPostfix]
        private static void Postfix(GabCallScope __state)
            => EndGabCall(__state);

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, GabCallScope __state)
        {
            EndGabCall(__state);
            return __exception;
        }

        /// <summary>Postfix used on the custom-song hook's Prefix, so the transform runs on the
        /// substituted bytes no matter how Harmony ordered the two _Gab prefixes.</summary>
        internal static void HookPostfix(ref Il2CppSystem.ReadOnlySpan<byte> __0, ref string __1)
            => TransformSpan(ref __0, __1 ?? string.Empty, "HookPostfix");

        internal static void TransformSpan(ref Il2CppSystem.ReadOnlySpan<byte> span, string key, string source)
        {
            if (!BuildProfile.Supports(NativeCapability.ChartIngress))
                return;
            ChartExtState.TransformSnapshot transform = null;
            ChartRuntimeFrame preparedRuntime = null;
            Il2CppSystem.ReadOnlySpan<byte> originalSpan = span;
            bool spanReplaced = false;
            try
            {
                int length = span._length;
                if (length < Icp1Codec.HeaderSize || length > 64 * 1024 * 1024)
                {
                    LogOnce(source, key, length, "-", "guard-skip", null);
                    return;
                }

                // The Il2CppInterop ReadOnlySpan wrapper hides the data pointer inside a
                // boxed ByReference value; depending on the wrapper flavour the usable
                // address is the ByReference field itself or the pointer stored inside it.
                // Try every candidate and keep the first one that really starts with the
                // ICP1 magic.
                byte[] data = null;
                string resolvedVia = null;

                IntPtr p = IntPtr.Zero;
                try { p = span._pointer._value; } catch { }
                data = TryCopy(p, length, ref resolvedVia, "byref._value");

                if (data == null)
                {
                    try
                    {
                        Il2CppSystem.ByReference<byte> byref = span._pointer;
                        if (byref != null)
                        {
                            ref byte first = ref byref.Value;
                            unsafe { p = (IntPtr)System.Runtime.CompilerServices.Unsafe.AsPointer(ref first); }
                        }
                    }
                    catch { p = IntPtr.Zero; }
                    data = TryCopy(p, length, ref resolvedVia, "byref.Value");
                }

                if (data == null)
                {
                    try
                    {
                        IntPtr box = span._pointer.Pointer;
                        p = box == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(Il2CppInterop.Runtime.IL2CPP.il2cpp_object_unbox(box));
                    }
                    catch { p = IntPtr.Zero; }
                    data = TryCopy(p, length, ref resolvedVia, "unbox");
                }

                if (data == null)
                {
                    try { p = span._pointer.Pointer; } catch { p = IntPtr.Zero; }
                    data = TryCopy(p, length, ref resolvedVia, "raw");
                }

                if (data == null)
                {
                    LogOnce(source, key, length, "-", "not-icp1", null);
                    return;
                }

                if (!Icp1Codec.TryDecode(data, key, out Icp1Codec.Chart chart))
                {
                    LogOnce(source, key, length, Head(data), "decode-fail", null);
                    return;
                }

                int markerNotes = 0;
                foreach (Icp1Codec.Note n in chart.Notes)
                {
                    uint containerMagic = n.Type == 3 ? ((n.Flags >> 8) & 0xFFFFFF) : 0;
                    if (n.Type == 3 &&
                        (containerMagic == ChartExtState.TrackMoveMagic ||
                         containerMagic == ChartExtState.ShowTextMagic ||
                         containerMagic == ChartExtState.AudioOffsetMagic ||
                         containerMagic == ChartExtState.SceneControlMagic ||
                         containerMagic == ChartExtState.SetColorMagic ||
                         containerMagic == ChartExtState.LineMagic ||
                         containerMagic == ChartExtState.ArcMagic ||
                         containerMagic == ChartExtState.Flick3DMagic ||
                         containerMagic == ChartExtState.BombAreaMagic ||
                         containerMagic == ChartExtState.TimingGroupAngleMagic))
                        markerNotes++;
                    // bomb / noinput 标记位（同一 bit）：原版 303 张谱里 type1 的 flags 恒为 0、
                    // type5 从无 0x8000，因此该位可作为"本 Mod 扩展谱面"的安全入口判据。
                    else if (FreeGround.IsFree(n) || SkynotePlan.IsCarrier(n) ||
                             ((n.Type == 1 || n.Type == 5) && (n.Flags & ChartExtState.NoInputFlag) != 0))
                        markerNotes++;
                    // timinggroup：组号存在 group 的高 32 位（官谱从未使用；trackmove 的 group
                    // 是坐标数据、showtext 的 group 是文本 id，均跳过）。
                    else if (n.Type != 3 && ((ulong)n.Group >> 32) != 0)
                        markerNotes++;
                }
                // type2 有双重语义：
                //  - Mod 扩展 noinput：打包器固定 time=0、value2=0（value1=天域组号）；
                //  - 原生 BPM 过渡（demo 的 BpmChangeV3：bpm(t,bpm,拍数,mode≠0)）：time/拍数正常携带。
                // 只能用 time=0 && value2=0 判"这是扩展事件"，否则官方 shouldhavebeen0-3 会被误判为扩展谱。
                int markerEvents = 0;
                int nativeT2 = 0;
                foreach (Icp1Codec.Event ev in chart.Events)
                {
                    if (ev.Type == 5) { markerEvents++; continue; }   // timinggroup 组内变速（扩展事件）
                    if (ev.Type != 2) continue;
                    if (ev.TimeMs == 0 && ev.Value2 == 0) markerEvents++;
                    else nativeT2++;
                }

                if (markerNotes == 0 && markerEvents == 0)
                {
                    // No extension statements in this payload. If it is the second visit of the
                    // same chart (hook postfix transformed it first), keep the extracted state.
                    bool sameKey = string.Equals(_lastKey, key, StringComparison.OrdinalIgnoreCase);
                    bool sameRuntimePlan =
                        ChartRuntimeContext.IsActive &&
                        string.Equals(
                            ChartRuntimeContext.Current.ChartKey,
                            key,
                            StringComparison.OrdinalIgnoreCase) &&
                        ChartRuntimeContext.Current.SkyBlocks != null;
                    // 自定义谱转码后的第二次解析来自 GabPrefix；只有这一种情况
                    // 可以沿用上一轮扩展状态。其余新解析周期必须清空残留。
                    bool secondVisitOfTransformedChart =
                        sameKey && source == "GabPrefix" &&
                        (ChartExtState.LastChartIsExtension ||
                         sameRuntimePlan);
                    if (!sameKey || !secondVisitOfTransformedChart)
                    {
                        ChartExtState.ResetChartState();
                        ChartExtState.LastChartIsExtension = false;
                        ChartExtState.LastChartName = key;
                        _lastKey = key;
                    }
                    if (!ChartRuntimeContext.IsActive)
                    {
                        bool applySkyBlocks = IsCustomChartKey(key);
                        if (applySkyBlocks)
                            CaptureGlobalSpeedEvents(chart.Events);
                        ChartIngressResult ingress = ChartIngress.NativeOnly(
                            key, source, chart.Notes, chart.Events, nativeT2,
                            applySkyBlocks);
                        int cleanRuntimeGroupAliases =
                            ingress.SkyBlocks?.ApplyRuntimeGroups(
                                chart.Notes) ?? 0;
                        int cleanHoldGroups = applySkyBlocks
                            ? OwnedHoldRuntimeGroups.Apply(chart.Notes) : 0;
                        bool changed = cleanRuntimeGroupAliases > 0 || cleanHoldGroups > 0;
                        ChartRuntimeContext.Begin(ingress);
                        if (changed)
                        {
                            ReplaceEncodedSpan(ref span, key, chart);
                            LogOnce(
                                source, key, length, Head(data),
                                "clean+runtime-groups" +
                                $" sky={cleanRuntimeGroupAliases},hold={cleanHoldGroups}", null);
                        }
                        else
                        {
                            LogOnce(
                                source, key, length, Head(data),
                                $"clean(notes={chart.Notes.Count},events={chart.Events.Count},nativeT2={nativeT2})",
                                null);
                        }
                    }
                    else
                    {
                        LogOnce(source, key, length, Head(data), "clean-reuse-plan", null);
                    }
                    return;
                }

                // A chart carrying extension statements: rebuild the runtime state for it.
                transform = ChartExtState.BeginTransform();
                ChartExtState.LastChartIsExtension = true;
                ChartExtState.LastChartName = key;
                _lastKey = key;

                // 兼容两种 noinput 表示：
                //  - 新：type5 音符自身的 flags 0x8000（文件里没有事件，下面循环直接读 note.Flags）；
                //  - 旧：type2 事件（time=0 且 value2=0）携带组号 —— 这里收集后补打 flag。
                var noInputGroups = new System.Collections.Generic.HashSet<long>();
                foreach (Icp1Codec.Event ev in chart.Events)
                    if (ev.Type == 2 && ev.TimeMs == 0 && ev.Value2 == 0)
                        noInputGroups.Add((long)BitConverter.Int64BitsToDouble((long)ev.Value1));

                var keptNotes = new System.Collections.Generic.List<Icp1Codec.Note>(chart.Notes.Count);
                var bombAreaSourceTargets =
                    new HashSet<long>();
                int noteSourceOrder = 0;
                foreach (Icp1Codec.Note note in chart.Notes)
                {
                    int currentNoteOrder = noteSourceOrder++;
                    uint containerMagic = note.Type == 3 ? ((note.Flags >> 8) & 0xFFFFFF) : 0;
                    if (note.Type == 3 && containerMagic == ChartExtState.AudioOffsetMagic)
                    {
                        if (!ChartExtState.HasAudioOffset)
                        {
                            ChartExtState.HasAudioOffset = true;
                            ChartExtState.AudioOffsetMs = (int)note.Group;
                        }
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.SceneControlMagic)
                    {
                        int mode = (int)(note.Flags & 0xFF);
                        if (ChartExtState.SceneControlTargetsGroup(mode) &&
                            !ChartExtState.IsSceneControlGroupTarget(note.Group))
                            continue;
                        if (mode == ChartExtState.SceneHudDisplay)
                        {
                            ChartExtState.SceneControls.Add(HudDisplay.Read(note, currentNoteOrder));
                            continue;
                        }
                        if (mode == ChartExtState.SceneGroupAlpha)
                        {
                            if (GroupAlphaTimeline.TryReadControl(note, currentNoteOrder, out var groupAlpha))
                                ChartExtState.SceneControls.Add(groupAlpha);
                            continue;
                        }
                        ChartExtState.SceneControlEntry scene =
                            new ChartExtState.SceneControlEntry
                        {
                            TimeMs = (int)note.StartMs,
                            Mode = mode,
                            GroupId = (int)(uint)note.Group,
                            DurationMs = mode == ChartExtState.SceneTrackDisplay ? (int)note.EndMs : 0,
                            Value = mode == ChartExtState.SceneTrackDisplay ? note.Pairs[0] : (int)note.EndMs,
                            SourceOrder = currentNoteOrder,
                        };
                        if (mode == ChartExtState.SceneScreen)
                        {
                            ulong packed = (ulong)note.Group;
                            scene.ScreenEffect =
                                (int)(packed & 0xFFFFFFFFUL);
                            scene.DurationMs = (int)note.EndMs;
                            scene.ScreenStrength =
                                ReadLineFraction(note, 0);
                            scene.ScreenAux0 =
                                ReadLineFraction(note, 1);
                            scene.ScreenAux1 =
                                ReadLineFraction(note, 2);
                            scene.ScreenAux2 =
                                ReadLineFraction(note, 3);
                            if (scene.ScreenEffect >= 1000)
                                scene.ScreenOperation = (int)(packed >> 32);
                            else
                                scene.ScreenAux3 =
                                    (float)((long)(packed >> 32)) / 1000000f;
                        }
                        ChartExtState.SceneControls.Add(scene);
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.SetColorMagic)
                    {
                        ChartExtState.SkyColorEvents.Add(ChartExtState.SkyColorEntry.Decode(note, currentNoteOrder));
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.LineMagic)
                    {
                        ulong packedGroup = (ulong)note.Group;
                        uint timingGroupBits =
                            (uint)(packedGroup >> 32);
                        int lineTimingGroup = (int)(
                            timingGroupBits &
                            ChartExtState.TimingGroupIdMask);
                        bool lineNoClip =
                            (timingGroupBits &
                             ChartExtState.TimingGroupNoClipBit) != 0;
                        bool lineNoInput = lineNoClip ||
                            (timingGroupBits &
                             ChartExtState.TimingGroupNoInputBit) != 0;
                        ChartExtState.LineEntries.Add(
                            new ChartExtState.LineEntry
                            {
                                TimeMs = (int)note.StartMs,
                                DurationMs = (int)(
                                    note.EndMs - note.StartMs),
                                StartX = ReadLineFraction(note, 0),
                                StartY = ReadLineFraction(note, 1),
                                EndX = ReadLineFraction(note, 2),
                                EndY = ReadLineFraction(note, 3),
                                Ease = (int)(note.Flags & 0xFF),
                                GroupId = (long)(
                                    packedGroup & 0xFFFFFFFF),
                                TimingGroup = lineTimingGroup,
                                NoInput = lineNoInput,
                                NoClip = lineNoClip,
                                SourceOrder = currentNoteOrder,
                            });
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.ArcMagic)
                    {
                        ulong packedGroup = (ulong)note.Group;
                        uint timingGroupBits =
                            (uint)(packedGroup >> 32);
                        int arcTimingGroup = (int)(
                            timingGroupBits &
                            ChartExtState.TimingGroupIdMask);
                        bool arcNoClip =
                            (timingGroupBits &
                             ChartExtState.TimingGroupNoClipBit) != 0;
                        bool arcNoInput = arcNoClip ||
                            (timingGroupBits &
                             ChartExtState.TimingGroupNoInputBit) != 0;
                        ChartExtState.ArcEntries.Add(
                            new ChartExtState.ArcEntry
                            {
                                TimeMs = (int)note.StartMs,
                                DurationMs = (int)(
                                    note.EndMs - note.StartMs),
                                StartX = ReadLineFraction(note, 0),
                                StartY = ReadLineFraction(note, 1),
                                EndX = ReadLineFraction(note, 2),
                                EndY = ReadLineFraction(note, 3),
                                Ease = (int)(note.Flags & 0xFF),
                                GroupId = (long)(
                                    packedGroup & 0xFFFFFFFF),
                                TimingGroup = arcTimingGroup,
                                NoInput = arcNoInput,
                                NoClip = arcNoClip,
                                SourceOrder = currentNoteOrder,
                            });
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.Flick3DMagic)
                    {
                        ulong packedGroup = (ulong)note.Group;
                        uint timingGroupBits =
                            (uint)(packedGroup >> 32);
                        int flickTimingGroup = (int)(
                            timingGroupBits &
                            ChartExtState.TimingGroupIdMask);
                        bool flickNoClip =
                            (timingGroupBits &
                             ChartExtState.TimingGroupNoClipBit) != 0;
                        bool flickNoInput = flickNoClip ||
                            (timingGroupBits &
                             ChartExtState.TimingGroupNoInputBit) != 0;
                        ChartExtState.Flick3DEntries.Add(
                            new ChartExtState.Flick3DEntry
                            {
                                TimeMs = (int)note.StartMs,
                                Center = ReadLineFraction(note, 0),
                                Width = ReadLineFraction(note, 1),
                                Y = ReadLineFraction(note, 2),
                                Direction = (int)(note.Flags & 0xFF),
                                TimingGroup = flickTimingGroup,
                                NoInput = flickNoInput,
                                NoClip = flickNoClip,
                                SourceOrder = currentNoteOrder,
                            });
                        continue;
                    }

                    if (note.Type == 3 &&
                        containerMagic == ChartExtState.TimingGroupAngleMagic)
                    {
                        int angleGroup = (int)(uint)note.Group;
                        ChartExtState.TimingGroupAngles[angleGroup] =
                            new ChartExtState.TimingGroupAngle
                            {
                                AngleX = (int)ReadLineFraction(note, 0),
                                AngleY = (int)ReadLineFraction(note, 1),
                                NoShadow = ReadLineFraction(note, 2) == 1,
                                IgnoreMirror = ReadLineFraction(note, 3) == 1,
                            };
                        continue;
                    }

                    if (note.Type == 3 &&
                        containerMagic == ChartExtState.BombAreaMagic)
                    {
                        bombAreaSourceTargets.Add(note.Group);
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.TrackMoveMagic)
                    {
                        float x = note.Pairs[0] / 1000000f;
                        float y = note.Pairs[2] / 1000000f;
                        float z = note.Pairs[4] / 1000000f;
                        float xoz = note.Pairs[6] / 1000000f;
                        int yoz = (int)(uint)note.Group;
                        int xoy = (int)(uint)((ulong)note.Group >> 32);
                        ChartExtState.TrackMoves.Add(new ChartExtState.TrackMoveEntry
                        {
                            TimeMs = note.StartMs,
                            X = x,
                            Y = y,
                            Z = z,
                            AngXoz = xoz,
                            AngYoz = yoz / 1000f,
                            AngXoy = xoy / 1000f,
                            Ease = (int)(note.Flags & 0xFF),
                            DurationMs = note.EndMs - note.StartMs,
                            SourceOrder = currentNoteOrder,
                        });
                        continue;
                    }

                    // showtext 容器：锁存 (时间, 文本 id) 后从载荷中移除（游戏完全看不到该音符）。
                    if (note.Type == 3 && containerMagic == ChartExtState.ShowTextMagic)
                    {
                        ChartExtState.ShowTextEntries.Add(new ChartExtState.ShowTextEntry
                        {
                            TimeMs = note.StartMs,
                            Id = note.Group,
                            Size = note.Pairs[1] != 0 ? note.Pairs[0] / note.Pairs[1] : 0,
                            SourceOrder = currentNoteOrder,
                        });
                        continue;
                    }

                    // 旧表示在此补打 flag；新表示文件里已带（保持不变，幂等）
                    if (note.Type == 5 && noInputGroups.Contains(note.Group))
                        note.Flags |= ChartExtState.NoInputFlag;
                    keptNotes.Add(note);
                }

                var keptEvents = new System.Collections.Generic.List<Icp1Codec.Event>(chart.Events.Count);
                int eventSourceOrder = 0;
                foreach (Icp1Codec.Event ev in chart.Events)
                {
                    int currentEventOrder = eventSourceOrder++;
                    // timinggroup 组内变速（type5，value1=double 倍率，
                    // value2 低 32 位=float 组号，高 32 位=float 组 BPM）：
                    // 剥离进状态，运行期用它合成该组独立的 W(t)=∫speed dt
                    // 时间线；组 BPM 只用于长音符 record 密度。
                    if (ev.Type == 5)
                    {
                        ChartExtState.GroupSpeeds.Add(new ChartExtState.GroupSpeed
                        {
                            TimeMs = ev.TimeMs,
                            Group = (int)BitConverter.Int32BitsToSingle((int)(uint)ev.Value2),
                            Mult = BitConverter.Int64BitsToDouble((long)ev.Value1),
                            Bpm = BitConverter.Int32BitsToSingle(
                                (int)(uint)(ev.Value2 >> 32)),
                            SourceOrder = currentEventOrder,
                        });
                        continue;
                    }
                    // 只剔除本 Mod 的 noinput 事件；原生 BPM 过渡保留（随后按序重编号）
                    if (!(ev.Type == 2 && ev.TimeMs == 0 && ev.Value2 == 0)) keptEvents.Add(ev);
                }
                ChartExtState.GroupSpeeds.Sort(CompareTimeAndOrder);
                ChartExtState.SceneControls.Sort(CompareTimeAndOrder);
                ChartExtState.TrackMoves.Sort(CompareTimeAndOrder);
                ChartExtState.HideGroupControlledTimingGroups.Clear();
                foreach (ChartExtState.SceneControlEntry entry
                         in ChartExtState.SceneControls)
                {
                    if (entry.Mode == ChartExtState.SceneHideGroup &&
                        ChartExtState.IsSceneControlGroupTarget(entry.GroupId))
                        ChartExtState.HideGroupControlledTimingGroups.Add(
                            entry.GroupId);
                }
                ChartExtState.SkyColorEvents.Sort(CompareTimeAndOrder);
                ChartExtState.LineEntries.Sort(CompareTimeAndOrder);
                ChartExtState.ArcEntries.Sort(CompareTimeAndOrder);
                ChartExtState.Flick3DEntries.Sort(CompareTimeAndOrder);
                ChartExtState.BombAreaEntries.Clear();
                ChartExtState.BombAreaIds.Clear();

                // Dropping the noinput (type 2) events leaves gaps in the event ids
                // (e.g. 0,1,4,5,..). The runtime consumes the compiled event list by
                // index, and a gap made the whole chart scroll with a wrong speed
                // reading - renumber the survivors consecutively like a freshly
                // packed chart would have them.
                for (int i = 0; i < keptEvents.Count; i++)
                    keptEvents[i].Id = (ulong)i;

                // 全局视觉速度由 track(type0) 决定；bpm(type1/2) 只负责
                // 小节线，不进入 W_global。
                for (int speedOrder = 0;
                     speedOrder < keptEvents.Count;
                     speedOrder++)
                {
                    Icp1Codec.Event ev = keptEvents[speedOrder];
                    if (ev.Type != 0) continue;
                    ChartExtState.SpeedEvents.Add(new ChartExtState.SpeedEvent
                    {
                        TimeMs = ev.TimeMs,
                        Mult = BitConverter.Int64BitsToDouble((long)ev.Value1),
                        SourceOrder = speedOrder,
                    });
                }
                ChartExtState.SpeedEvents.Sort(CompareTimeAndOrder);

                // BD Studio files may appear grouped by timinggroup instead of
                // chronological order. The runtime consumes the exported note
                // array in chronological order, so use the same stable ordering
                // as the Python converter. Visual-only record compaction is done
                // later on the compiled record slices and must not reorder notes.
                keptNotes.Sort((a, b) =>
                {
                    int c = a.StartMs.CompareTo(b.StartMs);
                    if (c != 0) return c;
                    c = a.EndMs.CompareTo(b.EndMs);
                    return c != 0 ? c : a.Index.CompareTo(b.Index);
                });

                var bombAreaOldKeptIds =
                    new HashSet<long>();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    if (!bombAreaSourceTargets.Contains(note.Index))
                        continue;
                    if (note.Type != 5)
                        throw new InvalidOperationException(
                            "bombarea marker references a non-SkyArea note");
                    // PartitionVisualNotes uses the pre-migration list
                    // position for OldIdByNew. The note is renumbered later,
                    // so keep `i` here; marker.Group already targets this
                    // position in the final packed order.
                    bombAreaOldKeptIds.Add(i);
                }
                if (bombAreaOldKeptIds.Count !=
                    bombAreaSourceTargets.Count)
                    throw new InvalidOperationException(
                        "bombarea marker references a missing SkyArea note");

                // The flag only identifies which native note owns an independent
                // visual. Capture the pre-migration id, then remove the marker
                // before the game consumes the payload.
                var independentNativeVisualOldIds =
                    new HashSet<long>();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 4 &&
                        (note.Flags & ChartExtState.Flick3DNativeFlag) != 0)
                    {
                        independentNativeVisualOldIds.Add((long)i);
                        note.Flags &= ~(uint)ChartExtState.Flick3DNativeFlag;
                    }
                    else if (note.Type == 5 &&
                        (note.Flags & ChartExtState.ArcNativeFlag) != 0)
                    {
                        independentNativeVisualOldIds.Add((long)i);
                        note.Flags &= ~(uint)ChartExtState.ArcNativeFlag;
                    }
                }
                // Do not rewrite authored SkyArea duration or group ids here.
                // Imported chart data must retain its original geometry and
                // grouping; compatibility belongs in an independent runtime.

                // Latch the note ids of the extended statements; the encoder writes
                // id = position, so the runtime patches can match on these ids alone.
                // The marker bits are then stripped from the exported payload: the
                // game must receive fully vanilla note records, the mod remembers
                // which ids carry the extended behaviour by itself.
                var legacyNoInputIds =
                    new System.Collections.Generic.HashSet<long>();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 1 && !SkynotePlan.IsCarrier(note) &&
                        (note.Flags & ChartExtState.BombFlag) != 0)
                    {
                        ChartExtState.BombIds.Add(i);
                        note.Flags &= ~(uint)ChartExtState.BombFlag;
                    }
                    else if (note.Type == 5 && (note.Flags & ChartExtState.NoInputFlag) != 0)
                    {
                        legacyNoInputIds.Add(i);
                        note.Flags &= ~(uint)ChartExtState.NoInputFlag;
                    }
                }

                // timinggroup：把每音符的组号从 group 高 32 位剥离进运行期状态，
                // 导出载荷里的 group 恢复 vanilla 语义（trackmove 的 group 是坐标数据，跳过）。
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 3) continue;
                    uint packedGroup = (uint)((ulong)note.Group >> 32);
                    int g = (int)(packedGroup & ChartExtState.TimingGroupIdMask);
                    if (g != 0)
                    {
                        ChartExtState.NoteTimingGroup[i] = g;
                        if ((packedGroup & (ChartExtState.TimingGroupNoInputBit |
                                            ChartExtState.TimingGroupNoClipBit)) != 0)
                            ChartExtState.NoInputTimingGroups.Add(g);
                        if ((packedGroup & ChartExtState.TimingGroupNoClipBit) != 0)
                            ChartExtState.NoClipTimingGroups.Add(g);
                        note.Group = (long)((ulong)note.Group & 0xFFFFFFFF);
                    }
                }

                // 重新编号：剔除 trackmove/showtext 容器后原 id 会留下空档，而游戏约定
                // note id = 数组位置（我们的运行期锁存也按位置匹配）。
                // 地键组号仍按位置写回；skyarea 的连续链号由转谱阶段单独维护。
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    note.Index = i;
                    if (note.Type == 1 || note.Type == 2 || note.Type == 4)
                        note.Group = i;
                }

                // noinput/noclip are visual-only by definition. Remove every
                // target type before encoding so the native compiler never sees
                // their notes, records, scoring entries or judgement effects.
                var noteTimingGroupBeforeMigration =
                    new System.Collections.Generic.Dictionary<long, int>(
                        ChartExtState.NoteTimingGroup);
                var bombIdsBeforeMigration =
                    new System.Collections.Generic.HashSet<long>(
                        ChartExtState.BombIds);
                var freeGround = FreeGround.Prepare(keptNotes, noteTimingGroupBeforeMigration,
                    bombIdsBeforeMigration);
                SkynotePlan skynotes = SkynotePlan.Extract(keptNotes,
                    noteTimingGroupBeforeMigration, ChartExtState.NoInputTimingGroups,
                    ChartExtState.NoClipTimingGroups);
                BombPlan bombPlan = BombPlan.TryBuild(
                    keptNotes,
                    noteTimingGroupBeforeMigration,
                    ChartExtState.NoInputTimingGroups,
                    ChartExtState.NoClipTimingGroups,
                    bombIdsBeforeMigration,
                    legacyNoInputIds);
                if (bombIdsBeforeMigration.Count > 0 &&
                    bombPlan == null)
                    throw new InvalidOperationException(
                        "bomb plan could not describe the authored bombs");
                ChartIngressPartition partition =
                    ChartIngress.PartitionVisualNotes(
                        keptNotes,
                        legacyNoInputIds,
                        noteTimingGroupBeforeMigration,
                        ChartExtState.NoInputTimingGroups,
                        ChartExtState.NoClipTimingGroups,
                        bombIdsBeforeMigration);
                keptNotes = partition.NativeNotes;
                var oldIdByNew = partition.OldIdByNew;
                var visualNotes = partition.VisualNotes;
                int removedVisualNotes = partition.RemovedCount;
                skynotes?.BindAndPrepareNative(keptNotes, oldIdByNew);
                if (bombPlan != null &&
                    !bombPlan.BindAfterPartition(
                        oldIdByNew, visualNotes))
                    throw new InvalidOperationException(
                        "bomb plan could not bind post-ingress ids");
                int nativeSkyAreaCount = 0;
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    note.Index = i;
                    if (note.Type == 1 || note.Type == 2 || note.Type == 4)
                        note.Group = i;
                    if (note.Type == 5)
                        nativeSkyAreaCount++;
                }
                ChartExtState.ExpectedSkyAreaCount =
                    nativeSkyAreaCount;

                ChartExtState.NoteTimingGroup.Clear();
                ChartExtState.BombIds.Clear();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    long oldId = oldIdByNew[i];

                    if (noteTimingGroupBeforeMigration.TryGetValue(
                            oldId, out int timingGroup))
                        ChartExtState.NoteTimingGroup[i] = timingGroup;
                    if (bombIdsBeforeMigration.Contains(oldId))
                        ChartExtState.BombIds.Add(i);
                    if (independentNativeVisualOldIds.Contains(oldId))
                        ChartExtState.IndependentNativeVisualIds.Add(i);
                    if (bombAreaOldKeptIds.Contains(oldId))
                        ChartExtState.BombAreaIds.Add(i);
                }

                FreeGround.Bind(freeGround, oldIdByNew, visualNotes, ChartExtState.IndependentNativeVisualIds);

                // L2：组时间线起点 = 组内第一个 note 的 start。
                ChartExtState.GroupOrigins.Clear();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    int timingGroup = ChartExtState.TimingGroupOf(i);
                    if (timingGroup <= 0)
                        continue;
                    double start = keptNotes[i].StartMs;
                    if (!ChartExtState.GroupOrigins.TryGetValue(
                            timingGroup, out double current) ||
                        start < current)
                        ChartExtState.GroupOrigins[timingGroup] = start;
                }

                if (skynotes != null)
                    foreach (var sky in skynotes.Notes)
                        if (sky.TimingGroup > 0 &&
                            (!ChartExtState.GroupOrigins.TryGetValue(sky.TimingGroup, out double origin) || sky.TimeMs < origin))
                            ChartExtState.GroupOrigins[sky.TimingGroup] = sky.TimeMs;

                if (visualNotes.Count > 0)
                {
                    ChartExtMod.Log.Msg(
                        $"[ChartExt] precompile visual notes: " +
                        $"{removedVisualNotes} removed from native payload " +
                        $"(remaining native notes={keptNotes.Count})");
                }
                // Capture authored group identity before the runtime block
                // planner replaces low 32 bits with a monotonic runtime alias.
                // setcolor and the independent visual layer keep using this map.
                ChartExtState.SkyAreaGroupById.Clear();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 5)
                        ChartExtState.SkyAreaGroupById[i] =
                            (long)((ulong)note.Group & 0xFFFFFFFF);
                }

                ChartIngressResult transformedIngress =
                    ChartIngress.FromCurrentState(
                        key, source, keptNotes, keptEvents, nativeT2,
                        bombPlan);
                transformedIngress.Skynotes = skynotes;
                // Snapshot all visual descriptors while note.Group still carries the
                // authored color group. Only the native payload needs aliases.
                for (int i = 0; i < visualNotes.Count; i++)
                    transformedIngress.VisualChart.Add(
                        visualNotes[i]);
                transformedIngress.SkyBlocks?.ExcludeVisualMembers(
                    ChartExtState.IndependentNativeVisualIds);
                List<long> negativeSkyIds =
                    AddNegativeSkyVisuals(
                        keptNotes, transformedIngress.VisualChart);
                int extensionRuntimeGroupAliases =
                    transformedIngress.SkyBlocks
                        ?.ApplyRuntimeGroups(keptNotes) ?? 0;
                if (extensionRuntimeGroupAliases > 0)
                {
                    ChartExtMod.Log.Msg(
                        $"[ChartExt] skyarea runtime groups: " +
                        $"{extensionRuntimeGroupAliases} note(s) aliased " +
                        $"monotonically");
                }
                transformedIngress.SkyBlocks
                    ?.ExcludeVisualMembers(negativeSkyIds);
                chart.Notes.Clear();
                chart.Notes.AddRange(keptNotes);
                chart.Events.Clear();
                chart.Events.AddRange(keptEvents);

                // 防御性兜底：处理完成后若没有任何真实扩展内容（trackmove / noinput / bomb 全空），
                // 说明只是入口判据误触发——保持原始字节不变，绝不重编码非本 Mod 的谱面。
                if (skynotes == null && ChartExtState.TrackMoves.Count == 0 && noInputGroups.Count == 0 &&
                    ChartExtState.BombIds.Count == 0 &&
                    ChartExtState.BombAreaIds.Count == 0 &&
                    freeGround == null && removedVisualNotes == 0 &&
                    ChartExtState.ShowTextEntries.Count == 0 && ChartExtState.NoteTimingGroup.Count == 0 &&
                    ChartExtState.GroupSpeeds.Count == 0 &&
                    !ChartExtState.HasAudioOffset && ChartExtState.SceneControls.Count == 0 &&
                    ChartExtState.SkyColorEvents.Count == 0 &&
                    ChartExtState.LineEntries.Count == 0 &&
                    ChartExtState.ArcEntries.Count == 0 &&
                    ChartExtState.Flick3DEntries.Count == 0 &&
                    ChartExtState.NoInputTimingGroups.Count == 0)
                {
                    ChartExtState.RollbackTransform(transform);
                    transform = null;
                    ChartExtState.ResetChartState();
                    ChartExtState.LastChartIsExtension = false;
                    ChartExtState.LastChartName = key;
                    ChartRuntimeContext.Begin(ChartIngress.NativeOnly(
                        key, source, chart.Notes, chart.Events, nativeT2));
                    LogOnce(source, key, length, Head(data), "passthrough(no extension content)", null);
                    return;
                }
                NormalizeGlobalNegativeBpm(chart);
                OwnedHoldRuntimeGroups.Apply(chart.Notes);
                double initialVisualSpeed = IndependentVisualClock.ReadInitialGlobalSpeed(chart.Events);
                double initialLineSpeed = ChartExtState.LineEntries.Count == 0
                    ? 1.0 : initialVisualSpeed;
                byte[] encoded = Icp1Codec.Encode(chart, key);
                var managed = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(encoded);
                PinSpanArray(managed);
                preparedRuntime =
                    ChartRuntimeContext.Prepare(transformedIngress);
                if (preparedRuntime == null)
                    throw new InvalidOperationException(
                        "chart runtime frame could not be prepared");
                var replacementSpan =
                    new Il2CppSystem.ReadOnlySpan<byte>(
                    (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<byte>)(object)managed);
                ChartRuntimeLifecycle.DisposeForChartTransform();
                if (negativeSkyIds != null)
                {
                    for (int i = 0; i < negativeSkyIds.Count; i++)
                        NegativeSpeedVisualRuntime.RegisterIndependentSky(
                            negativeSkyIds[i]);
                }
                span = replacementSpan;
                spanReplaced = true;
                ChartRuntimeContext.InstallPrepared(preparedRuntime);
                preparedRuntime = null;
                IndependentVisualClock.Configure(
                    ChartExtState.ChartGeneration, initialVisualSpeed);
                LineVisualRuntime.ConfigureInitialGlobalSpeed(
                    ChartExtState.ChartGeneration, initialLineSpeed);
                SkynoteRuntime.InstallParsedSource(encoded, key);
                ChartExtState.CommitTransform(transform);
                transform = null;

                ChartExtMod.Log.Msg($"[ChartExt] transformed via {source}: key='{key}' {length}->{encoded.Length} bytes, " +
                                    $"(ptr {resolvedVia}) notes {chart.Notes.Count}, events {chart.Events.Count}, " +
                                    $"trackmoves {ChartExtState.TrackMoves.Count}, visual-notes {removedVisualNotes} (legacy groups {noInputGroups.Count}), " +
                                    $"arcs {ChartExtState.ArcEntries.Count}, 3d-flicks {ChartExtState.Flick3DEntries.Count}, " +
                                    $"speed events {ChartExtState.SpeedEvents.Count}, nativeT2 {nativeT2}");
            }
            catch (Exception e)
            {
                ChartRuntimeContext.DiscardPrepared(preparedRuntime);
                ChartExtState.RollbackTransform(transform);
                if (spanReplaced)
                    span = originalSpan;
                if (_logged < 80) { _logged++; ChartExtMod.Log.Error($"[ChartExt] transform failed ({source}): {e}"); }
            }
        }

        /// <summary>
        /// 全局负 BPM：小节线按 |bpm| 正向推进，速度取反为负 track。
        /// 负 BPM 事件本身不进入引擎（避免 _pb 生成负间隔 record）。
        /// 只处理全局 type1/2；组内 BPM 走 type5，不经过这里。
        /// </summary>
        private static void NormalizeGlobalNegativeBpm(
            Icp1Codec.Chart chart)
        {
            double chartBpm =
                BitConverter.Int32BitsToSingle((int)chart.U20);
            if (!(chartBpm > 0.0) ||
                double.IsNaN(chartBpm) ||
                double.IsInfinity(chartBpm))
                return;

            var added = new List<Icp1Codec.Event>();
            for (int i = 0; i < chart.Events.Count; i++)
            {
                Icp1Codec.Event ev = chart.Events[i];
                if (ev.Type != 1 && ev.Type != 2)
                    continue;
                double bpm = BitConverter.Int64BitsToDouble((long)ev.Value1);
                if (!(bpm < 0.0) ||
                    double.IsNaN(bpm) ||
                    double.IsInfinity(bpm))
                    continue;
                ev.Value1 = (ulong)BitConverter
                    .DoubleToInt64Bits(-bpm);
                double trackMult = bpm / chartBpm;
                added.Add(new Icp1Codec.Event
                {
                    TimeMs = ev.TimeMs,
                    Type = 0,
                    Value1 = (ulong)BitConverter
                        .DoubleToInt64Bits(trackMult),
                    Value2 = 0,
                });
                // Mod 自己的速度曲线必须与交给引擎的载荷一致，
                // 否则 WGlobal 会把负速段当成 0 速，视觉投影随之错位。
                ChartExtState.SpeedEvents.Add(new ChartExtState.SpeedEvent
                {
                    TimeMs = ev.TimeMs,
                    Mult = trackMult,
                    SourceOrder = ChartExtState.SpeedEvents.Count,
                });
            }
            if (added.Count == 0)
                return;
            ChartExtState.SpeedEvents.Sort(CompareTimeAndOrder);

            var merged = new List<(Icp1Codec.Event Event, int Priority, int Seq)>(
                chart.Events.Count + added.Count);
            for (int i = 0; i < chart.Events.Count; i++)
                merged.Add((chart.Events[i], 0, i));
            for (int i = 0; i < added.Count; i++)
                merged.Add((added[i], 1, chart.Events.Count + i));
            merged.Sort((a, b) =>
            {
                int order = a.Event.TimeMs.CompareTo(b.Event.TimeMs);
                if (order != 0)
                    return order;
                order = a.Priority.CompareTo(b.Priority);
                if (order != 0)
                    return order;
                return a.Seq.CompareTo(b.Seq);
            });
            chart.Events.Clear();
            for (int i = 0; i < merged.Count; i++)
            {
                merged[i].Event.Id = (ulong)i;
                chart.Events.Add(merged[i].Event);
            }
            ChartExtMod.Log.Msg(
                $"[ChartExt] global negative bpm: {added.Count} " +
                "segment(s) use |bpm| for bars and negative track");
        }

        private static bool IsCustomChartKey(string key)
        {
            try
            {
                return InFalsusChartExt.CustomSong.Lifecycle
                    .CustomSongRuntime.TryGetChartByAnyKey(
                        key, out _);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Clean custom charts keep their payload byte-for-byte unchanged but
        /// still use Mod-owned SkyBlock visuals. Copy the global track()
        /// timeline into Mod state so W_global(t) is not a constant-speed line.
        /// </summary>
        private static void CaptureGlobalSpeedEvents(
            System.Collections.Generic.IReadOnlyList<Icp1Codec.Event> events)
        {
            ChartExtState.SpeedEvents.Clear();
            if (events == null)
                return;
            for (int i = 0; i < events.Count; i++)
            {
                Icp1Codec.Event ev = events[i];
                if (ev.Type != 0) continue;
                ChartExtState.SpeedEvents.Add(
                    new ChartExtState.SpeedEvent
                    {
                        TimeMs = ev.TimeMs,
                        Mult = BitConverter.Int64BitsToDouble(
                            (long)ev.Value1),
                        SourceOrder = i,
                    });
            }
            ChartExtState.SpeedEvents.Sort(CompareTimeAndOrder);
        }

        private static int CompareTimeAndOrder(
            ChartExtState.TrackMoveEntry a,
            ChartExtState.TrackMoveEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            ChartExtState.GroupSpeed a,
            ChartExtState.GroupSpeed b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            ChartExtState.SceneControlEntry a,
            ChartExtState.SceneControlEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            ChartExtState.SkyColorEntry a,
            ChartExtState.SkyColorEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            ChartExtState.LineEntry a,
            ChartExtState.LineEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            ChartExtState.ArcEntry a,
            ChartExtState.ArcEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            ChartExtState.Flick3DEntry a,
            ChartExtState.Flick3DEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static float ReadLineFraction(
            Icp1Codec.Note note, int pairIndex)
        {
            if (!note.TryGetScaledPair(
                    pairIndex, out int numerator, out int denominator) ||
                denominator == 0)
                return 0f;
            return numerator / (float)denominator;
        }

        private static List<long> AddNegativeSkyVisuals(
            List<Icp1Codec.Note> notes,
            VisualChart visualChart)
        {
            var result = new List<long>();
            if (visualChart == null) return result;
            for (int i = 0; i < notes.Count; i++)
            {
                Icp1Codec.Note note = notes[i];
                if (note.Type != 5) continue;
                int group = ChartExtState.NoteTimingGroup
                    .TryGetValue(i, out int timingGroup)
                    ? timingGroup : 0;
                if (!HasNegativeSpeed(
                        group, note.StartMs, note.EndMs))
                    continue;
                var descriptor = VisualNoteDescriptor.FromNative(
                    note,
                    VisualNoteKind.SkyArea,
                    VisualNoteLifetime.NoInput,
                    group);
                descriptor.VisualId =
                    (1L << 62) |
                    (descriptor.SourceId &
                     0x0FFFFFFFFFFFFFFFL);
                if (visualChart.Ids.Contains(descriptor.VisualId))
                    continue;
                visualChart.Add(descriptor);
                result.Add(note.Index);
            }
            return result;
        }

        private static bool HasNegativeSpeed(
            int group, double startMs, double endMs)
        {
            if (group == 0)
            {
                double mult = 1.0;
                bool negative = false;
                for (int i = 0; i < ChartExtState.SpeedEvents.Count; i++)
                {
                    ChartExtState.SpeedEvent ev =
                        ChartExtState.SpeedEvents[i];
                    if (ev.TimeMs <= startMs)
                    {
                        mult = ev.Mult;
                        continue;
                    }
                    if (ev.TimeMs > endMs) break;
                    if (mult < 0.0 || ev.Mult < 0.0)
                        negative = true;
                    mult = ev.Mult;
                }
                return negative || mult < 0.0;
            }
            double groupMult = 1.0;
            bool groupNegative = false;
            for (int i = 0; i < ChartExtState.GroupSpeeds.Count; i++)
            {
                ChartExtState.GroupSpeed speed =
                    ChartExtState.GroupSpeeds[i];
                if (speed.Group != group) continue;
                if (speed.TimeMs <= startMs)
                {
                    groupMult = speed.Mult;
                    continue;
                }
                if (speed.TimeMs > endMs) break;
                if (groupMult < 0.0 || speed.Mult < 0.0)
                    groupNegative = true;
                groupMult = speed.Mult;
            }
            return groupNegative || groupMult < 0.0;
        }

        private static int CompareTimeAndOrder(
            ChartExtState.SpeedEvent a,
            ChartExtState.SpeedEvent b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private static int CompareTimeAndOrder(
            double leftTime,
            int leftOrder,
            double rightTime,
            int rightOrder)
        {
            int time = leftTime.CompareTo(rightTime);
            return time != 0
                ? time
                : leftOrder.CompareTo(rightOrder);
        }

        private static void ReplaceEncodedSpan(
            ref Il2CppSystem.ReadOnlySpan<byte> span,
            string key,
            Icp1Codec.Chart chart)
        {
            byte[] encoded = Icp1Codec.Encode(chart, key);
            var managed =
                new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(
                    encoded);
            PinSpanArray(managed);
            span = new Il2CppSystem.ReadOnlySpan<byte>(
                (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<byte>)
                (object)managed);
        }

        private static void PinSpanArray(object managed)
        {
            PinnedArrays.Add(managed);
        }

        private static void ReleasePinnedArrays()
        {
            PinnedArrays.Clear();
        }

        private static void EndGabCall(GabCallScope scope)
        {
            if (scope == null || scope.Completed) return;
            scope.Completed = true;
            if (_gabCallDepth > 0)
                _gabCallDepth--;
            if (_gabCallDepth == 0)
                ReleasePinnedArrays();
        }

        /// <summary>Copies the span bytes from a candidate pointer, but only when the
        /// target really begins with the ICP1 magic so a wrong wrapper guess is skipped
        /// instead of corrupting the transform.</summary>
        private static byte[] TryCopy(IntPtr pointer, int length, ref string via, string candidate)
        {
            if (pointer == IntPtr.Zero) return null;
            try
            {
                if (Marshal.ReadInt32(pointer) != 0x31504349) return null; // 'I','C','P','1'
                byte[] data = new byte[length];
                Marshal.Copy(pointer, data, 0, length);
                via = candidate;
                return data;
            }
            catch
            {
                return null;
            }
        }

        private static string Head(byte[] data)
        {
            int n = Math.Min(8, data.Length);
            var sb = new System.Text.StringBuilder(n * 2);
            for (int i = 0; i < n; i++) sb.Append(data[i].ToString("X2"));
            return sb.ToString();
        }

        private static void LogOnce(string source, string key, int length, string head, string status, string extra)
        {
            if (_logged >= 60) return;
            _logged++;
            ChartExtMod.Log.Msg($"[ChartExt] IfceLookup0150[{source}] key='{key}' len={length} head={head} -> {status}{(extra == null ? "" : " " + extra)}");
        }
    }

    /// <summary>
    /// Materialize the compiled IL2CPP Memory&lt;_cH&gt; slices before the
    /// native note-timeline builder consumes them. Without this pass the
    /// interop wrapper can expose an incomplete record dictionary to _kb and
    /// the chart aborts after its first judged note.
    /// </summary>
    [HarmonyPatch]
    internal static class CompiledRecordWarmup
    {
        private static int _errors;

        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable(
                "logicalNotePlayerKb");

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony(
                "logicalNotePlayerKb");

        [HarmonyPrefix]
        private static void Prefix(Il2Cppifapp.Game.LogicalNotePlayer __instance)
        {
            if (!BuildProfile.Supports(NativeCapability.ChartIngress) ||
                !BuildProfile.SupportsNativeRead)
                return;
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero ||
                    !ChartExtState.LastChartIsExtension)
                    return;
                IfceRef0008.IfceRef0024 compiled = __instance.IfceRef0222;
                if (compiled == null || compiled.Pointer == IntPtr.Zero) return;
                var records = compiled.IfceRef0223;
                if (records == null || records.Pointer == IntPtr.Zero) return;
                foreach (var pair in records)
                {
                    Il2CppSystem.Memory<IfceRef0012.IfceRef0021> memory = pair.Value;
                    if (memory._object == null || memory._object.Pointer == IntPtr.Zero)
                        continue;
                    _ = memory._index;
                    _ = memory._length;
                }
            }
            catch (Exception error)
            {
                if (_errors++ < 4)
                    ChartExtMod.Log.Error("[ChartExt] compiled record warmup failed: " + error.Message);
            }
        }
    }

    /// <summary>
    /// Builds runtime slot tables for the native notes that remain after
    /// noinput/noclip have been removed by ChartIngress.
    /// </summary>
    [HarmonyPatch]
    internal static class ChartCompilePatch
    {
        private static int _logged;

        // Local to this compilation. Never retain a native address across a retry.
        private readonly record struct LaneUpdate(IntPtr Address, FreeGround.Span Span);

        private static void ApplyCrossings(List<LaneUpdate> updates, int expected,
            int firstOffset, int lastOffset)
        {
            if (updates.Count != expected)
                throw new InvalidDataException("Missing free ground slots");
            foreach (var item in updates)
                if (Marshal.ReadInt32(item.Address, firstOffset) != item.Span.MainFirst ||
                    Marshal.ReadInt32(item.Address, lastOffset) != item.Span.MainLast)
                    throw new InvalidDataException("Unexpected free ground initialization span");
            int touched = 0;
            try
            {
                foreach (var item in updates)
                {
                    touched++;
                    Marshal.WriteInt32(item.Address, firstOffset, item.Span.First);
                    Marshal.WriteInt32(item.Address, lastOffset, item.Span.Last);
                    if (Marshal.ReadInt32(item.Address, firstOffset) != item.Span.First ||
                        Marshal.ReadInt32(item.Address, lastOffset) != item.Span.Last)
                        throw new InvalidDataException("Free ground lane readback failed");
                }
            }
            catch
            {
                while (touched > 0)
                {
                    var item = updates[--touched];
                    Marshal.WriteInt32(item.Address, firstOffset, item.Span.MainFirst);
                    Marshal.WriteInt32(item.Address, lastOffset, item.Span.MainLast);
                }
                throw;
            }
        }

        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable(
                "logicalNotePlayerIb");

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony(
                "logicalNotePlayerIb");

        [HarmonyPrefix]
        private static void Prefix(Il2Cppifapp.Game.LogicalNotePlayer __instance, string __0, ref bool __4)
        {
            PracticeNativeLoad.BindMirror(__instance, __0, ref __4);
            FreeGround.Mirror = __4;
            OwnedNativeChartModel.BindGroupMirror(__0, ref __4);
            if (ChartRuntimeContext.IsActive)
            {
                ChartRuntimeContext.Current.CrossingsRestored = false;
                ChartRuntimeContext.Current.Outside = null;
                ChartRuntimeContext.Current.JudgmentTail = default;
            }
            if (!BuildProfile.Supports(NativeCapability.ChartIngress) ||
                !BuildProfile.SupportsNativeRead)
                return;
            SkynoteRuntime.BeginCompile(__instance);
            AutoplayRuntime.ResetForChartSwitch();
            TimingGroupRuntime.BeginCompile();
            // 每次编译重新锁存槽位，避免重复编译时累积。
            ChartExtState.SkyAreaSlots.Clear();
            ChartExtState.GroupedSlots.Clear();
            ChartExtState.NegativeSpeedSlots.Clear();
            ChartExtState.IndependentVisualSlots.Clear();
        }

        [HarmonyPostfix]
        private static void Postfix(Il2Cppifapp.Game.LogicalNotePlayer __instance)
        {
            if (!BuildProfile.Supports(NativeCapability.ChartIngress) ||
                !BuildProfile.SupportsNativeRead)
                return;
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero)
                {
                    return;
                }
                IfceRef0008.IfceRef0024 compiled = __instance.IfceRef0222;
                if (compiled == null || compiled.Pointer == IntPtr.Zero)
                {
                    return;
                }
                SkynoteRuntime.OnChartCompiled(__instance);
                // L4 改在首帧渲染执行（编译 Postfix 时运行期数据尚未定型）。

                var sides = compiled.IfceRef0248;
                if (sides == null)
                {
                    return;
                }
                if (!InteropUtil.ResolveRecordLayout())
                {
                    return;
                }

                ChartExtState.AutoplayDues.Clear();
                var frame = ChartRuntimeContext.Current;
                var crossings = ChartRuntimeContext.IsActive
                    ? FreeGround.Crossings(frame.VisualChart, FreeGround.Mirror) : null;
                var outside = ChartRuntimeContext.IsActive
                    ? OutsideGround.Create(frame.VisualChart, __instance.Pointer, compiled.Pointer) : null;
                var updates = crossings == null ? null : new List<LaneUpdate>(crossings.Count);
                int generation = ChartExtState.CompileGeneration;
                int lastLongEndMs = 0;
                bool allowTimingGroup =
                    BuildProfile.Supports(NativeCapability.TimingGroup);
                bool allowAutoplay =
                    BuildProfile.Supports(NativeCapability.Autoplay);
                for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
                {
                    if (!sides.ContainsKey((IfceRef0008.IfceRef0030)side)) continue;
                    IfceRef0008.IfceRef0023 list = sides[(IfceRef0008.IfceRef0030)side];
                    if (list == null || list.Pointer == IntPtr.Zero) continue;
                    Il2CppStructArray<IfceRef0008.IfceRef0022> notes = list.IfceRef0249;
                    int count = list.IfceRef0250;
                    if (notes == null || count <= 0) continue;
                    IntPtr notesData = notes.Pointer + InteropUtil.ArrayDataOffset;
                    if (side == 1 && (crossings != null || outside != null))
                    {
                        var owner = list.Pointer;
                        if (!BuildProfile.Current.CoreAbiValidated || count > notes.Length ||
                            Marshal.ReadIntPtr(owner, NativeLayoutCatalog.CompiledSide.MemoryObject) != notes.Pointer ||
                            Marshal.ReadInt32(owner, NativeLayoutCatalog.CompiledSide.MemoryIndex) != 0 ||
                            Marshal.ReadInt32(owner, NativeLayoutCatalog.CompiledSide.MemoryIndex + sizeof(int)) < count)
                            throw new InvalidDataException("Unsupported free ground slot view");
                    }
                    for (int i = 0; i < count && i < notes.Length; i++)
                    {
                        long id = notes[i].IfceRef0265;
                        bool isolated = outside != null && outside.Contains(id);
                        if (isolated)
                            outside.Bind(id, side, i, (int)notes[i].IfceRef0366, notes[i].IfceRef0375, notes[i].IfceRef0376);
                        if (side == 1 && crossings != null && crossings.TryGetValue(id, out var span))
                        {
                            if ((int)notes[i].IfceRef0366 != span.Type || notes[i].IfceRef0375 != span.Start ||
                                notes[i].IfceRef0376 != span.End || !ChartExtState.IndependentNativeVisualIds.Contains(id))
                                throw new InvalidDataException("Mismatched free ground slot " + id);
                            updates.Add(new LaneUpdate(notesData + checked(i * NativeLayoutCatalog.NoteStride), span));
                            crossings.Remove(id);
                        }
                        if ((int)notes[i].IfceRef0366 == 5)
                            ChartExtState.SkyAreaSlots.Add(
                                new ChartExtState.SideSlot
                                {
                                    Side = side,
                                    Position = i,
                                    Id = id,
                                });
                        if (allowTimingGroup && !SkynoteRuntime.IsManagedFor(__instance, id) &&
                            ChartExtState.NoteTimingGroup.TryGetValue(
                                id, out int timingGroup))
                            ChartExtState.GroupedSlots.Add(new ChartExtState.GroupSlot
                            {
                                Side = side,
                                Position = i,
                                Id = id,
                                Group = timingGroup,
                                Type = (int)notes[i].IfceRef0366,
                                StartMs = notes[i].IfceRef0375,
                                EndMs = notes[i].IfceRef0376,
                                CompiledOwner = compiled.Pointer,
                                CompileGeneration =
                                    ChartExtState.CompileGeneration,
                            });
                        int noteType = (int)notes[i].IfceRef0366;
                        if (ChartExtState.IndependentNativeVisualIds.Contains(id) &&
                            (noteType == 4 || noteType == 5))
                        {
                            ChartExtState.IndependentVisualSlots.Add(
                                new ChartExtState.GroupSlot
                                {
                                    Side = side,
                                    Position = i,
                                    Id = id,
                                    Group = ChartExtState.TimingGroupOf(id),
                                    Type = noteType,
                                    StartMs = notes[i].IfceRef0375,
                                    EndMs = notes[i].IfceRef0376,
                                    CompiledOwner = compiled.Pointer,
                                    CompileGeneration =
                                        ChartExtState.CompileGeneration,
                                });
                        }
                        if (noteType == 2 || noteType == 5)
                        {
                            var slot = new ChartExtState.NegativeSlot
                            {
                                Side = side,
                                Position = i,
                                Type = noteType,
                                Group = ChartExtState.TimingGroupOf(id),
                                Id = id,
                                StartMs = Marshal.ReadInt32(
                                    notesData +
                                    i * NativeLayoutCatalog.NoteStride +
                                    NativeLayoutCatalog.Note.StartMs),
                                EndMs = Marshal.ReadInt32(
                                    notesData +
                                    i * NativeLayoutCatalog.NoteStride +
                                    NativeLayoutCatalog.Note.EndMs),
                            };
                            ChartExtState.NegativeSpeedSlots.Add(slot);
                            // Density rebuilds can move a final tick up to the authored end.
                            lastLongEndMs = Math.Max(lastLongEndMs, slot.EndMs);
                        }
                        // Only input targets belong here. OutsideGround owns isolated
                        // records and neither input driver may press their histogram lane.
                        if (allowAutoplay && !isolated &&
                            !ChartExtState.BombIds.Contains(id) && !SkynoteRuntime.IsManagedFor(__instance, id))
                        {
                            ChartExtState.AutoplayDues.Add(new ChartExtState.AutoplayDue
                            {
                                StartMs = Marshal.ReadInt32(
                                    notesData + i * NativeLayoutCatalog.NoteStride +
                                    NativeLayoutCatalog.Note.StartMs),
                                EndMs = Marshal.ReadInt32(
                                    notesData + i * NativeLayoutCatalog.NoteStride +
                                    NativeLayoutCatalog.Note.EndMs),
                                Type = (int)notes[i].IfceRef0366,
                                Id = id,
                                Side = side,
                                Position = i,
                                SourceOrder =
                                    ChartExtState.AutoplayDues.Count,
                            });
                        }
                    }
                }
                if (outside != null || updates != null)
                {
                    if (!ChartRuntimeContext.IsActive || !ReferenceEquals(frame, ChartRuntimeContext.Current) ||
                        generation != ChartExtState.CompileGeneration || __instance.IfceRef0222?.Pointer != compiled.Pointer)
                        throw new InvalidDataException("Free ground chart changed during compilation");
                    outside?.Validate();
                }
                if (updates != null)
                {
                    ApplyCrossings(updates, updates.Count + crossings.Count,
                        NativeLayoutCatalog.Note.LaneFirst, NativeLayoutCatalog.Note.LaneLast);
                }
                if (frame != null && ChartRuntimeContext.IsActive && ReferenceEquals(frame, ChartRuntimeContext.Current))
                {
                    frame.Outside = outside;
                    frame.CrossingsRestored = true;
                    if (frame.IsExtension && generation == ChartExtState.CompileGeneration &&
                        __instance.IfceRef0222?.Pointer == compiled.Pointer)
                    {
                        // _Ib sets _xe from the last sorted judgment, before the tail
                        // guard adjusts it. An empty record pool uses a sentinel.
                        double end = compiled.IfceRef0267 > 0 ? Math.Max(__instance.IfceRef0226, lastLongEndMs) : 0;
                        if (double.IsFinite(end))
                            frame.JudgmentTail = (__instance.Pointer, generation, end);
                    }
                }
                ChartExtState.AutoplayDues.Sort((a, b) =>
                {
                    int time = a.StartMs.CompareTo(b.StartMs);
                    return time != 0
                        ? time
                        : a.SourceOrder.CompareTo(
                            b.SourceOrder);
                });
                NativeNoteSlotTable.ForceRefresh();
                SkyBlockJudgeRuntime.OnChartCompiled();
                SkyBlockVisualRuntime.OnChartCompiled();
                BombJudgeRuntime.OnChartCompiled(__instance);
            }
            catch (Exception e)
            {
                if (_logged < 40) { _logged++; ChartExtMod.Log.Error("[ChartExt] compile postfix failed: " + e); }
            }
        }

    }

}
