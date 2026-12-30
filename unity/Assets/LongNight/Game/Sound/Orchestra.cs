#nullable enable
using System;
using LongNight.Contracts;
using UnityEngine;

namespace LongNight.Sound
{
    /// <summary>Plays what the <see cref="Score"/> orders, to the sample. Two decks of three tiers take turns.</summary>
    internal sealed class Orchestra
    {
        private sealed class Deck
        {
            public readonly AudioSource[] Tiers = new AudioSource[3];
            public readonly float[] Levels = new float[3], Gains = { 1, 1, 1 };
            public Piece Piece;
            public int Tier;
            public double From, FadeIn, Out = double.PositiveInfinity, FadeOut, TierAt;
        }

        private readonly Score _score = new Score(new System.Random());
        private readonly Deck[] _decks = { new Deck(), new Deck() };
        private readonly SoundLibrary _library;
        private readonly CueTable _table;
        private readonly Desk _desk;
        private readonly Action<string> _missing;
        private int _current;

        public Orchestra(Transform parent, SoundLibrary library, CueTable table, Desk desk, Action<string> missing)
        {
            _library = library; _table = table; _desk = desk; _missing = missing;
            foreach (Deck deck in _decks)
            {
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("Music");
                    go.transform.SetParent(parent, false);
                    AudioSource s = deck.Tiers[i] = go.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.spatialBlend = 0; s.priority = 0; s.bypassReverbZones = true; s.ignoreListenerPause = true;
                    s.outputAudioMixerGroup = desk.Group(Bus.Music);
                }
            }
            foreach (Piece p in Enum.GetValues(typeof(Piece))) foreach (AudioClip c in library.Takes(PieceInfo.Of(p).Name)) c.LoadAudioData();
        }

        public void Step(in MoodFacts mood, float dt)
        {
            double now = AudioSettings.dspTime;
            if (_score.Step(now, mood, out ScoreChange change)) Follow(change);
            foreach (Deck deck in _decks) Fade(deck, now, dt);
        }

        private void Follow(in ScoreChange c)
        {
            Deck playing = _decks[_current];
            if (c.SamePiece) { playing.Tier = c.Tier; playing.TierAt = c.At; return; }
            playing.Out = c.At; playing.FadeOut = c.FadeOut;
            if (c.Piece == Piece.None) return;

            PieceInfo info = PieceInfo.Of(c.Piece);
            AudioClip[] clips = _library.Takes(info.Name);
            _current = 1 - _current;
            Deck deck = _decks[_current];
            deck.Piece = c.Piece; deck.Tier = c.Tier; deck.TierAt = c.At; deck.From = c.At; deck.FadeIn = Math.Max(0.02, c.FadeIn); deck.Out = double.PositiveInfinity;
            if (clips.Length == 0) _missing(info.Name);
            for (int i = 0; i < 3; i++)
            {
                AudioSource s = deck.Tiers[i];
                s.Stop();
                s.clip = i < clips.Length && i < info.Tiers ? clips[i] : null;
                deck.Levels[i] = 0; s.volume = 0;
                if (s.clip == null) continue;
                deck.Gains[i] = _library.Gain(s.clip);
                s.loop = info.Loop;
                // All tiers run together from the same sample, so that one can take over from another at any bar.
                s.PlayScheduled(c.At);
            }
        }

        private void Fade(Deck deck, double now, float dt)
        {
            if (deck.Piece == Piece.None) return;
            double level = Math.Min(1, Math.Max(0, (now - deck.From) / deck.FadeIn));
            if (now > deck.Out) level *= Math.Max(0, 1 - (now - deck.Out) / Math.Max(0.02, deck.FadeOut));
            float loudness = _table.TryGet(PieceInfo.Of(deck.Piece).Name, out Cue cue) ? (float)cue.Level : 0.7f;
            for (int i = 0; i < 3; i++)
            {
                if (now >= deck.TierAt) deck.Levels[i] = Mathf.MoveTowards(deck.Levels[i], Heard(deck, i) ? 1 : 0, dt / (deck.From == deck.TierAt ? 0.02f : 0.5f));
                deck.Tiers[i].volume = (float)level * deck.Levels[i] * loudness * deck.Gains[i] * _desk.Gain(Bus.Music);
            }
            if (now <= deck.Out + deck.FadeOut) return;
            foreach (AudioSource s in deck.Tiers) { s.Stop(); s.clip = null; }
            deck.Piece = Piece.None;
        }

        /// <summary>A piece with fewer files than tiers plays the highest that it has.</summary>
        private static bool Heard(Deck deck, int tier)
        {
            int wanted = deck.Tier;
            while (wanted > 0 && deck.Tiers[wanted].clip == null) wanted--;
            return tier == wanted;
        }
    }
}
