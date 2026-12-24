#!/usr/bin/env python3
"""生成内置示例文件。运行：python3 Tools/make_samples.py（需要 LibreOffice 与 msoffcrypto-tool）"""
import io, os, re, shutil, subprocess, sys, tempfile, zipfile, datetime
from xml.sax.saxutils import escape as X
from PIL import Image, ImageDraw, ImageFont
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'samples'); os.makedirs(OUT, exist_ok=True)
NS = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"'
HD = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
LRPB = '<w:lastRenderedPageBreak/>'
D = 'w:date="2026-12-20T09:30:00Z"'

def r(t, **k):
    p = ''
    if 'sty' in k: p += f'<w:rStyle w:val="{k["sty"]}"/>'
    if k.get('ea'): p += f'<w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:eastAsia="{k["ea"]}"/>'
    if k.get('b'): p += '<w:b/>'
    if k.get('i'): p += '<w:i/>'
    if k.get('sz'): p += f'<w:sz w:val="{int(k["sz"]*2)}"/><w:szCs w:val="{int(k["sz"]*2)}"/>'
    if k.get('u'): p += '<w:u w:val="single"/>'
    if k.get('sup'): p += '<w:vertAlign w:val="superscript"/>'
    body = ''
    for part in re.split(r'(\t|\n)', t):
        body += '<w:tab/>' if part == '\t' else '<w:br/>' if part == '\n' else f'<w:{"delText" if k.get("del_") else "t"} xml:space="preserve">{X(part)}</w:{"delText" if k.get("del_") else "t"}>' if part else ''
    return f'<w:r>{"<w:rPr>"+p+"</w:rPr>" if p else ""}{LRPB if k.get("hint") else ""}{body}</w:r>'
_id = [100]
def ins(t, **k): _id[0] += 1; return f'<w:ins w:id="{_id[0]}" w:author="科研处" {D}>{r(t, **k)}</w:ins>'
def dele(t, **k): _id[0] += 1; return f'<w:del w:id="{_id[0]}" w:author="科研处" {D}>{r(t, del_=True, **k)}</w:del>'
def cmt(n, t): return f'<w:commentRangeStart w:id="{n}"/>{r(t)}<w:commentRangeEnd w:id="{n}"/><w:r><w:rPr><w:rStyle w:val="a5"/></w:rPr><w:commentReference w:id="{n}"/></w:r>'
def rich(t, **k):
    """[[3]] → 上标引用；其余原样"""
    out = ''
    for part in re.split(r'(\[\[[\d,]+\]\])', t):
        if part.startswith('[['): out += r(part[1:-1], sup=True)
        elif part: out += part if part.startswith('<w:') else r(part, **k)
    return out
H = [0.0]; PAGES = []
def lines(t, w, sz): return max(1, -(-int(sum((1 if ord(c) > 0x2e80 else .5) for c in re.sub('<[^>]+>', '', t)) * sz * 100) // int(w * 100)))
def p(t='', sty=None, jc=None, ind=None, line=None, before=None, after=None, pb=False, keep=False, tabs='', hint=False, w=415, raw=False, **k):
    pr = ''
    if sty: pr += f'<w:pStyle w:val="{sty}"/>'
    if keep: pr += '<w:keepNext/>'
    if pb: pr += '<w:pageBreakBefore/>'
    if tabs: pr += f'<w:tabs>{tabs}</w:tabs>'
    if line or before is not None or after is not None:
        pr += '<w:spacing' + (f' w:before="{int(before*20)}"' if before is not None else '') + (f' w:after="{int(after*20)}"' if after is not None else '') + (f' w:line="{int(line*240)}" w:lineRule="auto"' if line else '') + '/>'
    if ind: pr += f'<w:ind {ind}/>'
    if jc: pr += f'<w:jc w:val="{jc}"/>'
    if pb or hint: H[0] = 0 if not PAGES or H[0] else 0
    body = t if raw else rich(t, hint=pb or hint, **k)
    if raw and (pb or hint): body = body.replace('<w:t ', LRPB + '<w:t ', 1)
    base = {'1': (16, 1, 9), '2': (12, 1.25, 12), None: (12, 1.5, 0), 'a0': (12, 1.5, 0)}.get(sty, (10.5, 1.25, 0)); H[0] += lines(t, w - (24 if sty is None else 0), base[0]) * base[0] * 1.3 * (line or base[1]) + base[2] + (before or 0) + (after or 0)
    return f'<w:p>{"<w:pPr>"+pr+"</w:pPr>" if pr else ""}{body}</w:p>'
def n(t, **k): return p(t, sty='a0', **k)                       # 无缩进正文
def h1(t, pb=True, **k):
    if pb and H[0]: PAGES.append(H[0]); H[0] = 0
    return p(t, sty='1', pb=pb, **k)
def h2(t, **k): return p(t, sty='2', **k)
def cap(t, **k): return p(t, sty='a4', keep=True, **k)
def tbl(cols, rows, head=1, header=False, rh=None, hint=None, borders=True, bold=()):
    """rows: 每格为 str 或 (text, {jc, span, raw, pad})；cols 单位磅"""
    x = '<w:tbl><w:tblPr><w:tblStyle w:val="a3"/><w:tblW w:w="%d" w:type="dxa"/><w:tblLayout w:type="fixed"/><w:tblCellMar><w:top w:w="50" w:type="dxa"/><w:left w:w="110" w:type="dxa"/><w:bottom w:w="50" w:type="dxa"/><w:right w:w="110" w:type="dxa"/></w:tblCellMar></w:tblPr><w:tblGrid>%s</w:tblGrid>' % (sum(cols) * 20, ''.join(f'<w:gridCol w:w="{int(c*20)}"/>' for c in cols))
    for i, row in enumerate(rows):
        tp = '<w:cantSplit/>' + (f'<w:trHeight w:val="{int(rh*20)}"/>' if rh else '') + ('<w:tblHeader/>' if header and i < head else ''); x += f'<w:tr><w:trPr>{tp}</w:trPr>'; col = 0; mh = 0
        for j, c in enumerate(row):
            t, o = c if isinstance(c, tuple) else (c, {}); s = o.get('span', 1); wd = sum(cols[col:col + s]); col += s; th = i < head or o.get('th'); jc = o.get('jc') or ('center' if th else 'left')
            save = H[0]; pr = f'<w:pStyle w:val="{"a7" if th else "a6"}"/>' + (f'<w:ind w:left="{o["pad"]*20}"/>' if o.get('pad') else '') + (f'<w:jc w:val="{jc}"/>' if jc != ('center' if th else 'left') else ''); bodyx = o['raw'] if 'raw' in o else rich(t, b=i in bold, hint=hint == i and j == 0) if t else ''
            if hint == i and j == 0: H[0] = save = 0
            mh = max(mh, lines(t, wd - 11, 10.5) * 10.5 * 1.3 * 1.1 + 5.5, rh or 0); H[0] = save
            x += f'<w:tc><w:tcPr><w:tcW w:w="{int(wd*20)}" w:type="dxa"/>' + (f'<w:gridSpan w:val="{s}"/>' if s > 1 else '') + ('<w:shd w:val="clear" w:color="auto" w:fill="F5F6F6"/>' if th else '') + f'<w:vAlign w:val="center"/></w:tcPr><w:p><w:pPr>{pr}</w:pPr>{bodyx}</w:p></w:tc>'
        H[0] += mh; x += '</w:tr>'
    return x + '</w:tbl>'

def style(id, name, base, ppr='', rpr='', q=True, typ='paragraph', dflt=False, extra=''):
    return f'<w:style w:type="{typ}" {"w:default=%s1%s " % (chr(34), chr(34)) if dflt else ""}w:styleId="{id}"><w:name w:val="{name}"/>' + (f'<w:basedOn w:val="{base}"/>' if base else '') + ('<w:qFormat/>' if q else '') + (f'<w:pPr>{ppr}</w:pPr>' if ppr else '') + (f'<w:rPr>{rpr}</w:rPr>' if rpr else '') + extra + '</w:style>'
HEI = '<w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:eastAsia="黑体" w:cs="Times New Roman"/>'
def szx(v): return f'<w:sz w:val="{int(v*2)}"/><w:szCs w:val="{int(v*2)}"/>'
BR = ''.join(f'<w:{s} w:val="single" w:sz="4" w:space="0" w:color="333333"/>' for s in ('top', 'left', 'bottom', 'right', 'insideH', 'insideV'))
def styles(tblname='申报表格', tblhead=False):
    return HD + f'<w:styles {NS}><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:eastAsia="宋体" w:cs="Times New Roman"/><w:kern w:val="2"/>{szx(12)}<w:lang w:val="en-US" w:eastAsia="zh-CN" w:bidi="ar-SA"/></w:rPr></w:rPrDefault><w:pPrDefault/></w:docDefaults>' + \
        style('a', 'Normal', None, '<w:widowControl w:val="0"/><w:spacing w:line="360" w:lineRule="auto"/><w:ind w:firstLineChars="200" w:firstLine="480"/><w:jc w:val="both"/>', dflt=True) + \
        style('a0', '正文无缩进', 'a', '<w:ind w:firstLineChars="0" w:firstLine="0"/>') + \
        style('1', 'heading 1', 'a', '<w:keepNext/><w:spacing w:after="180" w:line="240" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="left"/><w:outlineLvl w:val="0"/>', HEI + '<w:bCs/>' + szx(16)) + \
        style('2', 'heading 2', 'a', '<w:keepNext/><w:spacing w:before="180" w:after="60" w:line="300" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="left"/><w:outlineLvl w:val="1"/>', HEI + '<w:bCs/>' + szx(12)) + \
        style('T', 'Title', 'a', '<w:spacing w:line="360" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="center"/>', HEI + szx(18)) + \
        style('a4', 'caption', 'a', '<w:spacing w:before="120" w:after="80" w:line="300" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="center"/>', HEI + szx(10.5)) + \
        style('a6', '表格文字', 'a', '<w:spacing w:line="264" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="left"/>', szx(10.5)) + \
        style('a7', '表格标题行', 'a6', '<w:jc w:val="center"/>', HEI) + \
        style('ref', '文献条目', 'a', '<w:spacing w:after="100" w:line="300" w:lineRule="auto"/><w:ind w:left="480" w:hangingChars="0" w:hanging="480" w:firstLineChars="0"/><w:jc w:val="left"/>', szx(10.5)) + \
        style('hd', 'header', 'a', '<w:pBdr><w:bottom w:val="single" w:sz="4" w:space="4" w:color="555555"/></w:pBdr><w:spacing w:line="240" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="center"/>', szx(9), False) + \
        style('ft', 'footer', 'a', '<w:spacing w:line="240" w:lineRule="auto"/><w:ind w:firstLineChars="0" w:firstLine="0"/><w:jc w:val="center"/>', szx(9), False) + \
        style('a5', 'annotation reference', None, '', szx(10.5), False, 'character') + \
        f'<w:style w:type="table" w:default="1" w:styleId="tn"><w:name w:val="Normal Table"/><w:tblPr><w:tblInd w:w="0" w:type="dxa"/><w:tblCellMar><w:top w:w="0" w:type="dxa"/><w:left w:w="108" w:type="dxa"/><w:bottom w:w="0" w:type="dxa"/><w:right w:w="108" w:type="dxa"/></w:tblCellMar></w:tblPr></w:style>' + \
        f'<w:style w:type="table" w:customStyle="1" w:styleId="a3"><w:name w:val="{tblname}"/><w:basedOn w:val="tn"/><w:tblPr><w:tblBorders>{BR}</w:tblBorders></w:tblPr>' + ('<w:tblStylePr w:type="firstRow"><w:trPr><w:tblHeader/></w:trPr></w:tblStylePr>' if tblhead else '') + '</w:style></w:styles>'
def fld(c, v): return f'<w:r><w:fldChar w:fldCharType="begin"/></w:r><w:r><w:instrText xml:space="preserve"> {c} </w:instrText></w:r><w:r><w:fldChar w:fldCharType="separate"/></w:r><w:r><w:t>{v}</w:t></w:r><w:r><w:fldChar w:fldCharType="end"/></w:r>'
def core(title='', who=''): return HD + f'<cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:dcterms="http://purl.org/dc/terms/" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">' + (f'<dc:title>{X(title)}</dc:title>' if title else '') + f'<dc:creator>{who}</dc:creator><cp:lastModifiedBy>{who}</cp:lastModifiedBy><dcterms:created xsi:type="dcterms:W3CDTF">2026-12-01T01:00:00Z</dcterms:created><dcterms:modified xsi:type="dcterms:W3CDTF">2026-12-23T09:42:00Z</dcterms:modified></cp:coreProperties>'
APP = HD + '<Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties"><Application>Microsoft Office Word</Application></Properties>'
def docx(name, body, head='', foot=True, title_pg=False, who='', comments=None, images=None, total=1, dotx=False, tblhead=False, mt=1440, ml=1800, foottext=None):
    ct = 'template' if dotx else 'document'; rel = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships/'
    parts = {'word/styles.xml': styles(tblhead=tblhead), 'docProps/core.xml': core('', who), 'docProps/app.xml': APP}; rels = [('styles', 'styles.xml')]; ov = [('word/styles.xml', 'styles')]
    if head: parts['word/header1.xml'] = HD + f'<w:hdr {NS}><w:p><w:pPr><w:pStyle w:val="hd"/></w:pPr>{r(head)}</w:p></w:hdr>'; rels.append(('header', 'header1.xml')); ov.append(('word/header1.xml', 'header'))
    if foot: parts['word/footer1.xml'] = HD + f'<w:ftr {NS}>' + (f'<w:p><w:pPr><w:pStyle w:val="ft"/></w:pPr>{r(foottext)}</w:p>' if foottext else '') + f'<w:p><w:pPr><w:pStyle w:val="ft"/></w:pPr>{r("第 ")}{fld("PAGE", 1)}{r(" 页 共 ")}{fld("NUMPAGES", total)}{r(" 页")}</w:p></w:ftr>'; rels.append(('footer', 'footer1.xml')); ov.append(('word/footer1.xml', 'footer'))
    if comments:
        parts['word/comments.xml'] = HD + f'<w:comments {NS}>' + ''.join(f'<w:comment w:id="{i}" w:author="科研处" {D} w:initials="科"><w:p><w:pPr><w:pStyle w:val="a0"/></w:pPr><w:r><w:rPr><w:rStyle w:val="a5"/></w:rPr><w:annotationRef/></w:r>{r(t, sz=10.5)}</w:p></w:comment>' for i, t in comments) + '</w:comments>'; rels.append(('comments', 'comments.xml')); ov.append(('word/comments.xml', 'comments'))
    for nme, data in (images or {}).items(): parts['word/media/' + nme] = data; rels.append(('image', 'media/' + nme))
    ids = {t: f'rId{i+1}' for i, (_, t) in enumerate(rels)}
    for nme in images or {}: body = body.replace('@' + nme + '@', ids['media/' + nme])
    sect = '<w:sectPr>' + (f'<w:headerReference w:type="default" r:id="{ids["header1.xml"]}"/>' if head else '') + (f'<w:footerReference w:type="default" r:id="{ids["footer1.xml"]}"/>' if foot else '') + f'<w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="{mt}" w:right="{ml}" w:bottom="{mt}" w:left="{ml}" w:header="851" w:footer="850" w:gutter="0"/><w:cols w:space="425"/>' + ('<w:titlePg/>' if title_pg else '') + '</w:sectPr>'
    parts['word/document.xml'] = HD + f'<w:document {NS} xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"><w:body>{body}{sect}</w:body></w:document>'
    parts['word/_rels/document.xml.rels'] = HD + '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">' + ''.join(f'<Relationship Id="{ids[t]}" Type="{rel}{k}" Target="{t}"/>' for k, t in rels) + '</Relationships>'
    parts['_rels/.rels'] = HD + f'<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="{rel}officeDocument" Target="word/document.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/><Relationship Id="rId3" Type="{rel}extended-properties" Target="docProps/app.xml"/></Relationships>'
    ty = 'application/vnd.openxmlformats-officedocument.wordprocessingml.'
    parts = {'[Content_Types].xml': HD + '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/>' + f'<Override PartName="/word/document.xml" ContentType="{ty}{ct}.main+xml"/>' + ''.join(f'<Override PartName="/{a}" ContentType="{ty}{b}+xml"/>' for a, b in ov) + '<Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/><Override PartName="/docProps/app.xml" ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/></Types>', **parts}
    path = os.path.join(OUT, name) if '/' not in name else name
    with zipfile.ZipFile(path, 'w', zipfile.ZIP_DEFLATED) as z:
        for k, v in parts.items(): z.writestr(zipfile.ZipInfo(k, (2026, 12, 23, 17, 42, 0)), v, zipfile.ZIP_DEFLATED)
    return path
def png(im): b = io.BytesIO(); im.save(b, 'PNG', optimize=True); return b.getvalue()
SANS = '/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc'
def font(s): return ImageFont.truetype(SANS, s, index=2)
def picture(nme, w, h, alt): return f'<w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0"><wp:extent cx="{int(w*12700)}" cy="{int(h*12700)}"/><wp:docPr id="1" name="图 1" descr="{alt}"/><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic><pic:nvPicPr><pic:cNvPr id="1" name="{nme}"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed="@{nme}@"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="{int(w*12700)}" cy="{int(h*12700)}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r>'

# ───────────────────────── 申报书 ─────────────────────────
def flow():
    W, HH = 1660, 236; im = Image.new('RGB', (W, HH), 'white'); d = ImageDraw.Draw(im); f = font(44); t = ['种源筛选与\n种苗繁育', '光照、水分\n单因素试验', '参数交互\n试验', '规程编制', '示范基地\n验证']; bw, gap = 272, 74
    for i, s in enumerate(t):
        x = i * (bw + gap) + 4; d.rectangle([x, 14, x + bw, HH - 14], outline='#333333', width=4); b = d.multiline_textbbox((0, 0), s, font=f, align='center', spacing=14); d.multiline_text((x + bw / 2 - (b[2] + b[0]) / 2, HH / 2 - (b[3] + b[1]) / 2), s, font=f, fill='#1b1b1b', align='center', spacing=14)
        if i: d.line([x - gap + 12, HH / 2, x - 16, HH / 2], fill='#444444', width=4); d.polygon([(x - 10, HH / 2), (x - 30, HH / 2 - 11), (x - 30, HH / 2 + 11)], fill='#444444')
    return png(im)
def grant():
    H[0] = 0; PAGES.clear(); b = ''; C = {'jc': 'center'}; R = {'jc': 'right'}; TH = {'th': 1}
    tab = lambda pos, v='left': f'<w:tab w:val="{v}" w:pos="{int(pos*20)}"/>'
    b += n('项目类别：一般项目\t密级：公开', tabs=tab(415, 'right'))
    b += p(r('2027年度贵州省科技支撑计划\n项目申报书', sz=26), sty='T', raw=True, before=108, after=98)
    for a, v in [('项目名称', '箭叶淫羊藿林下种植技术优化与质量提升示范'), ('申报单位', '青岚职业技术大学'), ('项目负责人', '林知远'), ('起止年限', '2027年4月 — 2030年3月'), ('填报日期', '2026年12月')]:
        b += p(r(a + '：\t', sz=14) + r(v + '\t', sz=14, u=True), sty='a0', raw=True, tabs=tab(96) + tab(414), line=2.0)
    b += n('贵州省科技支撑计划', jc='center', before=110)
    b += h1('一、项目基本信息')
    b += tbl([84, 143, 75, 113], [[('项目名称', TH), ('箭叶淫羊藿林下种植技术优化与质量提升示范', {'span': 3})], [('所属领域', TH), '农业科技 / 中药材', ('研究类型', TH), '应用研究'], [('申报单位', TH), '青岚职业技术大学', ('单位性质', TH), '高等院校'], [('项目负责人', TH), '林知远', ('联系电话', TH), ''], [('起止年限', TH), '2027年4月至2030年3月', ('实施地点', TH), '贵州省'], [('合作单位', TH), '示范种植合作社 1 家', ('参与人数', TH), '9 人']], head=0, rh=25)
    b += h2('项目摘要') + p('箭叶淫羊藿是贵州省重点发展的林下中药材之一。目前人工栽培仍面临遮阴、水分和采收期等参数不清，不同批次药材有效成分含量波动较大的问题。本项目以林下生态栽培为基础，研究光照、土壤水分与采收期对植株生长和黄酮类成分积累的影响，筛选适宜的参数组合，建立从种苗、田间管理到采收加工的品质稳定化技术规程，并在示范基地开展验证，为当地淫羊藿产业的规范化生产提供技术支撑。')
    b += h2('关键词') + p('箭叶淫羊藿；生态栽培；光照调控；黄酮类成分；品质稳定化')
    b += h2('主要考核内容') + p('（1）明确林下栽培适宜的透光率、土壤含水量与采收期范围；（2）形成栽培技术规程与采收加工规程各一项；（3）建立示范基地 50 亩，连续两年开展品质监测；（4）发表论文 3 篇，培养技术骨干 20 人次。')
    b += h1('二、项目概述')
    b += h2('（一）项目背景') + p('贵州山地多、林地资源丰富，具备发展林下中药材的自然条件。淫羊藿耐阴、喜湿润，适合在林下种植，既能保护林地，又能增加农户收入。近年省内种植面积逐步扩大，但各地沿用的栽培方式差异较大，遮阴程度、灌溉制度和采收时间主要依靠经验，药材质量不够稳定。')
    b += h2('（二）拟解决的主要问题') + p('一是林下光照与水分条件缺少量化指标，难以指导农户操作；二是不同采收期的产量与有效成分含量难以兼顾；三是采后干燥与贮藏方式不统一，造成批次间差异。项目将围绕上述问题，形成可操作、可检验的参数范围与技术规程。')
    b += h2('（三）项目目标') + p('用三年时间，明确箭叶淫羊藿生态栽培的关键参数，建立品质稳定化技术体系，并在示范基地完成两个生产周期的验证，使示范区药材主要有效成分含量的批次间变异系数控制在 15% 以内。')
    b += h2('（四）经费概况') + p('项目总经费为200万元，其中申请财政资金150万元，单位自筹50万元。经费主要用于田间试验、成分检测、示范基地建设和人员劳务，具体见第十部分与第十一部分。')
    b += h2('（五）组织方式') + p('项目由申报单位牵头，示范种植合作社参与。项目组设试验研究、质量检测和示范推广三个小组，实行负责人统筹、小组分工、按季度检查进度的管理方式。重要事项由项目组会议集体讨论，会议记录与原始数据统一归档。')
    b += h1('三、立项依据')
    b += h2('（一）研究意义') + p('箭叶淫羊藿Epimedium sagittatum (Sieb. et Zucc.) Maxim. 为小檗科淫羊藿属多年生草本，是《中国药典》收载的淫羊藿药材来源之一，主要有效成分为淫羊藿苷、朝藿定A、朝藿定B、朝藿定C等黄酮类化合物。')
    b += p(dele('近年来') + ins('近十年来') + r('，受野生资源持续采挖影响，市场供应逐步转向人工栽培。') + cmt(1, '栽培药材的质量稳定性') + r('成为产业发展的关键。'), raw=True)
    b += h2('（二）国内外研究现状') + p('已有研究表明，不同地理居群的箭叶淫羊藿在四种黄酮苷的含量与组成上存在明显差异，并具有遗传基础[[3]]，说明种源选择是稳定药材质量的前提。在代谢调控方面，黄酮合成途径的结构基因与转录因子已得到初步解析，四种主要成分的总量在叶片发育过程中呈下降趋势[[2]]，提示采收时间对药材质量有直接影响。')
    b += p('在栽培措施方面，采收期叶面喷施矿质元素可以改变叶片中黄酮类成分的积累[[5]]。在质量检测方面，红外光谱结合偏最小二乘法可用于快速预测黄酮含量[[1]]，为田间批量样品检测提供了可行的方法。')
    b += h2('（三）存在的不足') + p('现有工作多集中于化学成分、药理活性[[6,7]]与分子机制，面向林下生产条件的系统研究较少：光照、水分与采收期的交互作用尚不清楚；试验结果多来自盆栽或单一地点，缺少示范尺度的验证；从田间到加工的全过程质量控制仍不完整。')
    b += p('本项目拟在上述基础上，将参数研究与示范验证结合，形成适合贵州山地条件的技术规程。')
    b += h1('四、研究目标与内容')
    b += h2('（一）研究目标') + p('阐明光照、土壤水分与采收期对箭叶淫羊藿生长和黄酮类成分积累的影响，确定生态栽培关键参数的适宜范围，建立品质稳定化技术规程，并在示范基地完成验证。')
    b += h2('（二）研究内容')
    b += p('1. 光照与土壤水分对植株生长的影响。以两年生分株苗为材料，采用裂区设计，主区为透光率，副区为土壤相对含水量。每个处理设三次重复，按月测定株高、叶面积、叶绿素含量和净光合速率，比较不同处理下植株的生长差异。', sz=10.5)
    b += p('2. 关键参数对有效成分积累的影响。在营养生长期、盛花期、果熟期和枯萎前四个时期取样，测定淫羊藿苷、朝藿定A、朝藿定B和朝藿定C的含量，分析光照、水分与采收期之间的交互作用，建立产量与含量的综合评价方法。', sz=10.5)
    b += p('3. 采后加工条件优化。比较阴干、低温烘干和热风干燥对叶片色泽、含水率与黄酮含量的影响，确定适宜的干燥温度与终点含水率，提出包装和贮藏要求。')
    b += p('4. 品质稳定化技术集成与示范。综合前三项结果，编制栽培技术规程和采收加工规程，在示范基地连续两年应用，按批次抽样检测，评价技术规程的稳定性与可操作性。')
    b += h2('（三）拟解决的关键问题') + p('1. 如何在保证产量的同时，使有效成分含量保持在稳定范围内。') + p('2. 如何将试验参数转化为农户能够执行的操作要求，并通过简便方法进行现场检验。')
    b += h2('（四）项目特色') + p('研究在真实林下环境中开展，参数以区间形式给出，便于根据地形和林分条件调整；同时将快速检测引入田间管理，使质量控制前移到生产环节。')
    b += h1('五、技术路线与关键参数')
    b += h2('（一）技术路线') + p(r('项目按“单因素试验—交互试验—规程编制—示范验证”的顺序推进，见图 1。首先开展光照单因素试验，设置三个') + cmt(2, '遮阴梯度') + ins('（透光率30%、50%、70%）') + r('，再结合水分与采收期开展交互试验。每年度试验结束后') + dele('大约') + r('一个月内完成数据整理，并据此调整下一年度方案。'), raw=True)
    b += p(picture('flow.png', 414, 58.9, '技术路线示意图'), sty='a0', raw=True, jc='center', line=1, before=8, keep=True); H[0] += 46
    b += p('图 1　项目技术路线', sty='a4')
    b += h2('（二）关键参数') + p('根据前期调查和已有资料，初步拟定各参数的试验范围，见表 1。') + cap('表 1　生态栽培关键参数试验范围')
    b += tbl([120, 135, 160], [['参数', '试验范围', '测定方法'], ['透光率', '30%、50%、70%', '照度计，每月 2 次'], ['土壤相对含水量', '50%～80%', '土壤水分传感器连续记录'], ['种植密度', '每亩 8000～12000 株', '样方调查'], ['土壤 pH', '5.5～7.0', '电位法'], ['采收期', '待补充', '按物候期取样'], ['干燥温度', '40～60 ℃', '恒温干燥箱']], header=True)
    b += h2('（三）数据分析') + p('采用方差分析和多重比较检验处理间差异，以回归分析描述参数与含量之间的关系。样品检测设置平行样和质控样，原始记录由两人核对后录入。')
    b += h1('六、考核指标')
    b += h2('（一）总体要求') + p('考核指标分为技术指标、成果指标、示范指标和人才指标四类。各项指标均设置明确的目标值和可核验的考核方式，作为中期检查与结题验收的依据。')
    b += h2('（二）中期目标') + p('2028年9月前，完成光照与水分单因素试验和第一轮交互试验，提出初步参数范围；建成示范基地 20 亩；完成论文初稿 1 篇。中期检查未达到要求的，由项目组提交整改计划，并在三个月内完成补充试验。')
    b += h2('（三）结题目标') + p('2030年3月前，完成全部试验与示范验证，形成两项技术规程，示范基地规模达到 50 亩，连续两年的检测数据完整可追溯，各项指标达到表 2 要求。')
    b += h2('（四）数据与样品管理') + p('试验原始数据、检测报告和影像资料按年度归档，保存期不少于五年。留样样品统一编号，记录采集地点、时间与处理方式。电子数据每月备份一次，由专人管理访问权限。')
    b += h2('（五）指标明细') + p('项目考核指标及考核方式见表 2。') + cap('表 2　项目考核指标')
    K = [('技术指标', '明确适宜透光率范围', '1 组', '试验报告'), ('技术指标', '明确适宜土壤含水量范围', '1 组', '试验报告'), ('技术指标', '确定适宜采收期', '1 项', '试验报告'), ('技术指标', '批次间变异系数', '≤15%', '检测报告'), ('成果指标', '栽培技术规程', '1 项', '规程文本'), ('成果指标', '采收加工规程', '1 项', '规程文本'), ('成果指标', '发表学术论文', '3 篇', '论文首页'), ('成果指标', '申请专利', '1 件', '受理通知书'), ('示范指标', '建立示范基地', '50 亩', '现场验收'), ('示范指标', '技术培训', '200 人次', '签到表与照片'), ('人才指标', '培养技术骨干', '20 人次', '证明材料')]
    used = H[0]; rh = 21; rest = 697.9 - used; rh = max(20.6, min(27, rest / 7.35)); print(f'  表 2 之前 {used:.0f}，行高 {rh:.1f}')
    b += tbl([38, 70, 150, 68, 89], [['序号', '类别', '考核指标', '目标值', '考核方式']] + [[(str(i + 1), C), a, t, (v, C), w] for i, (a, t, v, w) in enumerate(K)], rh=round(rh, 1), hint=7); PAGES.append(used + rh * 7)
    b += h1('七、进度安排', pb=False, before=18)
    b += p('项目实施周期为三年，自2027年4月起至2030年3月止，分三个阶段推进。') + p('本计划按照2026年度项目申报要求编制，各阶段任务与考核节点见表 3。') + cap('表 3　项目进度安排')
    b += tbl([124, 178, 113], [['时间', '主要任务', '阶段成果'], ['2027年4月—2028年3月', '种源收集与种苗繁育；布置光照、水分单因素试验；建立检测方法。', '种苗与试验基地，方法验证报告'], ['2028年4月—2029年3月', '开展参数交互试验与采后加工试验；编制技术规程初稿；启动示范。', '参数范围，规程初稿，论文 1 篇'], ['2029年4月—2030年3月', '示范基地验证；修订规程；开展培训；整理资料，准备验收。', '两项规程，论文 2 篇，结题报告']], header=True)
    b += h2('进度保障') + p('项目组每季度召开一次进度会议，对照计划检查任务完成情况。田间试验受天气影响较大，每个试验周期预留两周机动时间；如遇极端天气造成缺苗，及时补栽并在记录中说明。') + p('种苗供应、检测排期等关键环节提前三个月确认。对于可能影响结题的延误，由项目负责人提出调整方案，经申报单位审核后报主管部门备案。')
    b += h1('八、承担单位与任务分工')
    b += h2('（一）申报单位') + p('青岚职业技术学院负责项目总体设计与组织实施，承担田间试验、成分检测、数据分析和技术规程编制工作，并负责经费管理与档案归集。')
    b += h2('（二）合作单位') + p('示范种植合作社提供林下试验用地，参与种苗栽植、日常管护和采收，配合开展技术培训，并按要求记录农事操作。')
    b += h2('（三）任务分工') + p('各小组任务与人数见表 4。') + cap('表 4　项目任务分工')
    b += tbl([84, 281, 50], [['小组', '主要任务', '人数'], ['试验研究组', '设计试验方案，布置光照与水分处理，采集生长数据。', ('4', C)], ['质量检测组', '建立检测方法，测定黄酮类成分，编制检测报告。', ('3', C)], ['示范推广组', '建设示范基地，组织技术培训，收集农户反馈。', ('2', C)], [('合计', {'span': 2, 'jc': 'center'}), ('9', C)]], header=True)
    b += h2('（四）知识产权与成果归属') + p('项目产生的论文、专利、规程等成果归申报单位所有，合作单位在示范区域内享有免费使用权。对外发布数据前，须经项目负责人审核。双方另有约定的，以合作协议为准。')
    b += h2('（五）管理机制') + p('项目实行负责人责任制。申报单位科研管理部门负责进度检查，财务部门负责经费审核，资产部门负责设备登记。各小组每季度提交工作小结，年末提交年度报告。')
    b += h2('（六）安全与环保') + p('试验过程优先使用有机肥和物理防治措施，减少化学投入品。检测废液分类收集，交由有资质的单位处理。田间作业人员上岗前接受安全培训。')
    b += h1('九、研究基础与预期效益')
    b += h2('（一）工作基础') + p('项目组已完成示范区域的初步踏勘，了解林分类型、坡向与土壤条件，并收集了可用于试验的种源材料。申报单位具备常规生理指标测定和液相色谱检测条件，可以满足项目需要。')
    b += h2('（二）条件保障') + p('申报单位提供实验室、办公场所和必要的仪器设备，合作单位提供林下试验用地与管护人员。项目经费单独核算，专款专用。')
    b += h2('（三）经济效益') + p('项目实施后，预计可稳定示范区药材质量，减少因含量不达标造成的损失。以示范基地 50 亩计，带动种植户年均增收XX万元，并为周边地区提供可复制的种植方案。')
    b += h2('（四）社会效益') + p('通过技术培训和现场示范，帮助农户掌握规范化种植方法，培养一批懂技术、会管理的基层人员，为林下经济发展提供人才支持。')
    b += h2('（五）生态效益') + p(r('林下栽培无需砍伐林木，可') + dele('显著') + ins('有效') + r('缓解野生资源压力，有助于保持水土和维护') + cmt(3, '林下生物多样性') + r('。项目将在示范区设置固定样方，每年调查一次林下植被变化。'), raw=True)
    b += h2('（六）风险与对策') + p('1. 技术风险。林下环境差异较大，参数可能难以直接推广。对策是以区间形式给出参数，并在不同坡向设置验证点。') + p('2. 自然风险。连续阴雨可能引发叶斑病。对策是控制种植密度，加强排水与巡查，发现病株及时处理。') + p('3. 管理风险。农户操作不规范可能影响数据质量。对策是编制图文操作卡，由示范推广组定期指导。')
    b += h1('十、经费预算说明')
    b += h2('（一）编制原则') + p('预算按照实事求是、精打细算的原则编制，各项支出与研究任务直接相关。财政资金主要用于试验、检测和劳务支出，自筹资金主要用于设备配套与示范基地建设。')
    b += h2('（二）设备费 28.0 万元') + p('用于购置土壤水分传感器、便携式光合测定附件和恒温干燥箱等试验设备。现有仪器能够满足需要的，不再重复购置。')
    b += h2('（三）业务费 112.0 万元') + ''.join(p(t) for t in ['1. 材料费 36.0 万元：种苗、有机肥、遮阴网、标准品与试剂等。', '2. 测试化验加工费 42.0 万元：黄酮类成分测定、土壤分析等。', '3. 燃料动力费 6.0 万元：干燥设备与灌溉设施的用电支出。', '4. 差旅、会议费 14.0 万元：田间调查、学术交流与项目会议。', '5. 出版、文献、知识产权费 8.0 万元：论文出版和专利申请。', '6. 其他费用 6.0 万元：技术培训资料与示范基地标识等。'])
    b += h2('（四）劳务费 34.0 万元') + p('劳务费用于支付参与项目研究的研究生和临时聘用人员的劳务性支出。发放标准参照申报单位现行规定执行，通过银行转账发放。劳务费主要用于支付参与本项目研究的研究生、临时聘用人员的劳务支出。')
    b += h2('（五）间接费用 24.0 万元') + p('用于补偿申报单位在项目实施过程中发生的管理支出、水电消耗与绩效支出，按有关规定比例核定。')
    b += h2('（六）其他说明') + p('预算执行过程中确需调整的，按照经费管理办法履行审批程序。结余资金按规定处理。')
    b += h1('十一、经费预算表') + p('单位：万元', sty='a6', jc='right', after=4)
    B = [('一、设备费', '28.0', '20.0', '8.0', 0), ('二、业务费', '112.0', '86.0', '26.0', 0), ('1. 材料费', '36.0', '30.0', '6.0', 1), ('2. 测试化验加工费', '42.0', '34.0', '8.0', 1), ('3. 燃料动力费', '6.0', '2.0', '4.0', 1), ('4. 差旅、会议费', '14.0', '10.0', '4.0', 1), ('5. 出版、文献、知识产权费', '8.0', '6.0', '2.0', 1), ('6. 其他费用', '6.0', '4.0', '2.0', 1), ('三、劳务费', '34.0', '24.0', '10.0', 0), ('四、间接费用', '24.0', '20.0', '4.0', 0)]
    b += tbl([190, 75, 75, 75], [['预算科目', '合计', '财政资金', '自筹资金']] + [[(a, {'pad': 20} if s else {}), (x, R), (y, R), (z, R)] for a, x, y, z, s in B] + [[('合计', C), ('198.0', R), ('150.0', R), ('48.0', R)]], header=True, bold=(11,))
    b += h2('分年度预算', before=14) + tbl([91, 81, 81, 81, 81], [['资金来源', '第一年度', '第二年度', '第三年度', '小计'], ['财政资金'] + [(v, R) for v in ('60.0', '55.0', '35.0', '150.0')], ['自筹资金'] + [(v, R) for v in ('20.0', '16.0', '12.0', '48.0')]], header=True)
    b += h2('填表说明', before=14) + ''.join(p(t) for t in ['1. 本表金额保留一位小数，各科目合计为该科目财政资金与自筹资金之和。', '2. 间接费用按规定比例核定，不得在直接费用中重复列支。', '3. 自筹资金由申报单位统筹安排，按年度拨付到位，并提供相应证明。', '4. 单价较高的设备须在预算说明中写明用途与必要性。'])
    b += h1('十二、参考文献')
    for t in ['[1]\tWEN C M, ZHANG C W, XU R, et al. Rapid prediction of flavonoid content in Epimedium sagittatum by infrared spectroscopy[J]. Zhongguo Zhong Yao Za Zhi, 2022, 47(22): 6020-6026. DOI: 10.19540/j.cnki.cjcmm.20220809.102.', '[2]\tHUANG W J, ZENG S H, XIAO G, et al. Elucidating the biosynthetic and regulatory mechanisms of flavonoid-derived bioactive components in Epimedium sagittatum[J]. Frontiers in Plant Science, 2015, 6: 689. DOI: 10.3389/fpls.2015.00689.', '[3]\tCHEN J J, XU Y Q, WEI G Y, et al. Chemotypic and genetic diversity in Epimedium sagittatum from different geographical regions of China[J]. Phytochemistry, 2015, 116: 180-187. DOI: 10.1016/j.phytochem.2015.04.005.', '[5]\tYANG L L, ZHANG F, YAN Y C, et al. A comprehensive analysis to elucidate the effects of spraying mineral elements on the accumulation of flavonoids in Epimedium sagittatum during the harvesting period[J]. Metabolites, 2023, 13(2): 294. DOI: 10.3390/metabo13020294.', '[6]\tXIE S S, ZENG M N, ZHANG J K, et al. Epimesatines A-I, nine undescribed prenylated flavonoids with SPHK1 inhibitory activities from Epimedium sagittatum maxim.[J]. Phytochemistry, 2022, 202: 113314. DOI: 10.1016/j.phytochem.2022.113314.', '[7]\tWANG R, ZENG M N, ZHANG B B, et al. Epimedium sagittatum Maxim ameliorates adriamycin-induced nephropathy by restraining inflammation and apoptosis via the PI3K/AKT signaling pathway[J]. Immunity, Inflammation and Disease, 2023, 11(6): e904. DOI: 10.1002/iid3.904.']: b += p(t, sty='ref')
    b += h1('十三、附件清单与承诺') + h2('（一）附件清单')
    b += tbl([38, 210, 167], [['序号', '附件名称', '说明'], [('1', C), '合作协议', '合作协议编号：请填写'], [('2', C), '科技查新报告', '由具有资质的机构出具']], header=True)
    b += h2('（二）项目负责人承诺', before=14) + p('本人承诺申报书内容真实、完整，不存在弄虚作假、重复申报等情形；项目立项后，将严格按照计划组织实施，按时报送进展情况，合理使用经费，并接受监督检查。')
    b += n('项目负责人（签字）：\t2026年12月20日', tabs=tab(414, 'right'), before=32, after=30)
    b += h2('（三）申报单位意见') + p('经审核，本项目申报材料符合要求，同意推荐。本单位将提供必要的条件保障，落实自筹资金，并对项目实施进行管理与监督。')
    b += n('单位负责人（签字）：\t（单位公章）', tabs=tab(414, 'right'), before=46) + n('2026年12月20日', jc='right', before=18); PAGES.append(H[0])
    for i, x in enumerate(PAGES): print(f'  第 {i+1} 页约 {x:.0f} / 698', '← 超出' if x > 698 else '')
    docx('grant.docx', b, '2027年度贵州省科技支撑计划项目申报书', title_pg=True, who='陈立言', comments=[(1, '此处建议补充数据来源。'), (2, '梯度设置的依据请在答辩时说明。'), (3, '是否有监测方案？请与正文对应。')], images={'flow.png': flow()}, total=14)

# ───────────────────────── 通知、纪要 ─────────────────────────
def notice(): 
    H[0] = 0; b = p(r('关于开展2026年度\n教职工考核工作的通知', sz=18), sty='T', raw=True, before=14, after=20) + n('各部门、各教学单位：')
    b += p('为做好本年度教职工考核工作，客观评价教职工履职情况，根据学校有关规定，现将有关事项通知如下。') + h2('一、考核范围')
    b += p('全校在编在岗教职工及人事代理人员均应参加年度考核。本年度新进人员按实际在岗时间参加考核，只写评语，不定等次。因病、因事累计请假超过半年的人员，不参加本年度考核。', line=1.0)
    b += h2('二、时间安排') + ''.join(p(t) for t in ['（一）2026年12月31日前，教职工完成个人总结，填写考核登记表。', '（二）2027年1月8日前，各部门完成民主测评与部门评议，提出考核等次建议。', '（三）2027年1月5日至1月9日，公示考核结果。', '（四）2027年1月15日前，人事部门汇总归档。'])
    b += h2('三、考核内容') + p('考核内容包括德、能、勤、绩、廉五个方面，重点考核履行岗位职责的实际表现。教学人员侧重教学质量与教研成果，管理人员侧重服务质量与工作效率，工勤人员侧重岗位任务完成情况。')
    b += h2('四、等次与比例') + p('考核结果分为优秀、合格、基本合格和不合格四个等次。优秀等次人数按学校规定比例控制，由各部门在限额内推荐，学校考核工作小组审定。'); print(f'  通知第 1 页约 {H[0]:.0f}')
    b += h2('五、材料报送', pb=True) + p('请各部门填写《考核结果汇总表》（附件3），由部门负责人签字并加盖公章后，将纸质版一式两份报送人事部门，电子版发送至指定邮箱。')
    b += h2('六、工作要求') + p('各部门要高度重视，严格程序，坚持客观公正。考核过程中如有异议，教职工可以在公示期内向人事部门提出书面意见，人事部门应在五个工作日内答复。')
    b += p('附件：1. 考核登记表', before=26) + p('2. 考核工作日程', ind='w:left="840" w:firstLineChars="0" w:firstLine="0"') + n('人事处', jc='right', before=46) + n('2026年12月22日', jc='right')
    docx('notice.docx', b, '关于开展2026年度教职工考核工作的通知', total=2)
def minutes():
    TH = {'th': 1}; b = p(r('教研室会议纪要', sz=18), sty='T', raw=True, before=14, after=18)
    b += tbl([67, 155, 67, 126], [[('时间', TH), '2026年12月15日 14:30', ('地点', TH), '综合楼 305 会议室'], [('主持', TH), '教研室主任', ('记录', TH), '教学秘书']], head=0, rh=24)
    for h, t in [('一、期末教学安排', '会议确定，本学期期末考试安排在2027年1月11日至1月15日。各课程负责人于2026年12月28日前提交试卷与评分标准，由教研室统一审核。'), ('二、教学资料归档', '教案、作业样本和课程总结于2027年1月20日前归档。归档材料由教学秘书检查，缺项的及时补齐。'), ('三、下学期课程准备', '会议讨论了下学期课程分工。新开课程须在开学前完成教学大纲和前四周教案，并安排一次集体备课。'), ('四、其他事项', '请各位教师在放假前检查实验室水电与门窗，做好安全登记。')]: b += h2(h) + p(t)
    path = docx('minutes.docx', b, '教研室会议纪要')
    from msoffcrypto.format.ooxml import OOXMLFile
    with open(path, 'rb') as f, open(os.path.join(OUT, 'locked.docx'), 'wb') as g: OOXMLFile(f).encrypt('2026', g)

# ───────────────────────── 报销明细 ─────────────────────────
def expense():
    from openpyxl import Workbook
    from openpyxl.styles import Font, Alignment, Border, Side, PatternFill
    wb = Workbook(); ws = wb.active; ws.title = '报销明细'; s = Side(style='thin', color='FF333333'); bd = Border(s, s, s, s); f = Font(name='宋体', size=11)
    ws['A1'] = '差旅费报销明细'; ws.merge_cells('A1:F1')
    for j, h in enumerate(['日期', '项目', '说明', '数量', '单价（元）', '金额（元）']): ws.cell(2, j + 1, h)
    d = datetime.date
    rows = [(d(2026, 12, 7), '高铁二等座', '昆明—成都（往返）', 2, 536.5), (d(2026, 12, 7), '住宿费', '3 晚', 3, 420), (d(2026, 12, 8), '会议注册费', '1 人', 1, 600), (d(2026, 12, 9), '市内交通', '出租车、地铁', 1, 153), (d(2026, 12, 10), '伙食补助', '4 天', 4, 100)]; vals = {}
    for i, x in enumerate(rows):
        for j, v in enumerate(x): ws.cell(i + 3, j + 1, v)
        ws.cell(i + 3, 6, f'=D{i+3}*E{i+3}'); vals[f'F{i+3}'] = x[3] * x[4]; ws.cell(i + 3, 1).number_format = 'yyyy-mm-dd' if i != 3 else 'd/m/yyyy;@'
        for c in 'EF': ws[f'{c}{i+3}'].number_format = '#,##0.00'
    ws['A9'] = '合计（小写）'; ws.merge_cells('A9:E9'); ws['F9'] = '=SUM(F3:F7)'; vals['F9'] = sum(vals.values()); ws['F9'].number_format = '#,##0.00'; ws['A10'] = '合计（大写）'; ws['B10'] = '叁仟肆佰陆拾捌元整'; ws.merge_cells('B10:F10'); ws['A11'] = '附单据'; ws['B11'] = '6 张'; ws.merge_cells('B11:F11')
    ws['A6'].number_format = 'm/d/yyyy'
    for row in ws['A1:F11']:
        for c in row:
            c.font = f; c.border = bd; c.alignment = Alignment(horizontal='right' if c.column >= 4 and c.row > 2 or c.row == 9 else 'center' if c.row < 3 else 'left', vertical='center')
            if c.row == 2: c.font = Font(name='黑体', size=11); c.fill = PatternFill('solid', fgColor='FFF5F6F6')
    for c in ('B10', 'B11'): ws[c].alignment = Alignment(horizontal='left', vertical='center')
    ws['A1'].font = Font(name='黑体', size=16)
    for c, w in zip('ABCDEF', (16, 18, 30, 9, 14, 16)): ws.column_dimensions[c].width = w
    ws.row_dimensions[1].height = 36
    for i in range(2, 12): ws.row_dimensions[i].height = 22
    ws.page_setup.orientation = 'landscape'; ws.page_setup.paperSize = 9
    o = wb.create_sheet('明细-旧'); [o.append(['2026-11-%02d' % i, '交通费', 20 + i]) for i in range(1, 25)]
    h = wb.create_sheet('草稿'); h.sheet_state = 'hidden'; h.append(['待核对']); h.append(['住宿费按三晚计算，票据另附']); h.append(['合计', 3468])
    wb.properties.creator = ''; wb.properties.lastModifiedBy = ''; bio = io.BytesIO(); wb.save(bio); zi = zipfile.ZipFile(bio)
    with zipfile.ZipFile(os.path.join(OUT, 'expense.xlsx'), 'w', zipfile.ZIP_DEFLATED) as z:
        for i in zi.infolist():
            data = zi.read(i)
            if i.filename.endswith('sheet1.xml'): t = data.decode(); t = re.sub(r'<c r="(F\d+)"([^>]*)><f>(.*?)</f><v\s*/?>(</v>)?</c>', lambda m: f'<c r="{m[1]}"{m[2]}><f>{m[3]}</f><v>{vals[m[1]]:g}</v></c>', t); assert '<v>3486</v>' in t; data = t.encode()
            if i.filename.endswith('sheet2.xml'): data = data[:len(data) * 2 // 3]  # 有意截断，用于演示“部分内容无法读取”
            z.writestr(zipfile.ZipInfo(i.filename, (2026, 12, 18, 16, 30, 0)), data, zipfile.ZIP_DEFLATED)

# ───────────────────────── 依据文件 ─────────────────────────
def pdf(name, body, foot, total=1):
    t = tempfile.mkdtemp(); src = docx(t + '/x.docx', body, foottext=foot, total=total); s = open(src, 'rb').read(); z = zipfile.ZipFile(io.BytesIO(s))
    with zipfile.ZipFile(src, 'w', zipfile.ZIP_DEFLATED) as o: [o.writestr(i, z.read(i).replace('"宋体"'.encode(), b'"Noto Serif CJK SC"').replace('"黑体"'.encode(), b'"Noto Sans CJK SC"').replace(b'Times New Roman', b'Liberation Serif')) for i in z.namelist()]
    env = {k: v for k, v in os.environ.items() if k != 'TMPDIR'}; subprocess.run(['soffice', '--headless', f'-env:UserInstallation=file://{t}/p', '--convert-to', 'pdf', '--outdir', t, src], check=True, capture_output=True, env=env); shutil.move(t + '/x.pdf', os.path.join(OUT, name)); shutil.rmtree(t)
FOOT = '本文件是交稿内置的示例，内容为虚构，不是任何单位发布的文件。'
def refs():
    T = lambda t: p(r(t, sz=18), sty='T', raw=True, before=10, after=14)
    a = T('2027年度科技支撑计划申报指南') + p('为推动特色产业提质增效，现启动2027年度贵州省科技支撑计划项目申报工作。有关要求如下。')
    for h, t in [('第一条　支持方向', '重点支持特色农业、中药材生态种植、农产品质量安全等领域的应用研究与示范推广。'), ('第二条　申报条件', '申报单位应具有独立法人资格，具备完成项目所需的科研条件。项目负责人同期主持项目不超过一项。'), ('第三条　经费与周期', '单个项目总经费原则上不超过200万元。项目实施周期一般不超过3年。'), ('第四条　格式要求', '申报书采用A4纸，页边距为上下2.54厘米、左右3.17厘米。正文使用宋体小四号，1.5倍行距。'), ('第五条　单位名称', '申报单位名称应与公章一致，不得使用简称。'), ('第六条　附件材料', '联合申报的须附合作协议；鼓励提供科技查新报告。'), ('第七条　报送方式', '申报书电子版与纸质版内容应当一致。逾期不予受理。')]: a += h2(h) + p(t)
    pdf('guide.pdf', a, FOOT)
    c = T('财务处关于规范经费预算编制的通知') + n('各部门、各项目组：') + p('为规范项目经费预算编制，提高预算质量，现将有关要求通知如下。')
    for h, t in [('第一条　编制依据', '预算应当依据研究任务据实编制，不得虚列支出。'), ('第二条　预算平衡', '各科目之和须与项目总经费一致。'), ('第三条　间接费用', '间接费用不得超过直接费用的30%。'), ('第四条　设备费', '单价10万元以上设备应单独列示并说明理由。'), ('第五条　其他', '预算调整按照学校经费管理办法执行。')]: c += h2(h) + p(t)
    pdf('budget.pdf', c + n('财务处', jc='right', before=40) + n('2026年11月18日', jc='right'), FOOT)
    m = h1('一、标题 1 示例', pb=False) + h2('（一）标题 2 示例') + p('正文示例。本模板用于申报书排版。') + cap('表 1　表格示例') + tbl([140, 140, 135], [['项目', '内容', '说明'], ['示例', '示例', '示例']], header=True)
    docx('template.dotx', m, '项目申报书', dotx=True, tblhead=True)
def broken():
    data = open(os.path.join(OUT, 'guide.pdf'), 'rb').read(); open(os.path.join(OUT, 'broken.pdf'), 'wb').write(data[:len(data) * 2 // 5])
    im = Image.new('RGB', (1240, 1754), '#fbfaf7'); d = ImageDraw.Draw(im); d.text((160, 220), '签字盖章页（示例图片）', font=font(52), fill='#222'); [d.text((160, 420 + i * 220), t, font=font(38), fill='#333') for i, t in enumerate(['项目负责人（签字）：', '单位负责人（签字）：', '日期：'])]; [d.line([560, 470 + i * 220, 1080, 470 + i * 220], fill='#555', width=2) for i in range(3)]; im.save(os.path.join(OUT, 'sign.jpg'), quality=82)
if __name__ == '__main__':
    grant(); notice(); minutes(); expense(); refs(); broken()
    for f in sorted(os.listdir(OUT)): print(f'{os.path.getsize(os.path.join(OUT, f))/1024:8.1f} KB  {f}')
