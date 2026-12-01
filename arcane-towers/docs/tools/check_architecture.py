# ============================================================
# Скрипт: check_architecture.py
# Відповідальність: перевіряє, що кожен .cs у Assets/_Game/Scripts і кожен тип (class/struct/enum/interface), оголошений
#   у ньому, задокументовано в таблиці «## Класи» файлу docs/ARCHITECTURE.md; друкує пропуски і їх кількість (E7-T1).
# Хто викликає: вручну з кореня репо — `python docs/tools/check_architecture.py`; код повернення 1, якщо є пропуски.
# Правило: файл задокументовано, якщо його ім'я є в колонці «Клас» (`Ім'я`) або `Ім'я.cs` — у колонці «Файл»;
#   тип — якщо `Тип` є в колонці «Клас». Порожній рядок усередині таблиці теж помилка (Markdown рве таблицю).
# ============================================================
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCRIPTS = os.path.join(ROOT, "Assets", "_Game", "Scripts")
DOC = os.path.join(ROOT, "docs", "ARCHITECTURE.md")
TYPE_RE = re.compile(r"^\s*(?:public|internal)?\s*(?:static\s+|abstract\s+|sealed\s+|readonly\s+|partial\s+)*"
                     r"(?:class|struct|enum|interface)\s+([A-Za-z_][A-Za-z0-9_]*)", re.M)
NAME_RE = re.compile(r"`([A-Za-z_][A-Za-z0-9_]*)`")


def class_table():
    """Повертає (імена з колонки «Клас», текст колонки «Файл», номери порожніх рядків усередині таблиці)."""
    lines = io.open(DOC, encoding="utf-8").read().split("\n")
    start = lines.index("## Класи")
    end = next(i for i in range(start + 1, len(lines)) if lines[i].startswith("## "))
    rows = [i for i in range(start, end) if lines[i].startswith("|")]
    blanks = [i + 1 for i in range(rows[0], rows[-1]) if not lines[i].startswith("|")]
    names, files = set(), []
    for i in rows[2:]:                                   # пропустити заголовок і |---|
        cells = lines[i].split("|")
        names.update(NAME_RE.findall(cells[1]))
        files.append(cells[2])
    return names, " ".join(files), blanks


def main():
    sys.stdout.reconfigure(encoding="utf-8")            # консоль Windows за замовчуванням cp1252 — кирилиця падала б
    names, files, blanks = class_table()
    missing, total_files, total_types = [], 0, 0
    for folder, _, items in os.walk(SCRIPTS):
        for item in sorted(items):
            if not item.endswith(".cs"):
                continue
            total_files += 1
            rel = os.path.relpath(os.path.join(folder, item), ROOT).replace("\\", "/")
            base = item[:-3]
            if base not in names and item not in files:
                missing.append("файл  " + rel)
            source = io.open(os.path.join(folder, item), encoding="utf-8-sig").read()
            for t in TYPE_RE.findall(source):
                total_types += 1
                if t not in names:
                    missing.append("тип   " + t + "  (" + rel + ")")
    for b in blanks:
        missing.append("порожній рядок усередині таблиці «Класи»: ARCHITECTURE.md:" + str(b))
    for m in missing:
        print("MISSING " + m)
    print("Файлів: %d, типів: %d, пропусків: %d" % (total_files, total_types, len(missing)))
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
