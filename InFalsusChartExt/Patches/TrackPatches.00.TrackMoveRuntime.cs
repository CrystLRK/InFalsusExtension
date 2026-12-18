using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// trackmove: the playfield (the track) is displaced and rotated as chart time passes,
    /// with the requested easing; ease 0 resets it to its initial transform. Only the
    /// track's own transforms are written, so other UI is untouched.
    /// </summary>
    internal static class TrackMoveRuntime
    {
        private struct V3
        {
            public float x, y, z;
            public static V3 Add(V3 a, V3 b) => new V3 { x = a.x + b.x, y = a.y + b.y, z = a.z + b.z };
            public static V3 Sub(V3 a, V3 b) => new V3 { x = a.x - b.x, y = a.y - b.y, z = a.z - b.z };
            public static V3 Lerp(V3 a, V3 b, float t) => new V3 { x = a.x + (b.x - a.x) * t, y = a.y + (b.y - a.y) * t, z = a.z + (b.z - a.z) * t };
        }

        private struct Qt
        {
            public float x, y, z, w;
            public static readonly Qt Identity = new Qt { x = 0, y = 0, z = 0, w = 1 };

            public static Qt Mul(Qt a, Qt b) => new Qt
            {
                x = a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
                y = a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
                z = a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
                w = a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z,
            };

            public static Qt Axis(float ax, float ay, float az, float degrees)
            {
                float half = degrees * 0.5f * 0.017453292f;
                float s = (float)Math.Sin(half);
                return new Qt { x = ax * s, y = ay * s, z = az * s, w = (float)Math.Cos(half) };
            }

            /// <summary>Unity's Quaternion.Euler order: y * x * z.</summary>
            public static Qt Euler(float xDeg, float yDeg, float zDeg) =>
                Mul(Mul(Axis(0, 1, 0, yDeg), Axis(1, 0, 0, xDeg)), Axis(0, 0, 1, zDeg));

            public static Qt Nlerp(Qt a, Qt b, float t)
            {
                float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
                float sign = dot < 0 ? -1f : 1f;
                var r = new Qt
                {
                    x = a.x + (b.x * sign - a.x) * t,
                    y = a.y + (b.y * sign - a.y) * t,
                    z = a.z + (b.z * sign - a.z) * t,
                    w = a.w + (b.w * sign - a.w) * t,
                };
                float len = (float)Math.Sqrt(r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w);
                if (len > 1e-6f) { r.x /= len; r.y /= len; r.z /= len; r.w /= len; }
                return r;
            }
        }

        // sign conventions for the three plane angles (flip here if the in-game test disagrees)
        private const float YawSign = -1f;   // xoz plane, about +Y
        private const float PitchSign = 1f;  // yoz plane, about +X
        private const float RollSign = 1f;   // xoy plane, about +Z

        private static bool _captured;
        private static IntPtr _chartPointer;
        private static V3 _baseMasterPos, _baseNotesPos, _pivot;
        private static Qt _baseMasterRot = Qt.Identity, _baseNotesRot = Qt.Identity;
        private static V3 _offsetPos;
        private static Qt _offsetRot = Qt.Identity;
        private static bool _applied;
        private static int _cursor;
        private static double _lastMoveNow = double.NaN;
        private static bool _animActive;
        private static double _animStart, _animDuration;
        private static int _animEase;
        private static V3 _animFromPos, _animToPos;
        private static Qt _animFromRot = Qt.Identity, _animToRot = Qt.Identity;
        private static int _errorLogs;

        internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!BuildProfile.Supports(NativeCapability.TrackMove))
                return;
            try
            {
                if (track == null || track.Pointer == IntPtr.Zero) return;

                List<ChartExtState.TrackMoveEntry> moves = ChartExtState.TrackMoves;
                if (moves.Count == 0)
                {
                    Il2Cppifapp.Game.LogicalNotePlayer currentPlayer =
                        Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                    IfceRef0008.IfceRef0024 currentChart = currentPlayer?.IfceRef0222;
                    if (_captured && currentChart != null &&
                        currentChart.Pointer == _chartPointer)
                        Restore(track);
                    else
                        DiscardCapture();
                    return;
                }

                Il2Cppifapp.Game.LogicalNotePlayer player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                if (player == null || player.Pointer == IntPtr.Zero) return;
                IfceRef0008.IfceRef0024 chart = player.IfceRef0222;
                if (chart == null || chart.Pointer == IntPtr.Zero)
                {
                    DiscardCapture();
                    return;
                }

                IfceRef0010.IfceRef0026 judge = Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
                if (judge == null || judge.Pointer == IntPtr.Zero) return;
#if LAYER_CANVAS
                double nowMs = TimingGroupRuntime.RawPresentationTime(judge.IfceRef0405 * 1000.0);
#else
                double nowMs = TimingGroupRuntime.RawPresentationTime(judge.IfceRef0084 * 1000.0);
#endif

                if (!_captured || _chartPointer != chart.Pointer)
                {
                    Capture(track);
                    _chartPointer = chart.Pointer;
                    _offsetPos = new V3();
                    _offsetRot = Qt.Identity;
                    _applied = false;
                    _cursor = 0;
                    _lastMoveNow = double.NaN;
                    _animActive = false;
                }

                UpdateTimeline(nowMs);

#if LAYER_CANVAS
                BeforeMove(track, nowMs);
#endif
                Apply(track);
#if LAYER_CANVAS
                FinishSample(false);
#endif
            }
            catch (Exception e)
            {
#if LAYER_CANVAS
                CancelSample();
#endif
                if (_errorLogs < 20) { _errorLogs++; ChartExtMod.Log.Error("[ChartExt] trackmove tick failed: " + e); }
            }
        }

#if LAYER_CANVAS
        // Temporary diagnostic. Remove after obtaining a live TRACKMOVE projection trace.
        private static int _sampleGeneration = -1, _sampleCount, _sampleMove, _samplePhase;
        private static int _pendingFrame;
        private static IntPtr _sampleTrack;
        private static string _pending;

        private static void CancelSample()
        {
            _pending = null;
            _sampleTrack = IntPtr.Zero;
        }

        private static void SampleError(Exception error)
        {
            CancelSample();
            _sampleCount = 12;
            ChartExtMod.Log.Error("[TrackSample] stopped: " + error.Message);
        }

        private static void BeforeMove(Il2Cppifapp.Game.Scenes.Game.Track track, double now)
        {
            try
            {
                if (_sampleGeneration != ChartExtState.ChartGeneration)
                {
                    CancelSample();
                    _sampleGeneration = ChartExtState.ChartGeneration;
                    _sampleCount = _sampleMove = 0;
                    _samplePhase = -1;
                }
                if (_sampleCount >= 12 || _cursor == 0 || !double.IsFinite(now) ||
                    !CustomSong.Lifecycle.CustomSongRuntime.SelectionCurrent) return;
                int phase = !_animActive || _animDuration <= 0 ? 4 :
                    (int)Math.Clamp((now - _animStart) * 4 / _animDuration, 0, 3);
                if (_cursor == _sampleMove && phase == _samplePhase) return;
                _sampleMove = _cursor;
                _samplePhase = phase;
                _sampleCount++;
                _pendingFrame = Time.frameCount;
                _sampleTrack = track.Pointer;
                _pending = $"[TrackSample] g={_sampleGeneration} sample={_sampleCount} frame={_pendingFrame} t={now:F1} move={_cursor} phase={phase} before " + Snapshot(track, false);
            }
            catch (Exception error) { SampleError(error); }
        }

        private static string Snapshot(Il2Cppifapp.Game.Scenes.Game.Track track, bool includeText)
        {
            var core = Il2Cppifapp.Game.Scenes.CoreScene.IfceRef0403;
            var camera = core == null ? null : core.MainCamera;
            if (camera == null) return "no-camera";
            string Describe(Transform item)
            {
                if (item == null) return "none";
                var parent = item.parent;
                var p = item.position;
                var screen = camera.WorldToScreenPoint(p);
                var right = camera.WorldToScreenPoint(item.TransformPoint(Vector3.right));
                float dx = right.x - screen.x, dy = right.y - screen.y;
                return $"{item.GetInstanceID()}/{(parent == null ? 0 : parent.GetInstanceID())} w({p.x:F3},{p.y:F3},{p.z:F3}) s({screen.x:F1},{screen.y:F1},{screen.z:F3}) pxUnit={Math.Sqrt(dx*dx+dy*dy):F2}";
            }
            var line = track.masterScene.Find("JUDGEMENT_LINE");
            string view = $"cam={camera.GetInstanceID()} line={Describe(line)} cursor={Describe(track.skyCursor)} extras={Describe(track.cursorExtrasContainer)}";
            if (!includeText) return view;
            var scene = Il2Cppifapp.Game.Scenes.GameScene.IfceRef0034;
            if (scene == null || scene.track == null || scene.track.Pointer != track.Pointer) return view + " no-owner";
            var root = scene.c2dSceneContainer;
            if (root == null) return view + " no-root";
            string Channel(Il2Cppifapp.Game.UI.Common.Constrained2D asset)
            {
                if (asset == null) return "none";
                Transform node = asset.transform;
                if (node == null) return "none";
                Vector3 scale = node.lossyScale;
                return $"{Describe(node)} active={asset.isActiveAndEnabled} scale=({scale.x:F4},{scale.y:F4})";
            }

            // Reused ExactPlus instances can precede all three other pools.
            int count = root.childCount, scanned = Math.Min(count, 128), found = 0;
            for (int i = 0; i < scanned; ++i)
            {
                var child = root.GetChild(i);
                if (child == null || !child.gameObject.activeInHierarchy) continue;
                var text = child.GetComponent<Il2Cppifapp.Game.Scenes.JudgementText>();
                if (text == null || !text.isActiveAndEnabled) continue;
                if (++found > 3) continue;
                view += $" text[{i}]={Describe(child)} body={Channel(text.asset)} burst={Channel(text.burstAsset)}";
            }
            return view + $" activeSample={found} scanned={scanned}/{count} truncated={scanned < count}";
        }

        private static void FinishSample(bool late)
        {
            if (_pending == null) return;
            try
            {
                var track = Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                if (_sampleGeneration != ChartExtState.ChartGeneration || Time.frameCount != _pendingFrame ||
                    track == null || track.Pointer != _sampleTrack || !CustomSong.Lifecycle.CustomSongRuntime.SelectionCurrent)
                {
                    CancelSample();
                    return;
                }
                if (!late) { _pending += " after " + Snapshot(track, false); return; }
                ChartExtMod.Log.Msg(_pending + " late " + Snapshot(track, true));
                CancelSample();
            }
            catch (Exception error) { SampleError(error); }
        }

        internal static void SampleLate() => FinishSample(true);
#endif

        private static void UpdateTimeline(double nowMs)
        {
            List<ChartExtState.TrackMoveEntry> moves = ChartExtState.TrackMoves;
            if (!double.IsNaN(_lastMoveNow) && nowMs < _lastMoveNow)
            {
#if LAYER_CANVAS
                CancelSample();
#endif
                _cursor = 0;
                _offsetPos = new V3();
                _offsetRot = Qt.Identity;
                _animActive = false;
            }
                while (_cursor < moves.Count && moves[_cursor].TimeMs <= nowMs)
                {
                    ChartExtState.TrackMoveEntry move = moves[_cursor++];
                    AdvanceAnimation(move.TimeMs);
                    // "Return to initial" is expressed by the six movement/angle parameters
                    // being all zero; the ease and duration parameters still apply, so the
                    // camera animates back smoothly instead of snapping.
                    bool reset = move.X == 0f && move.Y == 0f && move.Z == 0f &&
                                 move.AngXoz == 0f && move.AngYoz == 0f && move.AngXoy == 0f;
                    V3 targetPos;
                    Qt targetRot;
                    if (reset)
                    {
                        targetPos = new V3();
                        targetRot = Qt.Identity;
                    }
                    else
                    {
                        targetPos = V3.Add(_offsetPos, new V3 { x = move.X, y = move.Y, z = move.Z });
                        targetRot = Qt.Mul(_offsetRot,
                            Qt.Euler(move.AngYoz * PitchSign, move.AngXoz * YawSign, move.AngXoy * RollSign));
                    }
                    _animFromPos = _offsetPos;
                    _animToPos = targetPos;
                    _animFromRot = _offsetRot;
                    _animToRot = targetRot;
                    _animStart = move.TimeMs;
                    _animDuration = move.DurationMs;
                    _animEase = move.Ease;
                    _animActive = _animDuration > 0.0;
                    if (!_animActive)
                    {
                        _offsetPos = targetPos;
                        _offsetRot = targetRot;
                    }
                }

            AdvanceAnimation(nowMs);
            _lastMoveNow = nowMs;
        }

        private static void AdvanceAnimation(double nowMs)
        {
                if (_animActive)
                {
                    float t = (float)Math.Clamp((nowMs - _animStart) / _animDuration, 0.0, 1.0);
                    float k = _animEase == 1 ? t * t * t : _animEase == 2 ? 1f - (1f - t) * (1f - t) * (1f - t) : t;
                    _offsetPos = V3.Lerp(_animFromPos, _animToPos, k);
                    _offsetRot = Qt.Nlerp(_animFromRot, _animToRot, k);
                    if (t >= 1f) _animActive = false;
                }
        }

        internal static void ResetForChartSwitch()
        {
#if LAYER_CANVAS
            CancelSample();
#endif
            try
            {
                Il2Cppifapp.Game.Scenes.Game.Track track =
                    Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                IfceRef0008.IfceRef0024 chart = player?.IfceRef0222;
                if (_captured && track != null &&
                    track.Pointer != IntPtr.Zero &&
                    chart != null && chart.Pointer == _chartPointer)
                    Restore(track);
                else
                    DiscardCapture();
            }
            catch
            {
                DiscardCapture();
            }
        }

        private static void DiscardCapture()
        {
            _captured = false;
            _applied = false;
            _animActive = false;
            _chartPointer = IntPtr.Zero;
            _cursor = 0;
            _lastMoveNow = double.NaN;
            _offsetPos = new V3();
            _offsetRot = Qt.Identity;
        }

        private static void Capture(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            Transform master = track.masterScene;
            Transform notes = track.notesContainer;
            _baseMasterPos = Read(master.position);
            _baseMasterRot = Read(master.rotation);
            _baseNotesPos = Read(notes.position);
            _baseNotesRot = Read(notes.rotation);
            _pivot = _baseMasterPos;
            try
            {
                Transform line = master.Find("JUDGEMENT_LINE");
                if (line != null && line.Pointer != IntPtr.Zero) _pivot = Read(line.position);
            }
            catch
            {
                // keep the fallback pivot
            }
            _captured = true;
            _applied = false;
        }

        private static void Restore(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            try
            {
                if (_applied)
                {
                    Write(track.masterScene, _baseMasterPos, _baseMasterRot);
                    Write(track.notesContainer, _baseNotesPos, _baseNotesRot);
                }
            }
            catch
            {
                // the scene is going away
            }
            _captured = false;
            _applied = false;
            _animActive = false;
            _offsetPos = new V3();
            _offsetRot = Qt.Identity;
        }

        private static void Apply(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            bool identity = Math.Abs(_offsetPos.x) < 1e-6f && Math.Abs(_offsetPos.y) < 1e-6f && Math.Abs(_offsetPos.z) < 1e-6f
                            && Math.Abs(_offsetRot.x) < 1e-6f && Math.Abs(_offsetRot.y) < 1e-6f
                            && Math.Abs(_offsetRot.z) < 1e-6f && Math.Abs(_offsetRot.w - 1f) < 1e-6f;
            if (identity)
            {
                if (_applied)
                {
                    Write(track.masterScene, _baseMasterPos, _baseMasterRot);
                    Write(track.notesContainer, _baseNotesPos, _baseNotesRot);
                    _applied = false;
                }
                return;
            }

            V3 relMaster = V3.Sub(_baseMasterPos, _pivot);
            V3 relNotes = V3.Sub(_baseNotesPos, _pivot);
            V3 masterPos = V3.Add(V3.Add(_pivot, Rotate(relMaster, _offsetRot)), _offsetPos);
            V3 notesPos = V3.Add(V3.Add(_pivot, Rotate(relNotes, _offsetRot)), _offsetPos);
            Write(track.masterScene, masterPos, Qt.Mul(_offsetRot, _baseMasterRot));
            Write(track.notesContainer, notesPos, Qt.Mul(_offsetRot, _baseNotesRot));
            _applied = true;
        }

        private static V3 Rotate(V3 v, Qt q)
        {
            // q * v * q^-1, expanded
            float x = q.x, y = q.y, z = q.z, w = q.w;
            float ix = w * v.x + y * v.z - z * v.y;
            float iy = w * v.y + z * v.x - x * v.z;
            float iz = w * v.z + x * v.y - y * v.x;
            float iw = -x * v.x - y * v.y - z * v.z;
            return new V3
            {
                x = ix * w + iw * -x + iy * -z - iz * -y,
                y = iy * w + iw * -y + iz * -x - ix * -z,
                z = iz * w + iw * -z + ix * -y - iy * -x,
            };
        }

        private static V3 Read(UnityEngine.Vector3 v) => new V3 { x = v.x, y = v.y, z = v.z };

        private static Qt Read(UnityEngine.Quaternion q) => new Qt { x = q.x, y = q.y, z = q.z, w = q.w };

        private static void Write(Transform t, V3 pos, Qt rot)
        {
            var p = new UnityEngine.Vector3();
            p.x = pos.x; p.y = pos.y; p.z = pos.z;
            var q = new UnityEngine.Quaternion();
            q.x = rot.x; q.y = rot.y; q.z = rot.z; q.w = rot.w;
            t.SetPositionAndRotation(p, q);
        }
    }

}
