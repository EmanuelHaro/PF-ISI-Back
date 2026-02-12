import os

from infrastructure.vector.chroma_vector_store import ChromaVectorStore


def build_vector_store():
    provider = os.getenv("VECTOR_PROVIDER", "chroma").strip().lower()

    if provider == "chroma":
        return ChromaVectorStore()

    raise ValueError(f"Unsupported VECTOR_PROVIDER: {provider}")
