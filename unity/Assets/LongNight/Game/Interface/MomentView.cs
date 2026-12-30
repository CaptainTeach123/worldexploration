#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>The two moments that stop everything: a trophy, and the end.</summary>
    public sealed class MomentView
    {
        private readonly VisualElement _trophy, _death, _deathBody;
        private readonly Icon _beast = new Icon("hound", 190);
        private readonly Label _over = Ui.Text("", "moment-over italic"), _name = Ui.Text("", "moment-name fell"), _history = Ui.Text("", "moment-history"), _effect = Ui.Text("", "moment-effect"), _deathNote = Ui.Text("", "note centre");
        private readonly Button _take;
        private readonly List<Button> _again = new List<Button>();
        private Action? _taken;
        private readonly Func<PlayAction, string> _keyName;

        public MomentView(VisualElement parent, Func<PlayAction, string> keyName)
        {
            _keyName = keyName;
            _take = Ui.Word("Take it with you", () => Take());
            _take.style.marginTop = 34;
            _trophy = new VisualElement().With("layer moment fades gone hidden").Put(_beast, _over, _name, Line(), _history, _effect, _take);
            _deathBody = Ui.Box("centre");
            _death = new VisualElement().With("layer death fades gone hidden").Put(_deathBody);
            _death.style.transitionDuration = new List<TimeValue> { new TimeValue(3.2f) };
            parent.Add(_trophy); parent.Add(_death);
        }

        private static VisualElement Line() { var r = new Rule(true); r.style.width = 720; r.style.alignSelf = Align.Center; return r; }

        public bool IsTrophyOpen => _taken != null;
        public bool IsDeathOpen { get; private set; }

        public void ShowTrophy(TrophyId id, int degree, Action taken)
        {
            Trophy t = Trophies.Get(id);
            _beast.Name = t.Beast.Name();
            _over.Say(degree > 1 ? $"{Species.Of(t.Beast).Name} has fallen again, and what you took from it goes deeper" : $"{Species.Of(t.Beast).Name} has fallen. Made for a {Callings.Get(t.Calling).Name.ToLowerInvariant()}, and for nobody else");
            _name.Say(t.Name); _history.Say(t.History); _effect.Say(degree > 1 ? t.Deeper : t.Effect);
            _taken = taken;
            _trophy.Show(true);
            _trophy.schedule.Execute(() => _trophy.Fade(true)).ExecuteLater(30);
            _take.schedule.Execute(() => _take.Focus()).ExecuteLater(900);
            Ui.Sound("trophy_gain");
        }

        /// <summary>Ends the moment. Also called by the key of interaction.</summary>
        public void Take()
        {
            Action? taken = _taken;
            if (taken == null) return;
            _taken = null;
            _take.Blur();
            _trophy.Fade(false);
            _trophy.schedule.Execute(() => { if (_taken == null) _trophy.Show(false); }).ExecuteLater(750);
            taken();
        }

        /// <summary>The end of a character, and the choice of the next.</summary>
        public void ShowDeath(DeathReport report, Action<CallingId> again, Action leave)
        {
            IsDeathOpen = true;
            _again.Clear();
            _deathBody.Clear();
            VisualElement lost = Ui.Box("centre");
            lost.style.maxWidth = 1200;
            string gone = report.Coin > 0 ? $"{report.Coin} coin" : "";
            foreach (OwnedTrophy t in report.Trophies) gone += (gone.Length > 0 ? ", " : "") + Trophies.Get(t.Id).Name;
            if (gone.Length > 0) lost.Add(Ui.Text("Gone with you: " + gone + ".", "epithet wrap"));
            // A death that teaches nothing is only bad luck. Whoever comes next knows what the last one died of.
            if (report.Killer is CreatureKind killer) lost.Add(Ui.Text(Words.WithKeys(Counsel.Of(killer).Weakness, _keyName), "italic wrap"));
            VisualElement row = Ui.Box("row");
            row.style.marginTop = 16;
            foreach (CallingId c in Names.Callings.All)
            {
                CallingId calling = c;
                Button b = Ui.Word("A " + Callings.Get(c).Name.ToLowerInvariant(), () => { foreach (Button q in _again) q.SetEnabled(false); again(calling); });
                b.style.marginLeft = b.style.marginRight = 26;
                _again.Add(b); row.Add(b);
            }
            _deathNote.Say("");
            _deathBody.Put(Ui.Text(report.Inscription, "epitaph fell"), Line(), Ui.Text(report.Account, "epithet"), lost,
                Ui.Text("The road goes on. Somebody else may walk it.", "italic"), row, Ui.Word("Let it rest", leave, "word-small dim"), _deathNote);
            _death.Show(true);
            _death.schedule.Execute(() => _death.Fade(true)).ExecuteLater(30);
            // Nobody should begin again by striking at a beast that has already killed them.
            _deathBody.SetEnabled(false);
            _deathBody.schedule.Execute(() => { _deathBody.SetEnabled(true); if (_again.Count > 0) _again[0].Focus(); }).ExecuteLater(2600);
        }

        public void DeathNote(string text) => _deathNote.Say(text);

        public void HideDeath()
        {
            if (!IsDeathOpen) return;
            IsDeathOpen = false;
            _death.Fade(false);
            _death.schedule.Execute(() => { if (!IsDeathOpen) _death.Show(false); }).ExecuteLater(3300);
        }
    }
}
