from pathlib import Path
from pypdf import PdfReader
import json
import re
from collections import Counter

# =====================================================
# CONFIG
# =====================================================

BOOK_DIR = Path(
    r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS"
)

OUTPUT_DIR = BOOK_DIR / "llm"

OUTPUT_DIR.mkdir(exist_ok=True)

PDF_SOURCES = [

    {
        "pdf": "Belrose_Hdpa_page_19-56.pdf",
        "book_start": 19,
        "book_end": 56,
        "skip_pages": set(range(36, 57))
    },

    {
        "pdf": "Belrose_Hdpa_page_36-164.pdf",
        "book_start": 36,
        "book_end": 164,
        "skip_pages": set()
    },

    {
        "pdf": "Belrose_Hdpa_page_165-346.pdf",
        "book_start": 165,
        "book_end": 346,
        "skip_pages": set()
    }

]

TARGET_CHUNK_SIZE = 2500

# =====================================================
# OCR REPAIRS
# =====================================================

REPAIRS = {

    "horoscoopzonder": "horoscoop zonder",

    "betreffende": "betreffende",

    "lotgevallen": "lotgevallen",

    "verschillende": "verschillende",

    "beoordeling": "beoordeling",

    "astroloog": "astroloog",

    "medewerking": "medewerking",

    "transieten": "transieten",

    "omgeving": "omgeving",

    "zoon": "zoon",

    "hij ware": "hij ware",

    "regeerend": "regeerend",

    "Mercurius": "Mercurius",

    "Mercutis": "Mercurius",

    "SSagittarius": "Sagittarius",

    "hoofd": "hoofd",

    "Oorzaak": "Oorzaak",

    "Astrologie": "Astrologie",

}

# =====================================================
# CLEANING
# =====================================================

def clean_text(text):

    text = text.replace("\r\n", "\n")

    # afgebroken woorden

    text = re.sub(
        r'([A-Za-zÀ-ÿ]+)-\s*\n\s*([A-Za-zÀ-ÿ]+)',
        r'\1\2',
        text
    )

    for old, new in REPAIRS.items():
        text = text.replace(old, new)

    # OCR rommel

    text = text.replace("\\!", "!")
    text = text.replace('?"', '"')

    # losse paginanummers

    text = re.sub(
        r'(?m)^\s*\d{1,3}\s*$',
        '',
        text
    )

    # dubbele spaties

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

# =====================================================
# PDF EXTRACTION
# =====================================================

def extract_pdf(config):

    pdf_file = BOOK_DIR / config["pdf"]

    print(f"Lezen: {pdf_file.name}")

    reader = PdfReader(pdf_file)

    pages = []

    for pdf_page, page in enumerate(
        reader.pages,
        start=1
    ):

        book_page = (
            config["book_start"]
            + pdf_page
            - 1
        )

        if (
            book_page
            in config["skip_pages"]
        ):
            continue

        text = page.extract_text()

        if not text:
            continue

        text = clean_text(text)

        pages.append({

            "source": "Belrose",

            "pdf_file":
                pdf_file.name,

            "pdf_page":
                pdf_page,

            "book_page":
                book_page,

            "text":
                text

        })

    return pages

# =====================================================
# PARAGRAPHS
# =====================================================

def get_paragraphs(text):

    parts = []

    for item in text.split("\n\n"):

        item = item.strip()

        if len(item) > 40:
            parts.append(item)

    return parts

# =====================================================
# CHUNKING
# =====================================================

def build_chunks(pages):

    chunks = []

    chunk_text = []

    chunk_size = 0

    start_page = None

    end_page = None

    chunk_source = None

    chunk_pdf = None

    for page in pages:

        paragraphs = get_paragraphs(
            page["text"]
        )

        for para in paragraphs:

            if start_page is None:

                start_page = page["book_page"]

                chunk_source = page["source"]

                chunk_pdf = page["pdf_file"]

            if (
                chunk_size + len(para)
                > TARGET_CHUNK_SIZE
            ):

                chunks.append({

                    "source":
                        chunk_source,

                    "pdf_file":
                        chunk_pdf,

                    "book_page_start":
                        start_page,

                    "book_page_end":
                        end_page,

                    "text":
                        "\n\n".join(chunk_text)

                })

                chunk_text = []

                chunk_size = 0

                start_page = page["book_page"]

            chunk_text.append(para)

            chunk_size += len(para)

            end_page = page["book_page"]

    if chunk_text:

        chunks.append({

            "source":
                chunk_source,

            "pdf_file":
                chunk_pdf,

            "book_page_start":
                start_page,

            "book_page_end":
                end_page,

            "text":
                "\n\n".join(chunk_text)

        })

    return chunks

# =====================================================
# MAIN
# =====================================================

def main():

    all_pages = []

    for config in PDF_SOURCES:

        pages = extract_pdf(config)

        all_pages.extend(pages)

    print(
        f"Pagina's verwerkt: "
        f"{len(all_pages)}"
    )

    chunks = build_chunks(all_pages)

    print(
        f"Chunks gemaakt: "
        f"{len(chunks)}"
    )

    jsonl_file = (
        OUTPUT_DIR /
        "Belrose.jsonl"
    )

    with open(
        jsonl_file,
        "w",
        encoding="utf-8"
    ) as f:

        for idx, chunk in enumerate(
            chunks,
            start=1
        ):

            record = {

                "source":
                    chunk["source"],

                "pdf_file":
                    chunk["pdf_file"],

                "chunk_id":
                    idx,

                "book_page_start":
                    chunk["book_page_start"],

                "book_page_end":
                    chunk["book_page_end"],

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

    txt_file = (
        OUTPUT_DIR /
        "Belrose_LLM.txt"
    )

    txt_file.write_text(

        "\n\n".join(
            p["text"]
            for p in all_pages
        ),

        encoding="utf-8"

    )

    # kwaliteitsrapport

    final_text = txt_file.read_text(
        encoding="utf-8"
    )

    stats = []

    stats.append(
        f"Pagina's: {len(all_pages)}"
    )

    stats.append(
        f"Chunks: {len(chunks)}"
    )

    stats.append(
        f"Tekens: {len(final_text):,}"
    )

    for token in [

        "verschillende",
        "lotgevallen",
        "horoscoopzonder",
        "Mercurius",

    ]:

        stats.append(
            f"{token} = "
            f"{final_text.count(token)}"
        )

    stats_file = (
        OUTPUT_DIR /
        "Belrose_stats.txt"
    )

    stats_file.write_text(
        "\n".join(stats),
        encoding="utf-8"
    )

    print()
    print("================================")
    print("GEREED")
    print("================================")
    print(jsonl_file)
    print(txt_file)
    print(stats_file)


if __name__ == "__main__":
    main()