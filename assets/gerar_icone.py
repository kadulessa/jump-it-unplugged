"""Gera icon.png e icon.ico: o boneco da Jump IT saltando na frente de uma bateria com raio.
Uso: py assets/gerar_icone.py   (usa boneco.png; para refazer o recorte: --logo CAMINHO)"""
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

AQUI = os.path.dirname(os.path.abspath(__file__))
N = 1024


def recortar(logo):
    """O logo e branco sobre laranja: o canal azul separa o boneco do fundo."""
    azul = Image.open(logo).convert("RGB").getchannel("B")
    alfa = azul.point(lambda v: max(0, min(255, int((v - 110) * 255 / 110))))
    alfa = alfa.crop(alfa.point(lambda v: 255 if v > 128 else 0).getbbox())
    boneco = Image.new("RGBA", alfa.size, (255, 255, 255, 0))
    boneco.putalpha(alfa)
    boneco.save(os.path.join(AQUI, "boneco.png"))


def degrade(c1, c2):
    faixa = Image.linear_gradient("L").resize((N, N))
    return Image.composite(Image.new("RGB", (N, N), c2), Image.new("RGB", (N, N), c1), faixa).convert("RGBA")


def desenhar(simples=False):
    """simples=True: versao para tamanhos pequenos, sem brilho e com o boneco maior."""
    img = degrade((6, 40, 46), (3, 14, 24))
    corpo = (110, 270, 850, 754)
    polo = (850, 420, 922, 604)
    if not simples:
        brilho = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        ImageDraw.Draw(brilho).rounded_rectangle(corpo, 90, fill=(40, 255, 140, 170))
        img.alpha_composite(brilho.filter(ImageFilter.GaussianBlur(90)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(corpo, 90, fill=(5, 28, 34), outline=(120, 255, 180), width=30)
    d.rounded_rectangle(polo, 26, fill=(120, 255, 180))
    dentro = Image.new("L", (N, N), 0)
    ImageDraw.Draw(dentro).rounded_rectangle((corpo[0] + 52, corpo[1] + 52, corpo[2] - 52, corpo[3] - 52), 46, fill=255)
    img.paste(degrade((60, 235, 130), (0, 150, 110)), (0, 0), dentro)
    raio = [(600, 130), (330, 560), (490, 560), (400, 900), (720, 440), (545, 440), (660, 130)]
    camada = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    ImageDraw.Draw(camada).polygon(raio, fill=(255, 214, 40, 255))
    if not simples:
        img.alpha_composite(camada.filter(ImageFilter.GaussianBlur(36)))
    img.alpha_composite(camada)
    b = Image.open(os.path.join(AQUI, "boneco.png"))
    alt = 880 if simples else 800
    b = b.resize((int(b.width * alt / b.height), alt), Image.LANCZOS)
    if b.width > 940:
        b = b.resize((940, int(b.height * 940 / b.width)), Image.LANCZOS)
    pos = ((N - b.width) // 2, (N - b.height) // 2)
    mascara = Image.new("L", (N, N), 0)
    mascara.paste(b.getchannel("A"), pos)
    contorno = mascara.filter(ImageFilter.GaussianBlur(14)).point(lambda v: min(255, v * 4))
    sombra = Image.new("RGBA", (N, N), (2, 18, 26, 0))
    sombra.putalpha(contorno.point(lambda v: int(v * 0.85)))
    img.alpha_composite(sombra)
    img.alpha_composite(b, pos)
    cantos = Image.new("L", (N, N), 0)
    ImageDraw.Draw(cantos).rounded_rectangle((0, 0, N - 1, N - 1), 210, fill=255)
    img.putalpha(ImageChops.multiply(img.getchannel("A"), cantos))
    return img


if __name__ == "__main__":
    if "--logo" in sys.argv:
        recortar(sys.argv[sys.argv.index("--logo") + 1])
    grande, pequeno = desenhar(), desenhar(True)
    grande.resize((512, 512), Image.LANCZOS).save(os.path.join(AQUI, "icon.png"))
    tamanhos = [256, 128, 64, 48, 32, 24, 20, 16]
    quadros = [(grande if t >= 64 else pequeno).resize((t, t), Image.LANCZOS) for t in tamanhos]
    quadros[0].save(os.path.join(AQUI, "icon.ico"), sizes=[(t, t) for t in tamanhos], append_images=quadros[1:])
