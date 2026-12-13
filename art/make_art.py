"""Generuje ikonę, logo i grafiki instalatora IP Scanner by Paker (SVG → PNG przez Chromium, potem ICO/BMP)."""
import math, sys, pathlib, io
from playwright.sync_api import sync_playwright
from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parent.parent

def radar_svg(angle=-50, size=512, nodes=True):
    cx = cy = 256
    # klin „skanowania”: od kąta angle, szerokość 70°
    def pt(a, r):
        return (cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a)))
    a0, a1 = angle, angle + 70
    x0, y0 = pt(a0, 206); x1, y1 = pt(a1, 206)
    wedge = f"M{cx},{cy} L{x0:.1f},{y0:.1f} A206,206 0 0 1 {x1:.1f},{y1:.1f} Z"
    # gradient klina wzdłuż krawędzi prowadzącej
    gx0, gy0 = pt(a1, 206); gx1, gy1 = pt(a0, 206)
    dots = ""
    if nodes:
        for (a, r, c, rr) in [(angle + 52, 150, "#ffffff", 13), (angle + 25, 92, "#ffffff", 10), (angle + 100, 120, "#ffffff", 11), (angle + 160, 170, "#ffd166", 12), (angle + 215, 100, "#ffffff", 9)]:
            x, y = pt(a, r)
            dots += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{rr+8}" fill="{c}" opacity=".18"/><circle cx="{x:.1f}" cy="{y:.1f}" r="{rr}" fill="{c}"/>'
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="{size}" height="{size}">
<defs>
 <radialGradient id="disc" cx="38%" cy="30%" r="85%"><stop offset="0" stop-color="#58b6ff"/><stop offset=".55" stop-color="#1a6ee8"/><stop offset="1" stop-color="#0a3a96"/></radialGradient>
 <linearGradient id="sweep" gradientUnits="userSpaceOnUse" x1="{gx0:.1f}" y1="{gy0:.1f}" x2="{gx1:.1f}" y2="{gy1:.1f}"><stop offset="0" stop-color="#bff3ff" stop-opacity=".95"/><stop offset="1" stop-color="#bff3ff" stop-opacity="0"/></linearGradient>
 <linearGradient id="rim" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#d4ecff"/><stop offset="1" stop-color="#1c5fcf"/></linearGradient>
 <linearGradient id="gloss" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".55"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
 <filter id="sh" x="-20%" y="-20%" width="140%" height="150%"><feDropShadow dx="0" dy="10" stdDeviation="10" flood-color="#06214f" flood-opacity=".45"/></filter>
 <clipPath id="clip"><circle cx="256" cy="256" r="206"/></clipPath>
</defs>
<g filter="url(#sh)">
 <circle cx="256" cy="256" r="224" fill="url(#rim)"/>
 <circle cx="256" cy="256" r="212" fill="url(#disc)"/>
</g>
<g clip-path="url(#clip)">
 <path d="{wedge}" fill="url(#sweep)"/>
 <g fill="none" stroke="#fff" stroke-opacity=".38" stroke-width="5">
  <circle cx="256" cy="256" r="72"/><circle cx="256" cy="256" r="138"/><circle cx="256" cy="256" r="200"/>
  <path d="M256 50V462M50 256H462" stroke-opacity=".22"/>
 </g>
 <path d="M{cx},{cy} L{x1:.1f},{y1:.1f}" stroke="#eaffff" stroke-width="6" stroke-linecap="round" opacity=".95"/>
 {dots}
 <ellipse cx="226" cy="122" rx="150" ry="74" fill="url(#gloss)"/>
</g>
<circle cx="256" cy="256" r="12" fill="#fff"/>
</svg>'''

def render(pw_page, svg, w, h, bg=None):
    html = f'<html><body style="margin:0;background:{bg or "transparent"}">{svg}</body></html>'
    pw_page.set_viewport_size({"width": w, "height": h})
    pw_page.set_content(html)
    return Image.open(io.BytesIO(pw_page.screenshot(omit_background=bg is None, clip={"x":0,"y":0,"width":w,"height":h}))).convert("RGBA")

def font(size, bold=False):
    for p in (["/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"] if bold else ["/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"]) + \
             ["/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf" if bold else "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"]:
        if pathlib.Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()

def welcome(icon, bgtop=(26,110,232), bgbot=(8,52,140)):
    W, H = 164, 314
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / (H - 1)
        d.line([(0, y), (W, y)], fill=tuple(int(bgtop[i] + (bgbot[i] - bgtop[i]) * t) for i in range(3)))
    ic = icon.resize((92, 92), Image.LANCZOS)
    im.paste(ic, ((W - 92) // 2, 40), ic)
    d = ImageDraw.Draw(im)
    def center(text, y, f, fill):
        w = d.textlength(text, font=f)
        d.text(((W - w) / 2, y), text, font=f, fill=fill)
    center("IP Scanner", 152, font(17, True), (255, 255, 255))
    center("by Paker", 177, font(12), (225, 238, 255))
    d.line([(62, 212), (102, 212)], fill=(255, 255, 255), width=1)
    center("znajdzie", 232, font(12), (235, 244, 255))
    center("wszystko w sieci", 250, font(12), (235, 244, 255))
    return im

def main():
    with sync_playwright() as p:
        b = p.chromium.launch()
        page = b.new_page()
        base = render(page, radar_svg(-50), 512, 512)
        base.save(ROOT / "art" / "ipscanner-512.png")
        base.save(ROOT / "IPScanner" / "ipscanner.png")
        sizes = [16, 24, 32, 48, 64, 128, 256]
        base.save(ROOT / "IPScanner" / "ipscanner.ico", sizes=[(s, s) for s in sizes])
        base.save(ROOT / "installer" / "ipscanner.ico", sizes=[(s, s) for s in sizes])
        (ROOT / "art" / "ipscanner.svg").write_text(radar_svg(-50), encoding="utf-8")
        (ROOT / "web" / "img" / "logo.svg").write_text(radar_svg(-50), encoding="utf-8")
        # animowany ekran powitalny instalatora: 6 klatek, klin skanera obraca się
        for i in range(6):
            ic = render(page, radar_svg(-50 + i * 60, 256), 256, 256)
            welcome(ic).save(ROOT / "installer" / f"welcome-{i+1}.bmp")
        welcome(base).save(ROOT / "installer" / "welcome.bmp")
        # nagłówek instalatora (biały, ikona po prawej)
        hd = Image.new("RGB", (300, 114), (255, 255, 255))
        ic = base.resize((92, 92), Image.LANCZOS)
        hd.paste(ic, (300 - 92 - 12, 11), ic)
        hd.save(ROOT / "installer" / "header.bmp")
        # podgląd do kontroli
        bg = Image.new("RGBA", (512, 512), (200, 200, 200, 255)); bg.alpha_composite(base); bg.save("/tmp/ip_icon_preview.png")
        b.close()

main()
