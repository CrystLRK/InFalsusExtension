using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Applies authored group flight only at owned point submissions.</summary>
    internal static class GroupPointFlight
    {
        internal static Vector3 Apply(
            int group, Vector3 original, float landingZ, float depth)
        {
            if (depth == 0f ||
                !ChartExtState.TimingGroupAngles.TryGetValue(group, out var angles) ||
                (angles.AngleX == 0 && angles.AngleY == 0))
                return original;

            float ax = angles.AngleX / 10f * Mathf.Deg2Rad;
            float ay = angles.AngleY / 10f * Mathf.Deg2Rad;
            float depthAfterX = depth * Mathf.Cos(ax);
            return new Vector3(
                original.x - depthAfterX * Mathf.Sin(ay),
                original.y + depth * Mathf.Sin(ax),
                landingZ + depthAfterX * Mathf.Cos(ay));
        }
    }
}
