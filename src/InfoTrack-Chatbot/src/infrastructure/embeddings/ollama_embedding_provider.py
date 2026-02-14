from ollama import Client
from langchain_ollama import OllamaEmbeddings


class OllamaEmbeddingProvider:
    def __init__(self, model_name: str = "nomic-embed-text"):
        self.model_name = model_name
        self._client = Client()
        self._embedding = None

    def get_embedding_function(self):
        if self._embedding is None:
            self._embedding = OllamaEmbeddings(model=self.model_name)
        return self._embedding

    def is_available(self) -> bool:
        try:
            self._client.ps()
            return True
        except Exception:
            return False
