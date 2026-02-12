import os


class OpenAILLMProvider:
    def __init__(self, model_name: str = "gpt-4o-mini", api_key: str | None = None):
        self.model_name = model_name
        self.api_key = api_key or os.getenv("OPENAI_API_KEY")

    def _get_client(self):
        if not self.api_key:
            raise RuntimeError("OPENAI_API_KEY is required when LLM_PROVIDER=openai")

        try:
            from openai import OpenAI
        except ImportError as exc:
            raise RuntimeError(
                "OpenAI provider requested but package 'openai' is not installed."
            ) from exc

        return OpenAI(api_key=self.api_key)

    def generate(self, prompt: str) -> str:
        client = self._get_client()
        response = client.responses.create(model=self.model_name, input=prompt)
        return response.output_text

    def is_available(self) -> bool:
        try:
            client = self._get_client()
            client.models.list()
            return True
        except Exception:
            return False
