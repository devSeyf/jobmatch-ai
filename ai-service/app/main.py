from fastapi import FastAPI
from pydantic import BaseModel

app = FastAPI(title="JobMatch AI service")


class HealthResponse(BaseModel):
    status: str


# Same idea as the API's /health: 200 means the process is up and can answer.
@app.get("/health")
def health() -> HealthResponse:
    return HealthResponse(status="Healthy")
