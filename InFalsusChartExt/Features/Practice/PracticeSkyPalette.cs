using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes.Game;
#elif BEPINEX
using ifapp.Game.Scenes.Game;
#endif

namespace InFalsusChartExt
{
    /// <summary>Copies the installed sky colors into one visit's value-only palette.</summary>
    internal sealed class PracticeSkyPalette : IDisposable
    {
        private const string AssetKey = "SafeAreaColorDetails.asset";
        private AsyncOperationHandle<SafeAreaColorDetails> _handle;
        private bool _held;

        internal Color Body { get; private set; } = new(.76f, .48f, 1f);
        internal Color Edge { get; private set; } = new(.90f, .70f, 1f);
        internal Color Warning { get; private set; } = new(1f, .39f, .39f);

        internal PracticeSkyPalette()
        {
            try
            {
                _handle = Addressables.LoadAssetAsync<SafeAreaColorDetails>((Il2CppSystem.String)AssetKey);
                _held = true;
            }
            catch (Exception failure)
            {
                ChartExtMod.Log.Warning("[Practice] Could not request the sky palette: " + failure.Message);
            }
        }

        internal void Poll()
        {
            if (!_held || !_handle.IsDone)
                return;
            try
            {
                if (_handle.Status != AsyncOperationStatus.Succeeded || _handle.Result == null)
                    return;
                var asset = _handle.Result;
                Body = asset.MainColorDefault;
                Edge = asset.EdgeCenterColorDefault;
                Warning = asset.MainColorRed;
            }
            finally
            {
                Dispose();
            }
        }

        public void Dispose()
        {
            if (!_held)
                return;
            _held = false;
            if (_handle.IsValid())
                Addressables.Release(_handle);
        }
    }
}
