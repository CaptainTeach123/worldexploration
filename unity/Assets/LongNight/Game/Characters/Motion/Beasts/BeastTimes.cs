#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// How long each part of a movement lasts. The rules decide this for blows. Whoever starts the game hands the
    /// numbers over through <see cref="Source"/>, and the table here stands in when a name is unknown to them.
    /// </summary>
    public static class BeastTimes
    {
        /// <summary>Warning, landing and recovery of a move in seconds, or nothing when there is no such move.</summary>
        public static Func<string, Vector3?>? Source;

        private static readonly Dictionary<string, Vector3> Own = new Dictionary<string, Vector3>
        {
            ["hound_snap"] = T(0.75f, 0.14f, 0.95f), ["hound_worry"] = T(1.05f, 0.14f, 1.25f), ["hound_pounce"] = T(1.05f, 0.34f, 1.35f), ["hound_howl"] = T(1.7f, 0.2f, 1.5f), ["hound_course"] = T(1.15f, 0.6f, 0.7f), ["hound_hollow"] = T(1.6f, 0.6f, 1.7f),
            ["marrow_comb"] = T(1, 0.18f, 1.2f), ["marrow_back"] = T(1.35f, 0.18f, 1.3f), ["marrow_cast"] = T(1.25f, 0.22f, 0.6f), ["marrow_wring"] = T(1.1f, 0.18f, 1.6f), ["marrow_flood"] = T(1.8f, 0.5f, 1.9f), ["marrow_well"] = T(1.5f, 0.6f, 1.9f), ["marrow_undertow"] = T(2.1f, 0.22f, 2.1f),
            ["warden_slam"] = T(1.35f, 0.18f, 1.7f), ["warden_hold"] = T(2.25f, 0.18f, 1.9f), ["warden_sweep"] = T(1.2f, 0.2f, 1.35f), ["warden_roots"] = T(1.45f, 0.3f, 1.5f), ["warden_furrow"] = T(1.1f, 0.3f, 1.6f), ["warden_quake"] = T(1.65f, 0.5f, 1.9f), ["warden_reproach"] = T(1.9f, 0.8f, 2.2f),
            ["voice_rend"] = T(0.8f, 0.14f, 0.95f), ["voice_wait"] = T(1.3f, 0.14f, 1.2f), ["voice_cry"] = T(1.3f, 0.24f, 1.4f), ["voice_behind"] = T(1.25f, 0.18f, 1.35f), ["voice_choir"] = T(1.5f, 0.6f, 1.7f), ["voice_names"] = T(1.55f, 0.5f, 1), ["voice_again"] = T(1, 0.5f, 1.8f),
            ["saint_crook"] = T(1.05f, 0.16f, 1.2f), ["saint_antlers"] = T(1.2f, 0.18f, 1.4f), ["saint_candles"] = T(1.5f, 0.5f, 1.7f), ["saint_snow"] = T(1.7f, 0.5f, 1.7f), ["saint_judgement"] = T(3.2f, 0.25f, 2.4f), ["saint_procession"] = T(2, 0.22f, 0.8f), ["saint_kneel"] = T(1.35f, 0.2f, 2),
            ["slam"] = T(1.15f, 0.12f, 1.03f), ["rend"] = T(0.45f, 0.12f, 0.58f), ["bite"] = T(0.38f, 0.1f, 0.47f),
            // Movements that strike nobody. Their three parts are only a way to lay out the keys.
            ["turn"] = T(1.1f, 0.6f, 1.1f), ["reel"] = T(0.6f, 0.5f, 1.3f), ["thrown"] = T(0.45f, 0.35f, 0.7f), ["bared"] = T(0.6f, 2, 2), ["bow"] = T(1.4f, 6, 2), ["reveal"] = T(0.9f, 0.4f, 0.4f), ["vanish"] = T(0.8f, 0.1f, 0.1f), ["dead"] = T(0.9f, 0.8f, 1.6f),
            // Demons are quicker about it. The lengths of reel, stumble, thrown and burn are those of LongNight.Rules.Fiend.
            ["ribling_nip"] = T(0.75f, 0.1f, 1.1f), ["ribling_worry"] = T(0.85f, 0.1f, 1.2f), ["ribling_spring"] = T(0.95f, 0.22f, 1.45f), ["murmur_grasp"] = T(0.9f, 0.12f, 1.3f), ["murmur_whisper"] = T(1.25f, 0.12f, 1.1f), ["reeve_crook"] = T(1, 0.14f, 1.45f), ["reeve_part"] = T(1.35f, 0.2f, 1.5f),
            ["ribling/reel"] = T(0.18f, 0.1f, 0.22f), ["murmur/reel"] = T(0.12f, 0.12f, 0.26f), ["ribling/stumble"] = T(0.1f, 0.08f, 0.12f), ["murmur/stumble"] = T(0.07f, 0.08f, 0.15f), ["ribling/thrown"] = T(0.35f, 0.25f, 0.45f), ["ribling/burn"] = T(0.45f, 0.5f, 0.65f), ["murmur/burn"] = T(0.5f, 0.6f, 0.5f), ["reeve/burn"] = T(0.9f, 0.7f, 1),
            ["ribling/spent"] = T(1.1f, 1, 1), ["murmur/spent"] = T(1.7f, 1, 1), ["reeve/spent"] = T(2.2f, 1, 1),
            ["ribling/tilt"] = T(0.12f, 0.9f, 0.1f), ["ribling/press"] = T(0.5f, 0.5f, 0.5f), ["ribling/dead_1"] = T(0.35f, 0.3f, 0.4f), ["ribling/dead_2"] = T(0.32f, 0.35f, 0.4f), ["ribling/dead_3"] = T(1.5f, 0.6f, 0.5f), ["ribling/dead_4"] = T(0.55f, 0.35f, 0.4f), ["ribling/thrown_down"] = T(0.35f, 0.25f, 0.45f), ["ribling/dead_down_1"] = T(0.35f, 0.5f, 0.4f), ["ribling/dead_down_2"] = T(0.5f, 0.45f, 0.4f),
            ["murmur/idle"] = T(8, 1, 1), ["murmur/still"] = T(8, 1, 1), ["murmur/stare"] = T(8, 1, 1), ["murmur/tilt"] = T(8, 1, 1), ["murmur/press"] = T(1.3f, 1, 1), ["murmur/out"] = T(0.16f, 0.2f, 0.2f), ["murmur/in"] = T(0.3f, 0.1f, 0.1f),
            ["reeve/idle"] = T(5.5f, 1, 1), ["reeve/still"] = T(5.5f, 1, 1), ["reeve/stare"] = T(5.5f, 1, 1), ["reeve/tilt"] = T(5.5f, 1, 1), ["reeve/press"] = T(5.5f, 1, 1), ["reeve/reel"] = T(0.6f, 0.4f, 1), ["reeve/stumble"] = T(0.3f, 0.2f, 0.5f), ["reeve/dead_1"] = T(1.1f, 0.9f, 1.4f), ["reeve/dead_2"] = T(0.9f, 0.8f, 1.2f), ["reeve/dead"] = T(1.1f, 0.9f, 1.4f),
            ["idle"] = T(9, 1, 1), ["rooted"] = T(12, 1, 1), ["beckon"] = T(3.6f, 1, 1),
        };
        private static Vector3 T(float warn, float active, float recover) => new Vector3(warn, active, recover);

        /// <summary>Movements that go round and round. Their length is the warning alone.</summary>
        public static bool IsLoop(string act) => act == "idle" || act == "rooted" || act == "beckon" || act == "still" || act == "stare" || act == "tilt" || act == "press" || act == "spent";
        public static IEnumerable<string> Known => Own.Keys;
        /// <summary>The same act may take one kind longer than another.</summary>
        public static Vector3 Of(string kind, string act) => Own.TryGetValue(kind + "/" + act, out Vector3 t) ? t : Of(act);
        public static Vector3 Of(string act) => Source?.Invoke(act) ?? (Own.TryGetValue(act, out Vector3 t) ? t : T(0.8f, 0.2f, 1));
    }

    /// <summary>The movements of every beast that stands on two legs.</summary>
    public static class BeastActs
    {
        private static readonly Dictionary<string, Dictionary<string, Blow>> All = Build();
        private static readonly Dictionary<(string, string), Track> Tracks = new Dictionary<(string, string), Track>();

        private static Dictionary<string, Dictionary<string, Blow>> Build()
        {
            var all = new Dictionary<string, Dictionary<string, Blow>>();
            void One(string kind, Action<Dictionary<string, Blow>> add) { var d = new Dictionary<string, Blow>(); add(d); foreach (Blow b in d.Values) { b.Lasts = 2.45f; b.Settle = 0.07f; } all[kind] = d; }
            One("warden", WardenActs.Add); One("marrow", MarrowActs.Add); One("saint", SaintActs.Add); One("voice", VoiceActs.Add); One("murmur", MurmurActs.Add); One("reeve", ReeveActs.Add);
            return all;
        }

        public static bool Has(string kind, string act) => All.TryGetValue(kind, out Dictionary<string, Blow>? d) && d.ContainsKey(act);
        public static IEnumerable<string> ActsOf(string kind) => All[kind].Keys;

        public static Track? Of(string kind, string act)
        {
            if (!Has(kind, act)) return null;
            lock (Tracks)
            {
                if (Tracks.TryGetValue((kind, act), out Track? t)) return t;
                Vector3 v = BeastTimes.Of(kind, act); return Tracks[(kind, act)] = new Track(All[kind][act], v.X, v.Y, v.Z);
            }
        }

        /// <summary>Forgets every length, after <see cref="BeastTimes.Source"/> has changed.</summary>
        public static void Refresh() => Tracks.Clear();
    }
}
