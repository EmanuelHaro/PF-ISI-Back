import os

from fastapi import FastAPI#, HTTPException, Depends, APIRouter

from models.faq import FAQ  # Importar el modelo FAQ
from config.database import engine
from routes.faq import faq_router
from routes.chatbot import chatbot_router

# Crear la tabla en la base de datos
FAQ.metadata.create_all(bind=engine)

app = FastAPI(root_path="/api/v1",
              title="API de Base de Conocimientos y Chatbot",
              description="API que permite gestionar la base de conocimientos y el chatbot de la aplicación.",
              version="0.1",
              openapi_tags=[
                  {"name": "FAQ", "description": "Operaciones relacionadas con las preguntas frecuentes"}
              ])

app.include_router(faq_router)
app.include_router(chatbot_router)

# Obtener ping
@app.get("/ping/", description="Verificar que la API está en línea")
def ping():
    return {"ping": "pong"}


if __name__ == "__main__":
    import uvicorn
    host = os.getenv("CHATBOT_HOST", "0.0.0.0")
    port = int(os.getenv("CHATBOT_PORT", "8080"))
    uvicorn.run("main:app", host=host, port=port, reload=True)
