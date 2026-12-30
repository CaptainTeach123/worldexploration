using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.MapPreview
{
    /// <summary>
    /// The page of the pack as web pages, with what real characters carry on a real server. The tree of elements is written
    /// here once more after PackPage, PackBody and PackAbout. The words, the shelves and the style sheet are those of the game.
    /// </summary>
    internal sealed class PackPreview
    {
        private const string Bone = "rgb(230,220,198)", Ember = "rgb(224,144,74)";

        private sealed class Line : IClientLink
        {
            public SnapshotMessage Last;
            public bool IsOpen => true;
            public void Send(ServerMessage m) { if (m is SnapshotMessage s) Last = s; }
            public void Close() { }
        }

        private readonly StringBuilder _b = new StringBuilder();
        private readonly BeltPlaces _belt = new BeltPlaces();
        private SnapshotMessage _s;
        private string _chosen = "", _folder = "", _uss = "", _backdrop = "";
        private double _scale = 1, _width = 2560;
        private bool _pad, _coming, _placing;
        private string[] _near = Array.Empty<string>();
        private PackOrder _order;
        private double _health = 1;

        public static void Write(string folder, string backdrop)
        {
            Directory.CreateDirectory(folder);
            string uss = Path.GetFullPath(Path.Combine("..", "..", "Assets", "LongNight", "Game", "Interface", "Resources", "LongNight", "Interface", "Night.uss"));
            SnapshotMessage empty = Play(CallingId.Soldier, "Wat", strip: true), usual = Play(CallingId.Soldier, "Mara", "give bandage 2", "give salt 2", "give oil 2", "give berries 3", "give mushroom 2", "give rowan 1", "give wood 4", "give bell 1", "trophy hound");
            string[] all = Names.Items.All.Select(i => $"give {i.Name()} 999").Concat(new[] { "trophy hound", "trophy marrow", "trophy warden", "trophy voice" }).ToArray();
            SnapshotMessage full = Play(CallingId.Merchant, "Osric", all), professor = Play(CallingId.Professor, "Hedda", "give yarrow 3", "give broth 2", "food 14", "give salt 1");
            void Page(string file, SnapshotMessage s, string chosen, Action<PackPreview> more = null) { var p = new PackPreview { _s = s, _chosen = chosen, _folder = folder, _uss = uss, _backdrop = backdrop }; more?.Invoke(p); p.Page_(file); }
            Page("pack_empty.html", empty, "");
            Page("pack_usual.html", usual, "item-bandage", p => { p._health = 0.62; p._near = new[] { "Tobias" }; });
            Page("pack_compare.html", usual, "arm-crossbow", p => p._pad = true);
            Page("pack_full.html", full, "item-stew", p => { p._near = new[] { "Mara", "Tobias", "Hedda" }; });
            Page("pack_trophy.html", full, "trophy-warden_merchant");
            Page("pack_found.html", full, "item-wine", p => p._order = PackOrder.Name);
            Page("pack_professor.html", professor, "item-yarrow", p => p._health = 0.4);
            Page("pack_belt.html", usual, "item-berries", p => p._placing = true);
            Page("pack_coming.html", usual, "arm-sword", p => p._coming = true);
            Page("pack_large.html", full, "item-stew", p => { p._scale = 1.4; p._near = new[] { "Mara", "Tobias" }; });
            Page("pack_large_arms.html", full, "arm-knife", p => { p._scale = 1.4; });
            Page("pack_small.html", full, "item-stew", p => p._scale = 0.7);
            // The longest names that a button or a line has to bear, on a page with three trophies worn.
            SnapshotMessage three = Play(CallingId.Professor, "Hedda", "give wood 1", "trophy saint", "trophy hound", "trophy voice", "trophy marrow");
            foreach (double scale in new[] { 1.0, 1.4 }) Page($"pack_three_{scale * 10:0}.html", three, "trophy-saint_professor", p => p._scale = scale);
            Page("pack_well.html", usual, "item-bandage", p => p._near = new[] { "Bartholomew of the Mill" });
            foreach (double scale in new[] { 1.0, 1.4 }) Page($"pack_square_{scale * 10:0}.html", full, "item-stew", p => { p._scale = scale; p._width = 1920; p._near = new[] { "Mara" }; });
            Page("pack_wide.html", usual, "item-salt", p => p._width = 3440);
            new PackPreview { _s = usual, _folder = folder, _uss = uss, _backdrop = backdrop.Replace("town_2560x1440", "n0_street") }.Hint("hud_hint.html");
        }

        /// <summary>Somebody on a server of their own, with whatever the development commands give them.</summary>
        private static SnapshotMessage Play(CallingId who, string name, params string[] commands) => Play(who, name, false, commands);
        private static SnapshotMessage Play(CallingId who, string name, bool strip, params string[] commands)
        {
            var server = new GameServer(new WorldMap(), new GameServerOptions { Seed = 7, AllowDevCommands = true });
            var link = new Line();
            ClientConnection c = server.Connect(link);
            c.Receive(new JoinMessage(Protocol.Version, name, null, who));
            for (int i = 0; i < 8; i++) server.Tick();
            foreach (string command in commands)
            {
                string[] w = command.Split(' ');
                bool counts = w.Length > 1 && double.TryParse(w[^1], out _);
                c.Receive(new DevMessage(counts ? string.Join(" ", w[..^1]) : command, counts ? double.Parse(w[^1]) : 0));
            }
            for (int i = 0; i < 4; i++) server.Tick();
            var worn = link.Last.Self.Trophies.Take(Trophies.MostWorn).Select(t => t.Id).ToArray();
            if (worn.Length > 0) c.Receive(new WearMessage(worn));
            // An empty pack: everything is handed to somebody else.
            if (strip)
            {
                var other = new Line();
                ClientConnection d = server.Connect(other);
                d.Receive(new JoinMessage(Protocol.Version, "Taker", null, CallingId.Merchant));
                for (int i = 0; i < 8; i++) server.Tick();
                for (int k = 0; k < 40; k++) { foreach (KeyValuePair<ItemId, int> i in link.Last.Self.Pack) if (i.Value > 0) c.Receive(new GiveMessage(other.Last.Self.Id, i.Key)); for (int i = 0; i < 4; i++) server.Tick(); }
                d.Closed();
            }
            for (int i = 0; i < 4; i++) server.Tick();
            return link.Last;
        }

        private void Page_(string file)
        {
            double w = _width / _scale, h = 1440 / _scale;
            SelfState self = _s.Self;
            Calling calling = Callings.Get(self.Body.Calling);
            PackSheet sheet = PackSheet.Of(self, _belt, _order, _chosen);
            if (_coming)
            {
                PackThing sword = sheet.Find("arm-sword"), bow = sheet.Find("arm-crossbow");
                sword.IsOn = false; bow.IsOn = true;
                sword.Gear = new GearLook { Edge = 2, Harm = 1.24, Qualities = new[] { new GearQuality("lamp", "Burning", "Sets them alight. One that dies burning lights its neighbours."), new GearQuality("hound", "Swift", "Strikes again before others have finished.") } };
                bow.Gear = new GearLook { Edge = 1, Named = "The Long Toll" };
            }
            PackThing t = sheet.Find(_chosen) ?? sheet.First();
            if (t != null) _chosen = t.Key;
            // As USS has it: 8 of 100 on both sides.
            double content = w * 0.84;
            bool narrow = content < 1900, tight = content < 1480;
            double middle = content - (tight ? 270 + 410 + 38 : narrow ? 316 + 470 + 56 : 400 + 590 + 96);
            int columns = Math.Max(2, (int)Math.Floor((middle - 8) / (narrow ? 136 : 150)));

            _b.Append("<!DOCTYPE html><meta charset=utf-8><style>").Append(Page.Css(File.ReadAllText(_uss), "file:///" + Path.GetDirectoryName(_uss).Replace('\\', '/'))).Append(".pack-shelves,.pack-about-text{overflow:hidden;flex-basis:0}.pack-row-dots,.pack-row{flex-direction:row}.pack-kind,.pack-name,.pack-who,.pack-tale,.pack-effect,.pack-room,.pack-help,.pack-alone,.pack-calling,.pack-condition,.pack-vital-text,.t{display:block}</style><body style='width:" + _width + "px'>");
            if (_backdrop.Length > 0) _b.Append($"<img src='{_backdrop}' style='position:absolute;width:{_width}px;height:1440px'>");
            _b.Append($"<div class=root style='width:{Page.N(w)}px;height:{Page.N(h)}px;zoom:{Page.N(_scale)}'><div class='layer panel'><div class=panel-head><div class=grow><div class='panel-title fell'>Pack</div><div class=panel-tabs>");
            foreach ((string n, int i) in new[] { "Pack", "Errand", "Trophies", "Accounts", "Yourself" }.Select((n, i) => (n, i))) _b.Append($"<div class='word word-small {(i == 0 ? "word-chosen" : "")}'>{n}</div>");
            _b.Append($"</div></div><div class=pack-head><div class='word word-small'>{PackSheet.NameOf(_order)}</div>{Page.Svg("coin", 40, Bone)}<div class='pack-purse strong'>{self.Pack[ItemId.Coin]}</div></div></div>");
            _b.Append("<div style='height:22px'><svg width=100% height=22><path d='M0 11 H76 M104 11 H4000' stroke='rgba(168,156,132,.5)' stroke-width=1.4 /><path d='M82 11 L90 6 L98 11 L90 16Z' fill='rgb(224,144,74)'/></svg></div>");
            _b.Append($"<div class='pack-page {(narrow ? "pack-narrow" : "")} {(tight ? "pack-tight" : "")}'>");

            // Who carries it.
            string figure = "file:///" + Path.GetDirectoryName(_uss).Replace('\\', '/') + "/Figures/" + self.Body.Calling.Name() + ".png";
            _b.Append($"<div class=pack-body><div class='pack-who fell'>{_s.Party.First(m => m.Id == self.Id).Name}</div><div class='pack-calling italic'>{calling.Name}. {calling.Epithet}</div><div class=pack-figure style='background-image:url({figure})'></div>");
            Vital("heart", "rgb(176,66,50)", self.MaxHealth * _health, self.MaxHealth); Vital("belly", "rgb(143,138,76)", self.Food, 100); Vital("lamp", "rgb(230,162,87)", self.Oil, 100);
            if (self.MaxMana > 0) Vital("yarrow", "rgb(96,154,128)", self.Mana, self.MaxMana);
            _b.Append($"<div class=pack-condition>{PackWords.Condition(self)}</div><div class='pack-shelf-name fell'>Trophies worn</div><div class=row>");
            for (int i = 0; i < Trophies.MostWorn; i++) Slot(i < sheet[Shelf.Worn].Count ? sheet[Shelf.Worn][i] : null, "pack-worn", 62);
            _b.Append("</div></div>");

            // What is in it.
            _b.Append("<div class=pack-middle><div class=pack-shelves>");
            foreach (Shelf shelf in (Shelf[])Enum.GetValues(typeof(Shelf)))
            {
                if (shelf == Shelf.Worn) continue;
                List<PackThing> things = sheet[shelf].ToList();
                if (_coming && shelf == Shelf.Smith) things = new List<PackThing> { new PackThing("a", shelf, "bolt", "Coffin iron") { Item = ItemId.Bolt, Count = 4, Most = 12 }, new PackThing("b", shelf, "lamp", "Waking cinder") { Item = ItemId.Oil, Count = 2, Most = 12 } };
                if (!(things.Count > 0 || shelf == Shelf.Arms || shelf == Shelf.Goods || (_order == PackOrder.Kind && (shelf == Shelf.Night || shelf == Shelf.Food)))) continue;
                _b.Append($"<div class=pack-shelf><div class='pack-shelf-name fell'>{PackSheet.NameOf(shelf, _order)}</div><div class=pack-grid>");
                int wanted = Math.Max(1, (things.Count + columns - 1) / columns) * columns;
                for (int i = 0; i < wanted; i++) Slot(i < things.Count ? things[i] : null, "", 86);
                _b.Append("</div></div>");
            }
            _b.Append($"</div><div class=pack-belt-word>{(_placing ? "Where on the belt shall it go? What is there now changes places with it." : "On the belt")}</div><div class='pack-belt {(_placing ? "pack-belt-open" : "")}'>");
            for (int i = 0; i < Belt.Keys; i++) Slot(sheet.Find(PackSheet.KeyOf(_belt[i])) ?? new PackThing(PackSheet.KeyOf(_belt[i]), Shelf.Night, _belt[i].Name(), "") { Item = _belt[i], Count = 0, Most = 5, Belt = i }, "pack-place", 44);
            _b.Append("</div></div>");

            About(t, sheet, self);
            _b.Append("</div><div class=panel-foot><div class=word>Return</div></div></div></div>");
            File.WriteAllText(Path.Combine(_folder, file), _b.ToString());
        }

        /// <summary>The belt in play, with the key of the pack before it.</summary>
        private void Hint(string file)
        {
            _b.Append("<!DOCTYPE html><meta charset=utf-8><style>").Append(Page.Css(File.ReadAllText(_uss), "file:///" + Path.GetDirectoryName(_uss).Replace('\\', '/'))).Append("</style><body>");
            _b.Append($"<img src='{_backdrop}' style='position:absolute;width:2560px;height:1440px'><div class=root><div class=layer><div class=belt><div class='pack-hint backed'><div class='key craft-key'>I</div><div>Pack</div></div>");
            for (int i = 0; i < Belt.Keys; i++)
            {
                int n = _s.Self.Pack[_belt[i]];
                _b.Append($"<div class='slot {(n == 0 ? "slot-empty" : "")}'>{Page.Svg(_belt[i].Name(), 52, Bone)}<div class='slot-key strong'>{PackWords.KeyName(i)}</div><div class='slot-count strong'>{(n > 1 ? n.ToString() : "")}</div></div>");
            }
            _b.Append("</div></div></div>");
            File.WriteAllText(Path.Combine(_folder, file), _b.ToString());
        }

        private void Vital(string icon, string tone, double now, double most) =>
            _b.Append($"<div class=pack-vital>{Page.Svg(icon, 34, Bone)}<div class=pack-vital-gauge><div style='height:13px;background:rgba(5,5,4,.72)'><div style='height:13px;width:{Page.N(100 * now / most)}%;background:linear-gradient({tone} 50%,color-mix(in srgb,{tone} 54%,black) 50%)'></div></div></div><div class=pack-vital-text>{Math.Ceiling(now)} of {most}</div></div>");

        private void Slot(PackThing t, string classes, double icon)
        {
            string c = $"pack-slot {classes}" + (t == null ? " pack-slot-bare" : (t.IsOn ? " pack-slot-on" : "") + (t.Count == 0 ? " pack-slot-gone" : "") + (t.Key == _chosen ? " pack-slot-chosen" : ""));
            _b.Append($"<div class='{c}'>");
            if (t != null)
            {
                _b.Append($"<div class=pack-icon>{Page.Svg(t.Icon, icon, t.Gear?.Named != null ? Ember : Bone)}</div>");
                if (t.Belt >= 0) _b.Append($"<div class='pack-key strong'>{PackWords.KeyName(t.Belt)}</div>");
                if (t.Most > 1) _b.Append($"<div class='pack-count strong {(t.IsFull ? "ember" : "")}'>{(t.Count == 0 ? "" : t.Count.ToString())}</div><div class=pack-load><div class=pack-load-fill style='width:{100 * t.Count / t.Most}%'></div></div>");
                if (t.Gear?.Edge > 0) _b.Append("<div class=pack-notches>" + string.Concat(Enumerable.Repeat("<div class=pack-notch></div>", t.Gear.Edge)) + "</div>");
            }
            _b.Append("</div>");
        }

        private static string Keys(string text) => Words.WithKeys(text, a => a == PlayAction.Interact ? "E" : a == PlayAction.Pack ? "I" : a == PlayAction.BeltUse ? "X" : a == PlayAction.Rite ? "T" : a.ToString());

        private void About(PackThing t, PackSheet sheet, SelfState self)
        {
            CallingId who = self.Body.Calling;
            _b.Append("<div class=pack-right><div class=pack-about>");
            if (t == null) { _b.Append("<div class='pack-tale italic'>Your pack is empty. The road will fill it, and so will the shops round the square.</div></div></div>"); return; }
            _b.Append($"<div class=pack-about-head><div class=pack-picture>{Page.Svg(t.Icon, 148, t.Gear?.Named != null ? Ember : Bone).Replace("width=148 height=148", "width=84% height=84%")}</div><div class=pack-title><div class=pack-kind>{PackWords.Kind(t)}</div><div class='pack-name fell'>{t.Gear?.Named ?? t.Name}</div></div></div>");
            _b.Append($"<div class=pack-about-text><div class='pack-tale italic'>{PackWords.Tale(t)}</div>");
            if (t.Gear != null)
            {
                _b.Append($"<div class=pack-edge>{PackWords.Edge(t.Gear.Edge)}.</div>");
                foreach (GearQuality q in t.Gear.Qualities) _b.Append($"<div class=pack-quality>{Page.Svg(q.Icon, 44, Ember)}<div class=pack-quality-text><div class='ember fell'>{q.Name}</div><div class=t>{q.Text}</div></div></div>");
            }
            if (t.Weapon is WeaponId weapon)
            {
                PackThing hand = sheet.InHand();
                bool isOther = hand != null && hand.Key != t.Key;
                int[] mine = Arsenal.Dots(Weapons.Get(weapon), t.Gear?.Harm ?? 1), other = isOther ? Arsenal.Dots(Weapons.Get(hand.Weapon.Value), hand.Gear?.Harm ?? 1) : null;
                _b.Append("<div class=pack-compare>");
                if (isOther) _b.Append("<div class=pack-row><div class=pack-row-name></div><div class=pack-row-dots>This</div><div class='pack-row-dots dim'>In your hand</div></div>");
                for (int i = 0; i < mine.Length; i++)
                {
                    int better = other == null ? 0 : mine[i] - other[i];
                    _b.Append($"<div class=pack-row><div class=pack-row-name>{Arsenal.Rows[i]}</div><div class='pack-row-dots row'>");
                    for (int k = 0; k < Arsenal.Most; k++) _b.Append($"<div class='pack-dot{(k < mine[i] ? better > 0 && k >= mine[i] - better ? " pack-dot-more" : " pack-dot-full" : "")}'></div>");
                    _b.Append("</div>");
                    if (other != null) { _b.Append("<div class='pack-row-dots row'>"); for (int k = 0; k < Arsenal.Most; k++) _b.Append($"<div class='pack-dot{(k < other[i] ? " pack-dot-dim" : "")}'></div>"); _b.Append("</div>"); }
                    _b.Append("</div>");
                }
                _b.Append("</div>");
            }
            foreach (string line in PackWords.Effects(t, who, Pace.Default, self.Worn)) _b.Append($"<div class=pack-effect>{Keys(line)}</div>");
            _b.Append($"<div class=pack-room>{PackWords.Room(t)}</div></div><div class=pack-acts>");
            var deeds = new List<PackDeed>();
            // Only the server may write these, so the preview has to go behind its back.
            typeof(SelfState).GetProperty("Health").SetValue(self, self.MaxHealth * _health);
            PartyMember Friend(string name, int id) => (PartyMember)typeof(PartyMember).GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)[0].Invoke(new object[] { id, name, CallingId.Cook, 100.0, 0, 0, false });
            string alone = PackDeeds.List(t, self, _near.Select((n, i) => Friend(n, i + 2)).ToList(), _near.Length > 0, Pace.Default, deeds);
            for (int i = 0; i < deeds.Count; i++) _b.Append($"<div class='word pack-act' style='{(deeds[i].IsReady ? "" : "color:rgb(119,109,91)")}'>{(i == 0 && deeds[i].IsQuick ? $"<div class='key craft-key' style='{(deeds[i].IsReady ? "" : "opacity:.4")}'>{(_pad ? "X" : "E")}</div>" : "")}<div class='pack-act-text t'>{deeds[i].Text}</div></div>");
            _b.Append($"</div><div class=pack-alone>{alone}</div></div><div class=pack-help>{Keys(PackWords.Help(_pad))}</div></div>");
        }
    }
}
