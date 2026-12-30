#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>What the pages of the interface may know and ask.</summary>
    public sealed class PageContext
    {
        public Func<SnapshotMessage?> Snapshot = () => null;
        public Func<IReadOnlyList<Lesson>> Lessons = Array.Empty<Lesson>;
        /// <summary>Sends a wish to the server.</summary>
        public Action<ClientMessage> Ask = _ => { };
        /// <summary>Whether a lit fire is close enough to cook on.</summary>
        public Func<bool> AtFire = () => false;
        /// <summary>Companions near enough to be given something.</summary>
        public Func<IReadOnlyList<PartyMember>> Near = Array.Empty<PartyMember>;
        /// <summary>What is written on the key of an action.</summary>
        public Func<PlayAction, string> KeyName = a => a.ToString();
    }

    /// <summary>The journal: the task, the pack, arms, trophies, folklore and who the player is.</summary>
    internal sealed class JournalPage : Page
    {
        private static readonly string[] Tabs = { "Pack", "Trophies", "Accounts", "Yourself" };
        private static int s_tab;

        private readonly PageContext _context;
        private readonly Button[] _tabs;
        private readonly Action _close;
        private string _shown = "";

        public JournalPage(PageContext context, Action close) : base("Journal")
        {
            _context = context; _close = close;
            _tabs = Tabs.Select((t, i) => Ui.Word(t, () => Open(i), "word-small")).ToArray();
            VisualElement row = Ui.Box("panel-tabs").Put(_tabs);
            Head.Clear();
            Head.Put(Ui.Box("grow", Title, row));
        }

        public override void Turn(int step) => Open((s_tab + step + Tabs.Length) % Tabs.Length);

        private void Open(int tab)
        {
            s_tab = tab; _shown = "";
            Ui.Sound("ui_page");
            Refresh();
            Body.verticalScroller.value = 0;
            Ui.FocusFirst(Body);
        }

        public override void Refresh()
        {
            SnapshotMessage? s = _context.Snapshot();
            if (s == null) return;
            string key = KeyOf(s);
            if (key == _shown) return;
            _shown = key;
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].EnableInClassList("word-chosen", i == s_tab);
            Relist(() =>
            {
                Body.Clear();
                switch (s_tab)
                {
                    case 0: Pack(s); break;
                    case 1: TrophiesOf(s.Self); break;
                    case 2: Accounts(); break;
                    default: Yourself(s); break;
                }
            });
        }

        /// <summary>Everything that the open tab depends on.</summary>
        private string KeyOf(SnapshotMessage s)
        {
            SelfState self = s.Self;
            string key = s_tab + "/" + (int)Math.Ceiling(self.Health) + "/" + (int)Math.Ceiling(self.Food) + "/" + (int)Math.Ceiling(self.Sated / 60.0) + "/" + self.Body.Weapon + "/" + s.Quest.Stage + (s.Quest.Target is GroundPoint to ? Words.Way(to, self.Body.X, self.Body.Z) : "") + "/" + _context.Lessons().Count + "/" + (int)self.Mana + "/";
            foreach (KeyValuePair<ItemId, int> i in self.Pack) key += i.Value + ",";
            foreach (OwnedTrophy t in self.Trophies) key += "t" + (int)t.Id + t.Degree;
            foreach (TrophyId t in self.Worn) key += "w" + (int)t;
            foreach (PartyMember m in _context.Near()) key += "n" + m.Id;
            return key;
        }

        private void Pack(SnapshotMessage s)
        {
            SelfState self = s.Self;
            VisualElement left = Ui.Box("column", Ui.Text(s.Quest.Title, "heading fell"), Ui.Text(s.Quest.Target is GroundPoint to ? $"{s.Quest.Text} {Words.Way(to, self.Body.X, self.Body.Z)}" : s.Quest.Text, "epithet"), Ui.Text("Pack", "heading fell"), Ui.Text(Words.State(self), "epithet"));
            IReadOnlyList<PartyMember> near = _context.Near();
            foreach (KeyValuePair<ItemId, int> i in self.Pack) if (i.Value > 0) left.Add(Carried(i.Key, i.Value, near, self.Body.Calling));

            VisualElement right = Ui.Box("column", Ui.Text("Arms", "heading fell"), Ui.Text("What is chosen here is taken in hand.", "epithet"));
            foreach (WeaponId w in self.Weapons)
            {
                WeaponId weapon = w;
                bool held = w == self.Body.Weapon;
                Button b = Ui.Line(w.Name(), Weapons.Get(w).Name + (held ? ", in hand" : ""), Weapons.Get(w).Blurb, "", () => { _context.Ask(new EquipMessage(weapon)); _close(); }, held ? "line-rare" : "");
                b.name = "arm-" + w;
                right.Add(b);
            }
            Body.Add(Ui.Box("columns", left, right));
        }

        private VisualElement Carried(ItemId item, int count, IReadOnlyList<PartyMember> near, CallingId calling)
        {
            ItemInfo info = Items.Get(item);
            VisualElement acts = Ui.Box("row");
            void Act(string text, Action f) { Button b = Ui.Word(text, f, "act"); b.name = item + text; acts.Add(b); }
            if (Belt.CanUse(item)) Act(Words.Use(item, calling), () => _context.Ask(new UseMessage(item)));
            foreach (PartyMember m in near)
            {
                int to = m.Id, n = Math.Min(Prices.Handful(item), count);
                Act($"Give {(n > 1 ? n + " " : "")}to {m.Name}", () => _context.Ask(new GiveMessage(to, item)));
            }
            return Ui.Box("line", new Icon(item.Name(), 50), Ui.Box("line-text", Ui.Text(count > 1 ? $"{info.Name}, {count}" : info.Name, "line-name"), Ui.Text(Words.Blurb(item, calling), "line-blurb")), acts);
        }

        private void TrophiesOf(SelfState self)
        {
            Body.Add(Ui.Text(self.Trophies.Count == 0
                ? "Nothing yet. Whoever stands against one of the five, and lives, takes something from it that nobody else could use."
                : $"Up to {Trophies.MostWorn} are worn at once. They are changed at rest, by a fire or inside walls, and are lost with whoever wears them.", "epithet"));
            foreach (OwnedTrophy owned in self.Trophies)
            {
                Trophy t = Trophies.Get(owned.Id);
                int slot = -1;
                for (int i = 0; i < self.Worn.Count; i++) if (self.Worn[i] == owned.Id) slot = i;
                TrophyId id = owned.Id;
                IReadOnlyList<TrophyId> worn = self.Worn;
                Button b = Ui.Line(t.Beast.Name(), t.Name + (owned.Degree > 1 ? ", deepened" : ""), t.History, slot >= 0 ? "Worn" : "", () => _context.Ask(new WearMessage(Words.Wear(worn, id))), slot >= 0 ? "line-rare" : "");
                b.name = "trophy-" + id;
                b.Q(className: "line-text").Add(Ui.Text(Words.Effect(t, owned.Degree), "wrap"));
                Body.Add(b);
            }
        }

        private void Accounts()
        {
            Body.Add(Ui.Text("Accounts are written down as they were told. Not all who told them were right.", "epithet"));
            IReadOnlyList<Lesson> known = _context.Lessons();
            VisualElement left = Ui.Box("column"), right = Ui.Box("column");
            int at = 0;
            foreach (LoreEntry e in Lore.Entries)
            {
                bool any = false;
                foreach (Lesson l in known) any |= l.Entry == e.Id;
                VisualElement page = Ui.Box("", Ui.Box("row", any ? new Icon(e.Id.Name(), 58) : null, Ui.Text(any ? e.Title : "Something unrecorded", "heading fell")), Ui.Text(any ? e.Epithet : "The page is ruled, and empty.", "epithet italic"));
                foreach (Lesson l in known) if (l.Entry == e.Id) page.Add(Ui.Box("lore", Ui.Text(e.Lines[l.Line].Text, "wrap"), Ui.Text(e.Lines[l.Line].Source, "lore-source italic")));
                (at++ % 2 == 0 ? left : right).Add(page);
            }
            Body.Add(Ui.Box("columns", left, right));
            Focusable(Body);
        }

        private void Yourself(SnapshotMessage s)
        {
            Calling c = Callings.Get(s.Self.Body.Calling);
            VisualElement left = Ui.Box("column", Ui.Text($"The {c.Name}", "heading fell"), Ui.Text(c.Epithet, "epithet italic"));
            foreach (string t in c.Story) left.Add(Ui.Text(t, "tale-text"));
            VisualElement right = Ui.Box("column", Ui.Text("What only you can do", "heading fell"));
            foreach (string t in c.Perks) right.Add(Ui.Text(t, "perk"));
            if (s.Self.MaxMana > 0)
            {
                right.Add(Ui.Text("Your craft", "heading fell")); right.Add(Ui.Text(Words.Strength(s.Self), "epithet"));
                foreach (string t in Words.CraftLines) right.Add(Ui.Text(Words.WithKeys(t, _context.KeyName), "perk"));
            }
            if (s.Self.HasHook)
            {
                right.Add(Ui.Text("Your craft", "heading fell"));
                foreach (string t in HookWords.Lines) right.Add(Ui.Text(Words.WithKeys(t, _context.KeyName), "perk"));
            }
            right.Add(Ui.Text("The company", "heading fell"));
            foreach (PartyMember m in s.Party) right.Add(Ui.Text(m.Id == s.Self.Id ? $"{m.Name}, {Callings.Get(m.Calling).Name.ToLowerInvariant()}, which is you" : Words.Mate(m, (int)GameMath.Distance(m.X, m.Z, s.Self.Body.X, s.Self.Body.Z)), "perk"));
            Body.Add(Ui.Box("columns", left, right));
            Focusable(Body);
        }

        /// <summary>A page that is only read must still scroll without a mouse.</summary>
        private static void Focusable(ScrollView body)
        {
            foreach (VisualElement column in body.Query(className: "column").ToList())
                foreach (VisualElement e in column.Children()) e.focusable = true;
        }
    }
}
