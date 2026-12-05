using UnityEngine;

namespace CyanPreview.Editor
{
    // Editor-only proof; call on Unity's main thread with the pinned editor.
    static class CyanBodyGeneration
    {
        internal readonly struct Body
        {
            public readonly float HeadSize, Fatness, TailLength, TailFatness, TailColor;

            public Body(float headSize, float fatness, float tailLength, float tailFatness, float tailColor)
            {
                HeadSize = headSize;
                Fatness = fatness;
                TailLength = tailLength;
                TailFatness = tailFatness;
                TailColor = tailColor;
            }
        }

        internal static Body Generate(int seed)
        {
            var saved = Random.state;
            try
            {
                Random.InitState(seed);
                float headSize = Variation(.5f, .07f, .5f) * 2f;
                if (Random.value < .5f) headSize = 1f;
                float fatness = Variation(.5f, .12f, .5f) * 2f;
                float tailLength = Variation(.5f, .2f, .3f) * 2f;
                float tailFatness = Variation(.45f, .1f, .3f) * 2f;
                float tailColor = 0f;
                if (Random.value > .5f) tailColor = Random.value;
                return new Body(headSize, fatness, tailLength, tailFatness, tailColor);
            }
            finally { Random.state = saved; }
        }

        static float Variation(float center, float deviation, float curve)
        {
            // Preserve each float operation and the magnitude/sign draw order for bit parity.
            float offset = SCurve(Random.value * .5f, curve) * 2f * (Random.value < .5f ? 1f : -1f);
            return Mathf.Clamp(center + offset * deviation, 0f, 1f);
        }

        static float SCurve(float value, float curve)
        {
            value = value * 2f - 1f;
            if (value < 0f)
            {
                value = Mathf.Abs(1f + value);
                return curve * value / (curve - value + 1f) * .5f;
            }
            curve = -1f - curve;
            return .5f + curve * value / (curve - value + 1f) * .5f;
        }
    }
}
