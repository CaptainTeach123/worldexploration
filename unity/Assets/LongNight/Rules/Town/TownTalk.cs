#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What there is to talk about in town at this moment.</summary>
    internal struct TalkFacts
    {
        public Hour Hour;
        public Weather Weather;
        public CallingId Calling;
        /// <summary>Beasts that will not return, in the order in which they fell.</summary>
        public IReadOnlyCollection<CreatureKind> Slain;
        /// <summary>The last who died on the road, and days since then.</summary>
        public string? Dead;
        public CallingId DeadCalling;
        public int DeadDaysAgo;
        /// <summary>Nights that the player has lived through.</summary>
        public int Dawns;
    }

    /// <summary>
    /// What townsfolk say beyond their usual lines: news once, and then the hour, the weather and the calling of
    /// whoever asks. Every line has a name, <c>town_{subject}_{number}</c>, under which a recording may be made.
    /// </summary>
    public static class TownTalk
    {
        private static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            // --- News ---
            ["slain_hound"] = new[] { "They say the Hound is dead. My dog slept through the night. The first time since autumn.", "You killed the Hollow Hound? Then who was scratching at the gate this morning?", "I threw its bowl away. We had always put one out. You will think that foolish." },
            ["slain_marrow"] = new[] { "They have pulled up the nets at the bridge, and there was nothing in them. Nothing! I wept.", "The Widow is gone? She was somebody’s mother. Do not tell me if you know whose.", "The river sounds like a river again." },
            ["slain_warden"] = new[] { "The Warden fell, and the trees did not move for an hour. As if they were counting.", "You broke the old agreement, then. I hope somebody has read the new one.", "My grandmother would have struck you for it. And then she would have kissed you." },
            ["slain_voice"] = new[] { "Nobody called my name last night. I lay awake, listening for it. Is that not strange?", "The Voice is silent? Say something only you would know. Forgive me. One gets into the habit.", "Somebody laughed in the next street, and it was only somebody laughing." },
            ["slain_saint"] = new[] { "They will have to take his name off the altar. Or carve yours under it.", "You went up there and put out the candles of a saint. I do not know whether to bless you or bar my door.", "It snowed last night, and it fell downwards." },
            ["dead"] = new[] { "{0} is dead, on the road. I had only just learned the name.", "They have cut a stone for {0}. The mason does not ask how to spell them any more.", "You knew {0}? Then you will know what to do differently. That is all the dead are good for." },
            ["dead_own"] = new[] { "{0} did your work before you, and did it well. The road does not care for good work." },

            // --- The hour ---
            ["dawn"] = new[] { "Still here. That makes one more than the priest expected.", "Mind the cart. It is full, this morning.", "The bar is off the door. Now we find out who else has to be counted." },
            ["morning"] = new[] { "Buy early. By noon there is only what nobody wanted.", "If you mean to walk, walk now. The light is all you will get for nothing today.", "I heard the watch call the hours, so somebody lived to call them." },
            ["noon"] = new[] { "It is as bright now as it will be. I do not call that bright.", "Half the day gone, and nobody has screamed. We must not say so aloud.", "Eat something. You look like one of ours." },
            ["afternoon"] = new[] { "The shadows are longer than they should be. They are! I have a mark on the wall.", "Get the children in soon. I say it every day, and every day it is sooner.", "If you leave now, you will be in the trees when it gets dark. I only mention it." },
            ["dusk"] = new[] { "Not now. The bell!", "In, in. Are you mad? Look at the sky.", "The lamplighter is late. No, there he is. Oh, thank God.", "Go home. If you have none, stand under a lamp." },
            ["night"] = new[] { "If you knock, knock twice. It only ever knocks once.", "I am not here. You did not see me.", "Do you hear that? No. Neither do I. That is what I mean." },

            // --- Weather ---
            ["rain"] = new[] { "Rain puts out more than fires.", "It gets into the wood, and then you sit in the dark with wet wood. Buy another bundle.", "At least it washes the street. It needs it." },
            ["storm"] = new[] { "Nobody goes out in this. Nothing goes out in this. That is the good of it.", "My roof is in the next street. It was a good roof." },
            ["mist"] = new[] { "Count your steps in the mist. If you count more than you took, stand still.", "I saw my husband in the mist. I went in and shut the door. He has been dead since spring." },
            ["clear"] = new[] { "A clear sky. It will be cold, and you will see everything. I would rather not.", "Stars tonight. My father knew their names. Two are missing." },

            // --- Callings ---
            ["soldier"] = new[] { "You stood on that gate. I heard him too, that night. We all heard him. Nobody else had to hold the bar.", "Will you be going back on the wall? No. I would not either." },
            ["merchant"] = new[] { "Your wagons went out full of our bread. I hope it was a good contract.", "My sister drove your third wagon. I am not going to ask you anything. I only wanted you to know her name was Ilse." },
            ["farmer"] = new[] { "Low Aske? We used to buy our beans from Low Aske.", "They say you can tell what is safe to eat out there. Would you come and look at our cellar?" },
            ["professor"] = new[] { "There used to be a lamp in the window over the physic garden, all night. Our street is darker without your reading.", "You told my mother which mushrooms, and she lived to be ninety. She never did like them." },
            ["veteran"] = new[] { "You drilled my husband. He said you never once raised your voice. He said that was the worst of it.", "My boy wants a hook now, like yours. I told him what it costs. He asked me whether it hurts. Does it?" },
            ["cook"] = new[] { "Is it true that you are cooking on the road now? For them out there?", "I still dream of that mutton. Then I remember who else ate it." },

            // --- Whoever has lived for a while ---
            ["known"] = new[] { "You again! I had a coin on you. I bet against you, and I have never been so glad to pay.", "Most people we only meet once. Sit down, sit down.", "They have started to use your name to make the children eat." },
        };

        /// <summary>Every line with its name, for whoever records them.</summary>
        public static IEnumerable<KeyValuePair<string, string>> All
        {
            get { foreach (KeyValuePair<string, string[]> l in Lines) for (int i = 0; i < l.Value.Length; i++) yield return new KeyValuePair<string, string>($"town_{l.Key}_{i}", l.Value[i]); }
        }

        /// <summary>Those with work for the player, or something to sell, keep to their own words apart from news.</summary>
        private static bool IsTaciturn(PersonInfo who) => who.Id == "prior" || who.Id == "monk";

        /// <summary>
        /// Picks something to say instead of the usual line, or null. Each person tells a player each piece of news
        /// once. After that every second answer is about the hour, the weather or the player.
        /// </summary>
        /// <param name="heard">What the player has been told, by whom.</param>
        /// <param name="times">How often this player has spoken with them before.</param>
        internal static TownLine? Pick(PersonInfo who, in TalkFacts f, HashSet<string> heard, int times, int salt)
        {
            if (IsTaciturn(who)) return null;
            // Whatever they are for comes first: a commission, or a price.
            bool isBusy = who.Shop != null || who.Id == "warden_captain";
            if (isBusy && times == 0) return null;
            foreach (CreatureKind k in f.Slain) if (heard.Add($"{who.Id} slain {k}")) return Line("slain_" + k.Name(), salt);
            if (f.Dead != null && f.DeadDaysAgo <= 3 && heard.Add($"{who.Id} dead {f.Dead}"))
                return Line(f.DeadCalling == f.Calling && salt % 3 == 0 ? "dead_own" : "dead", salt, f.Dead);
            if (times % 2 == 0 && !(who.IsChild && f.Hour.Part == DayPart.Dusk)) return null;
            if (isBusy && times % 4 != 1) return null;
            if (who.IsChild) return null;
            int kind = (times / 2 + salt) % 4;
            string subject = OfHour(f.Hour);
            if (kind == 1) subject = OfWeather(f.Weather) ?? subject;
            else if (kind == 2 && f.Dawns >= 3) subject = "known";
            else if (kind >= 2) subject = f.Calling.Name();
            return Line(subject, salt + times);
        }

        private static string OfHour(Hour h)
        {
            switch (h.Part)
            {
                case DayPart.Dawn: return "dawn";
                case DayPart.Day: return h.Share < 0.33 ? "morning" : h.Share < 0.6 ? "noon" : "afternoon";
                case DayPart.Dusk: return "dusk";
                default: return "night";
            }
        }

        private static string? OfWeather(Weather w)
        {
            switch (w)
            {
                case Weather.Rain: return "rain";
                case Weather.Storm: return "storm";
                case Weather.Mist: return "mist";
                case Weather.Clear: return "clear";
                default: return null;
            }
        }

        private static TownLine Line(string subject, int salt, string? name = null)
        {
            string[] all = Lines[subject];
            int i = salt % all.Length;
            return new TownLine(name == null ? all[i] : string.Format(all[i], name), $"town_{subject}_{i}");
        }
    }
}
