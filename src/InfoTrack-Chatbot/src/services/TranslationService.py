from time import time
from typing import List

from langchain_core.prompts import PromptTemplate#, MessagesPlaceholder
from langchain_ollama.llms import OllamaLLM
from langchain_core.output_parsers import StrOutputParser
from langchain_core.runnables import RunnablePassthrough

TRANSLATION_TEMPLATE = """Translate the following message into English: {message}"""

class TranslationService:
    def __init__(self, model_name: str = "thinkverse/towerinstruct"):
        self.model = OllamaLLM(model=model_name, temperature=0.7)
        self.prompt = PromptTemplate(
            template=TRANSLATION_TEMPLATE,
            input_variables=["message"]
        )

    def translate_message(self, message: str) -> str:
        """Translates the user's message."""

        # Step 1: Build the prompt
        promt_with_data = self.prompt.invoke(message)

        # Step 2: Run the model to generate a response
        start_time = time()
        model_output = self.model.invoke(promt_with_data)
        model_time = time()

        # Step 3: Parse the model output to generate the response
        response = StrOutputParser().invoke(model_output)
        parsing_time = time()

        # Step 4: Calculate and print the time taken for each step
        model_duration = model_time - start_time
        parsing_duration = parsing_time - model_time
        total_duration = parsing_time - start_time

        print(f"Time taken for model invocation: {model_duration:.2f} seconds")
        print(f"Time taken for parsing: {parsing_duration:.2f} seconds")
        print(f"Total time taken: {total_duration:.2f} seconds")

        return response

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
    chatbot_service = TranslationService()
    respuesta = chatbot_service.translate_message("What are the types of memory?")
    print(respuesta)
    respuesta = chatbot_service.translate_message("What was my previous question?")
    print(respuesta)
