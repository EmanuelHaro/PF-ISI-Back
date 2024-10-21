from typing import List, Optional
from pydantic import BaseModel

# Cada mensaje tiene dos campos: el autor y el contenido
class Message(BaseModel):
    sender: str  # Puede ser 'user' o 'bot'
    content: str

# La solicitud incluirá el historial de la conversación y el nuevo mensaje
class ChatRequest(BaseModel):
    historial: List[Message]  # Historial de la conversación
    mensaje: str

# La respuesta del bot será el nuevo mensaje del bot
class ChatResponse(BaseModel):
    mensaje_recibido: str
    respuesta_bot: str
    # full_history: List[Message]  # El historial actualizado (incluye el nuevo mensaje y la respuesta del bot)