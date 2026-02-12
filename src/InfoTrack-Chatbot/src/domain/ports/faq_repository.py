from typing import Protocol

from models.faq import FAQ


class FaqRepository(Protocol):
    def create(self, pregunta: str, respuesta: str) -> FAQ:
        """Create and persist a FAQ."""

    def list_all(self) -> list[FAQ]:
        """List all FAQs."""

    def get_by_id(self, faq_id: int) -> FAQ | None:
        """Get FAQ by id."""

    def update(self, faq: FAQ, pregunta: str, respuesta: str) -> FAQ:
        """Update and persist FAQ."""

    def delete(self, faq: FAQ) -> None:
        """Delete and persist FAQ."""
