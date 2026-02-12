import datetime

from fastapi import APIRouter, Depends, HTTPException
from starlette.status import HTTP_404_NOT_FOUND, HTTP_204_NO_CONTENT

from schemas.faq import FAQCreate, FAQResponse  # Importar los esquemas de Pydantic
from config.database import get_db, Session
from config.chroma_db import add_faq_to_db, delete_faq_from_db, update_faq_in_db
from models.faq import FAQ
from services.logging_service import LoggingService, get_logging_service


faq_router = APIRouter()

# Crear FAQ
@faq_router.post("/faq/", response_model=FAQResponse, tags=["FAQ"])
async def create_faq(faq: FAQCreate, db: Session = Depends(get_db), logger: LoggingService = Depends(get_logging_service)):
    logger.info("Creating a new FAQ")
    db_faq = FAQ(pregunta=faq.pregunta, respuesta=faq.respuesta)

    try:
        db.add(db_faq)
        db.commit()
        db.refresh(db_faq)
        logger.info(f"FAQ created in SQL database with ID {db_faq.id_faq}")
    except Exception as e:
        logger.error("Error saving FAQ in SQL database")
        raise HTTPException(status_code=500, detail="Error saving FAQ in SQL database") from e

    try:
        await add_faq_to_db(db_faq)
        logger.info(f"FAQ added to vector database with ID {db_faq.id_faq}")
    except Exception as e:
        logger.error("Error saving FAQ in vector database")
        raise HTTPException(status_code=500, detail="Error saving FAQ in vector database") from e

    return db_faq

# Obtener todos los FAQs
@faq_router.get("/faq/", response_model=list[FAQResponse], tags=["FAQ"])
async def get_faqs(db: Session = Depends(get_db), logger: LoggingService = Depends(get_logging_service)):
    logger.info("Fetching all FAQs")
    return db.query(FAQ).all()

# Obtener FAQ por ID
@faq_router.get("/faq/{faq_id}/", response_model=FAQResponse, tags=["FAQ"])
async def get_faq(faq_id: int, db: Session = Depends(get_db), logger: LoggingService = Depends(get_logging_service)):
    logger.info(f"Fetching FAQ with ID {faq_id}")
    db_faq = db.query(FAQ).filter(FAQ.id_faq == faq_id).first()
    if not db_faq:
        logger.warning(f"FAQ with ID {faq_id} not found")
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail="FAQ not found")
    return db_faq

# Modificar FAQ
@faq_router.put("/faq/{faq_id}/", response_model=FAQResponse, tags=["FAQ"])
async def update_faq(faq_id: int, faq: FAQCreate, db: Session = Depends(get_db), logger: LoggingService = Depends(get_logging_service)):
    logger.info(f"Updating FAQ with ID {faq_id}")
    db_faq_existent = db.query(FAQ).filter(FAQ.id_faq == faq_id).first()
    if not db_faq_existent:
        logger.warning(f"FAQ with ID {faq_id} not found")
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail=f"FAQ with ID {faq_id} not found")

    try:
        db_faq = db_faq_existent
        db_faq.pregunta = faq.pregunta
        db_faq.respuesta = faq.respuesta
        db_faq.ultima_modificacion = datetime.datetime.now(datetime.timezone.utc)
        logger.info(f"FAQ with ID {faq_id} updated in SQL database")
    except Exception as e:
        logger.error("Error updating FAQ in SQL database")
        raise HTTPException(status_code=500, detail="Error updating FAQ in SQL database") from e

    try:
        await update_faq_in_db(db_faq)
        logger.info(f"FAQ with ID {faq_id} updated in vector database")
    except Exception as e:
        logger.error("Error updating FAQ in vector database")
        raise HTTPException(status_code=500, detail="Error updating FAQ in vector database") from e

    db.commit()
    db.refresh(db_faq)
    return db_faq

# Eliminar FAQ
@faq_router.delete("/faq/{faq_id}/", status_code=HTTP_204_NO_CONTENT, tags=["FAQ"])
async def delete_faq(faq_id: int, db: Session = Depends(get_db), logger: LoggingService = Depends(get_logging_service)):
    logger.info(f"Deleting FAQ with ID {faq_id}")
    db_faq = db.query(FAQ).filter(FAQ.id_faq == faq_id).first()
    if not db_faq:
        logger.warning(f"FAQ with ID {faq_id} not found")
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail="FAQ not found")

    try:
        db.delete(db_faq)
        logger.info(f"FAQ with ID {faq_id} deleted from SQL database")
    except Exception as e:
        logger.error("Error deleting FAQ from SQL database")
        raise HTTPException(status_code=500, detail="Error deleting FAQ from SQL database") from e

    try:
        await delete_faq_from_db(faq_id)
        logger.info(f"FAQ with ID {faq_id} deleted from vector database")
    except Exception as e:
        logger.error("Error deleting FAQ from vector database")
        raise HTTPException(status_code=500, detail="Error deleting FAQ from vector database") from e

    db.commit()
    return {"message": "FAQ deleted"}
