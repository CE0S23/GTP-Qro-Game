"""Convierte una nota Markdown de la memoria (Obsidian) a PDF con Chrome/Edge sin ventana.

Uso (desde la raíz del repositorio):
    python "Game/GTP Qro/Tools/exportar_pdf.py" "Memoria/GDD_GTP/Manual de Usuario (SA 1.2).md" "Entrega/Manual de Usuario - GTP QroCITY stories.pdf"

Requiere: pip install markdown · Google Chrome o Microsoft Edge instalados.
Entiende las incrustaciones de Obsidian ![[ruta/imagen.png]] y quita los enlaces [[nota|texto]] (deja el texto)
y el encabezado YAML. El HTML intermedio se escribe junto al PDF y se borra al terminar.
"""
import os
import re
import subprocess
import sys
import tempfile

import markdown

NAVEGADORES = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
]

CSS = """
@page { size: Letter; margin: 18mm 17mm 18mm 17mm; }
body { font-family: "Segoe UI", Arial, sans-serif; font-size: 10.5pt; line-height: 1.45; color: #1d1f33; }
h1 { font-family: "Bahnschrift SemiBold Condensed", "Bahnschrift", sans-serif; font-size: 30pt; color: #11143a; margin: 0 0 2mm; }
h1 + p em { font-size: 13pt; color: #b0326f; }
h2 { font-family: "Bahnschrift SemiBold", "Bahnschrift", sans-serif; font-size: 15pt; color: #11143a; border-bottom: 2px solid #ffc94d;
     padding-bottom: 1mm; margin-top: 7mm; break-after: avoid; }
h3 { font-size: 12pt; color: #11143a; break-after: avoid; }
table { border-collapse: collapse; width: 100%; margin: 3mm 0; font-size: 9.5pt; break-inside: avoid; }
th, td { border: 1px solid #c9cce0; padding: 1.5mm 2.2mm; text-align: left; vertical-align: top; }
th { background: #eef0fb; }
img { max-width: 100%; display: block; margin: 3mm auto; border-radius: 2mm; break-inside: avoid; }
blockquote { margin: 3mm 0; padding: 2.5mm 4mm; background: #fff4e0; border-left: 4px solid #ffc94d; }
code { font-family: Consolas, monospace; font-size: 9pt; background: #f1f2f8; padding: 0 1mm; }
"""


def convertir(md_path, pdf_path):
    with open(md_path, encoding="utf-8") as f:
        texto = f.read()
    texto = re.sub(r"\A---\n.*?\n---\n", "", texto, flags=re.S)  # encabezado YAML
    base = os.path.dirname(os.path.abspath(md_path))

    def imagen(m):
        ruta = os.path.abspath(os.path.join(base, m.group(1))).replace("\\", "/")
        return f'<img src="file:///{ruta}" alt="">'

    texto = re.sub(r"!\[\[([^\]|]+)(?:\|[^\]]*)?\]\]", imagen, texto)
    texto = re.sub(r"\[\[([^\]|#]+)(?:#[^\]|]*)?\|([^\]]+)\]\]", r"\2", texto)
    texto = re.sub(r"\[\[([^\]|#]+)(?:#[^\]]*)?\]\]", r"\1", texto)
    cuerpo = markdown.markdown(texto, extensions=["tables", "sane_lists"])
    html = f'<!doctype html><html lang="es"><head><meta charset="utf-8"><style>{CSS}</style></head><body>{cuerpo}</body></html>'

    navegador = next((n for n in NAVEGADORES if os.path.exists(n)), None)
    if navegador is None:
        sys.exit("No se encontró Chrome ni Edge.")
    pdf_path = os.path.abspath(pdf_path)
    os.makedirs(os.path.dirname(pdf_path), exist_ok=True)
    fd, html_path = tempfile.mkstemp(suffix=".html", dir=os.path.dirname(pdf_path))
    with os.fdopen(fd, "w", encoding="utf-8") as f:
        f.write(html)
    try:
        subprocess.run([navegador, "--headless=new", "--disable-gpu", "--allow-file-access-from-files",
                        "--no-pdf-header-footer", f"--print-to-pdf={pdf_path}", "file:///" + html_path.replace("\\", "/")],
                       check=True, capture_output=True)
    finally:
        os.remove(html_path)
    print("PDF:", pdf_path)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    convertir(sys.argv[1], sys.argv[2])
