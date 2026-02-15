from sqlalchemy.orm import Session

from infrastructure.repositories.sql_chat_history_store import SqlChatHistoryStore
from infrastructure.repositories.sql_faq_repository import SqlFaqRepository
from infrastructure.repositories.sql_faq_vector_sync_repository import SqlFaqVectorSyncRepository


def build_faq_repository(db: Session):
    return SqlFaqRepository(db)


def build_chat_history_store(db: Session):
    return SqlChatHistoryStore(db)


def build_faq_vector_sync_repository(db: Session):
    return SqlFaqVectorSyncRepository(db)
