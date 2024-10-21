from fastapi import APIRouter
from schemas.chatbot import ChatRequest, ChatResponse  # Definir estos esquemas en `schemas`
# from services.chatbot import ChatbotService  # Clase que maneja la lógica del chatbot
# from config.database import get_db, Session

chatbot = APIRouter()

# Instancia del servicio del chatbot (suponiendo que tienes una clase de servicio separada)
# chatbot_service = ChatbotService(api_url="https://chatbot-api-url.com/")

# Ruta para interactuar con el chatbot
@chatbot.post("/chatbot/", response_model=ChatResponse, tags=["Chatbot"], name="Envia un mensaje", description="Interactúa con el chatbot. Envía el historial de la conversación y el mensaje actual del usuario.")
def chat_with_bot(request: ChatRequest):
    """
    Esta ruta maneja la interacción con el chatbot. El frontend puede enviar
    el historial de la conversación y el mensaje actual del usuario.
    """
    historial = request.historial
    mensaje_usuario = request.mensaje

    # bot_response = chatbot_service.send_message(user_message, conversation_history)

    # Aquí puedes realizar cualquier lógica adicional con la DB si es necesario
    # Ejemplo: loguear las interacciones del usuario o guardar respuestas frecuentes

    return {
        "mensaje_recibido": mensaje_usuario,
        "respuesta_bot": "¡Hola! Soy un bot de ejemplo. ¿En qué puedo ayudarte?"
    }

# @chatbot.get("/chat/ping", tags=["Chatbot"])
# def ping_chatbot():
#     """
#     Ruta para verificar si el servicio del chatbot está activo.
#     """
#     return {"ping": "pong"}
