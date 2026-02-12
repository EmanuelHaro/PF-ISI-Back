from domain.ports.faq_repository import FaqRepository
from domain.ports.vector_store import VectorStore
from models.faq import FAQ


class FaqUseCase:
    def __init__(self, faq_repository: FaqRepository, vector_store: VectorStore):
        self.faq_repository = faq_repository
        self.vector_store = vector_store

    async def create_faq(self, pregunta: str, respuesta: str) -> FAQ:
        faq = self.faq_repository.create(pregunta=pregunta, respuesta=respuesta)
        await self.vector_store.add_faq(faq)
        return faq

    def list_faqs(self) -> list[FAQ]:
        return self.faq_repository.list_all()

    def get_faq(self, faq_id: int) -> FAQ | None:
        return self.faq_repository.get_by_id(faq_id)

    async def update_faq(self, faq_id: int, pregunta: str, respuesta: str) -> FAQ | None:
        faq = self.faq_repository.get_by_id(faq_id)
        if faq is None:
            return None

        updated = self.faq_repository.update(faq=faq, pregunta=pregunta, respuesta=respuesta)
        await self.vector_store.update_faq(updated)
        return updated

    async def delete_faq(self, faq_id: int) -> bool:
        faq = self.faq_repository.get_by_id(faq_id)
        if faq is None:
            return False

        self.faq_repository.delete(faq)
        await self.vector_store.delete_faq(faq_id)
        return True
