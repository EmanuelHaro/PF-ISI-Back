from typing import Protocol


class ChatHistoryStore(Protocol):
    def get_recent(self, conversation_id: str, limit: int = 10) -> list[dict]:
        """Return latest conversation messages in chronological order."""

    def add_message(self, conversation_id: str, role: str, content: str) -> None:
        """Persist a conversation message."""
