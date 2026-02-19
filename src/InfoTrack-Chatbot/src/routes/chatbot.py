from collections import defaultdict, deque
from datetime import date
from threading import Lock
import os

from fastapi import APIRouter, HTTPException, Depends, Request
from fastapi.responses import StreamingResponse
from starlette.status import (
    HTTP_400_BAD_REQUEST,
    HTTP_429_TOO_MANY_REQUESTS,
    HTTP_503_SERVICE_UNAVAILABLE,
)

from time import perf_counter
from application.streaming.sse import format_sse_event
from application.use_cases.chatbot_use_case import ChatbotUseCase
from config.dependencies import get_chatbot_use_case
from schemas.chatbot import ChatRequest, ChatResponse, ConversationResponse, QueryRequest
from services.logging_service import LoggingService, get_logging_service

chatbot_router = APIRouter(prefix="/chatbot")
RATE_LIMIT_WINDOW_SECONDS = max(1, int(os.getenv("CHAT_RATE_LIMIT_WINDOW_SECONDS", "60")))
RATE_LIMIT_MAX_REQUESTS = max(1, int(os.getenv("CHAT_RATE_LIMIT_MAX_REQUESTS", "15")))
DAILY_MAX_REQUESTS = max(1, int(os.getenv("CHAT_DAILY_MAX_REQUESTS", "3000")))
MAX_MESSAGE_CHARS = max(1, int(os.getenv("CHAT_MAX_MESSAGE_CHARS", "500")))
MAX_HISTORY_MESSAGES = max(0, int(os.getenv("CHAT_MAX_HISTORY_MESSAGES", "20")))
EMPTY_MESSAGE_REPLY = "Escribí una consulta sobre turnos, trámites o requisitos."

_rate_limit_store: dict[str, deque[float]] = defaultdict(deque)
_rate_limit_lock = Lock()
_daily_limit_lock = Lock()
_daily_limit_state = {"day": date.today().isoformat(), "count": 0}


def _is_provider_unavailable(error: Exception) -> bool:
    return "Failed to connect to Ollama" in str(error)


def _get_client_key(request: Request, conversation_id: str | None) -> str:
    forwarded_for = request.headers.get("x-forwarded-for", "").split(",")[0].strip()
    client_ip = forwarded_for or (request.client.host if request.client else "unknown")
    return f"{client_ip}:{conversation_id or 'anonymous'}"


def _enforce_rate_limits(request: Request, payload: ChatRequest):
    message = payload.mensaje or ""

    if len(message) > MAX_MESSAGE_CHARS:
        raise HTTPException(
            status_code=HTTP_400_BAD_REQUEST,
            detail=f"Mensaje demasiado largo. Máximo permitido: {MAX_MESSAGE_CHARS} caracteres.",
        )

    if MAX_HISTORY_MESSAGES and len(payload.historial) > MAX_HISTORY_MESSAGES:
        raise HTTPException(
            status_code=HTTP_400_BAD_REQUEST,
            detail=f"Historial demasiado grande. Máximo permitido: {MAX_HISTORY_MESSAGES} mensajes.",
        )

    # Global daily budget guard (best effort in-memory).
    with _daily_limit_lock:
        today = date.today().isoformat()
        if _daily_limit_state["day"] != today:
            _daily_limit_state["day"] = today
            _daily_limit_state["count"] = 0
        if _daily_limit_state["count"] >= DAILY_MAX_REQUESTS:
            raise HTTPException(
                status_code=HTTP_429_TOO_MANY_REQUESTS,
                detail="Se alcanzó el límite diario del asistente. Intenta más tarde.",
            )
        _daily_limit_state["count"] += 1

    # Sliding-window per-client guard.
    now = perf_counter()
    cutoff = now - RATE_LIMIT_WINDOW_SECONDS
    key = _get_client_key(request, payload.conversation_id)
    with _rate_limit_lock:
        bucket = _rate_limit_store[key]
        while bucket and bucket[0] < cutoff:
            bucket.popleft()
        if len(bucket) >= RATE_LIMIT_MAX_REQUESTS:
            raise HTTPException(
                status_code=HTTP_429_TOO_MANY_REQUESTS,
                detail="Demasiadas solicitudes en poco tiempo. Espera un momento e intenta de nuevo.",
            )
        bucket.append(now)

def _build_chat_response(request: ChatRequest, use_case: ChatbotUseCase) -> dict:
    if not request.mensaje or not request.mensaje.strip():
        return {
            "conversation_id": request.conversation_id or use_case.create_conversation(),
            "answer": EMPTY_MESSAGE_REPLY,
            "sources": [],
            "latency_ms": 0,
            "retrieval_ms": 0,
            "inference_ms": 0,
        }

    request_history = [{"role": msg.autor, "content": msg.contenido} for msg in request.historial]
    return use_case.answer_message(
        request.mensaje,
        conversation_id=request.conversation_id,
        request_history=request_history,
    )


def _to_chat_response_payload(request: ChatRequest, chat_result: dict) -> dict:
    return {
        "conversation_id": chat_result["conversation_id"],
        "mensaje_recibido": request.mensaje,
        "respuesta_bot": chat_result["answer"],
        "sources": chat_result.get("sources", []),
        "latency_ms": chat_result.get("latency_ms"),
        "retrieval_ms": chat_result.get("retrieval_ms"),
        "inference_ms": chat_result.get("inference_ms"),
    }

# Ruta para interactuar con el chatbot
@chatbot_router.post("/", response_model=ChatResponse, tags=["Chatbot"], name="Envia un mensaje", description="Interactúa con el chatbot. Envía el historial de la conversación y el mensaje actual del usuario.")
async def chat_with_bot(
    http_request: Request,
    request: ChatRequest,
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    """
    Esta ruta maneja la interacción con el chatbot. El frontend puede enviar
    el historial de la conversación y el mensaje actual del usuario.
    """

    logger.info(f"Mensaje recibido: {request.mensaje}")
    _enforce_rate_limits(http_request, request)
    if not use_case.is_llm_available():
        raise HTTPException(
            status_code=HTTP_503_SERVICE_UNAVAILABLE,
            detail="LLM provider is not available. Please try again later.",
        )

    try:
        chat_result = _build_chat_response(request, use_case)
        logger.info(f"Respuesta generada por el bot: {chat_result['answer']}")
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error al generar la respuesta del bot: {e}")
        if _is_provider_unavailable(e):
            raise HTTPException(
                status_code=HTTP_503_SERVICE_UNAVAILABLE,
                detail="LLM provider is not available. Please try again later.",
            ) from e
        raise HTTPException(status_code=500, detail=f"Error al generar la respuesta del bot: {e}") from e

    logger.info(f"Respuesta del bot enviada al cliente: {chat_result['answer']}")

    return _to_chat_response_payload(request, chat_result)


@chatbot_router.post("/conversations", response_model=ConversationResponse, tags=["Chatbot"], name="Crear conversación", description="Crea una nueva conversación y devuelve su ID.")
async def create_conversation(
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    conversation_id = use_case.create_conversation()
    logger.info(f"Created new conversation: {conversation_id}")
    return {"conversation_id": conversation_id}


@chatbot_router.post("/messages", response_model=ChatResponse, tags=["Chatbot"], name="Enviar mensaje", description="Endpoint canónico para enviar mensajes al chatbot.")
async def chat_with_bot_messages(
    http_request: Request,
    request: ChatRequest,
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info(f"Mensaje recibido en /messages: {request.mensaje}")
    _enforce_rate_limits(http_request, request)
    if not use_case.is_llm_available():
        raise HTTPException(
            status_code=HTTP_503_SERVICE_UNAVAILABLE,
            detail="LLM provider is not available. Please try again later.",
        )

    try:
        chat_result = _build_chat_response(request, use_case)
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error al generar la respuesta del bot en /messages: {e}")
        if _is_provider_unavailable(e):
            raise HTTPException(
                status_code=HTTP_503_SERVICE_UNAVAILABLE,
                detail="LLM provider is not available. Please try again later.",
            ) from e
        raise HTTPException(status_code=500, detail=f"Error al generar la respuesta del bot: {e}") from e

    return _to_chat_response_payload(request, chat_result)


@chatbot_router.post(
    "/messages/stream",
    tags=["Chatbot"],
    name="Enviar mensaje con streaming SSE",
    description="Envía un mensaje al chatbot y responde en streaming SSE con eventos token/metadata/done.",
)
async def chat_with_bot_messages_stream(
    http_request: Request,
    request: ChatRequest,
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info(f"Mensaje recibido en /messages/stream: {request.mensaje}")
    _enforce_rate_limits(http_request, request)
    if not request.mensaje or not request.mensaje.strip():
        conversation_id = request.conversation_id or use_case.create_conversation()

        def empty_events():
            yield format_sse_event("token", {"content": EMPTY_MESSAGE_REPLY})
            yield format_sse_event(
                "metadata",
                {
                    "conversation_id": conversation_id,
                    "sources": [],
                    "latency_ms": 0,
                    "retrieval_ms": 0,
                    "inference_ms": 0,
                },
            )
            yield format_sse_event("done", {"status": "completed"})

        return StreamingResponse(empty_events(), media_type="text/event-stream")

    if not use_case.is_llm_available():
        def unavailable_events():
            yield format_sse_event("error", {"detail": "LLM provider is not available. Please try again later."})
            yield format_sse_event("done", {"status": "failed"})

        return StreamingResponse(unavailable_events(), media_type="text/event-stream")

    request_history = [{"role": msg.autor, "content": msg.contenido} for msg in request.historial]

    try:
        prepared = use_case.prepare_chat_completion(
            request.mensaje,
            conversation_id=request.conversation_id,
            request_history=request_history,
        )
    except Exception as e:  # pylint: disable=broad-except
        detail = f"Error al preparar la respuesta del bot: {e}"
        logger.error(f"Error al preparar respuesta en /messages/stream: {e}")

        def error_events():
            yield format_sse_event("error", {"detail": detail})
            yield format_sse_event("done", {"status": "failed"})

        return StreamingResponse(error_events(), media_type="text/event-stream")

    def stream_events():
        start_total = perf_counter()
        conversation_id = prepared["conversation_id"]
        sources = prepared.get("sources", [])
        retrieval_ms = prepared.get("retrieval_ms", 0)

        try:
            if prepared["type"] == "direct":
                answer = prepared["answer"]
                yield format_sse_event("token", {"text": answer})
                use_case.persist_exchange(conversation_id, request.mensaje, answer)
                metadata = {
                    "conversation_id": conversation_id,
                    "sources": sources,
                    "latency_ms": int((perf_counter() - start_total) * 1000),
                    "retrieval_ms": retrieval_ms,
                    "inference_ms": 0,
                }
                yield format_sse_event("metadata", metadata)
                yield format_sse_event("done", {"status": "completed"})
                return

            start_inference = perf_counter()
            answer_chunks = []
            for chunk in use_case.stream_completion(prepared["prompt"]):
                answer_chunks.append(chunk)
                yield format_sse_event("token", {"text": chunk})

            answer = "".join(answer_chunks).strip()
            use_case.persist_exchange(conversation_id, request.mensaje, answer)
            inference_ms = int((perf_counter() - start_inference) * 1000)
            metadata = {
                "conversation_id": conversation_id,
                "sources": sources,
                "latency_ms": int((perf_counter() - start_total) * 1000),
                "retrieval_ms": retrieval_ms,
                "inference_ms": inference_ms,
            }
            yield format_sse_event("metadata", metadata)
            yield format_sse_event("done", {"status": "completed"})
        except Exception as e:  # pylint: disable=broad-except
            logger.error(f"Error al streamear respuesta del bot: {e}")
            yield format_sse_event("error", {"detail": f"Error al generar la respuesta del bot: {e}"})
            yield format_sse_event("done", {"status": "failed"})

    return StreamingResponse(
        stream_events(),
        media_type="text/event-stream",
        headers={"Cache-Control": "no-cache", "X-Accel-Buffering": "no"},
    )


@chatbot_router.post("/query", tags=["Chatbot"], name="Consulta en la base de datos de vectores", description="Realiza una consulta en la base de datos de vectores.")
async def query_db(
    query: str,
    retrieve_quantity: int = None,
    filter_metadata: QueryRequest | None = None,
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
) -> list[dict]:
    """
    Realiza una consulta en la base de datos de vectores.
    """
    logger.info("Iniciando consulta en la base de datos de vectores.")
    logger.info(f"Query: {query}")
    logger.info(f"Retrieve quantity: {retrieve_quantity}")
    metadata_filter = filter_metadata.metadata_filter if filter_metadata else None
    logger.info(f"Metadata filter: {metadata_filter}")
    if not use_case.is_retrieval_available():
        raise HTTPException(
            status_code=HTTP_503_SERVICE_UNAVAILABLE,
            detail="Retrieval provider is not available. Please try again later.",
        )

    try:
        results = use_case.query_context(query, retrieve_quantity, metadata_filter)
        logger.info(f"Consulta completada con éxito. Resultados obtenidos: {len(results)}")
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error durante la consulta en la base de datos de vectores: {e}")
        if _is_provider_unavailable(e):
            raise HTTPException(
                status_code=HTTP_503_SERVICE_UNAVAILABLE,
                detail="Retrieval provider is not available. Please try again later.",
            ) from e
        raise HTTPException(status_code=500, detail="Error durante la consulta en la base de datos de vectores.") from e

    for res in results:
        logger.debug(f"Resultado: {res}")
    return results


@chatbot_router.get("/document/{document_id}", tags=["Chatbot"], name="Consultar un documento por ID en la base de datos", description="Consulta un documento por ID en la base de datos.")
async def get_document_by_id(
    document_id: str,
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
) -> list[dict]:
    """
    Consulta un documento por ID en la base de datos.
    """
    logger.info("Iniciando consulta de documento por ID.")
    logger.info(f"Document ID: {document_id}")

    try:
        faq = use_case.get_document_by_id(document_id)
        logger.info("Consulta de documento completada con éxito.")
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error durante la consulta del documento por ID: {e}")
        raise HTTPException(status_code=500, detail="Error durante la consulta del documento por ID.") from e

    logger.debug(f"Documento obtenido: {faq}")
    return faq

@chatbot_router.get("/conversations/{conversation_id}/messages", tags=["Chatbot"], name="Obtener historial de conversación", description="Obtiene el historial reciente de una conversación por ID.")
async def get_conversation_messages(
    conversation_id: str,
    limit: int = 20,
    offset: int = 0,
    use_case: ChatbotUseCase = Depends(get_chatbot_use_case),
    logger: LoggingService = Depends(get_logging_service),
) -> list[dict]:
    logger.info(
        f"Fetching conversation history for conversation_id={conversation_id} limit={limit} offset={offset}"
    )
    try:
        return use_case.get_conversation_history(conversation_id=conversation_id, limit=limit, offset=offset)
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error while fetching conversation history: {e}")
        raise HTTPException(status_code=500, detail="Error while fetching conversation history.") from e

@chatbot_router.get("/llm/check", tags=["Chatbot"], name="Verificar LLM provider", description="Verifica que el proveedor de LLM configurado está disponible.")
async def llm_check(use_case: ChatbotUseCase = Depends(get_chatbot_use_case)):
    """
    Verifica que el proveedor de LLM está en línea.
    """
    if use_case.is_llm_available():
        return {"state": "running"}

    return {"state": "not running"}
