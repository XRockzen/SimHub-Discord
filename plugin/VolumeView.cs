using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace User.DiscordControl
{
    /// <summary>Le volume de Discord dans le mélangeur Windows : où il en est, et les boutons qui le règlent.</summary>
    internal sealed class VolumeView : StackPanel
    {
        private static readonly int[] Steps = { 5, 10, 15, 20, 25 };

        private readonly DiscordAudioController _audio = new DiscordAudioController();
        private readonly TextBlock _menuState;
        private readonly TextBlock _value = Ui.T("—", 18, Ui.Text, FontWeights.SemiBold);
        private readonly TextBlock _muted = Ui.T("Son coupé", 13, Ui.Amber);
        private readonly TextBlock _problem = new TextBlock { FontSize = 13, Foreground = Ui.Amber, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        private readonly List<Button> _tests = new List<Button>();
        private volatile bool _reading;

        public VolumeView(DiscordControlPlugin plugin, TextBlock menuState)
        {
            _menuState = menuState;

            var end = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _muted.Margin = new Thickness(0, 0, 12, 0);
            _muted.Visibility = Visibility.Collapsed;
            end.Children.Add(_muted);
            end.Children.Add(_value);
            Children.Add(Ui.PanelTitle("Volume de Discord", null, end,
                "Celui de Discord dans le mélangeur Windows. Le jeu et le volume général ne changent pas."));

            _problem.Visibility = Visibility.Collapsed;
            Children.Add(_problem);

            var card = Ui.Section(this, "Boutons", null);
            _tests.Add(ActionBinding.Row(card, "Monter", "DiscordVolumeUp", () => Change(a => a.AdjustVolume(plugin.Settings.VolumeStep / 100f))));
            _tests.Add(ActionBinding.Row(card, "Baisser", "DiscordVolumeDown", () => Change(a => a.AdjustVolume(-plugin.Settings.VolumeStep / 100f))));
            _tests.Add(ActionBinding.Row(card, "Mettre au maximum", "DiscordVolumeMax", () => Change(a => a.SetVolume(1f))));
            _tests.Add(ActionBinding.Row(card, "Mettre à zéro", "DiscordVolumeMin", () => Change(a => a.SetVolume(0f))));
            _tests.Add(ActionBinding.Row(card, "Couper ou rétablir le son", "DiscordAppMuteToggle", () => Change(a => a.ToggleMute())));

            var settings = Ui.Section(this, "Réglage", null);
            var step = new ComboBox { Width = 90, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            foreach (int s in Steps) step.Items.Add(s + " %");
            step.SelectedIndex = Array.IndexOf(Steps, plugin.Settings.VolumeStep);
            step.SelectionChanged += (s, e) =>
            {
                if (step.SelectedIndex >= 0) plugin.Settings.VolumeStep = Steps[step.SelectedIndex];
            };
            Ui.Row(settings, "Pas par appui", "Sert aussi aux volumes de l'API Discord.", step, null);
        }

        /// <summary>Relit le volume hors du fil d'interface ; ignoré si une lecture est déjà en cours.</summary>
        public void Refresh()
        {
            if (!_reading) Change(null);
        }

        private void Change(Action<DiscordAudioController> change)
        {
            _reading = true;
            Task.Run(() =>
            {
                try { Read(change); }
                catch (Exception ex)
                {
                    SimHub.Logging.Current.Warn("[DiscordControl] Volume: " + ex.Message);
                    _reading = false;
                }
            });
        }

        private void Read(Action<DiscordAudioController> change)
        {
            lock (_audio)
            {
                if (change != null) change(_audio);
                _audio.Refresh(true);
                bool launched = _audio.IsDiscordRunning || DiscordAudioController.ProcessNames.Any(n => Process.GetProcessesByName(n).Length > 0);
                int volume = _audio.VolumePercent;
                bool detected = _audio.IsDiscordRunning, muted = _audio.IsMuted;
                Dispatcher.BeginInvoke(new Action(() => { _reading = false; Show(launched, detected, volume, muted); }));
            }
        }

        internal void Show(bool launched, bool detected, int volume, bool muted)
        {
            string text = detected ? volume + " %" : "—";
            _value.Text = text;
            _value.Foreground = muted ? Ui.Faint : Ui.Text;
            _muted.Visibility = detected && muted ? Visibility.Visible : Visibility.Collapsed;
            _menuState.Text = detected && muted ? "Son coupé" : text;

            string problem = detected ? null
                : launched ? "Discord n'émet aucun son. Rejoignez un salon vocal pour régler son volume."
                : "Discord n'est pas lancé.";
            _problem.Text = "⚠ " + problem;
            _problem.Visibility = problem == null ? Visibility.Collapsed : Visibility.Visible;
            foreach (var b in _tests) ActionBinding.Enable(b, problem);
        }
    }
}
