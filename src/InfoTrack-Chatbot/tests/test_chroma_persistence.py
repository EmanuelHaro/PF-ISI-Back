import importlib
from datetime import datetime, timezone
from types import SimpleNamespace

import anyio


def test_chroma_persists_and_can_query_faqs(tmp_path, monkeypatch):
    monkeypatch.setenv("EMBEDDING_PROVIDER", "dummy")
    monkeypatch.setenv("DUMMY_EMBEDDING_DIM", "16")
    monkeypatch.setenv("CHROMA_PATH", str(tmp_path / "chroma"))
    monkeypatch.setenv("COLLECTION_NAME", "faqs-test")

    import config.chroma_db as chroma_db

    # CHROMA_PATH/COLLECTION_NAME are module-level constants; reload after env changes.
    chroma_db = importlib.reload(chroma_db)

    faq = SimpleNamespace(
        id_faq=1,
        pregunta="Como me inscribo?",
        respuesta="Podes inscribirte desde el campus virtual.",
        ultima_modificacion=datetime.now(timezone.utc),
    )

    anyio.run(chroma_db.add_faq_to_db, faq)

    results = chroma_db.query_vector_db(
        query="inscripcion campus",
        retrieve_quantity=1,
        metadata_filter={"type": "faq"},
    )
    assert len(results) == 1
    assert results[0]["pregunta"] == faq.pregunta
    assert results[0]["respuesta"] == faq.respuesta

    # Reset singletons to ensure persistence works across rebuilds.
    chroma_db.reset_chroma_state_for_tests()

    results2 = chroma_db.query_vector_db(
        query="inscripcion campus",
        retrieve_quantity=1,
        metadata_filter={"type": "faq"},
    )
    assert len(results2) == 1
    assert results2[0]["pregunta"] == faq.pregunta

