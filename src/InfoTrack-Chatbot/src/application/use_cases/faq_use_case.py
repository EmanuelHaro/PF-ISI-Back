from domain.ports.faq_repository import FaqRepository
from domain.ports.faq_vector_sync_repository import FaqVectorSyncRepository
from domain.ports.vector_store import VectorStore
from models.faq import FAQ


class FaqUseCase:
    def __init__(
        self,
        faq_repository: FaqRepository,
        vector_store: VectorStore,
        sync_repository: FaqVectorSyncRepository,
    ):
        self.faq_repository = faq_repository
        self.vector_store = vector_store
        self.sync_repository = sync_repository

    async def create_faq(self, pregunta: str, respuesta: str) -> FAQ:
        faq = self.faq_repository.create(pregunta=pregunta, respuesta=respuesta)
        try:
            await self.vector_store.add_faq(faq)
        except Exception as error:
            self.sync_repository.enqueue(faq_id=faq.id_faq, action="upsert", error_message=str(error))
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
        try:
            await self.vector_store.update_faq(updated)
        except Exception as error:
            self.sync_repository.enqueue(faq_id=updated.id_faq, action="upsert", error_message=str(error))
        return updated

    async def delete_faq(self, faq_id: int) -> bool:
        faq = self.faq_repository.get_by_id(faq_id)
        if faq is None:
            return False

        self.faq_repository.delete(faq)
        try:
            await self.vector_store.delete_faq(faq_id)
        except Exception as error:
            self.sync_repository.enqueue(faq_id=faq_id, action="delete", error_message=str(error))
        return True

    async def reindex_all_faqs(self) -> dict:
        faqs = self.faq_repository.list_all()
        total = len(faqs)
        indexed = 0
        failed = 0

        for faq in faqs:
            try:
                try:
                    await self.vector_store.update_faq(faq)
                except Exception:
                    await self.vector_store.add_faq(faq)
                indexed += 1
            except Exception as error:
                failed += 1
                self.sync_repository.enqueue(faq_id=faq.id_faq, action="upsert", error_message=str(error))

        return {
            "total": total,
            "indexed": indexed,
            "failed": failed,
        }
