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
        private readonly IfceRef0010.IfceRef0026 _judge;
        private readonly LogicalNotePlayer _player;
        private readonly IntPtr _compiled, _score, _mode, _resultOwner;
        private readonly SceneKey _sceneHandle;
        private readonly ushort _songId;
        private readonly string _songKey;
        private readonly byte _difficulty;
        private IfceRef0012.IfceRef0269 _feedback;
        private bool _hasFeedback, _closed;

        internal PracticeNativeCompletion(GameScene scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _judge = GameScene.IfceRef0224;
            _player = LogicalNotePlayer.IfceRef0028;
            _compiled = _player?.IfceRef0222?.Pointer ?? IntPtr.Zero;
            _score = _judge?.IfceRef0270()?.Pointer ?? IntPtr.Zero;
            _mode = _judge?.IfceRef0271?.Pointer ?? IntPtr.Zero;
            _resultOwner = scene.IfceRef0272?.Pointer ?? IntPtr.Zero;
            _sceneHandle = scene.gameObject.scene.IdentityKey();
            var payload = GameScene.IfceRef0088 ?? throw new InvalidOperationException("Practice target is missing.");
            _songId = payload.IfceRef0070.Id.Value;
            _songKey = payload.IfceRef0070.BaseName;
            _difficulty = (byte)payload.IfceRef0071;
            if (!OwnsAttempt())
                throw new InvalidOperationException("Practice could not bind the installed native judge.");
        }

        internal bool HasFeedback => _hasFeedback && OwnsAttempt();

        internal bool OwnsAttempt() =>
            _scene != null && !_scene.enabled && _scene.gameObject.scene.isLoaded &&
            _scene.gameObject.scene.IdentityKey() == _sceneHandle && GameScene.IfceRef0034?.Pointer == _scene.Pointer &&
            _judge != null && GameScene.IfceRef0224?.Pointer == _judge.Pointer &&
            _player != null && LogicalNotePlayer.IfceRef0028?.Pointer == _player.Pointer &&
            _player.gameObject.Pointer == _scene.gameObject.Pointer &&
            _compiled != IntPtr.Zero && _player.IfceRef0222?.Pointer == _compiled &&
            _score != IntPtr.Zero && _judge.IfceRef0270()?.Pointer == _score &&
            _mode != IntPtr.Zero && _judge.IfceRef0271?.Pointer == _mode &&
            _resultOwner != IntPtr.Zero && _scene.IfceRef0272?.Pointer == _resultOwner;

        internal bool Observe(IfceRef0012.IfceRef0269 feedback, bool originalNaturalEnd)
        {
            if ((byte)feedback.IfceRef0273 != TerminalFeedback)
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
            var score = _judge.IfceRef0270();
            Discard();
            _scene.IfceRef0274(score, ending);
            return (int)GameScene.IfceRef0275() != PlayingPhase;
        }

        internal void Discard()
        {
            _closed = true;
            _hasFeedback = false;
            _feedback = default;
        }

        private bool CanSubmit()
        {
            var payload = GameScene.IfceRef0088;
            return OwnsAttempt() && (int)GameScene.IfceRef0275() == PlayingPhase &&
                (byte)IfceRef0010.IfceRef0026.IfceRef0229 == JudgeEnded && payload != null &&
                payload.IfceRef0070.Id.Value == _songId && (byte)payload.IfceRef0071 == _difficulty &&
                string.Equals(payload.IfceRef0070.BaseName, _songKey, StringComparison.Ordinal);
        }
    }
}
