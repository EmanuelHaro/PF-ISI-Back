from datetime import datetime
from pydantic import BaseModel, ConfigDict

# Esquema para la creación de FAQ
class FAQCreate(BaseModel):
    pregunta: str
    respuesta: str

# Esquema de respuesta para FAQ
class FAQResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_faq: int
    pregunta: str
    respuesta: str
    ultima_modificacion: datetime
