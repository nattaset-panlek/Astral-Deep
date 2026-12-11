"""The finished album (what the PDF holds) as one image per page: final/page_01.png ... Run after build.ps1:
python Docs/Showcase/deck/export_final.py
"""
import glob
import os
import re
import shutil

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "final")

shutil.rmtree(OUT, ignore_errors=True)
os.makedirs(OUT)
pages = sorted(glob.glob(os.path.join(HERE, "preview", "AstralDeep_Concept", "slide*.png")),
               key=lambda f: int(re.findall(r"\d+", os.path.basename(f))[-1]))
for i, f in enumerate(pages, 1):
    shutil.copy(f, os.path.join(OUT, f"page_{i:02d}.png"))
print(len(pages), "pages ->", OUT)
