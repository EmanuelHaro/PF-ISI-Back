from application.streaming.sse import build_chat_sse_events, format_sse_event, iter_answer_tokens


def test_format_sse_event():
    payload = format_sse_event("token", {"text": "hola"})
    assert payload.startswith("event: token\n")
    assert "data: {\"text\": \"hola\"}\n\n" in payload


def test_iter_answer_tokens():
    tokens = list(iter_answer_tokens("hola mundo"))
    assert tokens == ["hola ", "mundo "]


def test_build_chat_sse_events():
    events = list(build_chat_sse_events("hola mundo", metadata={"latency_ms": 10}))
    assert events[0].startswith("event: token")
    assert any(event.startswith("event: metadata") for event in events)
    assert events[-1].startswith("event: done")
