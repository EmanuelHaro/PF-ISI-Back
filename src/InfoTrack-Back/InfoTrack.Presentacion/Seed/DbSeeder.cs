using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using InfoTrack.Utilities;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Presentacion.Seed
{
    public static class DbSeeder
    {
        public static void SeedAdminUser(DBInfotrackContext context, IConfiguration config, IHostEnvironment env)
        {
            var seedEnabled = config.GetValue<bool?>("SeedAdmin:Enabled") ?? true;
            if (!seedEnabled)
            {
                return;
            }

            // Keep it simple: ensure an initial admin user exists for fresh databases.
            var username = config.GetValue<string>("SeedAdmin:Username") ?? "admin";
            var password = config.GetValue<string>("SeedAdmin:Password");

            if (string.IsNullOrWhiteSpace(password))
            {
                // Avoid silently creating unknown credentials in non-dev environments.
                if (!env.IsDevelopment())
                {
                    return;
                }
                password = "admin";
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
