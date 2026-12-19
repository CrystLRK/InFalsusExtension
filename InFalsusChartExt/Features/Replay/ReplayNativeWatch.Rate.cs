using System;
using System.IO;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;

namespace InFalsusChartExt
{
    internal sealed partial class ReplayNativeWatch
    {
        private readonly ReplayRateAudio.Cache _rateCache = new();
        private long _preparedFrames;
        private ReplayRateAudio _rateAudio;
        private decimal _appliedRate = 1m, _requestedRate = 1m, _startingRate = 1m, _previousRate = 1m;
        private bool _rateOnlyChange, _recoveringRate, _retriedRateVideo, _restoredVideoRate;
        private string _expectedRateVideo;
        private VideoBackgroundRuntime _ratedVideo;
        private double _nextVideoCheck;
        private int _videoDrift;

        internal static void ReadSpeedTextEvent()
        {
            if (_current?._input?.IsCurrent == true)
                _view?.ReadSpeedTextEvent();
        }

        private void UpdateRateRequest(decimal? rate)
        {
            if (rate is not (>= .2m) || rate.Value == _requestedRate) return;
            _requestedRate = rate.Value;
            _retriedRateVideo = _restoredVideoRate = false;
        }

        private bool StartRateChange()
        {
            if (_requestedRate == _appliedRate) return false;
            if (!PauseTimeline())
            {
                _requestedRate = _appliedRate;
                return false;
            }
            _rateOnlyChange = true;
            SubmitRatePosition();
            return true;
        }

        private void BeginRatePosition()
        {
            _startingRate = _requestedRate;
            _expectedRateVideo = _startingRate == 1m ? null : BackgroundSkin.FindBackgroundFile(ChartExtState.LastChartName);
            if (_expectedRateVideo?.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) != true)
                _expectedRateVideo = null;
        }

        private bool PrepareRateAudio()
        {
            if (!_seekAudio.Prepared()) return false;
            if (_startingRate == 1m || _selectedMs >= DurationMs) return true;
            if (_rateAudio != null)
            {
                if (_preparedFrames != _rateAudio.Rendered)
                {
                    _preparedFrames = _rateAudio.Rendered;
                    _seekDeadline = Time.realtimeSinceStartupAsDouble + 45d;
                }
                return _rateAudio.Prepared;
            }

            var output = _seekAudio.RateOutput;
            string path = null;
            ulong context = 0;
            IDisposable lease = null;
            if (_replayOfficial != null)
            {
                var container = IfceRef0004.IfceRef0014.IfceRef0015;
                string key = _replayOfficial.Target.SongId + ".wav";
                if (container == null || !container.IfceRef0016(key, out int index) ||
                    (uint)index > 0xffffff || !container.IfceRef0323(index, out int descriptor))
                    throw new InvalidOperationException("The replay's installed music source was not found.");
                context = PracticeAudioAsset.OfficialFile(index, descriptor).FileContext;
            }
            else
            {
                var generation = CustomSongRuntime.Generations.Active;
                if (_replayChart == null || _replayBlueprint == null ||
                    !CustomSongRuntime.TryGetValidatedChart(_replayChart, out var blueprint) ||
                    !ReferenceEquals(blueprint, _replayBlueprint) ||
                    (generation != null && generation.Number != blueprint.LibraryGeneration))
                    throw new InvalidOperationException("The replay's custom music source changed.");
                path = _replayChart.Song.AudioFor(_replayChart.Slot);
                if (!File.Exists(path)) throw new FileNotFoundException("The replay's custom music source was not found.", path);
                if (generation?.CanRestore == true)
                    lease = generation.Acquire();
            }
            _rateAudio = new ReplayRateAudio(output, path, context, lease,
                _selectedMs, _seekAudio.OffsetMs, (double)_startingRate,
                _startingRate > 1m ? PlaybackBoundary ?? DurationMs : PlaybackBoundary,
                cache: _rateCache, exactRate: _startingRate);
            return _rateAudio.Prepared;
        }

        private void ScheduleRatePosition()
        {
            if (_seekVideo != null)
            {
                if (_ratedVideo != null && !ReferenceEquals(_ratedVideo, _seekVideo))
                    _ratedVideo.ResetReplayRate();
                _ratedVideo = _seekVideo;
                _ratedVideo.ApplyReplayRate((float)_startingRate);
            }
            else if (_ratedVideo != null)
            {
                _ratedVideo.ResetReplayRate();
                _ratedVideo = null;
            }
            if (_rateAudio != null) _rateAudio.Schedule();
            else _seekAudio.Schedule(PlaybackBoundary);
        }

        private bool AcceptRatePosition()
        {
            if (_rateAudio != null)
            {
                if (!_rateAudio.TryGetTime(out _)) return false;
                if (_rateAudio.Underrun) throw new InvalidOperationException("The replay PCM did not start in time.");
                _driver.UseRateClock(_rateAudio);
            }
            else
            {
                if (!_seekAudio.TryGetTime(out _)) return false;
                _driver.UseSeekClock(_seekAudio);
            }
            if (_appliedRate != _startingRate)
            {
                _previousRate = _appliedRate;
                _appliedRate = _startingRate;
            }
            _rateOnlyChange = _recoveringRate = false;
            _nextVideoCheck = Time.realtimeSinceStartupAsDouble + .5;
            _videoDrift = 0;
            return true;
        }

        private bool TryRecoverRate(Exception error)
        {
            if (!OwnsActiveGame || _seekStep < SeekStep.Restore || _exitRequested ||
                (!_rateOnlyChange && (_startingRate == 1m || !_restored)))
                return false;
            LogStartFailure("change replay speed", error);
            ReleaseRateAudio();
            _seekVideo?.ClearReplaySeek(play: false);
            _seekVideo = null;
            _ratedVideo?.ResetReplayRate();
            _ratedVideo = null;
            _requestedRate = _appliedRate;
            _seekStep = SeekStep.Paused;
            _frozenMs = _selectedMs = _driver.ChartTimeMs;
            _previewRequested = false;
            _seekDeadline = 0d;
            if (_recoveringRate || _seekAudio?.IsCurrent != true)
            {
                _recoveringRate = _rateOnlyChange = false;
                ShowNotice("回放倍速恢复失败，已暂停。");
                return true;
            }
            _recoveringRate = _rateOnlyChange = true;
            ShowNotice("倍速切换失败，正在恢复原速度。");
            try { SubmitTimelinePosition(); }
            catch (Exception resumeError)
            {
                LogStartFailure("restore the previous replay speed", resumeError);
                _seekStep = SeekStep.Paused;
                _recoveringRate = _rateOnlyChange = false;
                ShowNotice("回放倍速恢复失败，已暂停。");
            }
            return true;
        }

        private void SubmitRatePosition()
        {
            try { SubmitTimelinePosition(); }
            catch (Exception error)
            {
                if (!RetainAfterAudioLoss(error) && !TryRecoverRate(error)) FailSeek(error);
            }
        }

        private void ReleaseRateAudio()
        {
            _rateAudio?.Dispose();
            _rateAudio = null;
        }

        private void ObserveRateVideo()
        {
            if (_appliedRate == 1m || _ratedVideo == null || _videoBeforeStart ||
                _seekStep != SeekStep.Playing || Time.realtimeSinceStartupAsDouble < _nextVideoCheck)
                return;
            _nextVideoCheck = Time.realtimeSinceStartupAsDouble + .25d;
            double expected = _videoSourceSeconds + (_driver.ChartTimeMs - _videoChartMs) / 1000d;
            if (expected < 0d) return;
            if (_ratedVideo.MatchesReplayTime(expected, _videoLength))
            {
                _videoDrift = 0;
                return;
            }
            if (++_videoDrift < 3) return;
            if (!PauseTimeline()) return;
            if (_restoredVideoRate)
            {
                ShowNotice("背景视频恢复后仍未同步，回放已暂停。");
                return;
            }
            if (_retriedRateVideo)
            {
                _requestedRate = _previousRate;
                _restoredVideoRate = true;
                ShowNotice("背景视频未能同步，正在恢复前一倍率。");
            }
            _retriedRateVideo = _rateOnlyChange = true;
            SubmitRatePosition();
        }
    }
}
