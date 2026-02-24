# InfoTrack Chatbot

API de chatbot y FAQs para InfoTrack (FastAPI), con arquitectura en capas, historial persistido y soporte SSE.

## Requisitos (modo standalone)

- Python 3.11 o 3.12
- `uv`

## Variables de entorno

Copiar `.env.example` a `.env` y ajustar:

- Base de datos:
  - `DB_PROVIDER=sqlserver|postgres`
  - `DB_SERVER`, `DB_PORT`, `DB_USERNAME`, `DB_PASSWORD`, `DATABASE`
- Vector store:
  - `VECTOR_PROVIDER=chroma`
  - `CHROMA_PATH`, `COLLECTION_NAME`
- LLM:
  - `LLM_PROVIDER=ollama|openai`
  - `OLLAMA_MODEL` o `OPENAI_API_KEY` + `OPENAI_MODEL`

## Ejecución local (solo chatbot, sin compose raíz)

```bash
uv sync
cd src
uv run uvicorn main:app --reload --host 0.0.0.0 --port 8080
```

API disponible en `http://localhost:8080`.

Health:

```bash
curl http://localhost:8080/health
```

## Endpoints de chat

- `POST /chatbot/`: respuesta JSON estándar.
- `POST /chatbot/stream`: respuesta SSE (`text/event-stream`).
- `GET /faq`: listado de FAQs.
- `GET /health`: health check.

## Tests

```bash
uv run pytest
```

## Docker Compose (stack completo recomendado)

Desde la raíz del repo `PF-ISI-Back`:

```bash
cp .env.example .env
docker compose up -d --build chatbot-api
```

Servicios:

- `chatbot-init`: crea tablas internas del chatbot (si faltan).
- `chatbot-api`: API en `http://localhost:8080`.

El compose raíz usa SQL Server compartido (no postgres en ese flujo).
