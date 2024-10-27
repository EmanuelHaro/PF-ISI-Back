from time import time
from typing import List

from langchain_core.prompts import PromptTemplate, ChatPromptTemplate#, MessagesPlaceholder
from langchain_ollama.llms import OllamaLLM
from langchain_community.chat_message_histories import ChatMessageHistory
from langchain.retrievers.multi_query import MultiQueryRetriever
from langchain_core.output_parsers import StrOutputParser

from schemas.chatbot import Message
from config.chroma_db import VECTOR_DB, query_vector_db
from services.templates import QA_TEMPLATE_SHORT, QUERY_TEMPLATE

from src.schemas.chatbot import Message

TEMPLATE = """Use only the following pieces of context to answer the question at the end.
Try making short answers as one sentence at most. Do not add extra commentary. 
If the answer is not in the provided text, state "The answer is not in the text." 
If you don't know the answer, simply say "I don't know." Do not attempt to fabricate an answer.

{context}

Previous conversation:
{previous_conversation}

Question: {question}
Helpful Answer:"""

# System prompts for contextualization and answering
contextualize_q_system_prompt = """Given a chat history and the latest user question \
which might reference context in the chat history, formulate a standalone question \
which can be understood without the chat history. Do NOT answer the question, \
just reformulate it if needed and otherwise return it as is."""

# qa_system_prompt = """You are an assistant for question-answering tasks. \
# Use the following pieces of retrieved context to answer the question. \
# If you don't know the answer, just say that you don't know. \
# Use three sentences maximum and keep the answer concise. {context}"""


class ChatbotService:
    def __init__(self, model_name: str = "llama3.1:8b"):
        # self.contextualize_prompt = ChatPromptTemplate.from_messages(
        #     [
        #         ("system", contextualize_q_system_prompt),
        #         MessagesPlaceholder("chat_history"),
        #         ("human", "{input}"),
        #     ]
        # )

        # self.qa_prompt = ChatPromptTemplate.from_messages(
        #     [
        #         ("system", QA_TEMPLATE),
        #         MessagesPlaceholder("chat_history"),
        #         ("human", "{input}"),
        #     ]
        # )
        self.qa_prompt = ChatPromptTemplate.from_template(QA_TEMPLATE_SHORT)
        self.query_prompt = PromptTemplate(
            template=QUERY_TEMPLATE,
            input_variables=["question"]
        )

        self.model = OllamaLLM(model=model_name, temperature=0.82)
        self.chat_history = ChatMessageHistory()

    def create_chat_history(self, historial: List[Message]) -> ChatMessageHistory:
        """Creates chat history from a list of Message objects."""
        raise NotImplementedError("This method is not implemented yet.")
        # for mensaje in historial:
        #     self.chat_history.add_message({"role": mensaje.autor, "content": mensaje.contenido})

    def reformulate_question(self, mensaje_usuario: str) -> str:
        """Reformulates the user's question using contextualization prompt."""
        raise NotImplementedError("This method is not implemented yet.")
        # try:
        #     prompt_data = {
        #         "chat_history": self.chat_history.get_messages(),
        #         "input": mensaje_usuario
        #     }

        #     # Get the reformulated question
        #     reformulated_question = self.contextualize_prompt | self.model
        #     response = reformulated_question.invoke(prompt_data)

        #     return response

        # except Exception as e:
        #     print(f"Error in reformulating question: {str(e)}")
        #     return mensaje_usuario  # Fall back to the original question if an error occurs


    def send_message(self, mensaje_usuario: str) -> str:
        """
        Handles user message and generates a response from the chatbot.
        :param mensaje_usuario: User's message.
        :return: Response from the chatbot.
        """

        # Reformulate the question based on chat history
        # reformulated_question = self.reformulate_question(mensaje_usuario)
        # print(f"Reformulated question: {reformulated_question}")

        # Set up the retriever with the model and query prompt
        # retriever = MultiQueryRetriever.from_llm(
        #     VECTOR_DB.as_retriever(),
        #     self.model,
        #     prompt=self.query_prompt
        # )

        # Step 1: Get the context using the retriever
        # start_time = time()
        # retrieved_context = retriever.invoke(mensaje_usuario)
        # qa_prompt_time = time()

        # # Print retrieved context for debugging purposes
        # # print(f"Retrieved context by LLM: {retrieved_context}")
        # for context in retrieved_context:
        #     print(f"Retrieved context by LLM: {context}")

        # Step 1a: Get the context with the original message
        start_time = time()
        retrieved_context = query_vector_db(mensaje_usuario, retrieve_quantity=4, metadata_filter={'type': 'faq'})
        qa_prompt_time = time()

        for context in retrieved_context:
            print(f"Retrieved context by original query: {context}")

        # Prepare prompt data for answering the question

        # Step 2: Prepare the prompt data for the model
        prompt_data = {
            "context": retrieved_context,  # Retrieved context is used here
            "question": mensaje_usuario,   # User's message as the question
        }

        # Step 3: Construct the final prompt using the QA prompt
        prompt_with_data = self.qa_prompt.invoke(prompt_data)

        # Step 4: Run the model with the constructed prompt
        model_output = self.model.invoke(prompt_with_data)
        model_time = time()

        # Step 5: Parse the output of the model
        response = StrOutputParser().invoke(model_output)
        parsing_time = time()

        # Debugging and timing information
        print(f"Time taken for context retrieval: {qa_prompt_time - start_time} seconds")
        print(f"Time taken for model inference: {model_time - qa_prompt_time} seconds")
        print(f"Time taken for parsing: {parsing_time - model_time} seconds")
        return response

        # try:

        #     # Get the vector database instance
        #     vector_db = get_vector_db()

        #     # Set up the retriever to generate multiple queries using the language model and the query prompt
        #     retriever = MultiQueryRetriever.from_llm(
        #         vector_db.as_retriever(),
        #         self.model,
        #         prompt=self.query_prompt
        #     )

        #     # Get the prompt templates
        #     # prompt_template = self.qa_prompt

        #     # Define the processing chain to retrieve context, generate the answer, and parse the output
        #     # Prepare prompt data for answering the question
        #     # prompt_data = {
        #     #     "context": "",
        #     #     "chat_history": self.get_chat_history(),
        #     #     "input": reformulated_question
        #     # }

        #     prompt_data = {
        #         "context": retriever,
        #         "question": RunnablePassthrough(),
        #         # "previous_conversation": self.chat_history.get_messages(),
        #     }

        #     chain = (
        #         prompt_data
        #         | self.qa_prompt
        #         | self.model
        #         | StrOutputParser()
        #     )

        #     start_time = time.time()
        #     response = chain.invoke(mensaje_usuario)
        #     end_time = time.time()

        #     # Add the bot's response to chat history
        #     # self.add_message_to_history(Message(autor="bot", contenido=response))

        #     print(f"Time taken: {end_time - start_time} seconds")
        #     return response
        # except Exception as e:
        #     print(f"Error in send_message: {str(e)}")
        #     return "Estoy teniendo problemas para contestar eso en este momento."
        #     # raise e

    def calculate_time_taken(self, start: float, end: float) -> tuple:
        """Calculates the time taken to generate the response."""
        time_taken = end - start
        formatted_time = f"{time_taken:.2f} seconds"
        return time_taken, formatted_time

    def calculate_tokens_per_second(self, response: str, time_taken: float) -> float:
        """Calculates the number of tokens processed per second."""
        token_count = len(response.split())
        tokens_per_second = token_count / time_taken
        return tokens_per_second
    

if __name__ == '__main__':
    # Example usage
    chatbot_service = ChatbotService()
    response = chatbot_service.send_message("What are the types of memory?")
    print(response)
    response = chatbot_service.send_message("What was my previous question?")
    print(response)

    # chatbot = ChatbotService()
    # historial = [
    #     Message(autor='user', contenido='Hola. Me llamo Joaquin'),
    #     Message(autor='bot', contenido='Hola Joaquín. ¿En qué puedo ayudarte?')
    # ]

    # chatbot.create_chat_history(historial)

    # response = chatbot.send_message("Como me llamo?")
    # print(response)
