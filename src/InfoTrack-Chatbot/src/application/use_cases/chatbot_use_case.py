from uuid import uuid4
from time import perf_counter
import re
import os
from typing import Iterator
from langchain_core.prompts import ChatPromptTemplate

from domain.ports.chat_history_store import ChatHistoryStore
from domain.ports.llm_provider import LLMProvider
from domain.ports.vector_store import VectorStore
from services.templates import QA_TEMPLATE_SHORT


class ChatbotUseCase:
    def __init__(self, llm_provider: LLMProvider, vector_store: VectorStore, chat_history_store: ChatHistoryStore):
        self.llm_provider = llm_provider
        self.vector_store = vector_store
        self.chat_history_store = chat_history_store
        self.qa_prompt = ChatPromptTemplate.from_template(QA_TEMPLATE_SHORT)
        self.max_user_messages = int(os.getenv("CHAT_MAX_USER_MESSAGES", "30"))
        self.min_vector_relevance = float(os.getenv("CHAT_MIN_VECTOR_RELEVANCE", "0.45"))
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
        }
        words = normalized.split()
        return len(words) <= 2 and all(word in acks for word in words)

    def _reply_for_repeated_greeting(self, message: str) -> str:
        normalized = self._normalize_message(message)
        if normalized.startswith("hello") or normalized.startswith("hi") or normalized.startswith("hey"):
            return "Great, I'm here to help. Tell me your question and we can continue."
        return "Perfecto, ya te estoy leyendo. Contame tu consulta y te ayudo."

    def _is_user_role(self, role: str | None) -> bool:
        normalized = (role or "").strip().lower()
        return normalized in {"user", "usuario"}

    def _count_user_messages(self, history: list[dict]) -> int:
        count = 0
        for item in history:
            role = item.get("role") or item.get("autor")
            if self._is_user_role(role):
                count += 1
        return count

    def _trim_history_window(self, history: list[dict], max_user_messages: int) -> list[dict]:
        if not history:
            return []

        user_count = 0
        start_index = 0
        for idx in range(len(history) - 1, -1, -1):
            role = history[idx].get("role") or history[idx].get("autor")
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

        if has_prior_context and self._is_ack_without_intent(message):
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": self._domain_scope_reply(message),
                "sources": [],
                "retrieval_ms": 0,
            }

        is_simple, suggested_response = self._is_simple_greeting_or_language_question(message)
        if is_simple and suggested_response:
            if has_prior_context:
                return {
                    "type": "direct",
                    "conversation_id": conversation_id,
                    "answer": self._reply_for_repeated_greeting(message),
                    "sources": [],
                    "retrieval_ms": 0,
                }

            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": suggested_response,
                "sources": [],
                "retrieval_ms": 0,
            }

        history_text = "\n".join([f"{item['role']}: {item['content']}" for item in history])

        start_retrieval = perf_counter()
        context = self.vector_store.query(
            query=message,
            retrieve_quantity=3,
            metadata_filter={"type": "faq"},
        )
        retrieval_ms = int((perf_counter() - start_retrieval) * 1000)

        sources = []
        for item in context:
            source_id = item.get("id_faq")
            if source_id is not None:
                sources.append(str(source_id))
        sources = list(dict.fromkeys(sources))

        if not context:
            if self._is_out_of_scope_query(message):
                answer = self._domain_scope_reply(message)
            else:
                answer = self._no_context_reply(message)
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": answer,
                "sources": [],
                "retrieval_ms": retrieval_ms,
            }

        best_relevance = self._best_vector_relevance(context)
        if best_relevance is not None and best_relevance < self.min_vector_relevance:
            if self._is_out_of_scope_query(message):
                answer = self._domain_scope_reply(message)
            else:
                answer = self._no_context_reply(message)
            return {
                "type": "direct",
                "conversation_id": conversation_id,
                "answer": answer,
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
