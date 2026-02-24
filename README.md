# PF-ISI-Back

[![Backend CI/CD](https://github.com/EmanuelHaro/PF-ISI-Back/actions/workflows/backend-ci.yml/badge.svg?branch=main)](https://github.com/EmanuelHaro/PF-ISI-Back/actions/workflows/backend-ci.yml)
[![Chatbot CI/CD](https://github.com/EmanuelHaro/PF-ISI-Back/actions/workflows/chatbot-ci.yml/badge.svg?branch=main)](https://github.com/EmanuelHaro/PF-ISI-Back/actions/workflows/chatbot-ci.yml)

Monorepo backend de InfoTrack con dos aplicaciones:

- `src/InfoTrack-Back`: API .NET (turnos, auth, fila, trámites, WhatsApp)
- `src/InfoTrack-Chatbot`: API Python (chatbot + FAQ + vector DB)

## Arquitectura rápida

- Base de datos: SQL Server (compartida)
- Backend .NET: puerto `5132`
- Chatbot: puerto `8080`
- Orquestación local: `docker-compose.yml` en raíz

## Estructura

- `docker-compose.yml`: stack compartido local (SQL + init + migrate + backend + chatbot)
- `.github/workflows/backend-ci.yml`: CI/CD backend
- `.github/workflows/chatbot-ci.yml`: CI/CD chatbot
- `src/InfoTrack-Back/README.md`: detalle backend
- `src/InfoTrack-Chatbot/README.md`: detalle chatbot

## Levantar todo local

1. Copiar variables base:

```bash
cp .env.example .env
```

2. Levantar stack:

```bash
docker compose up -d --build
```

### Paso a paso (build + levantar)

Desde la raíz `PF-ISI-Back`:

1. Construir imágenes:

```bash
docker compose build
```

2. Levantar contenedores:

```bash
docker compose up -d
```

3. Ver estado:

```bash
docker compose ps
```

4. Ver logs (opcional):

```bash
docker compose logs -f backend-net chatbot-api
```

5. Apagar stack:

```bash
docker compose down
```

6. Apagar y borrar volúmenes (reinicio limpio):

```bash
docker compose down -v
```

3. Verificar servicios:

- Backend health: `http://localhost:5132/health`
- Backend swagger: `http://localhost:5132/swagger/index.html`
- Chatbot health: `http://localhost:8080/health`

## Contenedores del compose

Servicios principales de `docker-compose.yml`:

- `sqlserver`: instancia SQL Server.
- `sql-init`: crea bases de datos si no existen (`BACKEND_DB_NAME`, `CHATBOT_DB_NAME`).
- `backend-migrate`: aplica migraciones EF Core del backend.
- `backend-net`: API .NET en `5132`.
- `chatbot-init`: crea tablas del chatbot si no existen.
- `chatbot-api`: API chatbot en `8080` (con volumen `chroma_data`).

## Variables de entorno

Usar `.env` en raíz (ver `.env.example`).

Críticas:

- `SA_PASSWORD`
- `JWT_SECRET_KEY`
- `BACKEND_DB_NAME`
- `CHATBOT_DB_NAME`

Opcionales importantes:

- Seed backend: `SEED_ADMIN_ENABLED`, `SEED_ADMIN_USERNAME`, `SEED_ADMIN_PASSWORD`
- WhatsApp backend: `WHATSAPP_META_API_URL`, `WHATSAPP_META_PHONE_ID`, `WHATSAPP_META_ACCESS_TOKEN`
- CORS backend: `CORS_ALLOWED_ORIGIN_0`, `CORS_ALLOWED_ORIGIN_1`

## Seed y creación automática

Al levantar con compose:

- Se crean las bases si no existen (`sql-init`).
- Se aplican migraciones del backend (`backend-migrate`).
- Se crean tablas internas del chatbot (`chatbot-init`).

Seed de usuario admin del backend:

- Variables: `SEED_ADMIN_ENABLED`, `SEED_ADMIN_USERNAME`, `SEED_ADMIN_PASSWORD`.
- Si está habilitado, crea el admin inicial solo si no existe.
- Recomendado: habilitar solo para bootstrap inicial y luego deshabilitar.

## CI/CD y deploy

Los dos workflows (`backend-ci` y `chatbot-ci`) hacen:

- CI: restore/install, build, tests, docker build
- CD (en `main`): buildx + push de imagen + trigger de deploy en Coolify
- Smoke tests post-push

## Notas

- El backend soporta `--migrate-only` para correr migraciones en contenedor.
- En producción, las variables se inyectan en Coolify (no hardcodeadas en código).
