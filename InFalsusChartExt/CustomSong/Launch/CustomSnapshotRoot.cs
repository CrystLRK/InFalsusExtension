using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Temporary freeze/instantiate root; never shared with an active chart.</summary>
    internal sealed class CustomSnapshotRoot
    {
        internal CustomCompileState State;
        internal ChartIngressResult Ingress;
        internal OwnedNativeValueCodec.NativeValues Native;
        internal List<long> NegativeSkyIds;

        internal static CustomSnapshotRoot FromCompiled(CustomCompiledChart compiled, string parserKey)
        {
            if (compiled == null) throw new ArgumentNullException(nameof(compiled));
            return new CustomSnapshotRoot
            {
                State = compiled.State,
                Ingress = compiled.Ingress,
                Native = OwnedNativeValueCodec.Build(compiled.Encoded, parserKey),
                NegativeSkyIds = compiled.NegativeSkyIds,
            };
        }
    }
}
