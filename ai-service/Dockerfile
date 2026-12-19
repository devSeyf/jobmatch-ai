# Official image with Python 3.13 and uv preinstalled.
FROM ghcr.io/astral-sh/uv:python3.13-bookworm-slim

WORKDIR /app

# Compile .py to bytecode at install time (faster startup), and copy files instead of
# hard-linking them (hard links don't work across Docker's cache mounts).
ENV UV_COMPILE_BYTECODE=1 \
    UV_LINK_MODE=copy

# Install dependencies first, from the lockfile only, so this layer is cached
# until pyproject.toml or uv.lock change. --frozen: fail if the lock is out of date.
COPY pyproject.toml uv.lock ./
RUN uv sync --frozen --no-dev

# Then copy the code.
COPY app ./app

# Put the venv's executables (uvicorn) on PATH.
ENV PATH="/app/.venv/bin:$PATH"

# Run as a non-root user, like the API container.
RUN useradd --create-home appuser
USER appuser

EXPOSE 8000
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
