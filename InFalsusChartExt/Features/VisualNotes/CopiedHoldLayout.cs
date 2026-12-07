using System;

namespace InFalsusChartExt
{
    // Complete geometry/UV state flow of current HoldNoteV2._cZ, verified
    // against RVA 0x5FC8A0 (609 instructions) and _bZ/_Zz initialization.
    // Only standalone extension-owned Hold instances use this copy.
    internal sealed class CopiedHoldLayout
    {
        internal struct Segment
        {
            internal float Position, Scale, Width;
            internal bool Enabled;
        }
        internal Segment Front, Middle, Back;
        internal readonly float FrontLength, MiddleLength, BackLength, RepeatMultiplier;
        internal float Repeat, ConsumedRepeat;
        internal bool Held;

        internal CopiedHoldLayout(float front, float middle, float back, float repeat)
        {
            if (!(front > 0) || !(middle > 0) || !(back > 0))
                throw new ArgumentException("Owned Hold segment dimensions are invalid");
            FrontLength = front; MiddleLength = middle; BackLength = back; RepeatMultiplier = repeat;
            Front = new Segment { Position = front, Scale = 1, Width = 1, Enabled = true };
            Middle = new Segment { Position = front, Scale = 1, Width = 1, Enabled = true };
            Back = new Segment { Position = front + middle, Scale = 1, Width = 1, Enabled = true };
        }
        internal void SetVisual(float totalLength, float repeatSpeed, float progress, bool held, int width)
        {
            Held = held;
            float middlePortion = Math.Clamp(MiddleLength, 0f, Math.Clamp(totalLength - FrontLength, 0f, totalLength));
            float backPortion = totalLength - FrontLength;
            float remaining = Math.Max(totalLength, FrontLength);
            float headPosition = remaining * progress;
            if (headPosition == 0f)
            {
                Front.Width = width; Front.Scale = 1; Front.Position = FrontLength;
                remaining -= FrontLength;
            }
            else if (headPosition < FrontLength)
            {
                float frontProgress = Math.Clamp(headPosition / FrontLength, 0f, 1f);
                Front.Width = width; Front.Scale = 1 - frontProgress;
                remaining -= frontProgress * FrontLength;
            }
            else { Front.Width = 0; Front.Scale = 0; }
            if (remaining <= 0)
            {
                Middle.Width = Back.Width = width; Middle.Scale = Back.Scale = 0;
                Middle.Enabled = Back.Enabled = false; return;
            }
            Middle.Enabled = true;
            if (headPosition <= FrontLength)
            {
                Middle.Width = width; Middle.Scale = middlePortion / MiddleLength; Middle.Position = FrontLength;
                remaining -= middlePortion;
            }
            else if (headPosition < FrontLength + middlePortion)
            {
                float middleProgress = Math.Clamp((headPosition - FrontLength) / middlePortion, 0f, 1f);
                Middle.Width = width; Middle.Scale = 1 - middleProgress; Middle.Position = FrontLength + middleProgress * middlePortion;
                // This apparently unusual front-length multiplication is in
                // the actual native sequence (0x5FCE03..0x5FCE6A).
                remaining -= middleProgress * FrontLength;
            }
            else { Middle.Width = 0; Middle.Scale = 0; }
            if (remaining <= 0)
            {
                Back.Width = 1; Back.Scale = 0; Back.Enabled = false; return;
            }
            Back.Enabled = true; backPortion -= middlePortion;
            float backScale = backPortion / BackLength;
            float textureRepeat = backScale * RepeatMultiplier * repeatSpeed;
            float backStart = middlePortion + FrontLength;
            if (headPosition <= backStart)
            {
                Back.Width = width; Back.Scale = backScale; Back.Position = backStart;
                Repeat = textureRepeat; ConsumedRepeat = 0; return;
            }
            if (progress >= 1f) { Back.Width = 0; Back.Scale = 0; return; }
            float backProgress = Math.Clamp((headPosition - backStart) / backPortion, 0f, 1f);
            Back.Width = width; Back.Scale = (1 - backProgress) * backScale; Back.Position = backStart + backProgress * backPortion;
            Repeat = textureRepeat; ConsumedRepeat = backProgress * textureRepeat;
        }
    }
}
