using System;

namespace InFalsusChartExt
{
    /// <summary>A private chart visit driven and released by the selected-chart host.</summary>
    internal interface IIndependentChartVisit : IDisposable
    {
        bool Tick();
        bool Draw();
        void OnFocusLost();
        int CancelPointer() => 0;
    }
}
