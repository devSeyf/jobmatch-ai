from fastapi import FastAPI, HTTPException, UploadFile
from pydantic import BaseModel

from app.parsing import ParsedResume, ResumeParseError, parse_pdf

app = FastAPI(title="JobMatch AI service")


class HealthResponse(BaseModel):
    status: str


# Same idea as the API's /health: 200 means the process is up and can answer.
@app.get("/health")
def health() -> HealthResponse:
    return HealthResponse(status="Healthy")


# "def", not "async def", on purpose: reading a PDF is CPU work. FastAPI runs normal
# functions in a separate thread, so one big PDF does not block the other requests.
@app.post("/parse")
def parse(file: UploadFile) -> ParsedResume:
    try:
        return parse_pdf(file.file)
    except ResumeParseError as error:
        # 422: the request arrived correctly, but we cannot use this file.
        raise HTTPException(status_code=422, detail=str(error)) from error
