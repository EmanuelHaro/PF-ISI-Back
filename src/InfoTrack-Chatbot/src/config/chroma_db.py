import os
from langchain_ollama import OllamaEmbeddings
from langchain_chroma import Chroma
from langchain_core.documents import Document
from chromadb import PersistentClient

from models.faq import FAQ

CHROMA_PATH = os.getenv('CHROMA_PATH', 'chroma')
COLLECTION_NAME = os.getenv('COLLECTION_NAME', 'faqs')
TEXT_EMBEDDING_MODEL = os.getenv('TEXT_EMBEDDING_MODEL', 'nomic-embed-text')

persistent_client = PersistentClient(path=CHROMA_PATH)
persistent_client.get_or_create_collection(COLLECTION_NAME)


def get_vector_db():
    embedding = OllamaEmbeddings(model=TEXT_EMBEDDING_MODEL)

    vector_db = Chroma(
        client=persistent_client,
        collection_name=COLLECTION_NAME,
        persist_directory=CHROMA_PATH,
        embedding_function=embedding,
        collection_metadata={"hnsw:space": "cosine"}
    )

    print("Conectado a la Chroma DB en el directorio:", CHROMA_PATH)

    return vector_db

VECTOR_DB = get_vector_db()

def get_faqs_by_id_from_db(faq_id: str):
    # Obtener el FAQ de la base de datos de vectores
    faqs = VECTOR_DB._collection.get([faq_id]) # pylint: disable=protected-access

    if len(faqs.get("ids", None)) == 0:
        return []

    faqs_list = []

    for i in range(len(faqs["ids"])):
        faq_metadata = faqs["metadatas"][i]
        faq_text = faqs["documents"][i]

        faq_obj = {
            "id_faq": faq_id,
            "pregunta": faq_text.split("Respuesta: ")[0].split("Pregunta: ")[1].strip(),
            "respuesta": faq_text.split("Respuesta: ")[1].strip(),
            "ultima_modificacion": faq_metadata["last_update"]
        }

        faqs_list.append(faq_obj)

    return faqs_list

def query_vector_db(query: str, retrieve_quantity: int = None, metadata_filter: dict = None) -> list:
    # Realizar una consulta en la base de datos de vectores
    faqs = VECTOR_DB.similarity_search(
        query=query,
        k=retrieve_quantity,
        filter=metadata_filter
    )

    print(faqs)

    faqs_list = []

    for faq in faqs:
        faq_text = faq.page_content
        faq_metadata = faq.metadata
        faq_id = faq_metadata.get("faq_id", "not found")

        faq_obj = {
            "id_faq": faq_id,
            "pregunta": faq_text.split("Respuesta: ")[0].split("Pregunta: ")[1].strip(),
            "respuesta": faq_text.split("Respuesta: ")[1].strip(),
            "ultima_modificacion": faq_metadata["last_update"]
        }

        faqs_list.append(faq_obj)

    return faqs_list

async def add_faq_to_db(faq: FAQ):
    print("Agregando FAQ a la base de datos de vectores.")
    # Formatear FAQ para agregarlo a la base de datos de vectores
    faq_text = f"Pregunta: {faq.pregunta} Respuesta: {faq.respuesta}"

    # Actualizar la base de datos de vectores
    await VECTOR_DB.aadd_texts(
        texts=[faq_text],
        ids=[f"{faq.id_faq}"],
        metadatas=[
            {
                "type": "faq",
                "source": "db",
                "faq_id": f"{faq.id_faq}",
                "last_update": f"{faq.ultima_modificacion}"
            }
        ]
    )

    print("FAQ agregado a la base de datos de vectores.")

async def update_faq_in_db(faq: FAQ):
    print("Actualizando FAQ en la base de datos de vectores.")
    # Formatear FAQ para agregarlo a la base de datos de vectores
    faq_text = f"Pregunta: {faq.pregunta} Respuesta: {faq.respuesta}"

    # Actualizar la base de datos de vectores
    result = VECTOR_DB.update_document(
        document_id=f"{faq.id_faq}",
        document=Document(
            page_content=faq_text,
            metadata={
                "type": "faq",
                "source": "db",
                "faq_id": f"{faq.id_faq}",
                "last_update": f"{faq.ultima_modificacion}"
            }
        )
    )

    if result is None:
        print("FAQ no encontrado en la base de datos de vectores.")
        await add_faq_to_db(faq)

async def delete_faq_from_db(faq_id: int):
    # Actualizar la base de datos de vectores
    VECTOR_DB.adelete(f"{faq_id}")
    print("FAQ eliminado de la base de datos de vectores.")
