from pypdf import PdfReader

pdf = r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS\Belrose_Hdpa_page_165-346.pdf"
txt = r"D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS\Belrose_Hdpa_page_165-346.txt"

reader = PdfReader(pdf) 

with open(txt, "w", encoding="utf-8") as f:
    for page in reader.pages:
        text = page.extract_text()
        if text:
            f.write(text)
            f.write("\n\n")

print("Klaar")