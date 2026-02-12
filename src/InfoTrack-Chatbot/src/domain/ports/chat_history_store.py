from typing import Protocol


class ChatHistoryStore(Protocol):
    def get_messages(self, conversation_id: str, limit: int = 20, offset: int = 0) -> list[dict]:
        """Return conversation messages in chronological order."""

    def add_message(self, conversation_id: str, role: str, content: str) -> None:
        """Persist a conversation message."""
