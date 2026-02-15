# Docker Stack Compartido

Objetivo: levantar en una sola máquina los servicios principales con un SQL Server compartido y bases separadas.

## Servicios

- `sqlserver`: motor SQL Server único.
- `sql-init`: crea las bases si no existen:
  - Nota: el usuario inicial se crea desde el backend (.NET) al arrancar, no desde `sql-init`.
  - `${BACKEND_DB_NAME}` para `.NET`
  - `${CHATBOT_DB_NAME}` para chatbot
- `backend-net`: API ASP.NET (`InfoTrack-Back`).
- `chatbot-api`: API FastAPI (`InfoTrack-Chatbot`).

## Variables

Copiar `.env.example` a `.env` y ajustar:

- `SA_PASSWORD`
- `BACKEND_DB_NAME`
- `CHATBOT_DB_NAME`
- `OPENAI_API_KEY` (requerida si usas OpenAI)
- `ADMIN_USERNAME` / `ADMIN_PASSWORD` (usuario inicial para login en .NET)

Convencion recomendada:
- `PF-ISI-Back/.env` (no se commitea): fuente unica en dev para:
  - interpolacion de `${VARS}` en `docker-compose.yml`
  - inyeccion de variables al contenedor de chatbot via `env_file: ./.env`
- `PF-ISI-Back/.env.example`: template sin secretos.
- `src/InfoTrack-Chatbot/.env.example`: template del servicio (referencia).

Defaults:
- LLM y embeddings por defecto: `openai`.
- Override a Ollama: `LLM_PROVIDER=ollama` / `EMBEDDING_PROVIDER=ollama`.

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

## CI/CD (GitHub Actions)

Workflows:

- `.github/workflows/chatbot-ci.yml`: corre tests del chatbot (offline, `EMBEDDING_PROVIDER=dummy`) en PRs y pushes a `main`.
- `.github/workflows/chatbot-image.yml`: build + push de la imagen del chatbot a GHCR:
  - `ghcr.io/<owner>/pf-isi-back-chatbot:latest` (solo en `main`)
  - `ghcr.io/<owner>/pf-isi-back-chatbot:sha-<...>` (cada build)
- `.github/workflows/backend-ci.yml`: build de la solucion .NET y smoke test via `docker compose` (login + validacion JWT).
- `.github/workflows/backend-image.yml`: build + push de la imagen del backend a GHCR:
  - `ghcr.io/<owner>/pf-isi-back-backend-net:latest` (solo en `main`)
  - `ghcr.io/<owner>/pf-isi-back-backend-net:sha-<...>` (cada build)

Para "deploy" a un ambiente (VPS/K8s/servicio), usar la imagen GHCR como artefacto y definir el mecanismo de rollout segun tu infra.
