using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;
using static CyanPreview.ReferenceContext;

namespace CyanPreview.Editor
{
    static class CyanBodyGenerationChecks
    {
        static readonly string[] Fields = { "headSize", "fatness", "tailLength", "tailFatness", "tailColor" };

        internal static Dictionary<int, CyanBodyGeneration.Body> Independent()
        {
            RequireEditor();
            var saved = Random.state;
            try
            {
                Random.InitState(99);
                var expected = new Dictionary<int, CyanBodyGeneration.Body>();
                foreach (int seed in Seeds()) expected.Add(seed, Generate(seed));
                foreach (int seed in expected.Keys.Reverse())
                    Compare(expected[seed], Generate(seed), seed, "independent reverse");
                if (!expected.Values.Any(b => b.HeadSize == 1f) || !expected.Values.Any(b => b.HeadSize != 1f)
                    || !expected.Values.Any(b => b.TailColor == 0f) || !expected.Values.Any(b => b.TailColor > 0f))
                    throw new Exception("Cyan seed sweep missed a head-size or tail-color branch");
                Debug.Log("CYAN_BODY_WITHOUT_REFERENCE_CONTEXT_PASSED seeds=" + expected.Count);
                return expected;
            }
            finally { Random.state = saved; }
        }

        internal static void Reference(ReferenceContext context, Dictionary<int, CyanBodyGeneration.Body> expected)
        {
            RequireEditor();
            var saved = Random.state;
            try
            {
                Random.InitState(673);
                Debug.Log("CYAN_BODY_REFERENCE_BASELINE Unity=" + Application.unityVersion
                    + " game=" + context.Manifest.gameVersion + " assemblySha256=" + context.Manifest.assemblySha256);
                using (var pet = context.CreatePet("cyan"))
                {
                    var captured = new Dictionary<int, CyanBodyGeneration.Body>();
                    int[] seeds = expected.Keys.ToArray();
                    foreach (int seed in seeds)
                    {
                        var body = Capture(pet, seed.ToString(CultureInfo.InvariantCulture), seed);
                        Compare(body, expected[seed], seed, "reference parity");
                        captured.Add(seed, body);
                        Debug.Log("CYAN_BODY_RAW seed=" + seed + " " + Describe(body));
                    }
                    foreach (int seed in seeds.Reverse())
                    {
                        string input = "ID.7." + seed.ToString(CultureInfo.InvariantCulture);
                        Compare(captured[seed], Capture(pet, input, seed), seed, "reference reverse/full ID");
                        Compare(captured[seed], Generate(seed), seed, "independent interleaved reference");
                    }
                    foreach (int seed in seeds.Where((_, i) => i % 2 == 0).Concat(seeds.Where((_, i) => i % 2 != 0)))
                    {
                        string input = "ID.-2147483648." + seed.ToString(CultureInfo.InvariantCulture);
                        Compare(captured[seed], Capture(pet, input, seed), seed, "reference interleaved/spawner");
                    }
                    var beforeFailure = Random.state;
                    bool rejected = false;
                    try { pet.Generate("ID.1.2147483648"); }
                    catch (ArgumentException) { rejected = true; }
                    if (!rejected || !Random.state.Equals(beforeFailure))
                        throw new Exception("Cyan invalid ID rejection changed caller RNG");
                }
                Debug.Log("CYAN_BODY_BIT_PARITY_ORDER_ID_RNG_PASSED seeds=" + expected.Count + " orders=3 firstMismatch=none");
            }
            finally { Random.state = saved; }
        }

        static IEnumerable<int> Seeds()
        {
            var seeds = new List<int> { 0, 1, 2, 42, 999, -1, int.MaxValue, int.MinValue, 12345 };
            seeds.AddRange(Enumerable.Range(-128, 256));
            uint sweep = 0xC0FFEEu;
            for (int i = 0; i < 128; i++)
            {
                sweep = unchecked(sweep * 1664525u + 1013904223u);
                seeds.Add(unchecked((int)sweep));
            }
            return seeds.Distinct();
        }

        static CyanBodyGeneration.Body Generate(int seed)
        {
            // A different caller stream on each visit exposes accidental dependence on ambient RNG.
            _ = Random.value;
            var saved = Random.state;
            var body = CyanBodyGeneration.Generate(seed);
            if (!Random.state.Equals(saved)) throw new Exception("Independent cyan leaked RNG at seed=" + seed);
            return body;
        }

        static CyanBodyGeneration.Body Capture(ReferenceBridge pet, string input, int seed)
        {
            _ = Random.value;
            var saved = Random.state;
            if (!ReferenceBridge.TryParseId(input, out var spawner, out var parsed) || parsed != seed)
                throw new Exception("Cyan ID parser failed: " + input);
            pet.Generate(input);
            // Capture raw iVars immediately, before any later pose, draw or generation.
            var ivars = Get(pet.Graphics, "iVars");
            var body = new CyanBodyGeneration.Body((float)Get(ivars, "headSize"), (float)Get(ivars, "fatness"),
                (float)Get(ivars, "tailLength"), (float)Get(ivars, "tailFatness"), (float)Get(ivars, "tailColor"));
            if (!Random.state.Equals(saved)) throw new Exception("Reference cyan leaked RNG for " + input);
            if (pet.Identity != "ID." + spawner + "." + seed) throw new Exception("Cyan full identity lost: " + input);
            return body;
        }

        static float[] Values(CyanBodyGeneration.Body body) =>
            new[] { body.HeadSize, body.Fatness, body.TailLength, body.TailFatness, body.TailColor };

        static int Bits(float value) => BitConverter.ToInt32(BitConverter.GetBytes(value), 0);

        static void Compare(CyanBodyGeneration.Body expected, CyanBodyGeneration.Body actual, int seed, string stage)
        {
            float[] a = Values(expected), b = Values(actual);
            for (int i = 0; i < Fields.Length; i++)
                if (Bits(a[i]) != Bits(b[i]))
                    throw new Exception("CYAN_BODY_FIRST_MISMATCH seed=" + seed + " field=" + Fields[i] + " stage=" + stage
                        + " expected=" + Format(a[i]) + " actual=" + Format(b[i]));
        }

        static string Format(float value) => value.ToString("R", CultureInfo.InvariantCulture) + "[0x" + Bits(value).ToString("X8") + "]";
        static string Describe(CyanBodyGeneration.Body body) =>
            string.Join(" ", Values(body).Select((value, i) => Fields[i] + "=" + Format(value)));

        static void RequireEditor()
        {
            if (Application.unityVersion != "2020.3.45f1")
                throw new Exception("Cyan body parity requires Unity 2020.3.45f1; actual=" + Application.unityVersion);
        }
    }
}
