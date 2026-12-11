using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using v2rayN.Base;
using v2rayN.Manager;

namespace v2rayN.Views;

public partial class MainWindow
{
    private static Config _config;
    private readonly SingleReplaceableDisposable _layoutBindingsDisposable = new();
    private CheckUpdateView? _checkUpdateView;
    private BackupAndRestoreView? _backupAndRestoreView;
    private ThemeSettingView? _themeView;
    private readonly List<IDisposable> _nodeInteractions = [];

    public MainWindow()
    {
        InitializeComponent();

        _config = ConfigTextHandler.Config;
        ThreadPool.RegisterWaitForSingleObject(App.ProgramStarted, OnProgramStarted, null, -1, false);

        App.Current.SessionEnding += Current_SessionEnding;
        Closing += MainWindow_Closing;
        PreviewKeyDown += MainWindow_PreviewKeyDown;
        menuSettingsSetUWP.Click += MenuSettingsSetUWP_Click;
        menuPromotion.Click += MenuPromotion_Click;
        menuClose.Click += MenuClose_Click;
        menuCheckUpdate.Click += MenuCheckUpdate_Click;
        btnNewUpdate.Click += MenuCheckUpdate_Click;
        menuBackupAndRestore.Click += MenuBackupAndRestore_Click;
        menuDetailsView.Checked += (_, _) => ApplyViewMode();
        menuDetailsView.Unchecked += (_, _) => ApplyViewMode();
        menuTheme.Click += MenuTheme_Click;
        menuExitApp.Click += MenuExitApp_Click;
        btnNodesPing.Click += (_, _) => ViewModel?.ProfilesViewModel?.ServerSpeedtest(ESpeedActionType.FastRealping);
        btnNodesPaste.Click += BtnNodesPaste_Click;
        btnNodesBatch.Click += BtnNodesBatch_Click;

        this.WhenActivated(disposables =>
        {
            //servers
            this.BindCommand(ViewModel, vm => vm.AddVmessServerCmd, v => v.menuAddVmessServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddVlessServerCmd, v => v.menuAddVlessServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddShadowsocksServerCmd, v => v.menuAddShadowsocksServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSocksServerCmd, v => v.menuAddSocksServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddHttpServerCmd, v => v.menuAddHttpServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddTrojanServerCmd, v => v.menuAddTrojanServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddHysteria2ServerCmd, v => v.menuAddHysteria2Server).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddTuicServerCmd, v => v.menuAddTuicServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddWireguardServerCmd, v => v.menuAddWireguardServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddAnytlsServerCmd, v => v.menuAddAnytlsServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddNaiveServerCmd, v => v.menuAddNaiveServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddMasqueServerCmd, v => v.menuAddMasqueServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddCustomServerCmd, v => v.menuAddCustomServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddCustomOutboundServerCmd, v => v.menuAddCustomOutboundServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddPolicyGroupServerCmd, v => v.menuAddPolicyGroupServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddProxyChainServerCmd, v => v.menuAddProxyChainServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaClipboardCmd, v => v.menuAddServerViaClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaScanCmd, v => v.menuAddServerViaScan).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaImageCmd, v => v.menuAddServerViaImage).DisposeWith(disposables);

            //sub
            this.BindCommand(ViewModel, vm => vm.SubSettingCmd, v => v.menuSubSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateCmd, v => v.menuSubUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateViaProxyCmd, v => v.menuSubUpdateViaProxy).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubGroupUpdateCmd, v => v.menuSubGroupUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubGroupUpdateViaProxyCmd, v => v.menuSubGroupUpdateViaProxy).DisposeWith(disposables);

            //setting
            this.BindCommand(ViewModel, vm => vm.OptionSettingCmd, v => v.menuOptionSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RoutingSettingCmd, v => v.menuRoutingSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.DNSSettingCmd, v => v.menuDNSSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.FullConfigTemplateCmd, v => v.menuFullConfigTemplate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GlobalHotkeySettingCmd, v => v.menuGlobalHotkeySetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RebootAsAdminCmd, v => v.menuRebootAsAdmin).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ClearServerStatisticsCmd, v => v.menuClearServerStatistics).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.OpenTheFileLocationCmd, v => v.menuOpenTheFileLocation).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetDefaultCmd, v => v.menuRegionalPresetsDefault).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetRussiaCmd, v => v.menuRegionalPresetsRussia).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetIranCmd, v => v.menuRegionalPresetsIran).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.ReloadCmd, v => v.menuReload).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlReloadEnabled, v => v.menuReload.IsEnabled).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.BlNewUpdate, v => v.btnNewUpdate.Visibility).DisposeWith(disposables);

            _layoutBindingsDisposable.DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel.MainGirdOrientation)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(UpdateLayout)
                .DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel.ProfilesViewModel)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(BindNodeList)
                .DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel.StatusBarViewModel)
                .Subscribe(vm => ViewHost.Show(contentStatusBarView, vm))
                .DisposeWith(disposables);

            ViewModel.ReadTextFromClipboardInteraction.RegisterHandler(interaction =>
            {
                var clipboardData = WindowsUtils.GetClipboardData();
                interaction.SetOutput(clipboardData);
            }).DisposeWith(disposables);

            ViewModel.ScanScreenInteraction.RegisterHandler(interaction =>
            {
                ShowHideWindow(false);
                if (Application.Current?.MainWindow is { } window)
                {
                    var bytes = QRCodeWindowsUtils.CaptureScreen(window);
                    interaction.SetOutput(bytes);
                }
                ShowHideWindow(true);
            }).DisposeWith(disposables);

            ViewModel.BrowseImageFileInteraction.RegisterHandler(interaction =>
            {
                if (UI.OpenFileDialog(out var fileName, "PNG|*.png|All|*.*") != true)
                {
                    interaction.SetOutput(null);
                    return;
                }
                interaction.SetOutput(fileName);
            }).DisposeWith(disposables);

            ViewModel.ShowHideWindowInteraction.RegisterHandler(interaction =>
            {
                ShowHideWindow(interaction.Input);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.SendSnackMsgRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(async content => await DelegateSnackMsg(content))
              .DisposeWith(disposables);

            AppEvents.AppExitRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(_ => StorageUI())
              .DisposeWith(disposables);

            AppEvents.ShutdownRequested
             .AsObservable()
             .ObserveOn(RxSchedulers.MainThreadScheduler)
             .Subscribe(Shutdown)
             .DisposeWith(disposables);
        });

        Title = $"{Utils.GetVersion()} - {(Utils.IsAdministrator() ? ResUI.RunAsAdmin : ResUI.NotRunAsAdmin)}";
        if (_config.UiItem.AutoHideStartup)
        {
            WindowState = WindowState.Minimized;
        }

        if (!_config.GuiItem.EnableHWA)
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        }

        AddHelpMenuItem();
        WindowsManager.Instance.RegisterGlobalHotkey(_config, OnHotkeyHandler, null);
    }

    #region Event

    private void OnProgramStarted(object state, bool timeout)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            ShowHideWindow(true);
        });
    }

    private async Task DelegateSnackMsg(string content)
    {
        MainSnackbar.MessageQueue?.Enqueue(content);
        await Task.CompletedTask;
    }

    private void OnHotkeyHandler(EGlobalHotkey e)
    {
        switch (e)
        {
            case EGlobalHotkey.ShowForm:
                ShowHideWindow(null);
                break;

            case EGlobalHotkey.SystemProxyClear:
            case EGlobalHotkey.SystemProxySet:
            case EGlobalHotkey.SystemProxyUnchanged:
            case EGlobalHotkey.SystemProxyPac:
                AppEvents.SysProxyChangeRequested.Publish((ESysProxyType)((int)e - 1));
                break;
        }
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        ShowHideWindow(false);
    }

    private async void Current_SessionEnding(object sender, SessionEndingCancelEventArgs e)
    {
        Logging.SaveLog("Current_SessionEnding");
        StorageUI();
        await AppManager.Instance.AppExitAsync(false);
    }

    private void Shutdown(bool obj)
    {
        Application.Current.Shutdown();
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
        {
            switch (e.Key)
            {
                case Key.V:
                    if (Keyboard.FocusedElement is TextBox)
                    {
                        return;
                    }
                    AddServerViaClipboardAsync().ContinueWith(_ => { });

                    break;

                case Key.S:
                    ScanScreenTaskAsync().ContinueWith(_ => { });
                    break;
            }
        }
        else
        {
            if (e.Key == Key.F5)
            {
                ViewModel?.Reload();
            }
        }
    }

    private void MenuClose_Click(object sender, RoutedEventArgs e)
    {
        StorageUI();
        ShowHideWindow(false);
    }

    private void MenuPromotion_Click(object sender, RoutedEventArgs e)
    {
        ProcUtils.ProcessStart($"{Utils.Base64Decode(Global.PromotionUrl)}?t={DateTime.Now.Ticks}");
    }

    private void MenuSettingsSetUWP_Click(object sender, RoutedEventArgs e)
    {
        ProcUtils.ProcessStart(Utils.GetBinPath("EnableLoopback.exe"));
    }

    public async Task AddServerViaClipboardAsync()
    {
        var clipboardData = WindowsUtils.GetClipboardData();
        if (clipboardData.IsNotEmpty() && ViewModel != null)
        {
            await ViewModel.AddServerViaClipboardAsync(clipboardData);
        }
    }

    private async Task ScanScreenTaskAsync()
    {
        ShowHideWindow(false);

        if (Application.Current?.MainWindow is Window window)
        {
            var bytes = QRCodeWindowsUtils.CaptureScreen(window);
            await ViewModel?.ScanScreenResult(bytes);
        }

        ShowHideWindow(true);
    }

    private void MenuCheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        _checkUpdateView ??= new CheckUpdateView();
        _checkUpdateView.ViewModel = ViewModel?.CheckUpdateViewModel;
        DialogHost.Show(_checkUpdateView, "RootDialog");

        AppEvents.HasUpdateNotified.Publish(false);
    }

    private void MenuBackupAndRestore_Click(object sender, RoutedEventArgs e)
    {
        _backupAndRestoreView ??= new BackupAndRestoreView();
        _backupAndRestoreView.ViewModel = ViewModel?.BackupAndRestoreViewModel;
        DialogHost.Show(_backupAndRestoreView, "RootDialog");
    }

    #endregion Event

    #region UI

    public void ShowHideWindow(bool? blShow)
    {
        var bl = blShow ?? !AppManager.Instance.ShowInTaskbar;
        if (bl)
        {
            this?.Show();
            if (this?.WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            this?.Activate();
            this?.Focus();
        }
        else
        {
            this?.Hide();
        }
        AppManager.Instance.ShowInTaskbar = bl;
    }

    // Quick page: always start collapsed and sized to its content, so the last session's size is neither
    // restored nor saved (the full view keeps its own saved size).
    protected override bool PersistWindowSize => menuDetailsView.IsChecked == true;

    protected override void OnLoaded(object? sender, RoutedEventArgs e)
    {
        base.OnLoaded(sender, e);
        if (_config.UiItem.AutoHideStartup)
        {
            ShowHideWindow(false);
        }
        RestoreUI();
        ApplyViewMode();
        SizeChanged += (_, _) => KeepOnScreen();
        ContentRendered += (_, _) => ScheduleHeightLock();
    }

    private bool _heightLocked;
    private double _quickHeight;

    /// <summary>
    /// The quick page sizes itself to its (collapsed) content once at startup, centered; after that the
    /// window keeps its size and place, and opening 高级 / 直连网站 scrolls inside instead of resizing.
    /// The short delay lets the node list load before the size is taken.
    /// </summary>
    private void ScheduleHeightLock()
    {
        if (_heightLocked)
        {
            return;
        }
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (menuDetailsView.IsChecked == true || WindowState != WindowState.Normal)
            {
                return;
            }
            _heightLocked = true;
            _quickHeight = ActualHeight;
            SizeToContent = SizeToContent.Manual;
            Height = _quickHeight;
            CenterOnScreen();
        };
        timer.Start();
    }

    private void CenterOnScreen()
    {
        var area = SystemParameters.WorkArea;
        Top = area.Top + Math.Max(0, (area.Height - ActualHeight) / 2);
        Left = area.Left + Math.Max(0, (area.Width - ActualWidth) / 2);
    }

    /// <summary>After a section opens, scroll so its header sits at the top and as much of it as fits shows.</summary>
    public void RevealSection(FrameworkElement header)
    {
        if (menuDetailsView.IsChecked == true)
        {
            return;
        }
        Dispatcher.BeginInvoke(() =>
        {
            var h = Math.Max(header.ActualHeight, svQuick.ViewportHeight - 16);
            header.BringIntoView(new Rect(0, -8, header.ActualWidth, h));
        }, DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Quick page: the window height follows its content (sections opening / closing, more nodes),
    /// up to the screen height, after which the page scrolls.
    /// </summary>
    public void FitToContent()
    {
        if (menuDetailsView.IsChecked == true)
        {
            return;
        }
        MaxHeight = SystemParameters.WorkArea.Height;
        if (_heightLocked)
        {
            SizeToContent = SizeToContent.Manual;
            Height = _quickHeight;
            return;
        }
        SizeToContent = SizeToContent.Height;
    }

    private void KeepOnScreen()
    {
        var area = SystemParameters.WorkArea;
        if (WindowState == WindowState.Normal && Top + ActualHeight > area.Bottom)
        {
            Top = Math.Max(area.Top, area.Bottom - ActualHeight);
        }
    }

    private void RestoreUI()
    {
        if (_config.UiItem.MainGirdHeight1 > 0 && _config.UiItem.MainGirdHeight2 > 0)
        {
            if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Horizontal)
            {
                gridMain.ColumnDefinitions[0].Width = new GridLength(_config.UiItem.MainGirdHeight1, GridUnitType.Star);
                gridMain.ColumnDefinitions[2].Width = new GridLength(_config.UiItem.MainGirdHeight2, GridUnitType.Star);
            }
            else if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Vertical)
            {
                gridMain1.RowDefinitions[0].Height = new GridLength(_config.UiItem.MainGirdHeight1, GridUnitType.Star);
                gridMain1.RowDefinitions[2].Height = new GridLength(_config.UiItem.MainGirdHeight2, GridUnitType.Star);
            }
        }
    }

    private void StorageUI()
    {
        if (PersistWindowSize)
        {
            ConfigTextHandler.SaveWindowSizeItem(GetType().Name, Width, Height);
        }
        if (menuDetailsView.IsChecked != true)
        {
            // Splitter sizes are meaningless while the full view is hidden.
            return;
        }

        if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Horizontal)
        {
            ConfigTextHandler.SaveMainGirdHeight(gridMain.ColumnDefinitions[0].ActualWidth, gridMain.ColumnDefinitions[2].ActualWidth);
        }
        else if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Vertical)
        {
            ConfigTextHandler.SaveMainGirdHeight(gridMain1.RowDefinitions[0].ActualHeight, gridMain1.RowDefinitions[2].ActualHeight);
        }
    }

    private void UpdateLayout(EGirdOrientation orientation)
    {
        var currentLayoutDisposables = new MultipleDisposable();
        _layoutBindingsDisposable.Create(currentLayoutDisposables);

        gridMain.Visibility = orientation == EGirdOrientation.Horizontal ? Visibility.Visible : Visibility.Collapsed;
        gridMain1.Visibility = orientation == EGirdOrientation.Vertical ? Visibility.Visible : Visibility.Collapsed;
        gridMain2.Visibility = orientation == EGirdOrientation.Tab ? Visibility.Visible : Visibility.Collapsed;

        switch (orientation)
        {
            case EGirdOrientation.Horizontal:
                this.WhenAnyValue(v => v.ViewModel.ProfilesViewModel)
                    .Subscribe(vm => ViewHost.Show(tabProfiles, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.MsgViewModel)
                    .Subscribe(vm => ViewHost.Show(tabMsgView, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.ClashProxiesViewModel)
                    .Subscribe(vm => ViewHost.Show(tabClashProxies, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.ClashConnectionsViewModel)
                    .Subscribe(vm => ViewHost.Show(tabClashConnections, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabMsgView.Visibility).DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabClashProxies.Visibility).DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabClashConnections.Visibility).DisposeWith(currentLayoutDisposables);
                this.Bind(ViewModel, vm => vm.TabMainSelectedIndex, v => v.tabMain.SelectedIndex).DisposeWith(currentLayoutDisposables);
                break;

            case EGirdOrientation.Vertical:
                this.WhenAnyValue(v => v.ViewModel.ProfilesViewModel)
                    .Subscribe(vm => ViewHost.Show(tabProfiles1, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.MsgViewModel)
                    .Subscribe(vm => ViewHost.Show(tabMsgView1, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.ClashProxiesViewModel)
                    .Subscribe(vm => ViewHost.Show(tabClashProxies1, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.ClashConnectionsViewModel)
                    .Subscribe(vm => ViewHost.Show(tabClashConnections1, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabMsgView1.Visibility).DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabClashProxies1.Visibility).DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabClashConnections1.Visibility).DisposeWith(currentLayoutDisposables);
                this.Bind(ViewModel, vm => vm.TabMainSelectedIndex, v => v.tabMain1.SelectedIndex).DisposeWith(currentLayoutDisposables);
                break;

            case EGirdOrientation.Tab:
            default:
                this.WhenAnyValue(v => v.ViewModel.ProfilesViewModel)
                    .Subscribe(vm => ViewHost.Show(tabProfiles2, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.MsgViewModel)
                    .Subscribe(vm => ViewHost.Show(tabMsgView2, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.ClashProxiesViewModel)
                    .Subscribe(vm => ViewHost.Show(tabClashProxies2, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.WhenAnyValue(v => v.ViewModel.ClashConnectionsViewModel)
                    .Subscribe(vm => ViewHost.Show(tabClashConnections2, vm))
                    .DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabClashProxies2.Visibility).DisposeWith(currentLayoutDisposables);
                this.OneWayBind(ViewModel, vm => vm.ShowClashUI, v => v.tabClashConnections2.Visibility).DisposeWith(currentLayoutDisposables);
                this.Bind(ViewModel, vm => vm.TabMainSelectedIndex, v => v.tabMain2.SelectedIndex).DisposeWith(currentLayoutDisposables);
                break;
        }

        RestoreUI();
    }

    /// <summary>Default: the single quick page. 完整视图: the original list / log panels on top, connection controls below.</summary>
    private void ApplyViewMode()
    {
        var details = menuDetailsView.IsChecked == true;
        pnlDetails.Visibility = details ? Visibility.Visible : Visibility.Collapsed;
        bdNodes.Visibility = details ? Visibility.Collapsed : Visibility.Visible;
        rowDetails.Height = details ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        rowQuick.Height = details ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        svQuick.MaxHeight = details ? 380 : double.PositiveInfinity;
        if (details)
        {
            SizeToContent = SizeToContent.Manual;
            MaxHeight = double.PositiveInfinity;
            Height = Math.Min(860, SystemParameters.WorkArea.Height);
            RestoreUI();
        }
        else
        {
            FitToContent();
        }
    }

    #region Node list (quick page)

    private void BindNodeList(ProfilesViewModel? pvm)
    {
        RegisterNodeInteractions(pvm);
        lstNodes.ItemsSource = pvm?.ProfileItems;
        if (pvm?.ProfileItems is INotifyCollectionChanged incc)
        {
            incc.CollectionChanged -= NodeItems_CollectionChanged;
            incc.CollectionChanged += NodeItems_CollectionChanged;
        }
        UpdateNoNodesHint();
    }

    /// <summary>
    /// The quick page uses ProfilesViewModel without ProfilesView, so nobody answered its
    /// confirm / clipboard / QR interactions and delete silently did nothing. Answer them here;
    /// when 完整视图 loads ProfilesView, its own (later) handlers take precedence.
    /// </summary>
    private void RegisterNodeInteractions(ProfilesViewModel? pvm)
    {
        _nodeInteractions.ForEach(d => d.Dispose());
        _nodeInteractions.Clear();
        if (pvm == null)
        {
            return;
        }
        _nodeInteractions.Add(pvm.ShowYesNoInteraction.RegisterHandler(i =>
            i.SetOutput(UI.ShowYesNo(i.Input) != MessageBoxResult.No)));
        _nodeInteractions.Add(pvm.SetClipboardDataInteraction.RegisterHandler(i =>
        {
            WindowsUtils.SetClipboardData(i.Input);
            i.SetOutput(RxVoid.Default);
        }));
        _nodeInteractions.Add(pvm.ShareServerInteraction.RegisterHandler(async i =>
        {
            if (i.Input.IsNotEmpty())
            {
                var dialog = new QrcodeView
                {
                    imgQrcode = { Source = QRCodeWindowsUtils.GetQRCode(i.Input) },
                    txtContent = { Text = i.Input },
                };
                await DialogHost.Show(dialog, "RootDialog");
            }
            i.SetOutput(RxVoid.Default);
        }));
        _nodeInteractions.Add(pvm.DispatcherRefreshServersBizInteraction.RegisterHandler(i => i.SetOutput(RxVoid.Default)));
        _nodeInteractions.Add(pvm.ProfilesFocusInteraction.RegisterHandler(i => i.SetOutput(RxVoid.Default)));
        _nodeInteractions.Add(pvm.AdjustMainLvColWidthInteraction.RegisterHandler(i => i.SetOutput(RxVoid.Default)));
    }

    private void NodeItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(UpdateNoNodesHint);
    }

    private void UpdateNoNodesHint()
    {
        FitToContent();
        var empty = (ViewModel?.ProfilesViewModel?.ProfileItems?.Count ?? 0) == 0;
        txtNoNodes.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
    }

    private ProfilesViewModel? SelectNode(object sender)
    {
        var pvm = ViewModel?.ProfilesViewModel;
        if (pvm == null || sender is not FrameworkElement { Tag: ProfileItemModel item })
        {
            return null;
        }
        pvm.SelectedProfile = item;
        pvm.SelectedProfiles = [item];
        return pvm;
    }

    private async void NodeRow_Click(object sender, RoutedEventArgs e)
    {
        if (SelectNode(sender) is { } pvm && sender is FrameworkElement { Tag: ProfileItemModel { IsActive: false } })
        {
            await pvm.SetDefaultServer();
        }
    }

    private void NodeMore_Click(object sender, RoutedEventArgs e)
    {
        if (SelectNode(sender) is not { } pvm || sender is not Button btn)
        {
            return;
        }
        var menu = new ContextMenu
        {
            PlacementTarget = btn,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
            Style = (Style)FindResource("DesignContextMenu"),
        };
        void Add(string header, Func<Task> action, bool danger = false)
        {
            var mi = new MenuItem { Header = header, Style = (Style)FindResource("DesignMenuItem") };
            if (danger)
            {
                mi.Foreground = new SolidColorBrush(Color.FromRgb(0xB4, 0x23, 0x23));
            }
            mi.Click += async (_, _) => await action();
            menu.Items.Add(mi);
        }
        Add("测试延迟", () => pvm.ServerSpeedtest(ESpeedActionType.Realping));
        Add("编辑", pvm.EditServerAsync);
        Add("复制分享链接", () => pvm.Export2ShareUrlAsync(false));
        Add("显示二维码", pvm.ShareServerAsync);
        menu.Items.Add(new Separator { Style = (Style)FindResource("DesignMenuSeparator") });
        Add("删除", pvm.RemoveServerAsync, true);
        menu.IsOpen = true;
    }

    private async void BtnNodesPaste_Click(object sender, RoutedEventArgs e)
    {
        if (WindowsUtils.GetClipboardData().IsNullOrEmpty())
        {
            MainSnackbar.MessageQueue?.Enqueue("剪贴板是空的：先复制节点分享链接或订阅地址");
            return;
        }
        await AddServerViaClipboardAsync();
    }

    /// <summary>Paste box for many links at once; same design as the page (white card, radius 16).</summary>
    private async void BtnNodesBatch_Click(object sender, RoutedEventArgs e)
    {
        var ink = new SolidColorBrush(Color.FromRgb(0x17, 0x1A, 0x21));
        var muted = new SolidColorBrush(Color.FromRgb(0x5A, 0x61, 0x70));
        var accent = new SolidColorBrush(Color.FromRgb(0x3A, 0x49, 0xC0));

        var input = new TextBox
        {
            Style = (Style)FindResource("FieldBox"),
            Height = 180,
            Padding = new Thickness(12, 10, 12, 10),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalContentAlignment = VerticalAlignment.Top,
            FontSize = 13,
            Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xF8, 0xFA)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xD9, 0xE0)),
        };
        // FieldBox centers its scroll host; a multi-line box needs it at the top and scrollable.
        input.Loaded += (_, _) =>
        {
            if (input.Template.FindName("PART_ContentHost", input) is ScrollViewer sv)
            {
                sv.VerticalAlignment = VerticalAlignment.Stretch;
                sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            }
            input.Focus();
        };
        var count = new TextBlock { FontSize = 12, Foreground = muted, VerticalAlignment = VerticalAlignment.Center };
        var btnCancel = new Button
        {
            Content = "取消",
            Height = 40,
            Padding = new Thickness(18, 0, 18, 0),
            Margin = new Thickness(0, 0, 8, 0),
            Style = (Style)FindResource("MaterialDesignFlatButton"),
            Command = DialogHost.CloseDialogCommand,
        };
        var btnImport = new Button
        {
            Content = "导入",
            Height = 40,
            Padding = new Thickness(22, 0, 22, 0),
            Background = accent,
            BorderBrush = accent,
            Foreground = Brushes.White,
            IsEnabled = false,
            Style = (Style)FindResource("MaterialDesignRaisedButton"),
            Command = DialogHost.CloseDialogCommand,
            CommandParameter = true,
        };
        ButtonAssist.SetCornerRadius(btnImport, new CornerRadius(10));
        ButtonAssist.SetCornerRadius(btnCancel, new CornerRadius(10));
        input.TextChanged += (_, _) =>
        {
            var n = MainWindowViewModel.SplitShareLinks(input.Text)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Count(l => l.Contains("://"));
            count.Text = n > 0 ? $"识别到 {n} 个链接" : "";
            btnImport.IsEnabled = input.Text.Trim().Length > 0;
            btnImport.Content = n > 1 ? $"导入 {n} 个" : "导入";
        };

        var buttons = new DockPanel { Margin = new Thickness(0, 16, 0, 0), LastChildFill = false };
        DockPanel.SetDock(count, Dock.Left);
        buttons.Children.Add(count);
        var right = new StackPanel { Orientation = Orientation.Horizontal };
        right.Children.Add(btnCancel);
        right.Children.Add(btnImport);
        DockPanel.SetDock(right, Dock.Right);
        buttons.Children.Add(right);

        var body = new StackPanel { Width = 480 };
        body.Children.Add(new TextBlock { Text = "批量导入节点", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = ink });
        body.Children.Add(new TextBlock
        {
            Text = "粘贴多个分享链接或订阅内容，用逗号、空格或换行隔开都可以。",
            FontSize = 13,
            Foreground = muted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 14),
        });
        body.Children.Add(input);
        body.Children.Add(buttons);
        var card = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(16), Padding = new Thickness(24), Child = body };

        var result = await DialogHost.Show(card, "RootDialog");
        if (result is true && input.Text.Trim().Length > 0 && ViewModel != null)
        {
            await ViewModel.AddServerViaClipboardAsync(input.Text);
        }
    }

    #endregion Node list (quick page)

    private void MenuTheme_Click(object sender, RoutedEventArgs e)
    {
        _themeView ??= new ThemeSettingView { Margin = new Thickness(16) };
        DialogHost.Show(_themeView, "RootDialog");
    }

    private void MenuExitApp_Click(object sender, RoutedEventArgs e)
    {
        if (contentStatusBarView.Content is StatusBarView statusBar)
        {
            statusBar.ExitApp();
        }
    }

    private void AddHelpMenuItem()
    {
        var coreInfo = CoreInfoManager.Instance.GetCoreInfo();
        foreach (var it in coreInfo
            .Where(t => t.CoreType is not ECoreType.v2fly
                        and not ECoreType.hysteria))
        {
            var item = new MenuItem()
            {
                Tag = it.Url.Replace(@"/releases", ""),
                Header = string.Format(ResUI.menuWebsiteItem, it.CoreType.ToString().Replace("_", " ")).UpperFirstChar()
            };
            item.Click += MenuItem_Click;
            menuHelp.Items.Add(item);
        }
    }

    private void MenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            ProcUtils.ProcessStart(item.Tag.ToString());
        }
    }

    #endregion UI
}
