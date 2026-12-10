namespace ServiceLib.ViewModels;

public partial class StatusBarViewModel : MyReactiveObject
{
    public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new();
    public Interaction<RxVoid, string?> PasswordInputInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> DispatcherRefreshIconInteraction { get; } = new();
    public EventChannel<bool> SubscriptionsUpdateRequested { get; } = new();
    public EventChannel<bool?> ShowHideWindowRequested { get; } = new();

    private static readonly Lazy<StatusBarViewModel> _instance = new(() => new());
    public static StatusBarViewModel Instance => _instance.Value;

    public EventChannel<RxVoid> ReloadRequested { get; } = new();
    public EventChannel<RxVoid> AddServerViaScanRequested { get; } = new();
    public EventChannel<RxVoid> AddServerViaClipboardRequested { get; } = new();

    #region ObservableCollection

    public BulkObservableCollection<RoutingItem> RoutingItems { get; } = [];

    [Reactive]
    public partial RoutingItem SelectedRouting { get; set; }

    #endregion ObservableCollection

    public ReactiveCommand<RxVoid, RxVoid> AddServerViaClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaScanCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubUpdateCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubUpdateViaProxyCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyProxyCmdToClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> NotifyLeftClickCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ShowWindowCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> HideWindowCmd { get; }

    #region System Proxy

    [Reactive]
    public partial bool BlSystemProxyClear { get; set; }

    [Reactive]
    public partial bool BlSystemProxySet { get; set; }

    [Reactive]
    public partial bool BlSystemProxyNothing { get; set; }

    [Reactive]
    public partial bool BlSystemProxyPac { get; set; }

    public ReactiveCommand<RxVoid, RxVoid> SystemProxyClearCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SystemProxySetCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SystemProxyNothingCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SystemProxyPacCmd { get; }

    [Reactive]
    public partial int SystemProxySelected { get; set; }

    [Reactive]
    public partial bool BlSystemProxyPacVisible { get; set; }

    #endregion System Proxy

    #region UI

    [Reactive]
    public partial string InboundDisplay { get; set; }

    [Reactive]
    public partial string InboundLanDisplay { get; set; }

    [Reactive]
    public partial string RunningServerDisplay { get; set; }

    [Reactive]
    public partial string RunningServerToolTipText { get; set; }

    [Reactive]
    public partial string RunningInfoDisplay { get; set; }

    [Reactive]
    public partial string SpeedProxyDisplay { get; set; }

    [Reactive]
    public partial string SpeedDirectDisplay { get; set; }

    [Reactive]
    public partial bool EnableTun { get; set; }

    [Reactive]
    public partial bool BlIsNonWindows { get; set; }

    #endregion UI

    #region Quick connect

    /// <summary>True when TUN is on or the system proxy is pointed at v2rayN.</summary>
    [Reactive]
    public partial bool IsConnected { get; set; }

    [Reactive]
    public partial string ConnectionStatusText { get; set; }

    [Reactive]
    public partial string DelayDisplay { get; set; }

    [Reactive]
    public partial bool QuickConnectBusy { get; set; }

    public ReactiveCommand<RxVoid, RxVoid> QuickConnectToggleCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> TestDelayCmd { get; }

    /// <summary>Set by the view: asks a yes/no question (another proxy program is running).</summary>
    public Func<string, Task<bool>>? ConfirmFunc { get; set; }
    public ReactiveCommand<RxVoid, RxVoid> SaveDirectListCmd { get; }

    /// <summary>Sites that skip the proxy in quick connect, one per line.</summary>
    [Reactive]
    public partial string DirectListText { get; set; }

    /// <summary>0 = off, 1 = on but not verified yet, 2 = on and the latency test passed, 3 = on but the test failed.</summary>
    [Reactive]
    public partial int ConnectionState { get; set; }

    // Routing that was active before quick connect switched to Global, restored on disconnect.
    private string? _routingBeforeQuickConnect;

    // Result of the last real-connection test: null = not tested since the mode changed.
    private bool? _lastTestOk;

    #endregion Quick connect

    public StatusBarViewModel()
    {
        _config = ConfigTextHandler.Config;
        SelectedRouting = new();
        RunningServerToolTipText = GetRunningServerToolTipText("-");
        BlSystemProxyPacVisible = Utils.IsWindows();
        BlIsNonWindows = Utils.IsNonWindows();

        if (_config.TunModeItem.EnableTun && AllowEnableTun())
        {
            EnableTun = true;
        }
        else
        {
            _config.TunModeItem.EnableTun = EnableTun = false;
        }

        #region WhenAnyValue && ReactiveCommand

        this.WhenAnyValue(x => x.SelectedRouting)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty())
            .SubscribeAsync(async _ => await RoutingSelectedChangedAsync());

        SystemProxySelected = (int)_config.SystemProxyItem.SysProxyType;
        this.WhenAnyValue(x => x.SystemProxySelected)
            .Where(y => y >= 0)
            .SubscribeAsync(async _ => await DoSystemProxySelected());

        this.WhenAnyValue(x => x.EnableTun)
            .SubscribeAsync(async _ => await DoEnableTun());

        ConnectionStatusText = "未连接";
        DelayDisplay = "—";
        this.WhenAnyValue(x => x.EnableTun, x => x.BlSystemProxySet, x => x.BlSystemProxyPac,
                (tun, set, pac) => tun || set || pac)
            .Subscribe(connected =>
            {
                if (IsConnected != connected)
                {
                    _lastTestOk = null;
                }
                IsConnected = connected;
                UpdateConnectionStatus();
            });

        QuickConnectToggleCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await QuickConnectToggle();
        });
        TestDelayCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await TestServerAvailability();
        });
        SaveDirectListCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SaveDirectList();
        });

        CopyProxyCmdToClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await CopyProxyCmdToClipboard();
        });

        NotifyLeftClickCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ShowHideWindowRequested.Publish(null);
            await Task.CompletedTask;
        });
        ShowWindowCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ShowHideWindowRequested.Publish(true);
            await Task.CompletedTask;
        });
        HideWindowCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ShowHideWindowRequested.Publish(false);
            await Task.CompletedTask;
        });

        AddServerViaClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
            {
                await AddServerViaClipboard();
            });
        AddServerViaScanCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerViaScan();
        });
        SubUpdateCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess(false);
        });
        SubUpdateViaProxyCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess(true);
        });

        //System proxy
        SystemProxyClearCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.ForcedClear);
        });
        SystemProxySetCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.ForcedChange);
        });
        SystemProxyNothingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.Unchanged);
        });
        SystemProxyPacCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.Pac);
        });

        #endregion WhenAnyValue && ReactiveCommand

        #region AppEvents

        AppEvents.DispatcherStatisticsRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await UpdateStatistics(result));

        AppEvents.SysProxyChangeRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await SetListenerType(result));

        #endregion AppEvents

        _ = Init();
    }

    private async Task Init()
    {
        await ConfigDbHandler.InitBuiltinRouting();
        await RefreshRoutingsMenu();
        await InboundDisplayStatus();
        await EnsureQuickRouting();
        await LoadDirectList();
        // The view refreshes its icon on initialization; interaction handlers are not registered yet.
        await ChangeSystemProxyAsync(_config.SystemProxyItem.SysProxyType, false);
    }

    private async Task CopyProxyCmdToClipboard()
    {
        var cmd = Utils.IsWindows() ? "set" : "export";
        var address = $"{Global.Loopback}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}";

        var sb = new StringBuilder();
        sb.AppendLine($"{cmd} http_proxy={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} https_proxy={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} all_proxy={Global.Socks5Protocol}{address}");
        sb.AppendLine("");
        sb.AppendLine($"{cmd} HTTP_PROXY={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} HTTPS_PROXY={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} ALL_PROXY={Global.Socks5Protocol}{address}");

        await SetClipboardDataInteraction.HandleSafe(sb.ToString());
    }

    private async Task AddServerViaClipboard()
    {
        AddServerViaClipboardRequested.Publish();
        await Task.Delay(1000);
    }

    private async Task AddServerViaScan()
    {
        AddServerViaScanRequested.Publish();
        await Task.Delay(1000);
    }

    private async Task UpdateSubscriptionProcess(bool blProxy)
    {
        SubscriptionsUpdateRequested.Publish(blProxy);
        await Task.Delay(1000);
    }

    public async Task RefreshServersBiz()
    {
        //display running server
        var running = await ConfigTextHandler.GetDefaultServer();
        if (running != null)
        {
            RunningServerDisplay = running.GetSummary();
            RunningServerToolTipText = GetRunningServerToolTipText(RunningServerDisplay);
        }
        else
        {
            RunningServerDisplay = ResUI.CheckServerSettings;
            RunningServerToolTipText = GetRunningServerToolTipText(RunningServerDisplay);
        }
    }

    private string GetRunningServerToolTipText(string serverInfo)
    {
        return Utils.IsLinux() ? Global.AppName : serverInfo;
    }

    public async Task<AvailabilityCheckResult?> TestServerAvailability()
    {
        var item = await ConfigTextHandler.GetDefaultServer();
        if (item == null)
        {
            SetDelayDisplay("—");
            SetTestResult(false);
            return null;
        }

        await TestServerAvailabilitySub(ResUI.Speedtesting);
        SetDelayDisplay("测试中…");
        SetTestResult(null);

        var result = await Task.Run(ConnectionHandler.RunAvailabilityCheck);
        var msg = string.Format(ResUI.TestMeOutput, result.Time, result.Ip);
        SetDelayDisplay(result.Time > 0 ? $"{result.Time} ms" : "超时");
        SetTestResult(result.Time > 0);
        if (result.Time <= 0 && IsConnected)
        {
            var others = OtherProxyApps.Find();
            if (others.Count > 0)
            {
                NoticeManager.Instance.Enqueue($"连不上可能是因为另一个代理程序也在运行（{others[0].Name}）。点「断开连接」再「一键连接」，可以帮你关掉它");
            }
        }

        var ip = result.GetValidIp();
        if (ip.IsNotEmpty())
        {
            ProfileExManager.Instance.SetTestIpInfo(item.IndexId, ip);
        }
        if (result.Time > 0)
        {
            ProfileExManager.Instance.SetTestDelay(item.IndexId, result.Time);
        }

        NoticeManager.Instance.SendMessageEx(msg);
        await TestServerAvailabilitySub(msg);
        return result;
    }

    private async Task TestServerAvailabilitySub(string msg)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            _ = TestServerAvailabilityResult(msg);
        });
        await Task.CompletedTask;
    }

    public async Task TestServerAvailabilityResult(string msg)
    {
        RunningInfoDisplay = msg;
        await Task.CompletedTask;
    }

    private void SetDelayDisplay(string text)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() => DelayDisplay = text);
    }

    private void SetTestResult(bool? ok)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            _lastTestOk = ok;
            UpdateConnectionStatus();
        });
    }

    /// <summary>Status reflects whether traffic really gets through, not just whether the proxy/TUN switches are on.</summary>
    private void UpdateConnectionStatus()
    {
        if (!IsConnected)
        {
            ConnectionState = 0;
            ConnectionStatusText = "未连接";
            return;
        }
        switch (_lastTestOk)
        {
            case true:
                ConnectionState = 2;
                ConnectionStatusText = "已连接";
                break;

            case false:
                ConnectionState = 3;
                ConnectionStatusText = "已开启，但无法连通";
                break;

            default:
                ConnectionState = 1;
                ConnectionStatusText = "连接中…";
                break;
        }
    }

    #region Quick connect

    public async Task QuickConnectToggle()
    {
        if (QuickConnectBusy)
        {
            return;
        }
        QuickConnectBusy = true;
        try
        {
            if (IsConnected)
            {
                await QuickDisconnect();
            }
            else
            {
                await QuickConnect();
            }
        }
        finally
        {
            QuickConnectBusy = false;
        }
    }

    /// <summary>One click: the routing, system proxy and TUN chosen in 高级, then reload the core once.</summary>
    private async Task QuickConnect()
    {
        await CloseOtherProxyAppsAsync();
        var ui = _config.UiItem;
        var routings = await ConfigDbQuery.RoutingItems();
        var active = routings.FirstOrDefault(t => t.IsActive == true);
        var target = ui.QuickRoutingId.IsNullOrEmpty() ? null : routings.FirstOrDefault(t => t.Id == ui.QuickRoutingId);
        // Default: "Global + direct list"; falls back to the built-in Global one if it cannot be created.
        target ??= await EnsureQuickRouting() ?? routings.FirstOrDefault(t => IsGlobalRouting(t.Remarks));
        if (target != null && active?.Id != target.Id)
        {
            _routingBeforeQuickConnect = active?.Id;
            await ConfigDbHandler.SetDefaultRouting(target);
        }

        var proxyType = Enum.IsDefined(typeof(ESysProxyType), ui.QuickProxyType) ? (ESysProxyType)ui.QuickProxyType : ESysProxyType.ForcedChange;
        _config.SystemProxyItem.SysProxyType = proxyType;

        var useTun = ui.QuickTun;
        if (useTun && !AllowEnableTun() && Utils.IsWindows())
        {
            // TUN needs administrator rights: persist the choices and restart elevated,
            // the constructor turns TUN back on when it starts as admin.
            _config.TunModeItem.EnableTun = true;
            await ConfigTextHandler.SaveConfig();
            if (await AppManager.Instance.RebootAsAdmin())
            {
                return;
            }
            // Admin prompt declined: connect with the system proxy only and say so.
            _config.TunModeItem.EnableTun = false;
            useTun = false;
            NoticeManager.Instance.Enqueue("没有获得管理员权限，TUN 没有开启：这次只用系统代理连接");
        }

        // Write config first so the reactive handlers see no change and skip their own reloads.
        if (useTun)
        {
            _config.TunModeItem.EnableTun = true;
            EnableTun = true;
        }
        await ChangeSystemProxyAsync(proxyType, true);
        SystemProxySelected = (int)proxyType;
        await RefreshRoutingsMenu();
        await ConfigTextHandler.SaveConfig();

        SetDelayDisplay("测试中…");
        NoticeManager.Instance.SendMessageEx("一键连接：已开启");
        ReloadRequested.Publish();
    }

    /// <summary>
    /// Two proxy programs with TUN / system proxy at the same time break each other ("已开启，但无法连通").
    /// Offer to close the other one before connecting; saying no connects anyway.
    /// </summary>
    private async Task CloseOtherProxyAppsAsync()
    {
        var others = OtherProxyApps.Find();
        if (others.Count == 0 || ConfirmFunc == null)
        {
            return;
        }
        Logging.SaveLog($"Other proxy apps running: {string.Join(", ", others.Select(t => $"{t.Name}#{t.Pid} {t.Path}"))}");
        var msg = $"检测到别的代理程序正在运行：\n\n{OtherProxyApps.Describe(others)}\n\n两个同时开会互相抢网络，导致连不上。\n\n点「是」帮你关掉它再连接；点「否」不关，直接连接。";
        if (!await ConfirmFunc(msg))
        {
            return;
        }
        if (!await OtherProxyApps.CloseAsync(others))
        {
            NoticeManager.Instance.Enqueue("没能关掉另一个代理程序，请手动退出它（托盘图标右键 → 退出）");
        }
    }

    /// <summary>Always: TUN off, system proxy cleared, routing back to the one used before connecting.</summary>
    private async Task QuickDisconnect()
    {
        var routings = await ConfigDbQuery.RoutingItems();
        var active = routings.FirstOrDefault(t => t.IsActive == true);
        var restore = _routingBeforeQuickConnect.IsNullOrEmpty() ? null : routings.FirstOrDefault(t => t.Id == _routingBeforeQuickConnect);
        if (restore == null && active != null && IsGlobalRouting(active.Remarks))
        {
            // Started connected (previous routing unknown): leave the global routing for a non-global one.
            restore = routings.FirstOrDefault(t => !IsGlobalRouting(t.Remarks));
        }
        if (restore != null && restore.Id != active?.Id)
        {
            await ConfigDbHandler.SetDefaultRouting(restore);
        }
        _routingBeforeQuickConnect = null;

        _config.TunModeItem.EnableTun = false;
        EnableTun = false;
        _config.SystemProxyItem.SysProxyType = ESysProxyType.ForcedClear;
        await ChangeSystemProxyAsync(ESysProxyType.ForcedClear, true);
        SystemProxySelected = (int)ESysProxyType.ForcedClear;

        await RefreshRoutingsMenu();
        await ConfigTextHandler.SaveConfig();

        SetDelayDisplay("—");
        NoticeManager.Instance.SendMessageEx("一键连接：已断开");
        ReloadRequested.Publish();
    }

    private static bool IsGlobalRouting(string? remarks)
    {
        return remarks != null
               && (remarks.Contains("Global", StringComparison.OrdinalIgnoreCase) || remarks.Contains("全局"));
    }

    #endregion Quick connect

    #region Direct list (sites that bypass the proxy in quick connect)

    private const string QuickRoutingRemarks = "一键连接(全局+直连名单)";
    private const string DirectRuleRemarks = "直连名单";
    private static readonly string[] _defaultDirectList = ["xiaohongshu.com", "xhscdn.com", "xhslink.com"];

    /// <summary>
    /// Returns the quick-connect routing, creating it on first use:
    /// the user's direct list first, then the same rules as the built-in Global routing.
    /// </summary>
    private async Task<RoutingItem?> EnsureQuickRouting()
    {
        var routings = await ConfigDbQuery.RoutingItems();
        var existing = routings.FirstOrDefault(t => t.Remarks == QuickRoutingRemarks);
        if (existing != null)
        {
            return existing;
        }

        var globalRules = JsonUtils.Deserialize<List<RulesItem>>(EmbedUtils.GetEmbedText(Global.CustomRoutingFileName + "global")) ?? [];
        var rules = new List<RulesItem> { BuildDirectRule(_defaultDirectList.ToList()) };
        rules.AddRange(globalRules);

        var item = new RoutingItem
        {
            Remarks = QuickRoutingRemarks,
            Url = string.Empty,
            Sort = routings.Count + 1,
        };
        if (await ConfigDbHandler.AddBatchRoutingRules(item, JsonUtils.Serialize(rules, false)) != 0)
        {
            return null;
        }
        await RefreshRoutingsMenu();
        return item;
    }

    private static RulesItem BuildDirectRule(List<string> domains)
    {
        return new RulesItem
        {
            Remarks = DirectRuleRemarks,
            OutboundTag = Global.DirectTag,
            Domain = domains,
            // A rule with no domains would match everything, so keep it off while the list is empty.
            Enabled = domains.Count > 0,
        };
    }

    /// <summary>
    /// "xiaohongshu.com" -> domain:xiaohongshu.com (the site and every subdomain);
    /// "xiaohongshu" (no dot) -> keyword:xiaohongshu (any domain containing it);
    /// entries that already carry a prefix (domain:, keyword:, full:, regexp:, geosite:) are kept as-is.
    /// </summary>
    public static List<string> ParseDirectList(string? text)
    {
        var result = new List<string>();
        foreach (var raw in (text ?? string.Empty).Split(['\r', '\n', ',', '，', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (line.IsNullOrEmpty() || line.StartsWith('#'))
            {
                continue;
            }
            if (line.Contains("://"))
            {
                // Pasted a full link: keep only the host.
                line = Uri.TryCreate(line, UriKind.Absolute, out var uri) ? uri.Host : line;
            }
            else if (!line.Contains(':'))
            {
                line = line.Split('/')[0];
            }
            line = line.TrimStart('*', '.');
            if (line.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && line.Count(c => c == '.') >= 2)
            {
                // www.example.com -> example.com so the whole site matches.
                line = line[4..];
            }

            string entry;
            if (line.Contains(':'))
            {
                entry = line;
            }
            else if (line.Contains('.'))
            {
                entry = $"domain:{line.ToLowerInvariant()}";
            }
            else
            {
                entry = $"keyword:{line.ToLowerInvariant()}";
            }
            if (!result.Contains(entry))
            {
                result.Add(entry);
            }
        }
        return result;
    }

    /// <summary>Inverse of <see cref="ParseDirectList"/> for display: hides the prefixes it adds itself.</summary>
    private static string FormatDirectList(IEnumerable<string>? domains)
    {
        var lines = (domains ?? []).Select(d =>
            d.StartsWith("domain:") ? d["domain:".Length..]
            : d.StartsWith("keyword:") && !d.Contains('.') ? d["keyword:".Length..]
            : d);
        return string.Join(Environment.NewLine, lines);
    }

    private async Task LoadDirectList()
    {
        var routings = await ConfigDbQuery.RoutingItems();
        var quick = routings.FirstOrDefault(t => t.Remarks == QuickRoutingRemarks);
        if (quick == null)
        {
            DirectListText = string.Join(Environment.NewLine, _defaultDirectList);
            return;
        }
        var rules = JsonUtils.Deserialize<List<RulesItem>>(quick.RuleSet) ?? [];
        DirectListText = FormatDirectList(rules.FirstOrDefault(t => t.Remarks == DirectRuleRemarks)?.Domain);
    }

    public async Task SaveDirectList()
    {
        var quick = await EnsureQuickRouting();
        if (quick == null)
        {
            NoticeManager.Instance.Enqueue("直连名单保存失败");
            return;
        }

        var domains = ParseDirectList(DirectListText);
        var rules = JsonUtils.Deserialize<List<RulesItem>>(quick.RuleSet) ?? [];
        var directRule = rules.FirstOrDefault(t => t.Remarks == DirectRuleRemarks);
        if (directRule == null)
        {
            directRule = BuildDirectRule(domains);
            directRule.Id = Utils.GetGuid(false);
            rules.Insert(0, directRule);
        }
        else
        {
            directRule.Domain = domains;
            directRule.Enabled = domains.Count > 0;
        }

        quick.RuleSet = JsonUtils.Serialize(rules, false);
        quick.RuleNum = rules.Count;
        await ConfigDbHandler.SaveRoutingItem(quick);

        DirectListText = FormatDirectList(domains);

        var active = (await ConfigDbQuery.RoutingItems()).FirstOrDefault(t => t.IsActive == true);
        if (active?.Id == quick.Id)
        {
            // Rules of the routing in use changed: regenerate the core config.
            ReloadRequested.Publish();
        }
    }

    #endregion Direct list

    #region System proxy and Routings

    private async Task SetListenerType(ESysProxyType type)
    {
        if (_config.SystemProxyItem.SysProxyType == type)
        {
            return;
        }
        _config.SystemProxyItem.SysProxyType = type;
        await ChangeSystemProxyAsync(type, true);
        NoticeManager.Instance.SendMessageEx($"{ResUI.TipChangeSystemProxy} - {_config.SystemProxyItem.SysProxyType}");

        SystemProxySelected = (int)_config.SystemProxyItem.SysProxyType;
        await ConfigTextHandler.SaveConfig();
    }

    public async Task ChangeSystemProxyAsync(ESysProxyType type, bool blChange)
    {
        await SysProxyHandler.UpdateSysProxy(_config, false);

        BlSystemProxyClear = type == ESysProxyType.ForcedClear;
        BlSystemProxySet = type == ESysProxyType.ForcedChange;
        BlSystemProxyNothing = type == ESysProxyType.Unchanged;
        BlSystemProxyPac = type == ESysProxyType.Pac;

        if (blChange)
        {
            await DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default);
        }
    }

    public async Task RefreshRoutingsMenu()
    {
        var routings = await ConfigDbQuery.RoutingItems();

        RoutingItems.ReplaceRange(routings);

        SelectedRouting = routings.FirstOrDefault(t => t.IsActive == true);
    }

    private async Task RoutingSelectedChangedAsync()
    {
        if (SelectedRouting == null)
        {
            return;
        }

        var item = await ConfigDbQuery.GetRoutingItem(SelectedRouting?.Id);
        if (item is null)
        {
            return;
        }

        if (await ConfigDbHandler.SetDefaultRouting(item) == 0)
        {
            NoticeManager.Instance.SendMessageEx(ResUI.TipChangeRouting);
            ReloadRequested.Publish();
            await DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default);
        }
    }

    private async Task DoSystemProxySelected()
    {
        if (_config.SystemProxyItem.SysProxyType == (ESysProxyType)SystemProxySelected)
        {
            return;
        }
        await SetListenerType((ESysProxyType)SystemProxySelected);
    }

    private async Task DoEnableTun()
    {
        if (_config.TunModeItem.EnableTun == EnableTun)
        {
            return;
        }

        _config.TunModeItem.EnableTun = EnableTun;

        if (EnableTun && AllowEnableTun() == false)
        {
            // When running as a non-administrator, reboot to administrator mode
            if (Utils.IsWindows())
            {
                _config.TunModeItem.EnableTun = false;
                if (!await AppManager.Instance.RebootAsAdmin())
                {
                    EnableTun = false;
                    NoticeManager.Instance.Enqueue("没有获得管理员权限，TUN 没有开启");
                }
                return;
            }
            else
            {
                var password = await PasswordInputInteraction.HandleSafe(RxVoid.Default);
                if (password.IsNullOrEmpty())
                {
                    _config.TunModeItem.EnableTun = false;
                    return;
                }
            }
        }

        await ConfigTextHandler.SaveConfig();
        ReloadRequested.Publish();
    }

    private bool AllowEnableTun()
    {
        if (Utils.IsWindows())
        {
            return Utils.IsAdministrator();
        }
        else if (Utils.IsLinux())
        {
            return AppManager.Instance.LinuxSudoPwd.IsNotEmpty();
        }
        else if (Utils.IsMacOS())
        {
            return AppManager.Instance.LinuxSudoPwd.IsNotEmpty();
        }
        return false;
    }

    #endregion System proxy and Routings

    #region UI

    public async Task InboundDisplayStatus()
    {
        StringBuilder sb = new();
        sb.Append($"[{EInboundProtocol.mixed}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}");
        if (_config.Inbound.First().SecondLocalPortEnabled)
        {
            sb.Append($",{AppManager.Instance.GetLocalPort(EInboundProtocol.socks2)}");
        }
        sb.Append(']');
        InboundDisplay = $"{ResUI.LabLocal}:{sb}";

        if (_config.Inbound.First().AllowLANConn)
        {
            var lan = _config.Inbound.First().NewPort4LAN
                ? $"[{EInboundProtocol.mixed}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks3)}]"
                : $"[{EInboundProtocol.mixed}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}]";
            InboundLanDisplay = $"{ResUI.LabLAN}:{lan}";
        }
        else
        {
            InboundLanDisplay = $"{ResUI.LabLAN}:{Global.None}";
        }
        await Task.CompletedTask;
    }

    public async Task UpdateStatistics(ServerSpeedItem update)
    {
        if (!_config.GuiItem.DisplayRealTimeSpeed)
        {
            return;
        }

        try
        {
            if (AppManager.Instance.IsRunningCore(ECoreType.sing_box))
            {
                SpeedProxyDisplay = string.Format(ResUI.SpeedDisplayText, EInboundProtocol.mixed, Utils.HumanFy(update.ProxyUp), Utils.HumanFy(update.ProxyDown));
                SpeedDirectDisplay = string.Empty;
            }
            else
            {
                SpeedProxyDisplay = string.Format(ResUI.SpeedDisplayText, Global.ProxyTag, Utils.HumanFy(update.ProxyUp), Utils.HumanFy(update.ProxyDown));
                SpeedDirectDisplay = string.Format(ResUI.SpeedDisplayText, Global.DirectTag, Utils.HumanFy(update.DirectUp), Utils.HumanFy(update.DirectDown));
            }
        }
        catch
        {
        }
        await Task.CompletedTask;
    }

    #endregion UI
}
