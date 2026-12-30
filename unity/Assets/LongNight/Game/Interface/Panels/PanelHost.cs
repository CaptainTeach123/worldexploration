#nullable enable
using System;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>One full page over the game: title, a body that scrolls, and a foot with the way back and the last words.</summary>
    internal abstract class Page
    {
        protected Page(string title)
        {
            Title = Ui.Text(title, "panel-title fell");
            Body = Ui.Scroll().With("panel-body");
            Head = Ui.Box("panel-head", Title);
        }

        public Label Title { get; }
        public VisualElement Head { get; }
        public ScrollView Body { get; }
        /// <summary>What fills the page. A page that does not scroll puts something else in place of <see cref="Body"/>.</summary>
        public virtual VisualElement Content => Body;
        /// <summary>Extra words beside the return, such as the shoulder buttons of tabs.</summary>
        public virtual string Return => "Return";
        /// <summary>Whether the world stands still behind it when nobody else plays.</summary>
        public virtual bool Pauses => false;

        /// <summary>Called several times a second while it is open.</summary>
        public virtual void Refresh() { }
        /// <summary>The shoulder buttons or the next key of a tab.</summary>
        public virtual void Turn(int step) { }
        public virtual void Closed() { }
        /// <summary>Gives the focus to what the player will want first.</summary>
        public virtual void Focus() => Ui.FocusFirst(Content);

        /// <summary>Lists the body again without losing the place or the focus of whoever is reading.</summary>
        protected void Relist(Action draw)
        {
            float y = Body.verticalScroller.value;
            string? had = (Body.panel?.focusController?.focusedElement as VisualElement)?.name;
            draw();
            Body.schedule.Execute(() =>
            {
                Body.verticalScroller.value = y;
                if (string.IsNullOrEmpty(had)) return;
                VisualElement? again = Body.Q(had);
                if (again != null && again.enabledInHierarchy) again.Focus(); else Ui.FocusFirst(Body);
            });
        }
    }

    /// <summary>Shows one page at a time.</summary>
    internal sealed class PanelHost
    {
        private readonly VisualElement _root = new VisualElement().With("layer panel hidden");
        private readonly Label _word = Ui.Text("", "panel-word");
        private readonly Func<string> _lastWord;
        private string _wordAtOpen = "";
        private float _next;

        public PanelHost(VisualElement parent, Func<string> lastWord) { _lastWord = lastWord; parent.Add(_root); }

        public Page? Open { get; private set; }
        public event Action? Changed;

        public void Show(Page page)
        {
            Page? before = Open;
            Open = page;
            before?.Closed();
            _root.Clear();
            Button back = Ui.Word(page.Return, Close);
            back.name = "return";
            _root.Put(page.Head, new Rule(), page.Content, Ui.Box("panel-foot", back, _word));
            _wordAtOpen = _lastWord(); _word.Say("");
            _root.Show(true);
            page.Refresh();
            Ui.Sound("ui_page");
            page.Focus();
            // A page without anything to press still has its way back.
            _root.schedule.Execute(() => { if (Open == page && _root.panel?.focusController?.focusedElement == null) back.Focus(); }).ExecuteLater(80);
            Changed?.Invoke();
        }

        public void Close()
        {
            if (Open == null) return;
            Page was = Open;
            Open = null;
            _root.Show(false); _root.Clear();
            was.Closed();
            Ui.Sound("ui_page");
            Changed?.Invoke();
        }

        public void Step(float dt)
        {
            if (Open == null || (_next -= dt) > 0) return;
            _next = 0.15f;
            Open.Refresh();
            string word = _lastWord();
            if (word != _wordAtOpen) { _wordAtOpen = ""; _word.Say(word); }
        }
    }
}
