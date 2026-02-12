import json
from typing import Generator


def format_sse_event(event: str, data: dict) -> str:
    payload = json.dumps(data, ensure_ascii=False)
    return f"event: {event}\ndata: {payload}\n\n"


def iter_answer_tokens(answer: str) -> Generator[str, None, None]:
    for token in answer.split():
        yield token + " "


def build_chat_sse_events(answer: str, metadata: dict | None = None) -> Generator[str, None, None]:
    for token in iter_answer_tokens(answer):
        yield format_sse_event("token", {"text": token})

    if metadata:
        yield format_sse_event("metadata", metadata)

    yield format_sse_event("done", {"status": "completed"})
