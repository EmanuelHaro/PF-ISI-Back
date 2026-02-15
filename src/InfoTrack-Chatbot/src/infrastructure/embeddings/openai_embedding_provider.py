import os


class _OpenAIEmbeddingsAdapter:
    def __init__(self, model_name: str, api_key: str):
        self.model_name = model_name
        self.api_key = api_key
        self._client = None

    def _get_client(self):
        if self._client is None:
            try:
                from openai import OpenAI
            except ImportError as exc:
                raise RuntimeError(
                    "OpenAI embeddings requested but package 'openai' is not installed."
                ) from exc
            self._client = OpenAI(api_key=self.api_key)
        return self._client

    def embed_documents(self, texts: list[str]) -> list[list[float]]:
        if not texts:
            return []
        response = self._get_client().embeddings.create(model=self.model_name, input=texts)
        return [item.embedding for item in response.data]

    def embed_query(self, text: str) -> list[float]:
        response = self._get_client().embeddings.create(model=self.model_name, input=text)
        return response.data[0].embedding


class OpenAIEmbeddingProvider:
    def __init__(self, model_name: str = "text-embedding-3-small", api_key: str | None = None):
        self.model_name = model_name
        self.api_key = api_key or os.getenv("OPENAI_API_KEY")
        self._embedding = None

    def get_embedding_function(self):
        if not self.api_key:
            raise RuntimeError("OPENAI_API_KEY is required when EMBEDDING_PROVIDER=openai")
        if self._embedding is None:
            self._embedding = _OpenAIEmbeddingsAdapter(model_name=self.model_name, api_key=self.api_key)
        return self._embedding

    def is_available(self) -> bool:
        try:
            if not self.api_key:
                return False
            try:
                from openai import OpenAI
            except ImportError:
                return False
            client = OpenAI(api_key=self.api_key)
            client.models.list()
            return True
        except Exception:
            return False
