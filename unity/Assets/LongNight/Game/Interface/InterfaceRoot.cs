#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>The whole interface, on one panel. The game tells it what to show and it answers with wishes.</summary>
    public sealed class InterfaceRoot : MonoBehaviour
    {
        private const string Folder = "LongNight/Interface/";

        private PanelSettings _settings = null!;
        private PanelHost _host = null!;
        private VisualElement _black = null!;
        private float _fade = 1, _fadeTo = 1, _fadeRate = 1;

        public HudView Hud { get; private set; } = null!;
        public TitleView Title { get; private set; } = null!;
        public MomentView Moments { get; private set; } = null!;
        public MapViews Maps { get; private set; } = null!;
        public PageContext Pages { get; } = new PageContext();
        /// <summary>The settings, in the order in which they are listed.</summary>
        public List<Option> Options { get; } = new List<Option>();
        public Func<PlayAction, string> KeyName { get; set; } = a => a.ToString();

        /// <summary>Something was moved over, chosen or refused. The name is that of a sound.</summary>
        public event Action<string>? Heard;
        /// <summary>A page opened or closed.</summary>
        public event Action? PageChanged;
        public event Action? SettingsClosed;

        public bool IsPageOpen => _host.Open != null;
        public bool WantsPause => _host.Open != null && _host.Open.Pauses;
        public bool IsBusy => IsPageOpen || Moments.IsTrophyOpen || Moments.IsDeathOpen;

        /// <summary>Between 0.7 and 1.4, over what the height of the screen gives.</summary>
        public float Scale { set => _settings.referenceResolution = new Vector2Int(Mathf.RoundToInt(2560 / value), Mathf.RoundToInt(1440 / value)); }

        /// <param name="panel">Copied, so that settings never change the asset. Null makes a new one, which is enough in the editor.</param>
        public static InterfaceRoot Create(Transform parent, PanelSettings? panel)
        {
            var go = new GameObject("Interface");
            go.transform.SetParent(parent, false);
            go.SetActive(false);
            var root = go.AddComponent<InterfaceRoot>();
            root.Begin(go.AddComponent<UIDocument>(), panel);
            return root;
        }

        private void Begin(UIDocument document, PanelSettings? panel)
        {
            _settings = panel != null ? Instantiate(panel) : ScriptableObject.CreateInstance<PanelSettings>();
            _settings.name = "The Long Night";
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _settings.referenceResolution = new Vector2Int(2560, 1440);
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 1;
            _settings.sortingOrder = 10;
            var theme = Resources.Load<ThemeStyleSheet>(Folder + "Night");
            if (theme != null) _settings.themeStyleSheet = theme;
            else Debug.LogError("[Long Night] Resources/" + Folder + "Night.tss was not imported. Reimport Assets/LongNight/Game/Interface.");
            document.panelSettings = _settings;
            gameObject.SetActive(true);

            VisualElement all = document.rootVisualElement;
            all.pickingMode = PickingMode.Ignore;
            all.style.position = Position.Absolute;
            all.style.left = all.style.right = all.style.top = all.style.bottom = 0;
            // The sheet is part of the theme. Asked for again by itself, it still works when the theme did not load.
            var sheet = Resources.Load<StyleSheet>(Folder + "Night");
            if (sheet != null && theme == null) all.styleSheets.Add(sheet);
            VisualElement root = Ui.Box("root");
            all.Add(root);

            Hud = new HudView(root, a => KeyName(a));
            Maps = new MapViews(Hud.Layer);
            Title = new TitleView(root);
            Pages.KeyName = a => KeyName(a);
            Hud.Places = Pages.Belt;
            _host = new PanelHost(root, () => Hud.LastWord);
            Moments = new MomentView(root, a => KeyName(a));
            _black = Ui.Box("layer");
            _black.style.backgroundColor = Color.black;
            root.Add(_black);
            _host.Changed += () => PageChanged?.Invoke();
            Ui.Heard += Tell;
        }

        private void OnDestroy() { Ui.Heard -= Tell; if (_settings != null) Destroy(_settings); }
        private void Tell(string cue) => Heard?.Invoke(cue);

        // --- Pages ---

        public void OpenJournal() => OpenJournal(0);
        private void OpenJournal(int tab) => _host.Show(new JournalPage(Pages, OpenPack, tab));

        public void OpenPack() => _host.Show(new PackPage(Pages, OpenJournal));
        public bool IsPackOpen => _host.Open is PackPage;
        /// <summary>The key of the pack leaves these pages for it. From any other it does nothing, or a bargain would be lost.</summary>
        public bool LeadsToPack => _host.Open is JournalPage || _host.Open is MapPage;
        /// <summary>Does the first thing that can be done with what is chosen.</summary>
        public void ActOnPack() => (_host.Open as PackPage)?.Act();
        public void PutOnBelt(int place) => (_host.Open as PackPage)?.PutOnBelt(place);
        public void SetPackHelp(bool gamepad) => (_host.Open as PackPage)?.SetGamepad(gamepad);
        public void OpenPot() => _host.Show(new PotPage(Pages, Close));

        public void OpenMap() { if (Maps.Context != null) _host.Show(new MapPage(Maps.Context, a => KeyName(a))); }
        /// <summary>Moves the map about, while it is the open page.</summary>
        public void SteerMap(Vector3 by, bool gamepad, float dt) => (_host.Open as MapPage)?.Steer(by, gamepad, dt);

        public void OpenSettings() => _host.Show(new SettingsPage(Options, () => SettingsClosed?.Invoke()));

        public void OpenPause(string where, Action leave, Action quit) =>
            _host.Show(new PausePage(where, Close, OpenSettings, OpenJournal, OpenPack, leave, quit));

        /// <summary>Opens a trader's goods, or brings them up to date after a purchase, a sale or an argument.</summary>
        /// <param name="marked">What the player looked at on a shelf a moment ago. Its row is marked.</param>
        public void Shop(string trader, ShopEvent shop, Goods? marked = null)
        {
            if (_host.Open is ShopPage open && open.Trader == shop.Trader) { open.Update(shop); return; }
            if (!shop.Again) _host.Show(new ShopPage(trader, shop, Pages, marked));
        }

        public void Close() => _host.Close();
        public void TurnPage(int step) => _host.Open?.Turn(step);

        // --- The black ---

        /// <summary>Goes to black, or comes back from it.</summary>
        public void FadeTo(float black, float seconds) { _fadeTo = black; _fadeRate = 1 / Mathf.Max(0.01f, seconds); }

        private void Update()
        {
            _host.Step(Time.unscaledDeltaTime);
            if (_fade == _fadeTo) return;
            _fade = Mathf.MoveTowards(_fade, _fadeTo, Mathf.Min(0.05f, Time.unscaledDeltaTime) * _fadeRate);
            _black.style.opacity = _fade;
            _black.Show(_fade > 0.001f);
        }
    }
}
