from fastapi import APIRouter, HTTPException
from schemas.chatbot import ChatRequest, ChatResponse  # Definir estos esquemas en `schemas`
from services.ChatbotService import ChatbotService  # Clase que maneja la lógica del chatbot
# from config.database import get_db, Session

chatbot = APIRouter()

chatbot_service = ChatbotService()

# Ruta para interactuar con el chatbot
@chatbot.post("/chatbot/", response_model=ChatResponse, tags=["Chatbot"], name="Envia un mensaje", description="Interactúa con el chatbot. Envía el historial de la conversación y el mensaje actual del usuario.")
def chat_with_bot(request: ChatRequest):
    """
    Esta ruta maneja la interacción con el chatbot. El frontend puede enviar
    el historial de la conversación y el mensaje actual del usuario.
    """

    try:
        raise NotImplementedError("Esta ruta aún no ha sido implementada.")
        # respuesta_bot = chatbot_service.send_message(request.mensaje, request.historial)
    except Exception as e: # pylint: disable=broad-except
        raise HTTPException(status_code=500, detail="Error al generar la respuesta del bot.") from e

    return {
        "mensaje_recibido": request.mensaje,
        "respuesta_bot": respuesta_bot
    }

# @chatbot.get("/chat/ping", tags=["Chatbot"])
# def ping_chatbot():
#     """
#     Ruta para verificar si el servicio del chatbot está activo.
#     """
#     return {"ping": "pong"}
