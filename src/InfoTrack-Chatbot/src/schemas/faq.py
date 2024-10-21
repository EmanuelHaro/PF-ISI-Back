from pydantic import BaseModel
from datetime import datetime

# Esquema para la creación de FAQ
class FAQCreate(BaseModel):
    pregunta: str
    respuesta: str

# Esquema de respuesta para FAQ
class FAQResponse(BaseModel):
    id_faq: int
    pregunta: str
    respuesta: str
    ultima_modificacion: datetime

    class Config:
        from_attributes = True
