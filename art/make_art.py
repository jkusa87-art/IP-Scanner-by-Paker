"""Ikona, grafiki instalatora i animacja ze źródła art/ipscanner-frames.webp (4 klatki obok siebie, przezroczyste tło).
Wynik: IPScanner/ipscanner.png|ico, installer/*.bmp|ico, web/img/logo.png, art/ip-scanner-site.png i art/ip-scanner-anim.webp."""
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parent.parent
SRC = Image.open(ROOT / "art" / "ipscanner-frames.webp").convert("RGBA")
CUTS = [0, 700, 1346, 2020, SRC.width]   # granice klatek (px)
TOP, SIZE = 430, 1100                    # wspólne okno kadrowania

def frames():
    arr = np.array(SRC)
    out = []
    for i in range(4):
        cell = arr[:, CUTS[i]:CUTS[i + 1]]
        dark = (cell[..., 3] > 200) & (cell[..., :3].max(axis=2) < 70)   # ciemna obudowa routera = punkt odniesienia
        cx = CUTS[i] + int(np.where(dark)[1].mean())
        box = (cx - SIZE // 2, TOP, cx + SIZE // 2, TOP + SIZE)
        canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
        own = arr.copy()                       # zostawiamy tylko własną klatkę – bez fragmentów sąsiednich
        own[:, :CUTS[i], 3] = 0
        own[:, CUTS[i + 1]:, 3] = 0
        crop = Image.fromarray(own).crop((max(box[0], 0), box[1], min(box[2], SRC.width), min(box[3], SRC.height)))
        canvas.paste(crop, (max(0, -box[0]), 0))
        out.append(canvas)
    return out

def font(size, bold=False):
    base = "/usr/share/fonts/opentype/inter/Inter-%s.otf" % ("Bold" if bold else "Regular")
    for p in (base, "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else ""),
              "/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf" % ("Bold" if bold else "Regular")):
        if pathlib.Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()

def trim(im, pad=0):
    bb = im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    return im.crop(bb) if bb else im

BOX = None   # wspólny kadr dla wszystkich klatek (żeby animacja nie skakała)

def square(im, size):
    bb = BOX or im.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox()
    im = im.crop(bb)
    s = int(max(im.size) * 1.04)
    c = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    c.paste(im, ((s - im.width) // 2, (s - im.height) // 2))
    return c.resize((size, size), Image.LANCZOS)

def welcome(fr, size=(164, 314), bgtop=(52, 134, 242), bgbot=(14, 74, 178)):
    """Ekran powitalny 164x314 (układ jak w innych programach Pakera), rysowany 3x i zmniejszany do 164x314 (dokładnie ten rozmiar, NSIS nie skaluje obrazu) –
    przy skalowaniu ekranu Windows obraz jest wtedy ostry, a nie rozmyty."""
    K = 3
    W, H = 164 * K, 314 * K
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / (H - 1)
        d.line([(0, y), (W, y)], fill=tuple(int(bgtop[i] + (bgbot[i] - bgtop[i]) * t) for i in range(3)))
    ic = square(fr, 114 * K)
    im.paste(ic, ((W - 114 * K) // 2, 40 * K), ic)
    d = ImageDraw.Draw(im)
    def center(text, y, f, fill):
        d.text(((W - d.textlength(text, font=f)) / 2, y * K), text, font=f, fill=fill)
    center("IP Scanner", 182, font(17 * K, True), (255, 255, 255))
    center("by Paker", 207, font(12 * K), (225, 238, 255))
    d.line([(62 * K, 235 * K), (102 * K, 235 * K)], fill=(255, 255, 255), width=K)
    center("znajdzie", 249, font(12 * K), (235, 244, 255))
    center("wszystko w sieci", 266, font(12 * K), (235, 244, 255))
    return im.resize(size, Image.LANCZOS)

def main():
    global BOX
    fr = frames()
    bbs = [f.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox() for f in fr]
    BOX = (min(b[0] for b in bbs), min(b[1] for b in bbs), max(b[2] for b in bbs), max(b[3] for b in bbs))
    icon = square(fr[3], 512)
    icon.save(ROOT / "art" / "ipscanner-512.png")
    icon.save(ROOT / "IPScanner" / "ipscanner.png")
    icon.resize((256, 256), Image.LANCZOS).save(ROOT / "art" / "ip-scanner-site.png")
    icon.resize((256, 256), Image.LANCZOS).save(ROOT / "web" / "img" / "logo.png")
    sizes = [(s, s) for s in (16, 24, 32, 48, 64, 128, 256)]
    icon.save(ROOT / "IPScanner" / "ipscanner.ico", sizes=sizes)
    icon.save(ROOT / "installer" / "ipscanner.ico", sizes=sizes)
    for i, f in enumerate(fr):
        welcome(f).save(ROOT / "installer" / f"welcome-{i + 1}.bmp")
    # klatki animacji musza miec dokladnie 164x314 (NSD_SetImage nie skaluje); statyczny ekran koncowy 246x471 jak w Menedzerze – ostry przy skalowaniu
    welcome(fr[3], (246, 471)).save(ROOT / "installer" / "welcome.bmp")
    hd = Image.new("RGB", (300, 114), (255, 255, 255))
    h = icon.resize((108, 108), Image.LANCZOS)
    hd.paste(h, (300 - 108 - 6, 3), h)
    hd.save(ROOT / "installer" / "header.bmp")
    # animacja na stronę: tam i z powrotem
    seq = [square(f, 256) for f in fr]
    seq = seq + seq[2:0:-1]
    seq[0].save(ROOT / "art" / "ip-scanner-anim.webp", save_all=True, append_images=seq[1:], duration=[500, 450, 450, 900, 450, 450], loop=0, lossless=False, quality=85)

main()
