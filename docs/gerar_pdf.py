"""Gera o documento de modelagem (MER + Modelo Físico) em HTML e PDF, no padrão ABNT/UNINOVE.

O dicionário de dados é lido do próprio banco (information_schema), garantindo que o
documento corresponda exatamente ao script SQL.
Uso (PowerShell):
    $env:MYSQL_PWD = "SUA_SENHA"            # senha do root do MySQL
    $env:PAPELARIA_DB = "papelaria"         # banco criado pelo banco/papelaria.sql
    $env:PAPELARIA_PROFESSOR = "Nome"       # opcional: troca o professor (padrão: Arthur Ferreira)
    $env:PAPELARIA_REPO = "https://github.com/..."   # opcional, folha de rosto
    python docs/gerar_pdf.py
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
# banco lido para o dicionário de dados (use um banco criado pelo banco/papelaria.sql)
DB = os.environ.get("PAPELARIA_DB", "papelaria")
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
cols = query(f"""
SELECT table_name, column_name, column_type, is_nullable, column_key,
       column_default, extra, column_comment, generation_expression
FROM information_schema.columns WHERE table_schema='{DB}'
  AND table_name IN (SELECT table_name FROM information_schema.tables
                     WHERE table_schema='{DB}' AND table_type='BASE TABLE')
ORDER BY table_name, ordinal_position""")
fks = query(f"""
SELECT table_name, column_name, referenced_table_name, referenced_column_name, constraint_name
FROM information_schema.key_column_usage
WHERE table_schema='{DB}' AND referenced_table_name IS NOT NULL""")
rules = {r[0]: (r[1], r[2]) for r in query(f"""
SELECT constraint_name, update_rule, delete_rule FROM information_schema.referential_constraints
WHERE constraint_schema='{DB}'""")}
checks = query(f"""
SELECT tc.table_name, cc.constraint_name, cc.check_clause
FROM information_schema.check_constraints cc
JOIN information_schema.table_constraints tc
  ON tc.constraint_name = cc.constraint_name AND tc.constraint_schema = cc.constraint_schema
WHERE cc.constraint_schema='{DB}' ORDER BY tc.table_name""")
uniques = query(f"""
SELECT tc.table_name, tc.constraint_name, GROUP_CONCAT(k.column_name ORDER BY k.ordinal_position)
FROM information_schema.table_constraints tc
JOIN information_schema.key_column_usage k
  ON k.constraint_name = tc.constraint_name AND k.table_name = tc.table_name AND k.table_schema = tc.table_schema
WHERE tc.table_schema='{DB}' AND tc.constraint_type='UNIQUE'
GROUP BY tc.table_name, tc.constraint_name""")
pks = {}
for t, c, *_ in query(f"""
SELECT k.table_name, k.column_name FROM information_schema.key_column_usage k
WHERE k.table_schema='{DB}' AND k.constraint_name='PRIMARY' ORDER BY k.ordinal_position"""):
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
    "combos": "Combos e kits: conjunto de produtos vendido por um preço especial (diferencial).",
    "combos_produtos": "Associativa N:N Combo ↔ Produto: produtos e quantidades que formam o combo.",
    "vendas_combos": "Associativa N:N Venda ↔ Combo: combos vendidos em cada venda e o preço praticado.",
    "versao_sistema": "Versão atual do banco (linha única), usada pelo versionamento automático do sistema.",
    "versao_sistema_historico": "Registro de cada versão do banco aplicada pelo sistema, com resultado e duração.",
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


# descrições que dependem da tabela (mesmo nome de coluna com outro significado)
COL_DESC_T = {
    ("versao_sistema", "id"): "Identificador da linha única (sempre 1)",
    ("versao_sistema", "maior"): "Número MAIOR da versão (mudança grande)",
    ("versao_sistema", "menor"): "Número MENOR da versão (funcionalidade nova)",
    ("versao_sistema", "correcao"): "Número de CORREÇÃO da versão (ajuste)",
    ("versao_sistema", "atualizado_em"): "Data/hora da última atualização do banco",
    ("versao_sistema_historico", "versao"): "Versão aplicada (ex.: 1.1.0)",
    ("combos", "nome"): "Nome do combo (único)",
    ("combos", "ativo"): "Indica se o combo aparece na venda (exclusão lógica)",
    ("combos_produtos", "quantidade"): "Unidades do produto em um combo",
    ("vendas_combos", "quantidade"): "Quantidade de combos vendidos",
    ("versao_sistema_historico", "descricao"): "O que a versão alterou no banco",
    ("versao_sistema_historico", "sucesso"): "Indica se a versão foi aplicada sem erro",
    ("versao_sistema_historico", "erro"): "Mensagem de erro, quando houver",
    ("versao_sistema_historico", "tempo_ms"): "Duração da execução em milissegundos",
    ("versao_sistema_historico", "executado_em"): "Data/hora da execução",
}


def col_desc(t, c):
    if (t, c["name"]) in COL_DESC_T:
        return COL_DESC_T[(t, c["name"])]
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
    "COMBO": (150, 290),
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
     [("quantidade", (690, 222)), ("preço_unitário", (705, 268)), ("desconto", (690, 314))]),
    ("vende", "VENDA", "(0,N)", "COMBO", "(0,N)", (315, 205), None,
     [("quantidade", (75, 205)), ("preço_unitário", (70, 168))]),
    ("compõe", "COMBO", "(0,N)", "PRODUTO", "(1,N)", (385, 345), None, [("quantidade", (500, 330))]),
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
    "vendas_combos": (330, 810), "combos": (640, 810), "combos_produtos": (950, 810),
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
    ("vendas_combos", "id_venda"): [(330, 850), (300, 850), (300, 60), (330, 60)],
    ("combos_produtos", "id_produto"): [(1068, 810), (1068, 790), (912, 790), (912, 230), (876, 230)],
}


def physical_svg():
    W, H = 1520, 950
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
# 3) DOCUMENTO (formatação ABNT NBR 14724 / padrão UNINOVE)
# ============================================================================
AUTOR = "LUCAS BARRETO OLIMPIO"
RA = "924100328"
PROFESSOR = os.environ.get("PAPELARIA_PROFESSOR", "Arthur Ferreira")
DISCIPLINA = "Programação Visual"
CURSO = "Bacharelado em Ciência da Computação"
UNIDADE = "Campus Memorial"
PERIODO = "Segundo Semestre de 2026"
TITULO = "SISTEMA GERENCIADOR DE PAPELARIA"
SUBTITULO = "MODELAGEM DO BANCO DE DADOS: MER E MODELO FÍSICO"
REPOSITORIO = os.environ.get("PAPELARIA_REPO", "https://github.com/LucasOlimpio2314/papelaria-gerenciador")
LOGO = (DOCS / "uninove.png").as_uri()

CSS = """
@page { size: A4; margin: 30mm 20mm 20mm 30mm; }
@page txt {
  @top-right { content: counter(page); font-family: "Times New Roman", serif; font-size: 10pt;
               vertical-align: top; padding-top: 20mm; }
}
@page paisagem {
  size: A4 landscape; margin: 25mm 20mm 20mm 25mm;
  @top-right { content: counter(page); font-family: "Times New Roman", serif; font-size: 10pt;
               vertical-align: top; padding-top: 12mm; }
}
* { box-sizing: border-box; }
html { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
body { font-family: "Times New Roman", Times, serif; font-size: 12pt; line-height: 1.5; color: #000;
       margin: 0; text-align: justify; hyphens: auto; }
p { margin: 0; text-indent: 1.25cm; orphans: 2; widows: 2; }
b, strong { font-weight: bold; }
code, .mono { font-family: "Courier New", Courier, monospace; font-size: 10pt; }
ul, ol { margin: 0 0 0 1.25cm; padding-left: 0.6cm; }
li { margin: 0; }

/* ---- pré-textuais ---- */
.folha { height: 247mm; position: relative; text-align: center; break-after: page; }
.folha p { text-indent: 0; }
.bloco { position: absolute; left: 0; right: 0; }
.capa .logo { width: 38mm; margin: 0 auto 2mm; display: block; }
.caps { text-transform: uppercase; }
.negrito { font-weight: bold; }
.espaco-antes { margin-top: 12pt; }
.nomes p { display: flex; justify-content: space-between; margin: 0 0 0 1.5cm; }
.natureza { margin-left: 8cm; text-align: justify; line-height: 1.0; }
.natureza p { margin-bottom: 4pt; text-align: left; }
.natureza p:first-child { text-align: justify; }
.paragrafo { text-align: justify; text-indent: 1.25cm !important; line-height: 1.5; }
.direita { text-align: right; }
.assinatura { margin: 14mm 0 0 auto; width: 8cm; border-top: 1px solid #000; padding-top: 2pt; text-align: right; }
.pre { break-before: page; }
.pre h1 { text-align: center; }
.resumo p { text-indent: 0; line-height: 1.0; }
.palavras { margin-top: 12pt; }

/* ---- títulos ---- */
h1, h2, h3, h6 { font-size: 12pt; font-weight: bold; margin: 0; line-height: 1.5; text-align: left; break-after: avoid; }
h1 { text-transform: uppercase; margin-bottom: 18pt; }
.txt { page: txt; }
.txt h1 { break-before: page; }
h2 { margin: 18pt 0 12pt; }
h3 { font-weight: normal; font-style: italic; margin: 12pt 0 6pt; }

/* ---- listas e sumário ---- */
.item { display: flex; align-items: baseline; text-indent: 0; line-height: 1.5; text-align: left; }
.item .rot { max-width: 85%; }
.item .pontos { flex: 1; border-bottom: 1.2px dotted #000; margin: 0 3pt; transform: translateY(-3pt); }
.item.n1 { font-weight: bold; text-transform: uppercase; }
.item.n2 { padding-left: 0; }
.siglas { border-collapse: collapse; }
.siglas td { padding: 0 12pt 0 0; vertical-align: top; line-height: 1.5; text-align: left; }

/* ---- ilustrações e quadros ---- */
h6.cap { font-weight: normal; line-height: 1.0; margin: 12pt 0 4pt; text-align: center; }
.fonte { font-size: 10pt; line-height: 1.0; text-indent: 0; margin: 4pt 0 12pt; text-align: left; }
.nota { font-size: 10pt; line-height: 1.0; text-indent: 0; margin: -8pt 0 12pt; text-align: justify; }
.quadro { break-inside: auto; }
table.q { width: 100%; border-collapse: collapse; font-size: 10pt; line-height: 1.15; text-align: left;
          table-layout: fixed; overflow-wrap: break-word; }
table.q .mono { overflow-wrap: anywhere; }
.nota, .referencias p, .item .rot { overflow-wrap: anywhere; }
.desc-tabela { margin-top: 12pt; break-after: avoid; }
table.q th, table.q td { border: 0.6pt solid #000; padding: 2pt 4pt; vertical-align: top; }
table.q th { font-weight: bold; background: #ededed; }
table.q tr { break-inside: avoid; }
table.q thead { display: table-header-group; }
table.q td.mono, table.q .mono { font-size: 8pt; }
.paisagem { page: paisagem; break-before: page; break-after: page; }
.paisagem h6.cap { margin-top: 0; }
.diagram { width: 100%; height: auto; max-height: 132mm; display: block; }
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
.referencias p { text-indent: 0; text-align: left; line-height: 1.0; margin-bottom: 12pt; }
.pk { text-decoration: underline; font-weight: bold; }
"""

ENTITY_ATTRS = [
    ("USUÁRIO", "usuarios"), ("CLIENTE", "clientes"), ("CATEGORIA", "categorias"), ("PRODUTO", "produtos"),
    ("ESTOQUE", "estoque"), ("FORNECEDOR", "fornecedores"), ("PROMOÇÃO", "promocoes"), ("VENDA", "vendas"),
    ("PEDIDO DE COMPRA", "pedidos_compra"), ("MOVIMENTAÇÃO DE ESTOQUE", "movimentacoes_estoque"),
    ("AUDITORIA", "auditoria"), ("COMBO", "combos"),
]

CARD_ROWS = [
    ("CLIENTE", "realiza", "VENDA", "1:N", "Um cliente realiza zero ou mais vendas; uma venda pode não ter cliente identificado (consumidor)."),
    ("USUÁRIO", "registra", "VENDA", "1:N", "Toda venda é registrada por exatamente um usuário (vendedor)."),
    ("USUÁRIO", "gera", "AUDITORIA", "1:N", "Cada operação auditada pode estar associada a um usuário."),
    ("VENDA", "contém", "PRODUTO", "N:N", "Uma venda contém um ou mais produtos; um produto aparece em várias vendas (itens_venda)."),
    ("FORNECEDOR", "fornece", "PRODUTO", "N:N", "Um fornecedor fornece vários produtos e um produto pode ter vários fornecedores (fornecedores_produtos)."),
    ("PROMOÇÃO", "aplica-se", "PRODUTO", "N:N", "Uma promoção abrange vários produtos e um produto participa de várias promoções (promocoes_produtos)."),
    ("PEDIDO DE COMPRA", "inclui", "PRODUTO", "N:N", "Um pedido inclui um ou mais produtos; um produto aparece em vários pedidos (itens_pedido_compra)."),
    ("COMBO", "compõe", "PRODUTO", "N:N", "Um combo é formado por um ou mais produtos; um produto pode fazer parte de vários combos (combos_produtos)."),
    ("VENDA", "vende", "COMBO", "N:N", "Uma venda pode incluir vários combos e um combo é vendido em várias vendas (vendas_combos)."),
    ("CATEGORIA", "classifica", "PRODUTO", "1:N", "Todo produto pertence a exatamente uma categoria."),
    ("PRODUTO", "possui", "ESTOQUE", "1:1", "Cada produto possui exatamente um registro de saldo de estoque."),
    ("FORNECEDOR", "recebe", "PEDIDO DE COMPRA", "1:N", "Cada pedido de compra é emitido para um único fornecedor."),
    ("USUÁRIO", "emite", "PEDIDO DE COMPRA", "1:N", "Cada pedido de compra é emitido por um usuário."),
    ("PRODUTO", "movimenta", "MOVIMENTAÇÃO", "1:N", "Cada movimentação de estoque refere-se a um único produto."),
    ("USUÁRIO", "executa", "MOVIMENTAÇÃO", "1:N", "Toda movimentação é executada por um usuário."),
    ("VENDA", "gera", "MOVIMENTAÇÃO", "1:N", "Uma venda gera movimentações de saída (opcional para ajustes e perdas)."),
    ("PEDIDO DE COMPRA", "origina", "MOVIMENTAÇÃO", "1:N", "O recebimento de um pedido gera movimentações de entrada."),
]

DD_ORDER = ["usuarios", "clientes", "categorias", "produtos", "estoque", "fornecedores", "fornecedores_produtos",
            "promocoes", "promocoes_produtos", "vendas", "itens_venda", "pedidos_compra", "itens_pedido_compra",
            "movimentacoes_estoque", "auditoria", "combos", "combos_produtos", "vendas_combos",
            "versao_sistema", "versao_sistema_historico"]

DD_TITULO = {
    "usuarios": "usuários do sistema", "clientes": "clientes", "categorias": "categorias de produtos",
    "produtos": "catálogo de produtos", "estoque": "saldo de estoque", "fornecedores": "fornecedores",
    "fornecedores_produtos": "associativa fornecedor e produto", "promocoes": "promoções",
    "promocoes_produtos": "associativa promoção e produto", "vendas": "vendas",
    "itens_venda": "associativa venda e produto", "pedidos_compra": "pedidos de compra",
    "itens_pedido_compra": "associativa pedido e produto", "movimentacoes_estoque": "movimentações de estoque",
    "auditoria": "auditoria de operações", "combos": "combos e kits",
    "combos_produtos": "associativa combo e produto", "vendas_combos": "associativa venda e combo",
    "versao_sistema": "versão atual do banco",
    "versao_sistema_historico": "histórico de versões aplicadas",
}

SIGLAS = [
    ("ABNT", "Associação Brasileira de Normas Técnicas"), ("CNPJ", "Cadastro Nacional da Pessoa Jurídica"),
    ("CPF", "Cadastro de Pessoas Físicas"), ("CRUD", "Create, Read, Update, Delete"),
    ("DAO", "Data Access Object (objeto de acesso a dados)"), ("DER", "Diagrama Entidade-Relacionamento"),
    ("EAN", "European Article Number (código de barras)"), ("FK", "Foreign Key (chave estrangeira)"),
    ("FN", "Forma Normal"), ("MER", "Modelo Entidade-Relacionamento"), ("NN", "Not Null (preenchimento obrigatório)"),
    ("PK", "Primary Key (chave primária)"), ("SGBD", "Sistema Gerenciador de Banco de Dados"),
    ("SHA", "Secure Hash Algorithm"), ("SQL", "Structured Query Language"), ("UF", "Unidade Federativa"),
    ("UQ", "Unique (valor único)"),
]


class Doc:
    """Monta o documento registrando títulos, figuras e quadros para o sumário e as listas."""

    def __init__(self, paginas=None):
        self.paginas = paginas or {}
        self.sumario, self.figuras, self.quadros = [], [], []
        self.n = 0

    def _id(self):
        self.n += 1
        return f"h{self.n}"

    def pg(self, hid):
        return str(self.paginas.get(hid, "00"))

    def secao(self, nivel, numero, titulo):
        hid = self._id()
        rot = f"{numero} {titulo}" if numero else titulo
        self.sumario.append((nivel, rot, hid))
        return f'<h{nivel} id="{hid}">{E(rot)}</h{nivel}>'

    def titulo_pre(self, titulo):
        return f'<h1 id="{self._id()}">{E(titulo)}</h1>'

    def legenda(self, tipo, titulo):
        hid = self._id()
        lista = self.figuras if tipo == "Figura" else self.quadros
        lista.append((f"{tipo} {len(lista) + 1} – {titulo}", hid))
        return f'<h6 class="cap" id="{hid}">{tipo} {len(lista)} – {E(titulo)}</h6>'

    def item(self, rot, hid, cls=""):
        return (f'<div class="item {cls}"><span class="rot">{E(rot)}</span><span class="pontos"></span>'
                f'<span>{self.pg(hid)}</span></div>')


FONTE = '<p class="fonte">Fonte: elaborado pelo autor (2026).</p>'


def quadro(doc, titulo, cabecalho, linhas, larguras=None, nota=""):
    ths = "".join(f'<th{f" style=width:{larguras[i]}" if larguras else ""}>{h}</th>' for i, h in enumerate(cabecalho))
    trs = "".join("<tr>" + "".join(f"<td>{c}</td>" for c in l) + "</tr>" for l in linhas)
    return (f'<div class="quadro">{doc.legenda("Quadro", titulo)}<table class="q"><thead><tr>{ths}</tr></thead>'
            f'<tbody>{trs}</tbody></table>{FONTE}' + (f'<p class="nota">{nota}</p>' if nota else "") + "</div>")


def entity_rows():
    out = []
    for label, t in ENTITY_ATTRS:
        parts = []
        for c in tables[t]:
            if (t, c["name"]) in fk_map:
                continue  # no modelo conceitual, FKs são representadas pelos relacionamentos
            n = E(c["name"])
            parts.append(f'<span class="pk">{n}</span>' if c["name"] in pks[t] else n)
        out.append([f"<b>{E(label)}</b>", ", ".join(parts)])
    return out


def dd_quadros(doc):
    out = []
    for t in DD_ORDER:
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
            rows.append([f"<span class='mono'>{E(c['name'])}</span>", f"<span class='mono'>{E(c['type'].upper())}</span>",
                         "" if c["null"] else "NN", " ".join(key), f"<span class='mono'>{E(dflt)}</span>",
                         E(col_desc(t, c))])
        extras = []
        for tt, cn, cols_ in uniques:
            if tt == t:
                extras.append(f"{E(cn)}: UNIQUE ({E(cols_)})")
        for tt, cn, clause in checks:
            if tt == t:
                extras.append(f"{E(cn)}: CHECK {E(clause.replace('`', '').replace(chr(92), '').replace('_utf8mb4', ''))}")
        for (ft, fc), (rt, rc, cn) in fk_map.items():
            if ft == t:
                up, de = rules.get(cn, ("", ""))
                extras.append(f"{E(cn)}: {E(fc)} → {E(rt)}({E(rc)}), ON UPDATE {up}, ON DELETE {de}")
        nota = ("Restrições: " + "; ".join(extras) + ".") if extras else ""
        out.append(f'<p class="desc-tabela">{E(TABLE_DESC[t])}</p>')
        out.append(quadro(doc, f"Tabela {t}: {DD_TITULO[t]}",
                          ["Coluna", "Tipo", "Nulo", "Chave", "Padrão", "Descrição"], rows,
                          ["18%", "19%", "7%", "8%", "17%", "31%"], nota))
    return "\n".join(out)


def corpo(doc):
    ntab = len(tables)
    s = []
    a = s.append
    a('<div class="txt">')
    # 1 ---------------------------------------------------------------------
    a(doc.secao(1, "1", "INTRODUÇÃO"))
    a(f"""<p>Este documento apresenta a modelagem do banco de dados do Sistema Gerenciador de Papelaria, aplicação desktop
desenvolvida em C# Windows Forms com banco de dados MySQL como atividade final da disciplina de {DISCIPLINA}. A papelaria
comercializa materiais escolares e de escritório, itens de informática, livros, cadernos, canetas, impressoras e cartuchos,
e o sistema controla clientes, fornecedores, produtos, estoque, compras, vendas, promoções, combos e usuários.</p>
<p>São apresentados o modelo conceitual, por meio do Modelo Entidade-Relacionamento (MER) na notação de Chen (CHEN, 1976),
e o modelo físico implementado no MySQL 8.4, com o diagrama de tabelas, o dicionário de dados, as chaves, as restrições e
as decisões de modelagem adotadas (ELMASRI; NAVATHE, 2018; HEUSER, 2009). O dicionário de dados foi gerado a partir do
próprio banco criado pelo script <code>banco/papelaria.sql</code>, o que garante que o documento corresponda exatamente
ao que está implementado.</p>
<p>O banco possui {ntab} tabelas físicas, acima do mínimo de 10 exigido, todas com chave primária e integridade
referencial por chaves estrangeiras. São seis relacionamentos muitos-para-muitos (N:N), acima do mínimo de três:
Venda e Produto, Fornecedor e Produto, Promoção e Produto, Pedido de Compra e Produto, Combo e Produto, e Venda e
Combo. O banco conta ainda com
restrições de domínio (<code>CHECK</code>, <code>UNIQUE</code>, <code>NOT NULL</code> e <code>ENUM</code>), três
<i>views</i> de apoio às consultas e massa de dados para demonstração. O Quadro 1 relaciona as entidades mínimas
exigidas no enunciado às tabelas criadas.</p>""")
    exig = [("Usuários", "usuarios"), ("Clientes", "clientes"), ("Produtos", "produtos"), ("Categorias", "categorias"),
            ("Fornecedores", "fornecedores"), ("Vendas", "vendas"), ("ItensVenda", "itens_venda"),
            ("PedidosCompra", "pedidos_compra"), ("ItensPedidoCompra", "itens_pedido_compra"), ("Estoque", "estoque"),
            ("Promoções", "promocoes")]
    linhas = [[e, f"<span class='mono'>{t}</span>"] for e, t in exig]
    linhas.append(["<i>Tabelas adicionais</i>", "<span class='mono'>fornecedores_produtos, promocoes_produtos, "
                   "movimentacoes_estoque, auditoria, combos, combos_produtos, vendas_combos, versao_sistema, "
                   "versao_sistema_historico</span>"])
    a(quadro(doc, "Entidades mínimas exigidas e tabelas criadas", ["Entidade exigida", "Tabela no banco"], linhas,
             ["35%", "65%"]))

    # 2 ---------------------------------------------------------------------
    a(doc.secao(1, "2", "MODELO CONCEITUAL"))
    a("""<p>O modelo conceitual descreve os dados do negócio sem depender do SGBD. Foram identificadas doze entidades e
dezessete relacionamentos, representados no Diagrama Entidade-Relacionamento (DER) da Figura 1, na notação de Peter Chen:
retângulos para entidades, losangos para relacionamentos e elipses para atributos de relacionamento. As cardinalidades
estão no formato (mínimo, máximo) e são lidas a partir da entidade oposta.</p>""")
    a(doc.secao(2, "2.1", "Diagrama entidade-relacionamento"))
    a("""<p>A Figura 1, apresentada na página seguinte em orientação paisagem para melhor leitura, mostra o modelo completo.
Os relacionamentos <i>contém</i>, <i>fornece</i>, <i>aplica-se</i>, <i>inclui</i>, <i>compõe</i> e <i>vende</i> são do
tipo N:N e, com exceção de <i>aplica-se</i>, possuem atributos próprios, como quantidade e preço, que no modelo físico passam a ser colunas das tabelas associativas.</p>""")
    a('</div><div class="paisagem">')
    a(doc.legenda("Figura", "Diagrama entidade-relacionamento (notação de Chen)"))
    a(chen_svg())
    a(FONTE)
    a('</div><div class="txt">')
    a(doc.secao(2, "2.2", "Entidades e atributos"))
    a("""<p>O Quadro 2 lista as entidades e seus atributos. O atributo identificador aparece sublinhado. As chaves
estrangeiras não aparecem no modelo conceitual, pois são representadas pelos relacionamentos.</p>""")
    a(quadro(doc, "Entidades e atributos do modelo conceitual", ["Entidade", "Atributos"], entity_rows(), ["26%", "74%"]))
    a(doc.secao(2, "2.3", "Relacionamentos e cardinalidades"))
    a("""<p>O Quadro 3 descreve cada relacionamento, sua cardinalidade máxima e a regra de negócio que a justifica.</p>""")
    a(quadro(doc, "Relacionamentos e cardinalidades",
             ["Entidade", "Relação", "Entidade", "Card.", "Regra de negócio"],
             [[E(x), f"<i>{E(r)}</i>", E(y), f"<b>{c}</b>", E(t)] for x, r, y, c, t in CARD_ROWS],
             ["21%", "13%", "21%", "8%", "37%"]))

    # 3 ---------------------------------------------------------------------
    a(doc.secao(1, "3", "MODELO FÍSICO"))
    a(f"""<p>O modelo físico foi implementado no MySQL 8.4 com o motor de armazenamento InnoDB, que oferece transações e
chaves estrangeiras, e com o conjunto de caracteres utf8mb4 (ORACLE, 2026). Cada entidade do modelo conceitual tornou-se
uma tabela; cada relacionamento N:N tornou-se uma tabela associativa; e os relacionamentos 1:N e 1:1 foram
implementados por chaves estrangeiras no lado "muitos" ou no lado dependente. No total são {ntab} tabelas.</p>""")
    a(doc.secao(2, "3.1", "Diagrama de tabelas"))
    a("""<p>A Figura 2 apresenta as tabelas, suas colunas e as ligações entre chaves estrangeiras e primárias, na notação
pé-de-galinha. As tabelas <code>versao_sistema</code> e <code>versao_sistema_historico</code> são de controle técnico,
não se relacionam com as demais e por isso não aparecem no diagrama; elas estão descritas na seção 3.5.</p>""")
    a('</div><div class="paisagem">')
    a(doc.legenda("Figura", "Diagrama do modelo físico (notação pé-de-galinha)"))
    a(physical_svg())
    a(FONTE)
    a("""<p class="nota">Nota: PK = chave primária; FK = chave estrangeira; NN = NOT NULL; linha tracejada = chave
estrangeira opcional (aceita nulo); traço = um; pé-de-galinha = muitos; círculo = opcional. Os identificadores do tipo
INT são UNSIGNED.</p>""")
    a('</div><div class="txt">')
    a(doc.secao(2, "3.2", "Dicionário de dados"))
    a("""<p>Os quadros a seguir descrevem cada tabela: nome e tipo das colunas, obrigatoriedade (NN), chaves (PK, FK e UQ),
valor padrão e descrição. Abaixo de cada quadro estão as restrições declaradas na tabela, com as ações de atualização e
exclusão das chaves estrangeiras. Os dados foram extraídos do <code>information_schema</code> do banco criado pelo
script.</p>""")
    a(dd_quadros(doc))
    a(doc.secao(2, "3.3", "Relacionamentos muitos-para-muitos"))
    a(f"""<p>Cada relacionamento N:N foi implementado com uma tabela associativa que recebe as chaves das duas entidades e
guarda os atributos do próprio relacionamento, conforme o Quadro {4 + len(DD_ORDER)}. Nas tabelas de itens foi usada uma chave primária
substituta para simplificar o mapeamento das classes Model e DAO em C#; a restrição <code>UNIQUE</code> sobre o par de
chaves estrangeiras impede que o mesmo produto apareça duas vezes na mesma venda ou no mesmo pedido.</p>""")
    a(quadro(doc, "Relacionamentos N:N e tabelas associativas",
             ["Relacionamento", "Tabela associativa", "Chave", "Atributos do relacionamento"],
             [["Venda e Produto", "<span class='mono'>itens_venda</span>", "PK própria + UNIQUE (id_venda, id_produto)",
               "quantidade, preco_unitario, desconto, subtotal (calculado)"],
              ["Pedido de Compra e Produto", "<span class='mono'>itens_pedido_compra</span>",
               "PK própria + UNIQUE (id_pedido_compra, id_produto)", "quantidade, custo_unitario, subtotal (calculado)"],
              ["Fornecedor e Produto", "<span class='mono'>fornecedores_produtos</span>",
               "PK composta (id_fornecedor, id_produto)", "preco_compra, prazo_entrega_dias"],
              ["Promoção e Produto", "<span class='mono'>promocoes_produtos</span>",
               "PK composta (id_promocao, id_produto)", "—"],
              ["Combo e Produto", "<span class='mono'>combos_produtos</span>",
               "PK composta (id_combo, id_produto)", "quantidade"],
              ["Venda e Combo", "<span class='mono'>vendas_combos</span>",
               "PK composta (id_venda, id_combo)", "quantidade, preco_unitario"]],
             ["22%", "24%", "27%", "27%"]))
    a(doc.secao(2, "3.4", "Views de consulta"))
    a(f"""<p>Três <i>views</i> simplificam as consultas mais usadas pelo sistema, conforme o Quadro {5 + len(DD_ORDER)}.</p>""")
    a(quadro(doc, "Views do banco de dados", ["View", "Finalidade"],
             [["<span class='mono'>vw_estoque_baixo</span>",
               "Produtos ativos cuja quantidade em estoque está igual ou abaixo do estoque mínimo, com categoria e localização."],
              ["<span class='mono'>vw_historico_vendas</span>",
               "Vendas com cliente (ou “Consumidor”), vendedor, forma de pagamento, valores, situação e quantidade de itens."],
              ["<span class='mono'>vw_vendas_por_produto</span>",
               "Quantidade vendida e faturamento de cada produto, considerando apenas vendas concluídas."]],
             ["32%", "68%"]))
    a(doc.secao(2, "3.5", "Controle de versão do banco"))
    a("""<p>A tabela <code>versao_sistema</code> guarda, em uma única linha, a versão atual do banco no formato
MAIOR.MENOR.CORREÇÃO. Ao ser aberto, o sistema compara essa versão com a versão definida no código e executa, em ordem e
dentro de uma transação, as atualizações que faltam; cada execução é registrada em
<code>versao_sistema_historico</code>, com o resultado e a duração. Assim, o banco pode ser criado do zero pelo próprio
sistema e evoluir sem perda de dados. O script <code>banco/papelaria.sql</code> já entrega o banco na versão 1.1.0.</p>""")
    a(doc.secao(2, "3.6", "Combos e kits"))
    a("""<p>O combo (ou kit) é um conjunto de produtos vendido por um preço especial. A tabela <code>combos</code> guarda o
nome e o preço do combo, e a associativa <code>combos_produtos</code> guarda quais produtos e quantas unidades de cada
um formam o combo. Na venda, o combo é aberto nos produtos que o compõem: cada produto entra em <code>itens_venda</code>
com a baixa normal no estoque, e a diferença entre o preço normal e o preço do combo é repartida como desconto entre
eles, na proporção do preço de cada um. A associativa <code>vendas_combos</code> registra quais combos foram vendidos e
por qual preço. Assim o controle de estoque e os relatórios por produto continuam corretos sem que o combo precise de
estoque próprio.</p>""")

    # 4 ---------------------------------------------------------------------
    a(doc.secao(1, "4", "DECISÕES DE MODELAGEM"))
    a("""<p>Esta seção registra as principais decisões tomadas durante a modelagem e suas justificativas.</p>""")
    a(doc.secao(2, "4.1", "Normalização"))
    a("""<p>O modelo foi normalizado até a terceira forma normal (ELMASRI; NAVATHE, 2018):</p>
<ul>
  <li><b>1FN:</b> todos os atributos são atômicos; não há listas nem grupos repetidos, e os itens de venda e de pedido
      ficam em tabelas próprias;</li>
  <li><b>2FN:</b> nas tabelas com chave composta (<code>fornecedores_produtos</code>, <code>promocoes_produtos</code>,
      <code>combos_produtos</code> e <code>vendas_combos</code>),
      os atributos não chave dependem da chave inteira; por exemplo, o preço de compra depende do par fornecedor e
      produto;</li>
  <li><b>3FN:</b> não há dependências transitivas; a categoria é uma entidade separada referenciada por chave
      estrangeira, e os dados do cliente e do vendedor não são repetidos na venda.</li>
</ul>
<p>Algumas redundâncias foram mantidas de forma consciente. O campo <code>itens_venda.preco_unitario</code> guarda o
preço praticado no momento da venda, dado histórico que não deve mudar quando o preço do produto mudar. Os campos
<code>vendas.valor_total</code> e <code>estoque.quantidade</code> são mantidos por desempenho nas consultas e nos
relatórios, e o histórico completo fica em <code>movimentacoes_estoque</code>.</p>""")
    a(doc.secao(2, "4.2", "Estoque"))
    a("""<p>O saldo atual fica na tabela <code>estoque</code>, em relacionamento 1:1 com <code>produtos</code>, separado do
cadastro, com o campo <code>estoque_minimo</code> para o alerta de estoque baixo. Toda alteração de saldo gera um
registro em <code>movimentacoes_estoque</code>, com tipo (entrada ou saída), motivo, usuário e a venda ou o pedido de
origem, o que permite rastrear e auditar o estoque. A restrição <code>CHECK (quantidade &gt;= 0)</code> impede saldo
negativo.</p>""")
    a(doc.secao(2, "4.3", "Transações"))
    a("""<p>O registro de uma venda é executado em uma única transação, confirmada com <code>COMMIT</code> ou desfeita com
<code>ROLLBACK</code> em caso de erro. Dentro dela o sistema insere a venda, insere os itens, dá baixa no estoque e
registra as movimentações e os combos vendidos. Se o estoque for insuficiente, a restrição <code>CHECK</code> faz a operação falhar e nada é
gravado. O cancelamento de venda e as movimentações manuais de estoque seguem o mesmo princípio.</p>""")
    a(doc.secao(2, "4.4", "Integridade referencial"))
    a("""<p>As ações das chaves estrangeiras foram escolhidas conforme o significado de cada vínculo:</p>
<ul>
  <li><code>ON DELETE RESTRICT</code> para entidades com histórico, como produto vendido, usuário com vendas e
      fornecedor com pedidos; esses registros são inativados pelo campo <code>ativo</code> (exclusão lógica);</li>
  <li><code>ON DELETE CASCADE</code> para dependentes sem sentido isolado: os itens de uma venda ou pedido, o estoque do
      produto e as associações N:N;</li>
  <li><code>ON DELETE SET NULL</code> para referências opcionais: cliente da venda, origem da movimentação e usuário da
      auditoria.</li>
</ul>""")
    a(doc.secao(2, "4.5", "Segurança e padronização"))
    a("""<ul>
  <li>Senhas armazenadas como <i>hash</i> SHA-256 (<code>CHAR(64)</code>), nunca em texto puro; o acesso às telas é
      controlado pelo perfil do usuário (ADMIN, GERENTE, VENDEDOR ou ESTOQUISTA);</li>
  <li>valores monetários em <code>DECIMAL</code>, nunca em <code>FLOAT</code>, para evitar erros de arredondamento;</li>
  <li>CPF e CNPJ guardados apenas com dígitos e validados por <code>CHECK</code> com expressão regular;</li>
  <li>subtotais dos itens calculados pelo próprio banco, com colunas geradas (<code>GENERATED ... STORED</code>);</li>
  <li>índices nas colunas de pesquisa frequente, como nome de clientes e produtos e datas de vendas e movimentações;</li>
  <li>nomes padronizados: tabelas no plural em <i>snake_case</i>, chave primária <code>id_&lt;entidade&gt;</code> e
      restrições com os prefixos <code>pk_</code>, <code>fk_</code>, <code>uq_</code>, <code>ck_</code> e
      <code>ix_</code>.</li>
</ul>""")

    # 5 ---------------------------------------------------------------------
    a(doc.secao(1, "5", "CRIAÇÃO DO BANCO"))
    a("""<p>O banco pode ser criado de duas formas. Na primeira, executa-se o script completo, que recria o banco
<code>papelaria</code> do zero com tabelas, restrições, índices, <i>views</i> e massa de dados para demonstração:</p>
<p><code>mysql -u root -p &lt; banco/papelaria.sql</code></p>
<p>Na segunda, basta abrir o sistema com um banco vazio: o controle de versão descrito na seção 3.5 cria o banco, as
tabelas, as <i>views</i> e o usuário administrador automaticamente. Os usuários de demonstração do script são
<code>admin</code>, <code>maria</code>, <code>joao</code> e <code>carla</code>, cujas senhas estão no cabeçalho da seção
de dados do script.</p>""")

    # 6 ---------------------------------------------------------------------
    a(doc.secao(1, "6", "CONSIDERAÇÕES FINAIS"))
    a(f"""<p>A modelagem apresentada atende aos requisitos da atividade: {ntab} tabelas, seis relacionamentos N:N,
chaves primárias e estrangeiras em todas as tabelas, restrições de domínio e massa de dados para demonstração. As
decisões de normalização, de integridade referencial e de uso de transações garantem que o banco permaneça coerente
mesmo diante de falhas, e o histórico de movimentações e a auditoria permitem rastrear todas as operações
relevantes.</p>
<p>A separação entre o saldo de estoque e o histórico de movimentações, o versionamento automático do banco e a
padronização de nomes facilitam a manutenção e a evolução do sistema, permitindo acrescentar novas funcionalidades sem
reestruturar o modelo existente.</p>""")

    # Referências ------------------------------------------------------------
    a(doc.secao(1, "", "REFERÊNCIAS"))
    a("""<div class="referencias">
<p>ASSOCIAÇÃO BRASILEIRA DE NORMAS TÉCNICAS. <b>NBR 14724</b>: informação e documentação: trabalhos acadêmicos:
apresentação. Rio de Janeiro: ABNT, 2011.</p>
<p>ASSOCIAÇÃO BRASILEIRA DE NORMAS TÉCNICAS. <b>NBR 6023</b>: informação e documentação: referências: elaboração. Rio de
Janeiro: ABNT, 2018.</p>
<p>CHEN, Peter Pin-Shan. The entity-relationship model: toward a unified view of data. <b>ACM Transactions on Database
Systems</b>, New York, v. 1, n. 1, p. 9-36, 1976.</p>
<p>ELMASRI, Ramez; NAVATHE, Shamkant B. <b>Sistemas de banco de dados</b>. 7. ed. São Paulo: Pearson, 2018.</p>
<p>HEUSER, Carlos Alberto. <b>Projeto de banco de dados</b>. 6. ed. Porto Alegre: Bookman, 2009.</p>
<p>MICROSOFT. <b>Documentação do Windows Forms para .NET</b>. Disponível em:
https://learn.microsoft.com/pt-br/dotnet/desktop/winforms/. Acesso em: 2 dez. 2026.</p>
<p>ORACLE. <b>MySQL 8.4 Reference Manual</b>. 2026. Disponível em: https://dev.mysql.com/doc/refman/8.4/en/. Acesso em:
2 dez. 2026.</p>
</div>""")
    a("</div>")
    return "\n".join(s)


def pretextuais(doc):
    prof = PROFESSOR or "[nome do professor]"
    autor = f"{AUTOR} – RA: {RA}"
    repo = f"<p>Repositório: {E(REPOSITORIO)}</p>" if REPOSITORIO else ""
    s = [f"""
<div class="folha capa">
  <div class="bloco" style="top:0">
    <img class="logo" src="{LOGO}" alt="UNINOVE">
    <p class="caps">Universidade Nove de Julho - UNINOVE</p>
    <p class="caps">Diretoria de Informática</p>
  </div>
  <div class="bloco" style="top:100mm">
    <p class="caps">{E(DISCIPLINA)} – Ciência da Computação</p>
    <p class="caps negrito espaco-antes">{E(TITULO)}</p>
    <p class="caps negrito espaco-antes">{E(SUBTITULO)}</p>
  </div>
  <div class="bloco" style="top:214mm">
    <p class="caps">São Paulo</p>
    <p>2026</p>
  </div>
</div>

<div class="folha rosto">
  <div class="bloco" style="top:4mm">
    <p class="caps negrito">{E(TITULO)}</p>
    <p class="caps negrito espaco-antes">{E(SUBTITULO)}</p>
  </div>
  <div class="bloco nomes" style="top:30mm">
    <p><span>{E(AUTOR)}</span><span>RA: {E(RA)}</span></p>
  </div>
  <div class="bloco" style="top:85mm">
    <div class="natureza">
      <p>Atividade final apresentada ao curso de {E(CURSO)} da Universidade Nove de Julho, como requisito parcial de
      avaliação da disciplina {E(DISCIPLINA)}.</p>
      <p class="espaco-antes">Professor: {E(prof)}</p>
      <p>Unidade: {E(UNIDADE)}</p>
      <p>Curso: {E(CURSO)}</p>
      <p>Período: {E(PERIODO)}</p>
      {repo}
    </div>
  </div>
  <div class="bloco" style="top:172mm">
    <p class="caps">São Paulo</p>
    <p>2026</p>
  </div>
</div>

<div class="folha aprovacao">
  <div class="bloco" style="top:4mm">
    <p class="caps negrito">Folha de aprovação</p>
  </div>
  <div class="bloco nomes" style="top:16mm">
    <p><span>{E(AUTOR)}</span><span>RA: {E(RA)}</span></p>
  </div>
  <div class="bloco" style="top:62mm">
    <p class="caps negrito">{E(TITULO)}: {E(SUBTITULO)}</p>
    <p class="paragrafo espaco-antes">Atividade final avaliada como requisito parcial da disciplina {E(DISCIPLINA)}, do curso
    de {E(CURSO)} da Universidade Nove de Julho, pelo professor abaixo mencionado.</p>
    <p class="direita" style="margin-top:12mm">São Paulo, ____ de ______________ de 2026.</p>
    <div class="assinatura">Prof. {E(prof)}</div>
  </div>
</div>

<div class="pre resumo">
{doc.titulo_pre("RESUMO")}
<p>Este documento apresenta a modelagem do banco de dados do Sistema Gerenciador de Papelaria, aplicação desktop
desenvolvida em C# Windows Forms com banco de dados MySQL como atividade final da disciplina de {E(DISCIPLINA)} da
Universidade Nove de Julho. O sistema atende uma papelaria que comercializa materiais escolares e de escritório, itens de
informática, livros, impressoras e cartuchos, e controla clientes, fornecedores, produtos, estoque, compras, vendas,
promoções, combos e usuários. São descritos o modelo conceitual, por meio do Modelo Entidade-Relacionamento na notação
de Chen, com doze entidades e seus relacionamentos e cardinalidades, e o modelo físico implementado no MySQL 8.4, com
{len(tables)} tabelas, seis relacionamentos muitos-para-muitos resolvidos por tabelas associativas, chaves primárias e
estrangeiras, restrições de domínio, índices e <i>views</i> de consulta. Por fim, são registradas as decisões de
modelagem relativas à normalização, ao controle de estoque, ao uso de transações, à integridade referencial, à segurança
e ao versionamento automático do banco.</p>
<p class="palavras"><b>Palavras-chave:</b> Modelagem de dados. Banco de dados relacional. MySQL. Modelo
entidade-relacionamento. Windows Forms.</p>
</div>

<div class="pre resumo">
{doc.titulo_pre("ABSTRACT")}
<p>This document presents the database modeling of the Stationery Store Management System, a desktop application
developed in C# Windows Forms with a MySQL database as the final project of the Visual Programming course at Universidade
Nove de Julho. The system serves a stationery store that sells school and office supplies, computer items, books,
printers and cartridges, and manages customers, suppliers, products, inventory, purchases, sales, promotions, bundles
and users.
It describes the conceptual model, using Chen's Entity-Relationship notation, with twelve entities and their
relationships and cardinalities, and the physical model implemented in MySQL 8.4, with {len(tables)} tables, six
many-to-many relationships resolved by associative tables, primary and foreign keys, domain constraints, indexes and
query views. Finally, it records the modeling decisions regarding normalization, inventory control, transactions,
referential integrity, security and automatic database versioning.</p>
<p class="palavras"><b>Keywords:</b> Data modeling. Relational database. MySQL. Entity-relationship model. Windows
Forms.</p>
</div>
"""]
    s.append(f'<div class="pre">{doc.titulo_pre("LISTA DE FIGURAS")}'
             + "".join(doc.item(r, h) for r, h in doc.figuras) + "</div>")
    s.append(f'<div class="pre">{doc.titulo_pre("LISTA DE QUADROS")}'
             + "".join(doc.item(r, h) for r, h in doc.quadros) + "</div>")
    s.append(f'<div class="pre">{doc.titulo_pre("LISTA DE ABREVIATURAS E SIGLAS")}<table class="siglas">'
             + "".join(f"<tr><td>{a}</td><td>{E(b)}</td></tr>" for a, b in SIGLAS) + "</table></div>")
    s.append(f'<div class="pre">{doc.titulo_pre("SUMÁRIO")}'
             + "".join(doc.item(r, h, f"n{n}") for n, r, h in doc.sumario) + "</div>")
    return "\n".join(s)


def build(paginas=None):
    doc = Doc(paginas)
    # o corpo é montado primeiro para registrar títulos, figuras e quadros; os ids são renumerados na ordem final
    pre_doc = Doc(paginas)
    texto = corpo(doc)
    pre_doc.sumario, pre_doc.figuras, pre_doc.quadros = doc.sumario, doc.figuras, doc.quadros
    pre_doc.n = 10000  # ids dos títulos pré-textuais não colidem com os do corpo
    pre = pretextuais(pre_doc)
    return f"""<!DOCTYPE html><html lang="pt-BR"><head><meta charset="utf-8">
<title>Modelagem do Banco de Dados – Sistema Gerenciador de Papelaria</title><style>{CSS}</style></head><body>
{pre}
{texto}
</body></html>"""


# ----------------------------------------------------------------------------
# PDF: o Edge gera o PDF com marcadores (um por título); os marcadores dizem em que
# página cada título caiu, e uma segunda passagem preenche o sumário e as listas.
# ----------------------------------------------------------------------------
def imprimir(html_path, pdf_path):
    import tempfile
    import time
    pdf_path.unlink(missing_ok=True)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as perfil:
        subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                        "--generate-pdf-document-outline", f"--user-data-dir={perfil}",
                        f"--print-to-pdf={pdf_path}", html_path.as_uri()], check=True, capture_output=True)
        # o Edge pode devolver o controle antes de terminar de gravar: espera o arquivo completo
        for _ in range(240):
            if pdf_path.exists() and pdf_path.read_bytes().rstrip().endswith(b"%%EOF"):
                break
            time.sleep(0.5)
        else:
            raise SystemExit("O Edge não gerou o PDF.")


def paginas_dos_titulos(pdf_path):
    import re
    d = pdf_path.read_bytes()
    objs = {int(m.group(1)): m.group(2) for m in re.finditer(rb"\n(\d+) 0 obj\n(.*?)\nendobj", d, re.S)}

    def ref(o, chave):
        m = re.search(rb"/" + chave + rb" (\d+) 0 R", objs[o])
        return int(m.group(1)) if m else None

    paginas = []

    def folhas(o):
        kids = re.search(rb"/Kids \[([^\]]*)\]", objs[o])
        if b"/Type /Pages" in objs[o] and kids:
            for k in re.findall(rb"(\d+) 0 R", kids.group(1)):
                folhas(int(k))
        else:
            paginas.append(o)

    raiz = next(k for k, v in objs.items() if b"/Type /Catalog" in v)
    folhas(ref(raiz, b"Pages"))
    num = {o: i + 1 for i, o in enumerate(paginas)}

    ordem = []

    def percorrer(o):
        while o:
            m = re.search(rb"/Dest \[(\d+) 0 R", objs[o])
            ordem.append(num[int(m.group(1))] if m else None)
            filho = ref(o, b"First")
            if filho:
                percorrer(filho)
            o = ref(o, b"Next")

    percorrer(ref(ref(raiz, b"Outlines"), b"First"))
    return ordem


if __name__ == "__main__":
    import re
    html1 = build()
    ids = re.findall(r'<h[1-6][^>]*\sid="([^"]+)"', html1)
    HTML_OUT.write_text(html1, encoding="utf-8")
    imprimir(HTML_OUT, PDF_OUT)
    ordem = paginas_dos_titulos(PDF_OUT)
    if len(ordem) != len(ids):
        raise SystemExit(f"Marcadores ({len(ordem)}) e títulos ({len(ids)}) não batem.")
    HTML_OUT.write_text(build(dict(zip(ids, ordem))), encoding="utf-8")
    imprimir(HTML_OUT, PDF_OUT)
    if paginas_dos_titulos(PDF_OUT) != ordem:
        print("Aviso: a paginação mudou na segunda passagem; confira o sumário.")
    print("HTML:", HTML_OUT)
    print("PDF :", PDF_OUT, f"({max(ordem)}+ páginas)")
