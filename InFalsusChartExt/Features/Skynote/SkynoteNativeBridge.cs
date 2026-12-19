using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Independent copy of the validated native presentation-queue adapter.</summary>
    internal static class SkynoteNativeBridge
    {
        private static IntPtr _presentationQueuePtr, _presentationEnqueueMethod, _presentationTupleBuffer;
        private static bool _queueErrorLogged;
        private static int _errors;
        internal static unsafe bool EnqueuePresentation(
            long noteId,
            int recordStart,
            int recordCount,
            long recordIndex,
            Vector3 position)
        {
            if (_presentationEnqueueMethod == IntPtr.Zero ||
                _presentationTupleBuffer == IntPtr.Zero)
                return false;
            WritePresentationTuple(
                _presentationTupleBuffer,
                noteId,
                recordStart,
                recordCount,
                recordIndex,
                position);
            IntPtr* arguments = stackalloc IntPtr[1];
            arguments[0] = _presentationTupleBuffer;
            IntPtr exception = IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(
                _presentationEnqueueMethod,
                _presentationQueuePtr,
                (void**)arguments,
                ref exception);
            if (exception != IntPtr.Zero)
            {
                LogError(
                    "presentation",
                    new InvalidOperationException(
                        "native IfceLookup0038.Enqueue raised an exception"));
                return false;
            }
            return true;
        }

        internal static void WritePresentationTuple(
            IntPtr buffer,
            long noteId,
            int recordStart,
            int recordCount,
            long recordIndex,
            Vector3 position)
        {
            if (buffer == IntPtr.Zero)
                return;
            Marshal.WriteInt64(
                buffer + NativeLayoutCatalog.Presentation.NoteId,
                noteId);
            Marshal.WriteInt32(
                buffer + NativeLayoutCatalog.Presentation.RecordStart,
                recordStart);
            Marshal.WriteInt32(
                buffer + NativeLayoutCatalog.Presentation.RecordCount,
                recordCount);
            Marshal.WriteInt64(
                buffer + NativeLayoutCatalog.Presentation.RecordIndex,
                recordIndex);
            Marshal.WriteInt32(
                buffer + NativeLayoutCatalog.Presentation.PositionX,
                BitConverter.SingleToInt32Bits(position.x));
            Marshal.WriteInt32(
                buffer + NativeLayoutCatalog.Presentation.PositionY,
                BitConverter.SingleToInt32Bits(position.y));
            Marshal.WriteInt32(
                buffer + NativeLayoutCatalog.Presentation.PositionZ,
                BitConverter.SingleToInt32Bits(position.z));
        }

        internal static bool EnsurePresentationQueue(
            IfceRef0010.IfceRef0026 judge)
        {
            IntPtr queuePtr = Marshal.ReadIntPtr(
                judge.Pointer +
                NativeLayoutCatalog.SkyJudge.PendingPresentation);
            if (queuePtr == IntPtr.Zero)
                return false;
            if (_presentationEnqueueMethod != IntPtr.Zero &&
                _presentationQueuePtr == queuePtr)
                return true;
            _presentationQueuePtr = queuePtr;
            _presentationEnqueueMethod =
                FindPresentationEnqueue(queuePtr);
            if (_presentationEnqueueMethod == IntPtr.Zero)
            {
                if (!_queueErrorLogged)
                {
                    _queueErrorLogged = true;
                    ChartExtMod.Log.Error(
                        "[ChartExt] Skynote judge: " +
                        "IfceLookup0038.Enqueue signature was not found");
                }
                return false;
            }
            if (_presentationTupleBuffer == IntPtr.Zero)
                _presentationTupleBuffer =
                    Marshal.AllocHGlobal(
                        NativeLayoutCatalog.Presentation.Stride);
            return _presentationTupleBuffer != IntPtr.Zero;
        }

        private static IntPtr FindPresentationEnqueue(
            IntPtr queuePtr)
        {
            IntPtr klass =
                IL2CPP.il2cpp_object_get_class(queuePtr);
            if (klass == IntPtr.Zero)
                return IntPtr.Zero;
            IL2CPP.il2cpp_runtime_class_init(klass);
            IntPtr iterator = IntPtr.Zero;
            while (true)
            {
                IntPtr method = IL2CPP.il2cpp_class_get_methods(
                    klass, ref iterator);
                if (method == IntPtr.Zero)
                    break;
                IntPtr namePtr =
                    IL2CPP.il2cpp_method_get_name(method);
                if (namePtr == IntPtr.Zero)
                    continue;
                string name =
                    Marshal.PtrToStringAnsi(namePtr);
                if (!string.Equals(
                        name,
                        NativeLayoutCatalog.Presentation
                            .EnqueueMethodName,
                        StringComparison.Ordinal))
                    continue;
                if (IL2CPP.il2cpp_method_get_param_count(
                        method) != 1)
                    continue;
                IntPtr paramType =
                    IL2CPP.il2cpp_method_get_param(method, 0);
                IntPtr paramClass = paramType == IntPtr.Zero
                    ? IntPtr.Zero
                    : IL2CPP.il2cpp_class_from_type(paramType);
                if (paramClass == IntPtr.Zero)
                    continue;
                uint alignment = 0;
                int valueSize = (int)IL2CPP.il2cpp_class_value_size(
                    paramClass, ref alignment);
                if (valueSize ==
                    NativeLayoutCatalog.Presentation
                        .EnqueueParameterSize)
                    return method;
            }
            return IntPtr.Zero;
        }

        internal static void Reset()
        {
            _presentationQueuePtr = _presentationEnqueueMethod = IntPtr.Zero;
            if (_presentationTupleBuffer != IntPtr.Zero) Marshal.FreeHGlobal(_presentationTupleBuffer);
            _presentationTupleBuffer = IntPtr.Zero;
            _queueErrorLogged = false;
        }
        // Success-only Tap event; the native dispatcher owns sound/volume/deduplication.
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate void DispatchCallback(IntPtr scene, IntPtr track, IntPtr eventBuffer);
        private static DispatchCallback _dispatch;
        internal static unsafe void PlayHit(int lane)
        {
            try
            {
                if (!BuildProfile.Supports(NativeCapability.SkyFeedback)) return;
                var scene = Il2Cppifapp.Game.Scenes.GameScene.IfceRef0034;
                if (scene == null) return;
                if (_dispatch == null)
                {
                    IntPtr address = NativePatchTargetResolver.ResolveNative("gameSceneEventDispatch");
                    if (address == IntPtr.Zero) return;
                    _dispatch = Marshal.GetDelegateForFunctionPointer<DispatchCallback>(address);
                }
                int stride = NativeLayoutCatalog.GameSceneAudio.ShStride;
                if (stride < 8 || stride > 256 || lane < 0 ||
                    NativeLayoutCatalog.GameSceneAudio.ShType < 0 ||
                    NativeLayoutCatalog.GameSceneAudio.ShType >= stride) return;
                byte* bytes = stackalloc byte[stride];
                for (int i = 0; i < stride; i++) bytes[i] = 0;
                bytes[NativeLayoutCatalog.GameSceneAudio.ShType] = 1;
                // Verified _Sh Tap layout: int32 key index at +4.
                *(int*)(bytes + 4) = lane;
                _dispatch(scene.Pointer, IntPtr.Zero, (IntPtr)bytes);
            }
            catch (Exception error) { LogError("audio", error); }
        }
        private static void LogError(string stage, Exception error)
        {
            if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote " + stage + " failed: " + error);
        }
    }
}
