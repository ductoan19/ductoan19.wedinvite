"""
Seed sample wishes into the wedding DB.

Local (Windows):
    .venv\\Scripts\\python seed.py

In the Docker container:
    docker compose exec web python seed.py
"""
import random
import sqlite3
from datetime import datetime, timedelta
from pathlib import Path

DB_PATH = Path(__file__).parent / "data" / "wedding.db"

WISHES = [
    # === Vietnamese — family & close friends ===
    ("Anh Minh",       "Chúc Toàn và Ngân trăm năm hạnh phúc, đầu bạc răng long! ❤️"),
    ("Linh Chi",       "Xúc động quá! 🥹 Hai bạn đẹp đôi vô cùng, chúc mãi yêu thương nhau nha!"),
    ("Hùng Phan",      "Cuối cùng cũng đến ngày này, congrats anh em! Chuẩn bị đãi tiệc rồi nha 😄"),
    ("Mai Anh",        "Chúc đôi vợ chồng son nhanh chóng có tin vui 👶✨"),
    ("Thầy Tuấn",      "Chúc các em xây dựng gia đình hạnh phúc, viên mãn. Thầy rất tự hào."),
    ("Bảo Trân",       "Toàn đẹp trai, Ngân xinh quá trời — đẹp đôi cực kỳ 💕"),
    ("Hà My",          "Sống chung không dễ đâu nha 😜 nhưng có nhau là vui rồi! Chúc hai bạn!"),
    ("Quốc Anh",       "Chúc mừng đám cưới! Anh em mình lại có dịp tụ tập rồi 🍻"),
    ("Diệu Linh",      "Hai bạn cute quá trời 🥰 chúc luôn mãi như ngày đầu nhé!"),
    ("Đức Mạnh",       "Hạnh phúc mãi mãi nha anh chị! Em yêu hai người lắm ❤️"),
    ("Hồng Nhung",     "Đến ngày cưới chắc khóc mất 😭 Chúc Toàn & Ngân hạnh phúc viên mãn!"),
    ("Văn Khoa",       "Chúc mừng người anh em! Cuối cùng cũng cưới vợ rồi 😆 mừng cực!"),
    ("Phương Thảo",    "Yêu hai bạn lắm 💖 Mong mọi điều tốt đẹp đến với gia đình nhỏ của hai bạn!"),
    ("Tuấn Kiệt",      "Có gì cứ rủ anh em đi nhậu nhé! Chúc hai bạn trăm năm hạnh phúc 🍻"),
    ("Cô Hoa (hàng xóm)", "Bác chúc hai cháu xây dựng tổ ấm thật hạnh phúc, sớm cho bác bế cháu nha 😄"),
    ("Khánh Vy",       "Chúc anh chị mỗi ngày đều tràn ngập tiếng cười 🌸"),
    ("Trung Đức",      "Toàn ơi nhớ chăm vợ kỹ vào nhé! Chúc mừng cậu! 🎉"),
    ("Ngọc Hân",       "Ngân ơi xinh quá! Chúc hai bạn hạnh phúc mãi nha 💐"),
    ("Sơn Tùng",       "Chúc mừng hai bạn! Mong sớm được dự đầy tháng baby nữa hihi 👶"),
    ("Chị Hằng",       "Em Ngân hồi bé chị bế trên tay, giờ đã làm cô dâu rồi 🥹 Chúc em hạnh phúc!"),
    ("Bác Tâm",        "Bác chúc hai cháu xây dựng gia đình hạnh phúc, hoà thuận, con cháu đầy đàn 🏡"),
    ("Long Vũ",        "Hai đứa cưới rồi tao ế một mình đây 😢 nhưng vui cho tụi mày! Chúc mừng!"),

    # === English — foreign friends / colleagues ===
    ("Nam Phong",      "Wishing you a lifetime of love, laughter, and adventures together!"),
    ("Sarah J.",       "Toan and Ngan — wishing you both a beautiful life together! Cannot wait to celebrate 🥂"),
    ("Marcus (London)","Massive congrats mate! Sad I can't make it to Vietnam but I'll raise a pint for you. 🍻"),
    ("Yuki & Kenji",   "おめでとう! From Tokyo with all our love — wishing you endless happiness 🌸"),
    ("Emma O'Brien",   "Such happy news! Wishing you both a marriage as warm and joyful as you are 💕"),
    ("Daniel R.",      "Congratulations, brother! May your life together be filled with love and good food 🍜"),
    ("Hans Müller",    "Herzlichen Glückwunsch! Wishing the bride and groom every happiness from Munich 🇩🇪"),
    ("Sophie L.",      "Felicitations! So happy for you two — bon voyage on this beautiful new chapter ✨"),
    ("Alex Chen",      "Knew this day would come! Congrats Toan — Ngan, you got yourself a great guy 🎉"),
    ("Priya & Rohan",  "Wishing you joy beyond measure and love that grows deeper every year 🪔💖"),
    ("Liam (NZ)",      "All the best from down under, you legends! Have an absolute cracker of a wedding 🥳"),
    ("María & Pablo",  "¡Felicidades! May your home always be filled with laughter, love, and great food 🌹"),
    ("Team @ Nallian", "Congrats from the whole team! 🎊 We expect wedding photos in the next standup 📸"),
    ("Tom Anderson",   "Big day finally here! So proud of you, mate. Wishing you both the absolute best 🥂"),
]


def seed():
    if not DB_PATH.exists():
        raise SystemExit(f"DB not found at {DB_PATH}. Boot the app once so init_db() creates it.")

    conn = sqlite3.connect(DB_PATH)
    conn.row_factory = sqlite3.Row

    existing = conn.execute("SELECT COUNT(*) AS c FROM wishes").fetchone()["c"]
    if existing > 0:
        print(f"Already {existing} wishes in DB — skipping seed. Delete them first if you want to reseed.")
        conn.close()
        return

    now = datetime.now()
    # Spread timestamps across the last 14 days, oldest first
    rows = []
    for i, (name, msg) in enumerate(WISHES):
        offset_days = 14 - (i * 14 / len(WISHES))
        offset_jitter = random.uniform(-0.3, 0.3)
        ts = now - timedelta(days=offset_days + offset_jitter, hours=random.randint(0, 23))
        rows.append((name, msg, ts.isoformat(timespec="seconds")))

    conn.executemany(
        "INSERT INTO wishes (name, message, created_at) VALUES (?, ?, ?)",
        rows,
    )
    conn.commit()
    conn.close()
    print(f"Seeded {len(rows)} wishes ✨")


if __name__ == "__main__":
    seed()
