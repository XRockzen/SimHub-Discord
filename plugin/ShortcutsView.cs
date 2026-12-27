using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace User.DiscordControl
{
    /// <summary>Les raccourcis clavier de Discord : une ligne par fonction, sa combinaison et son bouton.</summary>
    internal sealed class ShortcutsView : StackPanel
    {
        private struct Combo
        {
            public byte Key;
            public bool Ctrl, Shift, Alt;
            public Combo(byte key, bool ctrl, bool shift, bool alt) { Key = key; Ctrl = ctrl; Shift = shift; Alt = alt; }
        }

        private static readonly List<KeyValuePair<string, byte>> Keys = BuildKeys();

        private readonly DiscordControlSettings _settings;

        public ShortcutsView(DiscordControlPlugin plugin)
        {
            _settings = plugin.Settings;
            var s = _settings;

            Children.Add(Ui.PanelTitle("Raccourcis de Discord", null, null,
                "Choisissez la même combinaison dans Discord, Paramètres, Raccourcis clavier. Une touche que le jeu n'utilise pas, comme F13, évite les conflits."));

            var rows = new StackPanel();
            rows.Children.Add(Header());
            AddRow(rows, "Micro", "DiscordMicToggle", new Combo(s.MuteKey, s.MuteCtrl, s.MuteShift, s.MuteAlt),
                c => { s.MuteKey = c.Key; s.MuteCtrl = c.Ctrl; s.MuteShift = c.Shift; s.MuteAlt = c.Alt; });
            AddRow(rows, "Sourdine", "DiscordDeafenToggle", new Combo(s.DeafenKey, s.DeafenCtrl, s.DeafenShift, s.DeafenAlt),
                c => { s.DeafenKey = c.Key; s.DeafenCtrl = c.Ctrl; s.DeafenShift = c.Shift; s.DeafenAlt = c.Alt; });
            AddRow(rows, "Push-to-talk", null, new Combo(s.PttKey, s.PttCtrl, s.PttShift, s.PttAlt),
                c => { s.PttKey = c.Key; s.PttCtrl = c.Ctrl; s.PttShift = c.Shift; s.PttAlt = c.Alt; });
            AddRow(rows, "Overlay", "DiscordOverlayToggle", new Combo(s.OverlayKey, s.OverlayCtrl, s.OverlayShift, s.OverlayAlt),
                c => { s.OverlayKey = c.Key; s.OverlayCtrl = c.Ctrl; s.OverlayShift = c.Shift; s.OverlayAlt = c.Alt; });
            AddRow(rows, "Caméra", "DiscordCameraToggle", new Combo(s.CameraKey, s.CameraCtrl, s.CameraShift, s.CameraAlt),
                c => { s.CameraKey = c.Key; s.CameraCtrl = c.Ctrl; s.CameraShift = c.Shift; s.CameraAlt = c.Alt; });
            AddRow(rows, "Partage d'écran", "DiscordScreenShareToggle", new Combo(s.ScreenShareKey, s.ScreenShareCtrl, s.ScreenShareShift, s.ScreenShareAlt),
                c => { s.ScreenShareKey = c.Key; s.ScreenShareCtrl = c.Ctrl; s.ScreenShareShift = c.Shift; s.ScreenShareAlt = c.Alt; });
            Children.Add(Ui.Card(rows, new Thickness(16, 12, 16, 12)));
        }

        /// <summary>Le contrôle natif porte le nom de la fonction ; la combinaison se range à droite.</summary>
        private static Grid Line(UIElement binding, UIElement combo)
        {
            var g = new Grid { MinHeight = 38 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
            g.Children.Add(binding);
            Grid.SetColumn(combo, 1);
            g.Children.Add(combo);
            return g;
        }

        private static UIElement Header()
        {
            var g = Line(Ui.T("Fonction et bouton", 12, Ui.Muted), Ui.T("Combinaison", 12, Ui.Muted));
            g.MinHeight = 26;
            return g;
        }

        private static void AddRow(Panel rows, string label, string action, Combo combo, Action<Combo> save)
        {
            ToggleButton ctrl = Chip("Ctrl", combo.Ctrl), shift = Chip("Maj", combo.Shift), alt = Chip("Alt", combo.Alt);
            var key = new ComboBox { Width = 96, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            foreach (var k in Keys) key.Items.Add(k.Key);
            key.SelectedIndex = Math.Max(0, Keys.FindIndex(k => k.Value == combo.Key));

            Action changed = () => save(new Combo(Keys[Math.Max(0, key.SelectedIndex)].Value,
                ctrl.IsChecked == true, shift.IsChecked == true, alt.IsChecked == true));
            ctrl.Click += (s, e) => changed();
            shift.Click += (s, e) => changed();
            alt.Click += (s, e) => changed();
            key.SelectionChanged += (s, e) => changed();

            var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            controls.Children.Add(ctrl);
            controls.Children.Add(shift);
            controls.Children.Add(alt);
            controls.Children.Add(key);

            rows.Children.Add(new Border { Height = 1, Background = Ui.Line });
            // Le push-to-talk a besoin de l'appui et du relâchement : SimHub ne l'associe que dans sa propre page
            rows.Children.Add(Line(action != null ? ActionBinding.Editor(action, label) : ActionBinding.Manual("DiscordPushToTalk", label), controls));
        }

        private static ToggleButton Chip(string text, bool on)
        {
            var b = new ToggleButton { Content = text, IsChecked = on, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            b.SetResourceReference(StyleProperty, "ChipToggle");
            return b;
        }

        private static List<KeyValuePair<string, byte>> BuildKeys()
        {
            var keys = new List<KeyValuePair<string, byte>> { new KeyValuePair<string, byte>("Aucune", 0) };
            for (int i = 1; i <= 24; i++) keys.Add(new KeyValuePair<string, byte>("F" + i, (byte)(0x6F + i)));
            for (char c = 'A'; c <= 'Z'; c++) keys.Add(new KeyValuePair<string, byte>(c.ToString(), (byte)c));
            for (int i = 0; i <= 9; i++) keys.Add(new KeyValuePair<string, byte>("Pavé " + i, (byte)(0x60 + i)));
            return keys;
        }
    }
}
