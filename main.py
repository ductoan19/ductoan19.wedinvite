import os
import sqlite3
import csv
import io
from contextlib import contextmanager
from datetime import datetime
from pathlib import Path
from typing import Literal

from fastapi import FastAPI, HTTPException, Query
from fastapi.responses import StreamingResponse
from fastapi.staticfiles import StaticFiles
from pydantic import BaseModel, Field

BASE = Path(__file__).parent
DATA = BASE / "data"
DATA.mkdir(exist_ok=True)
DB_PATH = DATA / "wedding.db"

ADMIN_KEY = os.environ.get("ADMIN_KEY", "change-me")
print(f"[startup] ADMIN_KEY = {ADMIN_KEY}", flush=True)

app = FastAPI(title="Wedding Invitation")


@contextmanager
def db():
    conn = sqlite3.connect(DB_PATH)
    conn.row_factory = sqlite3.Row
    try:
        yield conn
        conn.commit()
    finally:
        conn.close()


def init_db():
    with db() as conn:
        conn.executescript("""
        CREATE TABLE IF NOT EXISTS rsvp (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            attending TEXT NOT NULL,
            guests INTEGER NOT NULL DEFAULT 1,
            note TEXT,
            created_at TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS wishes (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            message TEXT NOT NULL,
            created_at TEXT NOT NULL
        );
        """)


init_db()


class RSVPIn(BaseModel):
    name: str = Field(min_length=1, max_length=80)
    attending: Literal["yes", "no", "tentative"]
    guests: int = Field(ge=0, le=10, default=1)
    note: str = Field(default="", max_length=300)
    # honeypot — bots fill it, humans don't see it
    website: str = Field(default="", max_length=0)


class WishIn(BaseModel):
    name: str = Field(min_length=1, max_length=80)
    message: str = Field(min_length=1, max_length=500)
    website: str = Field(default="", max_length=0)


@app.post("/api/rsvp")
def create_rsvp(r: RSVPIn):
    with db() as conn:
        conn.execute(
            "INSERT INTO rsvp (name, attending, guests, note, created_at) VALUES (?, ?, ?, ?, ?)",
            (r.name.strip(), r.attending, r.guests, r.note.strip(), datetime.now().isoformat(timespec="seconds")),
        )
    return {"ok": True}


@app.post("/api/wish")
def create_wish(w: WishIn):
    with db() as conn:
        conn.execute(
            "INSERT INTO wishes (name, message, created_at) VALUES (?, ?, ?)",
            (w.name.strip(), w.message.strip(), datetime.now().isoformat(timespec="seconds")),
        )
    return {"ok": True}


@app.get("/api/wishes")
def list_wishes(limit: int = Query(50, ge=1, le=200)):
    with db() as conn:
        rows = conn.execute(
            "SELECT name, message, created_at FROM wishes ORDER BY id DESC LIMIT ?",
            (limit,),
        ).fetchall()
    return [dict(r) for r in rows]


@app.get("/api/wishes/count")
def wishes_count():
    with db() as conn:
        c = conn.execute("SELECT COUNT(*) AS c FROM wishes").fetchone()["c"]
    return {"count": c}


def _csv_response(rows, columns, filename):
    buf = io.StringIO()
    buf.write("﻿")  # BOM so Excel opens UTF-8 correctly
    w = csv.writer(buf)
    w.writerow(columns)
    for row in rows:
        w.writerow([row[c] for c in columns])
    buf.seek(0)
    return StreamingResponse(
        iter([buf.getvalue()]),
        media_type="text/csv; charset=utf-8",
        headers={"Content-Disposition": f'attachment; filename="{filename}"'},
    )


@app.get("/api/admin/rsvp.csv")
def export_rsvp(key: str):
    if key != ADMIN_KEY:
        raise HTTPException(403, "forbidden")
    with db() as conn:
        rows = conn.execute(
            "SELECT name, attending, guests, note, created_at FROM rsvp ORDER BY id"
        ).fetchall()
    return _csv_response(rows, ["name", "attending", "guests", "note", "created_at"], "rsvp.csv")


@app.get("/api/admin/wishes.csv")
def export_wishes(key: str):
    if key != ADMIN_KEY:
        raise HTTPException(403, "forbidden")
    with db() as conn:
        rows = conn.execute(
            "SELECT name, message, created_at FROM wishes ORDER BY id"
        ).fetchall()
    return _csv_response(rows, ["name", "message", "created_at"], "wishes.csv")


@app.get("/api/admin/stats")
def stats(key: str):
    if key != ADMIN_KEY:
        raise HTTPException(403, "forbidden")
    with db() as conn:
        agg = conn.execute("""
            SELECT
                SUM(CASE WHEN attending='yes' THEN 1 ELSE 0 END) AS yes_count,
                SUM(CASE WHEN attending='no' THEN 1 ELSE 0 END) AS no_count,
                SUM(CASE WHEN attending='tentative' THEN 1 ELSE 0 END) AS tentative_count,
                COALESCE(SUM(CASE WHEN attending='yes' THEN guests ELSE 0 END), 0) AS expected_guests,
                COUNT(*) AS total_rsvp
            FROM rsvp
        """).fetchone()
        wishes_count = conn.execute("SELECT COUNT(*) AS c FROM wishes").fetchone()["c"]
    return {**dict(agg), "wishes_count": wishes_count}


app.mount("/", StaticFiles(directory=str(BASE / "static"), html=True), name="static")
