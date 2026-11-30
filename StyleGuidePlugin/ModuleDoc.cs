using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;

namespace StyleGuide
{
    /// <summary>One row of a module's tables that has an "Our Project" cell to fill in.</summary>
    public sealed class Question
    {
        public string Id = "";
        public string Section = "";
        public string Topic = "";
        public string Niv = "";
        public int TableIndex;
        public int RowIndex;
        /// <summary>Text the form already has in the answer cell ("Yes or No: ____"), or "".</summary>
        public string Prompt = "";
        /// <summary>The survey finding shown for this row (PunctuationSurvey or FootnoteSurvey keys), or "".</summary>
        public string SurveyKey = "";
        /// <summary>Whether the finding's summary is offered as the suggested answer.</summary>
        public bool Prefill;
        /// <summary>References of the module's examples, shown as the project's text at those verses.</summary>
        public readonly List<string> Refs = new List<string>();
        /// <summary>
        /// The topic columns' texts as Biblica wrote them (one, or two in Poetry's four-column
        /// tables). The team may reword the last one (TopicCell); the others stay.
        /// </summary>
        public readonly List<string> TopicCells = new List<string>();

        /// <summary>The index of the cell the team may reword.</summary>
        public int TopicCell
        {
            get { return Math.Max(0, TopicCells.Count - 1); }
        }

        /// <summary>Biblica's text of that cell.</summary>
        public string TopicCellText
        {
            get { return TopicCells.Count > 0 ? TopicCells[TopicCells.Count - 1] : ""; }
        }

        /// <summary>The topic with the team's wording of the last topic cell (null or "" = Biblica's).</summary>
        public string TopicWith(string edited)
        {
            if (string.IsNullOrEmpty(edited) || TopicCells.Count == 0) return Topic;
            var cells = new List<string>(TopicCells);
            cells[cells.Count - 1] = edited;
            return ModuleDoc.ComposeTopic(cells, Niv, false);
        }
    }

    /// <summary>One table row of a Word document, as the reader saw it.</summary>
    public sealed class DocRow
    {
        public string Section = "";
        public int TableIndex;
        public int RowIndex;
        /// <summary>The texts of all the row's cells.</summary>
        public readonly List<string> Cells = new List<string>();
        /// <summary>
        /// The row's yellow "Our Project" cell (the last one shaded FFF2CC), or -1. In Biblica's
        /// documents it is the last cell; a team may add columns after it (Kangean's own answers
        /// beside the Indonesian project's).
        /// </summary>
        public int AnswerIndex = -1;
        /// <summary>The answer column Import reads, as an offset from the yellow cell (0 = the yellow one).</summary>
        public int Column;

        public bool HasYellow
        {
            get { return AnswerIndex >= 0; }
        }

        /// <summary>The yellow cell, or the last cell in a row without yellow.</summary>
        private int Base
        {
            get { return AnswerIndex >= 0 ? AnswerIndex : Cells.Count - 1; }
        }

        /// <summary>The topic columns: all before NIV's (the one before the yellow cell), or the first of two.</summary>
        public List<string> TopicCells
        {
            get { int b = Base; return b <= 1 ? Cells.Take(1).ToList() : Cells.Take(b - 1).ToList(); }
        }

        public string Niv
        {
            get { int b = Base; return b >= 2 ? Cells[b - 1] : ""; }
        }

        /// <summary>The answer cell: the yellow one, or the chosen column after it ("" when the row has none there).</summary>
        public string Answer
        {
            get
            {
                int i = Base + (HasYellow ? Column : 0);
                return i >= 0 && i < Cells.Count ? Cells[i] : "";
            }
        }
    }

    /// <summary>
    /// An answer column of a filled-in document: the yellow one (Offset 0) or one a team added
    /// after it, with the headers it has in the tables and how many rows have text in it.
    /// </summary>
    public sealed class AnswerColumn
    {
        public int Offset;
        public string Headers = "";
        public int Count;
    }

    /// <summary>What happens to the questions when a project uses a newer version of a module.</summary>
    public sealed class UpdateReport
    {
        /// <summary>Questions of the new version that keep a built-in question's id (and its answer).</summary>
        public readonly List<Question> Kept = new List<Question>();
        /// <summary>Of those, the ones matched only by similar wording.</summary>
        public readonly List<Question> Reworded = new List<Question>();
        /// <summary>Questions only the new version has.</summary>
        public readonly List<Question> New = new List<Question>();
        /// <summary>Built-in questions the new version no longer has.</summary>
        public readonly List<Question> Gone = new List<Question>();
        /// <summary>Kept questions whose yellow cell has text Biblica's form does not: a filled-in copy, not a blank form.</summary>
        public int FilledIn;

        /// <summary>A team's filled-in copy rather than Biblica's blank form (a few changed prompts are normal in a new version).</summary>
        public bool LooksFilledIn
        {
            get { return FilledIn >= 5; }
        }
    }

    /// <summary>A filled-in module read back from Word (for Import).</summary>
    public sealed class FilledDoc
    {
        public string Title = "";
        public string Version = "";
        public readonly List<DocRow> Rows = new List<DocRow>();
        /// <summary>The paragraphs before the first table (the title, when it lost its Heading 1 style).</summary>
        public readonly List<string> Lead = new List<string>();
        /// <summary>The answer columns that have text (one in most documents).</summary>
        public readonly List<AnswerColumn> Columns = new List<AnswerColumn>();
    }

    /// <summary>
    /// A Biblica style-guide module (.docx). Its questions are the table rows whose last cell is
    /// the yellow "Our Project" cell (shading FFF2CC); the first column is the topic and the middle
    /// one NIV's practice. Export writes a copy of the .docx with those cells filled in.
    /// Paratext-free; reads the package with System.IO.Compression.
    /// </summary>
    public sealed class ModuleDoc
    {
        public const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        private const string DocumentPart = "word/document.xml";

        public readonly List<Question> Questions = new List<Question>();
        public string Title = "";
        public string Version = "";

        /// <summary>
        /// The texts of the column headers of the yellow column ("Our Project", "TEAM COMMENTS"...).
        /// Import uses them to tell a header row from a filled-in first row.
        /// </summary>
        public readonly HashSet<string> HeaderTexts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Our Project" };

        public static ModuleDoc Load(Stream docx)
        {
            var module = new ModuleDoc();
            string title, version;
            List<DocRow> rows = ReadRows(ReadDocument(docx), out title, out version, null);
            module.Title = title;
            module.Version = version;
            var headers = new Dictionary<int, string>();
            foreach (DocRow row in rows)
            {
                if (row.Cells.Count < 2) continue;
                // A first row with text in the yellow column is the column headers
                // ("Our Project", "TEAM COMMENTS"...), even when it is shaded yellow too.
                if (row.RowIndex == 0 && row.Answer.Trim().Length > 0)
                {
                    headers[row.TableIndex] = row.Answer.Trim();
                    continue;
                }
                // In Biblica's own form the yellow cell is the last one.
                if (row.AnswerIndex != row.Cells.Count - 1 || row.Answer.Trim().Equals("Our Project", StringComparison.OrdinalIgnoreCase)) continue;
                var q = new Question();
                q.Section = row.Section;
                q.TableIndex = row.TableIndex;
                q.RowIndex = row.RowIndex;
                q.TopicCells.AddRange(row.TopicCells);
                q.Niv = row.Niv;
                q.Topic = ComposeTopic(q.TopicCells, q.Niv, true);
                q.Prompt = row.Answer;
                module.Questions.Add(q);
            }
            // Only the headers of tables that hold questions (Numbers' table of measures has its own).
            foreach (KeyValuePair<int, string> pair in headers)
                if (module.Questions.Any(q => q.TableIndex == pair.Key)) module.HeaderTexts.Add(pair.Value);
            return module;
        }

        /// <summary>
        /// Gives this document's questions (a newer version a project loaded) the ids, survey keys,
        /// prefill flags and example references of the built-in module's questions, matched as
        /// Import matches rows (RowMatcher). Questions with no match are new: id "new-t&lt;table&gt;r&lt;row&gt;",
        /// no survey. Returns what was kept, what is new and what is gone.
        /// </summary>
        public UpdateReport MapFrom(ModuleDoc builtIn)
        {
            var report = new UpdateReport();
            List<RowMatcher.Item> targets = builtIn.Questions.Select(q => RowMatcher.Of(q)).ToList();
            List<RowMatcher.Item> items = Questions.Select(q => RowMatcher.Of(q)).ToList();
            RowMatcher.Found[] found = RowMatcher.Match(targets, items, Version.Length > 0 && Version == builtIn.Version);
            var used = new HashSet<Question>();
            for (int i = 0; i < Questions.Count; i++)
            {
                Question q = Questions[i];
                q.Refs.Clear();
                if (found[i] == null)
                {
                    q.Id = "new-t" + q.TableIndex + "r" + q.RowIndex;
                    q.SurveyKey = "";
                    q.Prefill = false;
                    report.New.Add(q);
                    continue;
                }
                Question old = builtIn.Questions[found[i].Target];
                used.Add(old);
                q.Id = old.Id;
                q.SurveyKey = old.SurveyKey;
                q.Prefill = old.Prefill;
                q.Refs.AddRange(old.Refs);
                report.Kept.Add(q);
                if (found[i].Similar) report.Reworded.Add(q);
                // A blank form has the same prompt text as Biblica's built-in one; a filled-in copy does not.
                if (Importer.Norm(q.Prompt).Length > 0 && Importer.Norm(q.Prompt) != Importer.Norm(old.Prompt)) report.FilledIn++;
            }
            report.Gone.AddRange(builtIn.Questions.Where(q => !used.Contains(q)));
            return report;
        }

        /// <summary>
        /// Compares two version texts by their leading numbers ("2.4, Rev 2-Jan-26" &gt; "2.3, Rev
        /// 17-Dec-25"): negative, 0 or positive; 0 also when either has no number.
        /// </summary>
        public static int CompareVersions(string a, string b)
        {
            int[] x = VersionNumbers(a), y = VersionNumbers(b);
            if (x.Length == 0 || y.Length == 0) return 0;
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                int p = i < x.Length ? x[i] : 0, q = i < y.Length ? y[i] : 0;
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        private static int[] VersionNumbers(string v)
        {
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(v ?? "", @"^\s*(\d+(?:\.\d+)*)");
            if (!m.Success) return new int[0];
            return m.Groups[1].Value.Split('.').Select(s => { int n; return int.TryParse(s, out n) ? n : 0; }).ToArray();
        }

        /// <summary>
        /// The topic shown for a row: its topic cells joined by line breaks (Poetry: marker | what
        /// it is). In the names tables (Translation Considerations) the topic cell gives only the
        /// gender ("M", "Gender: M") and NIV's cell the name: shown as "Absalom (M)".
        /// </summary>
        public static string ComposeTopic(IList<string> cells, string niv, bool names)
        {
            string topic = cells.Count > 0 ? cells[0] : "";
            for (int c = 1; c < cells.Count; c++)
            {
                string more = cells[c];
                if (more.Trim().Length > 0) topic = topic.Trim().Length > 0 ? topic.TrimEnd() + "\n" + more : more;
            }
            if (names)
            {
                System.Text.RegularExpressions.Match gender = System.Text.RegularExpressions.Regex.Match(topic.Trim(), @"^(Gender:\s*)?([MF])$");
                string name = niv.Trim();
                if (gender.Success && name.Length > 0 && name.Length < 60 && name.IndexOf('\n') < 0)
                    topic = name + " (" + gender.Groups[2].Value + ")";
            }
            return topic;
        }

        /// <summary>
        /// Reads a module document a team filled in (this version or an older one), for Import.
        /// Throws InvalidDataException when the file is not a Word (.docx) document.
        /// </summary>
        public static FilledDoc ReadFilled(Stream docx)
        {
            XmlDocument doc;
            try
            {
                doc = ReadDocument(docx);
            }
            catch (InvalidDataException) { throw; }
            catch (Exception ex)
            {
                throw new InvalidDataException(ex.Message, ex);
            }
            var filled = new FilledDoc();
            filled.Rows.AddRange(ReadRows(doc, out filled.Title, out filled.Version, filled.Lead));
            FindColumns(filled);
            return filled;
        }

        /// <summary>
        /// The answer columns: the yellow one, and any a team added after it (offsets 1, 2...),
        /// each with the header texts it has in the tables' first rows and the number of question
        /// rows with text in it. Only columns with text are kept (the yellow one always when none has).
        /// </summary>
        private static void FindColumns(FilledDoc filled)
        {
            var yellowAt = new Dictionary<int, int>();   // table -> the yellow cell's index
            int extra = 0;
            foreach (DocRow row in filled.Rows)
            {
                if (!row.HasYellow) continue;
                if (!yellowAt.ContainsKey(row.TableIndex)) yellowAt[row.TableIndex] = row.AnswerIndex;
                extra = Math.Max(extra, row.Cells.Count - 1 - row.AnswerIndex);
            }
            for (int offset = 0; offset <= extra; offset++)
            {
                var column = new AnswerColumn { Offset = offset };
                var headers = new List<string>();
                foreach (DocRow row in filled.Rows)
                {
                    int at;
                    if (!yellowAt.TryGetValue(row.TableIndex, out at)) continue;
                    int i = (row.HasYellow ? row.AnswerIndex : at) + offset;
                    string text = i < row.Cells.Count ? row.Cells[i].Trim() : "";
                    if (text.Length == 0) continue;
                    if (row.RowIndex == 0 && !row.HasYellow)
                    {
                        string h = text.Replace("\n", " ");
                        if (!headers.Contains(h, StringComparer.OrdinalIgnoreCase)) headers.Add(h);
                    }
                    else if (row.HasYellow) column.Count++;
                }
                column.Headers = string.Join(" / ", headers.ToArray());
                if (column.Count > 0) filled.Columns.Add(column);
            }
            if (filled.Columns.Count == 0) filled.Columns.Add(new AnswerColumn { Offset = 0 });
        }

        /// <summary>
        /// Every row of the body's tables, with the section (Heading 2) it is under. lead (may be
        /// null) gets the non-empty paragraphs before the first table.
        /// </summary>
        private static List<DocRow> ReadRows(XmlDocument doc, out string title, out string version, List<string> lead)
        {
            var nsm = Namespaces(doc);
            var rows = new List<DocRow>();
            title = "";
            version = "";
            string section = "";
            int tableIndex = 0;
            XmlNode body = doc.SelectSingleNode("/w:document/w:body", nsm);
            if (body == null) throw new InvalidDataException("No document body");
            foreach (XmlNode node in body.ChildNodes)
            {
                if (node.LocalName == "p")
                {
                    string style = StyleOf(node, nsm);
                    string text = ParagraphText(node, nsm).Trim();
                    if (text.Length == 0) continue;
                    if (lead != null && tableIndex == 0) lead.Add(text);
                    if (style == "Heading1" && title.Length == 0) title = text;
                    else if (style == "Heading2") section = text;
                    else if (version.Length == 0 && text.StartsWith("Version ", StringComparison.Ordinal)) version = text.Substring(8).Trim();
                }
                else if (node.LocalName == "tbl")
                {
                    int rowIndex = 0;
                    foreach (XmlNode row in node.SelectNodes("w:tr", nsm))
                    {
                        var r = new DocRow { Section = section, TableIndex = tableIndex, RowIndex = rowIndex };
                        XmlNodeList cells = row.SelectNodes("w:tc", nsm);
                        foreach (XmlNode cell in cells) r.Cells.Add(CellText(cell, nsm));
                        for (int c = cells.Count - 1; c >= 0; c--)
                            if (IsYellow(cells[c], nsm)) { r.AnswerIndex = c; break; }
                        rows.Add(r);
                        rowIndex++;
                    }
                    tableIndex++;
                }
            }
            return rows;
        }

        /// <summary>A cell shaded in the module's yellow (FFF2CC).</summary>
        private static bool IsYellow(XmlNode cell, XmlNamespaceManager nsm)
        {
            var shd = cell.SelectSingleNode("w:tcPr/w:shd", nsm) as XmlElement;
            return shd != null && string.Equals(shd.GetAttribute("fill", W), "FFF2CC", StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------ export

        /// <summary>
        /// Copies the template to outPath and puts each answer (by question) into its "Our Project"
        /// cell, one paragraph per line, keeping the cell's paragraph and run formatting. Questions
        /// without an answer keep their cell as it was. The other package parts are not changed.
        /// </summary>
        public void Export(Stream template, IDictionary<Question, string> answers, string outPath)
        {
            Export(template, answers, null, outPath);
        }

        /// <summary>
        /// As above; topics (may be null) gives the team's wording of a question's topic cell,
        /// which replaces Biblica's text in that cell.
        /// </summary>
        public void Export(Stream template, IDictionary<Question, string> answers, IDictionary<Question, string> topics, string outPath)
        {
            using (var file = new FileStream(outPath, FileMode.Create, FileAccess.ReadWrite))
            {
                template.CopyTo(file);
                file.Position = 0;
                using (var zip = new ZipArchive(file, ZipArchiveMode.Update))
                {
                    ZipArchiveEntry entry = zip.GetEntry(DocumentPart);
                    XmlDocument doc;
                    using (Stream s = entry.Open()) doc = LoadXml(s);
                    var nsm = Namespaces(doc);
                    XmlNodeList tables = doc.SelectNodes("/w:document/w:body/w:tbl", nsm);
                    foreach (KeyValuePair<Question, string> pair in answers)
                    {
                        if (string.IsNullOrEmpty(pair.Value) || pair.Key.TableIndex >= tables.Count) continue;
                        XmlNodeList rows = tables[pair.Key.TableIndex].SelectNodes("w:tr", nsm);
                        if (pair.Key.RowIndex >= rows.Count) continue;
                        XmlNodeList cells = rows[pair.Key.RowIndex].SelectNodes("w:tc", nsm);
                        FillCell(doc, cells[cells.Count - 1], pair.Value, nsm);
                    }
                    if (topics != null)
                        foreach (KeyValuePair<Question, string> pair in topics)
                        {
                            if (string.IsNullOrEmpty(pair.Value) || pair.Key.TableIndex >= tables.Count) continue;
                            XmlNodeList rows = tables[pair.Key.TableIndex].SelectNodes("w:tr", nsm);
                            if (pair.Key.RowIndex >= rows.Count) continue;
                            XmlNodeList cells = rows[pair.Key.RowIndex].SelectNodes("w:tc", nsm);
                            if (pair.Key.TopicCell >= cells.Count - 1) continue;
                            ReplaceCellText(doc, cells[pair.Key.TopicCell], pair.Value, nsm);
                        }
                    entry.Delete();
                    ZipArchiveEntry replaced = zip.CreateEntry(DocumentPart, CompressionLevel.Optimal);
                    using (Stream s = replaced.Open())
                    {
                        var settings = new XmlWriterSettings();
                        settings.Encoding = new UTF8Encoding(false);
                        using (XmlWriter writer = XmlWriter.Create(s, settings)) doc.Save(writer);
                    }
                }
            }
        }

        /// <summary>
        /// Replaces a cell's paragraphs by the text, one paragraph per line, in the formatting of
        /// the cell's first paragraph and run.
        /// </summary>
        private static void ReplaceCellText(XmlDocument doc, XmlNode cell, string text, XmlNamespaceManager nsm)
        {
            XmlNodeList paragraphs = cell.SelectNodes("w:p", nsm);
            XmlNode pPr = null, rPr = null;
            if (paragraphs.Count > 0)
            {
                pPr = paragraphs[0].SelectSingleNode("w:pPr", nsm);
                rPr = paragraphs[0].SelectSingleNode("w:r/w:rPr", nsm);
                if (rPr == null && pPr != null) rPr = pPr.SelectSingleNode("w:rPr", nsm);
            }
            foreach (XmlNode p in paragraphs) cell.RemoveChild(p);
            foreach (string line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                cell.AppendChild(NewParagraph(doc, pPr, rPr, line));
        }

        private static XmlElement NewParagraph(XmlDocument doc, XmlNode pPr, XmlNode rPr, string line)
        {
            XmlElement p = doc.CreateElement("w", "p", W);
            if (pPr != null) p.AppendChild(pPr.CloneNode(true));
            if (line.Length > 0)
            {
                XmlElement r = doc.CreateElement("w", "r", W);
                if (rPr != null) r.AppendChild(rPr.CloneNode(true));
                XmlElement t = doc.CreateElement("w", "t", W);
                t.SetAttribute("xml:space", "preserve");
                t.InnerText = line;
                r.AppendChild(t);
                p.AppendChild(r);
            }
            return p;
        }

        private static void FillCell(XmlDocument doc, XmlNode cell, string answer, XmlNamespaceManager nsm)
        {
            XmlNodeList paragraphs = cell.SelectNodes("w:p", nsm);
            XmlNode pPr = null, rPr = null;
            if (paragraphs.Count > 0)
            {
                pPr = paragraphs[0].SelectSingleNode("w:pPr", nsm);
                rPr = paragraphs[0].SelectSingleNode("w:r/w:rPr", nsm);
                if (rPr == null && pPr != null) rPr = pPr.SelectSingleNode("w:rPr", nsm);
            }
            // A prompt the form already has in the cell ("Yes or No: ____") stays; the answer follows it.
            string[] lines = answer.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (XmlNode p in paragraphs)
            {
                string prompt = ParagraphText(p, nsm).Trim();
                // A label the answer fills in ("Decimal point:" answered by "Decimal point: ,") is replaced, not repeated.
                int colon = prompt.IndexOf(':');
                string label = colon > 0 ? prompt.Substring(0, colon + 1) : prompt;
                bool answered = label.Length >= 8 && lines.Any(l => l.TrimStart().StartsWith(label, StringComparison.CurrentCultureIgnoreCase));
                if (prompt.Length == 0 || answered) cell.RemoveChild(p);
            }
            foreach (string line in lines) cell.AppendChild(NewParagraph(doc, pPr, rPr, line));
        }

        // ------------------------------------------------------------ reading

        private static XmlDocument ReadDocument(Stream docx)
        {
            using (var zip = new ZipArchive(docx, ZipArchiveMode.Read, true))
            {
                ZipArchiveEntry entry = zip.GetEntry(DocumentPart);
                if (entry == null) throw new InvalidDataException("No " + DocumentPart);
                using (Stream s = entry.Open()) return LoadXml(s);
            }
        }

        private static XmlDocument LoadXml(Stream s)
        {
            var doc = new XmlDocument();
            doc.PreserveWhitespace = true;
            doc.XmlResolver = null;
            doc.Load(s);
            return doc;
        }

        private static XmlNamespaceManager Namespaces(XmlDocument doc)
        {
            var nsm = new XmlNamespaceManager(doc.NameTable);
            nsm.AddNamespace("w", W);
            return nsm;
        }

        private static string StyleOf(XmlNode p, XmlNamespaceManager nsm)
        {
            var style = p.SelectSingleNode("w:pPr/w:pStyle", nsm) as XmlElement;
            return style != null ? style.GetAttribute("val", W) : "";
        }

        /// <summary>A cell's text: its paragraphs joined by line breaks, without empty ones at the ends.</summary>
        private static string CellText(XmlNode cell, XmlNamespaceManager nsm)
        {
            var lines = new List<string>();
            foreach (XmlNode p in cell.SelectNodes(".//w:p", nsm))
                lines.Add(ParagraphText(p, nsm).TrimEnd());
            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
            while (lines.Count > 0 && lines[0].Length == 0) lines.RemoveAt(0);
            return string.Join("\n", lines.ToArray());
        }

        private static string ParagraphText(XmlNode p, XmlNamespaceManager nsm)
        {
            var sb = new StringBuilder();
            foreach (XmlNode n in p.SelectNodes(".//w:t | .//w:tab | .//w:br | .//w:noBreakHyphen", nsm))
            {
                if (n.LocalName == "t") sb.Append(n.InnerText);
                else if (n.LocalName == "tab") sb.Append('\t');
                else if (n.LocalName == "br") sb.Append('\n');
                else sb.Append('-');
            }
            return sb.ToString();
        }
    }
}
