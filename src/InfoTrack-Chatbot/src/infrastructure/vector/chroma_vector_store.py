from config.chroma_db import (
    add_faq_to_db,
    delete_faq_from_db,
    get_faqs_by_id_from_db,
    query_vector_db,
    update_faq_in_db,
)
from models.faq import FAQ


class ChromaVectorStore:
    def query(self, query: str, retrieve_quantity: int | None = None, metadata_filter: dict | None = None) -> list[dict]:
        return query_vector_db(query=query, retrieve_quantity=retrieve_quantity, metadata_filter=metadata_filter)

    def get_by_id(self, document_id: str) -> list[dict]:
        return get_faqs_by_id_from_db(document_id)

    async def add_faq(self, faq: FAQ) -> None:
        await add_faq_to_db(faq)

    async def update_faq(self, faq: FAQ) -> None:
        await update_faq_in_db(faq)

    async def delete_faq(self, faq_id: int) -> None:
        await delete_faq_from_db(faq_id)

    def is_available(self) -> bool:
        try:
            # Ensures embedding provider config is valid and Chroma client is usable.
            query_vector_db(query="healthcheck", retrieve_quantity=1, metadata_filter={"type": "faq"})
            return True
        except Exception:
            return False
