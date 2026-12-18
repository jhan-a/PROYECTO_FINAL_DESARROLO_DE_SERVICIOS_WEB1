using Microsoft.EntityFrameworkCore;
using ProyectoFinalDSW1.Models;

namespace ProyectoFinalDSW1.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Vehiculo> Vehiculos { get; set; }
        public DbSet<Servicio> Servicios { get; set; }
        public DbSet<Repuesto> Repuestos { get; set; }
        public DbSet<OrdenTrabajo> OrdenesTrabajo { get; set; }
        public DbSet<DetalleOrden> DetallesOrden { get; set; }
        public DbSet<MensajeChat> MensajesChat { get; set; }
        public DbSet<MensajeDirecto> MensajesDirectos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Nombres de tablas fijos (los usan los procedimientos almacenados)
            modelBuilder.Entity<Usuario>().ToTable("Usuarios");
            modelBuilder.Entity<Cliente>().ToTable("Clientes");
            modelBuilder.Entity<Vehiculo>().ToTable("Vehiculos");
            modelBuilder.Entity<Servicio>().ToTable("Servicios");
            modelBuilder.Entity<Repuesto>().ToTable("Repuestos");
            modelBuilder.Entity<OrdenTrabajo>().ToTable("OrdenesTrabajo");
            modelBuilder.Entity<DetalleOrden>().ToTable("DetallesOrden");
            modelBuilder.Entity<MensajeChat>().ToTable("MensajesChat");
            modelBuilder.Entity<MensajeDirecto>().ToTable("MensajesDirectos");

            // Datos únicos
            modelBuilder.Entity<Usuario>().HasIndex(u => u.Correo).IsUnique();
            modelBuilder.Entity<Cliente>().HasIndex(c => c.Dni).IsUnique();
            modelBuilder.Entity<Vehiculo>().HasIndex(v => v.Placa).IsUnique();

            // El enlace del chat del cliente se busca por su token, así que debe ser único
            modelBuilder.Entity<OrdenTrabajo>().HasIndex(o => o.TokenChat).IsUnique();

            // Las órdenes que ya existen reciben un token distinto cada una al crear la columna
            // (sin esto todas quedarían con 000...0 y el índice único fallaría en la migración)
            modelBuilder.Entity<OrdenTrabajo>().Property(o => o.TokenChat).HasDefaultValueSql("NEWID()");

            // Chat general: el enlace del cliente se busca por su token (único). Los clientes que ya existen
            // reciben un token distinto cada uno al crear la columna.
            modelBuilder.Entity<Cliente>().HasIndex(c => c.TokenChat).IsUnique();
            modelBuilder.Entity<Cliente>().Property(c => c.TokenChat).HasDefaultValueSql("NEWID()");
            modelBuilder.Entity<MensajeDirecto>().HasIndex(m => new { m.ClienteId, m.Id });

            // Para traer rápido los mensajes nuevos de una orden (WHERE OrdenTrabajoId = x AND Id > y)
            modelBuilder.Entity<MensajeChat>().HasIndex(m => new { m.OrdenTrabajoId, m.Id });

            // Relaciones (sin borrado en cascada, para no perder historial)
            modelBuilder.Entity<Vehiculo>()
                .HasOne(v => v.Cliente)
                .WithMany(c => c.Vehiculos)
                .HasForeignKey(v => v.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrdenTrabajo>()
                .HasOne(o => o.Vehiculo)
                .WithMany(v => v.Ordenes)
                .HasForeignKey(o => o.VehiculoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrdenTrabajo>()
                .HasOne(o => o.Mecanico)
                .WithMany()
                .HasForeignKey(o => o.MecanicoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DetalleOrden>()
                .HasOne(d => d.OrdenTrabajo)
                .WithMany(o => o.Detalles)
                .HasForeignKey(d => d.OrdenTrabajoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DetalleOrden>()
                .HasOne(d => d.Servicio)
                .WithMany()
                .HasForeignKey(d => d.ServicioId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DetalleOrden>()
                .HasOne(d => d.Repuesto)
                .WithMany()
                .HasForeignKey(d => d.RepuestoId)
                .OnDelete(DeleteBehavior.Restrict);

            // Los mensajes se borran junto con su orden (el chat no tiene sentido sin ella)
            modelBuilder.Entity<MensajeChat>()
                .HasOne(m => m.OrdenTrabajo)
                .WithMany(o => o.Mensajes)
                .HasForeignKey(m => m.OrdenTrabajoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MensajeDirecto>()
                .HasOne(m => m.Cliente)
                .WithMany()
                .HasForeignKey(m => m.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
