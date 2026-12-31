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
        /// <summary>Uses something that is carried, as from the belt.</summary>
        public Action<ItemId> Use = _ => { };
        public Pace Pace = Pace.Default;
        /// <summary>One for all characters of this player, like the keys.</summary>
        public BeltPlaces Belt { get; } = new BeltPlaces();
    }

    /// <summary>The leaves of the book. The first is the pack, which is a page of its own.</summary>
    internal static class Leaves
    {
        public static readonly string[] Names = { "Pack", "Errand", "Trophies", "Accounts", "Yourself" };

        public static VisualElement Row(Action<int> open, int chosen)
        {
            VisualElement row = Ui.Box("panel-tabs");
            for (int i = 0; i < Names.Length; i++)
            {
                int leaf = i;
                Button b = Ui.Word(Names[i], () => open(leaf), "word-small");
                b.EnableInClassList("word-chosen", i == chosen);
                row.Add(b);
            }
            return row;
        }
    }

    /// <summary>The journal: the errand, trophies, folklore and who the player is. A word at the top leads to the pack.</summary>
    internal sealed class JournalPage : Page
    {
        private static int s_tab = 1;

        private readonly PageContext _context;
        private readonly VisualElement _tabs;
        private readonly Action _pack;
        private string _shown = "";

        /// <param name="tab">Which leaf to open, or 0 for the last one.</param>
        public JournalPage(PageContext context, Action pack, int tab) : base("Journal")
        {
            _context = context; _pack = pack;
            if (tab > 0) s_tab = tab;
            _tabs = Leaves.Row(Open, s_tab);
            Head.Clear();
            Head.Put(Ui.Box("grow", Title, _tabs));
        }

        public override void Turn(int step) => Open((s_tab + step + Leaves.Names.Length) % Leaves.Names.Length);

        private void Open(int tab)
        {
            if (tab == 0) { _pack(); return; }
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
            for (int i = 0; i < _tabs.childCount; i++) _tabs[i].EnableInClassList("word-chosen", i == s_tab);
            Relist(() =>
            {
                Body.Clear();
                switch (s_tab)
                {
                    case 1: Errand(s); break;
                    case 2: TrophiesOf(s.Self); break;
                    case 3: Accounts(); break;
                    default: Yourself(s); break;
                }
            });
        }

        /// <summary>Everything that the open tab depends on.</summary>
        private string KeyOf(SnapshotMessage s)
        {
            SelfState self = s.Self;
            string key = s_tab + "/" + s.Quest.Stage + (s.Quest.Target is GroundPoint to ? Words.Way(to, self.Body.X, self.Body.Z) : "") + "/" + _context.Lessons().Count + "/" + (int)self.Mana + "/" + s.Party.Count + "/";
            foreach (OwnedTrophy t in self.Trophies) key += "t" + (int)t.Id + t.Degree;
            foreach (TrophyId t in self.Worn) key += "w" + (int)t;
            return key;
        }

        private void Errand(SnapshotMessage s)
        {
            QuestState now = s.Quest;
            VisualElement left = Ui.Box("column", Ui.Text(now.Title, "heading fell"), Ui.Text(now.Text, "tale-text"));
            if (now.Target is GroundPoint to) left.Add(Ui.Text(Words.Way(to, s.Self.Body.X, s.Self.Body.Z), "epithet"));
            Button pack = Ui.Word($"Look into your pack ({_context.KeyName(PlayAction.Pack)})", _pack, "word-small");
            pack.name = "to-pack"; pack.style.alignSelf = Align.FlexStart; pack.style.marginTop = 22;
            left.Add(pack);
            VisualElement right = Ui.Box("column", Ui.Text("The way so far", "heading fell"));
            if (now.Stage == 0) right.Add(Ui.Text("It has not begun.", "epithet italic"));
            for (int i = 0; i < now.Stage; i++) right.Add(Ui.Box("lore", Ui.Text(Expedition.Get(i).Title, "ember"), Ui.Text(Expedition.Get(i).Text, "line-blurb")));
            Body.Add(Ui.Box("columns", left, right));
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
