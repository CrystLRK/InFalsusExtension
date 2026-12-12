using System;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Holds the terminal feedback of one attached native practice attempt until the player decides.</summary>
    internal sealed class PracticeNativeCompletion
    {
        private const byte TerminalFeedback = 0x12;
        private const int PlayingPhase = 3;
        private const byte JudgeEnded = 1;

        private readonly GameScene _scene;
        private readonly Il2Cpp_E._VD _judge;
        private readonly LogicalNotePlayer _player;
        private readonly IntPtr _compiled, _score, _mode, _resultOwner;
        private readonly int _sceneHandle;
        private readonly ushort _songId;
        private readonly string _songKey;
        private readonly byte _difficulty;
        private Il2Cpp_K._Sh _feedback;
        private bool _hasFeedback, _closed;

        internal PracticeNativeCompletion(GameScene scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _judge = GameScene._DN;
            _player = LogicalNotePlayer._Qe;
            _compiled = _player?._ve?.Pointer ?? IntPtr.Zero;
            _score = _judge?._Lz()?.Pointer ?? IntPtr.Zero;
            _mode = _judge?._wEA?.Pointer ?? IntPtr.Zero;
            _resultOwner = scene._jo?.Pointer ?? IntPtr.Zero;
            _sceneHandle = scene.gameObject.scene.handle;
            var payload = GameScene._dN ?? throw new InvalidOperationException("Practice target is missing.");
            _songId = payload._LYA.Id.Value;
            _songKey = payload._LYA.BaseName;
            _difficulty = (byte)payload._mYA;
            if (!OwnsAttempt())
                throw new InvalidOperationException("Practice could not bind the installed native judge.");
        }

        internal bool HasFeedback => _hasFeedback && OwnsAttempt();

        internal bool OwnsAttempt() =>
            _scene != null && !_scene.enabled && _scene.gameObject.scene.isLoaded &&
            _scene.gameObject.scene.handle == _sceneHandle && GameScene._xn?.Pointer == _scene.Pointer &&
            _judge != null && GameScene._DN?.Pointer == _judge.Pointer &&
            _player != null && LogicalNotePlayer._Qe?.Pointer == _player.Pointer &&
            _player.gameObject.Pointer == _scene.gameObject.Pointer &&
            _compiled != IntPtr.Zero && _player._ve?.Pointer == _compiled &&
            _score != IntPtr.Zero && _judge._Lz()?.Pointer == _score &&
            _mode != IntPtr.Zero && _judge._wEA?.Pointer == _mode &&
            _resultOwner != IntPtr.Zero && _scene._jo?.Pointer == _resultOwner;

        internal bool Observe(Il2Cpp_K._Sh feedback, bool originalNaturalEnd)
        {
            if ((byte)feedback._UBb != TerminalFeedback)
                return false;

            if (!_closed && !_hasFeedback && originalNaturalEnd && CanSubmit())
            {
                _feedback = feedback;
                _hasFeedback = true;
            }
            return true;
        }

        internal bool TrySubmit()
        {
            if (_closed || !_hasFeedback)
                return false;
            if (!CanSubmit())
            {
                Discard();
                return false;
            }

            var ending = _feedback;
            var score = _judge._Lz();
            Discard();
            _scene._Mk(score, ending);
            return (int)GameScene._Nk() != PlayingPhase;
        }

        internal void Discard()
        {
            _closed = true;
            _hasFeedback = false;
            _feedback = default;
        }

        private bool CanSubmit()
        {
            var payload = GameScene._dN;
            return OwnsAttempt() && (int)GameScene._Nk() == PlayingPhase &&
                (byte)Il2Cpp_E._VD._NEA == JudgeEnded && payload != null &&
                payload._LYA.Id.Value == _songId && (byte)payload._mYA == _difficulty &&
                string.Equals(payload._LYA.BaseName, _songKey, StringComparison.Ordinal);
        }
    }
}
