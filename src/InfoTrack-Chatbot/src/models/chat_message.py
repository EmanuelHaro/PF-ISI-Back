import datetime

from sqlalchemy import Column, DateTime, Integer, String, Text

from config.database import Base


class ChatMessage(Base):
    __tablename__ = "ChatMessage"

    id = Column(Integer, primary_key=True, index=True)
    conversation_id = Column(String(64), index=True, nullable=False)
    role = Column(String(32), nullable=False)
    content = Column(Text, nullable=False)
    created_at = Column(
        DateTime,
        default=lambda: datetime.datetime.now(datetime.timezone.utc),
        nullable=False,
    )
