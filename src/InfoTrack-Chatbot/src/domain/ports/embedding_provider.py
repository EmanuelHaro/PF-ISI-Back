from typing import Protocol


class EmbeddingProvider(Protocol):
    def get_embedding_function(self):
        """Return an embedding function compatible with LangChain vector stores."""

    def is_available(self) -> bool:
        """Return whether the embedding provider is reachable and ready."""
