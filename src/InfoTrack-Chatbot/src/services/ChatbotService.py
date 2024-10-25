import time
from typing import List

from langchain_core.prompts import ChatPromptTemplate, MessagesPlaceholder
from langchain_ollama.llms import OllamaLLM
from langchain_community.chat_message_histories import ChatMessageHistory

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

qa_system_prompt = """You are an assistant for question-answering tasks. \
Use the following pieces of retrieved context to answer the question. \
If you don't know the answer, just say that you don't know. \
Use three sentences maximum and keep the answer concise. {context}"""


class ChatbotService:
    def __init__(self, model_name: str = "llama3.1:8b"):
        self.contextualize_prompt = ChatPromptTemplate.from_messages(
            [
                ("system", contextualize_q_system_prompt),
                MessagesPlaceholder("chat_history"),
                ("human", "{input}"),
            ]
        )
        self.qa_prompt = ChatPromptTemplate.from_messages(
            [
                ("system", qa_system_prompt),
                MessagesPlaceholder("chat_history"),
                ("human", "{input}"),
            ]
        )
        self.model = OllamaLLM(model=model_name)
        self.chat_history = ChatMessageHistory()

    def add_message_to_history(self, message: Message):
        """Adds a message to chat history."""
        self.chat_history.add_message({"role": message.autor, "content": message.contenido})

    def create_chat_history(self, historial: List[Message]) -> ChatMessageHistory:
        """Creates chat history from a list of Message objects."""
        for mensaje in historial:
            self.add_message_to_history(mensaje)

    def reformulate_question(self, mensaje_usuario: str) -> str:
        """Reformulates the user's question using contextualization prompt."""
        try:
            prompt_data = {
                "chat_history": self.chat_history.get_messages(),
                "input": mensaje_usuario
            }

            # Get the reformulated question
            reformulated_question = self.contextualize_prompt | self.model
            response = reformulated_question.invoke(prompt_data)

            return response

        except Exception as e:
            print(f"Error in reformulating question: {str(e)}")
            return mensaje_usuario  # Fall back to the original question if an error occurs


    def send_message(self, mensaje_usuario: str) -> str:
        """Handles user message and generates a response from the chatbot."""
        # Add user's message to history
        # self.add_message_to_history(Message(autor="user", contenido=mensaje_usuario))

        # Reformulate the question based on chat history
        reformulated_question = self.reformulate_question(mensaje_usuario)
        print(f"Reformulated question: {reformulated_question}")

        # Prepare prompt data for answering the question
        prompt_data = {
            "context": "",
            "chat_history": "\n".join([f"{msg['role']}: {msg['content']}" for msg in self.chat_history.get_messages()]),
            "input": reformulated_question
        }

        try:
            # Generate the answer from the model
            answer = self.qa_prompt | self.model
            response = answer.invoke(prompt_data)

            # Add the bot's response to chat history
            self.add_message_to_history(Message(autor="bot", contenido=response))

            return response
        except Exception as e:
            print(f"Error in send_message: {str(e)}")
            return "I'm having trouble answering that right now."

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