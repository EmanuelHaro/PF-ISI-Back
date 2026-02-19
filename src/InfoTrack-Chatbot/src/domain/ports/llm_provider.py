from typing import Iterator, Protocol


class LLMProvider(Protocol):
    def generate(self, prompt: str) -> str:
        """Generate a response from the given prompt."""

    def stream(self, prompt: str) -> Iterator[str]:
        """Yield response chunks from the given prompt."""

    def is_available(self) -> bool:
        """Return whether the provider is reachable and ready."""
