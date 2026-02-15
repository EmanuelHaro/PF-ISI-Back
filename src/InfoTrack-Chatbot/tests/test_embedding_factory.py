from infrastructure.embeddings.factory import build_embedding_provider


def test_build_embedding_provider_defaults_to_openai(monkeypatch):
    monkeypatch.delenv("EMBEDDING_PROVIDER", raising=False)
    provider = build_embedding_provider()
    assert type(provider).__name__ == "OpenAIEmbeddingProvider"


def test_build_embedding_provider_openai(monkeypatch):
    monkeypatch.setenv("EMBEDDING_PROVIDER", "openai")
    monkeypatch.setenv("OPENAI_API_KEY", "test-key")
    provider = build_embedding_provider()
    assert type(provider).__name__ == "OpenAIEmbeddingProvider"


def test_build_embedding_provider_dummy(monkeypatch):
    monkeypatch.setenv("EMBEDDING_PROVIDER", "dummy")
    monkeypatch.setenv("DUMMY_EMBEDDING_DIM", "8")
    provider = build_embedding_provider()
    assert type(provider).__name__ == "DummyEmbeddingProvider"
