from fastapi import APIRouter, HTTPException, Depends

from schemas.chatbot import ChatRequest, ChatResponse, QueryRequest
from services.chatbot_service import ChatbotService
from services.logging_service import LoggingService, get_logging_service

from config.chroma_db import query_vector_db, get_faqs_by_id_from_db

chatbot_router = APIRouter(prefix="/chatbot")

chatbot_service = ChatbotService()

# Ruta para interactuar con el chatbot
@chatbot_router.post("/", response_model=ChatResponse, tags=["Chatbot"], name="Envia un mensaje", description="Interactúa con el chatbot. Envía el historial de la conversación y el mensaje actual del usuario.")
async def chat_with_bot(request: ChatRequest, logger: LoggingService = Depends(get_logging_service)):
    """
    Esta ruta maneja la interacción con el chatbot. El frontend puede enviar
    el historial de la conversación y el mensaje actual del usuario.
    """

    logger.info(f"Mensaje recibido: {request.mensaje}")

    try:
        respuesta_bot = chatbot_service.send_message(request.mensaje)
        logger.info(f"Respuesta generada por el bot: {respuesta_bot}")
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error al generar la respuesta del bot: {e}")
        raise HTTPException(status_code=500, detail=f"Error al generar la respuesta del bot: {e}") from e

    logger.info(f"Respuesta del bot enviada al cliente: {respuesta_bot}")

    return {
        "mensaje_recibido": request.mensaje,
        "respuesta_bot": respuesta_bot
    }


@chatbot_router.post("/query", tags=["Chatbot"], name="Consulta en la base de datos de vectores", description="Realiza una consulta en la base de datos de vectores.")
async def query_db(query: str, retrieve_quantity: int = None, filter_metadata: QueryRequest | None = None, logger: LoggingService = Depends(get_logging_service)) -> list[dict]:
    """
    Realiza una consulta en la base de datos de vectores.
    """
    logger.info("Iniciando consulta en la base de datos de vectores.")
    logger.info(f"Query: {query}")
    logger.info(f"Retrieve quantity: {retrieve_quantity}")
    metadata_filter = filter_metadata.metadata_filter if filter_metadata else None
    logger.info(f"Metadata filter: {metadata_filter}")

    try:
        results = query_vector_db(query, retrieve_quantity, metadata_filter)
        logger.info(f"Consulta completada con éxito. Resultados obtenidos: {len(results)}")
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error durante la consulta en la base de datos de vectores: {e}")
        raise HTTPException(status_code=500, detail="Error durante la consulta en la base de datos de vectores.") from e

    for res in results:
        logger.debug(f"Resultado: {res}")
    return results


@chatbot_router.get("/document/{document_id}", tags=["Chatbot"], name="Consultar un documento por ID en la base de datos", description="Consulta un documento por ID en la base de datos.")
async def get_document_by_id(document_id: str, logger: LoggingService = Depends(get_logging_service)) -> list[dict]:
    """
    Consulta un documento por ID en la base de datos.
    """
    logger.info("Iniciando consulta de documento por ID.")
    logger.info(f"Document ID: {document_id}")

    try:
        faq = get_faqs_by_id_from_db(document_id)
        logger.info("Consulta de documento completada con éxito.")
    except Exception as e: # pylint: disable=broad-except
        logger.error(f"Error durante la consulta del documento por ID: {e}")
        raise HTTPException(status_code=500, detail="Error durante la consulta del documento por ID.") from e

    logger.debug(f"Documento obtenido: {faq}")
    return faq

@chatbot_router.get("/ping", tags=["Chatbot"], name="Verificar que el chatbot está en línea", description="Verifica que el chatbot está en línea.")
async def ping_chatbot():
    """
    Verifica que el chatbot está en línea.
    """
    return {"ping": "pong"}

@chatbot_router.get("/ollama/check", tags=["Chatbot"], name="Verificar que el chatbot está en línea", description="Verifica que el chatbot está en línea.")
async def ollama_check():
    """
    Verifica que el servicio de Ollama está en línea.
    """
    if chatbot_service.is_ollama_running():
        return {"state": "running"}

    return {"state": "not running"}
