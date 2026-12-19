using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Changes the signed travel basis of an existing negative-speed Hold clone.</summary>
    internal sealed class OwnedHoldIntervalFlight
    {
        private readonly Transform _body, _segments;
        private readonly Vector3 _axis, _segmentsOrigin, _scale;
        private readonly Quaternion _outerRotation, _inverseInnerRotation;
        private Quaternion _lastRotation;
        private bool _applied;

        private OwnedHoldIntervalFlight(Transform body, Transform segments, Vector3 axis)
        {
            _body = body;
            _segments = segments;
            _axis = axis;
            _segmentsOrigin = body.localPosition + segments.localPosition;

            // The shear maps track (right, up, forward) to (right, up, axis).
            // The two existing parents represent it as rotation, scale, rotation.
            Vector3 horizontal = new Vector3(axis.x, axis.y, 0f);
            float horizontalLength = horizontal.magnitude;
            if (horizontalLength == 0f)
            {
                _outerRotation = _inverseInnerRotation = Quaternion.identity;
                _scale = new Vector3(1f, 1f, axis.z);
                return;
            }

            Vector3 across = horizontal / horizontalLength;
            Vector3 perpendicular = Vector3.Cross(Vector3.forward, across);
            Vector3 diagonal = across + axis;
            Vector3 outerForward = Vector3.Cross(diagonal, perpendicular);
            Vector3 innerForward = Vector3.forward - across;
            _outerRotation = Quaternion.LookRotation(outerForward, perpendicular);
            _inverseInnerRotation = Quaternion.Inverse(Quaternion.LookRotation(innerForward, perpendicular));
            float stretch = diagonal.magnitude * 0.7071067811865475f;
            _scale = new Vector3(stretch, 1f, axis.z / stretch);
        }

        internal static OwnedHoldIntervalFlight TryCreate(
            Il2Cppifapp.Game.Scenes.Game.HoldNoteV2 hold, Transform root, Vector3 axis)
        {
            Transform front = hold.frontTransform;
            Transform middle = hold.middleTransform;
            Transform back = hold.backTransform;
            if (front == null || middle == null || back == null ||
                front == middle || front == back || middle == back)
                return null;

            Transform segments = front.parent;
            if (!IsTranslation(segments) || middle.parent != segments || back.parent != segments)
                return null;
            Transform body = segments.parent;
            if (!IsTranslation(body) || body.parent != root || body.childCount != 1)
                return null;

            var left = hold.leftGuideObjects;
            var right = hold.rightGuideObjects;
            if (!OwnsGuides(left, segments, front, middle, back) ||
                !OwnsGuides(right, segments, front, middle, back) ||
                segments.childCount != 3 + left.Length + right.Length)
                return null;
            for (int i = 0; i < segments.childCount; i++)
            {
                Transform child = segments.GetChild(i);
                if (child != front && child != middle && child != back &&
                    !IsGuide(left, child) && !IsGuide(right, child))
                    return null;
            }

            var flight = new OwnedHoldIntervalFlight(body, segments, axis);
            // Guide references and activeSelf stay with the clone's original setting callback.
            // They translate with the interval root and keep their authored orientation.
            MoveGuides(left, root, segments, flight._segmentsOrigin);
            MoveGuides(right, root, segments, flight._segmentsOrigin);
            return flight;
        }

        internal Vector3 PlaceRoot(Vector3 position, float landingZ, float depth)
        {
            return GroupPointFlight.Apply(position, landingZ, depth, _axis);
        }

        internal void ApplyBody(Quaternion restRotation)
        {
            if (_applied && _lastRotation.Equals(restRotation))
                return;

            Quaternion inverseRest = Quaternion.Inverse(restRotation);
            // Change basis in the track frame, then return to the original Hold root frame.
            Vector3 origin = restRotation * _segmentsOrigin;
            origin += (_axis - Vector3.forward) * origin.z;
            _body.localPosition = inverseRest * origin;
            _body.localRotation = inverseRest * _outerRotation;
            _body.localScale = _scale;
            _segments.localPosition = Vector3.zero;
            _segments.localRotation = _inverseInnerRotation * restRotation;
            _lastRotation = restRotation;
            _applied = true;
        }

        private static bool IsTranslation(Transform node)
        {
            return node != null && node.gameObject.activeSelf &&
                node.localRotation.Equals(Quaternion.identity) && node.localScale.Equals(Vector3.one);
        }

        private static bool OwnsGuides(Il2CppReferenceArray<GameObject> guides, Transform segments,
            Transform front, Transform middle, Transform back)
        {
            if (guides == null)
                return false;
            for (int i = 0; i < guides.Length; i++)
            {
                Transform guide = guides[i]?.transform;
                if (guide == null || guide.parent != segments ||
                    guide == front || guide == middle || guide == back)
                    return false;
            }
            return true;
        }

        private static void MoveGuides(Il2CppReferenceArray<GameObject> guides, Transform root,
            Transform segments, Vector3 offset)
        {
            for (int i = 0; i < guides.Length; i++)
            {
                Transform guide = guides[i].transform;
                if (guide.parent != segments)
                    continue;
                Vector3 position = guide.localPosition + offset;
                guide.SetParent(root, false);
                guide.localPosition = position;
            }
        }

        private static bool IsGuide(Il2CppReferenceArray<GameObject> guides, Transform child)
        {
            for (int i = 0; i < guides.Length; i++)
                if (guides[i].transform == child)
                    return true;
            return false;
        }
    }
}
