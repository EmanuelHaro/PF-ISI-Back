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
    def __init__(self):
        self.persisted = []

    def create_conversation(self) -> str:
        return "conv-new"

    def answer_message(
        self,
        message: str,
        conversation_id: str | None = None,
        request_history: list[dict] | None = None,
    ) -> dict:
        return {
            "conversation_id": conversation_id or "conv-1",
            "answer": f"echo:{message}",
            "sources": ["faq-1"],
            "latency_ms": 12,
            "retrieval_ms": 4,
            "inference_ms": 8,
        }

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

    def get_conversation_history(self, conversation_id: str, limit: int = 20, offset: int = 0) -> list[dict]:
        data = [
            {"role": "user", "content": "hola", "created_at": "2026-01-01T00:00:00+00:00"},
            {"role": "assistant", "content": "buenas", "created_at": "2026-01-01T00:00:01+00:00"},
        ]
        return data[offset : offset + limit]

    def is_llm_available(self) -> bool:
        return True

    def is_retrieval_available(self) -> bool:
        return True

    def prepare_chat_completion(
        self,
        message: str,
        conversation_id: str | None = None,
        request_history: list[dict] | None = None,
    ) -> dict:
        resolved_id = conversation_id or "conv-1"
        return {
            "type": "llm",
            "conversation_id": resolved_id,
            "prompt": f"prompt:{message}",
            "sources": ["faq-1"],
            "retrieval_ms": 4,
        }

    def stream_completion(self, prompt: str):
        del prompt
        yield "echo:"
        yield "hola stream"

    def persist_exchange(self, conversation_id: str, message: str, answer: str):
        self.persisted.append((conversation_id, message, answer))


class FakeChatbotUnavailableUseCase(FakeChatbotUseCase):
    def is_llm_available(self) -> bool:
        return False


class FakeChatbotRetrievalUnavailableUseCase(FakeChatbotUseCase):
    def is_retrieval_available(self) -> bool:
        return False


def create_test_client() -> TestClient:
    app = FastAPI()
    app.include_router(chatbot_router)
    app.dependency_overrides[get_chatbot_use_case] = lambda: FakeChatbotUseCase()
    app.dependency_overrides[get_logging_service] = lambda: FakeLogger()
    return TestClient(app)


def create_test_client_unavailable() -> TestClient:
    app = FastAPI()
    app.include_router(chatbot_router)
    app.dependency_overrides[get_chatbot_use_case] = lambda: FakeChatbotUnavailableUseCase()
    app.dependency_overrides[get_logging_service] = lambda: FakeLogger()
    return TestClient(app)


def create_test_client_retrieval_unavailable() -> TestClient:
    app = FastAPI()
    app.include_router(chatbot_router)
    app.dependency_overrides[get_chatbot_use_case] = lambda: FakeChatbotRetrievalUnavailableUseCase()
    app.dependency_overrides[get_logging_service] = lambda: FakeLogger()
    return TestClient(app)


def test_chatbot_ping_endpoint_removed():
    client = create_test_client()
    response = client.get("/chatbot/ping")
    assert response.status_code == 404


def test_chatbot_message():
    client = create_test_client()
    payload = {"historial": [], "mensaje": "hola", "conversation_id": "conv-xyz"}
    response = client.post("/chatbot/", json=payload)
    assert response.status_code == 200
    assert response.json()["conversation_id"] == "conv-xyz"
    assert response.json()["respuesta_bot"] == "echo:hola"


def test_chatbot_message_canonical_endpoint():
    client = create_test_client()
    payload = {"historial": [], "mensaje": "hola 2"}
    response = client.post("/chatbot/messages", json=payload)
    assert response.status_code == 200
    assert response.json()["conversation_id"] == "conv-1"
    assert response.json()["respuesta_bot"] == "echo:hola 2"


def test_chatbot_message_empty_returns_direct_hint():
    client = create_test_client()
    payload = {"historial": [], "mensaje": "   "}
    response = client.post("/chatbot/messages", json=payload)
    assert response.status_code == 200
    assert response.json()["respuesta_bot"] == "Escribí una consulta sobre turnos, trámites o requisitos."


def test_chatbot_message_streaming_endpoint():
    client = create_test_client()
    payload = {"historial": [], "mensaje": "hola stream", "conversation_id": "conv-stream"}

    with client.stream("POST", "/chatbot/messages/stream", json=payload) as response:
        assert response.status_code == 200
        assert response.headers["content-type"].startswith("text/event-stream")
        stream_text = "".join(chunk for chunk in response.iter_text())

    assert "event: token" in stream_text
    assert "event: metadata" in stream_text
    assert "\"conversation_id\": \"conv-stream\"" in stream_text
    assert "\"sources\": [\"faq-1\"]" in stream_text
    assert "event: done" in stream_text


def test_chatbot_message_streaming_empty_returns_hint():
    client = create_test_client()
    payload = {"historial": [], "mensaje": " "}

    with client.stream("POST", "/chatbot/messages/stream", json=payload) as response:
        assert response.status_code == 200
        stream_text = "".join(chunk for chunk in response.iter_text())

    assert "Escribí una consulta sobre turnos, trámites o requisitos." in stream_text
    assert "event: done" in stream_text


def test_create_conversation():
    client = create_test_client()
    response = client.post("/chatbot/conversations")
    assert response.status_code == 200
    assert response.json() == {"conversation_id": "conv-new"}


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


def test_chatbot_get_conversation_messages():
    client = create_test_client()
    response = client.get("/chatbot/conversations/conv-1/messages", params={"limit": 1, "offset": 1})
    assert response.status_code == 200
    assert response.json()[0]["role"] == "assistant"


def test_chatbot_provider_check():
    client = create_test_client()
    response = client.get("/chatbot/llm/check")
    assert response.status_code == 200
    assert response.json() == {"state": "running"}


def test_chatbot_messages_returns_503_when_provider_unavailable():
    client = create_test_client_unavailable()
    payload = {"historial": [], "mensaje": "hola 2"}
    response = client.post("/chatbot/messages", json=payload)
    assert response.status_code == 503


def test_chatbot_query_returns_503_when_provider_unavailable():
    client = create_test_client_retrieval_unavailable()
    response = client.post("/chatbot/query", params={"query": "inscripcion"})
    assert response.status_code == 503


def test_chatbot_query_works_when_llm_unavailable_but_retrieval_available():
    client = create_test_client_unavailable()
    response = client.post("/chatbot/query", params={"query": "inscripcion"})
    assert response.status_code == 200
