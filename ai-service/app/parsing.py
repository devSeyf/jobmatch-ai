"""Turn a PDF into plain text. No web code here, so it is easy to test and reuse."""

from typing import BinaryIO

from pydantic import BaseModel
from pypdf import PdfReader
from pypdf.errors import FileNotDecryptedError, PyPdfError


class ParsedResume(BaseModel):
    text: str
    pages: int


class ResumeParseError(Exception):
    """The file cannot be used as a resume. The message is safe to show to the user."""


def parse_pdf(file: BinaryIO) -> ParsedResume:
    try:
        reader = PdfReader(file)
        page_texts = [page.extract_text().strip() for page in reader.pages]
    except FileNotDecryptedError as error:
        raise ResumeParseError("The PDF is protected with a password.") from error
    except PyPdfError as error:
        raise ResumeParseError("The file is not a valid PDF.") from error

    # A blank line between pages, and no empty pages in the text.
    text = "\n\n".join(page_text for page_text in page_texts if page_text)

    # A scanned PDF is only pictures of text, so there is nothing to extract.
    if not text:
        raise ResumeParseError("No text found. The PDF may be a scanned image.")

    return ParsedResume(text=text, pages=len(page_texts))
