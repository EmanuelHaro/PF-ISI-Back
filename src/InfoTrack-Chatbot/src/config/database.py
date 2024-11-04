import os

import sqlalchemy
# from sqlalchemy.orm import declarative_base
from sqlalchemy.orm import sessionmaker, declarative_base, Session
from sqlmodel import SQLModel, create_engine
from dotenv import load_dotenv

# Load environment variables from .env file
load_dotenv()

# Configuracion de la base de datos
DB_DRIVER = os.getenv("DB_DRIVER", "mssql+pyodbc")
SERVER = os.getenv("DB_SERVER", r'THORS\SQLEXPRESS')
DB_USERNAME = os.getenv("DB_USERNAME", 'Admin')
DB_PASSWORD = os.getenv("DB_PASSWORD", 'oddieadmin')
DATABASE = os.getenv("DATABASE", "KnowledgeBaseDB")

connection_url = sqlalchemy.engine.URL.create(
    DB_DRIVER,
    username=DB_USERNAME,
    password=DB_PASSWORD,
    host=SERVER,
    database=DATABASE,
    query={"driver": "ODBC Driver 17 for SQL Server"}
)

# logger.info("Conectando a SQL Server con la cadena de conexión: %s", connection_url)

# Crear el motor de conexión utilizando SQLAlchemy
try:
    # engine = sqlalchemy.create_engine(connection_url)
    engine = create_engine(connection_url)

    # Probar la conexión ejecutando una consulta simple
    with engine.connect() as connection:
        connection.execute(sqlalchemy.text("SELECT 1"))
    print("Conectado exitosamente a SQL Server con SQLAlchemy.")
    # logger.info("Conectado exitosamente a SQL Server con SQLAlchemy.")
except sqlalchemy.exc.SQLAlchemyError as e:
    # logger.error("Error al conectar a la base de datos: %s", e)
    print(f"Error al conectar a la base de datos: {e}")
    raise e

meta = SQLModel.metadata

# Crear la clase base para los modelos de la base de datos
Base = declarative_base()

# Crear el SessionLocal para las sesiones de base de datos
SessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine)

__all__ = ["SessionLocal", "Session"]

# Crear la base de datos y las tablas
def create_db_and_tables():
    SQLModel.metadata.create_all(engine)

def get_db():
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()