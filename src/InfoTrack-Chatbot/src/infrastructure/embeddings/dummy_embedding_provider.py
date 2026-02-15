import hashlib


class _DummyEmbeddings:
    def __init__(self, dim: int):
        if dim <= 0:
            raise ValueError("dim must be > 0")
        self._dim = dim

    def _embed(self, text: str) -> list[float]:
        # Deterministic, dependency-free embeddings for offline tests.
        # Not suitable for production retrieval quality.
        digest = hashlib.sha256(text.encode("utf-8")).digest()
        out: list[float] = []
        i = 0
        while len(out) < self._dim:
            b = digest[i % len(digest)]
            # Map 0..255 -> -1..1
            out.append((b / 127.5) - 1.0)
            i += 1
        return out

    def embed_documents(self, texts: list[str]) -> list[list[float]]:
        return [self._embed(t) for t in texts]

    def embed_query(self, text: str) -> list[float]:
        return self._embed(text)


class DummyEmbeddingProvider:
    def __init__(self, dim: int = 64):
        self._dim = dim
        self._embedding = None

    def get_embedding_function(self):
        if self._embedding is None:
            self._embedding = _DummyEmbeddings(dim=self._dim)
        return self._embedding

    def is_available(self) -> bool:
        return True

