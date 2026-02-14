import datetime

from sqlalchemy.orm import Session

from models.faq_vector_sync_task import FAQVectorSyncTask


class SqlFaqVectorSyncRepository:
    def __init__(self, db: Session):
        self.db = db

    def enqueue(self, faq_id: int, action: str, error_message: str | None = None) -> None:
        task = FAQVectorSyncTask(
            faq_id=faq_id,
            action=action,
            status="pending",
            retries=0,
            next_retry_at=datetime.datetime.now(datetime.timezone.utc),
            last_error=error_message,
        )
        self.db.add(task)
        self.db.commit()

    def list_due_pending(self, limit: int = 20) -> list[FAQVectorSyncTask]:
        now = datetime.datetime.now(datetime.timezone.utc)
        return (
            self.db.query(FAQVectorSyncTask)
            .filter(FAQVectorSyncTask.status == "pending")
            .filter(FAQVectorSyncTask.next_retry_at <= now)
            .order_by(FAQVectorSyncTask.created_at.asc())
            .limit(limit)
            .all()
        )

    def mark_done(self, task: FAQVectorSyncTask) -> None:
        task.status = "done"
        task.last_error = None
        self.db.commit()

    def mark_retry(self, task: FAQVectorSyncTask, error_message: str, delay_seconds: int) -> None:
        task.retries = task.retries + 1
        task.last_error = error_message
        task.next_retry_at = datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(
            seconds=delay_seconds
        )
        self.db.commit()
