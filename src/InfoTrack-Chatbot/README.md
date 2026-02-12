# InfoTrack Chatbot

API de chatbot y FAQs para InfoTrack (FastAPI), con arquitectura en capas, historial persistido y soporte SSE.

## Requisitos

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

## Ejecución local

```bash
uv sync
cd src
uv run uvicorn main:app --reload --host 0.0.0.0 --port 8080
```

API disponible en `http://localhost:8080/api/v1`.

## Endpoints de chat

- `POST /api/v1/chatbot/messages`: respuesta normal JSON.
- `POST /api/v1/chatbot/messages/stream`: respuesta SSE (`text/event-stream`) con eventos:
  - `token`
  - `metadata`
  - `done`

## Tests

```bash
uv run pytest
```

## Docker (fase posterior)

```bash
docker compose up --build
```

Servicios:
- `chatbot-api` en `http://localhost:8080`
- `postgres` en `localhost:5432`
