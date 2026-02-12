from sqlalchemy.orm import Session

from infrastructure.repositories.sql_faq_repository import SqlFaqRepository


def build_faq_repository(db: Session):
    return SqlFaqRepository(db)
