import os
import asyncio
from http import HTTPStatus
from uuid import uuid4

from fastapi import FastAPI, Request, HTTPException
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import RedirectResponse, JSONResponse

from application.use_cases.faq_use_case import FaqUseCase
from config.database import create_db_and_tables
from config.database import SessionLocal, get_engine
from infrastructure.repositories.factory import (
    build_faq_repository,
    build_faq_vector_sync_repository,
)
from infrastructure.vector.factory import build_vector_store
from models.chat_message import ChatMessage  # noqa: F401
from models.faq import FAQ  # noqa: F401
from models.faq_vector_sync_task import FAQVectorSyncTask  # noqa: F401
from routes.faq import faq_router
from routes.chatbot import chatbot_router
from services.logging_service import get_logging_service
from services.vector_sync_worker import run_vector_sync_worker

app = FastAPI(root_path="/api/v1",
                title="API de Base de Conocimientos y Chatbot",
                description="API que permite gestionar la base de conocimientos y el chatbot de la aplicación.",
                version="0.3",
                openapi_tags=[
                    {"name": "FAQ", "description": "Operaciones relacionadas con las preguntas frecuentes"}
                ]
            )

# ssl_context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
# ssl_context.load_cert_chain('./certs/cert.pem', keyfile='./certs/key.pem')

origins = ["*"]

app.add_middleware(
    CORSMiddleware,
    allow_origins=origins,
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(faq_router)
app.include_router(chatbot_router)

_vector_sync_stop_event = asyncio.Event()
_vector_sync_task = None
FAQ_REINDEX_ON_STARTUP = os.getenv("FAQ_REINDEX_ON_STARTUP", "true").strip().lower() in {"1", "true", "yes", "on"}

PROBLEM_TYPE_BY_STATUS = {
    400: "https://tools.ietf.org/html/rfc7231#section-6.5.1",
    401: "https://tools.ietf.org/html/rfc7235#section-3.1",
    404: "https://tools.ietf.org/html/rfc7231#section-6.5.4",
    500: "https://tools.ietf.org/html/rfc7231#section-6.6.1",
    503: "https://tools.ietf.org/html/rfc7231#section-6.6.4",
}

ERROR_CODE_BY_STATUS = {
    400: "CHATBOT_BAD_REQUEST",
    401: "CHATBOT_UNAUTHORIZED",
    404: "CHATBOT_NOT_FOUND",
    422: "CHATBOT_VALIDATION_ERROR",
    500: "CHATBOT_INTERNAL_ERROR",
    503: "CHATBOT_SERVICE_UNAVAILABLE",
}


def _status_title(status_code: int) -> str:
    try:
        return HTTPStatus(status_code).phrase
    except ValueError:
        return "Error"


def _build_problem_details(
    *,
    status_code: int,
    detail: str,
    trace_id: str,
    error_code: str | None = None,
    title: str | None = None,
    type_url: str | None = None,
    extensions: dict | None = None,
) -> dict:
    payload = {
        "type": type_url or PROBLEM_TYPE_BY_STATUS.get(status_code, "about:blank"),
        "title": title or _status_title(status_code),
        "status": status_code,
        "detail": detail,
        "errorCode": error_code or ERROR_CODE_BY_STATUS.get(status_code, "CHATBOT_HTTP_ERROR"),
        "traceId": trace_id,
    }
    if extensions:
        payload.update(extensions)
    return payload


@app.on_event("startup")
async def on_startup():
    create_db_and_tables()
    logger = get_logging_service()
    if FAQ_REINDEX_ON_STARTUP:
        db = SessionLocal(bind=get_engine())
        try:
            faq_use_case = FaqUseCase(
                faq_repository=build_faq_repository(db),
                vector_store=build_vector_store(),
                sync_repository=build_faq_vector_sync_repository(db),
            )
            total_faqs = len(faq_use_case.list_faqs())
            if total_faqs > 0:
                result = await faq_use_case.reindex_all_faqs()
                logger.info(
                    "Startup FAQ reindex finished: "
                    f"total={result['total']} indexed={result['indexed']} failed={result['failed']}"
                )
            else:
                logger.info("Startup FAQ reindex skipped: no FAQs in DB.")
        except Exception as error:  # pylint: disable=broad-except
            logger.error(f"Startup FAQ reindex failed: {error}")
        finally:
            db.close()

    global _vector_sync_task
    _vector_sync_task = asyncio.create_task(run_vector_sync_worker(_vector_sync_stop_event))


@app.on_event("shutdown")
async def on_shutdown():
    _vector_sync_stop_event.set()
    if _vector_sync_task is not None:
        await _vector_sync_task

# Middleware to log each incoming request
@app.middleware("http")
async def log_requests(request: Request, call_next):
    logger = get_logging_service()
    request.state.trace_id = request.headers.get("x-request-id", str(uuid4()))
    logger.info(f"Request received: {request.method} {request.url.path}")
    response = await call_next(request)
    logger.info(f"Response status: {response.status_code} for {request.url.path}")
    return response


@app.exception_handler(RequestValidationError)
async def validation_exception_handler(request: Request, exc: RequestValidationError):
    trace_id = getattr(request.state, "trace_id", str(uuid4()))
    problem = _build_problem_details(
        status_code=400,
        detail="No se pudo validar la solicitud.",
        trace_id=trace_id,
        error_code="CHATBOT_INVALID_REQUEST",
        extensions={"errors": exc.errors()},
    )
    return JSONResponse(status_code=400, content=problem)


@app.exception_handler(HTTPException)
async def http_exception_handler(request: Request, exc: HTTPException):
    trace_id = getattr(request.state, "trace_id", str(uuid4()))
    status_code = exc.status_code or 500
    detail = exc.detail

    if isinstance(detail, dict):
        detail_text = detail.get("detail") or detail.get("message") or "Request failed."
        error_code = detail.get("errorCode")
        title = detail.get("title")
        type_url = detail.get("type")
    else:
        detail_text = str(detail) if detail else "Request failed."
        error_code = None
        title = None
        type_url = None

    problem = _build_problem_details(
        status_code=status_code,
        detail=detail_text,
        trace_id=trace_id,
        error_code=error_code,
        title=title,
        type_url=type_url,
    )
    return JSONResponse(status_code=status_code, content=problem)


@app.exception_handler(Exception)
async def unhandled_exception_handler(request: Request, _: Exception):
    trace_id = getattr(request.state, "trace_id", str(uuid4()))
    problem = _build_problem_details(
        status_code=500,
        detail="Error interno del servidor.",
        trace_id=trace_id,
        error_code="CHATBOT_INTERNAL_ERROR",
    )
    return JSONResponse(status_code=500, content=problem)

# Health endpoint used by CI/CD checks and runtime probes.
@app.get("/health", description="Verificar que la API está saludable")
def health():
    return {"status": "ok"}


@app.get("/", include_in_schema=False)
def root():
    return RedirectResponse(url="/api/v1/docs")


if __name__ == "__main__":
    import uvicorn
    host = os.getenv("CHATBOT_HOST", "0.0.0.0")
    port = int(os.getenv("CHATBOT_PORT", "8080"))
    ssl_certfile = os.getenv("SSL_CERTFILE")
    ssl_keyfile = os.getenv("SSL_KEYFILE")

    uvicorn.run(
        "main:app",
        host=host,
        port=port,
        reload=True,
        ssl_certfile=ssl_certfile,
        ssl_keyfile=ssl_keyfile,
    )
