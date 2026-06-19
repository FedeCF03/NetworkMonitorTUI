using NetworkMonitor.Infrastructure.Data;
using NetworkMonitor.Core.Models;
using PacketDotNet;
using SharpPcap;

namespace NetworkMonitor.Capture;

public class PacketCapture : IDisposable
{
    private readonly DeviceRepository _devices;
    private readonly TrafficLogRepository _traffic;
    private readonly DnsQueryRepository _dns;
    private readonly string? _interfaceName;
    private ICaptureDevice? _device;
    private volatile bool _running;
    private Thread? _captureThread;

    public PacketCapture(DeviceRepository devices, TrafficLogRepository traffic, DnsQueryRepository dns, string? interfaceName = null)
    {
        _devices = devices;
        _traffic = traffic;
        _dns = dns;
        _interfaceName = interfaceName;
    }

    public List<(string Name, string Description)> GetAvailableInterfaces()
    {
        var devices = CaptureDeviceList.Instance;
        return devices.Select(d => (d.Name, d.Description ?? "")).ToList();
    }

    public bool IsRunning => _running;

    public void Start()
    {
        var devices = CaptureDeviceList.Instance;

        if (devices.Count < 1)
        {
            Console.WriteLine("[!] No se encontraron interfaces de red");
            return;
        }

        _device = _interfaceName != null
            ? devices.FirstOrDefault(d => d.Name == _interfaceName || d.Description?.Contains(_interfaceName) == true)
            : devices[0];

        if (_device == null)
        {
            Console.WriteLine($"[!] No se encontró la interfaz: {_interfaceName}");
            Console.WriteLine("[*] Interfaces disponibles:");
            foreach (var d in devices)
                Console.WriteLine($"    - {d.Name}: {d.Description}");
            return;
        }

        _running = true;
        _captureThread = new Thread(CaptureLoop) { IsBackground = true };
        _captureThread.Start();

        Console.WriteLine($"[*] Captura iniciada en: {_device.Name} ({_device.Description})");
    }

    public void Stop()
    {
        _running = false;
        try
        {
            _device?.StopCapture();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error deteniendo captura: {ex.Message}");
        }
        _captureThread?.Join(TimeSpan.FromSeconds(5));
        Console.WriteLine("[*] Captura detenida");
    }

    private void CaptureLoop()
    {
        try
        {
            _device!.Open(DeviceModes.Promiscuous);
            _device.OnPacketArrival += OnPacketArrival;
            _device.StartCapture();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error en captura: {ex.Message}");
            Console.WriteLine("[!] Asegúrate de ejecutar con permisos de administrador/root");
        }
    }

    private void OnPacketArrival(object sender, SharpPcap.PacketCapture e)
    {
        if (!_running) return;

        try
        {
            var rawCapture = e.GetPacket();
            var packet = Packet.ParsePacket(rawCapture.LinkLayerType, rawCapture.Data);

            ProcessPacket(packet);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error procesando paquete: {ex.Message}");
        }
    }

    private void ProcessPacket(Packet packet)
    {
        var ethernet = packet.Extract<EthernetPacket>();
        var arp = packet.Extract<ArpPacket>();
        var ipv4 = packet.Extract<IPv4Packet>();
        var ipv6 = packet.Extract<IPv6Packet>();

        if (arp != null)
        {
            ProcessArp(arp);
        }

        if (ipv4 != null)
        {
            ProcessIp(ipv4.SourceAddress.ToString(), ipv4.DestinationAddress.ToString(),
                ipv4.TotalLength, ipv4, ethernet);
        }
        else if (ipv6 != null)
        {
            var tcp6 = ipv6.Extract<TcpPacket>();
            var udp6 = ipv6.Extract<UdpPacket>();
            var protocol = "OTHER6";
            var srcPort = 0;
            var dstPort = 0;

            if (tcp6 != null)
            {
                protocol = "TCP6";
                srcPort = tcp6.SourcePort;
                dstPort = tcp6.DestinationPort;
            }
            else if (udp6 != null)
            {
                protocol = "UDP6";
                srcPort = udp6.SourcePort;
                dstPort = udp6.DestinationPort;
            }

            var mac = ethernet?.SourceHardwareAddress.ToString();
            if (mac != null)
                _devices.UpdateSeen(mac, ipv6.SourceAddress.ToString());

            _traffic.Log(ipv6.SourceAddress.ToString(), ipv6.DestinationAddress.ToString(),
                srcPort, dstPort, protocol, ipv6.PayloadLength, mac);

            if (udp6 != null && (udp6.DestinationPort == 53 || udp6.SourcePort == 53))
                ProcessDns(udp6, ipv6.SourceAddress.ToString());
        }
    }

    private void ProcessArp(ArpPacket arp)
    {
        var mac = arp.SenderHardwareAddress.ToString();
        var ip = arp.SenderProtocolAddress.ToString();

        if (!_devices.IsKnown(mac))
        {
            _devices.Add(mac, ip);
            Console.WriteLine($"\n[+] NUEVO DISPOSITIVO: {mac} ({ip})");
        }
    }

    private void ProcessIp(string srcIp, string dstIp, int totalLength, IPv4Packet ip, EthernetPacket? ethernet)
    {
        var protocol = "OTHER";
        var srcPort = 0;
        var dstPort = 0;

        var tcp = ip.Extract<TcpPacket>();
        var udp = ip.Extract<UdpPacket>();

        if (tcp != null)
        {
            protocol = "TCP";
            srcPort = tcp.SourcePort;
            dstPort = tcp.DestinationPort;
        }
        else if (udp != null)
        {
            protocol = "UDP";
            srcPort = udp.SourcePort;
            dstPort = udp.DestinationPort;
        }

        var mac = ethernet?.SourceHardwareAddress.ToString();

        if (mac != null)
        {
            _devices.UpdateSeen(mac, srcIp);
        }

        _traffic.Log(srcIp, dstIp, srcPort, dstPort, protocol, totalLength, mac);

        if (udp != null && (udp.DestinationPort == 53 || udp.SourcePort == 53))
            ProcessDns(udp, srcIp);
    }

    private void ProcessDns(UdpPacket udp, string srcIp)
    {
        try
        {
            var payload = udp.PayloadData;
            if (payload == null || payload.Length < 12) return;

            var flags = (payload[2] << 8) | payload[3];
            var isQuery = (flags & 0x8000) == 0;

            if (!isQuery) return;

            var qdcount = (payload[4] << 8) | payload[5];
            if (qdcount == 0) return;

            var offset = 12;
            var domain = ParseDnsName(payload, ref offset);
            if (string.IsNullOrEmpty(domain)) return;

            var queryType = "A";
            if (offset + 2 <= payload.Length)
            {
                var qtype = (payload[offset] << 8) | payload[offset + 1];
                queryType = qtype switch
                {
                    1 => "A",
                    28 => "AAAA",
                    5 => "CNAME",
                    15 => "MX",
                    16 => "TXT",
                    2 => "NS",
                    12 => "PTR",
                    _ => qtype.ToString()
                };
            }

            var isSuspicious = SuspiciousPatterns.IsDomainSuspicious(domain);
            _dns.Log(srcIp, domain, queryType, isSuspicious);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error procesando DNS: {ex.Message}");
        }
    }

    private string ParseDnsName(byte[] data, ref int offset)
    {
        var parts = new List<string>();

        while (offset < data.Length)
        {
            var length = data[offset];
            if (length == 0)
            {
                offset++;
                break;
            }

            if ((length & 0xC0) == 0xC0)
            {
                offset += 2;
                break;
            }

            offset++;
            if (offset + length > data.Length) break;

            parts.Add(System.Text.Encoding.ASCII.GetString(data, offset, length));
            offset += length;
        }

        return string.Join(".", parts);
    }

    public void Dispose()
    {
        Stop();
        _device?.Close();
    }
}