using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace User.DiscordControl
{
    /// <summary>L'application Discord utilisée par le plugin, et la connexion.</summary>
    internal sealed class ConnectionView : StackPanel
    {
        private const string PortalUrl = "https://discord.com/developers/applications";

        private readonly DiscordControlPlugin _plugin;
        private readonly TextBlock _menuState;
        private readonly TextBlock _status = Ui.T("", 13, Ui.Muted);
        private readonly TextBlock _problem = new TextBlock { FontSize = 13, Foreground = Ui.Amber, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        private readonly TextBox _clientId = new TextBox { VerticalAlignment = VerticalAlignment.Center };
        private readonly PasswordBox _secret = new PasswordBox { VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _secretSaved = Ui.T("Enregistré", 12, Ui.Muted);
        private readonly TextBox _scopes = new TextBox { VerticalAlignment = VerticalAlignment.Center };
        private readonly Button _connect = Ui.Button("Se connecter");
        private readonly Button _disconnect = Ui.Button("Se déconnecter");
        private readonly Button _forget = Ui.Button("Oublier l'autorisation");
        private readonly TextBox _log = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, FontSize = 12, Height = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 10, 0, 0) };

        public ConnectionView(DiscordControlPlugin plugin, TextBlock menuState)
        {
            _plugin = plugin;
            _menuState = menuState;
            var s = plugin.Settings;

            Children.Add(Ui.PanelTitle("Connexion à Discord", null, _status,
                "Le plugin passe par une application Discord à votre nom, gratuite. Dans sa page OAuth2, ajoutez la redirection http://localhost."));

            var card = Ui.Section(this, "Application Discord", null);
            var portal = Ui.T("Créer une application →", 12, Ui.Link);
            portal.Cursor = Cursors.Hand;
            portal.Margin = new Thickness(12, 0, 0, 0);
            portal.MouseLeftButtonDown += (o, e) => { try { Process.Start(PortalUrl); } catch (Exception) { } };
            _secretSaved.Margin = new Thickness(12, 0, 0, 0);
            Ui.Row(card, "Client ID", null, _clientId, portal);
            Ui.Row(card, "Client secret", "Chiffré pour votre compte Windows. Il ne s'affiche plus une fois enregistré.", _secret, _secretSaved);
            Ui.Row(card, "Droits demandés", "Si Discord refuse l'autorisation, essayez avec rpc seul.", _scopes, null);

            var auto = new ToggleButton { IsChecked = s.RpcAutoConnect, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            auto.SetResourceReference(StyleProperty, "SwitchToggle");
            auto.Click += (o, e) => { s.RpcAutoConnect = auto.IsChecked == true; plugin.SaveSettings(); };
            Ui.Row(card, "Connexion au démarrage", null, auto, null);

            _clientId.Text = s.RpcClientId;
            _scopes.Text = s.RpcScopes;
            ToolTipService.SetShowOnDisabled(_connect, true);
            _clientId.TextChanged += (o, e) => Refresh();
            _secret.PasswordChanged += (o, e) => Refresh();
            _clientId.LostFocus += (o, e) => SaveFields();
            _secret.LostFocus += (o, e) => SaveFields();
            _scopes.LostFocus += (o, e) => SaveFields();

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            Ui.SetOn(_connect, true);
            _disconnect.Margin = _forget.Margin = new Thickness(0, 0, 8, 0);
            _connect.Margin = new Thickness(0, 0, 8, 0);
            _connect.Click += (o, e) => { SaveFields(); plugin.Rpc.Disconnect(); plugin.Rpc.Connect(true); Refresh(); };
            _disconnect.Click += (o, e) => { plugin.Rpc.Disconnect(); Refresh(); };
            _forget.Click += (o, e) => Forget();
            buttons.Children.Add(_connect);
            buttons.Children.Add(_disconnect);
            buttons.Children.Add(_forget);
            card.Children.Add(buttons);
            card.Children.Add(_problem);

            Children.Add(Journal());
        }

        private UIElement Journal()
        {
            var body = new StackPanel();
            var head = new DockPanel();
            var toggle = Ui.SmallButton("Afficher");
            var copy = Ui.SmallButton("Copier");
            toggle.Margin = new Thickness(0);
            copy.Visibility = _log.Visibility = Visibility.Collapsed;
            toggle.Click += (o, e) =>
            {
                bool show = _log.Visibility != Visibility.Visible;
                copy.Visibility = _log.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                toggle.Content = show ? "Masquer" : "Afficher";
            };
            copy.Click += (o, e) => { try { Clipboard.SetText(_log.Text); } catch (Exception) { } };
            DockPanel.SetDock(toggle, Dock.Right);
            DockPanel.SetDock(copy, Dock.Right);
            head.Children.Add(toggle);
            head.Children.Add(copy);
            var title = new StackPanel { Orientation = Orientation.Horizontal };
            title.Children.Add(Ui.T("Journal", 14, Ui.Text, FontWeights.SemiBold));
            title.Children.Add(Ui.HelpMark("Les échanges avec Discord, pour comprendre une panne. Ni le secret ni les autorisations n'y figurent."));
            head.Children.Add(title);
            body.Children.Add(head);
            body.Children.Add(_log);
            return Ui.Card(body, new Thickness(16, 12, 16, 12));
        }

        private void SaveFields()
        {
            var s = _plugin.Settings;
            s.RpcClientId = _clientId.Text.Trim();
            s.RpcScopes = _scopes.Text.Trim();
            if (_secret.Password.Length > 0 && _plugin.RpcStore != null)
            {
                _plugin.RpcStore.ClientSecret = _secret.Password.Trim();
                _secret.Clear();
            }
            _plugin.SaveSettings();
        }

        private void Forget()
        {
            var answer = MessageBox.Show(
                "Oublier l'autorisation donnée par Discord à ce plugin ? Discord la redemandera à la prochaine connexion. Le Client ID et le secret restent enregistrés.",
                "Discord Control", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;
            _plugin.Rpc.ForgetAuthorization();
            Refresh();
        }

        public void Refresh()
        {
            var rpc = _plugin.Rpc;
            var s = _plugin.Settings;
            Show(rpc == null ? RpcState.Disconnected : rpc.State, rpc == null ? "" : rpc.UserName, rpc == null ? null : rpc.Problem,
                !string.IsNullOrEmpty(s.RpcClientSecretProtected), !string.IsNullOrEmpty(s.RpcAccessTokenProtected));

            string log = rpc == null ? "" : rpc.RecentLog();
            if (log == _log.Text) return;
            _log.Text = log;
            _log.ScrollToEnd();
        }

        internal void Show(RpcState state, string user, string problem, bool hasSecret, bool authorized)
        {
            bool ready = state == RpcState.Ready;
            bool busy = state == RpcState.Connecting || state == RpcState.WaitingForAuthorization;

            _menuState.Text = ready ? "Connecté" : problem != null ? "⚠" : "";
            _menuState.Foreground = ready ? Ui.Green : Ui.Amber;
            _status.Text = ready ? "Connecté · " + user
                : state == RpcState.WaitingForAuthorization ? "Acceptez la demande dans la fenêtre de Discord."
                : state == RpcState.Connecting ? "Connexion en cours…" : "Non connecté";
            _status.Foreground = ready ? Ui.Green : Ui.Muted;

            _connect.Visibility = ready || busy ? Visibility.Collapsed : Visibility.Visible;
            _disconnect.Visibility = ready || busy ? Visibility.Visible : Visibility.Collapsed;
            bool filled = _clientId.Text.Trim().Length > 0 && (hasSecret || _secret.Password.Length > 0);
            ActionBinding.Enable(_connect, filled ? null : "Renseignez d'abord le Client ID et le Client secret.");
            _forget.Visibility = authorized ? Visibility.Visible : Visibility.Collapsed;
            _secretSaved.Visibility = hasSecret ? Visibility.Visible : Visibility.Collapsed;
            _problem.Text = "⚠ " + problem;
            _problem.Visibility = problem == null || ready ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
