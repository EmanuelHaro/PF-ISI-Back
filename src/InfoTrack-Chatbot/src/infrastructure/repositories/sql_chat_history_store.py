from sqlalchemy.orm import Session

from models.chat_message import ChatMessage


class SqlChatHistoryStore:
    def __init__(self, db: Session):
        self.db = db

    def get_recent(self, conversation_id: str, limit: int = 10) -> list[dict]:
        records = (
            self.db.query(ChatMessage)
            .filter(ChatMessage.conversation_id == conversation_id)
            .order_by(ChatMessage.created_at.desc())
            .limit(limit)
            .all()
        )

        return [
            {
                "role": record.role,
                "content": record.content,
                "created_at": record.created_at.isoformat(),
            }
            for record in reversed(records)
        ]

    def add_message(self, conversation_id: str, role: str, content: str) -> None:
        message = ChatMessage(conversation_id=conversation_id, role=role, content=content)
        self.db.add(message)
        self.db.commit()
