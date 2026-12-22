from pathlib import Path
from pypdf import PdfReader
import json
import re

BOOK_DIR = Path(
    r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS"
)

PDF_FILES = [
    "Belrose_Hdpa_page_19-56.pdf",
    "Belrose_Hdpa_page_36-164.pdf",
    "Belrose_Hdpa_page_165-346.pdf",
]

OUTPUT_DIR = BOOK_DIR / "llm"

OUTPUT_DIR.mkdir(exist_ok=True)

CHUNK_SIZE = 1800
CHUNK_OVERLAP = 250


REPAIRS = {

    "lotgeval len": "lotgevallen",
    "ver schillende": "verschillende",
    "be oordeeling": "beoordeling",
    "astro loog": "astroloog",
    "mede werking": "medewerking",

    "Mercutis": "Mercurius",
    "SSagittarius": "Sagittarius",
    "hhoofd": "hoofd",

    "A strologie": "Astrologie",

}


def clean_text(text):

    text = text.replace("\r\n", "\n")

    for old, new in REPAIRS.items():
        text = text.replace(old, new)

    text = re.sub(
        r'([A-Za-zÀ-ÿ]+)-\s*\n\s*([A-Za-zÀ-ÿ]+)',
        r'\1\2',
        text
    )

    text = re.sub(
        r'(?m)^\s*\d{1,3}\s*$',
        '',
        text
    )

    text = re.sub(
        r'[ \t]+',
        ' ',
        text
    )

    text = re.sub(
        r'\n{3,}',
        '\n\n',
        text
    )

    return text.strip()


def extract_pdf(pdf_path):

    reader = PdfReader(pdf_path)

    pages = []

    for page_number, page in enumerate(
        reader.pages,
        start=1
    ):

        text = page.extract_text()

        if not text:
            continue

        text = clean_text(text)

        pages.append({
            "page": page_number,
            "text": text,
        })

    return pages


def build_chunks(pages):

    chunks = []

    current_text = ""
    page_start = None

    for page in pages:

        if page_start is None:
            page_start = page["page"]

        current_text += "\n\n" + page["text"]

        if len(current_text) >= CHUNK_SIZE:

            chunks.append({
                "page_start": page_start,
                "page_end": page["page"],
                "text": current_text.strip(),
            })

            current_text = current_text[
                -CHUNK_OVERLAP:
            ]

            page_start = page["page"]

    if current_text.strip():

        chunks.append({
            "page_start": page_start,
            "page_end": pages[-1]["page"],
            "text": current_text.strip(),
        })

    return chunks


def write_jsonl(chunks, source_name):

    outfile = (
        OUTPUT_DIR /
        f"{source_name}.jsonl"
    )

    with open(
        outfile,
        "w",
        encoding="utf-8"
    ) as f:

        for i, chunk in enumerate(
            chunks,
            start=1
        ):

            record = {

                "source": source_name,

                "chunk_id": i,

                "page_start":
                chunk["page_start"],

                "page_end":
                chunk["page_end"],

                "text":
                chunk["text"]

            }

            f.write(
                json.dumps(
                    record,
                    ensure_ascii=False
                )
            )

            f.write("\n")

    return outfile


def main():

    merged_text = []

    all_chunks = []

    for pdf_name in PDF_FILES:

        pdf_path = BOOK_DIR / pdf_name

        if not pdf_path.exists():

            print(
                f"Niet gevonden: "
                f"{pdf_path}"
            )

            continue

        print(
            f"Verwerken: "
            f"{pdf_name}"
        )

        pages = extract_pdf(pdf_path)

        chunks = build_chunks(pages)

        all_chunks.extend(chunks)

        for page in pages:
            merged_text.append(
                page["text"]
            )

    jsonl_file = write_jsonl(
        all_chunks,
        "Belrose"
    )

    txt_file = (
        OUTPUT_DIR /
        "Belrose_LLM.txt"
    )

    txt_file.write_text(
        "\n\n".join(merged_text),
        encoding="utf-8"
    )

    print()
    print("Klaar")
    print(f"TXT   : {txt_file}")
    print(f"JSONL : {jsonl_file}")


if __name__ == "__main__":
    main()