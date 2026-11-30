# -*- coding: utf-8 -*-
"""Writes a made-up "newer version" of a built-in module for the module-update tests:

  python make_update_fixture.py OUT.docx [--filled]

From the plugin's Resources\\Punctuation.docx: the version line becomes "Version 2.4, Rev 2-Nov-26",
the sent-question topic is reworded, a row is inserted in table 2 after row 1 (so the later rows of
that table move down), and table 4 row 3 (ellipsis-unfinished) is removed. With --filled, answers
are typed into the first yellow cells (a team's copy, which an update must refuse).
"""
import io, os, sys, zipfile
from xml.dom import minidom

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, '..', 'StyleGuidePlugin', 'Resources', 'Punctuation.docx')
W = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'

NEW_TOPIC = u'Semicolon in a list whose items already contain commas'
NEW_NIV = u'Semicolons separate the items of a long list (made up for the tests).'
REWORDED = u'End of a sentence that is a question, and its opening mark if your language has one'


def children(node, name):
    return [c for c in node.childNodes if c.nodeType == c.ELEMENT_NODE and c.localName == name]


def set_text(cell, text):
    """All the cell's text runs empty except the first, which gets the text."""
    ts = cell.getElementsByTagNameNS(W, 't')
    for i, t in enumerate(ts):
        while t.firstChild:
            t.removeChild(t.firstChild)
        if i == 0:
            t.appendChild(t.ownerDocument.createTextNode(text))
    if not ts:
        raise SystemExit('a cell without text runs')


def text_of(node):
    return u''.join(t.firstChild.data if t.firstChild else u'' for t in node.getElementsByTagNameNS(W, 't'))


def main():
    out = sys.argv[1]
    filled = '--filled' in sys.argv
    zin = zipfile.ZipFile(SOURCE)
    doc = minidom.parseString(zin.read('word/document.xml'))
    body = doc.getElementsByTagNameNS(W, 'body')[0]

    for p in children(body, 'p'):
        if text_of(p).startswith(u'Version '):
            ts = p.getElementsByTagNameNS(W, 't')
            for i, t in enumerate(ts):
                t.firstChild.data = u'Version 2.4, Rev 2-Nov-26' if i == 0 else u''
            break

    tables = children(body, 'tbl')
    # sent-question: table 1, row 2, topic cell.
    rows = children(tables[1], 'tr')
    set_text(children(rows[2], 'tc')[0], REWORDED)
    # A new row in table 2 after row 1.
    rows = children(tables[2], 'tr')
    new = rows[1].cloneNode(True)
    cells = children(new, 'tc')
    set_text(cells[0], NEW_TOPIC)
    set_text(cells[1], NEW_NIV)
    tables[2].insertBefore(new, rows[2])
    # ellipsis-unfinished: table 4, row 3.
    rows = children(tables[4], 'tr')
    tables[4].removeChild(rows[3])

    if filled:
        n = 0
        for tbl in tables[1:]:
            for tr in children(tbl, 'tr')[1:]:
                cell = children(tr, 'tc')[-1]
                if not cell.getElementsByTagNameNS(W, 't'):
                    p = cell.getElementsByTagNameNS(W, 'p')[0]
                    r = doc.createElementNS(W, 'w:r')
                    t = doc.createElementNS(W, 'w:t')
                    t.appendChild(doc.createTextNode(u'Our answer %d' % n))
                    r.appendChild(t)
                    p.appendChild(r)
                else:
                    set_text(cell, u'Our answer %d' % n)
                n += 1

    data = doc.toxml(encoding='UTF-8')
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as zout:
        for item in zin.infolist():
            zout.writestr(item, data if item.filename == 'word/document.xml' else zin.read(item.filename))
    print('wrote', out)


if __name__ == '__main__':
    main()
