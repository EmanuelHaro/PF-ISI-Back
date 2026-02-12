from functools import lru_cache

from fastapi import Depends
from sqlalchemy.orm import Session

from application.use_cases.chatbot_use_case import ChatbotUseCase
from application.use_cases.faq_use_case import FaqUseCase
from config.database import get_db
from infrastructure.llm.factory import build_llm_provider
from infrastructure.repositories.sql_faq_repository import SqlFaqRepository
from infrastructure.vector.chroma_vector_store import ChromaVectorStore


@lru_cache
def get_vector_store() -> ChromaVectorStore:
    return ChromaVectorStore()


@lru_cache
def get_llm_provider():
    return build_llm_provider()


@lru_cache
def get_chatbot_use_case() -> ChatbotUseCase:
    return ChatbotUseCase(llm_provider=get_llm_provider(), vector_store=get_vector_store())


def get_faq_use_case(db: Session = Depends(get_db)) -> FaqUseCase:
    repository = SqlFaqRepository(db)
    return FaqUseCase(faq_repository=repository, vector_store=get_vector_store())
