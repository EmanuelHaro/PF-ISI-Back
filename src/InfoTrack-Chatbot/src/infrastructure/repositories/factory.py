from sqlalchemy.orm import Session

from infrastructure.repositories.sql_chat_history_store import SqlChatHistoryStore
from infrastructure.repositories.sql_faq_repository import SqlFaqRepository


def build_faq_repository(db: Session):
    return SqlFaqRepository(db)


def build_chat_history_store(db: Session):
    return SqlChatHistoryStore(db)
