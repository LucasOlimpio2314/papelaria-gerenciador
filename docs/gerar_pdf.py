"""Gera o documento de modelagem (MER + Modelo Físico) em HTML e PDF.

O dicionário de dados é lido do próprio banco `papelaria` (information_schema),
garantindo que o documento corresponda exatamente ao script SQL.
Uso (PowerShell):  $env:MYSQL_PWD = "SUA_SENHA"; python docs/gerar_pdf.py
"""
import html
import math
import os
import subprocess
from pathlib import Path

MYSQL = r"C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe"
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
DOCS = Path(__file__).resolve().parent
HTML_OUT = DOCS / "modelagem.html"
PDF_OUT = DOCS / "Modelagem_Papelaria.pdf"
E = html.escape


def query(sql):
    out = subprocess.run(
        [MYSQL, "-u", "root", "--default-character-set=utf8mb4", "-B", "-N", "-e", sql],
        capture_output=True, check=True,
        env={**os.environ, "MYSQL_PWD": os.environ["MYSQL_PWD"]},  # senha do root via variável de ambiente
    ).stdout.decode("utf-8")
    rows = []
    for line in out.splitlines():
        rows.append([None if c == "NULL" else c.replace("\\n", " ").replace("\\t", " ") for c in line.split("\t")])
    return rows


# ----------------------------------------------------------------------------
# Metadados do banco
# ----------------------------------------------------------------------------
cols = query("""
SELECT table_name, column_name, column_type, is_nullable, column_key,
       column_default, extra, column_comment, generation_expression
FROM information_schema.columns WHERE table_schema='papelaria'
  AND table_name IN (SELECT table_name FROM information_schema.tables
                     WHERE table_schema='papelaria' AND table_type='BASE TABLE')
ORDER BY table_name, ordinal_position""")
fks = query("""
SELECT table_name, column_name, referenced_table_name, referenced_column_name, constraint_name
FROM information_schema.key_column_usage
WHERE table_schema='papelaria' AND referenced_table_name IS NOT NULL""")
rules = {r[0]: (r[1], r[2]) for r in query("""
SELECT constraint_name, update_rule, delete_rule FROM information_schema.referential_constraints
WHERE constraint_schema='papelaria'""")}
checks = query("""
SELECT tc.table_name, cc.constraint_name, cc.check_clause
FROM information_schema.check_constraints cc
JOIN information_schema.table_constraints tc
  ON tc.constraint_name = cc.constraint_name AND tc.constraint_schema = cc.constraint_schema
WHERE cc.constraint_schema='papelaria' ORDER BY tc.table_name""")
uniques = query("""
SELECT tc.table_name, tc.constraint_name, GROUP_CONCAT(k.column_name ORDER BY k.ordinal_position)
FROM information_schema.table_constraints tc
JOIN information_schema.key_column_usage k
  ON k.constraint_name = tc.constraint_name AND k.table_name = tc.table_name AND k.table_schema = tc.table_schema
WHERE tc.table_schema='papelaria' AND tc.constraint_type='UNIQUE'
GROUP BY tc.table_name, tc.constraint_name""")
pks = {}
for t, c, *_ in query("""
SELECT k.table_name, k.column_name FROM information_schema.key_column_usage k
WHERE k.table_schema='papelaria' AND k.constraint_name='PRIMARY' ORDER BY k.ordinal_position"""):
    pks.setdefault(t, []).append(c)

tables = {}
for t, c, typ, nul, key, dflt, extra, comment, gen in cols:
    tables.setdefault(t, []).append(dict(name=c, type=typ, null=nul == "YES", key=key,
                                         default=dflt, extra=extra or "", comment=comment or "", gen=gen or ""))
fk_map = {(t, c): (rt, rc, cn) for t, c, rt, rc, cn in fks}

# ----------------------------------------------------------------------------
# Descrições das tabelas e colunas
# ----------------------------------------------------------------------------
TABLE_DESC = {
    "usuarios": "Operadores do sistema, com login, senha (hash) e perfil de acesso.",
    "clientes": "Clientes pessoa física ou jurídica que realizam compras.",
    "categorias": "Classificação dos produtos (Material Escolar, Escritório, Informática...).",
    "fornecedores": "Empresas que fornecem produtos para a papelaria.",
    "produtos": "Catálogo de produtos comercializados.",
    "estoque": "Saldo atual e estoque mínimo de cada produto (1:1 com produtos).",
    "fornecedores_produtos": "Associativa N:N Fornecedor ↔ Produto, com preço de compra e prazo de entrega.",
    "promocoes": "Campanhas promocionais com percentual de desconto e período de vigência.",
    "promocoes_produtos": "Associativa N:N Promoção ↔ Produto.",
    "vendas": "Cabeçalho da venda: cliente, vendedor, data, valores e forma de pagamento.",
    "itens_venda": "Associativa N:N Venda ↔ Produto (itens vendidos).",
    "pedidos_compra": "Pedidos de compra emitidos aos fornecedores para reposição.",
    "itens_pedido_compra": "Associativa N:N Pedido de Compra ↔ Produto (itens comprados).",
    "movimentacoes_estoque": "Histórico de entradas e saídas de estoque, com origem (venda, compra, ajuste...).",
    "auditoria": "Registro das operações realizadas pelos usuários (diferencial).",
}
COL_DESC = {
    "nome": "Nome", "login": "Nome de acesso (único)", "senha_hash": "Hash SHA-256 da senha",
    "perfil": "Perfil de permissão", "ativo": "Indica se o registro está ativo (exclusão lógica)",
    "criado_em": "Data/hora de criação", "cpf": "CPF, somente dígitos (único)", "email": "E-mail",
    "telefone": "Telefone", "endereco": "Endereço", "cidade": "Cidade", "uf": "Unidade federativa",
    "data_cadastro": "Data/hora do cadastro", "descricao": "Descrição", "razao_social": "Razão social",
    "nome_fantasia": "Nome fantasia", "cnpj": "CNPJ, somente dígitos (único)",
    "codigo_barras": "Código de barras EAN (único)", "unidade": "Unidade de medida",
    "preco_custo": "Preço de custo", "preco_venda": "Preço de venda", "quantidade": "Quantidade",
    "estoque_minimo": "Quantidade mínima antes de alerta", "localizacao": "Local físico (corredor/prateleira)",
    "atualizado_em": "Última atualização do saldo", "preco_compra": "Preço negociado com o fornecedor",
    "prazo_entrega_dias": "Prazo de entrega em dias", "percentual_desconto": "Percentual de desconto (0–90%)",
    "data_inicio": "Início da vigência", "data_fim": "Fim da vigência", "ativa": "Promoção ativa",
    "data_hora": "Data/hora do registro", "subtotal": "Subtotal", "desconto": "Valor de desconto",
    "valor_total": "Valor total", "forma_pagamento": "Forma de pagamento", "status": "Situação",
    "preco_unitario": "Preço unitário praticado na venda", "data_pedido": "Data do pedido",
    "data_recebimento": "Data de recebimento da mercadoria", "observacao": "Observação",
    "custo_unitario": "Custo unitário da compra", "tipo": "ENTRADA ou SAÍDA",
    "motivo": "Origem da movimentação", "tabela": "Tabela afetada", "operacao": "Operação executada",
    "id_registro": "Id do registro afetado", "detalhes": "Detalhes da operação",
}


def col_desc(t, c):
    if (t, c["name"]) in fk_map:
        rt = fk_map[(t, c["name"])][0]
        base = f"FK → {rt}"
        return base + (" (opcional)" if c["null"] else "")
    if c["name"] in pks.get(t, []) and c["name"].startswith("id_"):
        return "Identificador (chave primária)"
    d = COL_DESC.get(c["name"], "")
    if c["comment"]:
        d = (d + " — " if d else "") + c["comment"]
    if c["gen"]:
        d = (d + " " if d else "") + "(coluna calculada)"
    return d


# ----------------------------------------------------------------------------
# Utilidades SVG
# ----------------------------------------------------------------------------
def rect_edge_point(cx, cy, w, h, tx, ty):
    """Ponto na borda do retângulo (centro cx,cy) na direção de (tx,ty)."""
    dx, dy = tx - cx, ty - cy
    if dx == 0 and dy == 0:
        return cx, cy
    sx = (w / 2) / abs(dx) if dx else math.inf
    sy = (h / 2) / abs(dy) if dy else math.inf
    s = min(sx, sy)
    return cx + dx * s, cy + dy * s


def diamond_edge_point(cx, cy, w, h, tx, ty):
    dx, dy = tx - cx, ty - cy
    if dx == 0 and dy == 0:
        return cx, cy
    s = 1 / (abs(dx) / (w / 2) + abs(dy) / (h / 2))
    return cx + dx * s, cy + dy * s


# ============================================================================
# 1) MER CONCEITUAL (notação de Peter Chen)
# ============================================================================
EW, EH = 170, 50      # entidade
DW, DH = 118, 62      # losango

entities = {
    "CLIENTE": (150, 110), "VENDA": (480, 110), "USUARIO": (850, 110), "AUDITORIA": (1220, 110),
    "PROMOCAO": (150, 430), "PRODUTO": (620, 430), "MOVIMENTACAO": (1100, 430),
    "CATEGORIA": (150, 760), "ESTOQUE": (420, 760), "FORNECEDOR": (760, 760), "PEDIDO_COMPRA": (1100, 760),
}
ent_label = {"USUARIO": "USUÁRIO", "PROMOCAO": "PROMOÇÃO", "MOVIMENTACAO": "MOVIMENTAÇÃO\nDE ESTOQUE",
             "PEDIDO_COMPRA": "PEDIDO DE\nCOMPRA"}

# (nome, entidade A, card A, entidade B, card B, centro do losango, rota opcional A->B, atributos)
relationships = [
    ("realiza", "CLIENTE", "(0,1)", "VENDA", "(0,N)", (315, 110), None, []),
    ("registra", "USUARIO", "(1,1)", "VENDA", "(0,N)", (665, 110), None, []),
    ("gera", "USUARIO", "(0,1)", "AUDITORIA", "(0,N)", (1035, 110), None, []),
    ("contém", "VENDA", "(0,N)", "PRODUTO", "(1,N)", (550, 270), None,
     [("quantidade", (395, 225)), ("preço_unitário", (385, 272)), ("desconto", (400, 318))]),
    ("executa", "USUARIO", "(1,1)", "MOVIMENTACAO", "(0,N)", (960, 270), "exec", []),
    ("aplica-se", "PROMOCAO", "(0,N)", "PRODUTO", "(1,N)", (385, 430), None, []),
    ("movimenta", "PRODUTO", "(1,1)", "MOVIMENTACAO", "(0,N)", (860, 430), None, []),
    ("classifica", "CATEGORIA", "(1,1)", "PRODUTO", "(0,N)", (385, 595), None, []),
    ("possui", "ESTOQUE", "(1,1)", "PRODUTO", "(1,1)", (520, 595), None, []),
    ("fornece", "FORNECEDOR", "(0,N)", "PRODUTO", "(0,N)", (690, 595), None,
     [("preço_compra", (560, 680)), ("prazo_entrega", (585, 725))]),
    ("inclui", "PEDIDO_COMPRA", "(0,N)", "PRODUTO", "(1,N)", (860, 595), None,
     [("quantidade", (800, 680)), ("custo_unitário", (960, 520))]),
    ("recebe", "FORNECEDOR", "(1,1)", "PEDIDO_COMPRA", "(0,N)", (930, 760), None, []),
    ("origina", "PEDIDO_COMPRA", "(0,1)", "MOVIMENTACAO", "(0,N)", (1100, 595), None, []),
    ("gera", "VENDA", "(0,1)", "MOVIMENTACAO", "(0,N)", (1370, 250), "venda_mov", []),
    ("emite", "USUARIO", "(1,1)", "PEDIDO_COMPRA", "(0,N)", (1270, 600), "emite", []),
]


def chen_svg():
    W, H = 1440, 830
    s = [f'<svg viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg" class="diagram" '
         f'font-family="Arial, Helvetica, sans-serif">']
    lines, shapes, texts = [], [], []

    def card_text(x, y, t):
        texts.append(f'<text x="{x:.0f}" y="{y:.0f}" class="card" text-anchor="middle">{E(t)}</text>')

    for name, a, ca, b, cb, (dx, dy), route, attrs in relationships:
        ax, ay = entities[a]
        bx, by = entities[b]
        if route is None:
            pa = rect_edge_point(ax, ay, EW, EH, dx, dy)
            pb = rect_edge_point(bx, by, EW, EH, dx, dy)
            da = diamond_edge_point(dx, dy, DW, DH, ax, ay)
            db = diamond_edge_point(dx, dy, DW, DH, bx, by)
            lines.append(f'<line x1="{pa[0]:.1f}" y1="{pa[1]:.1f}" x2="{da[0]:.1f}" y2="{da[1]:.1f}"/>')
            lines.append(f'<line x1="{db[0]:.1f}" y1="{db[1]:.1f}" x2="{pb[0]:.1f}" y2="{pb[1]:.1f}"/>')
            # rótulos de cardinalidade próximos às entidades
            for (px, py), (qx, qy), txt in ((pa, da, ca), (pb, db, cb)):
                vx, vy = qx - px, qy - py
                ln = math.hypot(vx, vy) or 1
                nx, ny = -vy / ln, vx / ln
                card_text(px + vx * 0.35 + nx * 14, py + vy * 0.35 + ny * 14 + 4, txt)
        else:
            if route == "venda_mov":
                pts_a = [(480, 85), (480, 35), (1370, 35), (1370, dy - DH / 2)]
                pts_b = [(1370, dy + DH / 2), (1370, 430), (1185, 430)]
                card_text(500, 62, ca)
                card_text(1220, 422, cb)
            elif route == "emite":
                pts_a = [(890, 135), (890, 200), (1270, 200), (1270, dy - DH / 2)]
                pts_b = [(1270, dy + DH / 2), (1270, 760), (1185, 760)]
                card_text(912, 172, ca)
                card_text(1225, 752, cb)
            else:  # exec
                pts_a = [(820, 135), diamond_edge_point(dx, dy, DW, DH, 820, 135)]
                pts_b = [diamond_edge_point(dx, dy, DW, DH, 1060, 405), (1060, 405)]
                card_text(812, 168, ca)
                card_text(1080, 384, cb)
            for pts in (pts_a, pts_b):
                lines.append('<polyline points="' + " ".join(f"{x:.1f},{y:.1f}" for x, y in pts) + '"/>')
        # losango
        shapes.append(
            f'<polygon class="rel" points="{dx},{dy - DH / 2} {dx + DW / 2},{dy} {dx},{dy + DH / 2} {dx - DW / 2},{dy}"/>')
        texts.append(f'<text x="{dx}" y="{dy + 4}" class="reltxt" text-anchor="middle">{E(name)}</text>')
        # atributos de relacionamento
        for an, (ox, oy) in attrs:
            p = diamond_edge_point(dx, dy, DW, DH, ox, oy)
            rw = 8 + 6.2 * len(an)
            q = rect_edge_point(ox, oy, rw, 26, dx, dy)
            lines.append(f'<line class="attr" x1="{p[0]:.1f}" y1="{p[1]:.1f}" x2="{q[0]:.1f}" y2="{q[1]:.1f}"/>')
            shapes.append(f'<ellipse class="att" cx="{ox}" cy="{oy}" rx="{rw / 2:.0f}" ry="13"/>')
            texts.append(f'<text x="{ox}" y="{oy + 4}" class="atttxt" text-anchor="middle">{E(an)}</text>')

    for n, (x, y) in entities.items():
        shapes.append(f'<rect class="ent" x="{x - EW / 2}" y="{y - EH / 2}" width="{EW}" height="{EH}" rx="3"/>')
        parts = ent_label.get(n, n).split("\n")
        y0 = y + 5 - (len(parts) - 1) * 7
        for i, p in enumerate(parts):
            texts.append(f'<text x="{x}" y="{y0 + i * 14}" class="enttxt" text-anchor="middle">{E(p)}</text>')

    s.append('<g class="lines">' + "".join(lines) + "</g>")
    s += shapes + texts
    s.append("</svg>")
    return "\n".join(s)


# ============================================================================
# 2) MODELO FÍSICO (notação pé-de-galinha)
# ============================================================================
TW, HEAD, ROW = 236, 26, 17
layout = {
    "clientes": (20, 20), "usuarios": (20, 300), "auditoria": (20, 530),
    "vendas": (330, 20), "itens_venda": (330, 300), "movimentacoes_estoque": (330, 530),
    "categorias": (640, 20), "produtos": (640, 190), "estoque": (640, 530),
    "promocoes_produtos": (950, 20), "fornecedores_produtos": (950, 260), "itens_pedido_compra": (950, 530),
    "promocoes": (1260, 20), "fornecedores": (1260, 220), "pedidos_compra": (1260, 530),
}


def box(t):
    x, y = layout[t]
    return x, y, TW, HEAD + ROW * len(tables[t]) + 6


def center(t):
    x, y, w, h = box(t)
    return x + w / 2, y + h / 2


def crow(px, py, ux, uy, optional, many):
    """Desenha marcador na extremidade (px,py); (ux,uy) = vetor unitário apontando para fora da tabela."""
    nx, ny = -uy, ux
    out = []
    if many:
        bx, by = px + ux * 14, py + uy * 14
        for k in (-1, 0, 1):
            out.append(f'<line x1="{bx:.1f}" y1="{by:.1f}" x2="{px + nx * 7 * k:.1f}" y2="{py + ny * 7 * k:.1f}"/>')
        mx, my = px + ux * 18, py + uy * 18
    else:
        mx, my = px + ux * 8, py + uy * 8
        out.append(f'<line x1="{mx + nx * 7:.1f}" y1="{my + ny * 7:.1f}" x2="{mx - nx * 7:.1f}" y2="{my - ny * 7:.1f}"/>')
        mx, my = px + ux * 14, py + uy * 14
    if optional:
        cx, cy = mx + ux * 5, my + uy * 5
        out.append(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="4.5" class="opt"/>')
    else:
        out.append(f'<line x1="{mx + nx * 7:.1f}" y1="{my + ny * 7:.1f}" x2="{mx - nx * 7:.1f}" y2="{my - ny * 7:.1f}"/>')
    return out


# rotas manuais: (filha, coluna FK) -> lista de pontos [filha ... pai]
ROUTES = {
    ("movimentacoes_estoque", "id_venda"): [(566, 600), (598, 600), (598, 80), (566, 80)],
    ("movimentacoes_estoque", "id_pedido_compra"): [(448, 720), (448, 748), (1360, 748), (1360, 692)],
    ("pedidos_compra", "id_usuario"): [(1440, 692), (1440, 772), (8, 772), (8, 360), (20, 360)],
}


def physical_svg():
    W, H = 1520, 790
    s = [f'<svg viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg" class="diagram" '
         f'font-family="Arial, Helvetica, sans-serif">']
    edges = []
    for (t, c), (rt, rc, _cn) in fk_map.items():
        col = next(x for x in tables[t] if x["name"] == c)
        one_to_one = any(u[0] == t and u[2] == c for u in uniques)
        if (t, c) in ROUTES:
            pts = ROUTES[(t, c)]
        else:
            cx, cy = center(t)
            px, py = center(rt)
            bx, by, bw, bh = box(t)
            qx, qy, qw, qh = box(rt)
            # evitar que linhas horizontais/verticais saiam pelos cantos
            if abs(cx - px) < 1:
                a = (cx, by + bh if py > cy else by)
                b = (px, qy if py > cy else qy + qh)
            elif abs(bx - qx) > 1 and not (by > qy + qh or qy > by + bh):
                ym = (max(by, qy) + min(by + bh, qy + qh)) / 2
                a = (bx + bw if qx > bx else bx, ym)
                b = (qx if qx > bx else qx + qw, ym)
            else:
                a = rect_edge_point(cx, cy, bw, bh, px, py)
                b = rect_edge_point(px, py, qw, qh, cx, cy)
            pts = [a, b]
        dash = ' stroke-dasharray="5 3"' if col["null"] else ""
        edges.append(f'<polyline{dash} points="' + " ".join(f"{x:.1f},{y:.1f}" for x, y in pts) + '"/>')
        # marcador do lado filho (N, ou 1 se FK única)
        (x0, y0), (x1, y1) = pts[0], pts[1]
        l = math.hypot(x1 - x0, y1 - y0)
        edges += crow(x0, y0, (x1 - x0) / l, (y1 - y0) / l, optional=not one_to_one, many=not one_to_one)
        # marcador do lado pai (1 obrigatório, ou 0..1 se FK opcional)
        (x0, y0), (x1, y1) = pts[-1], pts[-2]
        l = math.hypot(x1 - x0, y1 - y0)
        edges += crow(x0, y0, (x1 - x0) / l, (y1 - y0) / l, optional=col["null"], many=False)

    s.append('<g class="fk">' + "".join(edges) + "</g>")
    for t in layout:
        x, y, w, h = box(t)
        s.append(f'<rect class="tbl" x="{x}" y="{y}" width="{w}" height="{h}" rx="4"/>')
        s.append(f'<path class="tblhead" d="M{x},{y + 4} a4,4 0 0 1 4,-4 h{w - 8} a4,4 0 0 1 4,4 v{HEAD - 4} h{-w} z"/>')
        s.append(f'<text x="{x + 8}" y="{y + 17}" class="tblname">{E(t)}</text>')
        for i, c in enumerate(tables[t]):
            yy = y + HEAD + ROW * i + 13
            tag = ""
            if c["name"] in pks.get(t, []):
                tag = "PK"
            if (t, c["name"]) in fk_map:
                tag = "PK FK" if tag else "FK"
            cls = "colpk" if "PK" in tag else "col"
            s.append(f'<text x="{x + 6}" y="{yy}" class="tag">{tag}</text>')
            s.append(f'<text x="{x + 38}" y="{yy}" class="{cls}">{E(c["name"])}{"" if c["null"] else ""}</text>')
            short = c["type"].replace(" unsigned", "").replace("enum(", "enum(").upper()
            if short.startswith("ENUM"):
                short = "ENUM"
            s.append(f'<text x="{x + w - 6}" y="{yy}" class="ctype" text-anchor="end">{E(short)}'
                     f'{"" if c["null"] else " NN"}</text>')
    s.append("</svg>")
    return "\n".join(s)


# ============================================================================
# 3) DOCUMENTO
# ============================================================================
CSS = """
@page { size: A4; margin: 16mm 14mm 16mm 14mm; }
@page paisagem { size: A4 landscape; margin: 10mm; }
* { box-sizing: border-box; }
body { font-family: "Segoe UI", Arial, sans-serif; color: #1f2933; font-size: 10.5pt; line-height: 1.45; margin: 0; }
h1, h2, h3 { color: #143d59; }
h2 { font-size: 16pt; border-bottom: 2px solid #143d59; padding-bottom: 4px; margin: 0 0 10px; break-after: avoid; }
h3 { font-size: 12pt; margin: 16px 0 6px; break-after: avoid; }
p { margin: 6px 0; text-align: justify; }
section { break-before: page; }
.capa { height: 260mm; display: flex; flex-direction: column; justify-content: space-between; break-before: auto; }
.capa .topo { border-top: 10px solid #143d59; padding-top: 18px; font-size: 11pt; color: #52606d; letter-spacing: .5px; }
.capa h1 { font-size: 30pt; margin: 0 0 8px; line-height: 1.15; }
.capa .sub { font-size: 14pt; color: #1f5d85; }
.capa table { width: 100%; font-size: 10.5pt; }
.capa td { padding: 5px 8px; border-bottom: 1px solid #d9dde2; }
.capa td:first-child { width: 32%; color: #52606d; }
.paisagem { page: paisagem; break-before: page; }
.paisagem h2 { margin-bottom: 4px; }
.diagram { width: 100%; height: auto; display: block; }
.diagram .lines line, .diagram .lines polyline { stroke: #3e4c59; stroke-width: 1.4; fill: none; }
.diagram line.attr { stroke: #7b8794; stroke-width: 1; }
.diagram .ent { fill: #e3eef7; stroke: #143d59; stroke-width: 1.8; }
.diagram .rel { fill: #fff6e0; stroke: #b7791f; stroke-width: 1.5; }
.diagram .att { fill: #fff; stroke: #7b8794; stroke-width: 1; }
.diagram .enttxt { font-size: 12.5px; font-weight: bold; fill: #143d59; }
.diagram .reltxt { font-size: 12px; font-style: italic; fill: #7c4a03; }
.diagram .atttxt { font-size: 10.5px; fill: #3e4c59; }
.diagram .card { font-size: 11.5px; font-weight: bold; fill: #c0392b; }
.diagram .fk polyline, .diagram .fk line { stroke: #52606d; stroke-width: 1.2; fill: none; }
.diagram .fk circle.opt { fill: #fff; stroke: #52606d; stroke-width: 1.2; }
.diagram .tbl { fill: #fff; stroke: #143d59; stroke-width: 1.4; }
.diagram .tblhead { fill: #143d59; }
.diagram .tblname { fill: #fff; font-size: 12.5px; font-weight: bold; }
.diagram .tag { font-size: 9px; font-weight: bold; fill: #b7791f; }
.diagram .col { font-size: 11px; fill: #1f2933; }
.diagram .colpk { font-size: 11px; fill: #1f2933; font-weight: bold; text-decoration: underline; }
.diagram .ctype { font-size: 9.5px; fill: #7b8794; }
.legenda { font-size: 8.5pt; color: #52606d; margin-top: 4px; }
.legenda b { color: #1f2933; }
table.dd { width: 100%; border-collapse: collapse; font-size: 8.6pt; margin: 4px 0 10px; break-inside: auto; }
table.dd th { background: #143d59; color: #fff; text-align: left; padding: 4px 6px; font-weight: 600; }
table.dd td { border-bottom: 1px solid #d9dde2; padding: 3px 6px; vertical-align: top; }
table.dd tr { break-inside: avoid; }
table.dd td.mono, .mono { font-family: Consolas, "Courier New", monospace; font-size: 8.3pt; }
.tbloc { break-inside: avoid; }
.tbloc .desc { margin: 0 0 2px; color: #52606d; font-size: 9.5pt; }
.ent-list { columns: 2; column-gap: 22px; font-size: 9.6pt; }
.ent-list p { break-inside: avoid; margin: 0 0 7px; text-align: left; }
.pk { text-decoration: underline; font-weight: bold; }
.box { border-left: 5px solid #1f5d85; background: #eef5fb; padding: 8px 12px; margin: 10px 0; break-inside: avoid; }
ul { margin: 4px 0 6px 18px; padding: 0; } li { margin: 2px 0; }
code { font-family: Consolas, monospace; font-size: 9pt; background: #f4f6f8; padding: 0 3px; border-radius: 3px; }
pre { font-family: Consolas, monospace; font-size: 8.6pt; background: #f4f6f8; padding: 8px 10px; border-radius: 4px; white-space: pre-wrap; }
"""

ENTITY_ATTRS = [
    ("USUÁRIO", "usuarios"), ("CLIENTE", "clientes"), ("CATEGORIA", "categorias"), ("PRODUTO", "produtos"),
    ("ESTOQUE", "estoque"), ("FORNECEDOR", "fornecedores"), ("PROMOÇÃO", "promocoes"), ("VENDA", "vendas"),
    ("PEDIDO DE COMPRA", "pedidos_compra"), ("MOVIMENTAÇÃO DE ESTOQUE", "movimentacoes_estoque"),
    ("AUDITORIA", "auditoria"),
]

CARD_ROWS = [
    ("CLIENTE", "realiza", "VENDA", "1:N", "Um cliente realiza zero ou mais vendas; uma venda pode não ter cliente identificado (consumidor)."),
    ("USUÁRIO", "registra", "VENDA", "1:N", "Toda venda é registrada por exatamente um usuário (vendedor)."),
    ("USUÁRIO", "gera", "AUDITORIA", "1:N", "Cada operação auditada pode estar associada a um usuário."),
    ("VENDA", "contém", "PRODUTO", "N:N", "Uma venda contém um ou mais produtos; um produto aparece em várias vendas → <b>itens_venda</b>."),
    ("FORNECEDOR", "fornece", "PRODUTO", "N:N", "Um fornecedor fornece vários produtos e um produto pode ter vários fornecedores → <b>fornecedores_produtos</b>."),
    ("PROMOÇÃO", "aplica-se", "PRODUTO", "N:N", "Uma promoção abrange vários produtos e um produto participa de várias promoções → <b>promocoes_produtos</b>."),
    ("PEDIDO DE COMPRA", "inclui", "PRODUTO", "N:N", "Um pedido inclui um ou mais produtos; um produto aparece em vários pedidos → <b>itens_pedido_compra</b>."),
    ("CATEGORIA", "classifica", "PRODUTO", "1:N", "Todo produto pertence a exatamente uma categoria."),
    ("PRODUTO", "possui", "ESTOQUE", "1:1", "Cada produto possui exatamente um registro de saldo de estoque."),
    ("FORNECEDOR", "recebe", "PEDIDO DE COMPRA", "1:N", "Cada pedido de compra é emitido para um único fornecedor."),
    ("USUÁRIO", "emite", "PEDIDO DE COMPRA", "1:N", "Cada pedido de compra é emitido por um usuário."),
    ("PRODUTO", "movimenta", "MOVIMENTAÇÃO", "1:N", "Cada movimentação de estoque refere-se a um único produto."),
    ("USUÁRIO", "executa", "MOVIMENTAÇÃO", "1:N", "Toda movimentação é executada por um usuário."),
    ("VENDA", "gera", "MOVIMENTAÇÃO", "1:N", "Uma venda gera movimentações de saída (opcional para ajustes/perdas)."),
    ("PEDIDO DE COMPRA", "origina", "MOVIMENTAÇÃO", "1:N", "O recebimento de um pedido gera movimentações de entrada."),
]


def entity_list():
    out = []
    for label, t in ENTITY_ATTRS:
        parts = []
        for c in tables[t]:
            if (t, c["name"]) in fk_map:
                continue  # no modelo conceitual, FKs são representadas pelos relacionamentos
            n = E(c["name"])
            parts.append(f'<span class="pk">{n}</span>' if c["name"] in pks[t] else n)
        out.append(f"<p><b>{E(label)}</b> ({', '.join(parts)})</p>")
    return "\n".join(out)


def card_table():
    r = ['<table class="dd"><tr><th>Entidade</th><th>Relacionamento</th><th>Entidade</th>'
         '<th>Card.</th><th>Regra de negócio</th></tr>']
    for a, rel, b, card, txt in CARD_ROWS:
        r.append(f"<tr><td>{E(a)}</td><td><i>{E(rel)}</i></td><td>{E(b)}</td><td><b>{card}</b></td><td>{txt}</td></tr>")
    r.append("</table>")
    return "\n".join(r)


def data_dictionary():
    out = []
    order = ["usuarios", "clientes", "categorias", "produtos", "estoque", "fornecedores", "fornecedores_produtos",
             "promocoes", "promocoes_produtos", "vendas", "itens_venda", "pedidos_compra", "itens_pedido_compra",
             "movimentacoes_estoque", "auditoria"]
    for n, t in enumerate(order, 1):
        rows = []
        for c in tables[t]:
            key = []
            if c["name"] in pks.get(t, []):
                key.append("PK")
            if (t, c["name"]) in fk_map:
                key.append("FK")
            if any(u[0] == t and c["name"] in u[2].split(",") for u in uniques):
                key.append("UQ")
            dflt = c["default"] or ""
            if c["gen"]:
                dflt = "= " + c["gen"].replace("`", "")
            elif "auto_increment" in c["extra"]:
                dflt = "AUTO_INCREMENT"
            if "on update" in c["extra"].lower():
                dflt += " (ON UPDATE)"
            typ = c["type"].upper().replace(" UNSIGNED", " UNSIGNED")
            rows.append(f"<tr><td class='mono'>{E(c['name'])}</td><td class='mono'>{E(typ)}</td>"
                        f"<td>{'' if c['null'] else 'NN'}</td><td>{' '.join(key)}</td>"
                        f"<td class='mono'>{E(dflt)}</td><td>{E(col_desc(t, c))}</td></tr>")
        extras = []
        for tt, cn, cols_ in uniques:
            if tt == t:
                extras.append(f"<code>{E(cn)}</code> UNIQUE ({E(cols_)})")
        for tt, cn, clause in checks:
            if tt == t:
                extras.append(f"<code>{E(cn)}</code> CHECK {E(clause.replace('`', ''))}")
        for (ft, fc), (rt, rc, cn) in fk_map.items():
            if ft == t:
                up, de = rules.get(cn, ("", ""))
                extras.append(f"<code>{E(cn)}</code> {E(fc)} → {E(rt)}({E(rc)}) ON UPDATE {up} ON DELETE {de}")
        out.append(
            f"<div class='tbloc'><h3>4.{n} {E(t)}</h3><p class='desc'>{E(TABLE_DESC[t])}</p>"
            "<table class='dd'><tr><th style='width:20%'>Coluna</th><th style='width:22%'>Tipo</th>"
            "<th style='width:5%'>Nulo</th><th style='width:9%'>Chave</th><th style='width:17%'>Padrão</th>"
            "<th>Descrição</th></tr>" + "".join(rows) + "</table></div>"
            + ("<p class='legenda'>" + "<br>".join(extras) + "</p>" if extras else "")
        )
    return "\n".join(out)


def build():
    ntab = len(tables)
    return f"""<!DOCTYPE html><html lang="pt-BR"><head><meta charset="utf-8">
<title>Modelagem do Banco de Dados – Sistema Gerenciador de Papelaria</title><style>{CSS}</style></head><body>

<div class="capa">
  <div class="topo">UNINOVE · PROGRAMAÇÃO VISUAL · ATIVIDADE FINAL</div>
  <div>
    <h1>Sistema Gerenciador<br>de Papelaria</h1>
    <div class="sub">Documentação de Modelagem do Banco de Dados<br>MER (Modelo Conceitual) e Modelo Físico — MySQL 8.4</div>
  </div>
  <table>
    <tr><td>Disciplina</td><td>Programação Visual</td></tr>
    <tr><td>Tecnologias</td><td>C# Windows Forms · MySQL · GitHub</td></tr>
    <tr><td>Integrantes</td><td>[Nome completo – RA]<br>[Nome completo – RA]<br>[Nome completo – RA]</td></tr>
    <tr><td>Repositório</td><td>[https://github.com/usuario/papelaria]</td></tr>
    <tr><td>Data de entrega</td><td>03/12/2026</td></tr>
  </table>
</div>

<section>
<h2>1. Visão geral</h2>
<p>Este documento apresenta a modelagem do banco de dados do <b>Sistema Gerenciador de Papelaria</b>, aplicação desktop
desenvolvida em C# Windows Forms com banco de dados MySQL. A papelaria comercializa materiais escolares, de escritório,
itens de informática, livros, impressoras e cartuchos, e o sistema controla clientes, fornecedores, produtos, estoque,
compras, vendas, promoções e usuários.</p>
<h3>1.1 Escopo do banco</h3>
<ul>
  <li><b>{ntab} tabelas</b> físicas (mínimo exigido: 10), todas com chave primária e integridade referencial por chaves estrangeiras.</li>
  <li><b>4 relacionamentos muitos-para-muitos (N:N)</b> (mínimo exigido: 3): Venda ↔ Produto, Fornecedor ↔ Produto,
      Promoção ↔ Produto e Pedido de Compra ↔ Produto.</li>
  <li>Restrições de domínio com <code>CHECK</code>, <code>UNIQUE</code>, <code>NOT NULL</code> e <code>ENUM</code>.</li>
  <li>3 <i>views</i> de apoio: estoque baixo, histórico de vendas e vendas por produto.</li>
  <li>Massa de dados de teste para demonstração.</li>
</ul>
<h3>1.2 Entidades mínimas exigidas × tabelas criadas</h3>
<table class="dd">
<tr><th>Exigido no enunciado</th><th>Tabela</th><th>Exigido no enunciado</th><th>Tabela</th></tr>
<tr><td>Usuários</td><td class="mono">usuarios</td><td>ItensVenda</td><td class="mono">itens_venda</td></tr>
<tr><td>Clientes</td><td class="mono">clientes</td><td>PedidosCompra</td><td class="mono">pedidos_compra</td></tr>
<tr><td>Produtos</td><td class="mono">produtos</td><td>ItensPedidoCompra</td><td class="mono">itens_pedido_compra</td></tr>
<tr><td>Categorias</td><td class="mono">categorias</td><td>Estoque</td><td class="mono">estoque</td></tr>
<tr><td>Fornecedores</td><td class="mono">fornecedores</td><td>Promoções</td><td class="mono">promocoes</td></tr>
<tr><td>Vendas</td><td class="mono">vendas</td><td colspan="2"><i>Adicionais:</i> <span class="mono">fornecedores_produtos,
promocoes_produtos, movimentacoes_estoque, auditoria</span></td></tr>
</table>
</section>

<div class="paisagem">
<h2>2. Modelo Conceitual — Diagrama Entidade-Relacionamento (MER)</h2>
{chen_svg()}
<p class="legenda"><b>Notação de Peter Chen.</b> Retângulo = entidade · Losango = relacionamento · Elipse = atributo de
relacionamento · Cardinalidades no formato (mínimo, máximo), lidas a partir da entidade oposta. Os relacionamentos
<i>contém</i>, <i>fornece</i>, <i>aplica-se</i> e <i>inclui</i> são N:N.</p>
</div>

<section>
<h2>2. Modelo Conceitual — Entidades, atributos e cardinalidades</h2>
<h3>2.1 Entidades e atributos</h3>
<p class="legenda">Atributo identificador sublinhado. As chaves estrangeiras não aparecem no modelo conceitual, pois são
representadas pelos relacionamentos.</p>
<div class="ent-list">{entity_list()}</div>
<h3>2.2 Relacionamentos e cardinalidades</h3>
{card_table()}
</section>

<div class="paisagem">
<h2>3. Modelo Físico — Diagrama de tabelas (MySQL)</h2>
{physical_svg()}
<p class="legenda"><b>Notação pé-de-galinha.</b> PK = chave primária · FK = chave estrangeira · NN = NOT NULL ·
Linha tracejada = FK opcional (aceita NULL) · ⟂ = um · ⋔ = muitos · ○ = opcional. Tipos <span class="mono">INT</span>
de identificadores são <span class="mono">UNSIGNED</span>.</p>
</div>

<section>
<h2>4. Modelo Físico — Dicionário de dados</h2>
<p>Gerado a partir do <code>information_schema</code> do banco <code>papelaria</code> criado pelo script
<code>papelaria.sql</code>. Todas as tabelas usam o motor <b>InnoDB</b> (transações e chaves estrangeiras) e o conjunto de
caracteres <b>utf8mb4</b>.</p>
{data_dictionary()}
</section>

<section>
<h2>5. Relacionamentos N:N</h2>
<p>O enunciado exige pelo menos três relacionamentos muitos-para-muitos. O modelo possui quatro. Cada um foi
implementado com uma <b>tabela associativa</b> que recebe as chaves das duas entidades e guarda os atributos
do próprio relacionamento.</p>
<table class="dd">
<tr><th>Relacionamento</th><th>Tabela associativa</th><th>Chave</th><th>Atributos do relacionamento</th></tr>
<tr><td>Venda ↔ Produto</td><td class="mono">itens_venda</td><td>PK própria + UNIQUE(id_venda, id_produto)</td><td>quantidade, preco_unitario, desconto, subtotal (calculado)</td></tr>
<tr><td>Pedido de Compra ↔ Produto</td><td class="mono">itens_pedido_compra</td><td>PK própria + UNIQUE(id_pedido_compra, id_produto)</td><td>quantidade, custo_unitario, subtotal (calculado)</td></tr>
<tr><td>Fornecedor ↔ Produto</td><td class="mono">fornecedores_produtos</td><td>PK composta (id_fornecedor, id_produto)</td><td>preco_compra, prazo_entrega_dias</td></tr>
<tr><td>Promoção ↔ Produto</td><td class="mono">promocoes_produtos</td><td>PK composta (id_promocao, id_produto)</td><td>—</td></tr>
</table>
<p>Nas tabelas de itens foi usada uma chave primária substituta (<i>surrogate</i>) para simplificar o mapeamento das
classes Model/DAO em C#. A restrição <code>UNIQUE</code> sobre o par de chaves estrangeiras impede que o mesmo produto
apareça duas vezes na mesma venda ou no mesmo pedido.</p>

<h2 style="margin-top:22px">6. Decisões de modelagem</h2>
<h3>6.1 Normalização</h3>
<ul>
  <li><b>1FN:</b> todos os atributos são atômicos. Não há listas nem grupos repetidos: os itens de venda e de pedido
      ficam em tabelas próprias.</li>
  <li><b>2FN:</b> nas tabelas com chave composta (<code>fornecedores_produtos</code>, <code>promocoes_produtos</code>),
      os atributos não-chave dependem da chave inteira. Por exemplo, o preço de compra depende do par fornecedor+produto.</li>
  <li><b>3FN:</b> não há dependências transitivas. A categoria é uma entidade separada referenciada por FK, e os dados do
      cliente e do vendedor não são repetidos na venda.</li>
  <li><b>Desnormalizações conscientes:</b> <code>itens_venda.preco_unitario</code> guarda o preço praticado no momento da
      venda (dado histórico, que não deve mudar se o preço do produto mudar). <code>vendas.valor_total</code> e
      <code>estoque.quantidade</code> são mantidos por desempenho em consultas e relatórios, e o histórico completo fica em
      <code>movimentacoes_estoque</code>.</li>
</ul>
<h3>6.2 Estoque</h3>
<p>O saldo atual fica em <code>estoque</code> (1:1 com <code>produtos</code>), separado do cadastro, com
<code>estoque_minimo</code> para o alerta de estoque baixo (<code>vw_estoque_baixo</code>). Toda alteração de saldo gera um
registro em <code>movimentacoes_estoque</code> (ENTRADA/SAÍDA, motivo, usuário e a venda ou o pedido de origem), o que
permite rastrear e auditar o estoque. O <code>CHECK (quantidade &gt;= 0)</code> impede saldo negativo.</p>
<h3>6.3 Transações</h3>
<p>O registro de venda é executado em uma única transação (<code>BEGIN … COMMIT</code>, com <code>ROLLBACK</code> em
caso de erro), que faz quatro coisas:</p>
<ol>
  <li>insere a venda;</li>
  <li>insere os itens;</li>
  <li>dá baixa no estoque;</li>
  <li>registra as movimentações.</li>
</ol>
<p>Se o estoque for insuficiente, a restrição <code>CHECK</code> faz a operação falhar e nada é gravado. O recebimento de
pedidos de compra funciona da mesma forma.</p>
<h3>6.4 Integridade referencial</h3>
<ul>
  <li><code>ON DELETE RESTRICT</code> para entidades com histórico (produto vendido, usuário com vendas, fornecedor com
      pedidos). Esses registros são inativados pelo campo <code>ativo</code> (exclusão lógica).</li>
  <li><code>ON DELETE CASCADE</code> para dependentes sem sentido isolado: os itens de uma venda ou pedido, o estoque do
      produto e as associações N:N.</li>
  <li><code>ON DELETE SET NULL</code> para referências opcionais (cliente da venda, origem da movimentação, usuário da
      auditoria).</li>
</ul>
<h3>6.5 Segurança e outras decisões</h3>
<ul>
  <li>Senhas armazenadas como <i>hash</i> SHA-256 (<code>CHAR(64)</code>), nunca em texto puro. O acesso é controlado pelo
      <code>perfil</code> (ADMIN, GERENTE, VENDEDOR, ESTOQUISTA).</li>
  <li>Valores monetários em <code>DECIMAL</code>, nunca <code>FLOAT</code>, para evitar erros de arredondamento.</li>
  <li>CPF e CNPJ guardados só com dígitos e validados por <code>CHECK</code> com expressão regular.</li>
  <li>Os subtotais dos itens são colunas geradas (<code>GENERATED … STORED</code>), calculadas pelo próprio banco.</li>
  <li>Índices em colunas de pesquisa frequente (<code>nome</code> de clientes e produtos, datas de vendas e movimentações).</li>
  <li>Os nomes seguem um padrão: tabelas no plural em <i>snake_case</i>, PK <code>id_&lt;entidade&gt;</code> e restrições com
      prefixos <code>pk_</code>, <code>fk_</code>, <code>uq_</code>, <code>ck_</code> e <code>ix_</code>.</li>
</ul>

<h2 style="margin-top:22px">7. Criação do banco</h2>
<pre>mysql -u root -p &lt; banco/papelaria.sql</pre>
<p>O script recria o banco <code>papelaria</code> do zero. Ele cria as tabelas, restrições, índices e <i>views</i> e insere a massa de
teste. Usuários de demonstração: <code>admin</code>, <code>maria</code>, <code>joao</code> e <code>carla</code> (senhas no
cabeçalho da seção de dados do script).</p>
</section>
</body></html>"""


if __name__ == "__main__":
    HTML_OUT.write_text(build(), encoding="utf-8")
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                    f"--print-to-pdf={PDF_OUT}", HTML_OUT.as_uri()], check=True, capture_output=True)
    print("HTML:", HTML_OUT)
    print("PDF :", PDF_OUT)
