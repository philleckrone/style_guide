# -*- coding: utf-8 -*-
"""For the demo video: a made-up module a team filled in the way some teams do, keeping a sister
project's answers in the yellow column and adding a column of its own after it.

    python make_team_doc.py SISTER.docx TEAM.docx OUT.docx

SISTER.docx and TEAM.docx are exports of the same module (the test host's export mode). OUT.docx is
SISTER.docx with, after each row's yellow cell, a green cell holding TEAM.docx's answer for that
row. In the header rows the yellow column is called "Sister project" and the new one "Our project".
No real project's answers are used.
"""
import sys
import zipfile
from xml.dom import minidom

W = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'


def kids(node, name):
    return [c for c in node.childNodes if c.nodeType == c.ELEMENT_NODE and c.localName == name]


def fill_of(cell):
    for shd in cell.getElementsByTagNameNS(W, 'shd'):
        return (shd.getAttributeNS(W, 'fill') or '').upper()
    return ''


def set_text(doc, cell, text):
    ts = cell.getElementsByTagNameNS(W, 't')
    for t in ts:
        t.parentNode.removeChild(t)
    p = cell.getElementsByTagNameNS(W, 'p')[0]
    for extra in cell.getElementsByTagNameNS(W, 'p')[1:]:
        extra.parentNode.removeChild(extra)
    runs = p.getElementsByTagNameNS(W, 'r')
    r = runs[0] if runs.length else p.appendChild(doc.createElementNS(W, 'w:r'))
    t = doc.createElementNS(W, 'w:t')
    t.setAttribute('xml:space', 'preserve')
    t.appendChild(doc.createTextNode(text))
    r.appendChild(t)


def text_of(cell):
    return u'\n'.join(u''.join(t.firstChild.data if t.firstChild else u'' for t in p.getElementsByTagNameNS(W, 't'))
                      for p in cell.getElementsByTagNameNS(W, 'p'))


def main():
    sister_path, team_path, out = sys.argv[1:4]
    zs = zipfile.ZipFile(sister_path)
    sister = minidom.parseString(zs.read('word/document.xml'))
    team = minidom.parseString(zipfile.ZipFile(team_path).read('word/document.xml'))
    s_tables = sister.getElementsByTagNameNS(W, 'tbl')
    t_tables = team.getElementsByTagNameNS(W, 'tbl')
    for s_tbl, t_tbl in zip(s_tables, t_tables):
        for s_tr, t_tr in zip(kids(s_tbl, 'tr'), kids(t_tbl, 'tr')):
            cells = kids(s_tr, 'tc')
            if not cells:
                continue
            last = cells[-1]
            new = last.cloneNode(True)
            for shd in new.getElementsByTagNameNS(W, 'shd'):
                shd.setAttributeNS(W, 'w:fill', 'C5E0B3')
            if fill_of(last) == 'FFF2CC':
                answer = text_of(kids(t_tr, 'tc')[-1])
                if answer.strip():
                    set_text(sister, new, answer)
                else:
                    for t in new.getElementsByTagNameNS(W, 't'):
                        t.parentNode.removeChild(t)
            elif text_of(last).strip():
                # A header row: name both answer columns.
                set_text(sister, last, u'Sister project')
                set_text(sister, new, u'Our project')
            else:
                continue
            s_tr.insertBefore(new, last.nextSibling)
    data = sister.toxml(encoding='UTF-8')
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as z:
        for item in zs.infolist():
            z.writestr(item, data if item.filename == 'word/document.xml' else zs.read(item.filename))
    print('wrote', out)


if __name__ == '__main__':
    main()
