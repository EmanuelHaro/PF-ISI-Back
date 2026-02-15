from infrastructure.embeddings.factory import build_embedding_provider
from infrastructure.embeddings.ollama_embedding_provider import OllamaEmbeddingProvider
from infrastructure.embeddings.openai_embedding_provider import OpenAIEmbeddingProvider


def test_build_embedding_provider_defaults_to_openai(monkeypatch):
    monkeypatch.delenv("EMBEDDING_PROVIDER", raising=False)
    provider = build_embedding_provider()
    assert isinstance(provider, OpenAIEmbeddingProvider)


def test_build_embedding_provider_openai(monkeypatch):
    monkeypatch.setenv("EMBEDDING_PROVIDER", "openai")
    monkeypatch.setenv("OPENAI_API_KEY", "test-key")
    provider = build_embedding_provider()
    assert isinstance(provider, OpenAIEmbeddingProvider)
