import os


def build_embedding_provider():
    # Default to OpenAI: local dev/prod typically provides OPENAI_API_KEY.
    # Available: openai (default), ollama, dummy (offline tests).
    provider = os.getenv("EMBEDDING_PROVIDER", "openai").strip().lower()

    if provider == "dummy":
        from infrastructure.embeddings.dummy_embedding_provider import DummyEmbeddingProvider
        dim = int(os.getenv("DUMMY_EMBEDDING_DIM", "64"))
        return DummyEmbeddingProvider(dim=dim)

    if provider == "openai":
        from infrastructure.embeddings.openai_embedding_provider import OpenAIEmbeddingProvider
        model_name = os.getenv("OPENAI_EMBEDDING_MODEL", "text-embedding-3-small")
        return OpenAIEmbeddingProvider(model_name=model_name, api_key=os.getenv("OPENAI_API_KEY"))

    model_name = os.getenv("OLLAMA_EMBEDDING_MODEL", os.getenv("TEXT_EMBEDDING_MODEL", "nomic-embed-text"))
    from infrastructure.embeddings.ollama_embedding_provider import OllamaEmbeddingProvider
    return OllamaEmbeddingProvider(model_name=model_name)
