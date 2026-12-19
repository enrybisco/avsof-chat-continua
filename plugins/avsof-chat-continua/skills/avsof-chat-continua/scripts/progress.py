"""Local progress for the current conversation. Apply small, explicit changes."""
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from uuid import UUID, uuid4


MODELLO = Path(__file__).resolve().parents[1] / "assets" / "list.html"
STATI = ("pending", "active", "done", "blocked")
INIZIO = '<script type="application/json" id="avsof-steps">'
STORIA = '<script type="application/json" id="avsof-history">'


def dati(html):
    if html.count(INIZIO) != 1:
        raise ValueError("Unrecognized view format")
    return json.loads(html.split(INIZIO, 1)[1].split("</script>", 1)[0])


def update(prima, modifiche, checklist=None):
    righe = {r["id"]: dict(r) for r in prima}
    for m in modifiche:
        chiave = m["id"]
        if not re.fullmatch(r"[a-z0-9-]{1,48}", chiave):
            raise ValueError("Invalid step ID")
        r = righe.setdefault(chiave, {"id": chiave})
        title = " ".join(m.get("title", r.get("title", "")).split())
        if not 1 <= len(title.split()) <= 10 or len(title) > 120:
            raise ValueError("Use 1 to 10 words per title")
        if title != r.get("title", title):
            raise ValueError("Keep the title and ID. Update the status only")
        status = m.get("status", "pending")
        evidence = m.get("evidence", "").strip()
        if "item" in m:
            if checklist is None or not m["item"].strip():
                raise ValueError("Provide a Markdown checklist and an exact item")
            presenti = [x.group(1) for linea in checklist.splitlines()
                        if (x := re.fullmatch(r"\s*[-*] \[([ xX])\]\s+(.+?)\s*", linea))
                        and x.group(2) == m["item"]]
            if len(presenti) != 1:
                raise ValueError("Checklist item missing or ambiguous")
            status = "done" if presenti[0].lower() == "x" else "pending"
            evidence = evidence or "Status read from the project checklist."
        if status not in STATI or len(evidence) > 300:
            raise ValueError("Invalid status or detail")
        if status == "done" and not evidence:
            raise ValueError("Completion requires evidence")
        if r.get("status") == "done" and status != "done" and not evidence:
            raise ValueError("Explain why you reopened this step")
        if any(a["id"] != chiave and a.get("title") == title for a in righe.values()):
            raise ValueError("This title already exists under another ID")
        r.update(title=title, status=status, evidence=evidence)
    if sum(r["status"] == "active" for r in righe.values()) > 1:
        raise ValueError("Only one active step is allowed")
    return list(righe.values())


def esegui(directory, action, checklist=None, chat_title=None):
    radice = Path(os.environ.get("CODEX_HOME") or Path.home() / ".codex").resolve() / "visualizations"
    base = Path(directory).resolve(strict=True)
    chat = str(UUID(os.environ["CODEX_THREAD_ID"]))
    if not re.fullmatch(r"\d{4}/\d{2}/\d{2}/" + chat, base.relative_to(radice).as_posix()):
        raise ValueError("Use only the visualization directory of the current thread")
    file = base / "chat-continua.html"
    if file.is_symlink():
        raise ValueError("Symlinks are not supported")
    originale = file.read_bytes() if file.exists() else None
    html = originale.decode("utf8") if originale is not None else ""
    vecchie = dati(html) if originale is not None else []
    if action == "read":
        print(json.dumps(vecchie, ensure_ascii=False))
        return
    if action == "live":
        if os.name != "nt" or not vecchie or not checklist or not checklist.strip():
            raise ValueError("Windows, an existing list and an exact chat title are required")
        exe = Path(__file__).with_name("AvsofChat.exe")
        if exe.is_symlink() or not exe.is_file():
            raise ValueError("Build the local Windows component first")
        env = dict(os.environ, AVSOF_CHAT_TITLE=checklist, AVSOF_VIEW=str(file),
                   AVSOF_LANGUAGE="en")
        p = subprocess.Popen([str(exe)], env=env, cwd=exe.parent, stdin=subprocess.DEVNULL,
                             stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print("Launch requested", p.pid)
        return
    if action != "update":
        raise ValueError("Use read, update or live")
    testo = None
    if checklist:
        p = Path(checklist)
        if p.suffix.lower() != ".md" or not p.is_file():
            raise ValueError("Specify a Markdown file")
        testo = p.read_text(encoding="utf-8-sig")
    nuove = update(vecchie, json.loads(sys.stdin.buffer.read().decode("utf-8-sig")), testo)
    payload = json.dumps(nuove, ensure_ascii=False).replace("<", r"\u003c")
    modello = MODELLO.read_text(encoding="utf8")
    vista = modello.replace(INIZIO + "[]</script>", INIZIO + payload + "</script>")
    # Only the observed statuses are stored for earlier steps.
    storia = json.loads(html.split(STORIA, 1)[1].split("</script>", 1)[0]) if STORIA in html else []
    stati = [r["status"] for r in vecchie]
    if "active" in stati and stati != [r["status"] for r in nuove] and storia[-1:] != [stati]:
        storia.append(stati)
    if any(s not in STATI for tappa in storia for s in tappa):
        raise ValueError("Invalid history")
    vista = vista.replace(STORIA + "[]</script>", STORIA + json.dumps(storia) + "</script>")
    if dati(vista) != nuove or len(vista.encode()) >= 1000000:
        raise ValueError("Invalid or oversized view")
    tmp = file.with_name(f".{uuid4()}.tmp")
    try:
        tmp.write_bytes(vista.encode())
        if (file.read_bytes() if file.exists() else None) != originale:
            raise RuntimeError("View changed. Read again before updating")
        tmp.replace(file)
    finally:
        tmp.unlink(missing_ok=True)
    print(file.as_posix(), len(nuove), "steps,", sum(r["status"] == "done" for r in nuove), "completed")
    if chat_title and os.name == "nt" and any(v["status"] == "active" for v in nuove):
        esegui(directory, "live", chat_title)


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser()
    parser.add_argument("directory")
    parser.add_argument("action", choices=["update", "read", "live"])
    parser.add_argument("checklist", nargs="?")
    parser.add_argument("--chat-title")
    esegui(**vars(parser.parse_args()))
