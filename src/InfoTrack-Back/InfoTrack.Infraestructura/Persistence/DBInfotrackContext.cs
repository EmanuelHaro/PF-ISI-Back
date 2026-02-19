using Microsoft.EntityFrameworkCore;
using InfoTrack.Infraestructura.Persistence.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Persistence
{
    public class DBInfotrackContext: DbContext
    {
        public DBInfotrackContext(DbContextOptions<DBInfotrackContext> Options): base(Options)
        {
                
        }

        public DbSet<EstadoTurnoDTO> EstadoTurnos { get; set; }
        public DbSet<FilaVirtualDTO> FilasVirtuales { get; set; }
        public DbSet<TurnoDTO> Turnos { get; set; }
        public DbSet<TramiteDTO> Tramites { get; set; }
        public DbSet<UsuarioDTO> Usuarios { get; set; }
        public DbSet<NotificacionDTO> Notificaciones { get; set; }
        public DbSet<RefreshTokenDTO> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<EstadoTurnoDTO>().ToTable("EstadoTurno");
            modelBuilder.Entity<FilaVirtualDTO>().ToTable("FilaVirtual");
            modelBuilder.Entity<TurnoDTO>().ToTable("Turno");
            modelBuilder.Entity<TramiteDTO>().ToTable("Tramite");
            modelBuilder.Entity<UsuarioDTO>().ToTable("Usuario");
            modelBuilder.Entity<NotificacionDTO>().ToTable("Notificacion");
            modelBuilder.Entity<RefreshTokenDTO>().ToTable("RefreshToken");
            modelBuilder.Entity<RefreshTokenDTO>()
                .HasIndex(r => r.TokenHash)
                .IsUnique();

            // Persist timestamps in UTC. Defaults cover inserts done outside the app.
            modelBuilder.Entity<TurnoDTO>()
                .Property(t => t.FechaDeCreacion)
                .HasDefaultValueSql("SYSUTCDATETIME()");
            modelBuilder.Entity<TurnoDTO>()
                .Property(t => t.FechaUltimaModificacion)
                .HasDefaultValueSql("SYSUTCDATETIME()");
            modelBuilder.Entity<NotificacionDTO>()
                .Property(n => n.FechaEnvio)
                .HasDefaultValueSql("SYSUTCDATETIME()");
        }
    }
}
