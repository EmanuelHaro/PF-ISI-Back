from datetime import datetime, timezone

from fastapi import FastAPI
from fastapi.testclient import TestClient

from config.dependencies import get_faq_use_case
from routes.faq import faq_router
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


class FakeFAQ:
    def __init__(self, faq_id: int, pregunta: str, respuesta: str):
        self.id_faq = faq_id
        self.pregunta = pregunta
        self.respuesta = respuesta
        self.ultima_modificacion = datetime.now(timezone.utc)


class FakeFaqUseCase:
    def __init__(self):
        self._items: dict[int, FakeFAQ] = {}
        self._next_id = 1

    async def create_faq(self, pregunta: str, respuesta: str):
        faq = FakeFAQ(self._next_id, pregunta, respuesta)
        self._items[self._next_id] = faq
        self._next_id += 1
        return faq

    def list_faqs(self):
        return list(self._items.values())

    def get_faq(self, faq_id: int):
        return self._items.get(faq_id)

    async def update_faq(self, faq_id: int, pregunta: str, respuesta: str):
        faq = self._items.get(faq_id)
        if faq is None:
            return None
        faq.pregunta = pregunta
        faq.respuesta = respuesta
        faq.ultima_modificacion = datetime.now(timezone.utc)
        return faq

    async def delete_faq(self, faq_id: int):
        faq = self._items.pop(faq_id, None)
        return faq is not None

    async def reindex_all_faqs(self):
        total = len(self._items)
        return {"total": total, "indexed": total, "failed": 0}


def create_test_client() -> TestClient:
    app = FastAPI()
    app.include_router(faq_router)
    use_case = FakeFaqUseCase()
    app.dependency_overrides[get_faq_use_case] = lambda: use_case
    app.dependency_overrides[get_logging_service] = lambda: FakeLogger()
    return TestClient(app)


def test_create_and_list_faq():
    client = create_test_client()

    create_response = client.post("/faq/", json={"pregunta": "p1", "respuesta": "r1"})
    assert create_response.status_code == 200
    assert create_response.json()["id_faq"] == 1

    list_response = client.get("/faq/")
    assert list_response.status_code == 200
    assert len(list_response.json()) == 1


def test_get_update_delete_faq():
    client = create_test_client()
    client.post("/faq/", json={"pregunta": "p1", "respuesta": "r1"})

    get_response = client.get("/faq/1/")
    assert get_response.status_code == 200
    assert get_response.json()["pregunta"] == "p1"

    update_response = client.put("/faq/1/", json={"pregunta": "p1-upd", "respuesta": "r1-upd"})
    assert update_response.status_code == 200
    assert update_response.json()["pregunta"] == "p1-upd"

    delete_response = client.delete("/faq/1/")
    assert delete_response.status_code == 204

    get_after_delete = client.get("/faq/1/")
    assert get_after_delete.status_code == 404


def test_reindex_faqs():
    client = create_test_client()
    client.post("/faq/", json={"pregunta": "p1", "respuesta": "r1"})
    client.post("/faq/", json={"pregunta": "p2", "respuesta": "r2"})

    response = client.post("/faq/reindex")
    assert response.status_code == 200
    assert response.json() == {"total": 2, "indexed": 2, "failed": 0}
