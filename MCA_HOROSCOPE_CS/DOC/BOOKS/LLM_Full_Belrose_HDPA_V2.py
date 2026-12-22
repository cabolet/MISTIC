from pathlib import Path
import re
from difflib import SequenceMatcher

BOOK_DIR = Path(
    r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS"
)

OUTPUT_DIR = BOOK_DIR / "cleaned"
OUTPUT_DIR.mkdir(exist_ok=True)

FILES = [
    "Belrose_Hdpa_page_19-56.txt",
    "Belrose_Hdpa_page_36-164.txt",
    "Belrose_Hdpa_page_165-346.txt",
]

# Alleen fouten die daadwerkelijk zijn vastgesteld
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
    "Onde rschepte": "Onderschepte",
    "Objectivite it": "Objectiviteit",
    "A strologie": "Astrologie",

    "Mercutis": "Mercurius",
    "SSagittarius": "Sagittarius",
    "hhoofd": "hoofd",

    "verfoei lijk": "verfoeilijk",

    "de ver binding": "de verbinding",
}

def remove_page_numbers(text):

    # losse pagina nummers

    text = re.sub(
        r'(?m)^\s*\d{1,3}\s*$',
        '',
        text
    )

    # Astrologie 3 33

    text = re.sub(
        r'Astrologie\s+\d+\s+\d+',
        '',
        text
    )

    return text


def remove_noise(text):

    replacements = {
        "\\!": "!",
        '?"': '"',
        "??": "",
    }

    for old, new in replacements.items():
        text = text.replace(old, new)

    return text


def repair_word_breaks(text):

    # uitspat-
    # tingen
    # =>
    # uitspattingen

    text = re.sub(
        r'([A-Za-zÀ-ÿ]+)-\s*\n\s*([A-Za-zÀ-ÿ]+)',
        r'\1\2',
        text
    )

    return text


def apply_repairs(text):

    for old, new in REPAIRS.items():
        text = text.replace(old, new)

    return text


def normalize_whitespace(text):

    text = text.replace("\r\n", "\n")
    text = text.replace("\r", "\n")

    # trailing spaces

    lines = [line.rstrip() for line in text.splitlines()]

    return "\n".join(lines)


def merge_paragraphs(text):

    paragraphs = []
    buffer = []

    for line in text.splitlines():

        line = line.strip()

        if not line:

            if buffer:
                paragraphs.append(" ".join(buffer))
                buffer = []

            continue

        buffer.append(line)

    if buffer:
        paragraphs.append(" ".join(buffer))

    return "\n\n".join(paragraphs)


def final_cleanup(text):

    # dubbele spaties verwijderen
    text = re.sub(r'[ ]{2,}', ' ', text)

    # maximaal twee lege regels
    text = re.sub(r'\n{3,}', '\n\n', text)

    return text.strip()


def normalize(text):

    text = normalize_whitespace(text)

    text = remove_page_numbers(text)

    text = remove_noise(text)

    text = repair_word_breaks(text)

    text = apply_repairs(text)

    text = merge_paragraphs(text)

    text = final_cleanup(text)

    return text


def overlap_ratio(text1, text2):

    return SequenceMatcher(
        None,
        text1,
        text2
    ).ratio()


def append_book(master, new_text, filename):

    if not master:
        return new_text

    tail = master[-25000:]
    head = new_text[:25000]

    similarity = overlap_ratio(tail, head)

    print(
        f"Overlapcontrole {filename}: "
        f"{similarity:.3f}"
    )

    if similarity > 0.90:
        print(
            f"WAARSCHUWING overlap gevonden in "
            f"{filename}"
        )

    return master + "\n\n" + new_text


def process_file(path):

    print(f"Lezen: {path.name}")

    text = path.read_text(
        encoding="utf-8",
        errors="ignore"
    )

    text = normalize(text)

    output_file = (
        OUTPUT_DIR /
        f"{path.stem}_clean.txt"
    )

    output_file.write_text(
        text,
        encoding="utf-8"
    )

    print(
        f"Geschreven: {output_file.name}"
    )

    return text


def main():

    full_book = ""

    for filename in FILES:

        path = BOOK_DIR / filename

        if not path.exists():

            print(
                f"Niet gevonden: {path}"
            )

            continue

        cleaned = process_file(path)

        full_book = append_book(
            full_book,
            cleaned,
            filename
        )

    merged_file = (
        OUTPUT_DIR /
        "Belrose_LLM.txt"
    )

    merged_file.write_text(
        full_book,
        encoding="utf-8"
    )

    print()
    print("================================")
    print("Klaar")
    print("================================")
    print(
        f"Output map: {OUTPUT_DIR}"
    )
    print(
        f"Output boek: {merged_file}"
    )


if __name__ == "__main__":
    main()