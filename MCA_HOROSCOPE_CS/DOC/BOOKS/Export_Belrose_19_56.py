import fitz
from pathlib import Path

folder = Path(r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS")

for pdf_file in folder.glob("*.pdf"):
    pdf = fitz.open(pdf_file)

    text = ""
    for page in pdf:
        text += page.get_text()

    txt_file = pdf_file.with_suffix(".txt")
    txt_file.write_text(text, encoding="utf-8")

    print(f"Klaar: {txt_file.name}")