using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using v2rayN.Manager;

namespace v2rayN.Views;

public partial class StatusBarView
{
    private static Config _config;

    public StatusBarView()
    {
        InitializeComponent();
        _config = ConfigTextHandler.Config;

        menuExit.Click += menuExit_Click;
        txtRunningServerDisplay.PreviewMouseDown += txtRunningInfoDisplay_MouseDoubleClick;

        // 直连网站
        lstDirect.ItemsSource = _directItems;
        togDirect.Checked += (_, _) => ApplyFold();
        togDirect.Unchecked += (_, _) => ApplyFold();
        togAdv.Checked += (_, _) => ApplyFold();
        togAdv.Unchecked += (_, _) => ApplyFold();
        btnDirectAdd.Click += async (_, _) => await AddDirectAsync();
        menuTrayConnect.Click += async (_, _) =>
        {
            if (ViewModel != null)
            {
                await ViewModel.QuickConnectToggle();
                UpdateTrayConnect();
            }
        };
        btnDirectUndo.Click += async (_, _) => await UndoDirectAsync();
        txtDirectInput.PreviewKeyDown += async (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Return)
            {
                e.Handled = true;
                await AddDirectAsync();
            }
            else if (e.Key == Key.Escape)
            {
                txtDirectInput.Clear();
            }
        };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            pnlDirectToast.Visibility = Visibility.Collapsed;
        };

        txtDirectInput.TextChanged += (_, _) => UpdateAddButton();
        // 连接信息 reads live state (registry, TUN, ports), which changes after the click that connects;
        // keep it current while 高级 is open.
        _infoTimer.Tick += (_, _) => RefreshInfo();
        pnlAdv.IsVisibleChanged += (_, _) =>
        {
            if (pnlAdv.IsVisible)
            {
                RefreshInfo();
                _infoTimer.Start();
            }
            else
            {
                _infoTimer.Stop();
            }
        };
        UpdateAddButton();

        // 高级
        InitQuickOptions();

        this.WhenActivated(disposables =>
        {
            //tray menu: 一键连接/断开连接 + 退出
            this.OneWayBind(ViewModel, vm => vm.RunningServerToolTipText, v => v.tbNotify.ToolTipText).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotifyLeftClickCmd, v => v.tbNotify.LeftClickCommand).DisposeWith(disposables);

            //status bar
            this.OneWayBind(ViewModel, vm => vm.RunningServerDisplay, v => v.txtRunningServerDisplay.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.SpeedProxyDisplay, v => v.txtSpeedProxyDisplay.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.SpeedDirectDisplay, v => v.txtSpeedDirectDisplay.Text).DisposeWith(disposables);

            //quick connect card
            if (ViewModel != null)
            {
                ViewModel.ConfirmFunc = msg => Task.FromResult(Dispatcher.Invoke(() => UI.ShowYesNo(msg) == MessageBoxResult.Yes));
            }
            this.BindCommand(ViewModel, vm => vm.QuickConnectToggleCmd, v => v.btnQuickConnect).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.TestDelayCmd, v => v.btnTestDelay).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ConnectionStatusText, v => v.txtConnectionStatus.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.DelayDisplay, v => v.txtDelay.Text).DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.DirectListText)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(RefreshDirectItems)
                .DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.IsConnected, v => v.ViewModel.QuickConnectBusy, v => v.ViewModel.ConnectionState,
                    (connected, busy, state) => (connected, busy, state))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(t => UpdateConnectionVisual(t.connected, t.busy, t.state))
                .DisposeWith(disposables);

            // 高级 · 路由: the same routing list, but only remembered for quick connect (does not switch routing now).
            cmbQuickRoute.ItemsSource = ViewModel.RoutingItems;
            if (!ReferenceEquals(_routesVm, ViewModel))
            {
                _routesVm?.RoutingItems.CollectionChanged -= RoutingItems_CollectionChanged;
                _routesVm = ViewModel;
                ViewModel.RoutingItems.CollectionChanged += RoutingItems_CollectionChanged;
            }
            SyncQuickRoute();

            ViewModel.SetClipboardDataInteraction.RegisterHandler(interaction =>
            {
                var strData = interaction.Input;
                WindowsUtils.SetClipboardData(strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshIconInteraction.RegisterHandler(interaction =>
            {
                Application.Current?.Dispatcher.Invoke(async () => await RefreshIcon(), DispatcherPriority.Normal);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });

        _ = RefreshIcon();
    }

    private static readonly SolidColorBrush _connectedBrush = new(Color.FromRgb(0x2E, 0xB8, 0x72));
    private static readonly SolidColorBrush _disconnectedBrush = new(Color.FromRgb(0x9E, 0x9E, 0x9E));
    private static readonly SolidColorBrush _checkingBrush = new(Color.FromRgb(0xF5, 0xA6, 0x23));
    private static readonly SolidColorBrush _failedBrush = new(Color.FromRgb(0xE5, 0x48, 0x4D));

    // Connected dock (design "A · 蓝色"): solid accent card, white text, white button.
    private static readonly Color _dockBlue = Color.FromRgb(0x3A, 0x49, 0xC0);
    private static readonly Color _dockClear = Color.FromArgb(0x00, 0x3A, 0x49, 0xC0);
    private static readonly SolidColorBrush _onBlueDot = new(Color.FromRgb(0x5B, 0xE3, 0x9A));
    private static readonly SolidColorBrush _onBlueFailedDot = new(Color.FromRgb(0xFF, 0x9A, 0x9A));
    private static readonly SolidColorBrush _onBlueText = new(Colors.White);
    private static readonly SolidColorBrush _onBlueSub = new(Color.FromRgb(0xDD, 0xE1, 0xFF));
    private static readonly SolidColorBrush _onBlueBtnText = new(Color.FromRgb(0x2B, 0x37, 0x8F));
    private bool? _dockIsBlue;

    /// <summary>
    /// Tray item works and reads right even while the window is hidden: the WhenActivated bindings
    /// stop when the window goes to the tray, so the label is refreshed every time the menu opens.
    /// </summary>
    private void UpdateTrayConnect()
    {
        var connected = ViewModel?.IsConnected == true;
        txtTrayConnect.Text = connected ? "断开连接" : "一键连接";
        iconTrayConnect.Kind = connected ? PackIconKind.PowerOff : PackIconKind.Power;
        menuTrayConnect.IsEnabled = ViewModel?.QuickConnectBusy != true;
    }

    private void TrayMenu_Opened(object sender, RoutedEventArgs e) => UpdateTrayConnect();

    private void UpdateConnectionVisual(bool connected, bool busy, int state)
    {
        UpdateTrayConnect();
        ellStatus.Fill = state switch
        {
            1 => _checkingBrush,
            2 => connected ? _onBlueDot : _connectedBrush,
            3 => connected ? _onBlueFailedDot : _failedBrush,
            _ => _disconnectedBrush,
        };
        txtQuickConnect.Text = busy ? "处理中…" : connected ? "断开连接" : "一键连接";
        iconQuickConnect.Kind = connected ? PackIconKind.PowerOff : PackIconKind.Power;
        ApplyDockTheme(connected);
        if (pnlAdv.IsVisible)
        {
            RefreshInfo();
        }
    }

    private void ApplyDockTheme(bool blue)
    {
        if (_dockIsBlue == blue)
        {
            return;
        }
        _dockIsBlue = blue;

        var brush = new SolidColorBrush(blue ? _dockClear : _dockBlue);
        bdDock.Background = brush;
        brush.BeginAnimation(SolidColorBrush.ColorProperty,
            new System.Windows.Media.Animation.ColorAnimation(blue ? _dockBlue : _dockClear, TimeSpan.FromMilliseconds(250)));

        if (blue)
        {
            txtConnectionStatus.Foreground = _onBlueText;
            txtDelay.Foreground = _onBlueText;
            btnTestDelay.Foreground = _onBlueText;
            btnTestDelay.Background = new SolidColorBrush(Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF));
            foreach (var t in new[] { txtRunningServerDisplay, txtDelayLabel, txtSpeedProxyDisplay, txtSpeedDirectDisplay })
            {
                t.Foreground = _onBlueSub;
            }
            btnQuickConnect.Background = _onBlueText;
            btnQuickConnect.BorderBrush = _onBlueText;
            btnQuickConnect.Foreground = _onBlueBtnText;
        }
        else
        {
            btnTestDelay.Foreground = new SolidColorBrush(Color.FromRgb(0x3A, 0x49, 0xC0));
            btnTestDelay.Background = new SolidColorBrush(Color.FromArgb(0x16, 0x88, 0x88, 0x88));
            var ink = new SolidColorBrush(Color.FromRgb(0x17, 0x1A, 0x21));
            var muted = new SolidColorBrush(Color.FromRgb(0x5A, 0x61, 0x70));
            txtConnectionStatus.Foreground = ink;
            txtDelay.Foreground = ink;
            foreach (var t in new[] { txtRunningServerDisplay, txtDelayLabel, txtSpeedProxyDisplay, txtSpeedDirectDisplay })
            {
                t.Foreground = muted;
            }
            btnQuickConnect.ClearValue(BackgroundProperty);
            btnQuickConnect.ClearValue(BorderBrushProperty);
            btnQuickConnect.ClearValue(ForegroundProperty);
        }
    }

    private async Task RefreshIcon()
    {
        tbNotify.Icon = await WindowsManager.Instance.GetNotifyIcon(_config);
        Application.Current.MainWindow?.Icon = WindowsManager.Instance.GetAppIcon(_config);
    }

    private void menuExit_Click(object sender, RoutedEventArgs e)
    {
        ExitApp();
    }

    /// <summary>Quit the app (tray "退出" and the window's ⋯ → 退出).</summary>
    public async void ExitApp()
    {
        tbNotify.Dispose();
        await AppManager.Instance.AppExitAsync(true);
    }

    private bool? _lastDirectOpen;
    private bool? _lastAdvOpen;

    private void ApplyFold()
    {
        var directOpen = togDirect.IsChecked == true;
        svDirectChips.Visibility = directOpen ? Visibility.Visible : Visibility.Collapsed;
        icoDirectChevron.Kind = directOpen ? PackIconKind.ChevronUp : PackIconKind.ChevronDown;
        var advOpen = togAdv.IsChecked == true;
        pnlAdv.Visibility = advOpen ? Visibility.Visible : Visibility.Collapsed;
        icoAdvChevron.Kind = advOpen ? PackIconKind.ChevronUp : PackIconKind.ChevronDown;
        txtDirectHint.Visibility = directOpen ? Visibility.Visible : Visibility.Collapsed;
        var main = Window.GetWindow(this) as MainWindow;
        main?.FitToContent();
        // Window keeps its size: bring the section that was just opened into view.
        if (_lastDirectOpen != true && directOpen && IsLoaded)
        {
            main?.RevealSection(togDirect);
        }
        if (_lastAdvOpen != true && advOpen && IsLoaded)
        {
            main?.RevealSection(togAdv);
        }
        _lastDirectOpen = directOpen;
        _lastAdvOpen = advOpen;
    }

    #region 直连网站

    private readonly ObservableCollection<DirectChip> _directItems = [];

    public sealed record DirectChip(string Label)
    {
        public bool IsKeyword => !Label.Contains('.') && !Label.Contains(':');
    }
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    private string? _undoText;

    private static List<string> SplitLines(string? text)
    {
        return (text ?? string.Empty)
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .ToList();
    }

    private void RefreshDirectItems(string? text)
    {
        var lines = SplitLines(text);
        _directItems.Clear();
        foreach (var line in lines)
        {
            _directItems.Add(new DirectChip(line));
        }
        txtDirectSummary.Text = lines.Count == 0
            ? "还没有：一键连接时所有网站都走代理"
            : $"{lines.Count} 个 · 这些网站不走代理";
    }

    private async Task SaveDirectAsync(string newText, string? toast, string? undoText)
    {
        if (ViewModel == null)
        {
            return;
        }
        ViewModel.DirectListText = newText;
        await ViewModel.SaveDirectList();
        _undoText = undoText;
        if (toast == null)
        {
            return; // undo: no message
        }
        txtDirectToast.Text = toast;
        btnDirectUndo.Visibility = undoText == null ? Visibility.Collapsed : Visibility.Visible;
        pnlDirectToast.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private async Task AddDirectAsync()
    {
        var input = txtDirectInput.Text.Trim();
        if (input.IsNullOrEmpty() || ViewModel == null)
        {
            return;
        }
        var before = ViewModel.DirectListText ?? string.Empty;
        var countBefore = StatusBarViewModel.ParseDirectList(before).Count;
        var after = StatusBarViewModel.ParseDirectList(before + Environment.NewLine + input).Count;
        if (after == countBefore)
        {
            txtDirectInput.Clear();
            txtDirectToast.Text = $"{input} 已经在列表里了";
            btnDirectUndo.Visibility = Visibility.Collapsed;
            pnlDirectToast.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
            return;
        }
        txtDirectInput.Clear();
        await SaveDirectAsync(before.TrimEnd() + Environment.NewLine + input, $"已添加 {input}", before);
        txtDirectInput.Focus();
    }

    private async void DirectRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string item } || ViewModel == null)
        {
            return;
        }
        var before = ViewModel.DirectListText ?? string.Empty;
        var rest = SplitLines(before).Where(t => t != item);
        await SaveDirectAsync(string.Join(Environment.NewLine, rest), $"已删除 {item}", before);
    }

    private async Task UndoDirectAsync()
    {
        if (_undoText == null)
        {
            return;
        }
        var text = _undoText;
        _undoText = null;
        _toastTimer.Stop();
        pnlDirectToast.Visibility = Visibility.Collapsed;
        await SaveDirectAsync(text, null, null);
    }

    #endregion 直连网站

    #region 高级

    private static readonly SolidColorBrush _addIdleBg = new(Color.FromArgb(0x1F, 0x3A, 0x49, 0xC0));
    private static readonly SolidColorBrush _addIdleFg = new(Color.FromRgb(0x3A, 0x49, 0xC0));
    private static readonly SolidColorBrush _addReadyBg = new(Color.FromRgb(0x3A, 0x49, 0xC0));
    private bool _syncingQuick;
    private StatusBarViewModel? _routesVm;

    /// <summary>The inline 添加 button is light while the field is empty and solid once there is something to add.</summary>
    private void UpdateAddButton()
    {
        var ready = txtDirectInput.Text.Trim().Length > 0;
        txtDirectPlaceholder.Visibility = txtDirectInput.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        btnDirectAdd.Background = ready ? _addReadyBg : _addIdleBg;
        btnDirectAdd.Foreground = ready ? Brushes.White : _addIdleFg;
    }

    private void InitQuickOptions()
    {
        var ui = _config.UiItem;
        _syncingQuick = true;
        togQuickTun.IsChecked = ui.QuickTun;
        cmbQuickProxy.SelectedItem = cmbQuickProxy.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == ui.QuickProxyType.ToString())
                                     ?? cmbQuickProxy.Items[0];
        _syncingQuick = false;

        togQuickTun.Checked += (_, _) => SaveQuickOptions();
        togQuickTun.Unchecked += (_, _) => SaveQuickOptions();
        cmbQuickProxy.SelectionChanged += (_, _) => SaveQuickOptions();
        cmbQuickRoute.SelectionChanged += (_, _) => SaveQuickOptions();
        UpdateAdvSummary();
    }

    private void RoutingItems_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(SyncQuickRoute);
    }

    /// <summary>Select the saved routing (or the quick-connect one) after the routing list is (re)loaded.</summary>
    private void SyncQuickRoute()
    {
        var items = ViewModel?.RoutingItems;
        if (items == null || items.Count == 0)
        {
            return;
        }
        var id = _config.UiItem.QuickRoutingId;
        var pick = (id.IsNullOrEmpty() ? null : items.FirstOrDefault(t => t.Id == id))
                   ?? items.FirstOrDefault(t => t.Remarks == "一键连接(全局+直连名单)")
                   ?? items.FirstOrDefault();
        _syncingQuick = true;
        cmbQuickRoute.SelectedItem = pick;
        _syncingQuick = false;
        UpdateAdvSummary();
    }

    private void SaveQuickOptions()
    {
        if (_syncingQuick)
        {
            return;
        }
        var ui = _config.UiItem;
        ui.QuickTun = togQuickTun.IsChecked == true;
        if (cmbQuickProxy.SelectedItem is ComboBoxItem { Tag: string tag } && int.TryParse(tag, out var type))
        {
            ui.QuickProxyType = type;
        }
        if (cmbQuickRoute.SelectedItem is RoutingItem route)
        {
            ui.QuickRoutingId = route.Remarks == "一键连接(全局+直连名单)" ? null : route.Id;
        }
        UpdateAdvSummary();
        _ = ConfigTextHandler.SaveConfig();
    }

    private void UpdateAdvSummary()
    {
        var parts = new List<string>();
        if (togQuickTun.IsChecked == true)
        {
            parts.Add("TUN");
        }
        if (cmbQuickProxy.SelectedItem is ComboBoxItem proxy)
        {
            parts.Add(proxy.Content?.ToString() ?? string.Empty);
        }
        if (cmbQuickRoute.SelectedItem is RoutingItem route)
        {
            parts.Add(route.Remarks);
        }
        txtAdvSummary.Text = "连接时：" + string.Join(" · ", parts);
    }

    private readonly DispatcherTimer _infoTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private static readonly SolidColorBrush _infoLabel = new(Color.FromRgb(0x5A, 0x61, 0x70));
    private static readonly SolidColorBrush _infoValue = new(Color.FromRgb(0x17, 0x1A, 0x21));
    private static readonly SolidColorBrush _infoWarn = new(Color.FromRgb(0x8A, 0x4E, 0x00));
    private static readonly SolidColorBrush _infoDivider = new(Color.FromRgb(0xE9, 0xEC, 0xF0));

    /// <summary>高级 · 连接信息: ports, TUN, what Windows and the environment variables point at.</summary>
    private void RefreshInfo()
    {
        pnlInfo.Children.Clear();
        var inbound = _config.Inbound?.FirstOrDefault();
        var port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
        var local = $"127.0.0.1:{port}";
        var connected = ViewModel?.IsConnected == true;

        AddInfoRow("本地代理", $"{local}（HTTP / SOCKS5）", copy: $"http://{local}");
        if (inbound?.SecondLocalPortEnabled == true)
        {
            AddInfoRow("第二端口", $"127.0.0.1:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks2)}");
        }
        AddInfoRow("局域网", inbound?.AllowLANConn == true
            ? $"已开放 · 端口 {(inbound.NewPort4LAN ? AppManager.Instance.GetLocalPort(EInboundProtocol.socks3) : port)}"
            : "未开放");

        var tun = _config.TunModeItem;
        AddInfoRow("TUN", tun.EnableTun
            ? $"已开启 · {(tun.EnableLegacyProtect ? "sing-box" : "Xray")} TUN · MTU {tun.Mtu}"
            : $"未开启（连接时{(_config.UiItem.QuickTun ? "开启" : "不开启")}）");

        var (sysOn, sysServer) = ReadSystemProxy();
        var sysText = sysOn ? sysServer : "未设置";
        var sysWarn = connected && sysOn && !sysServer.Contains($":{port}");
        AddInfoRow("系统代理", sysWarn ? $"{sysText} · 不是本程序的端口" : sysText, warn: sysWarn);

        var env = Environment.GetEnvironmentVariable("HTTPS_PROXY", EnvironmentVariableTarget.User)
                  ?? Environment.GetEnvironmentVariable("HTTP_PROXY", EnvironmentVariableTarget.User)
                  ?? Environment.GetEnvironmentVariable("HTTPS_PROXY", EnvironmentVariableTarget.Machine);
        if (env.IsNotEmpty())
        {
            var envWarn = !env.Contains($":{port}");
            AddInfoRow("环境变量代理", envWarn ? $"{env} · 和本地端口不一致，Codex 等命令行程序会连不上" : env, warn: envWarn);
        }
        else
        {
            AddInfoRow("环境变量代理", "未设置");
        }

        AddInfoRow("运行核心", connected || AppManager.Instance.RunningCoreType != default
            ? AppManager.Instance.RunningCoreType.ToString()
            : "—", last: true);
    }

    private static (bool on, string server) ReadSystemProxy()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
            var on = key?.GetValue("ProxyEnable") is int i && i == 1;
            var server = key?.GetValue("ProxyServer") as string ?? string.Empty;
            var pac = key?.GetValue("AutoConfigURL") as string;
            if (!on && pac.IsNotEmpty())
            {
                return (true, $"PAC · {pac}");
            }
            return (on, server);
        }
        catch
        {
            return (false, string.Empty);
        }
    }

    private void AddInfoRow(string label, string value, bool warn = false, string? copy = null, bool last = false)
    {
        var row = new DockPanel { MinHeight = 40 };
        if (copy != null)
        {
            var btn = new Button
            {
                Content = "复制",
                Height = 28,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(8, 0, 0, 0),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Style = (Style)FindResource("MaterialDesignFlatButton"),
                ToolTip = $"复制 {copy}",
            };
            btn.Click += (_, _) =>
            {
                WindowsUtils.SetClipboardData(copy);
                NoticeManager.Instance.Enqueue($"已复制 {copy}");
            };
            DockPanel.SetDock(btn, Dock.Right);
            row.Children.Add(btn);
        }
        var lbl = new TextBlock { Text = label, Width = 96, FontSize = 13, Foreground = _infoLabel, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(lbl, Dock.Left);
        row.Children.Add(lbl);
        row.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 13,
            Foreground = warn ? _infoWarn : _infoValue,
            FontWeight = warn ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 8),
        });
        pnlInfo.Children.Add(row);
        if (!last)
        {
            pnlInfo.Children.Add(new Border { Height = 1, Background = _infoDivider });
        }
    }

    #endregion 高级

    private void txtRunningInfoDisplay_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ViewModel?.TestServerAvailability();
    }
}
