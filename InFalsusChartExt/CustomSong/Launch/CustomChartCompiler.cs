// Independent copy for startup compilation; never installs active state.
using System;
using System.Collections.Generic;
using System.IO;
namespace InFalsusChartExt
{
    internal sealed class CustomCompiledChart
    {
        internal readonly CustomCompileState State;
        internal readonly ChartIngressResult Ingress;
        internal readonly byte[] Encoded;
        internal readonly List<long> NegativeSkyIds;
        internal readonly bool AnomalyOnlyScreen;
        internal CustomCompiledChart(CustomCompileState state, ChartIngressResult ingress, byte[] encoded,
            List<long> negativeSkyIds, bool anomalyOnlyScreen)
        {
            State = state; Ingress = ingress; Encoded = encoded; NegativeSkyIds = negativeSkyIds;
            AnomalyOnlyScreen = anomalyOnlyScreen;
        }
    }
    internal sealed class CustomChartCompiler
    {
        private const int AnomalyScreenMode = 6;
        private readonly CustomCompilePolicy _policy;
        internal CustomChartCompiler(CustomCompilePolicy policy) { _policy = policy ?? throw new ArgumentNullException(nameof(policy)); }
        private CustomCompileState _state;
        private OwnedChartIngress _ingress;
        internal CustomCompiledChart Compile(byte[] data, string key)
        {
            _state = new CustomCompileState(_policy) { LastChartName = key };
            _ingress = new OwnedChartIngress(_state);
            const string source = "CustomStartup";
            if (data == null || data.Length < 28 || data.Length > 64 * 1024 * 1024 ||
                BitConverter.ToUInt32(data, 12) > 1_000_000 || BitConverter.ToUInt32(data, 16) > 100_000)
                throw new InvalidDataException("ICP1 source size/count exceeds supported native limits");
            CustomCompileBudget.Preflight(data.Length, BitConverter.ToUInt32(data, 12), BitConverter.ToUInt32(data, 16));
            if (!Icp1Codec.TryDecode(data, key, out var chart))
                throw new InvalidDataException("chart does not decode with its configured parser key");
            if (chart.Version != 1) throw new InvalidDataException("unsupported ICP1 version");
            for (int index = 0; index < chart.Notes.Count; index++)
            {
                CustomCompileBudget.Check();
                var note = chart.Notes[index];
                if (note.Index != index || note.Type < 1 || note.Type > 5 || note.Side > 4)
                    throw new InvalidDataException("invalid source note identity/type/side at " + index +
                        "; configured parser key may not match the file");
            }
            for (int index = 0; index < chart.Events.Count; index++)
                if (chart.Events[index].Type > 5)
                    throw new InvalidDataException("unsupported source event at " + index);
                int markerNotes = 0;
                int anomalyDeclarationIndex = -1;
                bool hasOrdinaryScreen = false, hasAnomalyScreen = false;
                foreach (Icp1Codec.Note n in chart.Notes)
                {
                    CustomCompileBudget.Check();
                    uint containerMagic = n.Type == 3 ? ((n.Flags >> 8) & 0xFFFFFF) : 0;
                    if (containerMagic == ChartExtState.SceneControlMagic)
                    {
                        int mode = (int)(n.Flags & 0xFF);
                        if (mode == ChartExtState.SceneScreen) hasOrdinaryScreen = true;
                        if (mode == AnomalyScreenMode)
                        {
                            if (IsAnomalyScreenDeclaration(n))
                            {
                                if (anomalyDeclarationIndex >= 0)
                                    throw new InvalidDataException("Duplicate ONLY_ANOMALY declaration");
                                anomalyDeclarationIndex = (int)n.Index;
                                continue;
                            }
                            hasAnomalyScreen = true;
                        }
                    }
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
                bool anomalyOnlyScreen = anomalyDeclarationIndex >= 0 || hasAnomalyScreen;
                if (anomalyOnlyScreen && hasOrdinaryScreen)
                    throw new InvalidDataException("Cannot mix ordinary and ONLY_ANOMALY SCREEN");
                if (anomalyDeclarationIndex >= 0 && hasAnomalyScreen)
                    throw new InvalidDataException("ONLY_ANOMALY declaration requires a chart without SCREEN events");
                // type2 有双重语义：
                //  - Mod 扩展 noinput：打包器固定 time=0、value2=0（value1=天域组号）；
                //  - 原生 BPM 过渡（demo 的 BpmChangeV3：bpm(t,bpm,拍数,mode≠0)）：time/拍数正常携带。
                // 只能用 time=0 && value2=0 判"这是扩展事件"，否则官方 shouldhavebeen0-3 会被误判为扩展谱。
                int markerEvents = 0;
                int nativeT2 = 0;
                foreach (Icp1Codec.Event ev in chart.Events)
                {
                    CustomCompileBudget.Check();
                    if (ev.Type == 5) { markerEvents++; continue; }   // timinggroup 组内变速（扩展事件）
                    if (ev.Type != 2) continue;
                    if (ev.TimeMs == 0 && ev.Value2 == 0) markerEvents++;
                    else nativeT2++;
                }


            if (markerNotes == 0 && markerEvents == 0)
            {
                if (anomalyDeclarationIndex >= 0)
                {
                    chart.Notes.RemoveAt(anomalyDeclarationIndex);
                    // Keep group data and the order of the native-only chart.
                    for (int i = anomalyDeclarationIndex; i < chart.Notes.Count; i++)
                    {
                        CustomCompileBudget.Check();
                        chart.Notes[i].Index = i;
                    }
                }
                CaptureGlobalSpeedEvents(chart.Events);
                var ingress = _ingress.NativeOnly(key, source, chart.Notes, chart.Events, nativeT2, true);
                int aliases = new OwnedSkyBlockBuilder(_state).ApplyRuntimeGroups(chart.Notes);
                int holdGroups = OwnedHoldRuntimeGroups.Apply(chart.Notes);
                return new CustomCompiledChart(_state, ingress,
                    aliases > 0 || holdGroups > 0 || anomalyOnlyScreen ? Icp1Codec.Encode(chart, key) : data,
                    new List<long>(), anomalyOnlyScreen);
            }
            _state.LastChartIsExtension = true;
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
                    CustomCompileBudget.Check();
                    int currentNoteOrder = noteSourceOrder++;
                    uint containerMagic = note.Type == 3 ? ((note.Flags >> 8) & 0xFFFFFF) : 0;
                    if (note.Type == 3 && containerMagic == ChartExtState.AudioOffsetMagic)
                    {
                        if (!_state.HasAudioOffset)
                        {
                            _state.HasAudioOffset = true;
                            _state.AudioOffsetMs = (int)note.Group;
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
                            _state.SceneControls.Add(HudDisplay.Read(note, currentNoteOrder));
                            continue;
                        }
                        if (mode == ChartExtState.SceneGroupAlpha)
                        {
                            if (!GroupAlphaTimeline.TryReadControl(note, currentNoteOrder, out var groupAlpha))
                                throw new InvalidDataException("invalid group alpha record at note " + currentNoteOrder);
                            _state.SceneControls.Add(groupAlpha);
                            continue;
                        }
                        bool conditionalScreen = mode == AnomalyScreenMode;
                        if (conditionalScreen)
                        {
                            if (note.Index == anomalyDeclarationIndex) continue;
                            mode = ChartExtState.SceneScreen;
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
                            if (conditionalScreen)
                                ValidateAnomalyScreenPayload(note, scene, (uint)(packed >> 32));
                        }
                        _state.SceneControls.Add(scene);
                        continue;
                    }

                    if (note.Type == 3 && containerMagic == ChartExtState.SetColorMagic)
                    {
                        _state.SkyColorEvents.Add(ChartExtState.SkyColorEntry.Decode(note, currentNoteOrder));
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
                        _state.LineEntries.Add(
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
                        _state.ArcEntries.Add(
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
                        _state.Flick3DEntries.Add(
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
                        _state.TimingGroupAngles[angleGroup] =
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
                        _state.TrackMoves.Add(new ChartExtState.TrackMoveEntry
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
                        _state.ShowTextEntries.Add(new ChartExtState.ShowTextEntry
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
                    CustomCompileBudget.Check();
                    int currentEventOrder = eventSourceOrder++;
                    // timinggroup 组内变速（type5，value1=double 倍率，
                    // value2 低 32 位=float 组号，高 32 位=float 组 BPM）：
                    // 剥离进状态，运行期用它合成该组独立的 W(t)=∫speed dt
                    // 时间线；组 BPM 只用于长音符 record 密度。
                    if (ev.Type == 5)
                    {
                        _state.GroupSpeeds.Add(new ChartExtState.GroupSpeed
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
                _state.GroupSpeeds.Sort(CompareTimeAndOrder);
                _state.SceneControls.Sort(CompareTimeAndOrder);
                _state.TrackMoves.Sort(CompareTimeAndOrder);
                _state.HideGroupControlledTimingGroups.Clear();
                foreach (ChartExtState.SceneControlEntry entry
                         in _state.SceneControls)
                {
                    CustomCompileBudget.Check();
                    if (entry.Mode == ChartExtState.SceneHideGroup &&
                        ChartExtState.IsSceneControlGroupTarget(entry.GroupId))
                        _state.HideGroupControlledTimingGroups.Add(
                            entry.GroupId);
                }
                _state.SkyColorEvents.Sort(CompareTimeAndOrder);
                _state.LineEntries.Sort(CompareTimeAndOrder);
                _state.ArcEntries.Sort(CompareTimeAndOrder);
                _state.Flick3DEntries.Sort(CompareTimeAndOrder);
                _state.BombAreaEntries.Clear();
                _state.BombAreaIds.Clear();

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
                    CustomCompileBudget.Check();
                    Icp1Codec.Event ev = keptEvents[speedOrder];
                    if (ev.Type != 0) continue;
                    _state.SpeedEvents.Add(new ChartExtState.SpeedEvent
                    {
                        TimeMs = ev.TimeMs,
                        Mult = BitConverter.Int64BitsToDouble((long)ev.Value1),
                        SourceOrder = speedOrder,
                    });
                }
                _state.SpeedEvents.Sort(CompareTimeAndOrder);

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
                    CustomCompileBudget.Check();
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
                    CustomCompileBudget.Check();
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
                    CustomCompileBudget.Check();
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 1 && !SkynotePlan.IsCarrier(note) &&
                        (note.Flags & ChartExtState.BombFlag) != 0)
                    {
                        _state.BombIds.Add(i);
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
                    CustomCompileBudget.Check();
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 3) continue;
                    uint packedGroup = (uint)((ulong)note.Group >> 32);
                    int g = (int)(packedGroup & ChartExtState.TimingGroupIdMask);
                    if (g != 0)
                    {
                        _state.NoteTimingGroup[i] = g;
                        if ((packedGroup & (ChartExtState.TimingGroupNoInputBit |
                                            ChartExtState.TimingGroupNoClipBit)) != 0)
                            _state.NoInputTimingGroups.Add(g);
                        if ((packedGroup & ChartExtState.TimingGroupNoClipBit) != 0)
                            _state.NoClipTimingGroups.Add(g);
                        note.Group = (long)((ulong)note.Group & 0xFFFFFFFF);
                    }
                }

                // 重新编号：剔除 trackmove/showtext 容器后原 id 会留下空档，而游戏约定
                // note id = 数组位置（我们的运行期锁存也按位置匹配）。
                // 地键组号仍按位置写回；skyarea 的连续链号由转谱阶段单独维护。
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    CustomCompileBudget.Check();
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
                        _state.NoteTimingGroup);
                var bombIdsBeforeMigration =
                    new System.Collections.Generic.HashSet<long>(
                        _state.BombIds);
                var freeGround = FreeGround.Prepare(keptNotes, noteTimingGroupBeforeMigration,
                    bombIdsBeforeMigration);
                SkynotePlan skynotes = SkynotePlan.Extract(keptNotes,
                    noteTimingGroupBeforeMigration, _state.NoInputTimingGroups,
                    _state.NoClipTimingGroups);
                BombPlan bombPlan = BombPlan.TryBuild(
                    keptNotes,
                    noteTimingGroupBeforeMigration,
                    _state.NoInputTimingGroups,
                    _state.NoClipTimingGroups,
                    bombIdsBeforeMigration,
                    legacyNoInputIds);
                if (bombIdsBeforeMigration.Count > 0 &&
                    bombPlan == null)
                    throw new InvalidOperationException(
                        "bomb plan could not describe the authored bombs");
                ChartIngressPartition partition =
                    _ingress.PartitionVisualNotes(
                        keptNotes,
                        legacyNoInputIds,
                        noteTimingGroupBeforeMigration,
                        _state.NoInputTimingGroups,
                        _state.NoClipTimingGroups,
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
                    CustomCompileBudget.Check();
                    Icp1Codec.Note note = keptNotes[i];
                    note.Index = i;
                    if (note.Type == 1 || note.Type == 2 || note.Type == 4)
                        note.Group = i;
                    if (note.Type == 5)
                        nativeSkyAreaCount++;
                }
                _state.ExpectedSkyAreaCount =
                    nativeSkyAreaCount;

                _state.NoteTimingGroup.Clear();
                _state.BombIds.Clear();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    CustomCompileBudget.Check();
                    Icp1Codec.Note note = keptNotes[i];
                    long oldId = oldIdByNew[i];

                    if (noteTimingGroupBeforeMigration.TryGetValue(
                            oldId, out int timingGroup))
                        _state.NoteTimingGroup[i] = timingGroup;
                    if (bombIdsBeforeMigration.Contains(oldId))
                        _state.BombIds.Add(i);
                    if (independentNativeVisualOldIds.Contains(oldId))
                        _state.IndependentNativeVisualIds.Add(i);
                    if (bombAreaOldKeptIds.Contains(oldId))
                        _state.BombAreaIds.Add(i);
                }

                FreeGround.Bind(freeGround, oldIdByNew, visualNotes, _state.IndependentNativeVisualIds);

                // L2：组时间线起点 = 组内第一个 note 的 start。
                _state.GroupOrigins.Clear();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    CustomCompileBudget.Check();
                    int timingGroup = _state.TimingGroupOf(i);
                    if (timingGroup <= 0)
                        continue;
                    double start = keptNotes[i].StartMs;
                    if (!_state.GroupOrigins.TryGetValue(
                            timingGroup, out double current) ||
                        start < current)
                        _state.GroupOrigins[timingGroup] = start;
                }

                if (skynotes != null)
                    foreach (var sky in skynotes.Notes)
                        if (sky.TimingGroup > 0 &&
                            (!_state.GroupOrigins.TryGetValue(sky.TimingGroup, out double origin) || sky.TimeMs < origin))
                            _state.GroupOrigins[sky.TimingGroup] = sky.TimeMs;

                if (visualNotes.Count > 0)
                {
                    _state.Diagnostics.Add(
                        $"[ChartExt] precompile visual notes: " +
                        $"{removedVisualNotes} removed from native payload " +
                        $"(remaining native notes={keptNotes.Count})");
                }
                // Capture authored group identity before the runtime block
                // planner replaces low 32 bits with a monotonic runtime alias.
                // setcolor and the independent visual layer keep using this map.
                _state.SkyAreaGroupById.Clear();
                for (int i = 0; i < keptNotes.Count; i++)
                {
                    CustomCompileBudget.Check();
                    Icp1Codec.Note note = keptNotes[i];
                    if (note.Type == 5)
                        _state.SkyAreaGroupById[i] =
                            (long)((ulong)note.Group & 0xFFFFFFFF);
                }

                ChartIngressResult transformedIngress =
                    _ingress.FromCurrentState(
                        key, source, keptNotes, keptEvents, nativeT2,
                        bombPlan);
                transformedIngress.Skynotes = skynotes;
                // Snapshot all visual descriptors while note.Group still carries the
                // authored color group. Only the native payload needs aliases.
                for (int i = 0; i < visualNotes.Count; i++)
                    transformedIngress.VisualChart.Add(
                        visualNotes[i]);
                transformedIngress.SkyBlocks?.ExcludeVisualMembers(
                    _state.IndependentNativeVisualIds);
                List<long> negativeSkyIds =
                    AddNegativeSkyVisuals(
                        keptNotes, transformedIngress.VisualChart);
                int extensionRuntimeGroupAliases =
                    new OwnedSkyBlockBuilder(_state).ApplyRuntimeGroups(keptNotes);
                if (extensionRuntimeGroupAliases > 0)
                {
                    _state.Diagnostics.Add(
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
                if (!anomalyOnlyScreen && skynotes == null && _state.TrackMoves.Count == 0 && noInputGroups.Count == 0 &&
                    _state.BombIds.Count == 0 &&
                    _state.BombAreaIds.Count == 0 &&
                    freeGround == null && removedVisualNotes == 0 &&
                    _state.ShowTextEntries.Count == 0 && _state.NoteTimingGroup.Count == 0 &&
                    _state.GroupSpeeds.Count == 0 &&
                    !_state.HasAudioOffset && _state.SceneControls.Count == 0 &&
                    _state.SkyColorEvents.Count == 0 &&
                    _state.LineEntries.Count == 0 &&
                    _state.ArcEntries.Count == 0 &&
                    _state.Flick3DEntries.Count == 0 &&
                    _state.NoInputTimingGroups.Count == 0)
                {
                    _state = new CustomCompileState(_policy) { LastChartName = key };
                    var fallbackIngress = new OwnedChartIngress(_state).NativeOnly(
                        key, source, chart.Notes, chart.Events, nativeT2);
                    return new CustomCompiledChart(_state, fallbackIngress, data, new List<long>(), false);
                }
                NormalizeGlobalNegativeBpm(chart);
                OwnedHoldRuntimeGroups.Apply(chart.Notes);

            return new CustomCompiledChart(_state, transformedIngress,
                Icp1Codec.Encode(chart, key), negativeSkyIds, anomalyOnlyScreen);
        }

        private static bool IsAnomalyScreenDeclaration(Icp1Codec.Note note)
        {
            if (note.StartMs != 0 || note.Group != 0 || note.EndMs != 0) return false;
            for (int i = 0; i < 4; i++)
                if (note.Pairs[i * 2] != 0 || note.Pairs[i * 2 + 1] != 1 || note.Cipher[i] != 1)
                    return false;
            return true;
        }

        private static void ValidateAnomalyScreenPayload(Icp1Codec.Note note,
            ChartExtState.SceneControlEntry scene, uint operation)
        {
            if ((ulong)note.StartMs + note.EndMs > int.MaxValue)
                throw new InvalidDataException("ONLY_ANOMALY SCREEN time exceeds the signed chart timeline");
            for (int i = 0; i < 4; i++)
                if (!note.TryGetScaledPair(i, out _, out _))
                    throw new InvalidDataException("ONLY_ANOMALY SCREEN has an invalid fraction");

            Span<float> values = stackalloc float[] { scene.ScreenStrength, scene.ScreenAux0, scene.ScreenAux1, scene.ScreenAux2 };
            int parameterCount = 0;
            if (scene.ScreenEffect == 10)
            {
                if (operation != 0 || scene.DurationMs != 0)
                    throw new InvalidDataException("ONLY_ANOMALY SCREEN clear must be immediate");
            }
            else
            {
                if (!SpecialScreenCatalog.Effects.TryGetValue(scene.ScreenEffect, out var effect))
                    throw new InvalidDataException("Unknown ONLY_ANOMALY SCREEN effect: " + scene.ScreenEffect);
                if (operation > 1 || (operation == 1 && scene.DurationMs != 0))
                    throw new InvalidDataException("Invalid ONLY_ANOMALY SCREEN operation or stop duration");
                if (operation == 0)
                {
                    parameterCount = effect.Parameters.Length;
                    for (int i = 0; i < parameterCount; i++)
                        SpecialScreenCatalog.Validate(effect, i, values[i], scene.DurationMs);
                }
            }
            for (int i = parameterCount; i < values.Length; i++)
                if (values[i] != 0f)
                    throw new InvalidDataException("ONLY_ANOMALY SCREEN has excess parameters");
        }
        private void NormalizeGlobalNegativeBpm(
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
                CustomCompileBudget.Check();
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
                _state.SpeedEvents.Add(new ChartExtState.SpeedEvent
                {
                    TimeMs = ev.TimeMs,
                    Mult = trackMult,
                    SourceOrder = _state.SpeedEvents.Count,
                });
            }
            if (added.Count == 0)
                return;
            _state.SpeedEvents.Sort(CompareTimeAndOrder);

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
                CustomCompileBudget.Check();
                merged[i].Event.Id = (ulong)i;
                chart.Events.Add(merged[i].Event);
            }
            _state.Diagnostics.Add(
                $"[ChartExt] global negative bpm: {added.Count} " +
                "segment(s) use |bpm| for bars and negative track");
        }

        /// <summary>
        /// Clean custom charts keep their payload byte-for-byte unchanged but
        /// still use Mod-owned SkyBlock visuals. Copy the global track()
        /// timeline into Mod state so W_global(t) is not a constant-speed line.
        /// </summary>
        private void CaptureGlobalSpeedEvents(
            System.Collections.Generic.IReadOnlyList<Icp1Codec.Event> events)
        {
            _state.SpeedEvents.Clear();
            if (events == null)
                return;
            for (int i = 0; i < events.Count; i++)
            {
                CustomCompileBudget.Check();
                Icp1Codec.Event ev = events[i];
                if (ev.Type != 0) continue;
                _state.SpeedEvents.Add(
                    new ChartExtState.SpeedEvent
                    {
                        TimeMs = ev.TimeMs,
                        Mult = BitConverter.Int64BitsToDouble(
                            (long)ev.Value1),
                        SourceOrder = i,
                    });
            }
            _state.SpeedEvents.Sort(CompareTimeAndOrder);
        }

        private int CompareTimeAndOrder(
            ChartExtState.TrackMoveEntry a,
            ChartExtState.TrackMoveEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
            ChartExtState.GroupSpeed a,
            ChartExtState.GroupSpeed b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
            ChartExtState.SceneControlEntry a,
            ChartExtState.SceneControlEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
            ChartExtState.SkyColorEntry a,
            ChartExtState.SkyColorEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
            ChartExtState.LineEntry a,
            ChartExtState.LineEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
            ChartExtState.ArcEntry a,
            ChartExtState.ArcEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
            ChartExtState.Flick3DEntry a,
            ChartExtState.Flick3DEntry b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private float ReadLineFraction(
            Icp1Codec.Note note, int pairIndex)
        {
            if (!note.TryGetScaledPair(
                    pairIndex, out int numerator, out int denominator) ||
                denominator == 0)
                return 0f;
            return numerator / (float)denominator;
        }

        private List<long> AddNegativeSkyVisuals(
            List<Icp1Codec.Note> notes,
            VisualChart visualChart)
        {
            var result = new List<long>();
            if (visualChart == null) return result;
            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                Icp1Codec.Note note = notes[i];
                if (note.Type != 5) continue;
                int group = _state.NoteTimingGroup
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

        private bool HasNegativeSpeed(
            int group, double startMs, double endMs)
        {
            if (group == 0)
            {
                double mult = 1.0;
                bool negative = false;
                for (int i = 0; i < _state.SpeedEvents.Count; i++)
                {
                    CustomCompileBudget.Check();
                    ChartExtState.SpeedEvent ev =
                        _state.SpeedEvents[i];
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
            for (int i = 0; i < _state.GroupSpeeds.Count; i++)
            {
                CustomCompileBudget.Check();
                ChartExtState.GroupSpeed speed =
                    _state.GroupSpeeds[i];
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

        private int CompareTimeAndOrder(
            ChartExtState.SpeedEvent a,
            ChartExtState.SpeedEvent b)
            => CompareTimeAndOrder(
                a.TimeMs, a.SourceOrder,
                b.TimeMs, b.SourceOrder);

        private int CompareTimeAndOrder(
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

    }

}
