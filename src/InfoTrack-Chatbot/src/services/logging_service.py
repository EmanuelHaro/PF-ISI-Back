import logging
from config.logging_config import setup_logging

class LoggingService:
    def __init__(self, logger_name: str = "default"):
        self.logger = logging.getLogger(logger_name)
        setup_logging()

    def debug(self, message: str):
        self.logger.debug(message)

    def info(self, message: str):
        self.logger.info(message)

    def warning(self, message: str):
        self.logger.warning(message)

    def error(self, message: str):
        self.logger.error(message)

    def critical(self, message: str):
        self.logger.critical(message)

def get_logging_service() -> LoggingService:
    # Here you can customize the logger name or other settings
    return LoggingService("chatbotLogger")
