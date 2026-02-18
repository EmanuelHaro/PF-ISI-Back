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

            // Keep it simple: ensure an initial admin user exists for fresh databases.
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
    }
}
