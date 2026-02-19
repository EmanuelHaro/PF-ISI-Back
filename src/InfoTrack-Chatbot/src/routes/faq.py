from fastapi import APIRouter, Depends, HTTPException
from starlette.status import HTTP_404_NOT_FOUND, HTTP_204_NO_CONTENT

from application.use_cases.faq_use_case import FaqUseCase
from config.dependencies import get_faq_use_case
from schemas.faq import FAQCreate, FAQResponse  # Importar los esquemas de Pydantic
from services.logging_service import LoggingService, get_logging_service


faq_router = APIRouter()

# Crear FAQ
@faq_router.post("/faq/", response_model=FAQResponse, tags=["FAQ"])
async def create_faq(
    faq: FAQCreate,
    use_case: FaqUseCase = Depends(get_faq_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info("Creating a new FAQ")

    try:
        db_faq = await use_case.create_faq(pregunta=faq.pregunta, respuesta=faq.respuesta)
        logger.info(f"FAQ created in SQL database with ID {db_faq.id_faq}")
    except Exception as e:
        logger.error("Error saving FAQ")
        raise HTTPException(status_code=500, detail="Error saving FAQ") from e

    return db_faq

# Obtener todos los FAQs
@faq_router.get("/faq/", response_model=list[FAQResponse], tags=["FAQ"])
async def get_faqs(
    use_case: FaqUseCase = Depends(get_faq_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info("Fetching all FAQs")
    return use_case.list_faqs()

# Obtener FAQ por ID
@faq_router.get("/faq/{faq_id}/", response_model=FAQResponse, tags=["FAQ"])
async def get_faq(
    faq_id: int,
    use_case: FaqUseCase = Depends(get_faq_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info(f"Fetching FAQ with ID {faq_id}")
    db_faq = use_case.get_faq(faq_id)
    if not db_faq:
        logger.warning(f"FAQ with ID {faq_id} not found")
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail="FAQ not found")
    return db_faq

# Modificar FAQ
@faq_router.put("/faq/{faq_id}/", response_model=FAQResponse, tags=["FAQ"])
async def update_faq(
    faq_id: int,
    faq: FAQCreate,
    use_case: FaqUseCase = Depends(get_faq_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info(f"Updating FAQ with ID {faq_id}")

    try:
        updated = await use_case.update_faq(faq_id=faq_id, pregunta=faq.pregunta, respuesta=faq.respuesta)
    except Exception as e:
        logger.error("Error updating FAQ")
        raise HTTPException(status_code=500, detail="Error updating FAQ") from e

    if updated is None:
        logger.warning(f"FAQ with ID {faq_id} not found")
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail=f"FAQ with ID {faq_id} not found")

    logger.info(f"FAQ with ID {faq_id} updated")
    return updated

# Eliminar FAQ
@faq_router.delete("/faq/{faq_id}/", status_code=HTTP_204_NO_CONTENT, tags=["FAQ"])
async def delete_faq(
    faq_id: int,
    use_case: FaqUseCase = Depends(get_faq_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info(f"Deleting FAQ with ID {faq_id}")

    try:
        deleted = await use_case.delete_faq(faq_id)
    except Exception as e:
        logger.error("Error deleting FAQ")
        raise HTTPException(status_code=500, detail="Error deleting FAQ") from e

    if not deleted:
        logger.warning(f"FAQ with ID {faq_id} not found")
        raise HTTPException(status_code=HTTP_404_NOT_FOUND, detail="FAQ not found")

    logger.info(f"FAQ with ID {faq_id} deleted")
    return {"message": "FAQ deleted"}


@faq_router.post("/faq/reindex", tags=["FAQ"])
async def reindex_faqs(
    use_case: FaqUseCase = Depends(get_faq_use_case),
    logger: LoggingService = Depends(get_logging_service),
):
    logger.info("Starting FAQ reindex into vector store")
    try:
        result = await use_case.reindex_all_faqs()
    except Exception as e:
        logger.error("Error reindexing FAQs")
        raise HTTPException(status_code=500, detail="Error reindexing FAQs") from e

    logger.info(
        f"FAQ reindex completed. total={result['total']} indexed={result['indexed']} failed={result['failed']}"
    )
    return result
