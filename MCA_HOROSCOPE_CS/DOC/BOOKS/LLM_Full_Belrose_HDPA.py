from pathlib import Path
import re
from difflib import SequenceMatcher

BOOK_DIR = Path(
    r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS"
)

FILES = [
    "Belrose_Hdpa_page_19-56.txt",
    "Belrose_Hdpa_page_36-164.txt",
    "Belrose_Hdpa_page_165-346.txt",
]

# Alleen bewezen OCR-fouten herstellen
REPAIRS = {
    "lotgeval len": "lotgevallen",
    "ver schillende": "verschillende",
    "be oordeeling": "beoordeling",
    "astro loog": "astroloog",
    "mede werking": "medewerking",
    "transi eten": "transieten",
    "De an alog ie": "De analogie",
    "De tr ansie ten": "De transieten",
    "De da gen der wee k": "De dagen der week",
    "hu i zen": "huizen",
    "A strologie": "Astrologie",
    "Onde rschepte": "Onderschepte",
    "Objectivite it": "Objectiviteit",
}

def remove_page_numbers(text):
    return re.sub(
        r'(?m)^\s*\d{1,3}\s*$',
        '',
        text
    )

def remove_noise(text):

    replacements = {
        '\\!': '!',
        '?.': '',
        '?"': '"',
        '??': '',
    }

    for old, new in replacements.items():
        text = text.replace(old, new)

    return text

def fix_hyphenation(text):

    # uitspat-
    # tingen
    # ->
    # uitspattingen

    text = re.sub(
        r'([A-Za-zÀ-ÿ]+)-\s*\n\s*([A-Za-zÀ-ÿ]+)',
        r'\1\2',
        text
    )

    return text

def cleanup_lines(text):

    lines = text.splitlines()
    cleaned = []

    for line in lines:

        line = line.strip()

        if not line:
            cleaned.append("")
            continue

        for old, new in REPAIRS.items():
            line = line.replace(old, new)

        cleaned.append(line)

    return "\n".join(cleaned)

def merge_paragraphs(text):

    paragraphs = []
    current = []

    for line in text.splitlines():

        line = line.strip()

        if not line:

            if current:
                paragraphs.append(" ".join(current))
                current = []

            continue

        current.append(line)

    if current:
        paragraphs.append(" ".join(current))

    return "\n\n".join(paragraphs)

def normalize(text):

    text = text.replace("\r\n", "\n")

    text = remove_page_numbers(text)

    text = remove_noise(text)

    text = fix_hyphenation(text)

    text = cleanup_lines(text)

    text = merge_paragraphs(text)

    text = re.sub(r'[ \t]+', ' ', text)

    text = re.sub(r'\n{3,}', '\n\n', text)

    return text.strip()

def append_with_overlap_detection(master, new_text):

    if not master:
        return new_text

    tail = master[-25000:]
    head = new_text[:25000]

    similarity = SequenceMatcher(
        None,
        tail,
        head
    ).ratio()

    if similarity > 0.90:
        print("WAARSCHUWING: mogelijke overlap gevonden")

    return master + "\n\n" + new_text

def main():

    full_book = ""

    for filename in FILES:

        path = BOOK_DIR / filename

        if not path.exists():
            print(f"Niet gevonden: {path}")
            continue

        print(f"Lezen: {filename}")

        text = path.read_text(
            encoding="utf-8",
            errors="ignore"
        )

        text = normalize(text)

        cleaned_file = path.with_name(
            path.stem + "_clean.txt"
        )

        cleaned_file.write_text(
            text,
            encoding="utf-8"
        )

        print(f"Geschreven: {cleaned_file.name}")

        full_book = append_with_overlap_detection(
            full_book,
            text
        )

    merged = BOOK_DIR / "Belrose_LLM.txt"

    merged.write_text(
        full_book,
        encoding="utf-8"
    )

    print()
    print("Klaar")
    print(f"Output: {merged}")

if __name__ == "__main__":
    main()