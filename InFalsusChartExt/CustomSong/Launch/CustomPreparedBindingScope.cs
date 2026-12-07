using System;

namespace InFalsusChartExt
{
    /// <summary>Only the installed custom frame may expose its immutable sidecar snapshot.</summary>
    internal static class CustomPreparedBindingScope
    {
        private static CustomPreparedBindings _bindings;
        private static ValidatedCustomChartBlueprint _blueprint;
        private static bool _anomalyEnabled;
        private static int _generation;
internal static void Install(ValidatedCustomChartBlueprint blueprint, int chartGeneration, bool anomalyEnabled)
        {
            if (blueprint == null) throw new ArgumentNullException(nameof(blueprint));
            _blueprint=blueprint; _generation=chartGeneration; _bindings=blueprint.Bindings;
            _anomalyEnabled=anomalyEnabled;
        }
        internal static bool TryGet(string parserKey, out CustomPreparedBindings bindings)
        {
            bindings=null;
            if (_bindings==null || _generation!=ChartExtState.ChartGeneration ||
                !string.Equals(parserKey,_blueprint.ParserKey,StringComparison.Ordinal)) return false;
            bindings=_bindings; return true;
        }
        internal static bool IsAnomalyEnabled(ValidatedCustomChartBlueprint blueprint) =>
            _anomalyEnabled && _generation==ChartExtState.ChartGeneration && ReferenceEquals(_blueprint,blueprint);

        internal static bool SuppressOwnedScreen =>
            _generation==ChartExtState.ChartGeneration && _blueprint?.AnomalyOnlyScreen==true && !_anomalyEnabled;

        internal static void Clear() { _bindings=null; _blueprint=null; _generation=0; _anomalyEnabled=false; }
    }
}
