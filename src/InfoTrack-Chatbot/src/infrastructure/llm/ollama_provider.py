from langchain_ollama.llms import OllamaLLM
from ollama import Client
from typing import Iterator


class OllamaLLMProvider:
    def __init__(self, model_name: str = "llama3.1:8b"):
        self.model_name = model_name
        self._client = Client()
        self._model = None

    def _get_model(self):
        if self._model is None:
            self._model = OllamaLLM(model=self.model_name, temperature=0.82, keep_alive="10m")
        return self._model

    def generate(self, prompt: str) -> str:
        model = self._get_model()
        return model.invoke(prompt)

    def stream(self, prompt: str) -> Iterator[str]:
        model = self._get_model()
        for chunk in model.stream(prompt):
            if chunk:
                yield chunk

    def is_available(self) -> bool:
        try:
            self._client.ps()
            return True
        except Exception:
            return False
