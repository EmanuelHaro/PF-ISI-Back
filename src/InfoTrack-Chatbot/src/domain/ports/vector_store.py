from typing import Protocol

from models.faq import FAQ


class VectorStore(Protocol):
    def query(self, query: str, retrieve_quantity: int | None = None, metadata_filter: dict | None = None) -> list[dict]:
        """Query similar documents."""

    def get_by_id(self, document_id: str) -> list[dict]:
        """Get stored vector documents by id."""

    async def add_faq(self, faq: FAQ) -> None:
        """Add an FAQ into the vector index."""

    async def update_faq(self, faq: FAQ) -> None:
        """Update an FAQ in the vector index."""

    async def delete_faq(self, faq_id: int) -> None:
        """Delete an FAQ from the vector index."""

    def is_available(self) -> bool:
        """Return whether retrieval backend and embeddings are available."""
