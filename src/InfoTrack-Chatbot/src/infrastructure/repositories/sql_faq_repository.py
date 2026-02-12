import datetime

from sqlalchemy.orm import Session

from models.faq import FAQ


class SqlFaqRepository:
    def __init__(self, db: Session):
        self.db = db

    def create(self, pregunta: str, respuesta: str) -> FAQ:
        faq = FAQ(pregunta=pregunta, respuesta=respuesta)
        self.db.add(faq)
        self.db.commit()
        self.db.refresh(faq)
        return faq

    def list_all(self) -> list[FAQ]:
        return self.db.query(FAQ).all()

    def get_by_id(self, faq_id: int) -> FAQ | None:
        return self.db.query(FAQ).filter(FAQ.id_faq == faq_id).first()

    def update(self, faq: FAQ, pregunta: str, respuesta: str) -> FAQ:
        faq.pregunta = pregunta
        faq.respuesta = respuesta
        faq.ultima_modificacion = datetime.datetime.now(datetime.timezone.utc)
        self.db.commit()
        self.db.refresh(faq)
        return faq

    def delete(self, faq: FAQ) -> None:
        self.db.delete(faq)
        self.db.commit()
