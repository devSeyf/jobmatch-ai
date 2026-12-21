from io import BytesIO

import pytest
from fastapi.testclient import TestClient
from fpdf import FPDF
from pypdf import PdfReader, PdfWriter

from app.main import app

client = TestClient(app)


def make_pdf(*pages: str) -> bytes:
    """Create a PDF in memory with one page for each text."""
    pdf = FPDF()
    pdf.set_font("Helvetica", size=12)
    for text in pages:
        pdf.add_page()
        pdf.multi_cell(0, 8, text)
    return bytes(pdf.output())


def encrypt(content: bytes, user_password: str) -> bytes:
    writer = PdfWriter(clone_from=PdfReader(BytesIO(content)))
    writer.encrypt(user_password, owner_password="owner", algorithm="AES-256")
    output = BytesIO()
    writer.write(output)
    return output.getvalue()


def upload(content: bytes):
    return client.post("/parse", files={"file": ("cv.pdf", content, "application/pdf")})


def test_returns_text_and_page_count():
    response = upload(make_pdf("Backend developer\nC# and PostgreSQL", "Azure project"))

    assert response.status_code == 200
    assert response.json() == {
        "text": "Backend developer\nC# and PostgreSQL\n\nAzure project",
        "pages": 2,
    }


def test_reads_pdf_that_only_restricts_editing():
    # Some programs encrypt a PDF to block editing, but anyone can still open it.
    response = upload(encrypt(make_pdf("Azure project"), user_password=""))

    assert response.status_code == 200
    assert response.json()["text"] == "Azure project"


@pytest.mark.parametrize(
    ("content", "message"),
    [
        (b"this is not a pdf", "not a valid PDF"),
        (b"", "not a valid PDF"),
        (make_pdf("")[:200], "not a valid PDF"),
        (make_pdf(""), "No text found"),
        (encrypt(make_pdf("Secret"), user_password="1234"), "password"),
    ],
    ids=["text file", "empty file", "cut-off pdf", "no text", "password"],
)
def test_rejects_unusable_files(content: bytes, message: str):
    response = upload(content)

    assert response.status_code == 422
    assert message in response.json()["detail"]


def test_file_is_required():
    assert client.post("/parse").status_code == 422
