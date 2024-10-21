from sqlalchemy import Column, Integer, String, DateTime
from config.database import Base
import datetime

class FAQ(Base):
    __tablename__ = "FAQ"

    id_faq = Column(Integer, primary_key=True, index=True)
    pregunta = Column(String, nullable=False)
    respuesta = Column(String, nullable=False)
    ultima_modificacion = Column(DateTime, default=datetime.datetime.now(datetime.timezone.utc), onupdate=datetime.datetime.now(datetime.timezone.utc), nullable=False)
