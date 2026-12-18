using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Draws a frozen replay's authored geometry using objects owned by the replay.</summary>
    internal sealed class ReplaySeekPreview : IDisposable
    {
        internal sealed class Note
        {
            internal VisualNoteDescriptor Descriptor;
            internal SkynoteDescriptor Skynote;
            internal ContinuousVisualPath Path;
            internal Vector2 Previous = new Vector2(0, 1), Next = new Vector2(0, 1);
            internal double Min, Max, PrefixMax;
            internal bool First, Last, BracketHead, BombArea, Signed, Independent;
            internal TimingNoInputSkyVisualRuntime.RangeInfo SkyRange;
        }

        internal sealed class Geometry
        {
            internal readonly Dictionary<int, List<Note>> Groups = new();
            internal readonly Dictionary<int, List<ChartExtState.SceneControlEntry>> Visibility = new();
            internal readonly ChartExtState.ArcEntry[] Arcs = ChartExtState.ArcEntries.ToArray();
        }

        private readonly Il2Cppifapp.Game.Scenes.Game.Track _track;
        private readonly int _generation = ChartExtState.CompileGeneration;
        private readonly IntPtr _compiled;
        private readonly ChartRuntimeFrame _chart = ChartRuntimeContext.Current;
        private Geometry _geometry;
        internal IReadOnlyList<ChartExtState.ArcEntry> Arcs => _geometry?.Arcs;
        private Dictionary<Note, Rendered> _active = new();
        private Dictionary<Note, Rendered> _staging = new();
        private readonly List<Note> _removed = new();
        private readonly HashSet<Note> _visible = new();
        private double _selectedMs, _preparedMs = double.NaN, _displayedMs = double.NaN;
        private bool _pendingFrame, _preparing;
        private int _request, _preparedRequest;
        private ReplayMeasureLines _measureLines;
        private readonly bool _incremental;
        private VisualTrackFrame _next, _last;
        private bool _dragging;
        private long _prepareTicks, _createTicks, _updateTicks, _measureTicks, _publishTicks, _releaseTicks;
        private int _frames, _created, _reused, _released;
        private static long Stamp() => System.Diagnostics.Stopwatch.GetTimestamp();

        internal void SetDragging(bool dragging)
        {
            if (!_incremental || dragging == _dragging) return;
            _dragging = dragging;
            if (dragging)
            {
                _prepareTicks = _createTicks = _updateTicks = _measureTicks = _publishTicks = _releaseTicks = 0;
                _frames = _created = _reused = _released = 0;
                return;
            }
            if (_frames == 0) return;
            double Ms(long ticks) => ticks * 1000d / System.Diagnostics.Stopwatch.Frequency;
            ChartExtMod.Log.Msg($"[PracticePreview] frames={_frames} created={_created} reused={_reused} released={_released} " +
                $"totalMs prepare={Ms(_prepareTicks):F2} create={Ms(_createTicks):F2} mesh={Ms(_updateTicks):F2} " +
                $"measure={Ms(_measureTicks):F2} publish={Ms(_publishTicks):F2} release={Ms(_releaseTicks):F2}");
        }

        internal void PresentMeasureLines()
        {
            long start = _dragging ? Stamp() : 0;
            if (!Owns(_track))
            {
                _measureLines = null;
                return;
            }
            (_measureLines ??= new ReplayMeasureLines()).Present(_track, PresentationMs);
            if (_dragging) _measureTicks += Stamp() - start;
        }

        internal ReplaySeekPreview(Il2Cppifapp.Game.Scenes.Game.Track track, Geometry geometry = null, bool incremental = false)
        {
            _track = track ?? throw new ArgumentNullException(nameof(track));
            _geometry = geometry;
            _incremental = incremental;
            _compiled = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028?.IfceRef0222?.Pointer ?? IntPtr.Zero;
            if (!BuildProfile.SupportsNativeRead || _compiled == IntPtr.Zero)
                throw new InvalidOperationException("Replay preview cannot resolve the chart's compiled geometry.");
        }

        internal bool Owns(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            track != null && _track.Pointer == track.Pointer &&
            _generation == ChartExtState.CompileGeneration &&
            ReferenceEquals(_chart, ChartRuntimeContext.Current) &&
            Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028?.IfceRef0222?.Pointer == _compiled;

        internal void Select(double time)
        {
            if (_selectedMs != time)
            {
                _pendingFrame = false;
                _request++;
            }
            _selectedMs = time;
        }
        internal bool HasDisplayedFrame => !double.IsNaN(_displayedMs);
        internal double DisplayedMs => _displayedMs;
        internal double PresentationMs => _preparing ? _selectedMs : _pendingFrame ? _preparedMs : _displayedMs;

        internal bool Prepare()
        {
            if (!Owns(_track)) return false;
            _preparing = true;
            TimingGroupRuntime.SetPresentationPreview(this);
            long start = _dragging ? Stamp() : 0;
            long nested = _createTicks + _updateTicks + _releaseTicks;
            try { return PrepareFrame(); }
            catch
            {
                if (_incremental) DiscardNew();
                throw;
            }
            finally
            {
                if (_dragging) _prepareTicks += Stamp() - start - (_createTicks + _updateTicks + _releaseTicks - nested);
                TimingGroupRuntime.SetPresentationPreview(null);
                _preparing = false;
            }
        }

        private bool PrepareFrame()
        {
            if (!VisualTrackFrame.TryCapture(_track, out var frame)) return false;
            if (_incremental && !_pendingFrame && _staging.Count != 0) DiscardNew();
            if (_pendingFrame && _preparedMs == _selectedMs) return true;
            if (_displayedMs == _selectedMs &&
                (!_incremental || (_last.Scale == frame.Scale && _last.BaseScale == frame.BaseScale &&
                 _last.MaxLeadMs == frame.MaxLeadMs && _last.NoClipTailMs == frame.NoClipTailMs)))
            {
                _pendingFrame = false;
                return true;
            }
            _pendingFrame = false;
            CaptureGeometry();
            frame.NowMs = _selectedMs;
            if (_incremental)
            {
                _next = frame;
                if (_dragging) _frames++;
            }
            _visible.Clear();
            foreach (var (group, list) in _geometry.Groups)
            {
                var clock = IndependentVisualClock.VisualTimeMs(group, _selectedMs);
                double left = clock - Math.Max(frame.MaxLeadMs, frame.NoClipTailMs);
                double right = clock + frame.MaxLeadMs;
                int low = 0, high = list.Count;
                while (low < high)
                {
                    int middle = low + (high - low) / 2;
                    if (list[middle].PrefixMax < left) low = middle + 1;
                    else high = middle;
                }
                bool hidden = IsGroupHidden(group, _selectedMs);
                for (int i = low; i < list.Count && list[i].Min <= right; i++)
                {
                    var note = list[i];
                    if (note.Max < left || hidden && note.Descriptor.Lifetime != VisualNoteLifetime.NoClip)
                        continue;
                    if (note.Skynote != null && note.Skynote.NoInput && !note.Skynote.NoClip &&
                        _selectedMs > note.Skynote.TimeMs) continue;
                    if (note.Independent)
                    {
                        var n = note.Descriptor;
                        bool clip = n.Lifetime == VisualNoteLifetime.NoClip;
                        double tail = clip ? frame.NoClipTailMs : frame.MaxLeadMs;
                        if (note.SkyRange != null)
                        {
                            if ((!clip && _selectedMs >= n.EndMs) ||
                                !note.Path.Intersects(clock, tail, frame.MaxLeadMs)) continue;
                        }
                        else if (!VisualNoteRuntime.IsVisualWindowActive(n.Lifetime, n.EndMs, _selectedMs,
                            note.Min - clock, note.Max - clock, frame.MaxLeadMs, frame.NoClipTailMs))
                            continue;
                    }
                    if (_incremental && _active.ContainsKey(note))
                    {
                        _visible.Add(note);
                        continue;
                    }
                    long tick = _dragging ? Stamp() : 0;
                    if (!_staging.TryGetValue(note, out var visual))
                    {
                        visual = new Rendered(note, frame);
                        _staging.Add(note, visual);
                        if (_dragging) { _created++; _createTicks += Stamp() - tick; tick = Stamp(); }
                    }
                    try { visual.Update(frame); }
                    finally { visual.SetActive(false); }
                    if (_dragging) _updateTicks += Stamp() - tick;
                    _visible.Add(note);
                }
            }
            _removed.Clear();
            foreach (var pair in _incremental ? _active : _staging)
                if (!_visible.Contains(pair.Key)) _removed.Add(pair.Key);
            if (!_incremental) foreach (var note in _removed)
            {
                _staging[note].Dispose();
                _staging.Remove(note);
            }
            _preparedRequest = _request;
            _preparedMs = _selectedMs;
            _pendingFrame = true;
            return true;
        }

        private void Release(Rendered visual)
        {
            long start = _dragging ? Stamp() : 0;
            try { visual.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[PracticePreview] release: " + error.Message); }
            if (_dragging) { _released++; _releaseTicks += Stamp() - start; }
        }

        private void DiscardNew()
        {
            foreach (var visual in _staging.Values) Release(visual);
            _staging.Clear();
            _pendingFrame = false;
        }

        private void PublishChanges()
        {
            // Only new objects are staged. The live objects stay untouched until Track has
            // confirmed this frame's preview buckets, including when a drag is cancelled.
            long start = _dragging ? Stamp() : 0;
            try
            {
                foreach (var pair in _active)
                {
                    if (!_visible.Contains(pair.Key)) continue;
                    pair.Value.Update(_next);
                    pair.Value.SetActive(true);
                    if (_dragging) _reused++;
                }
                if (_dragging) { _updateTicks += Stamp() - start; start = Stamp(); }
                foreach (var visual in _staging.Values) visual.SetActive(true);
                foreach (var note in _removed) _active[note].SetActive(false);
            }
            catch
            {
                // PresentationMs must reflect the last published time during rollback.
                DiscardNew();
                if (HasDisplayedFrame && Owns(_track))
                {
                    foreach (var visual in _active.Values)
                    {
                        visual.Update(_last);
                        visual.SetActive(true);
                    }
                    PresentMeasureLines();
                }
                throw;
            }
            _pendingFrame = false;
            _displayedMs = _preparedMs;
            _last = _next;
            foreach (var pair in _staging) _active.Add(pair.Key, pair.Value);
            _staging.Clear();
            if (_dragging) _publishTicks += Stamp() - start;
            foreach (var note in _removed)
            {
                var visual = _active[note];
                _active.Remove(note);
                Release(visual);
            }
            _removed.Clear();
        }

        internal void Publish()
        {
            if (!_pendingFrame || _preparedRequest != _request || !Owns(_track))
                return;
            if (_incremental)
            {
                PublishChanges();
                return;
            }
            try
            {
                foreach (var visual in _staging.Values) visual.SetActive(true);
                foreach (var visual in _active.Values) visual.SetActive(false);
            }
            catch (Exception error)
            {
                _pendingFrame = false;
                foreach (var visual in _staging.Values) visual.SetActive(false);
                foreach (var visual in _active.Values) visual.SetActive(true);
                ChartExtMod.Log.Warning("[Playback preview] publish: " + error.Message);
                return;
            }
            (_active, _staging) = (_staging, _active);
            _displayedMs = _preparedMs;
            _pendingFrame = false;
        }

        internal void Hide()
        {
            if (_incremental)
            {
                SetDragging(false);
                DiscardNew();
                foreach (var visual in _active.Values) Release(visual);
                _active.Clear();
                _removed.Clear();
                _visible.Clear();
                _next = _last = default;
            }
            else foreach (var visual in _active.Values)
                visual.SetActive(false);
            _pendingFrame = false;
            _displayedMs = double.NaN;
        }

        internal bool IsGroupHidden(int group, double time)
        {
            if (_geometry?.Visibility.TryGetValue(group, out var commands) != true)
                return false;
            int lo = 0, hi = commands.Count;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (commands[mid].TimeMs <= time) lo = mid + 1;
                else hi = mid;
            }
            return lo > 0 && commands[lo - 1].Value != 0;
        }

        internal Geometry CaptureGeometry()
        {
            if (!Owns(_track))
                throw new InvalidOperationException("Preview no longer owns this chart.");
            if (_geometry != null)
                return _geometry;
            _geometry = new Geometry();
            try
            {
                BuildGeometry();
                return _geometry;
            }
            catch
            {
                _geometry = null;
                throw;
            }
        }

        private void BuildGeometry()
        {
            var player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
            var records = player.IfceRef0029();
            if (records == null)
                throw new InvalidOperationException("Replay preview cannot read the finalized note lists.");
            var context = ChartRuntimeContext.Current;
            // Only the compact native list and its SkyBlock members share this id space.
            var seen = new HashSet<long>();
            bool IsCarrier(long id) => ChartExtState.IndependentNativeVisualIds.Contains(id) ||
                NegativeSpeedVisualRuntime.IsIndependentSky(id) || context?.Skynotes?.NativeIds.Contains(id) == true;
            var authoredTypes = new Dictionary<long, int>();
            foreach (var note in ChartExtState.GroupedSlots)
                authoredTypes[note.Id] = note.Type;
            foreach (var note in ChartExtState.IndependentVisualSlots)
                authoredTypes[note.Id] = note.Type;
            foreach (var entry in ChartExtState.SceneControls)
            {
                if (entry.Mode != ChartExtState.SceneHideGroup)
                    continue;
                if (!_geometry.Visibility.TryGetValue(entry.GroupId, out var rules))
                    _geometry.Visibility.Add(entry.GroupId, rules = new List<ChartExtState.SceneControlEntry>());
                rules.Add(entry);
            }
            foreach (var rules in _geometry.Visibility.Values)
                rules.Sort((a, b) => a.TimeMs == b.TimeMs
                    ? a.SourceOrder.CompareTo(b.SourceOrder) : a.TimeMs.CompareTo(b.TimeMs));
            for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
            {
                var key = (IfceRef0008.IfceRef0030)side;
                if (!records.ContainsKey(key))
                    continue;
                var list = records[key];
                IntPtr memory = Marshal.ReadIntPtr(list.Pointer, NativeLayoutCatalog.CompiledSide.MemoryObject);
                int first = memory == IntPtr.Zero ? 0 : ReadInt(list.Pointer, NativeLayoutCatalog.CompiledSide.MemoryIndex);
                int count = ReadInt(list.Pointer, NativeLayoutCatalog.CompiledSide.MemoryCount);
                if (memory == IntPtr.Zero)
                    memory = Marshal.ReadIntPtr(list.Pointer, NativeLayoutCatalog.CompiledSide.PositionArray);
                if (count == 0) continue;
                if (memory == IntPtr.Zero || first < 0 || count < 0 ||
                    (long)first + count > ReadInt(memory, NativeLayoutCatalog.ArrayLengthOffset))
                    throw new InvalidOperationException("Invalid replay note view.");
                for (int i = 0; i < count; i++)
                {
                    IntPtr record = memory + NativeLayoutCatalog.ArrayDataOffset + (first + i) * NativeLayoutCatalog.NoteStride;
                    int type = ReadInt(record, NativeLayoutCatalog.Note.Type);
                    long id = Marshal.ReadInt64(record, NativeLayoutCatalog.Note.Id);
                    if (type == 6 && !ChartExtState.BombIds.Contains(id) &&
                        authoredTypes.TryGetValue(id, out int authoredType))
                        type = authoredType;
                    if (type is not (1 or 2 or 4 or 5 or 6) || IsCarrier(id) ||
                        type == 6 && !ChartExtState.BombIds.Contains(id) || !seen.Add(id))
                        continue;
                    if (context?.SkyBlocks?.MemberById.TryGetValue(id, out var member) == true)
                        AddSky(member, context.HasBracket(member));
                    else AddNative(record, id, (VisualNoteKind)type);
                }
            }
            if (context?.SkyBlocks != null)
                foreach (var member in context.SkyBlocks.VisualMembers)
                    if (!IsCarrier(member.Id) && seen.Add(member.Id)) AddSky(member, context.HasBracket(member));
            if (context?.VisualChart != null)
            {
                var skies = TimingNoInputSkyVisualRuntime.CapturePreviewRanges(context);
                // VisualChart.Add already deduplicates VisualId. SourceId predates native compaction.
                foreach (var descriptor in context.VisualChart.Notes)
                {
                    skies.TryGetValue(descriptor.VisualId, out var range);
                    if (range?.SkipDrawing == true) continue;
                    Add(new Note { Descriptor = descriptor, Signed = true, Independent = true,
                        SkyRange = range, Path = range?.Path });
                }
            }
            foreach (var flick in ChartExtState.Flick3DEntries)
                Add(new Note { Independent = true, Descriptor = new VisualNoteDescriptor
                {
                    SourceId = flick.SourceOrder, Kind = VisualNoteKind.Flick, TimingGroup = flick.TimingGroup,
                    StartMs = (uint)flick.TimeMs, EndMs = (uint)flick.TimeMs, StartCenter = flick.Center,
                    StartWidth = flick.Width, VisualY = flick.Y, Flags = (uint)flick.Direction << 8,
                    Lifetime = flick.NoClip ? VisualNoteLifetime.NoClip : VisualNoteLifetime.NoInput
                } });
            if (context?.Skynotes != null)
                foreach (var note in context.Skynotes.Notes)
                    Add(new Note { Skynote = note, Descriptor = new VisualNoteDescriptor
                    {
                        SourceId = note.SourceId, TimingGroup = note.TimingGroup,
                        StartMs = (uint)note.TimeMs, EndMs = (uint)note.TimeMs,
                        Lifetime = note.NoClip ? VisualNoteLifetime.NoClip : VisualNoteLifetime.NoInput
                    } });
            foreach (var list in _geometry.Groups.Values)
            {
                list.Sort((a, b) => a.Min.CompareTo(b.Min));
                double maximum = double.NegativeInfinity;
                foreach (var note in list) note.PrefixMax = maximum = Math.Max(maximum, note.Max);
            }
            GC.KeepAlive(records);
        }

        private void AddNative(IntPtr note, long id, VisualNoteKind kind)
        {
            bool ground = kind is VisualNoteKind.Tap or VisualNoteKind.Hold or VisualNoteKind.Bomb;
            if (ground && ChartExtState.BombIds.Contains(id)) kind = VisualNoteKind.Bomb;
            int start = ReadInt(note, NativeLayoutCatalog.Note.StartMs);
            int end = kind is VisualNoteKind.Hold or VisualNoteKind.SkyArea
                ? ReadInt(note, NativeLayoutCatalog.Note.EndMs) : start;
            if (start < 0 || end < start)
                return;
            uint flags = unchecked((uint)ReadInt(note, NativeLayoutCatalog.Note.Flags));
            long group = ChartExtState.SkyAreaGroupById.TryGetValue(id, out long authored)
                ? authored : Marshal.ReadInt64(note, NativeLayoutCatalog.Note.Group);
            var descriptor = new VisualNoteDescriptor
            {
                SourceId = id, Kind = kind, TimingGroup = ChartExtState.TimingGroupOf(id), Group = group,
                Side = (uint)ReadInt(note, NativeLayoutCatalog.Note.Side),
                StartMs = (uint)start, EndMs = (uint)end, Flags = flags,
                StartCenter = ground ? ReadInt(note, NativeLayoutCatalog.Note.Lane) / 4d : ReadFloat(note, NativeLayoutCatalog.Note.StartCenter),
                StartWidth = ground ? ReadInt(note, NativeLayoutCatalog.Note.PackedStartWidth) / 4d : ReadFloat(note, NativeLayoutCatalog.Note.StartWidth),
                EndCenter = ground ? 0 : ReadFloat(note, NativeLayoutCatalog.Note.EndCenter),
                EndWidth = ground ? 0 : ReadFloat(note, NativeLayoutCatalog.Note.EndWidth),
            };
            Add(new Note { Descriptor = descriptor, First = (flags & 0x2000u) != 0, BracketHead = (flags & 0x2000u) != 0, Last = (flags & 0x4000u) != 0,
                Signed = kind == VisualNoteKind.SkyArea });
        }

        private void AddSky(SkyBlockMember member, bool bracketHead)
        {
            Add(new Note
            {
                Descriptor = new VisualNoteDescriptor
                {
                    SourceId = member.Id, Kind = VisualNoteKind.SkyArea, TimingGroup = member.TimingGroup,
                    Group = member.AuthoredGroup, StartMs = member.StartMs, EndMs = member.EndMs,
                    StartCenter = member.StartCenter, EndCenter = member.EndCenter,
                    StartWidth = member.StartWidth, EndWidth = member.EndWidth,
                    Flags = (member.LeftEase == 1 ? 8u : member.LeftEase == 2 ? 16u : 0u) |
                            (member.RightEase == 1 ? 64u : member.RightEase == 2 ? 128u : 0u),
                },
                BracketHead = bracketHead, First = member.IsFirst && !member.HasAdjacentSameAuthoredPrevious, Last = member.IsLast,
                Previous = new Vector2(member.PreviousRange.Lo, member.PreviousRange.Hi),
                Next = new Vector2(member.NextRange.Lo, member.NextRange.Hi),
                BombArea = member.Mode == SkyBlockMode.BombArea, Signed = true
            });
        }

        private void Add(Note note)
        {
            var n = note.Descriptor;
            int group = n.TimingGroup;
            double first = IndependentVisualClock.VisualTimeMs(group, n.StartMs);
            double last = IndependentVisualClock.VisualTimeMs(group, n.EndMs);
            note.Min = Math.Min(first, last);
            note.Max = Math.Max(first, last);
            if (note.Path != null)
            {
                note.Min = note.Path.Minimum;
                note.Max = note.Path.Maximum;
            }
            else if (note.Signed && n.EndMs > n.StartMs)
            {
                var knots = new List<double>();
                TimingGroupRuntime.AppendVisualBreakpoints(group, n.StartMs, n.EndMs, knots);
                foreach (double knot in knots)
                {
                    double value = IndependentVisualClock.VisualTimeMs(group, knot);
                    note.Min = Math.Min(note.Min, value);
                    note.Max = Math.Max(note.Max, value);
                }
            }
            if (!_geometry.Groups.TryGetValue(group, out var notes))
                _geometry.Groups.Add(group, notes = new List<Note>());
            notes.Add(note);
        }

        public void Dispose()
        {
            _measureLines = null;
            if (_incremental) Hide();
            foreach (var visual in _active.Values) visual.Dispose();
            foreach (var visual in _staging.Values) visual.Dispose();
            _active.Clear();
            _staging.Clear();
            _geometry = null;
        }

        private static int ReadInt(IntPtr address, int offset) => Marshal.ReadInt32(address, offset);
        private static float ReadFloat(IntPtr address, int offset) => BitConverter.Int32BitsToSingle(ReadInt(address, offset));

        private sealed class Rendered : IDisposable
        {
            private readonly Note _note;
            private VisualNoteInstance _model;
            private TimingNoInputSkyVisualRuntime.PreviewSky _independentSky;
            private SkyAreaOpacity.Layer _shadowOpacity, _leftOpacity, _rightOpacity;
            private bool _skyVisible;
            private SkynoteFlickSkin _skyPoint;
            private GameObject _band, _shadow, _left, _right;
            private OwnedSkyContinuousMesh _bandMesh, _shadowMesh;
            private readonly List<Material> _materials = new();
            private bool _brackets, _drawModel, _drawShadow;

            internal Rendered(Note note, VisualTrackFrame frame)
            {
                _note = note;
                var descriptor = note.Descriptor;
                var track = frame.TypedTrack;
                try
                {
                    if (note.SkyRange != null)
                        _independentSky = new TimingNoInputSkyVisualRuntime.PreviewSky(track, note.SkyRange);
                    else if (note.Skynote != null)
                        _skyPoint = new SkynoteFlickSkin(track.flickRightNotePrefab, frame.NotesParent);
                    else if (descriptor.Kind == VisualNoteKind.SkyArea)
                    {
                        _band = Clone(track.safeAreaPrefab, frame, true);
                        _shadow = Clone(track.safeAreaShadowPrefab, frame, true);
                        _bandMesh = new OwnedSkyContinuousMesh(_band, false);
                        _shadowMesh = new OwnedSkyContinuousMesh(_shadow, true);
                        if (note.BracketHead && track.safeAreaEntryBracketPrefab != null)
                        {
                            _left = Clone(track.safeAreaEntryBracketPrefab, frame, false);
                            _right = Clone(track.safeAreaEntryBracketPrefab, frame, false);
                        }
                        if (ChartExtState.HasGroupAlphaTarget(descriptor.TimingGroup))
                        {
                            _shadowOpacity = SkyAreaOpacity.TryBindLayer(_shadow.GetComponentsInChildren<MeshRenderer>(true), _materials, true);
                            if (_left != null)
                            {
                                _leftOpacity = SkyAreaOpacity.TryBindLayer(_left.GetComponentsInChildren<MeshRenderer>(true), _materials, false);
                                _rightOpacity = SkyAreaOpacity.TryBindLayer(_right.GetComponentsInChildren<MeshRenderer>(true), _materials, false);
                            }
                        }
                    }
                    else if (descriptor.Kind == VisualNoteKind.Hold)
                        _model = new VisualHoldNoteInstance(descriptor, frame,
                            new SignedHoldVisualPath(PathFor(note, endpointsOnly: !note.Signed)), previewWhole: !note.Independent || FreeGround.IsBound(descriptor));
                    else if (descriptor.Kind == VisualNoteKind.Flick)
                    {
                        _model = new VisualFlickNoteInstance(descriptor, frame);
                        _shadow = Clone(track.flickNoteShadowPrefab, frame, false);
                        var scale = _shadow.transform.localScale;
                        scale.x = (float)descriptor.StartWidth * 4f;
                        _shadow.transform.localScale = scale;
                    }
                    else if (descriptor.Kind == VisualNoteKind.Bomb)
                        _model = new VisualBombNoteInstance(descriptor, frame);
                    else
                        _model = new VisualTapNoteInstance(descriptor, frame);
                    SetActive(false);
                }
                catch { Dispose(); throw; }
            }

            private GameObject Clone(GameObject prefab, VisualTrackFrame frame, bool skyArea)
            {
                if (prefab == null)
                    throw new InvalidOperationException("Replay preview prefab is unavailable.");
                var clone = UnityEngine.Object.Instantiate(prefab, frame.NotesParent, false);
                clone.name = "IFCE Replay Preview";
                clone.SetActive(false);
                if (skyArea)
                {
                    var area = clone.GetComponent<Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                    if (area != null) area.enabled = false;
                }
                VisualNoteObjectUtil.CloneMaterials(clone, _materials);
                return clone;
            }

            private static ContinuousVisualPath PathFor(Note note, bool endpointsOnly = false)
            {
                var n = note.Descriptor;
                if (note.Path != null) return note.Path;
                if (!endpointsOnly) return note.Path = ContinuousVisualPath.ForGroup(n.TimingGroup, n.StartMs, n.EndMs);
                double start = IndependentVisualClock.VisualTimeMs(n.TimingGroup, n.StartMs);
                double end = IndependentVisualClock.VisualTimeMs(n.TimingGroup, n.EndMs);
                return note.Path = new ContinuousVisualPath(n.StartMs, n.EndMs, time =>
                    n.EndMs > n.StartMs ? start + (end - start) * (time - n.StartMs) / (n.EndMs - n.StartMs) : start,
                    Array.Empty<double>());
            }

            internal void Update(VisualTrackFrame frame)
            {
                var n = _note.Descriptor;
                if (_independentSky != null)
                {
                    _independentSky.Prepare(frame);
                    return;
                }
                double lead = frame.Lead(n.TimingGroup, n.StartMs);
                float opacity = ChartExtState.GroupAlphaAt(n.TimingGroup, frame.NowMs);
                if (_skyPoint != null)
                {
                    _skyPoint.Object.transform.localPosition = SkynoteVisualPose.LocalPosition(_note.Skynote, frame);
                    _skyPoint.Update((float)_note.Skynote.Width, frame.Alpha(lead, _note.Skynote.NoClip) * opacity);
                    return;
                }
                _model?.Update(frame);
                _drawModel = _model?.GameObject?.activeSelf == true;
                if (_bandMesh != null)
                    UpdateSky(frame, lead, opacity);
                else if (_shadow != null)
                {
                    _drawShadow = _drawModel && opacity > 0f;
                    Vector3 home = ReadVector(frame.Track, NativeLayoutCatalog.Track.HomePosition);
                    float depth = (float)frame.Distance(lead);
                    var p = home + new Vector3(((float)n.StartCenter - .5f) * frame.LaneScale, 0f, depth);
                    p = GroupPointFlight.Apply(n.TimingGroup, p, home.z, depth);
                    p.y = home.y;
                    _shadow.transform.localPosition = p;
                }
            }

            private void UpdateSky(VisualTrackFrame frame, double lead, float opacity)
            {
                var n = _note.Descriptor;
                var path = PathFor(_note);
                var colors = frame.TypedTrack.safeAreaColorDetails;
                if (colors != null)
                {
                    if (_note.BombArea)
                        colors = SkyColorRuntime.GetClone(colors.Pointer, 0x6A1010FFu, true) ?? colors;
                    else if (SkyColorRuntime.TryGetActiveColor(n.Group, frame.NowMs, out var style))
                        colors = SkyColorRuntime.GetClone(colors.Pointer, style) ?? colors;
                }
                bool angled = GroupPointFlight.TryGetAxis(n.TimingGroup, out var axis);
                var shadowAxis = new Vector3(axis.x, 0, axis.z);
                double now = IndependentVisualClock.VisualTimeMs(n.TimingGroup, frame.NowMs);
                int leftEase = (n.Flags & 8) != 0 ? 1 : (n.Flags & 16) != 0 ? 2 : 0;
                int rightEase = (n.Flags & 64) != 0 ? 1 : (n.Flags & 128) != 0 ? 2 : 0;
                _bandMesh.Update(path, n.StartMs, n.StartCenter, n.StartWidth, n.EndCenter, n.EndWidth,
                    leftEase, rightEase, frame.TrackWidth, frame.Scale, now, path.Wind[0], frame.Scale * 1000d,
                    0f, _note.First, _note.Last, _note.Previous, _note.Next, colors,
                    signedSkyEligible: !_note.BombArea, flightAxis: angled ? axis : null,
                    groupAlpha: opacity, useGroupOpacity: opacity != 1f);
                if (!ChartExtState.NoShadow(n.TimingGroup)) _shadowMesh.Update(path, n.StartMs, n.StartCenter, n.StartWidth, n.EndCenter, n.EndWidth,
                    leftEase, rightEase, frame.LaneScale, frame.Scale, now, path.Wind[0], frame.BaseScale * 1000d,
                    0f, _note.First, _note.Last, _note.Previous, _note.Next, colors, flightAxis: angled ? shadowAxis : null);
                float depth = (float)frame.Distance(lead);
                Vector3 body = frame.RestPosition + new Vector3(((float)n.StartCenter - .5f) * frame.TrackWidth, 0f, depth);
                if (angled) body = GroupPointFlight.Apply(body, frame.RestPosition.z, depth, axis);
                _band.transform.localPosition = body;
                Vector3 home = ReadVector(frame.Track, NativeLayoutCatalog.Track.HomePosition);
                var shadow = home + new Vector3(((float)n.StartCenter - .5f) * frame.LaneScale, 0f, depth);
                _shadow.transform.localPosition = angled ? GroupPointFlight.Apply(shadow, home.z, depth, shadowAxis) : shadow;
                _skyVisible = opacity > 0f;
                _brackets = _skyVisible && _left != null && lead > 5d && lead <= frame.MaxLeadMs;
                float layerAlpha = _bandMesh.HasOpacityOutput ? opacity : 1f;
                _shadowOpacity?.TryApply(layerAlpha);
                _leftOpacity?.TryApply(layerAlpha);
                _rightOpacity?.TryApply(layerAlpha);
                if (_brackets)
                {
                    Vector3 offset = new Vector3((float)n.StartWidth * frame.TrackWidth * .5f, 0, 0);
                    _left.transform.localPosition = body - offset;
                    _right.transform.localPosition = body + offset;
                    int rotation = NativeLayoutCatalog.Track.RestRotation;
                    var original = new Quaternion(ReadFloat(frame.Track, rotation), ReadFloat(frame.Track, rotation + 4),
                        ReadFloat(frame.Track, rotation + 8), ReadFloat(frame.Track, rotation + 12));
                    _left.transform.localRotation = original;
                    _right.transform.localRotation = original * Quaternion.Euler(0, 180, 0);
                }
            }

            private static Vector3 ReadVector(IntPtr address, int offset) =>
                new Vector3(ReadFloat(address, offset), ReadFloat(address, offset + 4), ReadFloat(address, offset + 8));

            private static void Show(GameObject target, bool visible)
            {
                if (target != null && target.activeSelf != visible) target.SetActive(visible);
            }

            internal void SetActive(bool active)
            {
                _independentSky?.SetActive(active);
                _model?.SetHidden(!active || !_drawModel);
                if (_skyPoint != null) Show(_skyPoint.Object, active);
                Show(_band, active && _skyVisible);
                Show(_shadow, active && !ChartExtState.NoShadow(_note.Descriptor.TimingGroup) && (_shadowMesh != null ? _skyVisible : _drawShadow));
                Show(_left, active && _brackets);
                Show(_right, active && _brackets);
            }

            public void Dispose()
            {
                SetActive(false);
                _independentSky?.Dispose();
                _model?.Dispose();
                _skyPoint?.Dispose();
                _bandMesh?.Dispose();
                _shadowMesh?.Dispose();
                if (_band != null) UnityEngine.Object.Destroy(_band);
                if (_shadow != null) UnityEngine.Object.Destroy(_shadow);
                if (_left != null) UnityEngine.Object.Destroy(_left);
                if (_right != null) UnityEngine.Object.Destroy(_right);
                foreach (var material in _materials)
                    if (material != null) UnityEngine.Object.Destroy(material);
            }
        }
    }
}
