using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace User.DiscordControl
{
    /// <summary>
    /// La fenêtre du plugin : bandeau de mise à jour, menu à gauche, une page à droite.
    /// L'apparence suit le guide de design commun aux plugins (Styles.xaml et UiKit.cs).
    /// </summary>
    public class DiscordControlControl : UserControl
    {
        private static string _lastPage = "Volume";   // on retrouve l'écran comme on l'a laissé

        private readonly Dictionary<string, RadioButton> _items = new Dictionary<string, RadioButton>();
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly VolumeView _volume;
        private readonly ApiView _api;
        private readonly ConnectionView _connection;

        // La page occupe la place, 860 au plus pour un formulaire
        private readonly ColumnDefinition _pageWidth = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 860 };
        private readonly Border _page = new Border();

        private readonly Border _banner;
        private readonly TextBlock _bannerTitle = Ui.T("", 14, System.Windows.Media.Brushes.White, FontWeights.SemiBold);
        private readonly TextBlock _bannerNotes = new TextBlock { FontSize = 12, Foreground = Ui.Text, TextWrapping = TextWrapping.Wrap, MaxHeight = 70, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0) };
        private readonly StackPanel _bannerButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        private readonly Button _install = Ui.Button("Installer");
        private readonly TextBlock _updateStatus = new TextBlock { FontSize = 12, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 4, 0, 0) };
        private bool _manualCheck;

        public DiscordControlControl(DiscordControlPlugin plugin)
        {
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/User.DiscordControl;component/Styles.xaml", UriKind.Relative) });
            FontSize = 13;
            Foreground = Ui.Text;

            TextBlock volumeState = Ui.T("", 12, Ui.Muted), connectionState = Ui.T("", 12, Ui.Muted);
            _volume = new VolumeView(plugin, volumeState);
            _api = new ApiView(plugin, () => _items["Connexion"].IsChecked = true);
            _connection = new ConnectionView(plugin, connectionState);

            var menu = new StackPanel();
            AddPage(menu, "Volume", "Volume", volumeState, _volume, 860);
            AddPage(menu, "Raccourcis", "Raccourcis", null, new ShortcutsView(plugin), 860);
            menu.Children.Add(Ui.MenuLine());
            menu.Children.Add(Ui.MenuLabel("API Discord"));
            AddPage(menu, "Commandes", "Commandes", null, _api, 860);
            AddPage(menu, "Connexion", "Connexion", connectionState, _connection, 860);
            menu.Children.Add(Ui.MenuLine());
            var version = Ui.T(PluginUpdater.Format(PluginUpdater.CurrentVersion), 12, Ui.Faint);
            version.Margin = new Thickness(12, 0, 0, 0);
            menu.Children.Add(version);
            var check = Ui.T("Vérifier les mises à jour", 12, Ui.Link);
            check.Cursor = Cursors.Hand;
            check.HorizontalAlignment = HorizontalAlignment.Left;
            check.Margin = new Thickness(12, 4, 0, 0);
            check.MouseLeftButtonDown += (s, e) => CheckUpdate();
            menu.Children.Add(check);
            menu.Children.Add(_updateStatus);

            var bounded = new Grid();
            bounded.ColumnDefinitions.Add(_pageWidth);
            bounded.Children.Add(_page);
            var scroll = new ScrollViewer { Content = bounded, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };

            _banner = MakeBanner();
            var root = new DockPanel { Margin = new Thickness(10) };
            DockPanel.SetDock(_banner, Dock.Top);
            root.Children.Add(_banner);
            root.Children.Add(Ui.SideMenu(menu, scroll));
            Content = root;

            _items[_lastPage].IsChecked = true;

            _timer.Tick += (s, e) => RefreshViews();
            Loaded += (s, e) =>
            {
                PluginUpdater.Changed -= OnUpdateChanged;
                PluginUpdater.Changed += OnUpdateChanged;
                RefreshBanner();
                RefreshViews();
                _timer.Start();
            };
            Unloaded += (s, e) =>
            {
                PluginUpdater.Changed -= OnUpdateChanged;
                _timer.Stop();
            };
        }

        private void AddPage(Panel menu, string key, string title, TextBlock state, UIElement view, double maxWidth)
        {
            var item = Ui.MenuItem(title, "DiscordControlPages", state);
            item.Checked += (s, e) =>
            {
                _lastPage = key;
                _pageWidth.MaxWidth = maxWidth;
                _page.Child = view;
            };
            _items[key] = item;
            menu.Children.Add(item);
        }

        private void RefreshViews()
        {
            _volume.Refresh();
            _api.Refresh();
            _connection.Refresh();
        }

        // ─── Mise à jour ──────────────────────────────────────────────────

        private Border MakeBanner()
        {
            _install.Background = _install.BorderBrush = Ui.Accent;
            _install.Foreground = System.Windows.Media.Brushes.White;
            _install.Click += (s, e) => Install();
            var notes = Ui.Button("Notes de version");
            notes.Margin = new Thickness(6, 0, 0, 0);
            notes.Click += (s, e) =>
            {
                var info = PluginUpdater.Available;
                if (info != null && !string.IsNullOrEmpty(info.HtmlUrl))
                    try { Process.Start(info.HtmlUrl); } catch (Exception) { }
            };
            var later = Ui.Button("Plus tard");
            later.Margin = new Thickness(6, 0, 0, 0);
            later.Click += (s, e) => { PluginUpdater.Dismissed = true; RefreshBanner(); };
            _bannerButtons.Children.Add(_install);
            _bannerButtons.Children.Add(notes);
            _bannerButtons.Children.Add(later);

            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(_bannerTitle);
            text.Children.Add(_bannerNotes);
            var line = new DockPanel();
            DockPanel.SetDock(_bannerButtons, Dock.Right);
            line.Children.Add(_bannerButtons);
            line.Children.Add(text);
            return new Border
            {
                Background = Ui.AccentSoft, BorderBrush = Ui.Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12), Child = line, Visibility = Visibility.Collapsed,
            };
        }

        private void OnUpdateChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RefreshBanner();
                if (!_manualCheck) return;
                _manualCheck = false;
                _updateStatus.Text = PluginUpdater.LastError != null ? "⚠ Vérification impossible. Vérifiez votre connexion à Internet."
                    : PluginUpdater.Available == null ? "Vous avez la dernière version." : "";
            }));
        }

        private void RefreshBanner()
        {
            if (PluginUpdater.PendingRestartVersion != null)
                ShowBanner("Version " + PluginUpdater.Format(PluginUpdater.PendingRestartVersion) + " installée", "Redémarrez SimHub pour l'utiliser.", false);
            else if (PluginUpdater.Available != null && !PluginUpdater.Dismissed)
                ShowBanner("Version " + PluginUpdater.Format(PluginUpdater.Available.Version) + " disponible", (PluginUpdater.Available.Notes ?? "").Replace("\r", ""), true);
            else
                _banner.Visibility = Visibility.Collapsed;
        }

        internal void ShowBanner(string title, string notes, bool buttons)
        {
            _banner.Visibility = Visibility.Visible;
            _bannerTitle.Text = title;
            _bannerNotes.Text = notes;
            _bannerButtons.Visibility = buttons ? Visibility.Visible : Visibility.Collapsed;
            _install.IsEnabled = true;
        }

        private void Install()
        {
            _install.IsEnabled = false;
            _bannerTitle.Text = "Installation en cours…";
            PluginUpdater.InstallInBackground(error => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (error == null) RefreshBanner();
                else ShowBanner("⚠ Mise à jour impossible", error, true);
            })));
        }

        private void CheckUpdate()
        {
            _manualCheck = true;
            PluginUpdater.Dismissed = false;
            _updateStatus.Text = "Recherche en cours…";
            PluginUpdater.CheckInBackground();
        }
    }
}
