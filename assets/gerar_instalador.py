"""Gera as imagens do assistente de instalacao: lateral (boas-vindas/fim) e canto (demais paginas).
Uso: py assets/gerar_instalador.py"""
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

AQUI = os.path.dirname(os.path.abspath(__file__))
icone = Image.open(os.path.join(AQUI, "icon.png")).convert("RGBA")
L, A = 164 * 4, 314 * 4


def fonte(nome, tam):
    return ImageFont.truetype(os.path.join(os.environ["WINDIR"], "Fonts", nome), tam)


faixa = Image.linear_gradient("L").resize((L, A))
img = Image.composite(Image.new("RGB", (L, A), (3, 14, 24)), Image.new("RGB", (L, A), (8, 62, 58)), faixa).convert("RGBA")
brilho = Image.new("RGBA", (L, A), (0, 0, 0, 0))
ImageDraw.Draw(brilho).ellipse((60, 260, L - 60, 260 + L - 120), fill=(40, 255, 140, 90))
img.alpha_composite(brilho.filter(ImageFilter.GaussianBlur(110)))
raio = [(600, 130), (330, 560), (490, 560), (400, 900), (720, 440), (545, 440), (660, 130)]
fundo = Image.new("RGBA", (L, A), (0, 0, 0, 0))
ImageDraw.Draw(fundo).polygon([(x * 1.5 - 460, y * 1.5 + 30) for x, y in raio], fill=(120, 255, 180, 22))
img.alpha_composite(fundo)
img.alpha_composite(icone.resize((400, 400), Image.LANCZOS), ((L - 400) // 2, 300))
d = ImageDraw.Draw(img)
d.text((L // 2, 800), "Jump IT", font=fonte("segoeuib.ttf", 92), fill="white", anchor="mm")
d.text((L // 2, 895), "Unplugged", font=fonte("segoeuil.ttf", 84), fill=(120, 255, 180), anchor="mm")
d.text((L // 2, A - 70), "jumpit.com.br", font=fonte("segoeui.ttf", 44), fill=(170, 200, 200), anchor="mm")
for i, pct in enumerate((100, 150, 200)):
    img.convert("RGB").resize((164 * pct // 100, 314 * pct // 100), Image.LANCZOS).save(os.path.join(AQUI, f"instalador_lateral_{pct}.bmp"))
    t = 58 * pct // 100
    canto = Image.new("RGBA", (t, t), (255, 255, 255, 0))
    canto.alpha_composite(icone.resize((t, t), Image.LANCZOS))
    canto.save(os.path.join(AQUI, f"instalador_canto_{pct}.png"))