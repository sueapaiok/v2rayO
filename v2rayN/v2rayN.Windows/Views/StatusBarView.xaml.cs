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
        var port = _config.Inbound?.FirstOrDefault()?.LocalPort;
        runInbound.Text = port is > 0 ? $"本地端口 {port}。" : string.Empty;
        UpdateAddButton();

        // 高级
        InitQuickOptions();

        this.WhenActivated(disposables =>
        {
            //system proxy
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxyClear, v => v.menuSystemProxyClear2.Visibility, conversionHint: BooleanToVisibilityHints.UseHidden, converter: new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxySet, v => v.menuSystemProxySet2.Visibility, conversionHint: BooleanToVisibilityHints.UseHidden, converter: new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxyNothing, v => v.menuSystemProxyNothing2.Visibility, conversionHint: BooleanToVisibilityHints.UseHidden, converter: new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxyPac, v => v.menuSystemProxyPac2.Visibility, conversionHint: BooleanToVisibilityHints.UseHidden, converter: new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxyClearCmd, v => v.menuSystemProxyClear).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxySetCmd, v => v.menuSystemProxySet).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxyNothingCmd, v => v.menuSystemProxyNothing).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxyPacCmd, v => v.menuSystemProxyPac).DisposeWith(disposables);

            //tray menu
            this.BindCommand(ViewModel, vm => vm.AddServerViaClipboardCmd, v => v.menuAddServerViaClipboard2).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaScanCmd, v => v.menuAddServerViaScan2).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateCmd, v => v.menuSubUpdate2).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateViaProxyCmd, v => v.menuSubUpdateViaProxy2).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.CopyProxyCmdToClipboardCmd, v => v.menuCopyProxyCmdToClipboard).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.RunningServerToolTipText, v => v.tbNotify.ToolTipText).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotifyLeftClickCmd, v => v.tbNotify.LeftClickCommand).DisposeWith(disposables);

            //status bar
            this.OneWayBind(ViewModel, vm => vm.RunningServerDisplay, v => v.txtRunningServerDisplay.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.SpeedProxyDisplay, v => v.txtSpeedProxyDisplay.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.SpeedDirectDisplay, v => v.txtSpeedDirectDisplay.Text).DisposeWith(disposables);

            //quick connect card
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

    private void UpdateConnectionVisual(bool connected, bool busy, int state)
    {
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

    private void ApplyFold()
    {
        var directOpen = togDirect.IsChecked == true;
        svDirectChips.Visibility = directOpen ? Visibility.Visible : Visibility.Collapsed;
        icoDirectChevron.Kind = directOpen ? PackIconKind.ChevronUp : PackIconKind.ChevronDown;
        var advOpen = togAdv.IsChecked == true;
        pnlAdv.Visibility = advOpen ? Visibility.Visible : Visibility.Collapsed;
        icoAdvChevron.Kind = advOpen ? PackIconKind.ChevronUp : PackIconKind.ChevronDown;
        txtDirectHint.Visibility = directOpen ? Visibility.Visible : Visibility.Collapsed;
        (Window.GetWindow(this) as MainWindow)?.FitToContent();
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

    #endregion 高级

    private void txtRunningInfoDisplay_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ViewModel?.TestServerAvailability();
    }
}
