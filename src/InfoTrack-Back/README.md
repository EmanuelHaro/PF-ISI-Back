# InfoTrack Backend (.NET 6)

[![Backend CI/CD](https://github.com/EmanuelHaro/PF-ISI-Back/actions/workflows/backend-ci.yml/badge.svg?branch=main)](https://github.com/EmanuelHaro/PF-ISI-Back/actions/workflows/backend-ci.yml)

API REST de InfoTrack (autenticación, turnos, fila, trámites, estados y notificaciones WhatsApp).

## Stack

- .NET 6 (ASP.NET Core)
- Entity Framework Core (SQL Server)
- JWT auth
- Docker

## Estructura

- `InfoTrack.Presentacion`: API, controllers, `Program.cs`
- `InfoTrack.Aplicacion`: casos de uso y contratos
- `InfoTrack.Infraestructura`: repositorios, EF, integración WhatsApp
- `InfoTrack.Dominio`: entidades y DTOs
- `InfoTrack.Presentacion.Tests`: tests unitarios/integración

## Variables de entorno (runtime)

Mínimas para producción:

- `ConnectionStrings__InfoTrackConnection`
- `JwtConfig__key`

Opcionales / recomendadas:

- `Database__RunMigrationsOnStartup` (`true|false`)
- `SeedAdmin__Enabled`, `SeedAdmin__Username`, `SeedAdmin__Password`
- `Cors__AllowedOrigins__0`, `Cors__AllowedOrigins__1`
- `WhatsAppMeta__ApiUrl`
- `WhatsAppMeta__PhoneId`
- `WhatsAppMeta__AccessToken`
- `WhatsAppMeta__TemplateName` (default: `aviso_turno_ventanilla`)
- `WhatsAppMeta__LanguageCode` (default: `es_AR`)

## Ejecutar local con Docker Compose (recomendado)

Desde la raíz del repo `PF-ISI-Back`:

```bash
docker compose up -d --build backend-net
```

Health:

```bash
curl http://localhost:5132/health
```

Swagger:

```bash
http://localhost:5132/swagger/index.html
```

## Ejecutar migraciones

El contenedor soporta modo migración:

```bash
dotnet InfoTrack.Presentacion.dll --migrate-only
```

En `docker-compose.yml` ya existe el servicio `backend-migrate` para este flujo.

## CI/CD

Workflow: `.github/workflows/backend-ci.yml`

- `ci`: restore/build/test + docker build
- `cd`: buildx + push de imagen + trigger deploy en Coolify (solo `main`)
- `smoke-docker-compose`: validación básica post-push
