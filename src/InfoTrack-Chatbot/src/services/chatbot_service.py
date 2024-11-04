from time import time, sleep
from typing import List

from langchain_core.prompts import PromptTemplate, ChatPromptTemplate
from langchain_core.output_parsers import StrOutputParser
from langchain_ollama.llms import OllamaLLM
from ollama import Client
from langchain_community.chat_message_histories import ChatMessageHistory

from schemas.chatbot import Message
from config.chroma_db import query_vector_db
from services.templates import QA_TEMPLATE_SHORT, QUERY_TEMPLATE
from services.translation_service import TranslationService
from services.logging_service import  get_logging_service


translation_service = TranslationService()


class ChatbotService:
    def __init__(self, model_name: str = "llama3.1:8b"):
        self.logger = get_logging_service()
        self.qa_prompt = ChatPromptTemplate.from_template(QA_TEMPLATE_SHORT)
        self.query_prompt = PromptTemplate(
            template=QUERY_TEMPLATE,
            input_variables=["question"]
        )
        self.model_name = model_name
        self.model = None
        self.chat_history = ChatMessageHistory()
        self.client = Client()

    def is_ollama_running(self) -> bool:
        """Checks if the Ollama model is running by attempting a pull."""
        try:
            self.client.pull(model=self.model_name)
            return True
        except Exception as e:
            self.logger.error(f"Model '{self.model_name}' is not running: {e}")
            return False

    def get_model(self):
        """Lazily initializes the model if not already running."""
        if self.model is None:
            if self.is_ollama_running():
                self.model = OllamaLLM(model=self.model_name, temperature=0.82, keep_alive="10m")
                self.logger.info(f"Model '{self.model_name}' initialized successfully.")
            else:
                self.logger.error(f"Unable to initialize the model '{self.model_name}' because it is not running.")
                raise RuntimeError(f"Model '{self.model_name}' is not running.")
        return self.model

    def create_chat_history(self, historial: List[Message]) -> ChatMessageHistory:
        """Creates chat history from a list of Message objects."""
        raise NotImplementedError("This method is not implemented yet.")

    def reformulate_question(self, mensaje_usuario: str) -> str:
        """Reformulates the user's question using contextualization prompt."""
        raise NotImplementedError("This method is not implemented yet.")

    def send_message(self, mensaje_usuario: str) -> str:
        """
        Handles user message and generates a response from the chatbot.
        :param mensaje_usuario: User's message.
        :return: Response from the chatbot.
        """

        # Step 1: Get the context with the translated query
        self.logger.info("Iniciando traducción...")
        start_time = time()
        # mensaje_traducido = translation_service.translate_message(mensaje_usuario)
        mensaje_traducido = mensaje_usuario
        translation_time = time()
        self.logger.info(f"Mensaje traducido: {mensaje_traducido}")

        # Step 2: Retrieve the context using the translated query
        self.logger.info("Recuperando contexto...")
        retrieved_t_context = query_vector_db(mensaje_traducido, retrieve_quantity=3, metadata_filter={'type': 'faq'})
        context_retrieval_time = time()

        for i, context in enumerate(retrieved_t_context):
            self.logger.info(f"Documento {i + 1}:\nPregunta: {context['pregunta']}\nRespuesta: {context['respuesta']}")

        # Step 3a: Prepare the prompt data for the model
        prompt_data = {
            "context": retrieved_t_context,  # Retrieved context is used here
            "question": mensaje_usuario,   # User's message as the question
        }

        # Step 3b: Construct the final prompt using the QA prompt
        prompt_with_data = self.qa_prompt.invoke(prompt_data)

        # Step 4: Run the model with the constructed prompt
        if self.model is None:
            model = self.get_model()
        else:
            model = self.model

        self.logger.info("Iniciando inferencia...")
        try:
            model_output = model.invoke(prompt_with_data)
            model_time = time()
        except Exception as e:
            self.logger.error(f"Error al ejecutar el modelo: {e}")
            raise e

        self.logger.info("Inferencia completada: " + model_output)

        # Step 5: Parse the output of the model
        response = StrOutputParser().invoke(model_output)
        parsing_time = time()

        # Debugging and timing information
        self.logger.info(f"Time taken for translation: {translation_time - start_time} seconds")
        self.logger.info(f"Time taken for context retrieval: {context_retrieval_time - translation_time} seconds")
        self.logger.info(f"Time taken for model inference: {model_time - context_retrieval_time} seconds")
        self.logger.info(f"Time taken for parsing: {parsing_time - model_time} seconds")
        self.logger.info(f"Total time taken: {parsing_time - start_time} seconds")
        return response


if __name__ == '__main__':
    # Example usage
    chatbot_service = ChatbotService()
    respuesta = chatbot_service.send_message("What are the types of memory?")
    # logger.info(respuesta)
    respuesta = chatbot_service.send_message("What was my previous question?")
    # logger.info(respuesta)

    # chatbot = ChatbotService()
    # historial = [
    #     Message(autor='user', contenido='Hola. Me llamo Joaquin'),
    #     Message(autor='bot', contenido='Hola Joaquín. ¿En qué puedo ayudarte?')
    # ]

    # chatbot.create_chat_history(historial)

    # response = chatbot.send_message("Como me llamo?")
    # logger.info(response)
