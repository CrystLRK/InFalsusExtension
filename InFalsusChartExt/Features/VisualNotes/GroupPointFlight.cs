using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Authored flight in the local track frame of owned visuals.</summary>
    internal static class GroupPointFlight
    {
        internal static Vector3 Apply(
            int group, Vector3 original, float landingZ, float depth)
        {
            if (depth == 0f || !TryGetAxis(group, out Vector3 axis))
                return original;

            return Apply(original, landingZ, depth, axis);
        }

        internal static Vector3 Apply(Vector3 original, float landingZ, float depth, Vector3 axis)
        {
            if (depth == 0f)
                return original;
            return new Vector3(
                original.x + axis.x * depth,
                original.y + axis.y * depth,
                landingZ + axis.z * depth);
        }

        internal static bool TryGetAxis(int group, out Vector3 axis)
        {
            axis = default;
            if (!ChartExtState.TimingGroupAngles.TryGetValue(group, out var angles) ||
                (angles.AngleX == 0 && angles.AngleY == 0))
                return false;

            float ax = angles.AngleX / 10f * Mathf.Deg2Rad;
            float ay = angles.AngleY / 10f * Mathf.Deg2Rad;
            float cosX = Mathf.Cos(ax);
            axis = new Vector3(
                -cosX * Mathf.Sin(ay),
                Mathf.Sin(ax),
                cosX * Mathf.Cos(ay));
            return true;
        }
    }
}
