using System;
using Il2CppInterop.Runtime;
using UnityEngine;
#if BEPINEX
using Fast = FastText.FastText;
using Processor = FastText.FastTextProcessor;
#else
using Fast = Il2CppFastText.FastText;
using Processor = Il2CppFastText.FastTextProcessor;
#endif

namespace InFalsusChartExt
{
    // Only the draw is redirected. Native layout, mesh generation, score and mask stay live.
    internal sealed class HudDrawCopy : IDisposable
    {
        internal readonly MeshRenderer Source;
        private readonly MeshFilter _filter;
        private readonly Fast _text;
        private readonly bool _hidden;
        private MeshRenderer _view;
        private MeshFilter _mesh;
        private MaterialPropertyBlock _block;
        private readonly Il2CppSystem.Collections.Generic.List<Material> _materials = new();
        private readonly System.Collections.Generic.List<IntPtr> _ids = new();
        private GraphicsBuffer _colors;
        private bool _failed;
        private static IntPtr _parameters;

        internal HudDrawCopy(MeshRenderer source)
        {
            Source = source;
            _filter = source.GetComponent<MeshFilter>();
            _text = source.GetComponent<Fast>();
            _hidden = source.forceRenderingOff;
        }

        internal void Draw(float factor)
        {
            if (!Source || _hidden) return;
            if (_view) _view.enabled = false;
            if (factor <= 0) { Source.forceRenderingOff = true; return; }
            Source.forceRenderingOff = false;
            if (_failed || !Source.enabled || !Source.gameObject.activeInHierarchy ||
                !_filter || !_filter.sharedMesh || !Source.sharedMaterial) return;
            try
            {
                if (!_view)
                {
                    var go = new GameObject("IFCE_HudDisplay");
                    go.transform.SetParent(Source.transform, false);
                    _mesh = go.AddComponent<MeshFilter>();
                    _view = go.AddComponent<MeshRenderer>();
                    _view.enabled = false;
                    _block = new MaterialPropertyBlock();
                }
                _mesh.sharedMesh = _filter.sharedMesh;
                _view.gameObject.layer = Source.gameObject.layer;
                _view.sortingLayerID = Source.sortingLayerID;
                _view.sortingOrder = Source.sortingOrder;
                Source.GetSharedMaterials(_materials);
                bool changed = _ids.Count != _materials.Count;
                for (int i = 0; i < _materials.Count && !changed; i++)
                    changed = _ids[i] != (_materials[i]?.Pointer ?? IntPtr.Zero);
                if (changed)
                {
                    _view.sharedMaterials = Source.sharedMaterials;
                    _ids.Clear();
                    for (int i = 0; i < _materials.Count; i++)
                        _ids.Add(_materials[i]?.Pointer ?? IntPtr.Zero);
                }
                Source.GetPropertyBlock(_block);
                if (_text)
                {
                    if (!SetText(factor)) return;
                }
                else
                {
                    int colorId = Shader.PropertyToID("_Color");
                    if (!Source.sharedMaterial.HasProperty(colorId))
                        throw new InvalidOperationException("no _Color on " + Source.sharedMaterial.name);
                    var c = _block.HasColor(colorId) ? _block.GetColor(colorId) : Source.sharedMaterial.GetColor(colorId);
                    c.a *= factor;
                    _block.SetColor(colorId, c);
                }
                _view.SetPropertyBlock(_block);
                _view.enabled = true;
                Source.forceRenderingOff = true;
            }
            catch (Exception e)
            {
                _failed = true;
                ChartExtMod.Log.Error("[huddisplay] " + Source.name + ": " + e);
            }
        }

        private unsafe bool SetText(float factor)
        {
            // FastTextProcessor.UpdateShaderParameters copies 7 float4s per enabled text.
            // Fetch the current index every draw, since enabled entries can be compacted.
            var map = Processor.FastTextToParameterIndex;
            if (map == null || !map.ContainsKey(_text)) return false;
            int index = map[_text];
            if (_parameters == IntPtr.Zero)
            {
                IntPtr type = IL2CPP.GetIl2CppClass("FastText.dll", "FastText", "FastTextProcessor");
                if (type != IntPtr.Zero) _parameters = IL2CPP.GetIl2CppField(type, "ParametersBuffers");
            }
            if (_parameters == IntPtr.Zero) throw new MissingFieldException("ParametersBuffers");
            long* array = stackalloc long[2];
            IL2CPP.il2cpp_field_static_get_value(_parameters, array);
            if (array[0] == 0 || index < 0 || index >= *(int*)(array + 1)) return false;
            float* row = stackalloc float[28];
            Buffer.MemoryCopy((byte*)array[0] + 112L * index, row, 112, 112);
            row[3] *= factor;
            row[7] *= factor;
            row[11] *= factor;
            _colors ??= new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, 112);
            _colors.InternalSetNativeData((IntPtr)row, 0, 0, 1, 112);
            _block.SetBuffer(Processor.SHADER_COMMON_PARAMETERS_BUFFER, _colors);
            _block.SetVector(Processor.SHADER_COMMON_PARAMETERS_INDEX, Vector4.zero);
            return true;
        }

        public void Dispose()
        {
            if (Source) Source.forceRenderingOff = _hidden;
            if (_view) { _view.enabled = false; UnityEngine.Object.Destroy(_view.gameObject); }
            _colors?.Dispose();
            _colors = null;
        }
    }
}
