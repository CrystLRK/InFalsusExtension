using System;
using System.Collections;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Tweens;
using Il2Cppifapp.Game.Tweens.Core;
using IfceRef0140;
#elif BEPINEX
using ifapp.Game.Scenes;
using ifapp.Game.Input;
using ifapp.Game.Tweens;
using ifapp.Game.Tweens.Core;
using IfceRef0144;
#endif
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Independent copy of the complete pack-button and _Lc animation path.</summary>
    internal static class OwnedCustomLibraryPackFlow
    {
        internal static IEnumerator Run(SongSelectScene target)
        {
            if (target?.packSelectLayer == null || target.songSelectToPackSelectAnimator == null)
                throw new InvalidOperationException("Reload pack page context is unavailable");
            target.packSelectLayer.IfceRef0210(true);
            target.IfceRef0211(target.packSelectLayer);
            target.DisableInputEvents = true;
            target.songSelectToPackSelectAnimator.IfceRef0212(false);
            target.songSelectToPackSelectAnimator.IfceRef0213();
            TweenExtension.CancelTweens(target.floatingRight.gameObject);
            TweenExtension.CancelTweens(target.floatingLeft.gameObject);
            var rightPosition = new Tween<Vector2> { Duration = 1.2f, EaseType = (EaseType)14,
                From = target.floatingRight.IfceRef0084, To = new Vector2(-400, 0) };
            TweenExtension.AddTween(target.floatingRight, ref rightPosition, IfceRef0214.IfceRef0215);
            var rightEuler = new Vector3(0, 0, -0.7853981852531433f);
            var rightRotation = new Tween<Quaternion> { Duration = 1.5f, EaseType = (EaseType)14,
                From = target.floatingRight.transform.localRotation,
                To = Quaternion.Internal_FromEulerRad(ref rightEuler) };
            TweenExtension.AddTween(target.floatingRight, ref rightRotation, IfceRef0214.IfceRef0216);
            var leftPosition = new Tween<Vector2> { Duration = 1.1f, EaseType = (EaseType)14,
                From = target.floatingLeft.IfceRef0084, To = new Vector2(400, 0) };
            TweenExtension.AddTween(target.floatingLeft, ref leftPosition, IfceRef0214.IfceRef0215);
            var leftEuler = new Vector3(-0.8726646304130554f, 0, 0);
            var leftRotation = new Tween<Quaternion> { Duration = 1.1f, EaseType = (EaseType)14,
                From = target.floatingLeft.transform.localRotation,
                To = Quaternion.Internal_FromEulerRad(ref leftEuler) };
            TweenExtension.AddTween(target.floatingLeft, ref leftRotation, IfceRef0214.IfceRef0216);
            while (!target.songSelectToPackSelectAnimator.IfceRef0217()) yield return null;
            target.DisableInputEvents = false;
        }
    }
}
