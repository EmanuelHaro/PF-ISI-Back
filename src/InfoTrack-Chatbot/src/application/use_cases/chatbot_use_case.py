from langchain_core.output_parsers import StrOutputParser
from langchain_core.prompts import ChatPromptTemplate

from domain.ports.llm_provider import LLMProvider
from domain.ports.vector_store import VectorStore
from services.templates import QA_TEMPLATE_SHORT


class ChatbotUseCase:
    def __init__(self, llm_provider: LLMProvider, vector_store: VectorStore):
        self.llm_provider = llm_provider
        self.vector_store = vector_store
        self.qa_prompt = ChatPromptTemplate.from_template(QA_TEMPLATE_SHORT)

    def answer_message(self, message: str) -> str:
        context = self.vector_store.query(
            query=message,
            retrieve_quantity=3,
            metadata_filter={"type": "faq"},
        )
        prompt_with_data = self.qa_prompt.invoke(
            {
                "context": context,
                "question": message,
            }
        )
        model_output = self.llm_provider.generate(str(prompt_with_data))
        return StrOutputParser().invoke(model_output)

    def query_context(self, query: str, retrieve_quantity: int | None, metadata_filter: dict | None) -> list[dict]:
        return self.vector_store.query(query=query, retrieve_quantity=retrieve_quantity, metadata_filter=metadata_filter)

    def get_document_by_id(self, document_id: str) -> list[dict]:
        return self.vector_store.get_by_id(document_id)

    def is_llm_available(self) -> bool:
        return self.llm_provider.is_available()
