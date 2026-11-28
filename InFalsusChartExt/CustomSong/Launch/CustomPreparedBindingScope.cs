using System;

namespace InFalsusChartExt
{
    /// <summary>Only the installed custom frame may expose its immutable sidecar snapshot.</summary>
    internal static class CustomPreparedBindingScope
    {
        private static CustomPreparedBindings _bindings;
        private static string _parserKey;
        private static int _generation;
        internal static void Install(ValidatedCustomChartBlueprint blueprint, int chartGeneration)
        {
            if (blueprint == null) throw new ArgumentNullException(nameof(blueprint));
            _parserKey=blueprint.ParserKey; _generation=chartGeneration; _bindings=blueprint.Bindings;
        }
        internal static bool TryGet(string parserKey, out CustomPreparedBindings bindings)
        {
            bindings=null;
            if (_bindings==null || _generation!=ChartExtState.ChartGeneration ||
                !string.Equals(parserKey,_parserKey,StringComparison.Ordinal)) return false;
            bindings=_bindings; return true;
        }
        internal static void Clear() { _bindings=null; _parserKey=null; _generation=0; }
    }
}
