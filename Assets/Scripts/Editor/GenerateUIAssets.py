import os
import math
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUTPUT_DIR = r"c:\Users\BRUNO\Desktop\Jogo\Assets\Textures\UI"
os.makedirs(OUTPUT_DIR, exist_ok=True)

# Cores da Paleta Sci-Fi Neon (Fiel à Imagem 2)
CYAN_NEON    = (0, 245, 255, 255)
CYAN_BRIGHT  = (120, 255, 255, 255)
CYAN_DIM     = (0, 180, 220, 180)
CYAN_GLOW    = (0, 220, 255, 80)
GOLD_NEON    = (255, 230, 0, 255)
GOLD_BRIGHT  = (255, 245, 120, 255)
GOLD_DIM     = (220, 180, 0, 180)
GOLD_GLOW    = (255, 210, 0, 80)
LIME_NEON    = (120, 255, 50, 255)
DARK_BG      = (4, 20, 38, 220)
DARK_HOVER   = (8, 32, 60, 240)

def draw_chamfer_rect(draw, bbox, chamfer, fill=None, outline=None, width=1):
    x0, y0, x1, y1 = bbox
    c = chamfer
    # 8 pontos chanfrados
    pts = [
        (x0 + c, y0),
        (x1 - c, y0),
        (x1, y0 + c),
        (x1, y1 - c),
        (x1 - c, y1),
        (x0 + c, y1),
        (x0, y1 - c),
        (x0, y0 + c),
    ]
    if fill:
        draw.polygon(pts, fill=fill)
    if outline:
        draw.line(pts + [pts[0]], fill=outline, width=width)

def get_font(size, bold=True):
    # Procura fontes disponíveis no Windows
    font_paths = [
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\consola.ttf",
    ]
    for p in font_paths:
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except:
                pass
    return ImageFont.load_default()

# ─────────────────────────────────────────────────────────────────────────────
# 1. GERAÇÃO DO HUD COCKPIT FRAME (1920 x 1080)
# ─────────────────────────────────────────────────────────────────────────────
def generate_hud_frame():
    w, h = 1920, 1080
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    # 1.1 Grade sutil de radar em perspectiva (topo e base)
    # Linhas de grade do topo
    grid_color = (0, 220, 255, 28)
    for x in range(120, w - 120, 48):
        draw.line([(x, 50), (x, 150)], fill=grid_color, width=1)
    for y in range(50, 150, 24):
        draw.line([(100, y), (w - 100, y)], fill=grid_color, width=1)

    # Linhas de grade da base
    for x in range(120, w - 120, 48):
        draw.line([(x, h - 140), (x, h - 50)], fill=grid_color, width=1)
    for y in range(h - 140, h - 50, 24):
        draw.line([(100, y), (w - 100, y)], fill=grid_color, width=1)

    # 1.2 Moldura principal com cantos chanfrados (margem 60px)
    m = 58
    c = 80 # chanfro
    # Linha principal externa ciano
    pts_outer = [
        (m + c, m), (w - m - c, m),
        (w - m, m + c), (w - m, h - m - c),
        (w - m - c, h - m), (m + c, h - m),
        (m, h - m - c), (m, m + c)
    ]
    draw.line(pts_outer + [pts_outer[0]], fill=(0, 240, 255, 230), width=3)

    # Linha interna fina com leve recuo
    m_in = m + 8
    c_in = c - 6
    pts_inner = [
        (m_in + c_in, m_in), (w - m_in - c_in, m_in),
        (w - m_in, m_in + c_in), (w - m_in, h - m_in - c_in),
        (w - m_in - c_in, h - m_in), (m_in + c_in, h - m_in),
        (m_in, h - m_in - c_in), (m_in, m_in + c_in)
    ]
    draw.line(pts_inner + [pts_inner[0]], fill=(0, 180, 220, 70), width=1)

    # 1.3 Badge "START GAME" no centro do topo (Trapézio Sci-Fi)
    bw, bh = 280, 42
    bx0, by0 = (w - bw) // 2, m
    trap_pts = [
        (bx0, by0),
        (bx0 + bw, by0),
        (bx0 + bw - 22, by0 + bh),
        (bx0 + 22, by0 + bh)
    ]
    draw.polygon(trap_pts, fill=(4, 18, 36, 230))
    draw.line(trap_pts + [trap_pts[0]], fill=(0, 245, 255, 255), width=2)
    # Linha interna de detalhe
    draw.line([(bx0 + 30, by0 + bh - 6), (bx0 + bw - 30, by0 + bh - 6)], fill=(0, 200, 240, 140), width=1)

    # Texto START GAME
    f_start = get_font(18, bold=True)
    draw.text((w // 2, by0 + bh // 2 - 1), "START GAME", font=f_start, fill=(0, 245, 255, 255), anchor="mm")

    # 1.4 Canto superior esquerdo: Módulo HIGH SCORE com chanfro e barras de status
    box_x0, box_y0 = m + 40, m + 22
    f_hs = get_font(15, bold=True)
    f_num = get_font(22, bold=True)
    draw.text((box_x0, box_y0), "HIGH SCORE:", font=f_hs, fill=(0, 235, 255, 240))
    draw.text((box_x0, box_y0 + 18), "000000", font=f_num, fill=(0, 245, 255, 255))

    # Barrinhas diagonais coloridas ao lado do High Score
    bar_x = box_x0 + 175
    bar_y = box_y0 + 4
    colors_status = [
        (0, 245, 255, 255),  # Ciano
        (80, 255, 220, 255), # Ciano-verde
        (140, 255, 60, 255), # Verde-limão
        (255, 230, 0, 255),  # Amarelo ouro
    ]
    for i, col in enumerate(colors_status):
        bx = bar_x + i * 20
        pts_bar = [(bx, bar_y + 24), (bx + 14, bar_y + 24), (bx + 26, bar_y), (bx + 12, bar_y)]
        draw.polygon(pts_bar, fill=col)

    # 1.5 Canto superior direito: Barrinhas diagonais e medidor tech
    r_bar_x = w - m - 280
    r_bar_y = m + 26
    for i in range(4):
        bx = r_bar_x + i * 18
        pts_bar = [(bx, r_bar_y + 20), (bx + 12, r_bar_y + 20), (bx + 22, r_bar_y), (bx + 10, r_bar_y)]
        draw.polygon(pts_bar, fill=(0, 245, 255, 230))

    # Medidor tech retangular chanfrado no topo direito
    draw_chamfer_rect(draw, (w - m - 180, m + 20, w - m - 40, m + 52), chamfer=8,
                      fill=(4, 18, 36, 200), outline=(0, 220, 255, 200), width=2)
    draw.rectangle((w - m - 172, m + 26, w - m - 120, m + 46), fill=(0, 245, 255, 180))

    # 1.6 Canto inferior esquerdo: HIGH SCORE inferior e barrinhas inclinadas
    b_y = h - m - 52
    draw.text((box_x0, b_y), "HIGH SCORE: 000000", font=get_font(14, bold=True), fill=(0, 235, 255, 220))
    # Barrinhas inclinadas abaixo
    for i in range(4):
        bx = box_x0 + i * 16
        pts_bar = [(bx, b_y + 32), (bx + 10, b_y + 32), (bx + 18, b_y + 18), (bx + 8, b_y + 18)]
        draw.polygon(pts_bar, fill=(0, 240, 255, 200))

    # 1.7 Canto inferior direito: Contador 0/0 e barra tech
    r_bx = w - m - 240
    draw.text((w - m - 60, b_y - 2), "0/0", font=get_font(16, bold=True), fill=(0, 245, 255, 240), anchor="ra")
    # Barra medidora chanfrada
    draw_chamfer_rect(draw, (r_bx, b_y + 20, w - m - 50, b_y + 38), chamfer=6,
                      fill=(4, 18, 36, 220), outline=(0, 240, 255, 220), width=1)
    # Preenchimento tech ciano
    draw.polygon([(r_bx + 4, b_y + 23), (r_bx + 75, b_y + 23), (r_bx + 68, b_y + 35), (r_bx + 4, b_y + 35)],
                 fill=(0, 245, 255, 240))

    # 1.8 Entalhes tecnológicos nos cantos e laterais
    # Linhas decorativas angulares nos 4 cantos
    corner_dec = [
        # Top Left
        [(m + c + 10, m - 12), (m + c - 10, m - 12), (m - 12, m + c - 10), (m - 12, m + c + 10)],
        # Top Right
        [(w - m - c - 10, m - 12), (w - m - c + 10, m - 12), (w - m + 12, m + c - 10), (w - m + 12, m + c + 10)],
        # Bottom Left
        [(m + c + 10, h - m + 12), (m + c - 10, h - m + 12), (m - 12, h - m - c + 10), (m - 12, h - m - c - 10)],
        # Bottom Right
        [(w - m - c - 10, h - m + 12), (w - m - c + 10, h - m + 12), (w - m + 12, h - m - c + 10), (w - m + 12, h - m - c - 10)],
    ]
    for pts in corner_dec:
        draw.line(pts, fill=(0, 240, 255, 180), width=2)

    # Glow suave ao redor das linhas principais
    glow_layer = img.filter(ImageFilter.GaussianBlur(radius=3))
    final_img = Image.alpha_composite(glow_layer, img)

    out_path = os.path.join(OUTPUT_DIR, "hud_cockpit_frame.png")
    final_img.save(out_path, "PNG")
    print(f"[OK] Gerado: {out_path}")

# ─────────────────────────────────────────────────────────────────────────────
# 2. GERAÇÃO DO LOGO SPACECORREDOR COM GRADE 3D E ASAS (1300 x 440)
# ─────────────────────────────────────────────────────────────────────────────
def generate_logo():
    w, h = 1300, 440
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    f_title = get_font(106, bold=True)

    text_space = "SPACE"
    text_corredor = "CORREDOR"

    # Medir larguras dos textos
    bbox_s = draw.textbbox((0, 0), text_space, font=f_title)
    w_s = bbox_s[2] - bbox_s[0]
    bbox_c = draw.textbbox((0, 0), text_corredor, font=f_title)
    w_c = bbox_c[2] - bbox_c[0]
    spacing = 8
    total_w = w_s + spacing + w_c

    x_start = (w - total_w) // 2
    y_text = 100

    x_s = x_start
    x_c = x_start + w_s + spacing

    # 2.1 Grade Wireframe 3D Isométrica (abaixo do texto)
    # Perspectiva de linhas convergindo para baixo
    grid_y_top = y_text + 110
    grid_y_bot = grid_y_top + 130
    grid_w_top = total_w + 40
    grid_w_bot = total_w - 120
    gx_top_0 = (w - grid_w_top) // 2
    gx_bot_0 = (w - grid_w_bot) // 2

    num_v_lines = 24
    for i in range(num_v_lines + 1):
        frac = i / float(num_v_lines)
        xt = gx_top_0 + frac * grid_w_top
        xb = gx_bot_0 + frac * grid_w_bot
        # Cor varia de ciano no lado esquerdo a amarelo no lado direito
        r = int(0 * (1 - frac) + 255 * frac)
        g = int(245 * (1 - frac) + 230 * frac)
        b = int(255 * (1 - frac) + 0 * frac)
        alpha = int(140 * (1 - abs(frac - 0.5) * 0.4))
        draw.line([(xt, grid_y_top), (xb, grid_y_bot)], fill=(r, g, b, alpha), width=1)

    # Linhas horizontais em perspectiva
    for j in range(7):
        prog = (j / 6.0) ** 1.3
        yh = grid_y_top + prog * (grid_y_bot - grid_y_top)
        x_left = gx_top_0 + prog * (gx_bot_0 - gx_top_0)
        x_right = (gx_top_0 + grid_w_top) - prog * (gx_top_0 + grid_w_top - (gx_bot_0 + grid_w_bot))
        # Linha horizontal com gradiente ciano-amarelo
        draw.line([(x_left, yh), (x_right, yh)], fill=(80, 240, 200, 100), width=1)

    # 2.2 Asas / Chaves Angulares Sci-Fi Neon (logo abaixo do grid)
    wing_y = grid_y_bot + 16
    # Asa Esquerda (Ciano Neon)
    wing_l_pts = [
        (gx_bot_0 + 20, wing_y - 28),
        (gx_bot_0 - 10, wing_y),
        (w // 2 - 25, wing_y),
        (w // 2 - 35, wing_y + 12),
        (gx_bot_0 - 30, wing_y + 12),
        (gx_bot_0, wing_y - 32)
    ]
    draw.polygon(wing_l_pts, fill=(0, 220, 255, 90))
    draw.line(wing_l_pts + [wing_l_pts[0]], fill=(0, 245, 255, 255), width=2)
    # Detalhe chevron ciano
    draw.line([(gx_bot_0 + 60, wing_y + 6), (gx_bot_0 + 90, wing_y + 6)], fill=(120, 255, 255, 255), width=3)

    # Asa Direita (Amarelo Ouro Neon)
    wing_r_pts = [
        (gx_bot_0 + grid_w_bot - 20, wing_y - 28),
        (gx_bot_0 + grid_w_bot + 10, wing_y),
        (w // 2 + 25, wing_y),
        (w // 2 + 35, wing_y + 12),
        (gx_bot_0 + grid_w_bot + 30, wing_y + 12),
        (gx_bot_0 + grid_w_bot, wing_y - 32)
    ]
    draw.polygon(wing_r_pts, fill=(255, 210, 0, 90))
    draw.line(wing_r_pts + [wing_r_pts[0]], fill=(255, 230, 0, 255), width=2)
    # Detalhe chevron dourado
    draw.line([(gx_bot_0 + grid_w_bot - 90, wing_y + 6), (gx_bot_0 + grid_w_bot - 60, wing_y + 6)],
              fill=(255, 245, 120, 255), width=3)

    # 2.3 Camadas de Glow dos Textos
    glow_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    glow_draw = ImageDraw.Draw(glow_img)

    for offset in range(8, 0, -2):
        for dx, dy in [(-offset, 0), (offset, 0), (0, -offset), (0, offset),
                       (-offset, -offset), (offset, offset), (-offset, offset), (offset, -offset)]:
            glow_draw.text((x_s + dx, y_text + dy), text_space, font=f_title, fill=(0, 240, 255, 35))
            glow_draw.text((x_c + dx, y_text + dy), text_corredor, font=f_title, fill=(255, 210, 0, 35))

    glow_blur = glow_img.filter(ImageFilter.GaussianBlur(radius=6))
    img = Image.alpha_composite(img, glow_blur)
    draw = ImageDraw.Draw(img)

    # 2.4 Contorno Externo Grosso
    outline_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    outline_draw = ImageDraw.Draw(outline_img)
    for dx in [-3, -2, -1, 0, 1, 2, 3]:
        for dy in [-3, -2, -1, 0, 1, 2, 3]:
            if dx*dx + dy*dy <= 9:
                outline_draw.text((x_s + dx, y_text + dy), text_space, font=f_title, fill=(0, 245, 255, 255))
                outline_draw.text((x_c + dx, y_text + dy), text_corredor, font=f_title, fill=(255, 230, 0, 255))

    img = Image.alpha_composite(img, outline_img)
    draw = ImageDraw.Draw(img)

    # 2.5 Núcleo do Texto (Preenchimento central iluminado)
    # Preenchimento em gradiente / centro mais claro
    draw.text((x_s, y_text), text_space, font=f_title, fill=(160, 255, 255, 255))
    draw.text((x_c, y_text), text_corredor, font=f_title, fill=(255, 248, 160, 255))

    out_path = os.path.join(OUTPUT_DIR, "logo_spacecorredor.png")
    img.save(out_path, "PNG")
    print(f"[OK] Gerado: {out_path}")

# ─────────────────────────────────────────────────────────────────────────────
# 3. GERAÇÃO DO BOTÃO PRINCIPAL "INICIAR PARTIDA" (620 x 130)
# ─────────────────────────────────────────────────────────────────────────────
def generate_button_iniciar():
    w, h = 620, 130
    for is_hover in [False, True]:
        img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        draw = ImageDraw.Draw(img)

        c = 22 # chanfro
        x0, y0, x1, y1 = 15, 15, w - 15, h - 15

        # Borda dupla com entalhe chanfrado decorativo no canto inferior direito
        # Fundo do botão
        bg_color = (10, 36, 68, 240) if is_hover else (4, 20, 38, 225)
        borda_color = (255, 248, 140, 255) if is_hover else (255, 230, 0, 255)
        glow_alpha = 110 if is_hover else 65

        # Polígono do botão com chanfros e recorte no canto inferior direito
        notch = 16
        pts_btn = [
            (x0 + c, y0),
            (x1 - c, y0),
            (x1, y0 + c),
            (x1, y1 - c - notch),
            (x1 - notch, y1 - c),
            (x1 - c - notch, y1),
            (x0 + c, y1),
            (x0, y1 - c),
            (x0, y0 + c),
        ]
        draw.polygon(pts_btn, fill=bg_color)

        # Glow layer
        glow_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        gdraw = ImageDraw.Draw(glow_img)
        gdraw.line(pts_btn + [pts_btn[0]], fill=(255, 220, 0, glow_alpha), width=10 if is_hover else 6)
        glow_blur = glow_img.filter(ImageFilter.GaussianBlur(radius=5 if is_hover else 3))
        img = Image.alpha_composite(img, glow_blur)
        draw = ImageDraw.Draw(img)

        # Borda externa dourada brilhante
        draw.line(pts_btn + [pts_btn[0]], fill=borda_color, width=4)

        # Borda interna fina
        pts_in = [
            (x0 + c + 4, y0 + 5),
            (x1 - c - 4, y0 + 5),
            (x1 - 5, y0 + c + 4),
            (x1 - 5, y1 - c - notch - 2),
            (x1 - notch - 3, y1 - c - 1),
            (x1 - c - notch - 2, y1 - 5),
            (x0 + c + 4, y1 - 5),
            (x0 + 5, y1 - c - 4),
            (x0 + 5, y0 + c + 4),
        ]
        draw.line(pts_in + [pts_in[0]], fill=(255, 240, 100, 120), width=1)

        # Pequenos entalhes decorativos nos cantos superiores
        draw.line([(x0 + c + 15, y0 - 3), (x0 + c + 45, y0 - 3)], fill=borda_color, width=2)
        draw.line([(x1 - c - 45, y1 + 3), (x1 - c - 15, y1 + 3)], fill=borda_color, width=2)

        # Texto INICIAR PARTIDA
        f_btn = get_font(34, bold=True)
        txt_color = (255, 255, 200, 255) if is_hover else (255, 230, 0, 255)
        # Sombra de texto
        draw.text((w // 2, h // 2 + 1), "INICIAR PARTIDA", font=f_btn, fill=(0, 0, 0, 180), anchor="mm")
        draw.text((w // 2, h // 2 - 1), "INICIAR PARTIDA", font=f_btn, fill=txt_color, anchor="mm")

        fname = "btn_iniciar_hover.png" if is_hover else "btn_iniciar_partida.png"
        out_path = os.path.join(OUTPUT_DIR, fname)
        img.save(out_path, "PNG")
        print(f"[OK] Gerado: {out_path}")

# ─────────────────────────────────────────────────────────────────────────────
# 4. GERAÇÃO DOS BOTÕES SECUNDÁRIOS "OPÇÕES" E "SAIR" (260 x 70)
# ─────────────────────────────────────────────────────────────────────────────
def generate_secondary_button():
    w, h = 260, 70
    for is_hover in [False, True]:
        img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        draw = ImageDraw.Draw(img)

        c = 12
        x0, y0, x1, y1 = 8, 8, w - 8, h - 8
        bg_color = (12, 38, 64, 240) if is_hover else (4, 18, 34, 220)
        border_col = (120, 255, 255, 255) if is_hover else (0, 240, 255, 255)

        draw_chamfer_rect(draw, (x0, y0, x1, y1), chamfer=c, fill=bg_color, outline=border_col, width=2)

        if is_hover:
            # Glow extra no hover
            glow_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
            gdraw = ImageDraw.Draw(glow_img)
            draw_chamfer_rect(gdraw, (x0, y0, x1, y1), chamfer=c, outline=(0, 240, 255, 120), width=6)
            glow_blur = glow_img.filter(ImageFilter.GaussianBlur(radius=3))
            img = Image.alpha_composite(img, glow_blur)

        fname = "btn_secondary_hover.png" if is_hover else "btn_secondary.png"
        out_path = os.path.join(OUTPUT_DIR, fname)
        img.save(out_path, "PNG")
        print(f"[OK] Gerado: {out_path}")

if __name__ == "__main__":
    generate_hud_frame()
    generate_logo()
    generate_button_iniciar()
    generate_secondary_button()
    print("TODOS OS ASSETS SCI-FI FORAM GERADOS COM SUCESSO!")
