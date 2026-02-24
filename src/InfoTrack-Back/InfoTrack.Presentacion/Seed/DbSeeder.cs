using Microsoft.Extensions.Configuration;
using InfoTrack.Utilities;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Presentacion.Seed
{
    public static class DbSeeder
    {
        public static void SeedAdminUser(DBInfotrackContext context, IConfiguration config)
        {
            var seedEnabled = config.GetValue<bool?>("SeedAdmin:Enabled") ?? false;
            if (!seedEnabled)
            {
                return;
            }

            var username = config.GetValue<string>("SeedAdmin:Username");
            var password = config.GetValue<string>("SeedAdmin:Password");

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "SeedAdmin is enabled but SeedAdmin:Username/SeedAdmin:Password are missing.");
            }

            var exists = context.Usuarios.AsNoTracking().Any(u => u.Username == username);
            if (exists)
            {
                return;
            }

            context.Usuarios.Add(new UsuarioDTO
            {
                Username = username,
                Contraseña = PasswordHasher.HashForStorage(password)
            });
            context.SaveChanges();
        }

        public static void SeedTramites(DBInfotrackContext context)
        {
            // 1. Definimos todos los trámites que la app necesita para funcionar
            var tramitesDeseados = new List<string>
            {
                "Inscripción fuera de termino",
                "Cambio de comisión",
                "Cambio de extensión áulica",
                "Cambio de carrera",
                "Cambio de plan de estudio",
                "Ingreso por equivalencia",
                "Reconocimiento de equivalencia",
                "Pase de facultad",
                "Recursado de materias",
                "Aplicación de art. 5.3.1",
                "Justificación de inasistencia",
                "Excepción al regimen de correlativas",
                "Ampliación de cupo",
                "Cursado simultáneo",
                "Baja de matricula",
                "Sanciones disciplinarias",
                "Constancia de alumno regular",
                "Constancia de inicio de ciclo lectivo",
                "Constancia de finalización de ciclo lectivo",
                "Solicitud de planes de estudio",
                "Consultas Generales"
            };

            // 2. Le preguntamos a la base de datos cuáles ya tiene guardados
            var tramitesExistentes = context.Tramites
                .Select(t => t.Descripcion)
                .ToList();

            var nuevosTramites = new List<TramiteDTO>();

            // 3. Comparamos y solo preparamos los que faltan
            foreach (var descripcion in tramitesDeseados)
            {
                if (!tramitesExistentes.Contains(descripcion))
                {
                    nuevosTramites.Add(new TramiteDTO { Descripcion = descripcion });
                }
            }

            // 4. Si hay trámites nuevos por agregar, los insertamos todos juntos
            if (nuevosTramites.Any())
            {
                context.Tramites.AddRange(nuevosTramites);
                context.SaveChanges();
            }
        }

        // ✅ NUEVA FUNCIÓN PARA SEEDEAR ESTADOS DE TURNO
        public static void SeedEstadosTurno(DBInfotrackContext context)
        {
            // No seedear si ya existen estados
            if (context.EstadoTurnos.Any())
            {
                return;
            }

            var estados = new List<EstadoTurnoDTO>
            {
                new EstadoTurnoDTO { Descripcion = "En Espera" },
                new EstadoTurnoDTO { Descripcion = "En Atención" },
                new EstadoTurnoDTO { Descripcion = "Completado" },
                new EstadoTurnoDTO { Descripcion = "No Presentado" },
                new EstadoTurnoDTO { Descripcion = "Cancelado" },
            };

            context.EstadoTurnos.AddRange(estados);
            context.SaveChanges();
        }
    }
}
