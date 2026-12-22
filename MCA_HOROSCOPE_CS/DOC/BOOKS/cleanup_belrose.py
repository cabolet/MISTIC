import re 
from pathlib import Path

BOOK_DIR = Path(
    r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS"
)

for file in BOOK_DIR.glob("Belrose*.txt"):

    print(f"Verwerken: {file.name}")

    text = file.read_text(encoding="utf-8", errors="ignore")

    # CRLF normaliseren
    text = text.replace("\r\n", "\n")

    # losse paginanummers verwijderen
    text = re.sub(r"\n\s*\d{1,3}\s*\n", "\n", text)

    # OCR rommel
    text = text.replace("?,", "")
    text = text.replace("?.", "")
    text = text.replace("??", "")
    text = text.replace("|", "")

    # meervoudige spaties
    text = re.sub(r"[ \t]+", " ", text)

    # teveel lege regels
    text = re.sub(r"\n{3,}", "\n\n", text)

    # afgebroken woorden
    text = re.sub(
        r'([A-Za-zÀ-ÿ])\n([a-zà-ÿ])',
        r'\1 \2',
        text
    )

    # woorddelen herstellen
    fixes = {
        "ascen dant": "ascendant",
        "con junctie": "conjunctie",
        "Mer curius": "Mercurius",
        "Sat urnus": "Saturnus",
        "Jupi ter": "Jupiter",
        "horos koop": "horoskoop",
        "tran sieten": "transieten",
        "Ma a n": "Maan",
        "Z on": "Zon",
    }

    for old, new in fixes.items():
        text = text.replace(old, new)

    outfile = file.with_name(
        file.stem + "_clean.txt"
    )

    outfile.write_text(
        text,
        encoding="utf-8"
    )

    print(f"Gemaakt: {outfile.name}")

print("Klaar")