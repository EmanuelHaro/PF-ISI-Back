import os
from logging.config import dictConfig

_LOGGING_CONFIGURED = False

def setup_logging():
    global _LOGGING_CONFIGURED
    if _LOGGING_CONFIGURED:
        return

    logging_config = {
        "version": 1,
        "disable_existing_loggers": False,
        "formatters": {
            "default": {
                "format": "%(asctime)s - %(name)s - %(levelname)s - %(message)s",
            },
            "detailed": {
                "format": "%(asctime)s - %(name)s - %(levelname)s - %(message)s [%(filename)s:%(lineno)d]",
            },
        },
        "handlers": {
            "console": {
                "class": "logging.StreamHandler",
                "formatter": "default",
            },
            "file": {
                "class": "logging.FileHandler",
                "formatter": "detailed",
                "filename": "./logs/chatbot.log",  # Path to your log file
                "mode": "a",
                "encoding": "utf8",  # Ensure the log file is written in UTF-8
            },
        },
        "root": {
            "level": "INFO",
            "handlers": ["console", "file"],
        },
        "loggers": {
            "uvicorn": {
                "level": "INFO",
                "handlers": ["console", "file"],
                "propagate": False
            }
        },
    }
    log_file = logging_config["handlers"]["file"]["filename"]
    os.makedirs(os.path.dirname(log_file), exist_ok=True)

    dictConfig(logging_config)
    _LOGGING_CONFIGURED = True
