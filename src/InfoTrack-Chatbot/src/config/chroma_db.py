import os

from chromadb import PersistentClient
from langchain_chroma import Chroma
from infrastructure.embeddings.factory import build_embedding_provider

from models.faq import FAQ

CHROMA_PATH = os.getenv("CHROMA_PATH", "chroma")
COLLECTION_NAME = os.getenv("COLLECTION_NAME", "faqs")

_vector_db = None
_persistent_client = None


def reset_chroma_state_for_tests():
    """Test helper: clears cached Chroma client/vector DB singletons."""
    global _vector_db, _persistent_client
    _vector_db = None
    _persistent_client = None


def get_persistent_client():
    global _persistent_client
    if _persistent_client is None:
        _persistent_client = PersistentClient(path=CHROMA_PATH)
        _persistent_client.get_or_create_collection(COLLECTION_NAME)
    return _persistent_client


def get_vector_db():
    global _vector_db
    if _vector_db is not None:
        return _vector_db

    embedding_provider = build_embedding_provider()
    embedding = embedding_provider.get_embedding_function()

    _vector_db = Chroma(
        client=get_persistent_client(),
        collection_name=COLLECTION_NAME,
        persist_directory=CHROMA_PATH,
        embedding_function=embedding,
        collection_metadata={"hnsw:space": "cosine"},
    )
    return _vector_db


def get_faqs_by_id_from_db(faq_id: str):
    vector_db = get_vector_db()
    faqs = vector_db._collection.get([faq_id])  # pylint: disable=protected-access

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
            "ultima_modificacion": faq_metadata["last_update"],
        }

        faqs_list.append(faq_obj)

    return faqs_list


def query_vector_db(query: str, retrieve_quantity: int = None, metadata_filter: dict = None) -> list:
    vector_db = get_vector_db()
    faqs_with_score = vector_db.similarity_search_with_score(
        query=query,
        k=retrieve_quantity or 4,
        filter=metadata_filter,
    )

    faqs_list = []

    for faq, distance_score in faqs_with_score:
        faq_text = faq.page_content
        faq_metadata = faq.metadata
        faq_id = faq_metadata.get("faq_id", "not found")
        distance = float(distance_score)
        relevance_score = 1.0 / (1.0 + max(distance, 0.0))

        faq_obj = {
            "id_faq": faq_id,
            "pregunta": faq_text.split("Respuesta: ")[0].split("Pregunta: ")[1].strip(),
            "respuesta": faq_text.split("Respuesta: ")[1].strip(),
            "ultima_modificacion": faq_metadata["last_update"],
            "relevance_score": float(relevance_score),
        }

        faqs_list.append(faq_obj)

    return faqs_list


async def add_faq_to_db(faq: FAQ):
    vector_db = get_vector_db()
    faq_text = f"Pregunta: {faq.pregunta} Respuesta: {faq.respuesta}"

    await vector_db.aadd_texts(
        texts=[faq_text],
        ids=[f"{faq.id_faq}"],
        metadatas=[
            {
                "type": "faq",
                "source": "db",
                "faq_id": f"{faq.id_faq}",
                "last_update": f"{faq.ultima_modificacion}",
            }
        ],
    )


async def update_faq_in_db(faq: FAQ):
    vector_db = get_vector_db()
    faq_text = f"Pregunta: {faq.pregunta} Respuesta: {faq.respuesta}"
    faq_id = f"{faq.id_faq}"
    metadata = {
        "type": "faq",
        "source": "db",
        "faq_id": faq_id,
        "last_update": f"{faq.ultima_modificacion}",
    }

    # Upsert semantics for Chroma:
    # if the id does not exist yet, plain update can be a no-op.
    # delete + add guarantees the latest content is indexed.
    await vector_db.adelete(ids=[faq_id])
    await vector_db.aadd_texts(
        texts=[faq_text],
        ids=[faq_id],
        metadatas=[metadata],
    )


async def delete_faq_from_db(faq_id: int):
    vector_db = get_vector_db()
    await vector_db.adelete(f"{faq_id}")
