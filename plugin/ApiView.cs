using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace User.DiscordControl
{
    /// <summary>Les commandes envoyées directement à Discord, et l'état qu'il renvoie.</summary>
    internal sealed class ApiView : StackPanel
    {
        private readonly DiscordControlPlugin _plugin;
        private readonly List<Button> _tests = new List<Button>();
        private readonly Border _state;
        private readonly UIElement _offline;
        private readonly WrapPanel _figures = new WrapPanel();
        private readonly TextBlock _mic, _deafened, _output, _input, _channel;
        private readonly ComboBox _sounds = new ComboBox { VerticalAlignment = VerticalAlignment.Center };
        private readonly Button _loadSounds = Ui.SmallButton("Charger les sons");

        public ApiView(DiscordControlPlugin plugin, Action openConnection)
        {
            _plugin = plugin;
            Children.Add(Ui.PanelTitle("Commandes", null, null,
                "Envoyées directement à Discord, sans raccourci clavier."));

            _mic = Figure("Micro");
            _deafened = Figure("Sourdine");
            _output = Figure("Sortie");
            _input = Figure("Entrée");
            _channel = Figure("Salon");
            _channel.MaxWidth = 300;

            var offline = new DockPanel();
            var open = Ui.SmallButton("Connexion →");
            open.Margin = new Thickness(12, 0, 0, 0);
            open.Click += (s, e) => openConnection();
            DockPanel.SetDock(open, Dock.Right);
            offline.Children.Add(open);
            offline.Children.Add(Ui.T("Non connecté à Discord.", 13, Ui.Muted));
            _offline = offline;
            _state = Ui.Card(null, new Thickness(16, 12, 16, 12));
            _state.Margin = new Thickness(0, 0, 0, 12);
            Children.Add(_state);

            var card = Ui.Section(this, "Voix", null);
            Command(card, "Micro", "DiscordRpcMicToggle", "mic");
            Command(card, "Sourdine", "DiscordRpcDeafenToggle", "deafen");
            Command(card, "Monter la sortie", "DiscordRpcOutputVolumeUp", "out+");
            Command(card, "Baisser la sortie", "DiscordRpcOutputVolumeDown", "out-");
            Command(card, "Monter l'entrée", "DiscordRpcInputVolumeUp", "in+");
            Command(card, "Baisser l'entrée", "DiscordRpcInputVolumeDown", "in-");
            Command(card, "Raccrocher", "DiscordRpcHangUp", "hangup");

            var trial = Ui.Section(this, "Expérimental", "Discord ne documente pas ces commandes : elles peuvent cesser de marcher après une de ses mises à jour.");
            Command(trial, "Caméra", "DiscordRpcCameraToggle", "video");
            Command(trial, "Partage d'écran", "DiscordRpcScreenShareToggle", "share");
            _loadSounds.Margin = new Thickness(12, 0, 0, 0);
            ToolTipService.SetShowOnDisabled(_loadSounds, true);
            _loadSounds.Click += (s, e) => LoadSounds();
            Ui.Row(trial, "Son du soundboard", null, _sounds, _loadSounds);
            Command(trial, "Jouer ce son", "DiscordRpcSoundboardPlay", "sound");

            var saved = plugin.Settings;
            if (!string.IsNullOrEmpty(saved.RpcSoundId))
            {
                _sounds.Items.Add(new RpcSound { Name = saved.RpcSoundName, GuildId = saved.RpcSoundGuildId, SoundId = saved.RpcSoundId });
                _sounds.SelectedIndex = 0;
            }
            _sounds.SelectionChanged += (s, e) => SaveSound();
        }

        private void Command(Panel card, string label, string action, string command)
        {
            _tests.Add(ActionBinding.Row(card, label, action, () => _plugin.RunRpcCommand(command)));
        }

        private TextBlock Figure(string label)
        {
            var value = Ui.T("—", 16, Ui.Text, FontWeights.SemiBold);
            var box = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
            box.Children.Add(Ui.T(label, 12, Ui.Muted));
            box.Children.Add(value);
            _figures.Children.Add(box);
            return value;
        }

        public void Refresh()
        {
            var rpc = _plugin.Rpc;
            Show(rpc != null && rpc.IsReady, rpc != null && rpc.MicMuted, rpc != null && rpc.Deafened,
                rpc == null ? 0 : rpc.OutputVolume, rpc == null ? 0 : rpc.InputVolume, rpc == null ? "" : rpc.VoiceChannel);
        }

        internal void Show(bool ready, bool micMuted, bool deafened, double output, double input, string channel)
        {
            var shown = ready ? _figures : _offline;
            if (_state.Child != shown) _state.Child = shown;

            _mic.Text = micMuted ? "Coupé" : "Actif";
            _mic.Foreground = micMuted ? Ui.Amber : Ui.Text;
            // La sourdine ne se montre que lorsqu'elle est là
            ((UIElement)_deafened.Parent).Visibility = deafened ? Visibility.Visible : Visibility.Collapsed;
            _deafened.Text = "Activée";
            _deafened.Foreground = Ui.Amber;
            _output.Text = Math.Round(output) + " %";
            _input.Text = Math.Round(input) + " %";
            _channel.Text = string.IsNullOrEmpty(channel) ? "—" : channel;
            _channel.ToolTip = string.IsNullOrEmpty(channel) ? null : channel;

            string reason = ready ? null : "Connectez-vous d'abord à Discord.";
            foreach (var b in _tests) ActionBinding.Enable(b, reason);
            ActionBinding.Enable(_loadSounds, reason);
        }

        private void LoadSounds()
        {
            _plugin.Rpc.LoadSounds(sounds => Dispatcher.BeginInvoke(new Action(() =>
            {
                string chosen = _plugin.Settings.RpcSoundId;
                _sounds.Items.Clear();
                foreach (var sound in sounds.OrderBy(x => x.Name)) _sounds.Items.Add(sound);
                var same = sounds.FirstOrDefault(x => x.SoundId == chosen);
                if (same != null) _sounds.SelectedItem = same;
                else if (_sounds.Items.Count > 0) _sounds.SelectedIndex = 0;
            })));
        }

        private void SaveSound()
        {
            var sound = _sounds.SelectedItem as RpcSound;
            if (sound == null) return;
            var s = _plugin.Settings;
            s.RpcSoundName = sound.Name;
            s.RpcSoundGuildId = sound.GuildId;
            s.RpcSoundId = sound.SoundId;
        }
    }
}
