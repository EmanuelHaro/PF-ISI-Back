from fastapi import FastAPI
from fastapi.testclient import TestClient

from config.dependencies import get_chatbot_use_case
from routes.chatbot import chatbot_router
from services.logging_service import get_logging_service


class FakeLogger:
    def debug(self, message: str):
        return None

    def info(self, message: str):
        return None

    def warning(self, message: str):
        return None

    def error(self, message: str):
        return None

    def critical(self, message: str):
        return None


class FakeChatbotUseCase:
    def answer_message(self, message: str) -> str:
        return f"echo:{message}"

    def query_context(self, query: str, retrieve_quantity: int | None, metadata_filter: dict | None) -> list[dict]:
        return [
            {
                "id_faq": "1",
                "pregunta": query,
                "respuesta": "respuesta simulada",
                "ultima_modificacion": "2026-01-01",
                "k": retrieve_quantity,
                "filter": metadata_filter,
            }
        ]

    def get_document_by_id(self, document_id: str) -> list[dict]:
        return [{"id_faq": document_id, "pregunta": "p", "respuesta": "r", "ultima_modificacion": "2026-01-01"}]

    def is_llm_available(self) -> bool:
        return True


def create_test_client() -> TestClient:
    app = FastAPI()
    app.include_router(chatbot_router)
    app.dependency_overrides[get_chatbot_use_case] = lambda: FakeChatbotUseCase()
    app.dependency_overrides[get_logging_service] = lambda: FakeLogger()
    return TestClient(app)


def test_chatbot_ping():
    client = create_test_client()
    response = client.get("/chatbot/ping")
    assert response.status_code == 200
    assert response.json() == {"ping": "pong"}


def test_chatbot_message():
    client = create_test_client()
    payload = {"historial": [], "mensaje": "hola"}
    response = client.post("/chatbot/", json=payload)
    assert response.status_code == 200
    assert response.json()["respuesta_bot"] == "echo:hola"


def test_chatbot_query_with_optional_filter():
    client = create_test_client()
    response = client.post(
        "/chatbot/query",
        params={"query": "inscripcion", "retrieve_quantity": 3},
        json={"metadata_filter": {"type": "faq"}},
    )
    assert response.status_code == 200
    body = response.json()
    assert isinstance(body, list)
    assert body[0]["pregunta"] == "inscripcion"


def test_chatbot_get_document_by_id():
    client = create_test_client()
    response = client.get("/chatbot/document/42")
    assert response.status_code == 200
    assert response.json()[0]["id_faq"] == "42"


def test_chatbot_provider_check():
    client = create_test_client()
    response = client.get("/chatbot/ollama/check")
    assert response.status_code == 200
    assert response.json() == {"state": "running"}
