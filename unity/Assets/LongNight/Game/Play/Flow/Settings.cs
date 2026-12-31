#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Interface;
using LongNight.Session;
using LongNight.Sound;
using LongNight.View;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>What the player can change, kept in the profile and applied at once.</summary>
    internal sealed class Settings
    {
        private static readonly string[] Upscaling = { "Off", "Best quality", "Balanced", "Fastest" };
        private static readonly int[] Frames = { 0, 60, 90, 120, 144, -1 };
        private static readonly string[] FrameWords = { "With the screen", "60 a second", "90 a second", "120 a second", "144 a second", "No limit" };
        private static readonly string[] Windows = { "Whole screen", "Borderless window", "Window" };
        private static readonly FullScreenMode[] Modes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };

        private readonly Profile _profile;
        private readonly SoundBoard _sound;
        private readonly OverheadCamera _camera;
        private readonly InputReader _input;
        private readonly InterfaceRoot _interface;
        private readonly List<Vector2Int> _sizes = new List<Vector2Int>();

        public Settings(Profile profile, SoundBoard sound, OverheadCamera camera, InputReader input, InterfaceRoot ui)
        {
            _profile = profile; _sound = sound; _camera = camera; _input = input; _interface = ui;
            foreach (Resolution r in Screen.resolutions) { var size = new Vector2Int(r.width, r.height); if (r.height >= 720 && !_sizes.Contains(size)) _sizes.Add(size); }
            if (_sizes.Count == 0) _sizes.Add(new Vector2Int(Screen.width, Screen.height));
            List();
            Apply();
        }

        /// <summary>Blood may be thinned for those who would rather not see it.</summary>
        public float Blood => (float)_profile.Number("blood", 1);
        public bool ShowsMeasure { get; private set; }
        /// <summary>0 hides the way to the goal, 1 draws it on the maps, and 2 also marks it on the ground ahead.</summary>
        public int Way { get; private set; } = 2;
        public void ToggleMeasure() { Set("measure", ShowsMeasure ? 0 : 1); Save(); }

        private int Whole(string key, int otherwise) => (int)Math.Round(_profile.Number(key, otherwise));
        private void Set(string key, double value) { _profile.SetNumber(key, value); Apply(); }

        private void Choice(string group, string name, string key, IReadOnlyList<string> words, int otherwise, string hint = "", Action? also = null) =>
            _interface.Options.Add(new ChoiceOption(group, name, () => words, () => Whole(key, otherwise), i => { Set(key, i); also?.Invoke(); }) { Hint = hint });

        private void Level(string group, string name, string key, float otherwise, string hint = "") =>
            _interface.Options.Add(new LevelOption(group, name, () => (float)_profile.Number(key, otherwise), v => Set(key, v)) { Hint = hint });

        private void List()
        {
            const string graphics = "Picture", sound = "Sound", play = "Play", keys = "Keys";
            string[] qualities = QualitySettings.names;
            Choice(graphics, "Detail", "detail", qualities, QualitySettings.GetQualityLevel(), "The highest is meant for a card like the RTX 3080.");
            Choice(graphics, "Upscaling", "dlss", Upscaling, UsualUpscaling, HasDlss ? "DLSS draws fewer points and lets the card work out the rest." : "This card or driver does not offer DLSS. Another method that is a little softer stands in for it.");
            _interface.Options.Add(new ChoiceOption(graphics, "Size", SizeWords, SizeIndex, i => { _profile.SetNumber("width", _sizes[i].x); _profile.SetNumber("height", _sizes[i].y); ApplyScreen(); }));
            Choice(graphics, "Window", "window", Windows, 1, "", ApplyScreen);
            Choice(graphics, "Pictures", "frames", FrameWords, 0);
            Level(graphics, "Shaking of the view", "shake", 1, "At 0 the view stays still, whatever strikes the ground.");
            Level(graphics, "Blood", "blood", 1);
            string[] scales = { "Small", "Usual", "Large", "Very large" };
            Choice(graphics, "Size of the words", "scale", scales, 1);

            Level(sound, "Everything", "volume.all", 0.9f);
            Level(sound, "The world", "volume.WorldVolume", 1);
            Level(sound, "Music", "volume.MusicVolume", 0.75f);
            Level(sound, "Voices", "volume.VoiceVolume", 1);
            Level(sound, "Interface", "volume.InterfaceVolume", 0.7f);

            string[] no = { "No", "Yes" };
            Choice(play, "Rumble", "rumble", no, 1, "Only with a gamepad.");
            Choice(play, "Aim is drawn to beasts", "assist", no, 1, "Only with a gamepad.");
            Choice(play, "The view leads the aim", "lead", no, 1);
            Choice(play, "Small map", "smallmap", new[] { "No", "Usual", "Large" }, 1, "In the corner. It turns with the view.");
            Choice(play, "Show the way", "way", new[] { "No", "On the maps", "On the ground too" }, 2, "The way to your goal through the streets. Without it you find your own. The key for the way out always shows that way.");
            Choice(play, "Words of the shades", "taunts", no, 1, "What they whisper is also written, at the side from which it comes.");
            Choice(play, "The view follows the street", "streets", no, 0, "In the city it turns slowly to look along the street in which you walk, and never while a beast is near.");
            Choice(play, "Show measurements", "measure", no, 0, "Pictures a second, and how the connection is doing.");

            foreach (Session.Binding b in Bindings.All)
            {
                PlayAction action = b.Action;
                if (action == PlayAction.Debug) continue;
                _interface.Options.Add(new KeyOption(keys, b.Label, pad => _input.NameOf(action, pad), (pad, done) => _input.Rebind(action, pad, done)));
            }
            _interface.Options.Add(new DeedOption(keys, "Put all keys back", () => { _input.ForgetChanges(); _interface.OpenSettings(); }));
        }

        /// <summary>A screen of 1080 lines would be drawn with 720, which is soft. The card has the time to draw all of them.</summary>
        private static int UsualUpscaling => Screen.height <= 1200 ? 0 : 1;
        private static bool HasDlss => HDDynamicResolutionPlatformCapabilities.DLSSDetected;

        private IReadOnlyList<string> SizeWords() { var words = new string[_sizes.Count]; for (int i = 0; i < words.Length; i++) words[i] = $"{_sizes[i].x} × {_sizes[i].y}"; return words; }

        private int SizeIndex()
        {
            var now = new Vector2Int((int)_profile.Number("width", Screen.width), (int)_profile.Number("height", Screen.height));
            int i = _sizes.IndexOf(now);
            return i < 0 ? _sizes.Count - 1 : i;
        }

        private void ApplyScreen()
        {
            if (Application.isEditor) return;
            Vector2Int size = _sizes[SizeIndex()];
            Screen.SetResolution(size.x, size.y, Modes[Mathf.Clamp(Whole("window", 1), 0, 2)]);
        }

        /// <summary>The words of the shades are written as well as whispered.</summary>
        public bool ShowsTaunts => Whole("taunts", 1) != 0;
        public bool LeadsAim => Whole("lead", 1) != 0;
        public bool Assists => Whole("assist", 1) != 0;

        public void Apply()
        {
            int detail = Whole("detail", -1);
            if (detail >= 0 && detail < QualitySettings.count) WorldExtras.SetQuality(detail);
            int frames = Frames[Mathf.Clamp(Whole("frames", 0), 0, Frames.Length - 1)];
            QualitySettings.vSyncCount = frames == 0 ? 1 : 0;
            // With one, the processor and the graphics card take turns: 78 pictures a second in the square on an RTX 3080, against 148 with two.
            QualitySettings.maxQueuedFrames = 2;
            Application.targetFrameRate = frames <= 0 ? -1 : frames;
            ApplyUpscaling(Whole("dlss", UsualUpscaling));
            _camera.FollowsStreets = Whole("streets", 0) != 0;
            _camera.ShakeScale = (float)_profile.Number("shake", 1);
            AudioListener.volume = (float)_profile.Number("volume.all", 0.9);
            foreach (string slider in SoundBoard.Sliders) _sound.SetVolume(slider, (float)_profile.Number("volume." + slider, slider == "MusicVolume" ? 0.75 : slider == "InterfaceVolume" ? 0.7 : 1));
            _input.Rumbles = Whole("rumble", 1) != 0;
            ShowsMeasure = Whole("measure", 0) != 0;
            Way = Whole("way", 2);
            _interface.Maps.Size = (SmallMapSize)Mathf.Clamp(Whole("smallmap", 1), 0, 2);
            _interface.Scale = new[] { 0.85f, 1, 1.18f, 1.4f }[Mathf.Clamp(Whole("scale", 1), 0, 3)];
        }

        private void ApplyUpscaling(int choice)
        {
            HDAdditionalCameraData data = _camera.GetComponent<HDAdditionalCameraData>();
            data.allowDynamicResolution = choice > 0;
            data.allowDeepLearningSuperSampling = choice > 0;
            data.deepLearningSuperSamplingUseCustomQualitySettings = choice > 0;
            // The numbers of UnityEngine.NVIDIA.DLSSQuality: 0 fastest, 1 balanced, 2 best quality.
            data.deepLearningSuperSamplingQuality = choice == 1 ? 2u : choice == 2 ? 1u : 0u;
            data.deepLearningSuperSamplingUseOptimalSettings = true;
            // DLSS chooses its own share of the points. What stands in for it is given the same ones here.
            s_share = choice == 1 ? 67 : choice == 2 ? 58 : 50;
            DynamicResolutionHandler.SetDynamicResScaler(Share, DynamicResScalePolicyType.ReturnsPercentage);
        }

        private static float s_share = 67;
        private static readonly PerformDynamicRes Share = () => s_share;

        public void Save() => _profile.Save();
    }
}
