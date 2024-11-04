from time import time, sleep
from typing import List

from langchain_core.prompts import PromptTemplate, ChatPromptTemplate
from langchain_core.output_parsers import StrOutputParser
from langchain_ollama.llms import OllamaLLM
from langchain_community.chat_message_histories import ChatMessageHistory

from schemas.chatbot import Message
from config.chroma_db import query_vector_db
from services.templates import QA_TEMPLATE_SHORT, QUERY_TEMPLATE
from services.translation_service import TranslationService
from services.logging_service import  get_logging_service


translation_service = TranslationService()


class ChatbotService:
    def __init__(self, model_name: str = "llama3.1:8b"):
        self.counter = 0
        self.logger = get_logging_service()
        self.qa_prompt = ChatPromptTemplate.from_template(QA_TEMPLATE_SHORT)
        self.query_prompt = PromptTemplate(
            template=QUERY_TEMPLATE,
            input_variables=["question"]
        )

        self.model = OllamaLLM(model=model_name, temperature=0.82, keep_alive="10m")
        self.chat_history = ChatMessageHistory()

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
        self.logger.info("Iniciando inferencia...")
        try:
            model_output = self.model.invoke(prompt_with_data)
            # model_output = ""
            # if self.counter == 0:
            #     self.counter += 1
            #     sleep(3)
            #     return "Hola! Soy Uteniano, tu asistente de chat para el Departamento de Alumnos de la UTN-FRT. Puedes iniciar trámites de alumnos de ingeniería, tecnicaturas y posgrados con nosotros. ¿En qué puedo ayudarte? 👋"
            # elif self.counter == 1:
            #     self.counter += 1
            #     sleep(3)
            #     return "Lo siento, pero la fecha límite para presentar la aplicación de la 531 fue hasta el 28 de octubre a las 19hs (hace dos días). 😔"
            # elif self.counter == 2:
            #     self.counter += 1
            #     sleep(3)
            #     return "Para realizar el tramite de cambio de comisión, debes completar el formulario de cambio de comisión disponible en Sysacad y presentarlo en el departamento de alumnos. 📝"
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
