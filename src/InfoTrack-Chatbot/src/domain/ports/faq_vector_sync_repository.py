from typing import Protocol


class FaqVectorSyncRepository(Protocol):
    def enqueue(self, faq_id: int, action: str, error_message: str | None = None) -> None:
        """Create a pending vector sync task."""
