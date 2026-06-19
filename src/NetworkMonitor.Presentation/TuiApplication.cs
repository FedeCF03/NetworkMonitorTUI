using NetworkMonitor.Core.Models;
using Terminal.Gui;

namespace NetworkMonitor.Presentation;

public class TuiApplication
{
    private readonly INetworkViewService _service;
    private readonly MonitorConfig _config;

    private TabView? _tabView;
    private StatusBar? _statusBar;
    private StatusItem _captureStatusItem = new(Key.Null, "", null);
    private StatusItem _deviceCountItem = new(Key.Null, "", null);
    private StatusItem _anomalyCountItem = new(Key.Null, "", null);

    private ListView? _dashboardAnomalyList;
    private Label? _lblDeviceCount;
    private Label? _lblAnomalyCount;
    private Label? _lblTrafficLastHour;
    private Label? _lblCaptureStatus;
    private Label? _lblAnalyzerStatus;

    private ListView? _deviceListView;
    private ListView? _trafficListView;
    private ListView? _dnsListView;
    private ListView? _anomalyListView;

    public TuiApplication(INetworkViewService service, MonitorConfig config)
    {
        _service = service;
        _config = config;
    }

    public void Run()
    {
        Application.Init();

        var top = Application.Top;

        var menu = new MenuBar(new MenuBarItem[]
        {
            new MenuBarItem("_Archivo", new MenuItem[]
            {
                new MenuItem("_Iniciar captura", "", OnStartCapture),
                new MenuItem("_Detener captura", "", OnStopCapture),
                null,
                new MenuItem("Seleccionar _interfaz", "", OnSelectInterface),
                null,
                new MenuItem("_Salir", "", OnQuit)
            }),
            new MenuBarItem("_Ver", new MenuItem[]
            {
                new MenuItem("_Dashboard", "", () => SwitchTab("Dashboard")),
                new MenuItem("_Dispositivos", "", () => SwitchTab("Dispositivos")),
                new MenuItem("_Trafico", "", () => SwitchTab("Trafico")),
                new MenuItem("_DNS", "", () => SwitchTab("DNS")),
                new MenuItem("_Anomalias", "", () => SwitchTab("Anomalias")),
            }),
            new MenuBarItem("_Ayuda", new MenuItem[]
            {
                new MenuItem("_Acerca de", "", OnAbout)
            })
        });

        _statusBar = new StatusBar(new[]
        {
            _captureStatusItem,
            _deviceCountItem,
            _anomalyCountItem,
            new StatusItem(Key.CtrlMask | Key.Q, "~Ctrl+Q~ Salir", OnQuit),
        });

        _tabView = new TabView
        {
            X = 0,
            Y = 1,
            Width = Dim.Fill(),
            Height = Dim.Fill() - 1
        };

        BuildDashboardTab();
        BuildDevicesTab();
        BuildTrafficTab();
        BuildDnsTab();
        BuildAnomaliesTab();

        top.Add(menu, _tabView, _statusBar);

        Application.MainLoop.AddTimeout(TimeSpan.FromSeconds(_config.RefreshIntervalSeconds), RefreshData);

        Application.Run();
        Application.Shutdown();
    }

    private void BuildDashboardTab()
    {
        var tab = new TabView.Tab("Dashboard", new View());

        var frame = new FrameView("Estado del Sistema")
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 10
        };

        _lblCaptureStatus = new Label("Captura: Detenida") { X = 1, Y = 0 };
        _lblAnalyzerStatus = new Label("Analizador: Detenido") { X = 1, Y = 1 };
        _lblDeviceCount = new Label("Dispositivos: 0") { X = 1, Y = 2 };
        _lblAnomalyCount = new Label("Anomalias: 0") { X = 1, Y = 3 };
        _lblTrafficLastHour = new Label("Paquetes (ult. hora): 0") { X = 1, Y = 4 };

        frame.Add(_lblCaptureStatus, _lblAnalyzerStatus, _lblDeviceCount, _lblAnomalyCount, _lblTrafficLastHour);
        tab.View.Add(frame);

        var anomalyFrame = new FrameView("Anomalias Recientes")
        {
            X = 0,
            Y = 10,
            Width = Dim.Fill(),
            Height = Dim.Fill()
        };

        _dashboardAnomalyList = new ListView()
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill()
        };

        anomalyFrame.Add(_dashboardAnomalyList);
        tab.View.Add(anomalyFrame);

        _tabView!.AddTab(tab, false);
    }

    private void BuildDevicesTab()
    {
        var tab = new TabView.Tab("Dispositivos", new View());

        _deviceListView = new ListView()
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill() - 1
        };

        var markKnownBtn = new Button("Marcar como conocido")
        {
            X = 0,
            Y = Pos.Bottom(_deviceListView),
            Width = 30
        };
        markKnownBtn.Clicked += OnMarkDeviceKnown;

        tab.View.Add(_deviceListView, markKnownBtn);
        _tabView!.AddTab(tab, false);
    }

    private void BuildTrafficTab()
    {
        var tab = new TabView.Tab("Trafico", new View());

        _trafficListView = new ListView()
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill()
        };

        tab.View.Add(_trafficListView);
        _tabView!.AddTab(tab, false);
    }

    private void BuildDnsTab()
    {
        var tab = new TabView.Tab("DNS", new View());

        _dnsListView = new ListView()
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill()
        };

        tab.View.Add(_dnsListView);
        _tabView!.AddTab(tab, false);
    }

    private void BuildAnomaliesTab()
    {
        var tab = new TabView.Tab("Anomalias", new View());

        _anomalyListView = new ListView()
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill() - 1
        };

        var ackBtn = new Button("Reconocer anomalia")
        {
            X = 0,
            Y = Pos.Bottom(_anomalyListView),
            Width = 25
        };
        ackBtn.Clicked += OnAcknowledgeAnomaly;

        tab.View.Add(_anomalyListView, ackBtn);
        _tabView!.AddTab(tab, false);
    }

    private bool RefreshData(MainLoop unused)
    {
        try
        {
            var devices = _service.GetDevices();
            var anomalies = _service.GetRecentAnomalies(50);
            var traffic = _service.GetRecentTraffic(100);
            var dnsQueries = _service.GetRecentDnsQueries(100);
            var trafficCount = _service.GetTrafficCount(1);
            var unackCount = _service.GetAnomalyCount(unacknowledgedOnly: true);

            _lblDeviceCount!.Text = $"Dispositivos: {devices.Count}";
            _lblAnomalyCount!.Text = $"Anomalias: {anomalies.Count} ({unackCount} nuevas)";
            _lblTrafficLastHour!.Text = $"Paquetes (ult. hora): {trafficCount}";
            _lblCaptureStatus!.Text = _service.IsCapturing ? "Captura: Activa" : "Captura: Detenida";
            _lblAnalyzerStatus!.Text = _service.IsCapturing ? "Analizador: Activo" : "Analizador: Detenido";

            var anomalyStrings = anomalies
                .Take(20)
                .Select(a =>
                {
                    var severity = a.Severity switch
                    {
                        AnomalySeverity.CRITICAL => "CRIT",
                        AnomalySeverity.HIGH => "HIGH",
                        AnomalySeverity.MEDIUM => "MED ",
                        AnomalySeverity.LOW => "LOW ",
                        _ => "????"
                    };
                    var ack = a.Acknowledged ? "OK" : "!!";
                    return $"[{severity}] [{ack}] {a.Timestamp:HH:mm:ss} {a.AnomalyType} - {a.Description}";
                })
                .ToList();

            _dashboardAnomalyList!.SetSource(anomalyStrings);

            var deviceStrings = devices.Select(d =>
            {
                var known = d.IsKnown ? "Conocido" : "Desconocido";
                return $"{d.MacAddress,-18} {d.IpAddress ?? "N/A",-16} {d.Hostname ?? "N/A",-15} {known,-14} {d.LastSeen:HH:mm:ss}";
            }).ToList();

            deviceStrings.Insert(0, "MAC                IP              Hostname         Estado          Ult. visto");
            deviceStrings.Insert(1, new string('-', 95));
            _deviceListView!.SetSource(deviceStrings);

            var trafficStrings = traffic.Select(t =>
                $"{t.Timestamp:HH:mm:ss} {t.Protocol,-5} {t.SrcIp,-16}:{t.SrcPort,-5} -> {t.DstIp,-16}:{t.DstPort,-5} {t.PacketSize}B"
            ).ToList();

            trafficStrings.Insert(0, "Hora    Prot  Origen                          Destino                         Tam");
            trafficStrings.Insert(1, new string('-', 100));
            _trafficListView!.SetSource(trafficStrings);

            var dnsStrings = dnsQueries.Select(d =>
            {
                var susp = d.IsSuspicious ? "SOSPECHOSO" : "Normal   ";
                return $"{d.Timestamp:HH:mm:ss} {d.SrcIp,-16} {d.QueryDomain,-40} {d.QueryType,-5} {susp}";
            }).ToList();

            dnsStrings.Insert(0, "Hora    IP              Dominio                                    Tipo  Estado");
            dnsStrings.Insert(1, new string('-', 96));
            _dnsListView!.SetSource(dnsStrings);

            var anomalyDetailStrings = anomalies.Select(a =>
            {
                var severity = a.Severity switch
                {
                    AnomalySeverity.CRITICAL => "CRITICAL",
                    AnomalySeverity.HIGH => "HIGH    ",
                    AnomalySeverity.MEDIUM => "MEDIUM  ",
                    AnomalySeverity.LOW => "LOW     ",
                    _ => "UNKNOWN "
                };
                var ack = a.Acknowledged ? "[OK]" : "[!!]";
                return $"{ack} [{severity}] {a.Timestamp:yyyy-MM-dd HH:mm:ss} {a.AnomalyType,-20} {a.Description}";
            }).ToList();

            anomalyDetailStrings.Insert(0, "     Severidad  Fecha/Hora           Tipo                 Descripcion");
            anomalyDetailStrings.Insert(1, new string('-', 100));
            _anomalyListView!.SetSource(anomalyDetailStrings);

            _captureStatusItem.Title = _service.IsCapturing ? "Captura: ACTIVA" : "Captura: DETENIDA";
            _deviceCountItem.Title = $"Dispositivos: {devices.Count}";
            _anomalyCountItem.Title = $"Anomalias: {anomalies.Count}";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error actualizando UI: {ex.Message}");
        }

        return true;
    }

    private void OnStartCapture()
    {
        if (_service.IsCapturing) return;
        _service.StartCapture();
    }

    private void OnStopCapture()
    {
        if (!_service.IsCapturing) return;
        _service.StopCapture();
    }

    private void OnSelectInterface()
    {
        var interfaces = _service.GetAvailableInterfaces();
        if (interfaces.Count == 0)
        {
            MessageBox.ErrorQuery("Error", "No se encontraron interfaces de red", "OK");
            return;
        }

        var radioItems = interfaces.Select(i =>
            string.IsNullOrEmpty(i.Description) ? i.Name : $"{i.Name} - {i.Description}"
        ).Select(s => NStack.ustring.Make(s)).ToArray();

        var radio = new RadioGroup(radioItems) { X = 1, Y = 1, Width = Dim.Fill() - 1, Height = Dim.Fill() - 4 };

        var dialog = new Dialog("Seleccionar Interfaz", 60, 20);
        dialog.Add(radio);

        var okBtn = new Button("OK", true) { X = Pos.Center() - 10, Y = Pos.Bottom(dialog) - 3 };
        var cancelBtn = new Button("Cancelar") { X = Pos.Center() + 4, Y = Pos.Bottom(dialog) - 3 };

        var confirmed = false;
        okBtn.Clicked += () => { confirmed = true; Application.RequestStop(); };
        cancelBtn.Clicked += () => { Application.RequestStop(); };

        dialog.AddButton(okBtn);
        dialog.AddButton(cancelBtn);

        Application.Run(dialog);

        if (confirmed)
        {
            var selected = radio.SelectedItem;
            if (selected >= 0 && selected < interfaces.Count)
            {
                _service.SelectInterface(interfaces[selected].Name);
                MessageBox.Query("Interfaz", $"Interfaz seleccionada: {interfaces[selected].Name}", "OK");
            }
        }
    }

    private void OnMarkDeviceKnown()
    {
        if (_deviceListView == null) return;

        var selectedIndex = _deviceListView.SelectedItem;
        if (selectedIndex <= 1) return;

        var devices = _service.GetDevices();
        var deviceIndex = selectedIndex - 2;

        if (deviceIndex >= 0 && deviceIndex < devices.Count)
        {
            _service.MarkDeviceKnown(devices[deviceIndex].MacAddress);
            RefreshData(Application.MainLoop);
        }
    }

    private void OnAcknowledgeAnomaly()
    {
        if (_anomalyListView == null) return;

        var selectedIndex = _anomalyListView.SelectedItem;
        if (selectedIndex <= 1) return;

        var anomalies = _service.GetRecentAnomalies(50);
        var anomalyIndex = selectedIndex - 2;

        if (anomalyIndex >= 0 && anomalyIndex < anomalies.Count)
        {
            _service.AcknowledgeAnomaly(anomalies[anomalyIndex].Id);
            RefreshData(Application.MainLoop);
        }
    }

    private void OnAbout()
    {
        MessageBox.Query("Acerca de", "Network Monitor v1.0\n\nMonitor de trafico de red con deteccion de anomalias.\n\nCaptura paquetes, detecta dispositivos, analiza DNS\ny alerta sobre actividad sospechosa.", "OK");
    }

    private void SwitchTab(string tabName)
    {
        if (_tabView == null) return;
        var tab = _tabView.Tabs.FirstOrDefault(t => t.Text.ToString() == tabName);
        if (tab != null)
            _tabView.SelectedTab = tab;
    }

    private void OnQuit()
    {
        _service.StopCapture();
        Application.RequestStop();
    }
}