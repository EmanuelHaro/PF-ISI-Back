from fastapi import FastAPI, Request
from fastapi.middleware.cors import CORSMiddleware

from models.faq import FAQ  # Importar el modelo FAQ
from config.database import engine
from routes.faq import faq as faq_router
from routes.chatbot import chatbot as chatbot_router
from services.logging_service import get_logging_service

# Crear la tabla en la base de datos
FAQ.metadata.create_all(bind=engine)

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

# Middleware to log each incoming request
@app.middleware("http")
async def log_requests(request: Request, call_next):
    logger = get_logging_service()
    logger.info(f"Request received: {request.method} {request.url.path}")
    response = await call_next(request)
    logger.info(f"Response status: {response.status_code} for {request.url.path}")
    return response

# Obtener ping
@app.get("/ping/", description="Verificar que la API está en línea")
def ping():
    return {"ping": "pong"}


if __name__ == "__main__":
    import uvicorn
    # uvicorn.run("main:app", host="192.168.1.14", port=8080, reload=True)
    uvicorn.run("main:app", host="192.168.1.14", port=8080, reload=True, ssl_certfile="./certs/cert.pem", ssl_keyfile="./certs/key.pem")
