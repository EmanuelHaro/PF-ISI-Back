import json
import bs4
from langchain.chains import create_retrieval_chain
from langchain.chains import create_history_aware_retriever
from langchain.chains.combine_documents import create_stuff_documents_chain
from langchain_chroma import Chroma
from langchain_community.chat_message_histories import ChatMessageHistory
from langchain_community.document_loaders import WebBaseLoader
from langchain_core.chat_history import BaseChatMessageHistory
from langchain_core.prompts import ChatPromptTemplate, MessagesPlaceholder
from langchain_core.runnables.history import RunnableWithMessageHistory
from langchain_text_splitters import RecursiveCharacterTextSplitter
from langchain_ollama.llms import OllamaLLM
from langchain_ollama import OllamaEmbeddings

# Constants
TEXT_EMBEDDING_MODEL = 'nomic-embed-text'

# Initialize the LLM
llm = OllamaLLM(model="llama3.1:8b", temperature=0)

# Load documents from a web source
loader = WebBaseLoader(
    web_paths=("https://lilianweng.github.io/posts/2023-06-23-agent/",),
    bs_kwargs=dict(
        parse_only=bs4.SoupStrainer(
            class_=("post-content", "post-title", "post-header")
        )
    ),
)
docs = loader.load()

# Split documents into smaller chunks for processing
text_splitter = RecursiveCharacterTextSplitter(chunk_size=1000, chunk_overlap=200)
splits = text_splitter.split_documents(docs)

# Create a vector store for document retrieval
vectorstore = Chroma.from_documents(documents=splits, embedding=OllamaEmbeddings(model=TEXT_EMBEDDING_MODEL))
retriever = vectorstore.as_retriever()

# Contextualize the user question
contextualize_q_system_prompt = """Given a chat history and the latest user question \
which might reference context in the chat history, formulate a standalone question \
which can be understood without the chat history. Do NOT answer the question, \
just reformulate it if needed and otherwise return it as is."""
contextualize_q_prompt = ChatPromptTemplate.from_messages(
    [
        ("system", contextualize_q_system_prompt),
        MessagesPlaceholder("chat_history"),
        ("human", "{input}"),
    ]
)
history_aware_retriever = create_history_aware_retriever(
    llm, retriever, contextualize_q_prompt
)

# Answer the user's question
qa_system_prompt = """You are an assistant for question-answering tasks. \
Use the following pieces of retrieved context to answer the question. \
If you don't know the answer, just say that you don't know. \
Use three sentences maximum and keep the answer concise.\

{context}"""  # The context will be empty for now.
qa_prompt = ChatPromptTemplate.from_messages(
    [
        ("system", qa_system_prompt),
        MessagesPlaceholder("chat_history"),
        ("human", "{input}"),
    ]
)

# Update the QA chain to handle empty context
question_answer_chain = create_stuff_documents_chain(llm, qa_prompt)

# State management for chat history
chat_history = ChatMessageHistory()

# Manage the message history
conversational_rag_chain = RunnableWithMessageHistory(
    question_answer_chain,
    lambda: chat_history,
    input_messages_key="input",
    history_messages_key="chat_history",
    output_messages_key="answer",
)

# Process input JSONs containing authors and content
def invoke_with_history(message_history):
    # Clear the existing chat history
    chat_history.clear()

    # Add each message in the history to the chat
    for message in message_history:
        chat_history.add_message({"role": message["author"], "content": message["content"]})

    # Use an empty string as the context
    empty_context = ""

    # Invoke the chain to get an answer based on the latest user question
    user_question = message_history[-1]["content"]  # Use the last message as the question
    result = conversational_rag_chain.invoke(
        {"input": user_question},
        config={"configurable": {"context": empty_context}}  # Pass empty context
    )["answer"]

    # Save the AI response into the chat history
    chat_history.add_message({"role": "ai", "content": result})

    return result

# Example usage with a list of message history
message_history_example = [
    {"author": "human", "content": "What are the types of memory?"},
    {"author": "ai", "content": "There are several types of memory including short-term, long-term, and working memory."},
    {"author": "human", "content": "Can you elaborate on long-term memory?"}
]

result = invoke_with_history(message_history_example)
print(result)

# Additional example
message_history_example_2 = [
    {"author": "human", "content": "What was my previous question?"}
]

result_2 = invoke_with_history(message_history_example_2)
print(result_2)
