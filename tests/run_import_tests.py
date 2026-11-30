# -*- coding: utf-8 -*-
"""Import and module-update tests for the Style Guide plugin (1.17-1.19), through the test host.

For every module:
  1. answers for every question (some with two lines) + reworded topics for every 7th question
     -> export -> import into an empty answers file: the same answers (all Reviewed) and topics;
  2. import of the same export into reviewed answers that differ, without overwrite: those are
     kept; with overwrite: replaced; differing survey suggestions are replaced without asking;
  3. the blank Biblica module in "Style Guides" imports no answers;
  4. a locked answers file is refused.
Then an "older version" copy (one table row removed, version changed) is still matched by topic.
Usage: python tests\\run_import_tests.py
"""
import io, os, re, shutil, subprocess, sys, tempfile, zipfile
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
EXE = os.path.join(HERE, 'TestHost', 'bin', 'Release', 'StyleGuideTestHost.exe')
GUIDES = os.path.join(HERE, '..', '..', 'Style Guides')
MODULES = ['Punctuation', 'Footnotes', 'Headings', 'Hyphenation', 'Lists', 'Numbers', 'Poetry',
           'Quotations', 'Syntax', 'Letters', 'Markup', 'Translation']
BLANK = {
    'Punctuation': '_LangName Punctuation Module.docx', 'Footnotes': '_LangName Footnotes Module.docx',
    'Headings': '_LangName Headings Module.docx', 'Hyphenation': '_LangName Hyphenation Module.docx',
    'Lists': '_LangName Lists Module.docx', 'Numbers': '_LangName Numbers, Weights, Measures, Time Module.docx',
    'Poetry': '_LangName Poetry Module.docx', 'Quotations': '_LangName Quotations Module.docx',
    'Syntax': '_LangName Syntax Grammar Spelling Module.docx',
    'Letters': 'DRAFT__LangName Letters-Proclamations Module.docx',
    'Markup': 'DRAFT__LangName Markup and Layout Module.docx',
    'Translation': 'DRAFT__LangName Translation Considerations.docx',
}
failures = 0


def check(ok, what):
    global failures
    print(('  ok   ' if ok else '  FAIL ') + what)
    if not ok:
        failures += 1


def run(module, *args):
    env = dict(os.environ, SG_MODULE=module)
    p = subprocess.run([EXE] + list(args), env=env, capture_output=True)
    out = p.stdout.decode('utf-8', 'replace')
    if p.returncode not in (0, 3, 4):
        print(out, p.stderr.decode('utf-8', 'replace'))
        raise SystemExit('test host failed: %s %s' % (module, args))
    return p.returncode, out


def ids_of(module):
    _, out = run(module, 'questions')
    ids = []
    for line in out.splitlines()[1:]:
        m = re.match(r'^(\S+)\s+\d+/\d+', line)
        if m:
            ids.append(m.group(1))
    return ids


def write_answers(path, answers, topics, locked=False, state='suggested'):
    root = ET.Element('Answers', {'module': '', 'docVersion': ''})
    if locked:
        root.set('locked', 'yes')
    for i, t in answers.items():
        e = ET.SubElement(root, 'Answer', {'id': i, 'state': state})
        e.text = t
    for i, t in topics.items():
        e = ET.SubElement(root, 'Topic', {'id': i})
        e.text = t
    ET.ElementTree(root).write(path, encoding='utf-8', xml_declaration=True)


def read_answers(path):
    root = ET.parse(path).getroot()
    answers = {e.get('id'): (e.text or '', e.get('state')) for e in root.findall('Answer')}
    topics = {e.get('id'): e.text or '' for e in root.findall('Topic')}
    return answers, topics


def last_line(out):
    return [l for l in out.splitlines() if l.strip()][-1]


KANGEAN = os.path.join(HERE, 'fixtures', 'Kangean Punctuation Module.docx')
W = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'


def kangean_tests(work):
    """A user's document (1.19): version 2.0, title without Heading 1, the team's answers in a
    column added after the yellow one (which holds the Indonesian project's answers)."""
    print('Kangean Punctuation Module (version 2.0, added answer column)')
    _, out = run('Punctuation', 'import', KANGEAN)
    lines = out.splitlines()
    check('module Punctuation' in lines[0] and '2.0' in lines[0], 'recognised: ' + lines[0])
    cols = [l for l in lines if l.startswith('column ')]
    check(cols == ['column 0 | Indonesian Project / Our Project | 38 answers', 'column 1 | Kangean Project / Kangean | 38 answers'],
          'two answer columns: %s' % cols)
    similar = sorted(re.match(r'match (\S+)', l).group(1) for l in lines if l.startswith('match ') and ' similar ' in l)
    check(similar == sorted(['model-exegesis', 'model-layout', 'punct-guide', 'semicolon', 'semicolon-clauses', 'colon', 'emdash', 'parens']),
          'matched by similar wording: %s' % ' '.join(similar))
    empty = os.path.join(work, 'kangean.xml')
    write_answers(empty, {}, {})
    _, out = run('Punctuation', 'import', KANGEAN, empty)
    got, _ = read_answers(empty)
    check(len(got) == 38 and 'unmatched 0' in out, 'default (the added column): %d answers, %s' % (len(got), last_line(out)))
    check(got.get('sent-general', ('',))[0] == 'Same' and got.get('semicolon', ('',))[0].startswith('Sometimes, we will use semicolon')
          and got.get('parens', ('',))[0].startswith('Not used') and got.get('dash-aside', ('',))[0].startswith('Not used'),
          'Kangean answers in the right questions')
    write_answers(empty, {}, {})
    run('Punctuation', 'import', KANGEAN, empty, '--column', '0')
    got, _ = read_answers(empty)
    check(len(got) == 38 and got.get('slash', ('',))[0].startswith(u'We don’t use forward slash'), '--column 0: the Indonesian answers')


def added_column_tests(work, docx):
    """An export with a column added after the yellow one (every row: "Extra ..."): both columns are offered."""
    from xml.dom import minidom
    print('Added answer column (made up)')
    with zipfile.ZipFile(docx) as z:
        items = [(i, z.read(i.filename)) for i in z.infolist()]
    doc = minidom.parseString(dict((i.filename, d) for i, d in items)['word/document.xml'])
    n = 0
    for tr in doc.getElementsByTagNameNS(W, 'tr'):
        cells = [c for c in tr.childNodes if c.nodeType == c.ELEMENT_NODE and c.localName == 'tc']
        if not cells:
            continue
        last = cells[-1]
        copy = last.cloneNode(True)
        for t in copy.getElementsByTagNameNS(W, 't'):
            t.parentNode.removeChild(t)
        shd = copy.getElementsByTagNameNS(W, 'shd')
        for e in shd:
            e.setAttributeNS(W, 'w:fill', 'C5E0B3')
        p = copy.getElementsByTagNameNS(W, 'p')[0]
        r = doc.createElementNS(W, 'w:r')
        t = doc.createElementNS(W, 'w:t')
        t.appendChild(doc.createTextNode('Extra %d' % n))
        n += 1
        r.appendChild(t)
        p.appendChild(r)
        tr.insertBefore(copy, last.nextSibling)
    extra = os.path.join(work, 'Punctuation_extra.docx')
    with zipfile.ZipFile(extra, 'w', zipfile.ZIP_DEFLATED) as zout:
        for info, data in items:
            zout.writestr(info, doc.toxml(encoding='UTF-8') if info.filename == 'word/document.xml' else data)
    _, out = run('Punctuation', 'import', extra)
    cols = [l for l in out.splitlines() if l.startswith('column ')]
    check(len(cols) == 2 and cols[1].startswith('column 1 |'), 'two columns: %s' % cols)
    empty = os.path.join(work, 'extra.xml')
    write_answers(empty, {}, {})
    run('Punctuation', 'import', extra, empty)
    got, _ = read_answers(empty)
    check(len(got) == len(ids_of('Punctuation')) and all(v[0].startswith('Extra ') for v in got.values()), 'default: the added column (%d)' % len(got))
    write_answers(empty, {}, {})
    run('Punctuation', 'import', extra, empty, '--column', '0')
    got, _ = read_answers(empty)
    check(all(v[0].startswith('Answer for ' + k) for k, v in got.items()) and len(got) > 40, '--column 0: the yellow column (%d)' % len(got))


def update_tests(work):
    """A project loads a newer version of the module (made up: "2.4") and goes back (1.19)."""
    print('Module update (made-up Punctuation 2.4)')
    proj = os.path.join(work, 'proj', 'PDT15')
    os.makedirs(proj)
    shutil.copy(os.path.join(HERE, '..', '..', 'TestProject', 'PDT15', 'Settings.xml'), proj)
    newer = os.path.join(work, 'p24.docx')
    filled = os.path.join(work, 'p24_filled.docx')
    subprocess.run([sys.executable, os.path.join(HERE, 'make_update_fixture.py'), newer], check=True, capture_output=True)
    subprocess.run([sys.executable, os.path.join(HERE, 'make_update_fixture.py'), filled, '--filled'], check=True, capture_output=True)

    code, out = run('Punctuation', 'update', proj, newer, '--dry')
    check(code == 0 and 'kept 50, reworded 0, new 1, gone 1' in out and 'new new-t2r2' in out and 'gone ellipsis-unfinished' in out,
          'mapping: ' + ' / '.join(l for l in out.splitlines() if l.startswith(('kept', 'new', 'gone'))))
    check(not os.path.exists(os.path.join(proj, 'local', 'StyleGuide', 'modules')), '--dry changes nothing')
    code, out = run('Punctuation', 'update', proj, filled)
    check(code == 4 and 'REFUSED: filled in' in out, 'a filled-in copy is refused')
    code, out = run('Poetry', 'update', proj, newer)
    check(code == 4 and 'REFUSED' in out, 'another module is refused')

    run('Punctuation', 'update', proj, newer)
    path = os.path.join(proj, 'local', 'StyleGuide', 'modules', 'Punctuation.docx')
    check(os.path.exists(path), 'the newer form is kept in local\\StyleGuide\\modules')
    _, out = run('Punctuation', 'questions', proj)
    lines = out.splitlines()
    check('2.4, Rev 2-Nov-26' in lines[0] and lines[-1] == 'OK', 'questions of 2.4: ' + lines[0])
    pos = dict((m.group(1), m.group(2)) for m in (re.match(r'^(\S+)\s+(\d+/\d+)', l) for l in lines[1:]) if m)
    check(pos.get('semicolon-clauses') == '2/4' and pos.get('new-t2r2') == '2/2' and 'ellipsis-unfinished' not in pos,
          'ids follow the moved rows (semicolon-clauses at %s)' % pos.get('semicolon-clauses'))

    src = os.path.join(work, 'p24_answers.xml')
    write_answers(src, {'semicolon-clauses': 'Moved row answer', 'new-t2r2': 'New row answer', 'ellipsis-unfinished': 'Gone row answer'}, {})
    out_doc = os.path.join(work, 'p24_export.docx')
    run('Punctuation', 'export', proj, out_doc, src)
    with zipfile.ZipFile(out_doc) as z:
        xml = z.read('word/document.xml').decode('utf-8')
    check('Moved row answer' in xml and 'New row answer' in xml and 'Gone row answer' not in xml and NEW_TOPIC in xml,
          'export uses the 2.4 form')
    empty = os.path.join(work, 'p24_back.xml')
    write_answers(empty, {}, {})
    _, out = run('Punctuation', 'import', out_doc, empty, '--project', proj)
    got, _ = read_answers(empty)
    check(got.get('semicolon-clauses', ('',))[0] == 'Moved row answer' and got.get('new-t2r2', ('',))[0] == 'New row answer',
          'import into the project\'s 2.4: ' + last_line(out))

    run('Punctuation', 'revert', proj)
    _, out = run('Punctuation', 'questions', proj)
    check(not os.path.exists(path) and '2.3, Rev 17-Dec-25' in out.splitlines()[0], 'back to the built-in version')


NEW_TOPIC = u'Semicolon in a list whose items already contain commas'


def main():
    work = tempfile.mkdtemp(prefix='sg_import_')
    try:
        for module in MODULES:
            print(module)
            ids = ids_of(module)
            answers = {}
            for n, i in enumerate(ids):
                answers[i] = 'Answer for %s' % i + ('\nSecond line é' if n % 3 == 0 else '')
            topics = {i: 'Team wording for %s\nline two' % i for n, i in enumerate(ids) if n % 7 == 3}
            src = os.path.join(work, module + '_src.xml')
            write_answers(src, answers, topics)
            docx = os.path.join(work, module + '.docx')
            run(module, 'export', work, docx, src)

            # 1. round trip into an empty file
            empty = os.path.join(work, module + '_empty.xml')
            write_answers(empty, {}, {})
            _, out = run(module, 'import', docx, empty)
            got, got_topics = read_answers(empty)
            check({k: v[0] for k, v in got.items()} == answers, 'round trip: %d answers the same' % len(answers))
            check(all(v[1] == 'reviewed' for v in got.values()), 'imported answers are reviewed')
            check(got_topics == topics, 'round trip: %d topics the same' % len(topics))
            check('unmatched 0' in out, 'no unmatched rows')

            # 2. conflicts
            other = {i: 'Different %s' % i for i in ids[:5]}
            keep = os.path.join(work, module + '_keep.xml')
            write_answers(keep, other, {}, state='reviewed')
            _, out = run(module, 'import', docx, keep)
            got, _ = read_answers(keep)
            check('conflicts %d' % len(other) in out and all(got[i][0] == other[i] for i in other), 'without overwrite: %d kept' % len(other))
            over = os.path.join(work, module + '_over.xml')
            write_answers(over, other, {}, state='reviewed')
            run(module, 'import', docx, over, 'overwrite')
            got, _ = read_answers(over)
            check(all(got[i][0] == answers[i] for i in other), 'with overwrite: replaced')
            sugg = os.path.join(work, module + '_sugg.xml')
            write_answers(sugg, other, {})
            _, out = run(module, 'import', docx, sugg)
            got, _ = read_answers(sugg)
            check('conflicts 0' in out and all(got[i] == (answers[i], 'reviewed') for i in other), 'differing suggestions replaced without asking')

            # 3. the blank module
            blank = os.path.join(GUIDES, BLANK[module])
            if os.path.exists(blank):
                _, out = run(module, 'import', blank)
                m = re.search(r'matched (\d+), answers (\d+), topics (\d+), unmatched (\d+)', out)
                check(m and m.group(2) == '0' and m.group(3) == '0', 'blank Biblica module: ' + last_line(out))
                check(('module ' + module) in out.splitlines()[0], 'blank module recognised: ' + out.splitlines()[0])

            # 4. locked
            locked = os.path.join(work, module + '_locked.xml')
            write_answers(locked, {}, {}, locked=True)
            before = open(locked, 'rb').read()
            code, out = run(module, 'import', docx, locked)
            check(code == 3 and open(locked, 'rb').read() == before, 'locked file refused and unchanged')

        # 5. an "older version": remove one row of the second table and change the version
        print('Older version (Punctuation)')
        docx = os.path.join(work, 'Punctuation.docx')
        old = os.path.join(work, 'Punctuation_old.docx')
        with zipfile.ZipFile(docx) as z:
            items = [(i, z.read(i.filename)) for i in z.infolist()]
        out_zip = zipfile.ZipFile(old, 'w', zipfile.ZIP_DEFLATED)
        for info, data in items:
            if info.filename == 'word/document.xml':
                text = data.decode('utf-8')
                # Word splits "Version 2.3" into runs ("Version 2." + "3").
                assert '>Version 2.<' in text
                text = text.replace('>Version 2.<', '>Version 1.<', 1)
                tables = [m.start() for m in re.finditer(r'<w:tbl>', text)]
                start = tables[1]
                rows = [m.start() for m in re.finditer(r'<w:tr[ >]', text[start:])]
                a = start + rows[2]
                b = text.index('</w:tr>', a) + len('</w:tr>')
                text = text[:a] + text[b:]
                data = text.encode('utf-8')
            out_zip.writestr(info, data)
        out_zip.close()
        empty = os.path.join(work, 'old_empty.xml')
        write_answers(empty, {}, {})
        _, out = run('Punctuation', 'import', old, empty)
        got, got_topics = read_answers(empty)
        ids = ids_of('Punctuation')
        src_answers = {}
        for n, i in enumerate(ids):
            src_answers[i] = 'Answer for %s' % i + ('\nSecond line é' if n % 3 == 0 else '')
        wrong = [k for k, v in got.items() if v[0] != src_answers.get(k)]
        check(len(got) == len(ids) - 1 and not wrong, 'older version: %d of %d answers, none in the wrong row (%s)' % (len(got), len(ids), ','.join(wrong)))
        check(got_topics == {}, 'older version: no topic rewording imported')

        kangean_tests(work)
        added_column_tests(work, docx)
        update_tests(work)
    finally:
        shutil.rmtree(work, ignore_errors=True)
    print('FAILURES: %d' % failures if failures else 'ALL PASSED')
    return 1 if failures else 0


if __name__ == '__main__':
    sys.exit(main())
