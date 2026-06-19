using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public class NetworkMonitorDbContext : DbContext
{
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<TrafficLog> TrafficLogs => Set<TrafficLog>();
    public DbSet<DnsQuery> DnsQueries => Set<DnsQuery>();
    public DbSet<Anomaly> Anomalies => Set<Anomaly>();

    public NetworkMonitorDbContext(DbContextOptions<NetworkMonitorDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Device>(entity =>
        {
            entity.ToTable("devices");
            entity.HasKey(d => d.MacAddress);
            entity.Property(d => d.MacAddress).HasColumnName("mac_address");
            entity.Property(d => d.IpAddress).HasColumnName("ip_address");
            entity.Property(d => d.Hostname).HasColumnName("hostname");
            entity.Property(d => d.FirstSeen).HasColumnName("first_seen");
            entity.Property(d => d.LastSeen).HasColumnName("last_seen");
            entity.Property(d => d.IsKnown).HasColumnName("is_known");
        });

        modelBuilder.Entity<TrafficLog>(entity =>
        {
            entity.ToTable("traffic_logs");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).ValueGeneratedOnAdd();
            entity.Property(t => t.Timestamp).HasColumnName("timestamp");
            entity.Property(t => t.SrcIp).HasColumnName("src_ip");
            entity.Property(t => t.DstIp).HasColumnName("dst_ip");
            entity.Property(t => t.SrcPort).HasColumnName("src_port");
            entity.Property(t => t.DstPort).HasColumnName("dst_port");
            entity.Property(t => t.Protocol).HasColumnName("protocol");
            entity.Property(t => t.PacketSize).HasColumnName("packet_size");
            entity.Property(t => t.MacAddress).HasColumnName("mac_address");
        });

        modelBuilder.Entity<DnsQuery>(entity =>
        {
            entity.ToTable("dns_queries");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Id).ValueGeneratedOnAdd();
            entity.Property(d => d.Timestamp).HasColumnName("timestamp");
            entity.Property(d => d.SrcIp).HasColumnName("src_ip");
            entity.Property(d => d.QueryDomain).HasColumnName("query_domain");
            entity.Property(d => d.QueryType).HasColumnName("query_type");
            entity.Property(d => d.IsSuspicious).HasColumnName("is_suspicious");
        });

        modelBuilder.Entity<Anomaly>(entity =>
        {
            entity.ToTable("anomalies");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).ValueGeneratedOnAdd();
            entity.Property(a => a.Timestamp).HasColumnName("timestamp");
            entity.Property(a => a.AnomalyType).HasColumnName("anomaly_type");
            entity.Property(a => a.Severity).HasColumnName("severity")
                .HasConversion<string>();
            entity.Property(a => a.Description).HasColumnName("description");
            entity.Property(a => a.DeviceMac).HasColumnName("device_mac");
            entity.Property(a => a.DeviceIp).HasColumnName("device_ip");
            entity.Property(a => a.Details).HasColumnName("details");
            entity.Property(a => a.Acknowledged).HasColumnName("acknowledged");
        });
    }
}