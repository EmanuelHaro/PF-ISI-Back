import datetime

from sqlalchemy import Column, DateTime, Integer, String, Text

from config.database import Base


class FAQVectorSyncTask(Base):
    __tablename__ = "FAQVectorSyncTask"

    id = Column(Integer, primary_key=True, index=True)
    faq_id = Column(Integer, nullable=False, index=True)
    action = Column(String(16), nullable=False)  # upsert | delete
    status = Column(String(16), nullable=False, default="pending")  # pending | done
    retries = Column(Integer, nullable=False, default=0)
    next_retry_at = Column(
        DateTime,
        nullable=False,
        default=lambda: datetime.datetime.now(datetime.timezone.utc),
    )
    last_error = Column(Text, nullable=True)
    created_at = Column(
        DateTime,
        nullable=False,
        default=lambda: datetime.datetime.now(datetime.timezone.utc),
    )
    updated_at = Column(
        DateTime,
        nullable=False,
        default=lambda: datetime.datetime.now(datetime.timezone.utc),
        onupdate=lambda: datetime.datetime.now(datetime.timezone.utc),
    )
