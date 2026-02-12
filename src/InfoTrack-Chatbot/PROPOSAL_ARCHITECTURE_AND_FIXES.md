# Propuesta de Arquitectura, Fixes y Mejoras (InfoTrack-Chatbot)

## 1) Objetivo

Cerrar el proyecto con una arquitectura simple, mantenible y defendible en exposición, aplicando:

- `KISS`: resolver el problema sin complejidad innecesaria.
- `YAGNI`: implementar solo lo necesario para producción académica.
- `SOLID`: separar responsabilidades y reducir acoplamiento.

---

## 2) Arquitectura Propuesta

## 2.1 Capas

1. `api/`
- FastAPI routes, validación de entrada/salida, códigos HTTP.
- No contiene lógica de negocio ni acceso directo a DB/vector/LLM.

2. `application/`
- Casos de uso orquestados:
  - `answer_question`
  - `create_faq`
  - `update_faq`
  - `delete_faq`
- Define flujo: historial + retrieval + generación + persistencia.

3. `domain/`
- Entidades y contratos (interfaces/puertos):
  - `FaqRepository`
  - `VectorStore`
  - `ChatHistoryStore`
  - `LLMClient`
- Sin dependencias de FastAPI/LangChain/SQLAlchemy.

4. `infrastructure/`
- Implementaciones concretas:
  - SQL Server FAQ repository
  - Chroma vector store
  - Ollama LLM client
  - OpenAI LLM client (API token)
  - SQL/Redis chat history store

5. `config/`
- `Settings` centralizado con `.env`.
- Inicialización de dependencias y wiring.

6. `observability/`
- Logging estructurado.
- Métricas básicas: latencia retrieval, latencia inferencia, errores.

## 2.3 Multi-provider de LLM (Ollama + OpenAI)

Propuesta:

- Definir un contrato de dominio `LLMClient` con método único (ej. `generate(context, history, question)`).
- Implementar dos adapters:
  - `OllamaLLMClient`
  - `OpenAILLMClient`
- Seleccionar provider por configuración:
  - `LLM_PROVIDER=ollama|openai`
  - `OPENAI_API_KEY=...` (solo si provider es OpenAI)
  - `OPENAI_MODEL=gpt-4o-mini` (ejemplo)
  - `OLLAMA_MODEL=llama3.1:8b`

Ventaja:

- Cumple `OCP/DIP`: agregar/cambiar proveedor sin tocar rutas ni casos de uso.
- Te permite demo local (Ollama) y demo cloud (OpenAI) con el mismo backend.

---

## 2.4 Comunicación Frontend <-> Chatbot

Para este proyecto conviene **REST API** como base (simple y suficiente).

Contrato sugerido:

- `POST /api/v1/chatbot/messages`
  - request:
    - `conversation_id` (string UUID)
    - `message` (string)
    - `metadata` (opcional)
  - response:
    - `conversation_id`
    - `answer`
    - `sources` (lista opcional de FAQs recuperadas)
    - `usage` (latencias/tokens opcional)

- `GET /api/v1/chatbot/conversations/{conversation_id}/messages`
  - devuelve historial paginado.

- `POST /api/v1/chatbot/conversations`
  - crea nueva conversación y devuelve `conversation_id`.

Opcional fase posterior:

- Agregar streaming con `SSE` (`text/event-stream`) para mostrar tokens en vivo.
- Mantener REST normal para compatibilidad.

## 2.2 Flujo de una conversación con historial

1. Cliente envía `conversation_id` + `message`.
2. Se recupera historial reciente (`N` mensajes, ej. 8-12).
3. Se consulta Chroma con la pregunta (y filtro por tipo `faq`).
4. Se compone prompt:
- sistema
- resumen/historial
- contexto recuperado
- pregunta actual
5. Se invoca modelo (Ollama).
6. Se guarda mensaje usuario + respuesta bot en `chat_history`.
7. Se responde al cliente con texto + metadatos (ids FAQ recuperadas opcional).

---

## 3) Fixes Críticos (hacer primero)

1. **Corregir async de Chroma**
- Actualmente se invoca `aadd_texts` y `adelete` sin `await`.
- Impacto: inconsistencia entre SQL y vector store.

2. **Eliminar side effects al importar**
- Evitar conexión DB, creación de tablas y creación de clientes al importar módulos.
- Mover a startup/wiring explícito.

3. **Corregir nulos en endpoint `/chatbot/query`**
- `filter_metadata` puede ser `None`.
- Debe manejarse default seguro.

4. **No usar `pull()` como health check**
- `pull()` descarga/actualiza modelos.
- Reemplazar por check liviano (ej. `client.ps()` o llamada de estado sin side effects).

5. **Mover credenciales hardcodeadas a `.env`**
- Especialmente DB user/password/host.
- Evitar secretos en código.

---

## 4) Mejoras de Diseño (KISS + SOLID)

1. **Separar router/service/repository**
- Router: solo HTTP.
- Service (application): reglas de negocio.
- Repos (infra): SQL, Chroma, historial.

2. **Inyección de dependencias**
- `get_settings()`, `get_chat_service()`, `get_repositories()`.
- Reducir singletons globales.

3. **Contratos de dominio**
- Definir interfaces simples para LLM, vector store e historial.
- Permite testear con dobles/mocks.

4. **Normalizar modelo de conversación**
- Entidad `ChatMessage` con campos:
  - `conversation_id`
  - `role` (`user`, `assistant`, `system`)
  - `content`
  - `created_at`

5. **Versionar prompts**
- `prompts/v1/*.txt` o módulo dedicado.
- Facilita explicar cambios en exposición.

6. **Error handling consistente**
- Excepciones de dominio con mapeo a HTTP en API layer.
- Evitar `except Exception` genérico en toda la app.

---

## 5) Plan de Implementación (en fases)

## Fase 1 (rápida, alto impacto)

- Corregir `await` de Chroma async.
- Mover secretos/config a `.env`.
- Resolver checks de salud sin side effects.
- Manejar `None` en filtros y validar parámetros.

## Fase 2 (arquitectura mínima limpia)

- Crear capas `application`, `domain`, `infrastructure`.
- Extraer casos de uso de routes actuales.
- Introducir interfaces y wiring por dependencia.

## Fase 3 (historial real)

- Persistir historial en SQL (tabla `chat_messages`) o Redis.
- Agregar `conversation_id` al contrato API.
- Implementar ventana de contexto + resumen cuando supera umbral.

## Fase 4 (calidad y exposición)

- Tests de integración de endpoints.
- Dataset de preguntas de demo.
- Métricas simples y logs para mostrar durante exposición.

## Fase 5 (streaming SSE - posterior)

- Agregar endpoint `POST /api/v1/chatbot/messages/stream` con respuesta `text/event-stream`.
- Emitir eventos por chunks:
  - `event: token` (texto parcial)
  - `event: metadata` (fuentes/latencias opcional)
  - `event: done` (fin de generación)
- Mantener `POST /messages` no-stream como contrato principal para compatibilidad.
- Timeout y cancelación de stream desde frontend.
- Logging/tracing por `conversation_id` para depurar sesiones largas.

## Fase 6 (dockerización)

- Crear `Dockerfile` del chatbot con imagen base Python slim.
- Instalar dependencias por `uv sync --frozen`.
- Ejecutar con `uv run uvicorn main:app --host 0.0.0.0 --port 8080`.
- Exponer variables por `.env` (sin secretos hardcodeados).
- Crear `docker-compose.yml` para desarrollo:
  - `chatbot-api`
  - `chroma` (si se externaliza)
  - opcional `redis` para historial
- Agregar `healthcheck` y volumen para persistencia donde corresponda.

### Estado actual (2026-02-12)

- Fase 1: implementada.
- Fase 2: implementada.
- Fase 3: implementada.
- Fase 4: implementada (suite de tests base y métricas de latencia/sources en respuesta).
- Fase 5: implementada en versión inicial con endpoint SSE `POST /api/v1/chatbot/messages/stream`.
- Fase 6: implementada en versión inicial con `Dockerfile` + `docker-compose.yml` (chatbot + postgres).

---

## 6) Estrategia de Testing para Conversaciones (lo que usa la industria)

1. **Tests API (pytest + TestClient/httpx)**
- Verificar status codes, esquema y errores.

2. **Suites de conversación (golden set)**
- JSON con conversaciones esperadas.
- Validar criterios (relevancia/groundedness), no texto exacto.

3. **Evaluación RAG**
- Medir si `top-k` trae FAQ correcta.
- Medir respuesta fuera de dominio y alucinación.

4. **Smoke tests de infraestructura**
- SQL conectividad.
- Chroma query.
- Ollama disponibilidad.

---

## 7) Criterio de éxito para entregar

- El servicio levanta sin efectos colaterales inesperados.
- FAQ CRUD sincroniza SQL + Chroma de forma consistente.
- Chat soporta `conversation_id` con historial persistido.
- Existe suite mínima de tests para demo.
- Configuración por `.env`, sin secretos hardcodeados.

---

## 8) Nota para exposición

Mensaje recomendado:

> “La primera versión priorizó funcionalidad. Para la entrega final migré a arquitectura en capas con contratos de dominio, historial persistente y pruebas de conversación. Esto reduce acoplamiento, mejora mantenibilidad y hace trazable el comportamiento del chatbot.”
