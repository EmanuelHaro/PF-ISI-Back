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

## Levantar desde cero (recomendado)

Desde la raíz del monorepo `PF-ISI-Back`:

```bash
cp .env.example .env
```

Completar al menos:

- `SA_PASSWORD`
- `JWT_SECRET_KEY`

Luego levantar:

```bash
docker compose up -d --build
```

Verificación:

- Health backend: `http://localhost:5132/health`
- Swagger backend: `http://localhost:5132/swagger/index.html`
- Health chatbot: `http://localhost:8080/health`

## Contenedores y orden de arranque

`docker-compose.yml` (raíz) orquesta este flujo:

1. `sqlserver`: levanta SQL Server.
2. `sql-init`: crea DBs si no existen (`BACKEND_DB_NAME`, `CHATBOT_DB_NAME`).
3. `backend-migrate`: ejecuta migraciones EF Core del backend (`--migrate-only`).
4. `chatbot-init`: crea tablas del chatbot (si faltan).
5. `backend-net`: inicia API .NET.
6. `chatbot-api`: inicia API Python del chatbot.

## Variables de entorno (runtime)

Mínimas:

- `ConnectionStrings__InfoTrackConnection` (la arma compose en local)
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

En local con compose, la mayoría se inyecta desde `.env` raíz.

## Seed y provisioning

- SQL (`sql-init`):
  - Crea bases si no existen.
  - No crea tablas de negocio del backend.
- Backend (`backend-migrate`):
  - Aplica migraciones EF Core para crear/actualizar esquema.
- Chatbot (`chatbot-init`):
  - Crea sus tablas internas en `KnowledgeBaseDB` si no existen.
- Seed admin backend (`backend-net`):
  - Controlado por:
    - `SEED_ADMIN_ENABLED=true|false`
    - `SEED_ADMIN_USERNAME`
    - `SEED_ADMIN_PASSWORD`
  - Si está habilitado, crea el admin inicial si no existe.
  - Recomendación: usarlo solo para bootstrap inicial y luego deshabilitarlo.

## Migraciones manuales

El contenedor soporta modo migración:

```bash
dotnet InfoTrack.Presentacion.dll --migrate-only
```

En compose ya existe `backend-migrate` para este flujo automático.

## CI/CD

Workflow: `.github/workflows/backend-ci.yml`

- `ci`: restore/build/test + docker build
- `cd`: buildx + push de imagen + trigger deploy en Coolify (solo `main`)
- `smoke-docker-compose`: validación básica post-push
