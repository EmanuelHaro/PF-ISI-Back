from fastapi import APIRouter, HTTPException

from schemas.chatbot import ChatRequest, ChatResponse, QueryRequest
from services.ChatbotService import ChatbotService

from config.chroma_db import query_vector_db, get_faqs_by_id_from_db

chatbot_router = APIRouter()

chatbot_service = ChatbotService()

# Ruta para interactuar con el chatbot
@chatbot_router.post("/chatbot/", response_model=ChatResponse, tags=["Chatbot"], name="Envia un mensaje", description="Interactúa con el chatbot. Envía el historial de la conversación y el mensaje actual del usuario.")
async def chat_with_bot(request: ChatRequest):
    """
    Esta ruta maneja la interacción con el chatbot. El frontend puede enviar
    el historial de la conversación y el mensaje actual del usuario.
    """

    print("Mensaje recibido: " + request.mensaje)

    try:
        respuesta_bot = chatbot_service.send_message(request.mensaje)
    except Exception as e: # pylint: disable=broad-except
        raise HTTPException(status_code=500, detail="Error al generar la respuesta del bot.") from e

    print("Respuesta del bot: " + respuesta_bot)

    return {
        "mensaje_recibido": request.mensaje,
        "respuesta_bot": respuesta_bot
    }

@chatbot_router.post("/chatbot/query", tags=["Chatbot"], name="Consulta en la base de datos de vectores", description="Realiza una consulta en la base de datos de vectores.")
async def query_db(query: str, retrieve_quantity: int = None, filter_metadata: QueryRequest = None) -> list[dict]:
    """
    Realiza una consulta en la base de datos de vectores.
    """
    print("Query: " + query)
    print("Retrieve quantity: " + str(retrieve_quantity))
    print("Metadata filter: " + str(filter_metadata.metadata_filter))

    results = query_vector_db(query, retrieve_quantity, filter_metadata.metadata_filter)

    for res in results:
        print(res)
    return results

@chatbot_router.get("/chatbot/document/{document_id}", tags=["Chatbot"], name="Consultar un documento por ID en la base de datos", description="Consulta un documento por ID en la base de datos.")
async def get_document_by_id(document_id: str) -> list[dict]:
    """
    Consulta un documento por ID en la base de datos.
    """
    return get_faqs_by_id_from_db(document_id)
