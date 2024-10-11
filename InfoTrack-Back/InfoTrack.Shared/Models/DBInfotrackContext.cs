using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Shared.Models
{
    public class DBInfotrackContext: DbContext
    {
        public DBInfotrackContext(DbContextOptions<DBInfotrackContext> Options): base(Options)
        {
                
        }

        public DbSet<EstadoTurno> EstadoTurnos { get; set; }
        public DbSet<FilaVirtual> FilasVirtuales { get; set; }
        public DbSet<Turno> Turnos { get; set; }
        public DbSet<Tramite> Tramites { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Notificacion> Notificaciones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<EstadoTurno>().ToTable("EstadoTurno");
            modelBuilder.Entity<FilaVirtual>().ToTable("FilaVirtual");
            modelBuilder.Entity<Turno>().ToTable("Turno");
            modelBuilder.Entity<Tramite>().ToTable("Tramite");
            modelBuilder.Entity<Usuario>().ToTable("Usuario");
            modelBuilder.Entity<Notificacion>().ToTable("Notificacion");
        }
    }
}
