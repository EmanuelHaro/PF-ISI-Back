# Docker Stack Compartido

Objetivo: levantar en una sola máquina los servicios principales con un SQL Server compartido y bases separadas.

## Servicios

- `sqlserver`: motor SQL Server único.
- `sql-init`: crea las bases si no existen:
  - `${BACKEND_DB_NAME}` para `.NET`
  - `${CHATBOT_DB_NAME}` para chatbot
- `backend-net`: API ASP.NET (`InfoTrack-Back`).
- `chatbot-api`: API FastAPI (`InfoTrack-Chatbot`).

## Variables

Copiar `.env.example` a `.env` y ajustar:

- `SA_PASSWORD`
- `BACKEND_DB_NAME`
- `CHATBOT_DB_NAME`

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
