from application.use_cases.chatbot_use_case import ChatbotUseCase


class FakeLLMProvider:
    def __init__(self):
        self.generate_calls = 0
        self.last_prompt = None

    def generate(self, prompt: str) -> str:
        self.generate_calls += 1
        self.last_prompt = prompt
        if "You are an intent router for a UTN/InfoTrack chatbot." in prompt:
            if "Current message: 3" in prompt:
                return '{"intent":"turnos_menu_option","option":3}'
            if "Current message: Cual era esa consulta?" in prompt:
                return '{"intent":"turnos_menu_recap","option":null}'
            if "Current message: No, quiero saber que te mande antes" in prompt:
                return '{"intent":"memory_last_user_message","option":null}'
            if "Current message: Me recuerrdas de que hablamos antes?" in prompt:
                return '{"intent":"memory_last_user_message","option":null}'
            if "Current message: El primero cual fue?" in prompt:
                return '{"intent":"memory_last_user_message","option":null}'
            if "Current message: Quiero saber como te llamas" in prompt:
                return '{"intent":"assistant_identity","option":null}'
            return '{"intent":"none","option":null}'
        if "You are a router for a UTN/InfoTrack FAQ chatbot." in prompt:
            if "Current message: Como estas?" in prompt:
                return '{"action":"respond_direct","query":null}'
            if "Current message: Que papeles necesito? Que condiciones?" in prompt:
                return '{"action":"retrieve","query":"documentación requisitos condiciones trámite 5.3.1 excepción correlatividades"}'
            return '{"action":"retrieve","query":"turnos requisitos documentación"}'
        if "You rewrite user follow-up questions for vector retrieval in a UTN/InfoTrack FAQ bot." in prompt:
            if "Current message: Que papeles necesito? Que condiciones?" in prompt:
                return '{"query":"documentación requisitos condiciones trámite 5.3.1 excepción correlatividades"}'
            return '{"query":"turnos requisitos documentación"}'
        return "Mocked response"

    def stream(self, prompt: str):
        yield "Mocked "
        yield "response"

    def is_available(self) -> bool:
        return True


class FakeVectorStore:
    def __init__(self):
        self.last_query = None
        self.last_retrieve_quantity = None
        self.last_metadata_filter = None

    def query(self, query: str, retrieve_quantity: int | None, metadata_filter: dict | None) -> list[dict]:
        self.last_query = query
        self.last_retrieve_quantity = retrieve_quantity
        self.last_metadata_filter = metadata_filter
        lowered = query.lower()
        if any(word in lowered for word in ("libro", "quijote", "novela", "clima", "weather")):
            return []
        return [{"id_faq": "1", "pregunta": "turno", "respuesta": "info", "relevance_score": 0.9}]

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
    llm = FakeLLMProvider()
    vector_store = FakeVectorStore()
    use_case = ChatbotUseCase(
        llm_provider=llm,
        vector_store=vector_store,
        chat_history_store=FakeChatHistoryStore(),
    )
    use_case._test_llm = llm
    use_case._test_vector_store = vector_store
    return use_case


def create_chatbot_use_case_with_empty_context():
    class EmptyVectorStore(FakeVectorStore):
        def query(self, query: str, retrieve_quantity: int | None, metadata_filter: dict | None) -> list[dict]:
            del query, retrieve_quantity, metadata_filter
            return []

    llm = FakeLLMProvider()
    use_case = ChatbotUseCase(
        llm_provider=llm,
        vector_store=EmptyVectorStore(),
        chat_history_store=FakeChatHistoryStore(),
    )
    use_case._test_llm = llm
    return use_case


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
    assert result["inference_ms"] >= 0
    assert result["answer"] == "Mocked response"
    assert result["sources"] == ["1"]
    assert use_case._test_llm.last_prompt is not None
    assert "question:" in use_case._test_llm.last_prompt.lower()
    assert "What are the enrollment requirements?" in use_case._test_llm.last_prompt


def test_out_of_scope_without_context_returns_domain_scope_message():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("Recomienda un libro de c#", "test-conv-9")

    assert result["conversation_id"] == "test-conv-9"
    assert "utn-frt" in result["answer"].lower()
    assert result["inference_ms"] == 0
    assert use_case._test_llm.generate_calls == 0


def test_out_of_scope_with_context_also_short_circuits_llm():
    use_case = create_chatbot_use_case()
    result = use_case.answer_message("Dime un capítulo del quijote", "test-conv-11")

    assert result["conversation_id"] == "test-conv-11"
    assert "utn-frt" in result["answer"].lower()
    assert result["inference_ms"] == 0
    assert use_case._test_llm.generate_calls == 0


def test_in_domain_without_context_uses_llm_response():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("Cambio de correlatividades", "test-conv-12")

    assert result["conversation_id"] == "test-conv-12"
    assert result["answer"] == "Mocked response"
    assert result["inference_ms"] >= 0
    assert use_case._test_llm.generate_calls >= 1


def test_short_turnos_query_returns_guided_options_without_llm():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("Turnos", "test-conv-13")

    assert result["conversation_id"] == "test-conv-13"
    assert "sobre turnos" in result["answer"].lower()
    assert "cómo sacar un turno" in result["answer"].lower()
    assert result["inference_ms"] == 0
    assert use_case._test_llm.generate_calls == 0


def test_turnos_menu_followup_numeric_option_uses_context():
    use_case = create_chatbot_use_case_with_empty_context()
    history = [
        {"autor": "bot", "contenido": "Sobre turnos, puedo ayudarte con:\n1. Qué documentación necesitás para un turno.\n2. Cómo sacar un turno.\n3. Cómo consultar o cancelar tu turno.\nDecime cuál opción necesitás."}
    ]

    result = use_case.answer_message("3", "test-conv-14", request_history=history)

    assert result["conversation_id"] == "test-conv-14"
    assert "mi turno" in result["answer"].lower()
    assert "cancelar" in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_turnos_menu_recap_request_uses_context():
    use_case = create_chatbot_use_case_with_empty_context()
    history = [
        {"autor": "bot", "contenido": "Sobre turnos, puedo ayudarte con:\n1. Qué documentación necesitás para un turno.\n2. Cómo sacar un turno.\n3. Cómo consultar o cancelar tu turno.\nDecime cuál opción necesitás."}
    ]

    result = use_case.answer_message("Cual era esa consulta?", "test-conv-15", request_history=history)

    assert result["conversation_id"] == "test-conv-15"
    assert "sobre turnos" in result["answer"].lower()
    assert "cómo sacar un turno" in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_memory_recall_with_long_phrase_uses_history():
    use_case = create_chatbot_use_case_with_empty_context()
    history = [
        {"autor": "bot", "contenido": "Sobre turnos, puedo ayudarte con:\n1...\nDecime cuál opción necesitás."},
        {"autor": "usuario", "contenido": "3"},
    ]

    result = use_case.answer_message("No, quiero saber que te mande antes", "test-conv-16", request_history=history)

    assert result["conversation_id"] == "test-conv-16"
    assert "tu mensaje anterior fue" in result["answer"].lower()
    assert "\"3\"" in result["answer"]
    assert result["inference_ms"] == 0


def test_memory_recall_skips_current_message_if_client_sent_it_in_history():
    use_case = create_chatbot_use_case_with_empty_context()
    current = "No, quiero saber que te mande antes"
    history = [
        {"autor": "usuario", "contenido": "3"},
        {"autor": "usuario", "contenido": current},
    ]

    result = use_case.answer_message(current, "test-conv-17", request_history=history)

    assert result["conversation_id"] == "test-conv-17"
    assert "\"3\"" in result["answer"]
    assert current not in result["answer"]
    assert result["inference_ms"] == 0


def test_assistant_identity_question_routes_without_retrieval_fallback():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("Quiero saber como te llamas", "test-conv-18")

    assert result["conversation_id"] == "test-conv-18"
    assert "uteniano" in result["answer"].lower()
    assert "infotrack" in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_ludem_easter_egg_triggers_only_on_exact_match():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("ludem software", "test-conv-18b")

    assert result["conversation_id"] == "test-conv-18b"
    assert "este software fue hecho con amor" in result["answer"].lower()
    assert "lucas depetris" in result["answer"].lower()
    assert "fabian cobos" in result["answer"].lower()
    assert result["inference_ms"] == 0

    regular = use_case.answer_message("Quiero info de ludem software", "test-conv-18c")
    assert regular["answer"] != result["answer"]


def test_ludem_easter_egg_hint_returns_riddle_for_team_company_queries():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message(
        "Dame una pista del easter egg de la empresa o equipo",
        "test-conv-18d",
    )

    assert result["conversation_id"] == "test-conv-18d"
    assert "acertijo" in result["answer"].lower()
    assert "empresa" in result["answer"].lower() or "compañía" in result["answer"].lower()
    assert "equipo de forma exacta" in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_ludem_easter_egg_spoiler_request_does_not_reveal_answer():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("Y cual es la respuesta?", "test-conv-18e")

    assert result["conversation_id"] == "test-conv-18e"
    assert "no hay spoilers" in result["answer"].lower()
    assert "ludem software" not in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_ludemco_guess_does_not_unlock_easter_egg():
    use_case = create_chatbot_use_case_with_empty_context()
    result = use_case.answer_message("ludemco software", "test-conv-18f")

    assert result["conversation_id"] == "test-conv-18f"
    assert "casi" in result["answer"].lower()
    assert "todo valió la pena" not in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_ack_with_prior_context_returns_ack_reply_not_domain_scope():
    use_case = create_chatbot_use_case()
    existing_history = [{"role": "user", "content": "hola"}, {"role": "assistant", "content": "ok"}]

    result = use_case.answer_message("Excelente", "test-conv-19", request_history=existing_history)

    assert result["conversation_id"] == "test-conv-19"
    assert "contame tu consulta" in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_memory_recall_skips_ack_messages_and_returns_last_meaningful():
    use_case = create_chatbot_use_case_with_empty_context()
    history = [
        {"autor": "usuario", "contenido": "Quiero saber como te llamas"},
        {"autor": "usuario", "contenido": "Excelente"},
        {"autor": "usuario", "contenido": "Me recuerrdas de que hablamos antes?"},
    ]

    result = use_case.answer_message("Me recuerrdas de que hablamos antes?", "test-conv-20", request_history=history)

    assert result["conversation_id"] == "test-conv-20"
    assert "quiero saber como te llamas" in result["answer"].lower()
    assert "excelente" not in result["answer"].lower()
    assert result["inference_ms"] == 0


def test_memory_recall_can_return_first_user_message():
    use_case = create_chatbot_use_case_with_empty_context()
    history = [
        {"autor": "usuario", "contenido": "hola"},
        {"autor": "usuario", "contenido": "Quiero realizar la resolucion 531"},
        {"autor": "usuario", "contenido": "Quiero hacer la libreta universitaria"},
    ]

    result = use_case.answer_message("El primero cual fue?", "test-conv-21", request_history=history)

    assert result["conversation_id"] == "test-conv-21"
    assert "tu primer mensaje fue" in result["answer"].lower()
    assert "\"Quiero realizar la resolucion 531\"" in result["answer"]
    assert result["inference_ms"] == 0


def test_simple_greeting_with_existing_history_does_not_repeat_welcome():
    use_case = create_chatbot_use_case()
    existing_history = [{"role": "bot", "content": "¡Hola! Soy Uteniano 😎. ¿En qué puedo ayudarte hoy?"}]

    result = use_case.answer_message("Hola", "test-conv-7", request_history=existing_history)

    assert result["conversation_id"] == "test-conv-7"
    assert "contame tu consulta" in result["answer"].lower()
    assert result["sources"] == []
    assert result["retrieval_ms"] == 0
    assert result["inference_ms"] == 0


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

    # Mixed greeting + intent should be treated as intent, not simple greeting
    is_simple, response = use_case._is_simple_greeting_or_language_question("Hola, ¿cómo me inscribo?")
    assert is_simple is False
    assert response is None
    
    # Test non-greetings
    is_simple, response = use_case._is_simple_greeting_or_language_question("What is the enrollment process?")
    assert is_simple is False
    assert response is None
    
    is_simple, response = use_case._is_simple_greeting_or_language_question("¿Cómo me inscribo?")
    assert is_simple is False
    assert response is None


def test_message_limit_uses_sliding_window_without_error():
    use_case = create_chatbot_use_case()
    use_case.max_user_messages = 1

    result = use_case.answer_message(
        "Hola",
        "test-conv-8",
        request_history=[
            {"autor": "usuario", "contenido": "hola previa"},
            {"autor": "bot", "contenido": "respuesta previa"},
        ],
    )

    assert result["conversation_id"] == "test-conv-8"
    assert "contame tu consulta" in result["answer"].lower()


def test_ack_without_intent_with_history_returns_ack_message():
    use_case = create_chatbot_use_case()
    existing_history = [{"role": "user", "content": "hola"}, {"role": "assistant", "content": "ok"}]

    result = use_case.answer_message("wow", "test-conv-10", request_history=existing_history)

    assert result["conversation_id"] == "test-conv-10"
    assert "contame tu consulta" in result["answer"].lower()


def test_followup_rewrites_retrieval_query_using_history():
    use_case = create_chatbot_use_case()
    history = [
        {"autor": "usuario", "contenido": "Quiero pedir excepción 5.3.1"},
        {"autor": "bot", "contenido": "Perfecto, ¿qué necesitas saber?"},
    ]

    result = use_case.answer_message(
        "Que papeles necesito? Que condiciones?",
        "test-conv-22",
        request_history=history,
    )

    assert result["conversation_id"] == "test-conv-22"
    assert "5.3.1" in (use_case._test_vector_store.last_query or "")
    assert result["inference_ms"] >= 0


def test_router_direct_path_probes_retrieval_with_raw_message():
    use_case = create_chatbot_use_case()

    result = use_case.answer_message("Como estas?", "test-conv-23")

    assert result["conversation_id"] == "test-conv-23"
    assert use_case._test_vector_store.last_query == "Como estas?"
    assert use_case._test_vector_store.last_retrieve_quantity == 5
    assert use_case._test_vector_store.last_metadata_filter == {"type": "faq"}
    assert result["inference_ms"] >= 0


def test_short_domain_query_prefers_retrieval_without_router():
    use_case = create_chatbot_use_case()

    result = use_case.answer_message("tutora", "test-conv-24")

    assert result["conversation_id"] == "test-conv-24"
    assert use_case._test_vector_store.last_query == "tutora"


def test_llm_prompt_contains_history_and_retrieved_context():
    use_case = create_chatbot_use_case()
    history = [
        {"autor": "usuario", "contenido": "Quiero pedir excepción 5.3.1"},
        {"autor": "bot", "contenido": "Perfecto, ¿qué necesitas saber?"},
    ]

    result = use_case.answer_message(
        "Que papeles necesito? Que condiciones?",
        "test-conv-25",
        request_history=history,
    )

    assert result["conversation_id"] == "test-conv-25"
    assert result["answer"] == "Mocked response"
    assert result["sources"] == ["1"]
    assert use_case._test_llm.last_prompt is not None
    assert "Previous conversation:" in use_case._test_llm.last_prompt
    assert "Current user question:" in use_case._test_llm.last_prompt
    assert "Que papeles necesito? Que condiciones?" in use_case._test_llm.last_prompt
    assert "id_faq" in use_case._test_llm.last_prompt
