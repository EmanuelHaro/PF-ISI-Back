import os


def build_llm_provider():
    # Default to OpenAI: local dev/prod typically provides OPENAI_API_KEY.
    # Ollama remains available as an override via LLM_PROVIDER=ollama.
    provider = os.getenv("LLM_PROVIDER", "openai").strip().lower()

    if provider == "openai":
        from infrastructure.llm.openai_provider import OpenAILLMProvider
        model_name = os.getenv("OPENAI_MODEL", "gpt-4o-mini")
        return OpenAILLMProvider(model_name=model_name, api_key=os.getenv("OPENAI_API_KEY"))

    model_name = os.getenv("OLLAMA_MODEL", "llama3.1:8b")
    from infrastructure.llm.ollama_provider import OllamaLLMProvider
    return OllamaLLMProvider(model_name=model_name)
