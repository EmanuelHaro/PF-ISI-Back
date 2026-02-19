#!/usr/bin/env python3
"""Minimal smoke test for real-time OpenAI streaming.

Usage:
  uv run python scripts/openai_stream_smoke.py --prompt "Hola"
"""

from __future__ import annotations

import argparse
import os
import sys
import time
from pathlib import Path

from dotenv import load_dotenv
from openai import OpenAI


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="OpenAI streaming smoke test")
    parser.add_argument("--prompt", default="Hola, responde en una sola oración.")
    parser.add_argument("--model", default=os.getenv("OPENAI_CHAT_MODEL", "gpt-4o-mini"))
    return parser.parse_args()


def main() -> int:
    project_root = Path(__file__).resolve().parents[1]
    env_file = project_root / ".env"
    load_dotenv(env_file)
    args = parse_args()

    api_key = os.getenv("OPENAI_API_KEY")
    if not api_key:
        print("ERROR: OPENAI_API_KEY no está seteada.", file=sys.stderr)
        return 1

    client = OpenAI(api_key=api_key)

    print(f"Model: {args.model}")
    print(f"Prompt: {args.prompt}")
    print("\nStreaming response:\n")

    start = time.perf_counter()
    first_token_at = None

    stream = client.chat.completions.create(
        model=args.model,
        messages=[{"role": "user", "content": args.prompt}],
        stream=True,
    )

    chunks = 0
    total_chars = 0

    for chunk in stream:
        delta = chunk.choices[0].delta.content or ""
        if not delta:
            continue
        if first_token_at is None:
            first_token_at = time.perf_counter()
        chunks += 1
        total_chars += len(delta)
        print(delta, end="", flush=True)

    end = time.perf_counter()

    print("\n\n---")
    if first_token_at is not None:
        print(f"TTFT: {(first_token_at - start) * 1000:.0f} ms")
    print(f"Total time: {(end - start) * 1000:.0f} ms")
    print(f"Chunks: {chunks}")
    print(f"Chars: {total_chars}")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
