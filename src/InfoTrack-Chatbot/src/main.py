import os
import asyncio
from fastapi import FastAPI, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import RedirectResponse

from config.database import create_db_and_tables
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


@app.on_event("startup")
async def on_startup():
    create_db_and_tables()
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
    logger.info(f"Request received: {request.method} {request.url.path}")
    response = await call_next(request)
    logger.info(f"Response status: {response.status_code} for {request.url.path}")
    return response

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
