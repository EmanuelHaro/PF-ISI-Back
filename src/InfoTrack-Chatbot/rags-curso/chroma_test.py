import os
from langchain_ollama import OllamaEmbeddings
from langchain_chroma import Chroma

CHROMA_PATH = os.getenv('CHROMA_PATH', 'chroma')
COLLECTION_NAME = os.getenv('COLLECTION_NAME', 'local-rag')
TEXT_EMBEDDING_MODEL = os.getenv('TEXT_EMBEDDING_MODEL', 'nomic-embed-text')

def get_vector_db():
    embedding = OllamaEmbeddings(model=TEXT_EMBEDDING_MODEL)

    db = Chroma(
        collection_name='lucas-info',
        persist_directory=CHROMA_PATH,
        embedding_function=embedding
    )

    return db

db = get_vector_db()

texts = ["Lucas estudia Ingenieria en Sistemas de Información", "Lucas habla español"]

db.add_texts(
    texts,
    ids=["1", "2"],
    metadata=[{"name": "Lucas"}, {"name": "Lucas"}]
    )
