using System;
using System.Windows;
using System.Windows.Controls;

namespace User.DiscordControl
{
    /// <summary>Une action du plugin, associée à un bouton avec le contrôle natif de SimHub.</summary>
    internal static class ActionBinding
    {
        public static FrameworkElement Editor(string action, string label)
        {
            string name = typeof(DiscordControlPlugin).Name + "." + action;   // SimHub préfixe les actions par la classe du plugin
            try
            {
                return new SimHub.Plugins.UI.ControlsEditor
                {
                    ActionName = name, FriendlyName = label, Foreground = Ui.Text,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(-4.5, 3, 2, 3),   // le contrôle applique sa marge deux fois : le nom s'aligne ainsi sur la carte
                };
            }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Warn("[DiscordControl] Controls editor: " + ex.Message);
                return Manual(action, label);
            }
        }

        /// <summary>Pour ce que le contrôle natif ne sait pas associer : même alignement que lui, le nom à chercher dans l'aide.</summary>
        public static FrameworkElement Manual(string action, string label)
        {
            var g = new Grid { MinHeight = 34 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Star) });
            var name = Ui.T(label);
            g.Children.Add(name);
            var where = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0) };
            where.Children.Add(Ui.T("Dans Controls and events", 12, Ui.Muted));
            where.Children.Add(Ui.HelpMark("Ouvrez Controls and events dans SimHub, puis associez votre bouton à " + action + "."));
            Grid.SetColumn(where, 1);
            g.Children.Add(where);
            return g;
        }

        /// <summary>Une ligne : le contrôle natif, qui porte le nom de l'action, et de quoi essayer tout de suite.</summary>
        public static Button Row(Panel card, string label, string action, Action run)
        {
            var test = Ui.SmallButton("Essayer");
            test.Margin = new Thickness(12, 0, 0, 0);
            ToolTipService.SetShowOnDisabled(test, true);
            test.Click += (s, e) => run();
            var line = new DockPanel { MinHeight = 34 };
            DockPanel.SetDock(test, Dock.Right);
            line.Children.Add(test);
            line.Children.Add(Editor(action, label));
            card.Children.Add(line);
            return test;
        }

        /// <summary>Un bouton impossible dit pourquoi au survol.</summary>
        public static void Enable(Button b, string reason)
        {
            b.IsEnabled = reason == null;
            b.ToolTip = reason;
        }
    }
}
