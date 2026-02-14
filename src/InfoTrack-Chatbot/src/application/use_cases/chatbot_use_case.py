from uuid import uuid4
from time import perf_counter

from langchain_core.output_parsers import StrOutputParser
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

    def answer_message(self, message: str, conversation_id: str | None = None) -> dict:
        start_total = perf_counter()
        conversation_id = conversation_id or self.create_conversation()
        history = self.chat_history_store.get_messages(conversation_id=conversation_id, limit=10, offset=0)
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
        start_inference = perf_counter()
        model_output = self.llm_provider.generate(str(prompt_with_data))
        inference_ms = int((perf_counter() - start_inference) * 1000)
        answer = StrOutputParser().invoke(model_output)
        latency_ms = int((perf_counter() - start_total) * 1000)

        self.chat_history_store.add_message(conversation_id=conversation_id, role="user", content=message)
        self.chat_history_store.add_message(conversation_id=conversation_id, role="assistant", content=answer)

        return {
            "conversation_id": conversation_id,
            "answer": answer,
            "sources": sources,
            "latency_ms": latency_ms,
            "retrieval_ms": retrieval_ms,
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
