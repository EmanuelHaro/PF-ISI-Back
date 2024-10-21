import datetime

from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.orm import Session
from starlette.status import HTTP_404_NOT_FOUND, HTTP_204_NO_CONTENT

from schemas.faq import FAQCreate, FAQResponse  # Importar los esquemas de Pydantic
from config.database import get_db
from models.faq import FAQ

faq = APIRouter()

# Crear FAQ
@faq.post("/faq/", response_model=FAQResponse, tags=["FAQ"])
def create_faq(faq: FAQCreate, db: Session = Depends(get_db)):
    db_faq = FAQ(pregunta=faq.pregunta, respuesta=faq.respuesta)
    db.add(db_faq)
    db.commit()
    db.refresh(db_faq)
    return db_faq

# Obtener todos los FAQs
@faq.get("/faq/", response_model=list[FAQResponse], tags=["FAQ"])
def get_faqs(db: Session = Depends(get_db)):
    return db.query(FAQ).all()

# Obtener FAQ por ID
@faq.get("/faq/{faq_id}/", response_model=FAQResponse, tags=["FAQ"])
def get_faq(faq_id: int, db: Session = Depends(get_db)):
    db_faq = db.query(FAQ).filter(FAQ.id_faq == faq_id).first()
    if not db_faq:
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail="FAQ not found")
    return db_faq

# Modificar FAQ
@faq.put("/faq/{faq_id}/", response_model=FAQResponse, tags=["FAQ"])
def update_faq(faq_id: int, faq: FAQCreate, db: Session = Depends(get_db)):
    db_faq = db.query(FAQ).filter(FAQ.id_faq == faq_id).first()
    if not db_faq:
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail=f"FAQ with ID {faq_id} not found")
    db_faq.pregunta = faq.pregunta
    db_faq.respuesta = faq.respuesta
    db_faq.ultima_modificacion = datetime.datetime.now(datetime.timezone.utc)
    db.commit()
    db.refresh(db_faq)

    return db_faq

# Eliminar FAQ
@faq.delete("/faq/{faq_id}/", status_code=HTTP_204_NO_CONTENT, tags=["FAQ"])
def delete_faq(faq_id: int, db: Session = Depends(get_db)):
    db_faq = db.query(FAQ).filter(FAQ.id_faq == faq_id).first()
    if not db_faq:
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail="FAQ not found")
    db.delete(db_faq)
    db.commit()
    return {"message": "FAQ deleted"}
