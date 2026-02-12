from typing import Optional
from typing import List

from pydantic import BaseModel, Field

# Cada mensaje tiene dos campos: el autor y el contenido
class Message(BaseModel):
    autor: str  # Puede ser 'user' o 'bot'
    contenido: str

# La solicitud incluirá el historial de la conversación y el nuevo mensaje
class ChatRequest(BaseModel):
    historial: List[Message] = Field(default_factory=list)  # Historial de la conversación
    mensaje: str
    conversation_id: Optional[str] = None

# La respuesta del bot será el nuevo mensaje del bot
class ChatResponse(BaseModel):
    conversation_id: str
    mensaje_recibido: str
    respuesta_bot: str
    sources: List[str] = Field(default_factory=list)
    latency_ms: Optional[int] = None
    retrieval_ms: Optional[int] = None
    inference_ms: Optional[int] = None
    # full_history: List[Message]  # El historial actualizado (incluye el nuevo mensaje y la respuesta del bot)


class QueryRequest(BaseModel):
    metadata_filter: Optional[dict] = None


class ConversationResponse(BaseModel):
    conversation_id: str
