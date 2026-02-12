import os

from sqlalchemy.orm import sessionmaker, declarative_base, Session
from sqlalchemy.engine import URL
from sqlmodel import create_engine
from dotenv import load_dotenv

# Load environment variables from .env file
load_dotenv()

# Configuracion de la base de datos
DB_DRIVER = os.getenv("DB_DRIVER", "mssql+pyodbc")
SERVER = os.getenv("DB_SERVER", "localhost")
DB_USERNAME = os.getenv("DB_USERNAME", "")
DB_PASSWORD = os.getenv("DB_PASSWORD", "")
DATABASE = os.getenv("DATABASE", "KnowledgeBaseDB")
ODBC_DRIVER = os.getenv("ODBC_DRIVER", "ODBC Driver 17 for SQL Server")

_ENGINE = None


def get_connection_url() -> URL:
    query = {"driver": ODBC_DRIVER}
    if not DB_USERNAME and not DB_PASSWORD:
        query["trusted_connection"] = "yes"

    return URL.create(
        DB_DRIVER,
        username=DB_USERNAME or None,
        password=DB_PASSWORD or None,
        host=SERVER,
        database=DATABASE,
        query=query,
    )


def get_engine():
    global _ENGINE
    if _ENGINE is None:
        _ENGINE = create_engine(get_connection_url(), pool_pre_ping=True)
    return _ENGINE

# Crear la clase base para los modelos de la base de datos
Base = declarative_base()

# Crear el SessionLocal para las sesiones de base de datos
SessionLocal = sessionmaker(autocommit=False, autoflush=False)

__all__ = ["SessionLocal", "Session", "get_engine"]

# Crear la base de datos y las tablas
def create_db_and_tables():
    Base.metadata.create_all(bind=get_engine())

def get_db():
    db = SessionLocal(bind=get_engine())
    try:
        yield db
    finally:
        db.close()
