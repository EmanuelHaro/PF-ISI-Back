# Docker Stack Compartido

Objetivo: levantar en una sola máquina los servicios principales con un SQL Server compartido y bases separadas.

## Servicios

- `sqlserver`: motor SQL Server único.
- `sql-init`: crea las bases `${BACKEND_DB_NAME}` y `${CHATBOT_DB_NAME}` si no existen.
- `backend-migrate`: ejecuta migraciones EF Core (y seed opcional de admin) de forma one-shot.
- `backend-net`: API ASP.NET (`InfoTrack-Back`) en runtime, sin crear/migrar DB al arrancar.
- `chatbot-init`: crea tablas SQLModel del chatbot de forma one-shot.
- `chatbot-api`: API FastAPI (`InfoTrack-Chatbot`) en runtime, sin crear DB/tablas al arrancar.

## Variables

Copiar `.env.example` a `.env` y ajustar:

- `SA_PASSWORD`
- `BACKEND_DB_NAME`
- `CHATBOT_DB_NAME`
- `JWT_SECRET_KEY`
- `SEED_ADMIN_ENABLED` (`false` en producción)
- `SEED_ADMIN_USERNAME` / `SEED_ADMIN_PASSWORD` (solo si activas seed)
- `CORS_ALLOWED_ORIGIN_0` / `CORS_ALLOWED_ORIGIN_1` (en producción; en Development se permite cualquier origen)
- `OPENAI_API_KEY` (requerida si usas OpenAI)

Convencion recomendada:
- `PF-ISI-Back/.env` (no se commitea): fuente unica en dev para:
  - interpolacion de `${VARS}` en `docker-compose.yml`
  - inyeccion de variables al contenedor de chatbot via `env_file: ./.env`
- `PF-ISI-Back/.env.example`: template sin secretos.
- `src/InfoTrack-Chatbot/.env.example`: template del servicio (referencia).

Defaults:
- LLM y embeddings por defecto: `openai`.
- Override a Ollama: `LLM_PROVIDER=ollama` / `EMBEDDING_PROVIDER=ollama`.
- Seed admin por defecto: desactivada (`SEED_ADMIN_ENABLED=false`).

## Levantar stack

```bash
docker compose up --build
```

Puertos:

- Backend .NET: `http://localhost:5132`
- Chatbot API: `http://localhost:8080/api/v1`
- SQL Server: `localhost:1433`

## Notas

- Chroma se persiste en volumen Docker `chroma_data`.
- Este compose prioriza desarrollo/local.
- Flujo recomendado de despliegue:
  - provisioning: `sql-init` + `backend-migrate` + `chatbot-init`
  - runtime: `backend-net` + `chatbot-api`

## CI/CD (GitHub Actions)

Workflows:

- `.github/workflows/chatbot-ci.yml`: CI en PRs y push a `main` (tests + docker build), smoke con `docker compose` en `main`, y CD en `main` (build/push de imagen + webhook deploy en Coolify).
- `.github/workflows/backend-ci.yml`: CI en PRs y push a `main` (build .NET + tests + docker build), smoke con `docker compose` en `main`, y CD en `main` (build/push + webhook deploy).

Variables/secretos usados por workflows:
- `vars.REGISTRY_HOST`, `vars.BACKEND_IMAGE`, `vars.CHATBOT_IMAGE`
- `vars.COOLIFY_BACKEND_DEPLOY_URL`, `vars.COOLIFY_CHATBOT_DEPLOY_URL`
- `secrets.REGISTRY_USERNAME`, `secrets.REGISTRY_PASSWORD`, `secrets.COOLIFY_TOKEN`
- smoke backend (`backend-ci.yml`): `vars.CI_BACKEND_DB_NAME`, `vars.CI_CHATBOT_DB_NAME`, `vars.CI_SEED_ADMIN_USERNAME`, `secrets.CI_SA_PASSWORD`, `secrets.CI_JWT_SECRET_KEY`, `secrets.CI_SEED_ADMIN_PASSWORD`
- smoke chatbot (`chatbot-ci.yml`): `vars.CI_BACKEND_DB_NAME`, `vars.CI_CHATBOT_DB_NAME`, `secrets.CI_SA_PASSWORD`, `secrets.CI_JWT_SECRET_KEY`
