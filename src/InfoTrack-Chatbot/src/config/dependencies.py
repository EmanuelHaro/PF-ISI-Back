from functools import lru_cache

from fastapi import Depends
from sqlalchemy.orm import Session

from application.use_cases.chatbot_use_case import ChatbotUseCase
from application.use_cases.faq_use_case import FaqUseCase
from config.database import get_db
from infrastructure.llm.factory import build_llm_provider
from infrastructure.repositories.factory import (
    build_chat_history_store,
    build_faq_repository,
    build_faq_vector_sync_repository,
)
from infrastructure.vector.factory import build_vector_store


@lru_cache
def get_vector_store():
    return build_vector_store()


@lru_cache
def get_llm_provider():
    return build_llm_provider()


def get_chatbot_use_case(db: Session = Depends(get_db)) -> ChatbotUseCase:
    chat_history_store = build_chat_history_store(db)
    return ChatbotUseCase(
        llm_provider=get_llm_provider(),
        vector_store=get_vector_store(),
        chat_history_store=chat_history_store,
    )


def get_faq_use_case(db: Session = Depends(get_db)) -> FaqUseCase:
    repository = build_faq_repository(db)
    sync_repository = build_faq_vector_sync_repository(db)
    return FaqUseCase(
        faq_repository=repository,
        vector_store=get_vector_store(),
        sync_repository=sync_repository,
    )
