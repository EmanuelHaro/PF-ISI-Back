from uuid import uuid4
from time import perf_counter
import re
import os
import json
from typing import Iterator, Literal
from langchain_core.prompts import ChatPromptTemplate
from pydantic import BaseModel, Field

from domain.ports.chat_history_store import ChatHistoryStore
from domain.ports.llm_provider import LLMProvider
from domain.ports.vector_store import VectorStore
from services.templates import QA_TEMPLATE_SHORT


class RetrievalDecision(BaseModel):
    action: Literal["retrieve", "respond_direct"] = Field(
        description="Whether retrieval should be used for this turn."
    )
    query: str | None = Field(
        default=None,
        description="Standalone retrieval query when action is retrieve.",
    )


class ChatbotUseCase:
    INTENT_ACK_NO_INTENT = "ack_no_intent"
    INTENT_GREETING = "greeting"
    INTENT_REPEATED_GREETING = "repeated_greeting"
    INTENT_TURNOS_GENERAL = "turnos_general"
    INTENT_OUT_OF_SCOPE = "out_of_scope"
    INTENT_NO_CONTEXT = "no_context"
    INTENT_RAG = "rag"
    INTENT_MEMORY_RECALL = "memory_recall"
    INTENT_ASSISTANT_IDENTITY = "assistant_identity"
    INTENT_EASTER_EGG = "easter_egg"

    def __init__(self, llm_provider: LLMProvider, vector_store: VectorStore, chat_history_store: ChatHistoryStore):
        self.llm_provider = llm_provider
        self.vector_store = vector_store
        self.chat_history_store = chat_history_store
        self.qa_prompt = ChatPromptTemplate.from_template(QA_TEMPLATE_SHORT)
        self.max_user_messages = int(os.getenv("CHAT_MAX_USER_MESSAGES", "30"))
        self.retrieve_top_k = max(1, int(os.getenv("CHAT_RETRIEVE_TOP_K", "5")))
        self.min_vector_relevance = float(os.getenv("CHAT_MIN_VECTOR_RELEVANCE", "0.35"))
        self.enable_context_intent_router = os.getenv("CHAT_ENABLE_CONTEXT_INTENT_ROUTER", "true").strip().lower() in {"1", "true", "yes", "on"}
        self.enable_retrieval_query_rewrite = os.getenv("CHAT_ENABLE_RETRIEVAL_QUERY_REWRITE", "true").strip().lower() in {"1", "true", "yes", "on"}
        self.domain_scope_reply_es = (
            "Solo puedo responder consultas de UTN-FRT e InfoTrack basadas en las FAQs y documentos disponibles. "
            "Preguntame por un trámite, requisito o turno."
        )
        self.domain_scope_reply_en = (
            "I can only answer UTN-FRT and InfoTrack questions based on the available FAQs and documents. "
            "Ask me about a procedure, requirement, or queue/turn status."
        )
        self.no_context_reply_es = (
            "No encontré información específica sobre esa consulta en las FAQs/documentos cargados. "
            "Podés reformularla o consultar al Departamento de Alumnos."
        )
        self.no_context_reply_en = (
            "I could not find specific information for that question in the loaded FAQs/documents. "
            "You can rephrase it or contact the student office."
        )
        self.turnos_hint_reply_es = (
            "Sobre turnos, puedo ayudarte con:\n"
            "1. Qué documentación necesitás para un turno.\n"
            "2. Cómo sacar un turno.\n"
            "3. Cómo consultar o cancelar tu turno.\n"
            "Decime cuál opción necesitás."
        )
        self.turnos_hint_reply_en = (
            "About queue turns, I can help with:\n"
            "1. Required documentation for a turn.\n"
            "2. How to request a turn.\n"
            "3. How to check or cancel your turn.\n"
            "Tell me which option you need."
        )
        self.assistant_identity_reply_es = (
            "Soy Uteniano, el asistente virtual de InfoTrack para UTN-FRT. "
            "Puedo ayudarte con turnos, trámites y requisitos."
        )
        self.assistant_identity_reply_en = (
            "I'm Uteniano, the InfoTrack virtual assistant for UTN-FRT. "
            "I can help with queue turns, procedures, and requirements."
        )
        self.easter_egg_ludem_reply = (
            "💙 A veces el código no es solo código.\n"
            "Es noches largas, apuntes gastados, mates fríos y volver a empezar cuando parecía imposible.\n"
            "Es estudiar mientras la vida pasa, caerse, levantarse y seguir.\n"
            "Este software fue hecho con amor y esfuerzo por:\n"
            "Lucas Depetris, Daniela Diaz, Emanuel Haro, Maribel Masucci y Fabian Cobos.\n"
            "Estamos a un paso de recibirnos, y cada línea de este proyecto lleva un pedacito de ese sueño que comenzamos hace tantos años.\n"
            "Desde que pisamos por primera vez la facultad, en el camino conocimos profesores, compañeros y amigos "
            "que ojalá duren para toda la vida.\n"
            "Y cuando todo esto termine, ojalá siempre recordemos que no llegamos solos: llegamos juntos. 🤍✨"
        )
        self.easter_egg_hint_reply = (
            "🕵️‍♂️ Acertijo: hubo un equipo que arrancó haciendo videojuegos de lengua de señas 🎮🤟\n"
            "y después evolucionó a construir InfoTrack entre commits, café y cero sueño ☕💻.\n"
            "Si querés desbloquear el easter egg, nombrá a esa empresa/compañía/equipo de forma exacta 😉"
        )
        self.easter_egg_no_spoiler_reply = (
            "😄 Buena jugada, pero no hay spoilers. Probá con el nombre exacto de la empresa/equipo."
        )
        self.easter_egg_close_reply = (
            "👀 Casi... vas bien, pero no es ese nombre exacto. Intentá de nuevo."
        )

    def _normalize_message(self, message: str) -> str:
        normalized = message.lower().strip()
        normalized = re.sub(r"\s+", " ", normalized)
        # Keep alphanumerics and spanish accents; normalize punctuation as spaces.
        normalized = re.sub(r"[^a-z0-9áéíóúüñ\s]", " ", normalized)
        normalized = re.sub(r"\s+", " ", normalized).strip()
        return normalized

    def _is_simple_greeting_or_language_question(self, message: str) -> tuple[bool, str | None]:
        """
        Detect simple greetings or language preference questions.
        Returns (is_simple, suggested_response)
        """
        message_lower = self._normalize_message(message)
        
        # Common responses
        english_only_response = "No problem! I'll respond in English. How can I assist you? 😊"
        
        greeting_tokens_en = {"hello", "hi", "hey"}
        greeting_tokens_es = {
            "hola",
            "buenos dias",
            "buenos días",
            "buenas tardes",
            "buenas noches",
            "buen dia",
            "buen día",
        }
        words = message_lower.split()
        first_two_words = " ".join(words[:2]) if words else ""

        # English greetings only when message is greeting-only or very short (avoid hijacking intent)
        if message_lower in greeting_tokens_en or (words and words[0] in greeting_tokens_en and len(words) <= 2):
            return True, "Hello! I can help you in English. How can I assist you today? I'm here to answer questions about university proceedings and the InfoTrack platform. 😊"

        if "i speak english" in message_lower or "i speak only english" in message_lower:
            return True, "Great! I can communicate in English. How can I help you today? 😊"
        if "do you speak english" in message_lower:
            return True, "Yes, I do! I can help you in English. What would you like to know? 😊"
        if "english only" in message_lower or "speak only english" in message_lower:
            return True, english_only_response

        # Spanish greetings only when greeting-only or very short.
        if message_lower.startswith("buenos dias") or message_lower.startswith("buenos días"):
            return True, "¡Buenos días! ¿Cómo puedo ayudarte? 😊"
        if message_lower.startswith("buenas tardes"):
            return True, "¡Buenas tardes! ¿En qué puedo asistirte? 😊"
        if message_lower.startswith("buenas noches"):
            return True, "¡Buenas noches! ¿En qué puedo ayudarte? 😊"

        if (
            message_lower in greeting_tokens_es
            or (first_two_words in {"buenos dias", "buenos días", "buenas tardes", "buenas noches"} and len(words) <= 3)
            or (words and words[0] == "hola" and len(words) <= 2)
        ):
            return True, "¡Hola! ¿En qué puedo ayudarte hoy? Estoy aquí para responder preguntas sobre trámites universitarios y la plataforma InfoTrack. 😊"
        
        return False, None

    def _looks_english(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        english_markers = {
            "hello",
            "hi",
            "hey",
            "please",
            "book",
            "library",
            "chapter",
            "summary",
            "what",
            "how",
            "where",
            "can",
            "you",
        }
        words = set(normalized.split())
        return len(words.intersection(english_markers)) > 0

    def _domain_scope_reply(self, message: str) -> str:
        return self.domain_scope_reply_en if self._looks_english(message) else self.domain_scope_reply_es

    def _no_context_reply(self, message: str) -> str:
        return self.no_context_reply_en if self._looks_english(message) else self.no_context_reply_es

    def _turnos_hint_reply(self, message: str) -> str:
        return self.turnos_hint_reply_en if self._looks_english(message) else self.turnos_hint_reply_es

    def _assistant_identity_reply(self, message: str) -> str:
        return self.assistant_identity_reply_en if self._looks_english(message) else self.assistant_identity_reply_es

    def _is_ludem_easter_egg_trigger(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        return normalized == "ludem software"

    def _is_ludem_easter_egg_hint_request(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        has_core_trigger = "easter egg" in normalized or "acertijo" in normalized
        has_team_context = any(
            word in normalized
            for word in {"empresa", "compania", "compañia", "equipo", "videojuegos", "realidad virtual"}
        )
        has_ludem_context = "ludem" in normalized
        return has_core_trigger or (has_ludem_context and has_team_context)

    def _is_easter_egg_spoiler_request(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        spoiler_phrases = {
            "y cual es la respuesta",
            "y cuál es la respuesta",
            "cual es la respuesta",
            "cuál es la respuesta",
            "dime la respuesta",
            "decime la respuesta",
        }
        return any(phrase in normalized for phrase in spoiler_phrases)

    def _is_wrong_ludem_guess(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        return normalized in {"ludemco", "ludemco software"}

    def _has_domain_signal(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        words = set(normalized.split())
        domain_markers = {
            "utn",
            "frt",
            "infotrack",
            "tramite",
            "tramites",
            "trámite",
            "trámites",
            "turno",
            "turnos",
            "legajo",
            "inscripcion",
            "inscripción",
            "equivalencias",
            "correlativas",
            "cursado",
            "materia",
            "materias",
            "alumnos",
            "documento",
            "documentos",
            "tutor",
            "tutora",
            "tutores",
            "tutoria",
            "tutoría",
            "proyecto",
            "final",
        }
        return len(words.intersection(domain_markers)) > 0

    def _is_out_of_scope_query(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        words = set(normalized.split())
        if not words:
            return False

        domain_keywords = {
            "utn",
            "frt",
            "infotrack",
            "tramite",
            "tramites",
            "trámite",
            "trámites",
            "turno",
            "turnos",
            "legajo",
            "inscripcion",
            "inscripción",
            "equivalencias",
            "correlativas",
            "cursado",
            "materia",
            "materias",
            "departamento",
            "alumnos",
            "faq",
            "faqs",
            "documento",
            "documentos",
            "certificado",
        }

        off_topic_keywords = {
            "libro",
            "libros",
            "book",
            "books",
            "quijote",
            "novela",
            "novelas",
            "capitulo",
            "capítulo",
            "resumen",
            "summary",
            "poema",
            "poesía",
            "poesia",
            "receta",
            "recetas",
            "pelicula",
            "películas",
            "peliculas",
            "musica",
            "música",
            "clima",
            "weather",
            "cancion",
            "canción",
        }

        mentions_domain = len(words.intersection(domain_keywords)) > 0
        mentions_off_topic = len(words.intersection(off_topic_keywords)) > 0
        return mentions_off_topic and not mentions_domain

    def _best_vector_relevance(self, context: list[dict]) -> float | None:
        best = None
        for item in context:
            score = item.get("relevance_score")
            if score is None:
                score = item.get("score")
            if score is None:
                continue
            try:
                value = float(score)
            except (TypeError, ValueError):
                continue
            if best is None or value > best:
                best = value
        return best

    def _is_short_turnos_query(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        return normalized in {"turno", "turnos"}

    def _is_identity_meta_candidate(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        patterns = {
            "como te llamas",
            "cómo te llamas",
            "cual es tu nombre",
            "cuál es tu nombre",
            "quien eres",
            "quién eres",
            "quien sos",
            "quién sos",
            "what is your name",
            "who are you",
        }
        return any(pattern in normalized for pattern in patterns)

    def _route_pre_retrieval_intent(self, message: str, has_prior_context: bool) -> tuple[str, str] | None:
        if self._is_ludem_easter_egg_trigger(message):
            return self.INTENT_EASTER_EGG, self.easter_egg_ludem_reply
        if self._is_wrong_ludem_guess(message):
            return self.INTENT_EASTER_EGG, self.easter_egg_close_reply
        if self._is_easter_egg_spoiler_request(message):
            return self.INTENT_EASTER_EGG, self.easter_egg_no_spoiler_reply
        if self._is_ludem_easter_egg_hint_request(message):
            return self.INTENT_EASTER_EGG, self.easter_egg_hint_reply

        if has_prior_context and self._is_ack_without_intent(message):
            return self.INTENT_ACK_NO_INTENT, self._ack_reply(message)

        is_simple, suggested_response = self._is_simple_greeting_or_language_question(message)
        if is_simple and suggested_response:
            if has_prior_context:
                return self.INTENT_REPEATED_GREETING, self._reply_for_repeated_greeting(message)
            return self.INTENT_GREETING, suggested_response

        if self._is_short_turnos_query(message):
            return self.INTENT_TURNOS_GENERAL, self._turnos_hint_reply(message)

        return None

    def _route_post_retrieval_intent(
        self,
        message: str,
        context: list[dict],
        best_relevance: float | None,
        has_prior_context: bool,
    ) -> tuple[str, str | None]:
        if not context:
            if self._is_out_of_scope_query(message):
                return self.INTENT_OUT_OF_SCOPE, self._domain_scope_reply(message)
            # Prefer letting the LLM answer naturally (using domain/system prompt)
            # even when retrieval returns no FAQ chunks.
            return self.INTENT_RAG, None

        if best_relevance is not None and best_relevance < self.min_vector_relevance:
            if self._is_out_of_scope_query(message):
                return self.INTENT_OUT_OF_SCOPE, self._domain_scope_reply(message)
            # Use RAG path for weak matches too, so wording is generated by LLM
            # instead of a rigid fixed fallback.
            return self.INTENT_RAG, None

        return self.INTENT_RAG, None

    def _is_ack_without_intent(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        if not normalized:
            return True
        acks = {
            "ok",
            "oki",
            "dale",
            "gracias",
            "wow",
            "si",
            "sí",
            "no",
            "nada",
            "a",
            "genial",
            "perfecto",
            "bueno",
            "excelente",
        }
        words = normalized.split()
        return len(words) <= 2 and all(word in acks for word in words)

    def _is_low_information_user_message(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        if not normalized:
            return True
        if self._is_ack_without_intent(message):
            return True
        is_greeting, _ = self._is_simple_greeting_or_language_question(message)
        return is_greeting

    def _ack_reply(self, message: str) -> str:
        if self._looks_english(message):
            return "Great, tell me your query and I'll help you."
        return "Perfecto. Contame tu consulta y te ayudo."

    def _reply_for_repeated_greeting(self, message: str) -> str:
        normalized = self._normalize_message(message)
        if normalized.startswith("hello") or normalized.startswith("hi") or normalized.startswith("hey"):
            return "Great, I'm here to help. Tell me your question and we can continue."
        return "Perfecto, ya te estoy leyendo. Contame tu consulta y te ayudo."

    def _is_user_role(self, role: str | None) -> bool:
        normalized = (role or "").strip().lower()
        return normalized in {"user", "usuario"}

    def _is_assistant_role(self, role: str | None) -> bool:
        normalized = (role or "").strip().lower()
        return normalized in {"assistant", "bot", "asistente"}

    def _history_role(self, item: dict) -> str | None:
        return item.get("role") or item.get("autor")

    def _history_content(self, item: dict) -> str:
        return (item.get("content") or item.get("contenido") or "").strip()

    def _last_assistant_message(self, history: list[dict]) -> str:
        for item in reversed(history):
            if self._is_assistant_role(self._history_role(item)):
                return self._history_content(item)
        return ""

    def _is_turnos_menu_message(self, text: str) -> bool:
        normalized = self._normalize_message(text)
        return (
            "sobre turnos puedo ayudarte" in normalized
            and "decime" in normalized
            and ("opcion" in normalized or "opción" in normalized)
        )

    def _parse_turnos_menu_option(self, message: str) -> int | None:
        normalized = self._normalize_message(message)
        if normalized in {"1", "2", "3"}:
            return int(normalized)
        if normalized in {"opcion 1", "opción 1"}:
            return 1
        if normalized in {"opcion 2", "opción 2"}:
            return 2
        if normalized in {"opcion 3", "opción 3"}:
            return 3
        return None

    def _is_turnos_menu_recap_request(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        recap_phrases = {
            "cual era esa consulta",
            "cuál era esa consulta",
            "cuales eran las opciones",
            "cuáles eran las opciones",
            "que opciones habia",
            "qué opciones había",
            "recordame las opciones",
            "recordame",
            "repeti",
            "repetí",
        }
        return normalized in recap_phrases

    def _turnos_option_reply(self, option: int, message: str) -> str:
        if option == 1:
            return (
                "Para documentación de turno, consultame por ejemplo: "
                "\"¿Qué documentación necesito para un turno?\"."
            )
        if option == 2:
            return (
                "Para sacar un turno: ingresá a la pantalla de solicitar turno, completá trámite y legajo "
                "(si corresponde), y confirmá. Si ya tenés uno activo, no te dejará crear otro."
            )
        if option == 3:
            return (
                "Para consultar o cancelar tu turno: abrí la vista \"Mi turno\". "
                "Ahí podés ver estado, personas adelante y usar la opción de cancelar."
            )
        return self._turnos_hint_reply(message)

    def _extract_json_object(self, text: str) -> dict | None:
        candidate = text.strip()
        if not candidate:
            return None
        try:
            return json.loads(candidate)
        except json.JSONDecodeError:
            start = candidate.find("{")
            end = candidate.rfind("}")
            if start == -1 or end == -1 or end <= start:
                return None
            try:
                return json.loads(candidate[start : end + 1])
            except json.JSONDecodeError:
                return None

    def _route_contextual_followup_with_llm(self, message: str, history: list[dict]) -> tuple[str, str] | None:
        if not self.enable_context_intent_router:
            return None
        if not self.llm_provider.is_available():
            return None

        last_assistant = self._last_assistant_message(history) or "(none)"
        last_user = self._last_user_message(history) or "(none)"
        router_prompt = (
            "You are an intent router for a UTN/InfoTrack chatbot.\n"
            "Classify the current user message using the previous conversation.\n"
            "Return ONLY valid JSON with this schema:\n"
            "{\"intent\":\"turnos_menu_option|turnos_menu_recap|memory_last_user_message|assistant_identity|none\",\"option\":1|2|3|null}\n"
            "Rules:\n"
            "- turnos_menu_option: user answers with 1/2/3 after a turns menu.\n"
            "- turnos_menu_recap: user asks to repeat menu/options.\n"
            "- memory_last_user_message: user asks what they said before.\n"
            "- assistant_identity: user asks your name, who you are, or what you can do.\n"
            "- none: anything else.\n\n"
            f"Last assistant message: {last_assistant}\n"
            f"Last user message: {last_user}\n"
            f"Current message: {message}\n"
        )

        try:
            raw = self.llm_provider.generate(router_prompt)
        except Exception:
            return None
        parsed = self._extract_json_object(raw)
        if not parsed:
            return None

        intent = str(parsed.get("intent", "none")).strip().lower()
        option = parsed.get("option")

        if intent == "turnos_menu_option":
            try:
                option_int = int(option)
            except (TypeError, ValueError):
                return None
            if option_int in {1, 2, 3}:
                return self.INTENT_TURNOS_GENERAL, self._turnos_option_reply(option_int, message)
            return None
        if intent == "turnos_menu_recap":
            return self.INTENT_TURNOS_GENERAL, self._turnos_hint_reply(message)
        if intent == "memory_last_user_message":
            return self.INTENT_MEMORY_RECALL, self._memory_recall_reply(history, message)
        if intent == "assistant_identity":
            return self.INTENT_ASSISTANT_IDENTITY, self._assistant_identity_reply(message)

        return None

    def _route_turnos_menu_followup_intent(self, message: str, history: list[dict]) -> tuple[str, str] | None:
        if not history:
            return None

        last_assistant = self._last_assistant_message(history)
        if not self._is_turnos_menu_message(last_assistant):
            return None

        option = self._parse_turnos_menu_option(message)
        if option is not None:
            return self.INTENT_TURNOS_GENERAL, self._turnos_option_reply(option, message)

        if self._is_turnos_menu_recap_request(message):
            return self.INTENT_TURNOS_GENERAL, self._turnos_hint_reply(message)

        return None

    def _decide_retrieval_action(self, message: str, history: list[dict]) -> RetrievalDecision:
        normalized = self._normalize_message(message)
        words = normalized.split()
        is_greeting, _ = self._is_simple_greeting_or_language_question(message)
        if (
            words
            and len(words) <= 3
            and self._has_domain_signal(message)
            and not is_greeting
            and not self._is_ack_without_intent(message)
            and not self._is_out_of_scope_query(message)
        ):
            return RetrievalDecision(action="retrieve", query=message)

        if not self.llm_provider.is_available():
            return RetrievalDecision(action="retrieve", query=message)

        recent_user_messages = []
        for item in reversed(history):
            if not self._is_user_role(self._history_role(item)):
                continue
            content = self._history_content(item)
            if not content or self._is_low_information_user_message(content):
                continue
            recent_user_messages.append(content)
            if len(recent_user_messages) >= 4:
                break
        recent_user_messages.reverse()

        router_prompt = (
            "You are a router for a UTN/InfoTrack FAQ chatbot.\n"
            "Decide if this message should use FAQ retrieval.\n"
            "Return ONLY valid JSON with this schema:\n"
            "{\"action\":\"retrieve|respond_direct\",\"query\":\"string or null\"}\n"
            "Rules:\n"
            "- retrieve: when question is about procedures, requirements, documents, schedules, turns, regulations.\n"
            "- respond_direct: greeting/chitchat/meta conversation where retrieval is unnecessary.\n"
            "- If retrieve, create a standalone query using context.\n"
            "- Preserve any identifier/code/number exactly as written by the user (examples: 531, 5.3.1, 1149).\n"
            "- If respond_direct, query must be null.\n\n"
            f"Recent user messages: {recent_user_messages}\n"
            f"Current message: {message}\n"
        )
        try:
            raw = self.llm_provider.generate(router_prompt)
        except Exception:
            return RetrievalDecision(action="retrieve", query=message)

        parsed = self._extract_json_object(raw)
        if not parsed:
            return RetrievalDecision(action="retrieve", query=message)

        try:
            decision = RetrievalDecision.model_validate(parsed)
        except Exception:
            return RetrievalDecision(action="retrieve", query=message)

        if decision.action == "retrieve":
            query = (decision.query or "").strip()
            return RetrievalDecision(action="retrieve", query=query or message)
        return RetrievalDecision(action="respond_direct", query=None)

    def _build_retrieval_query(self, message: str, history: list[dict]) -> str:
        if not self.enable_retrieval_query_rewrite:
            return message
        if not history:
            return message
        if not self.llm_provider.is_available():
            return message

        recent_user_messages = []
        for item in reversed(history):
            if not self._is_user_role(self._history_role(item)):
                continue
            content = self._history_content(item)
            if not content or self._is_low_information_user_message(content):
                continue
            recent_user_messages.append(content)
            if len(recent_user_messages) >= 3:
                break
        recent_user_messages.reverse()

        if not recent_user_messages:
            return message

        query_prompt = (
            "You rewrite user follow-up questions for vector retrieval in a UTN/InfoTrack FAQ bot.\n"
            "Use the conversation context to produce one standalone search query in Spanish.\n"
            "Focus on the concrete procedure/topic the user is asking about.\n"
            "If the user mentions any identifier/code/number (for example 531, 5.3.1, 1149), preserve it verbatim in the query.\n"
            "Return ONLY valid JSON with this schema:\n"
            "{\"query\":\"...\"}\n\n"
            f"Recent user messages: {recent_user_messages}\n"
            f"Current message: {message}\n"
        )

        try:
            raw = self.llm_provider.generate(query_prompt)
        except Exception:
            return message

        parsed = self._extract_json_object(raw)
        if not parsed:
            return message

        query = str(parsed.get("query", "")).strip()
        if not query:
            return message

        return query

    def _last_user_message(self, history: list[dict], current_message: str | None = None) -> str:
        current_normalized = self._normalize_message(current_message or "")
        for item in reversed(history):
            if self._is_user_role(self._history_role(item)):
                content = self._history_content(item)
                if not content:
                    continue
                # Some clients include the current user message in request history.
                # Skip it to return the previous meaningful user message.
                if current_normalized and self._normalize_message(content) == current_normalized:
                    continue
                # Ignore short/low-information acknowledgements to recall meaningful context.
                if self._is_low_information_user_message(content):
                    continue
                if content:
                    return content
        return ""

    def _first_user_message(self, history: list[dict], current_message: str | None = None) -> str:
        current_normalized = self._normalize_message(current_message or "")
        for item in history:
            if self._is_user_role(self._history_role(item)):
                content = self._history_content(item)
                if not content:
                    continue
                # Some clients include the current user message in request history.
                if current_normalized and self._normalize_message(content) == current_normalized:
                    continue
                if self._is_low_information_user_message(content):
                    continue
                return content
        return ""

    def _is_first_message_recall_request(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        first_markers = {
            "el primero cual fue",
            "cual fue el primero",
            "cuál fue el primero",
            "que te mande al principio",
            "qué te mandé al principio",
            "al principio",
            "primer mensaje",
            "primero cual",
        }
        return any(marker in normalized for marker in first_markers)

    def _is_memory_recall_candidate(self, message: str) -> bool:
        normalized = self._normalize_message(message)
        if not normalized:
            return False
        explicit_markers = {
            "que mensaje te mande",
            "que te mande antes",
            "cual era esa consulta",
            "cual fue mi mensaje",
            "mensaje anterior",
            "al principio",
            "primer mensaje",
            "el primero cual fue",
        }
        if any(marker in normalized for marker in explicit_markers):
            return True
        # Tolerate minor typos around "recordar/recuerdas" while requiring
        # reference to previous context.
        return ("recu" in normalized and ("antes" in normalized or "hablamos" in normalized))

    def _memory_recall_reply(self, history: list[dict], message: str) -> str:
        if self._is_first_message_recall_request(message):
            first = self._first_user_message(history, current_message=message)
            if first:
                if self._looks_english(message):
                    return f"Your first message was: \"{first}\"."
                return f"Tu primer mensaje fue: \"{first}\"."
            if self._looks_english(message):
                return "I don't have a first user message in this conversation yet."
            return "Todavía no tengo un primer mensaje tuyo en esta conversación."

        last = self._last_user_message(history, current_message=message)
        if last:
            if self._looks_english(message):
                return f"Your previous message was: \"{last}\"."
            return f"Tu mensaje anterior fue: \"{last}\"."
        if self._looks_english(message):
            return "I don't have a previous user message in this conversation yet."
        return "Todavía no tengo un mensaje anterior tuyo en esta conversación."

    def _count_user_messages(self, history: list[dict]) -> int:
        count = 0
        for item in history:
            role = self._history_role(item)
            if self._is_user_role(role):
                count += 1
        return count

    def _trim_history_window(self, history: list[dict], max_user_messages: int) -> list[dict]:
        if not history:
            return []

        user_count = 0
        start_index = 0
        for idx in range(len(history) - 1, -1, -1):
            role = self._history_role(history[idx])
            if self._is_user_role(role):
                user_count += 1
                if user_count > max_user_messages:
                    start_index = idx + 1
                    break

        return history[start_index:]

    def persist_exchange(self, conversation_id: str, message: str, answer: str) -> None:
        self.chat_history_store.add_message(conversation_id=conversation_id, role="user", content=message)
        self.chat_history_store.add_message(conversation_id=conversation_id, role="assistant", content=answer)

    def prepare_chat_completion(
        self,
        message: str,
        conversation_id: str | None = None,
        request_history: list[dict] | None = None,
    ) -> dict:
        conversation_id = conversation_id or self.create_conversation()
        history_limit = max(10, (self.max_user_messages * 2) + 1)
        persisted_history = self.chat_history_store.get_messages(
            conversation_id=conversation_id,
            limit=history_limit,
            offset=0,
        )
        history_source = request_history if request_history else persisted_history
        history = self._trim_history_window(history_source, self.max_user_messages)
        has_prior_context = bool(history)

        turnos_followup_route = self._route_turnos_menu_followup_intent(message=message, history=history)
        if turnos_followup_route is not None:
            _, answer = turnos_followup_route
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": answer,
                "sources": [],
                "retrieval_ms": 0,
            }

        pre_route = self._route_pre_retrieval_intent(message=message, has_prior_context=has_prior_context)
        if pre_route is not None:
            _, answer = pre_route
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": answer,
                "sources": [],
                "retrieval_ms": 0,
            }

        if has_prior_context and self._is_memory_recall_candidate(message):
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": self._memory_recall_reply(history, message),
                "sources": [],
                "retrieval_ms": 0,
            }

        if self._is_identity_meta_candidate(message):
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": self._assistant_identity_reply(message),
                "sources": [],
                "retrieval_ms": 0,
            }

        if self._is_out_of_scope_query(message):
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": self._domain_scope_reply(message),
                "sources": [],
                "retrieval_ms": 0,
            }

        history_text = "\n".join(
            [
                f"{(self._history_role(item) or 'unknown')}: {self._history_content(item)}"
                for item in history
                if self._history_content(item)
            ]
        )

        decision = self._decide_retrieval_action(message=message, history=history)
        retrieval_query = decision.query if decision.action == "retrieve" else None
        context = []
        retrieval_ms = 0
        if decision.action == "retrieve":
            if not retrieval_query:
                retrieval_query = message
                if self.enable_retrieval_query_rewrite:
                    retrieval_query = self._build_retrieval_query(
                        message=message,
                        history=history,
                    )
            start_retrieval = perf_counter()
            context = self.vector_store.query(
                query=retrieval_query or message,
                retrieve_quantity=self.retrieve_top_k,
                metadata_filter={"type": "faq"},
            )
            retrieval_ms = int((perf_counter() - start_retrieval) * 1000)
        else:
            # If router selected direct response, still probe retrieval using raw user message.
            # This avoids query rewriting but allows matching short/ambiguous mentions in FAQ vectors.
            start_retrieval = perf_counter()
            context = self.vector_store.query(
                query=message,
                retrieve_quantity=self.retrieve_top_k,
                metadata_filter={"type": "faq"},
            )
            retrieval_ms = int((perf_counter() - start_retrieval) * 1000)

        sources = []
        for item in context:
            source_id = item.get("id_faq")
            if source_id is not None:
                sources.append(str(source_id))
        sources = list(dict.fromkeys(sources))

        best_relevance = self._best_vector_relevance(context)
        post_intent, post_answer = self._route_post_retrieval_intent(
            message=message,
            context=context,
            best_relevance=best_relevance,
            has_prior_context=has_prior_context,
        )

        if post_intent != self.INTENT_RAG:
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": post_answer,
                "sources": [],
                "retrieval_ms": retrieval_ms,
            }

        question_with_history = message
        if history_text:
            question_with_history = (
                "Previous conversation:\n"
                f"{history_text}\n\n"
                "Current user question:\n"
                f"{message}"
            )

        prompt_with_data = self.qa_prompt.invoke(
            {
                "context": context,
                "question": question_with_history,
            }
        )

        return {
            "type": "llm",
            "conversation_id": conversation_id,
            "prompt": str(prompt_with_data),
            "sources": sources,
            "retrieval_ms": retrieval_ms,
        }

    def stream_completion(self, prompt: str) -> Iterator[str]:
        return self.llm_provider.stream(prompt)

    def answer_message(
        self,
        message: str,
        conversation_id: str | None = None,
        request_history: list[dict] | None = None,
    ) -> dict:
        start_total = perf_counter()
        prepared = self.prepare_chat_completion(message, conversation_id=conversation_id, request_history=request_history)
        resolved_conversation_id = prepared["conversation_id"]

        if prepared["type"] == "direct":
            answer = prepared["answer"]
            self.persist_exchange(resolved_conversation_id, message, answer)
            latency_ms = int((perf_counter() - start_total) * 1000)
            return {
                "conversation_id": resolved_conversation_id,
                "answer": answer,
                "sources": prepared["sources"],
                "latency_ms": latency_ms,
                "retrieval_ms": prepared["retrieval_ms"],
                "inference_ms": 0,
            }

        start_inference = perf_counter()
        answer = self.llm_provider.generate(prepared["prompt"])
        latency_ms = int((perf_counter() - start_total) * 1000)
        inference_ms = int((perf_counter() - start_inference) * 1000)
        self.persist_exchange(resolved_conversation_id, message, answer)

        return {
            "conversation_id": resolved_conversation_id,
            "answer": answer,
            "sources": prepared["sources"],
            "latency_ms": latency_ms,
            "retrieval_ms": prepared["retrieval_ms"],
            "inference_ms": inference_ms,
        }

    def create_conversation(self) -> str:
        return str(uuid4())

    def query_context(self, query: str, retrieve_quantity: int | None, metadata_filter: dict | None) -> list[dict]:
        return self.vector_store.query(query=query, retrieve_quantity=retrieve_quantity, metadata_filter=metadata_filter)

    def get_document_by_id(self, document_id: str) -> list[dict]:
        return self.vector_store.get_by_id(document_id)

    def get_conversation_history(self, conversation_id: str, limit: int = 20, offset: int = 0) -> list[dict]:
        return self.chat_history_store.get_messages(conversation_id=conversation_id, limit=limit, offset=offset)

    def is_llm_available(self) -> bool:
        return self.llm_provider.is_available()

    def is_retrieval_available(self) -> bool:
        return self.vector_store.is_available()
