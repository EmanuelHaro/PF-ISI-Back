import os

import sqlalchemy
from sqlalchemy.orm import sessionmaker, declarative_base, Session
from sqlmodel import SQLModel, create_engine

# Configuración de la base de datos (env-first)
DB_DRIVER = os.getenv("DB_DRIVER", "mssql+pyodbc")
DB_SERVER = os.getenv("DB_SERVER", "localhost")
DB_PORT = os.getenv("DB_PORT", "1433")
DB_USERNAME = os.getenv("DB_USERNAME", "sa")
DB_PASSWORD = os.getenv("DB_PASSWORD", "ChangeThis_123!")
DATABASE = os.getenv("DATABASE", "KnowledgeBaseDB")
ODBC_DRIVER = os.getenv("ODBC_DRIVER", "ODBC Driver 18 for SQL Server")

connection_url = sqlalchemy.engine.URL.create(
    DB_DRIVER,
    username=DB_USERNAME,
    password=DB_PASSWORD,
    host=DB_SERVER,
    port=int(DB_PORT) if DB_PORT else None,
    database=DATABASE,
    query={"driver": ODBC_DRIVER, "TrustServerCertificate": "yes"},
)

engine = create_engine(connection_url)
meta = SQLModel.metadata
Base = declarative_base()
SessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine)


def create_db_and_tables():
    SQLModel.metadata.create_all(engine)


def get_db():
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()
