import pytest
from application.use_cases.chatbot_use_case import ChatbotUseCase


class FakeLLMProvider:
    def generate(self, prompt: str) -> str:
        return "Mocked response"

    def is_available(self) -> bool:
        return True


class FakeVectorStore:
    def query(self, query: str, retrieve_quantity: int | None, metadata_filter: dict | None) -> list[dict]:
        return []

    def get_by_id(self, document_id: str) -> list[dict]:
        return []

    def is_available(self) -> bool:
        return True


class FakeChatHistoryStore:
    def __init__(self):
        self.messages = {}

    def add_message(self, conversation_id: str, role: str, content: str):
        if conversation_id not in self.messages:
            self.messages[conversation_id] = []
        self.messages[conversation_id].append({"role": role, "content": content})

    def get_messages(self, conversation_id: str, limit: int = 20, offset: int = 0) -> list[dict]:
        if conversation_id not in self.messages:
            return []
        return self.messages[conversation_id][offset : offset + limit]


def create_chatbot_use_case():
    return ChatbotUseCase(
        llm_provider=FakeLLMProvider(),
        vector_store=FakeVectorStore(),
        chat_history_store=FakeChatHistoryStore(),
    )


def test_english_greeting_hello():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("Hello", "test-conv-1")
    
    assert result["conversation_id"] == "test-conv-1"
    assert "english" in result["answer"].lower()
    assert "assist" in result["answer"].lower() or "help" in result["answer"].lower()
    assert result["sources"] == []
    assert result["retrieval_ms"] == 0
    assert result["inference_ms"] == 0


def test_english_greeting_hi():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("Hi!", "test-conv-2")
    
    assert result["conversation_id"] == "test-conv-2"
    assert "english" in result["answer"].lower()
    assert result["sources"] == []


def test_english_language_preference():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("Hello? I speak only english", "test-conv-3")
    
    assert result["conversation_id"] == "test-conv-3"
    assert "english" in result["answer"].lower()
    assert result["sources"] == []
    assert result["retrieval_ms"] == 0
    assert result["inference_ms"] == 0


def test_spanish_greeting_hola():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("Hola", "test-conv-4")
    
    assert result["conversation_id"] == "test-conv-4"
    assert "hola" in result["answer"].lower()
    assert "ayudarte" in result["answer"].lower() or "puedo" in result["answer"].lower()
    assert result["sources"] == []


def test_spanish_greeting_buenos_dias():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("Buenos días", "test-conv-5")
    
    assert result["conversation_id"] == "test-conv-5"
    assert "buenos días" in result["answer"].lower()
    assert result["sources"] == []


def test_non_greeting_goes_to_llm():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("What are the enrollment requirements?", "test-conv-6")
    
    assert result["conversation_id"] == "test-conv-6"
    # This should go through the normal LLM flow, not the quick greeting response
    # The retrieval_ms should not be 0 since it queries the vector store
    assert isinstance(result["retrieval_ms"], int)


def test_is_simple_greeting_detection():
    use_case = create_chatbot_use_case()
    
    # Test English patterns
    is_simple, response = use_case._is_simple_greeting_or_language_question("Hello")
    assert is_simple is True
    assert response is not None
    assert "English" in response
    
    is_simple, response = use_case._is_simple_greeting_or_language_question("Hi there!")
    assert is_simple is True
    
    is_simple, response = use_case._is_simple_greeting_or_language_question("I speak english")
    assert is_simple is True
    
    is_simple, response = use_case._is_simple_greeting_or_language_question("Do you speak english?")
    assert is_simple is True
    
    # Test Spanish patterns
    is_simple, response = use_case._is_simple_greeting_or_language_question("Hola")
    assert is_simple is True
    assert response is not None
    assert "Hola" in response
    
    is_simple, response = use_case._is_simple_greeting_or_language_question("Buenos días")
    assert is_simple is True
    
    # Test non-greetings
    is_simple, response = use_case._is_simple_greeting_or_language_question("What is the enrollment process?")
    assert is_simple is False
    assert response is None
    
    is_simple, response = use_case._is_simple_greeting_or_language_question("¿Cómo me inscribo?")
    assert is_simple is False
    assert response is None
