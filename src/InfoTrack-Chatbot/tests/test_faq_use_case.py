import asyncio

from application.use_cases.faq_use_case import FaqUseCase


class FakeFAQ:
    def __init__(self):
        self.id_faq = 1
        self.pregunta = "p"
        self.respuesta = "r"


class FakeFaqRepository:
    def create(self, pregunta: str, respuesta: str):
        faq = FakeFAQ()
        faq.pregunta = pregunta
        faq.respuesta = respuesta
        return faq

    def list_all(self):
        return []

    def get_by_id(self, faq_id: int):
        return None

    def update(self, faq, pregunta: str, respuesta: str):
        faq.pregunta = pregunta
        faq.respuesta = respuesta
        return faq

    def delete(self, faq):
        return None


class FailingVectorStore:
    async def add_faq(self, faq):
        raise RuntimeError("vector down")

    async def update_faq(self, faq):
        raise RuntimeError("vector down")

    async def delete_faq(self, faq_id: int):
        raise RuntimeError("vector down")


class SpySyncRepository:
    def __init__(self):
        self.items = []

    def enqueue(self, faq_id: int, action: str, error_message: str | None = None):
        self.items.append((faq_id, action, error_message))


def test_create_faq_keeps_sql_when_vector_fails():
    sync_repository = SpySyncRepository()
    use_case = FaqUseCase(
        faq_repository=FakeFaqRepository(),
        vector_store=FailingVectorStore(),
        sync_repository=sync_repository,
    )
    faq = asyncio.run(use_case.create_faq("pregunta", "respuesta"))
    assert faq.id_faq == 1
    assert faq.pregunta == "pregunta"
    assert len(sync_repository.items) == 1
    assert sync_repository.items[0][1] == "upsert"
