#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>Everything that the interface shows while playing, for one frame.</summary>
    public struct HudFrame
    {
        public SnapshotMessage snapshot;
        public DayCycle cycle;
        /// <summary>Predicted, so that it answers at once.</summary>
        public double stamina;
        public string? prompt;
        /// <summary>Something to read where nothing can be done, such as the sign of a shop. Shown while there is no prompt.</summary>
        public string? sign;
        /// <summary>The place on the belt that a gamepad would use.</summary>
        public int belt;
        public bool gamepad;
        /// <summary>Null when no beast is fighting the company.</summary>
        public string? boss;
        public float bossHealth;
        /// <summary>What the player should know about the beast now, such as that it is laid bare.</summary>
        public string bossWord;
        /// <summary>Where beasts are, for those who can read their tracks: places on the screen, from -1 to 1.</summary>
        public IReadOnlyList<Vector2>? tracks;
        /// <summary>Whom the spell of a Professor would go to, and null when it would go to herself.</summary>
        public string? patient;
        public int patientId;
        /// <summary>That companion has a wound that a spell can close.</summary>
        public bool canMendPatient;
        /// <summary>Seconds for which the next thrust still answers a parry, predicted, and whether a hook would find somebody now.</summary>
        public double riposte;
        public bool hasQuarry;
        /// <summary>A pack wants the player.</summary>
        public bool chosen;
        public float dt;
    }

    /// <summary>What is on the screen while playing. It shows what is needed at the moment and otherwise keeps out of the way.</summary>
    public sealed class HudView
    {
        private readonly VisualElement _root;
        private readonly Gauge _health = new Gauge(new Color32(176, 66, 50, 255), 17, 4), _breath = new Gauge(new Color32(167, 162, 127, 255), 9), _bossHealth = new Gauge(new Color32(176, 66, 50, 255), 13, 3),
            // A notch for each spell.
            _mana = new Gauge(Strength, 11, (int)(Healing.ManaMax / Healing.SpellCost));
        private static readonly Color Strength = new Color32(96, 154, 128, 255), Dark = new Color32(104, 78, 142, 255);
        private readonly Ring _food = new Ring("belly", new Color32(143, 138, 76, 255), 58), _oil = new Ring("lamp", new Color32(230, 162, 87, 255), 58);
        private readonly MoonDial _dial = new MoonDial();
        private readonly Icon _arm = new Icon("sword", 46);
        private readonly Label _armName = Ui.Text("", "arms-name"), _purse = Ui.Text("", "purse"), _dialText = Ui.Text("", "dial-text backed"), _promptText = Ui.Text("", "backed"), _promptKey = Ui.Text("E", "key"),
            _sayName = Ui.Text("", "say-name fell-italic backed"), _sayText = Ui.Text("", "say-text backed"), _questTitle = Ui.Text("", "quest-title fell"), _questText = Ui.Text("", "quest-text backed"),
            _bossName = Ui.Text("", "boss-name fell"), _bossWord = Ui.Text("", "boss-word italic"), _middle = Ui.Text("", "fell"), _omenText = Ui.Text("", "fell-italic backed"), _measure = Ui.Text("", "measure"), _state = Ui.Text("", "ember italic");
        private readonly Label _whisperText = Ui.Text("", "whisper-text fell-italic");
        private readonly Icon _eye = new Icon("eye", 46) { Tone = new Color(0.80f, 0.88f, 1, 0.8f) };
        private readonly VisualElement _whisper, _prompt, _say, _quest, _boss, _toasts, _party, _rites, _crafts, _manaBox, _belt, _omen, _pot;
        private readonly Label _packKey = Ui.Text("", "key craft-key");
        private readonly Gauge _potGauge = new Gauge(Ui.Ember, 8);
        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<(Label Label, float Until)> _notes = new List<(Label, float)>();
        private readonly List<Mate> _mates = new List<Mate>();
        private readonly List<Icon> _tracks = new List<Icon>();
        private readonly List<Label> _riteLabels = new List<Label>();
        private readonly Label[] _craftKeys = new Label[3], _craftTexts = new Label[3];
        private readonly Craft[] _craft = new Craft[3];
        private float _now, _sayUntil, _questUntil, _omenUntil;
        private int _stage = -1, _purseShown = -1, _armShown = -1, _ritesShown = -1;
        private Inventory? _pack;
        private bool _gamepad;
        private int _chosen = -1;

        private sealed class Slot
        {
            public VisualElement Root = null!;
            public Icon Icon = null!;
            public Label Count = null!, Key = null!;
        }

        private sealed class Mate
        {
            public VisualElement Root = null!;
            public Label Text = null!;
            public Gauge Health = null!;
            /// <summary>Shown while a pack wants them.</summary>
            public Icon Eye = null!;
        }

        public HudView(VisualElement parent, Func<PlayAction, string> keyName)
        {
            KeyName = keyName;
            _rites = Ui.Box("rites");
            _crafts = Ui.Box("crafts hidden");
            for (int i = 0; i < _craft.Length; i++) _crafts.Add(Ui.Box("craft backed", _craftKeys[i] = Ui.Text("", "key craft-key"), _craftTexts[i] = Ui.Text("")));
            _manaBox = Ui.Box("hidden", Spacer(7), _mana);
            VisualElement vitals = Ui.Box("vitals", _rites, _crafts, Ui.Box("arms backed", _arm, _armName, _purse, _state), _health, Spacer(7), _breath, _manaBox, Ui.Box("small-gauges", _food, _oil));
            _state.style.marginLeft = 22;
            _belt = Ui.Box("belt", Ui.Box("pack-hint backed", _packKey, Ui.Text("Pack")));
            for (int i = 0; i < Belt.Keys; i++) AddSlot(i);
            _prompt = Ui.Box("prompt hidden", _promptKey, _promptText);
            _say = Ui.Box("say fades gone", _sayName, _sayText);
            _quest = Ui.Box("quest fades gone", _questTitle, Narrow(new Rule(true), 620), _questText);
            _bossHealth.style.width = 1080; _bossHealth.style.alignSelf = Align.Center;
            _boss = Ui.Box("boss fades gone", _bossName, _bossHealth, _bossWord);
            _toasts = Ui.Box("toasts");
            _party = Ui.Box("party");
            _omen = Ui.Box("omen fades gone", _omenText);
            _omen.style.transitionDuration = new List<TimeValue> { new TimeValue(1.6f) };
            _whisper = Ui.Box("whisper fades gone", _whisperText);
            _eye.AddToClassList("eye-chosen");
            _pot = Ui.Box("pot hidden", new Icon("stew", 54), _potGauge);
            _measure.Show(false);
            _root = Ui.Box("layer hidden", vitals, _belt, Ui.Box("dial", _dial, _dialText), _toasts, _party, _quest, _omen, _whisper, _eye, _boss, _say, _prompt, Ui.Box("middle", _middle), _pot, _measure);
            parent.Add(_root);
        }

        internal Func<PlayAction, string> KeyName { get; }
        /// <summary>The last words spoken or noted. An open panel shows them, because it covers the ordinary place.</summary>
        public string LastWord { get; private set; } = "";
        public bool IsSpeaking => _now < _sayUntil;

        public void Show(bool visible) => _root.Show(visible);
        /// <summary>For other parts that are only seen in play.</summary>
        internal VisualElement Layer => _root;

        private static VisualElement Spacer(float height) { VisualElement e = Ui.Box(""); e.style.height = height; return e; }
        private static VisualElement Narrow(VisualElement e, float width) { e.style.alignSelf = Align.Center; e.style.width = width; return e; }

        private void AddSlot(int i)
        {
            var slot = new Slot { Icon = new Icon(Belt.Order[i].Name(), 52), Count = Ui.Text("", "slot-count strong"), Key = Ui.Text(((i + 1) % 10).ToString(), "slot-key strong") };
            slot.Root = Ui.Box("slot slot-empty", slot.Icon, slot.Key, slot.Count);
            _slots.Add(slot); _belt.Add(slot.Root);
        }

        // --- News ---

        public void Say(string name, string text)
        {
            _sayName.Say(name); _sayText.Say(text);
            _sayUntil = _now + Words.ReadingTime(text);
            _say.Fade(true);
            LastWord = text;
        }

        public void Note(string text)
        {
            LastWord = text;
            for (int i = _notes.Count - 1; i >= 0; i--) if (_notes[i].Label.text == text) { _notes[i].Label.RemoveFromHierarchy(); _notes.RemoveAt(i); }
            Label l = Ui.Text(text, "toast backed");
            _toasts.Add(l);
            _notes.Add((l, _now + 6.5f));
            while (_notes.Count > 5) { _notes[0].Label.RemoveFromHierarchy(); _notes.RemoveAt(0); }
        }

        /// <summary>Advice for somebody who has never done this before. It takes the place of the errand and stays long enough to be read in a fight.</summary>
        public void Counsel(string title, string text)
        {
            text = Words.WithKeys(text, KeyName);
            _questTitle.Say(title); _questText.Say(text);
            _quest.Fade(true);
            _questUntil = _now + Words.ReadingTime(text) + 2;
            LastWord = text;
            Ui.Sound("quest");
        }

        /// <summary>A press was refused for want of breath. Without a sign the button would seem to be broken.</summary>
        public void Breathless() => _breathlessUntil = _now + 0.45f;
        private float _breathlessUntil;
        private static readonly Color Breath = new Color32(167, 162, 127, 255);

        /// <summary>A quiet line in the middle of the dark. Something is coming.</summary>
        public void Omen(string words)
        {
            LastWord = words;
            _omenText.Say(words); _omen.Fade(true);
            _omenUntil = _now + 5.5f;
        }

        /// <summary>What a shade says to the player: small, pale and a little crooked, where it comes from. Null takes it away.</summary>
        /// <param name="from">To the right and up on the screen, each from -1 to 1.</param>
        public void Whisper(string? words, Vector2 from)
        {
            _whisper.Fade(words != null);
            if (words == null) return;
            if (_whisperText.text != words) { _whisperText.Say(words); _whisperText.style.rotate = new Rotate(from.x >= 0 ? -4 : 5); LastWord = words; }
            _whisper.style.left = Length.Percent(50 + from.x * 27); _whisper.style.top = Length.Percent(46 - from.y * 25);
        }

        public void Measure(string? text) { _measure.Show(text != null); if (text != null) _measure.Say(text); }

        /// <summary>Forgets the last world.</summary>
        public void Reset()
        {
            _stage = _purseShown = _armShown = _ritesShown = _craftShown = -1; _pack = null; _sayUntil = _questUntil = _omenUntil = 0;
            foreach ((Label l, _) in _notes) l.RemoveFromHierarchy();
            _notes.Clear();
            _say.Fade(false); _whisper.Fade(false); _quest.Fade(false); _omen.Fade(false); _boss.Fade(false); _middle.Say("");
        }

        // --- Every frame ---

        public void Step(in HudFrame f)
        {
            _now += f.dt;
            SelfState self = f.snapshot.Self;
            _health.Set((float)Math.Min(1, self.Health / self.MaxHealth), (float)(self.Owed / self.MaxHealth), f.dt);
            _breath.Tone(_now < _breathlessUntil ? Ui.Blood : Breath);
            _breath.Set((float)(f.stamina / self.MaxStamina), 0, f.dt * 3);
            _food.Set((float)(self.Food / Hunger.Max), true, self.Food < Hunger.Weak, self.Sated > 0);
            _oil.Set((float)(self.Oil / Survival.LanternOilMax), self.LanternLit && !self.IsDim, self.LanternLit && (self.Oil < 12 || self.IsDim));
            StepArms(self);
            StepBelt(self, f);
            StepDial(f);
            StepQuest(f.snapshot.Quest);
            StepParty(f.snapshot, self, f.patientId);
            StepCrafts(self, f);
            StepRites(self);
            StepTracks(f.tracks);

            _prompt.Show((f.prompt ?? f.sign) != null && !IsSpeaking);
            _promptKey.Show(f.prompt != null);
            if (f.prompt == null && f.sign != null) _promptText.Say(f.sign);
            if (f.prompt != null) { _promptText.Say(f.prompt); _promptKey.Say(KeyName(PlayAction.Interact)); }
            if (_now > _sayUntil) _say.Fade(false);
            if (_now > _questUntil) _quest.Fade(false);
            if (_now > _omenUntil) _omen.Fade(false);
            for (int i = _notes.Count - 1; i >= 0; i--)
            {
                float left = _notes[i].Until - _now;
                if (left < 0.8f) _notes[i].Label.style.opacity = 0;
                if (left < 0) { _notes[i].Label.RemoveFromHierarchy(); _notes.RemoveAt(i); }
            }

            _eye.Show(f.chosen);
            _boss.Fade(f.boss != null);
            if (f.boss != null) { _bossName.Say(f.boss); _bossWord.Say(f.bossWord); _bossHealth.Set(f.bossHealth, 0, f.dt * 0.6f); }
            _pot.Show(self.Cooking != null);
            if (self.Cooking is double cooking) _potGauge.Set((float)cooking, 0, f.dt);
        }

        private void StepArms(SelfState self)
        {
            // Words are only made again when they would say something else.
            int arm = (int)self.Body.Weapon * 1000 + self.Pack[ItemId.Bolt], purse = self.Pack[ItemId.Coin] * 1000 + self.Pack[ItemId.Wood];
            if (arm != _armShown) { _armShown = arm; _arm.Name = self.Body.Weapon.Name(); _armName.Say(Words.Arms(self.Body.Weapon, self.Pack)); }
            if (purse != _purseShown)
            {
                _purseShown = purse;
                _purse.Say($"{self.Pack[ItemId.Coin]} coin   {self.Pack[ItemId.Wood]} wood");
            }
            _state.Say(self.IsUnderPact ? "Do not be touched" : self.IsSpared ? "Spared, once" : self.IsOverlooked ? "Overlooked" : "");
        }

        /// <summary>How the player has laid out the belt.</summary>
        internal BeltPlaces Places { get; set; } = new BeltPlaces();
        private int _laid;

        private void StepBelt(SelfState self, in HudFrame f)
        {
            // Keys may be changed at any time.
            if (f.gamepad != _gamepad || Time.frameCount % 60 == 0 || _packKey.text.Length == 0) _packKey.Say(KeyName(PlayAction.Pack));
            if (ReferenceEquals(self.Pack, _pack) && f.belt == _chosen && f.gamepad == _gamepad && Places.Version == _laid) return;
            _pack = self.Pack; _chosen = f.belt; _gamepad = f.gamepad; _laid = Places.Version;
            for (int i = 0; i < _slots.Count; i++)
            {
                Slot s = _slots[i];
                // The last place shows what a gamepad has chosen from beyond the ten.
                int at = i == Belt.Keys - 1 && f.gamepad && f.belt >= Belt.Keys ? f.belt : i;
                ItemId item = Places[at];
                int count = self.Pack[item];
                s.Icon.Name = item.Name();
                s.Count.Say(count > 1 ? count.ToString() : "");
                s.Key.Show(!f.gamepad);
                s.Root.EnableInClassList("slot-empty", count == 0);
                s.Root.EnableInClassList("slot-chosen", f.gamepad && at == f.belt);
            }
        }

        private void StepDial(in HudFrame f)
        {
            double length = f.cycle.Length;
            _dial.Set((float)f.snapshot.World.Time, (float)(f.cycle.Daylight / length), (float)((f.cycle.Daylight + f.cycle.Twilight) / length));
            // Written anew only every so often, since it speaks of minutes.
            if (Time.frameCount % 15 == 0 || _dialText.text.Length == 0) _dialText.Say(Words.Dial(f.snapshot.World.Time, f.cycle));
        }

        private void StepQuest(in QuestState quest)
        {
            if (quest.Stage == _stage) return;
            if (_stage >= 0) Ui.Sound("quest");
            _stage = quest.Stage;
            _questTitle.Say(quest.Title); _questText.Say(quest.Text);
            _quest.Fade(true);
            _questUntil = _now + 9;
        }

        private void StepParty(SnapshotMessage s, SelfState self, int patient)
        {
            int n = 0;
            bool hasHelp = false;
            for (int i = 0; i < s.Party.Count; i++)
            {
                PartyMember m = s.Party[i];
                if (m.Id == self.Id) continue;
                hasHelp |= !m.Down;
                if (n == _mates.Count)
                {
                    var mate = new Mate { Eye = new Icon("eye", 30) { Tone = new Color(0.80f, 0.88f, 1, 0.9f) }, Text = Ui.Text(""), Health = new Gauge(new Color32(176, 66, 50, 255), 7) };
                    mate.Health.style.width = 230; mate.Health.style.alignSelf = Align.FlexEnd;
                    mate.Root = Ui.Box("mate backed", Ui.Box("mate-name", mate.Eye, mate.Text), mate.Health);
                    _mates.Add(mate); _party.Add(mate.Root);
                }
                Mate q = _mates[n++];
                q.Root.Show(true);
                q.Text.EnableInClassList("ember", m.Id == patient);
                q.Eye.Show(m.Chosen);
                q.Health.Set((float)m.Health, 0, 0.1f);
                if (Time.frameCount % 12 == 0 || q.Text.text.Length == 0) q.Text.Say(Words.Mate(m, (int)Math.Round(GameMath.Distance(m.X, m.Z, self.Body.X, self.Body.Z) / 5) * 5));
            }
            for (; n < _mates.Count; n++) _mates[n].Root.Show(false);
            _middle.Say(self.Health > 0 ? "" : Words.Fallen(self, hasHelp));
        }

        /// <summary>A mark at the edge of the picture, on the side where something moves.</summary>
        private void StepTracks(IReadOnlyList<Vector2>? tracks)
        {
            int n = tracks?.Count ?? 0;
            for (int i = 0; i < n; i++)
            {
                if (i == _tracks.Count) { var icon = new Icon("hound", 58) { Tone = new Color(0.78f, 0.84f, 0.92f, 0.75f) }; icon.style.position = Position.Absolute; icon.style.marginLeft = icon.style.marginTop = -29; _tracks.Add(icon); _root.Add(icon); }
                _tracks[i].Show(true);
                _tracks[i].style.left = Length.Percent(50 + tracks![i].x * 44);
                _tracks[i].style.top = Length.Percent(50 - tracks[i].y * 40);
            }
            for (int i = n; i < _tracks.Count; i++) _tracks[i].Show(false);
        }

        /// <summary>What a Professor can do, with its keys and what it waits for, and her strength. Nobody else sees any of it.</summary>
        private void StepCrafts(SelfState self, in HudFrame f)
        {
            bool has = self.MaxMana > 0;
            _crafts.Show(has || self.HasHook); _manaBox.Show(has);
            if (self.HasHook) { StepHook(self, f); return; }
            if (!has) return;
            _mana.Tone(self.Aura == AuraKind.Shadow ? Dark : Strength);
            _mana.Set((float)(self.Mana / self.MaxMana), 0, f.dt * 2);
            int key = Words.CraftKey(self, f.patientId, f.canMendPatient) * 2 + (f.gamepad ? 1 : 0);
            // Keys may be changed at any time, so the words are made anew now and then.
            if (key == _craftShown && Time.frameCount % 60 != 0) return;
            _craftShown = key;
            Words.Crafts(self, f.patient, f.canMendPatient, _craft);
            for (int i = 0; i < _craft.Length; i++)
            {
                _craftKeys[i].Say(KeyName(_craft[i].Action)); _craftTexts[i].Say(_craft[i].Text);
                _craftTexts[i].parent.EnableInClassList("craft-waits", !_craft[i].IsReady); _craftTexts[i].parent.Show(true);
            }
        }

        /// <summary>The same place for a Veteran: his hook with what it waits for, and the riposte for as long as it is open.</summary>
        private void StepHook(SelfState self, in HudFrame f)
        {
            int key = HookWords.Key(self, f.riposte, f.hasQuarry) * 2 + (f.gamepad ? 1 : 0);
            if (key == _craftShown && Time.frameCount % 60 != 0) return;
            _craftShown = key;
            HookWords.Crafts(self, f.riposte, f.hasQuarry, _craft);
            for (int i = 0; i < _craft.Length; i++)
            {
                VisualElement box = _craftTexts[i].parent;
                box.Show(_craft[i].Text.Length > 0);
                if (_craft[i].Text.Length == 0) continue;
                _craftKeys[i].Say(KeyName(_craft[i].Action)); _craftTexts[i].Say(_craft[i].Text);
                box.EnableInClassList("craft-waits", !_craft[i].IsReady); _craftTexts[i].EnableInClassList("ember", i > 0);
            }
        }
        private int _craftShown = -1;

        private void StepRites(SelfState self)
        {
            int key = self.Rites.Count;
            for (int i = 0; i < self.Rites.Count; i++) key = unchecked(key * 397 + (int)self.Rites[i].Id * 1000 + self.Rites[i].Left);
            if (key == _ritesShown) return;
            _ritesShown = key;
            for (int i = 0; i < self.Rites.Count; i++)
            {
                if (i == _riteLabels.Count) { Label l = Ui.Text(""); _riteLabels.Add(l); _rites.Add(Ui.Box("rite backed", l)); }
                RiteState r = self.Rites[i];
                Trophy t = Trophies.Get(r.Id);
                Label label = _riteLabels[i];
                label.parent.Show(true);
                label.EnableInClassList("dim", r.Left > 0);
                label.Say(r.Left > 0 ? $"{t.Name}, {r.Left}" : i == 0 || self.Rites[0].Left > 0 ? $"{KeyName(PlayAction.Rite)}   {t.Call}" : t.Call ?? t.Name);
            }
            for (int i = self.Rites.Count; i < _riteLabels.Count; i++) _riteLabels[i].parent.Show(false);
        }
    }
}
