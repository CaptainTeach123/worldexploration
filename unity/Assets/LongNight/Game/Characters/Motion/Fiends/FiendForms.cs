#nullable enable
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// How a demon looks. <b>This is the one place where its model comes in.</b> When Art/Characters holds a model by the
    /// name of the kind, or by one of the names in <see cref="Models"/>, and rigs.json its skeleton, that model is used as it
    /// is. Until then a body that exists stands in for it, blackened, in another size and with pale eyes.
    /// </summary>
    public sealed class FiendForm
    {
        /// <summary>Models of its own, taken in turn. The first name is that of the kind.</summary>
        public readonly string[] Models;
        /// <summary>Bodies that stand in, taken in turn, and their size.</summary>
        public readonly string[] StandIns;
        public readonly float Size;
        /// <summary>Of the light that is left of the picture, and the colour of it, as 0xRRGGBB of a screen.</summary>
        public readonly int Tint;
        /// <summary>Of its eyes, how strongly they shine, and how wide one is, in metres before the body is made larger or smaller.</summary>
        public readonly int Eyes;
        public readonly float Shine, EyeSize;

        private FiendForm(string[] models, string[] standIns, float size, int tint, int eyes, float shine, float eyeSize) { Models = models; StandIns = standIns; Size = size; Tint = tint; Eyes = eyes; Shine = shine; EyeSize = eyeSize; }

        /// <summary>
        /// Where the eyes of a body sit, from the joint of its head as it stands at rest: to the right, up and ahead. Measured
        /// on the meshes. The hound looks a little aside. A model of its own that is not named here has its eyes in its picture.
        /// </summary>
        private static readonly Dictionary<string, (Vector3 A, Vector3 B)> Sockets = new Dictionary<string, (Vector3, Vector3)>
        {
            ["hound"] = (new Vector3(0.13f, 0.017f, 0.113f), new Vector3(0, 0.017f, 0.143f)),
            ["townsman"] = (new Vector3(0.031f, 0.11f, 0.138f), new Vector3(-0.031f, 0.11f, 0.138f)), ["townswoman"] = (new Vector3(0.029f, 0.103f, 0.108f), new Vector3(-0.029f, 0.103f, 0.108f)),
            ["hunter"] = (new Vector3(0.031f, 0.116f, 0.104f), new Vector3(-0.031f, 0.116f, 0.104f)), ["voice"] = (new Vector3(0.034f, 0.147f, 0.128f), new Vector3(-0.034f, 0.147f, 0.128f)),
        };
        public static bool TryEyes(string body, out (Vector3 A, Vector3 B) eyes) => Sockets.TryGetValue(body, out eyes);

        private static readonly Dictionary<string, FiendForm> All = new Dictionary<string, FiendForm>
        {
            ["ribling"] = new FiendForm(new[] { "ribling" }, new[] { "hound" }, 0.42f, 0x3a3836, 0xd9e6ff, 26, 0.05f),
            // The road has taken all kinds of people.
            ["murmur"] = new FiendForm(new[] { "murmur", "murmur_her" }, new[] { "townsman", "townswoman", "hunter" }, 1.02f, 0x101116, 0xcfe0ff, 34, 0.022f),
            ["reeve"] = new FiendForm(new[] { "reeve" }, new[] { "voice" }, 1.05f, 0x24201d, 0xffe2b0, 30, 0.024f),
        };

        public static bool Is(string kind) => All.ContainsKey(kind);
        public static FiendForm Of(string kind) => All[kind];
        public static IEnumerable<string> Kinds => All.Keys;

        /// <summary>The skeleton that one of them has: its own when there is one, otherwise that of whoever stands in.</summary>
        /// <param name="look">Its appearance, as the rules send it.</param>
        public string Body(int look, System.Func<string, bool> exists, out bool isOwn)
        {
            look &= 0x7fffffff;
            int own = 0;
            foreach (string m in Models) if (exists(m)) own++;
            isOwn = own > 0;
            if (!isOwn) return StandIns[look % StandIns.Length];
            int n = look % own;
            foreach (string m in Models) if (exists(m) && n-- == 0) return m;
            return Models[0];
        }
    }
}
