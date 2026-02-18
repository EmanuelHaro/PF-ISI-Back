import os

from sqlalchemy.orm import sessionmaker, declarative_base, Session
from sqlalchemy.engine import URL
from sqlmodel import create_engine
import pyodbc
from dotenv import load_dotenv

# Load environment variables from .env file
load_dotenv()

# Configuracion de la base de datos
DB_PROVIDER = os.getenv("DB_PROVIDER", "sqlserver").strip().lower()
DB_DRIVER = os.getenv("DB_DRIVER", "")
DB_SERVER = os.getenv("DB_SERVER", "localhost")
DB_PORT = os.getenv("DB_PORT", "")
DB_USERNAME = os.getenv("DB_USERNAME", "")
DB_PASSWORD = os.getenv("DB_PASSWORD", "")
DATABASE = os.getenv("DATABASE", "KnowledgeBaseDB")
ODBC_DRIVER = os.getenv("ODBC_DRIVER", "ODBC Driver 17 for SQL Server")
DB_ENCRYPT = os.getenv("DB_ENCRYPT", "")
DB_TRUST_SERVER_CERT = os.getenv("DB_TRUST_SERVER_CERT", "")
DB_AUTO_CREATE_DATABASE = os.getenv("DB_AUTO_CREATE_DATABASE", "false").strip().lower() in {"1", "true", "yes", "on"}
DB_AUTO_CREATE_TABLES = os.getenv("DB_AUTO_CREATE_TABLES", "false").strip().lower() in {"1", "true", "yes", "on"}

_ENGINE = None


def _sqlserver_master_conn_str() -> str:
    server = DB_SERVER
    if DB_PORT:
        # SQL Server ODBC expects comma-separated host,port.
        server = f"{DB_SERVER},{DB_PORT}"

    parts = [
        f"DRIVER={{{ODBC_DRIVER}}}",
        f"SERVER={server}",
        "DATABASE=master",
    ]
    if DB_USERNAME:
        parts.append(f"UID={DB_USERNAME}")
    if DB_PASSWORD:
        parts.append(f"PWD={DB_PASSWORD}")
    if DB_ENCRYPT:
        parts.append(f"Encrypt={DB_ENCRYPT}")
    if DB_TRUST_SERVER_CERT:
        parts.append(f"TrustServerCertificate={DB_TRUST_SERVER_CERT}")
    return ";".join(parts) + ";"


def ensure_database_exists() -> None:
    if DB_PROVIDER != "sqlserver":
        return

    # On Linux containers we don't support Windows Integrated Auth; require explicit credentials.
    if not DB_USERNAME or not DB_PASSWORD:
        return

    conn_str = _sqlserver_master_conn_str()
    with pyodbc.connect(conn_str, autocommit=True) as conn:
        cur = conn.cursor()
        # Use QUOTENAME to safely create DB by name.
        cur.execute(
            """
            DECLARE @db sysname = ?;
            IF DB_ID(@db) IS NULL
            BEGIN
                DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@db) + N';';
                EXEC (@sql);
            END
            """,
            DATABASE,
        )
        cur.close()


def _build_sqlserver_url() -> URL:
    drivername = DB_DRIVER or "mssql+pyodbc"
    query = {"driver": ODBC_DRIVER}
    if DB_ENCRYPT:
        query["Encrypt"] = DB_ENCRYPT
    if DB_TRUST_SERVER_CERT:
        query["TrustServerCertificate"] = DB_TRUST_SERVER_CERT
    if not DB_USERNAME and not DB_PASSWORD:
        query["trusted_connection"] = "yes"

    return URL.create(
        drivername,
        username=DB_USERNAME or None,
        password=DB_PASSWORD or None,
        host=DB_SERVER,
        port=int(DB_PORT) if DB_PORT else None,
        database=DATABASE,
        query=query,
    )


def _build_postgres_url() -> URL:
    drivername = DB_DRIVER or "postgresql+psycopg"
    return URL.create(
        drivername,
        username=DB_USERNAME or None,
        password=DB_PASSWORD or None,
        host=DB_SERVER,
        port=int(DB_PORT) if DB_PORT else None,
        database=DATABASE,
    )


def get_connection_url() -> URL:
    if DB_PROVIDER == "sqlserver":
        return _build_sqlserver_url()
    if DB_PROVIDER == "postgres":
        return _build_postgres_url()

    raise ValueError(f"Unsupported DB_PROVIDER: {DB_PROVIDER}")


def get_engine():
    global _ENGINE
    if _ENGINE is None:
        if DB_AUTO_CREATE_DATABASE:
            ensure_database_exists()
        _ENGINE = create_engine(get_connection_url(), pool_pre_ping=True)
    return _ENGINE

# Crear la clase base para los modelos de la base de datos
Base = declarative_base()

# Crear el SessionLocal para las sesiones de base de datos
SessionLocal = sessionmaker(autocommit=False, autoflush=False)

__all__ = ["SessionLocal", "Session", "get_engine"]

# Crear la base de datos y las tablas
def create_db_and_tables():
    if not DB_AUTO_CREATE_TABLES:
        return
    Base.metadata.create_all(bind=get_engine())

def get_db():
    db = SessionLocal(bind=get_engine())
    try:
        yield db
    finally:
        db.close()
