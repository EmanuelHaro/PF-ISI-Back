class OllamaEmbeddingProvider:
    def __init__(self, model_name: str = "nomic-embed-text"):
        self.model_name = model_name
        self._client = None
        self._embedding = None

    def _get_client(self):
        if self._client is None:
            try:
                from ollama import Client
            except ImportError as exc:
                raise RuntimeError(
                    "Ollama embeddings requested but package 'ollama' is not installed."
                ) from exc
            self._client = Client()
        return self._client

    def get_embedding_function(self):
        if self._embedding is None:
            try:
                from langchain_ollama import OllamaEmbeddings
            except ImportError as exc:
                raise RuntimeError(
                    "Ollama embeddings requested but package 'langchain-ollama' is not installed."
                ) from exc
            self._embedding = OllamaEmbeddings(model=self.model_name)
        return self._embedding

    def is_available(self) -> bool:
        try:
            self._get_client().ps()
            return True
        except Exception:
            return False

