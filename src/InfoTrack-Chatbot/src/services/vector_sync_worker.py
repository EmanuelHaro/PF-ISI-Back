import asyncio
import os

from config.database import SessionLocal, get_engine
from infrastructure.repositories.factory import (
    build_faq_repository,
    build_faq_vector_sync_repository,
)
from infrastructure.vector.factory import build_vector_store
from services.logging_service import get_logging_service

SYNC_INTERVAL_SECONDS = int(os.getenv("VECTOR_SYNC_INTERVAL_SECONDS", "30"))
SYNC_BATCH_SIZE = int(os.getenv("VECTOR_SYNC_BATCH_SIZE", "20"))
MAX_RETRY_DELAY_SECONDS = int(os.getenv("VECTOR_SYNC_MAX_RETRY_DELAY_SECONDS", "600"))


async def run_vector_sync_worker(stop_event: asyncio.Event):
    logger = get_logging_service()
    vector_store = build_vector_store()

    while not stop_event.is_set():
        db = SessionLocal(bind=get_engine())
        try:
            faq_repository = build_faq_repository(db)
            sync_repository = build_faq_vector_sync_repository(db)
            tasks = sync_repository.list_due_pending(limit=SYNC_BATCH_SIZE)

            for task in tasks:
                try:
                    if task.action == "delete":
                        await vector_store.delete_faq(task.faq_id)
                        sync_repository.mark_done(task)
                        continue

                    faq = faq_repository.get_by_id(task.faq_id)
                    if faq is None:
                        sync_repository.mark_done(task)
                        continue

                    try:
                        await vector_store.update_faq(faq)
                    except Exception:
                        await vector_store.add_faq(faq)
                    sync_repository.mark_done(task)
                except Exception as error:  # pylint: disable=broad-except
                    delay_seconds = min(2 ** min(task.retries, 8), MAX_RETRY_DELAY_SECONDS)
                    sync_repository.mark_retry(task, error_message=str(error), delay_seconds=delay_seconds)
                    logger.warning(
                        f"Vector sync retry scheduled for faq_id={task.faq_id} action={task.action} "
                        f"retries={task.retries} delay_seconds={delay_seconds}"
                    )
        except Exception as error:  # pylint: disable=broad-except
            logger.error(f"Vector sync worker loop failed: {error}")
        finally:
            db.close()

        try:
            await asyncio.wait_for(stop_event.wait(), timeout=SYNC_INTERVAL_SECONDS)
        except asyncio.TimeoutError:
            continue
