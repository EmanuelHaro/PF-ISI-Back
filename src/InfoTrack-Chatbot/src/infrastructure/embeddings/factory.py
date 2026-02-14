import os

from infrastructure.embeddings.ollama_embedding_provider import OllamaEmbeddingProvider
from infrastructure.embeddings.openai_embedding_provider import OpenAIEmbeddingProvider


def build_embedding_provider():
    provider = os.getenv("EMBEDDING_PROVIDER", "ollama").strip().lower()

    if provider == "openai":
        model_name = os.getenv("OPENAI_EMBEDDING_MODEL", "text-embedding-3-small")
        return OpenAIEmbeddingProvider(model_name=model_name, api_key=os.getenv("OPENAI_API_KEY"))

    model_name = os.getenv("OLLAMA_EMBEDDING_MODEL", os.getenv("TEXT_EMBEDDING_MODEL", "nomic-embed-text"))
    return OllamaEmbeddingProvider(model_name=model_name)
