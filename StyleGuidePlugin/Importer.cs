using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace StyleGuide
{
    /// <summary>One row of the imported document matched to a question of the module.</summary>
    public sealed class ImportMatch
    {
        public Question Question;
        public DocRow Row;
        /// <summary>The team's answer in the document, without the form's own prompt lines ("" = none).</summary>
        public string Answer = "";
        /// <summary>The document's wording of the topic cell when it differs from Biblica's (same version only), or null.</summary>
        public string Topic;
        /// <summary>Matched only by similar wording (another version reworded the topic): to be checked.</summary>
        public bool Similar;
    }

    /// <summary>
    /// Matches the rows of one version of a module to the rows (questions) of another, as Import
    /// and a module update both need. In order: the same table and row (in another version only
    /// with the same topic or NIV text), the same topic text (NIV's text breaks ties), the same
    /// NIV text (10+ letters), then similar wording in the same table (Similar = true).
    /// </summary>
    public static class RowMatcher
    {
        public sealed class Item
        {
            public int Table;
            public int Row;
            public string Topic = "";
            public string Niv = "";
        }

        public sealed class Found
        {
            public int Target;
            public bool Similar;
            /// <summary>Matched at the same table and row.</summary>
            public bool ByPosition;
        }

        public static Item Of(Question q)
        {
            return new Item { Table = q.TableIndex, Row = q.RowIndex, Topic = q.Topic, Niv = q.Niv };
        }

        public static Item Of(DocRow r)
        {
            return new Item { Table = r.TableIndex, Row = r.RowIndex, Topic = ModuleDoc.ComposeTopic(r.TopicCells, r.Niv, true), Niv = r.Niv };
        }

        /// <summary>For each item, the target it matches (null when none); each target is used once.</summary>
        public static Found[] Match(IList<Item> targets, IList<Item> items, bool sameVersion)
        {
            var found = new Found[items.Count];
            var taken = new bool[targets.Count];
            var byPosition = new Dictionary<string, int>();
            for (int t = 0; t < targets.Count; t++) byPosition[targets[t].Table + "/" + targets[t].Row] = t;

            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                int t;
                if (byPosition.TryGetValue(it.Table + "/" + it.Row, out t) && !taken[t]
                    && (sameVersion || Importer.Same(it.Topic, targets[t].Topic) || (Importer.Norm(it.Niv).Length > 0 && Importer.Same(it.Niv, targets[t].Niv))))
                {
                    taken[t] = true;
                    found[i] = new Found { Target = t, ByPosition = true };
                }
            }

            // Rows that moved (another version of the module): by topic text, then NIV's text.
            for (int i = 0; i < items.Count; i++)
            {
                if (found[i] != null) continue;
                Item it = items[i];
                int t = -1;
                if (Importer.Norm(it.Topic).Length > 0)
                {
                    List<int> c = Untaken(targets, taken, x => Importer.Same(x.Topic, it.Topic));
                    if (c.Count > 1) c = c.Where(x => Importer.Same(targets[x].Niv, it.Niv)).ToList();
                    if (c.Count == 1) t = c[0];
                }
                if (t < 0 && Importer.Norm(it.Niv).Length >= 10)
                {
                    List<int> c = Untaken(targets, taken, x => Importer.Same(x.Niv, it.Niv));
                    if (c.Count == 1) t = c[0];
                }
                if (t >= 0)
                {
                    taken[t] = true;
                    found[i] = new Found { Target = t };
                }
            }

            // Reworded rows: the most similar untaken row of the same table, when clearly the best.
            for (int i = 0; i < items.Count; i++)
            {
                if (found[i] != null) continue;
                Item it = items[i];
                if (Importer.Norm(it.Topic).Length == 0 && Importer.Norm(it.Niv).Length == 0) continue;
                int best = -1;
                double bestScore = 0, second = 0;
                for (int t = 0; t < targets.Count; t++)
                {
                    if (taken[t] || targets[t].Table != it.Table) continue;
                    double s = Math.Max(Dice(it.Topic, targets[t].Topic), Dice(it.Niv, targets[t].Niv));
                    if (s > bestScore) { second = bestScore; bestScore = s; best = t; }
                    else if (s > second) second = s;
                }
                if (best >= 0 && bestScore >= 0.5 && bestScore - second >= 0.1)
                {
                    taken[best] = true;
                    found[i] = new Found { Target = best, Similar = true };
                }
            }
            return found;
        }

        private static List<int> Untaken(IList<Item> targets, bool[] taken, Func<Item, bool> test)
        {
            var list = new List<int>();
            for (int t = 0; t < targets.Count; t++)
                if (!taken[t] && test(targets[t])) list.Add(t);
            return list;
        }

        /// <summary>Word overlap (Dice) of two texts, ignoring case, spacing and punctuation; 0 when either is empty.</summary>
        public static double Dice(string a, string b)
        {
            HashSet<string> x = Words(a), y = Words(b);
            if (x.Count == 0 || y.Count == 0) return 0;
            int common = x.Count(w => y.Contains(w));
            return 2.0 * common / (x.Count + y.Count);
        }

        private static HashSet<string> Words(string s)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (s == null) return set;
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormC) + " ")
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
                else if (sb.Length > 0) { set.Add(sb.ToString()); sb.Length = 0; }
            }
            return set;
        }
    }

    /// <summary>What Import found in a document, before anything is changed.</summary>
    public sealed class ImportResult
    {
        public string Title = "";
        public string Version = "";
        public readonly List<ImportMatch> Matches = new List<ImportMatch>();
        /// <summary>Rows with an answer (or reworded topic) that match no question of the module.</summary>
        public readonly List<DocRow> Unmatched = new List<DocRow>();
    }

    /// <summary>The counts of applying an import to the answers.</summary>
    public sealed class ImportCounts
    {
        public int Added;
        public int Same;
        public int Replaced;
        public int Kept;
        public int Topics;
    }

    /// <summary>
    /// Brings answers back from a module document filled in by a team, by hand or exported earlier,
    /// in this version of the module or an older one. Rows are matched by position (same table and
    /// row; in another version also the same topic or NIV text), otherwise by their topic text
    /// (NIV's text breaks ties), then by NIV's text alone.
    /// Paratext-free.
    /// </summary>
    public static class Importer
    {
        /// <summary>Which module the document is, by its title (Heading 1), or null.</summary>
        public static Module ModuleOf(FilledDoc doc)
        {
            string title = Norm(doc.Title);
            if (title.Length == 0) return null;
            foreach (Module m in Module.All)
                if (Norm(m.Doc.Title) == title) return m;
            return null;
        }

        /// <summary>The module of the document: by its Heading 1 title, else by a paragraph before the first table that is a module's title.</summary>
        public static Module ModuleOf(FilledDoc doc, out string title)
        {
            title = doc.Title;
            Module m = ModuleOf(doc);
            if (m != null) return m;
            foreach (string lead in doc.Lead)
            {
                string t = Norm(lead);
                if (t.Length == 0) continue;
                foreach (Module c in Module.All)
                    if (Norm(c.Doc.Title) == t) { title = lead; return c; }
            }
            return null;
        }

        /// <summary>Matches the document's rows to the module's questions, reading the yellow column.</summary>
        public static ImportResult Match(ModuleDoc module, FilledDoc doc)
        {
            return Match(module, doc, 0);
        }

        /// <summary>
        /// Matches the document's rows to the module's questions. column = the answer column to
        /// read, as an offset from the yellow one (AnswerColumn.Offset).
        /// </summary>
        public static ImportResult Match(ModuleDoc module, FilledDoc doc, int column)
        {
            var result = new ImportResult { Title = doc.Title, Version = doc.Version };
            bool sameVersion = doc.Version.Length > 0 && doc.Version == module.Version;
            foreach (DocRow row in doc.Rows) row.Column = column;

            // Tables that hold questions in the document: a yellow column, or a known header.
            // In a table with yellow, only the yellow rows are questions (Numbers' table of measures
            // has others); in one whose shading was lost (copied, restyled) every row may be.
            var questionTables = new HashSet<int>();
            var yellowTables = new HashSet<int>();
            foreach (DocRow row in doc.Rows)
            {
                if (row.Cells.Count < 2) continue;
                if (row.HasYellow) yellowTables.Add(row.TableIndex);
                if (row.HasYellow || (row.RowIndex == 0 && module.HeaderTexts.Contains(row.Answer.Trim()))) questionTables.Add(row.TableIndex);
            }
            var rows = new List<DocRow>();
            foreach (DocRow row in doc.Rows)
            {
                if (row.Cells.Count < 2 || !questionTables.Contains(row.TableIndex)) continue;
                if (yellowTables.Contains(row.TableIndex) && !row.HasYellow) continue;
                if (row.RowIndex == 0 && module.HeaderTexts.Contains(row.Answer.Trim())) continue;
                rows.Add(row);
            }

            List<RowMatcher.Item> targets = module.Questions.Select(q => RowMatcher.Of(q)).ToList();
            List<RowMatcher.Item> items = rows.Select(r => RowMatcher.Of(r)).ToList();
            RowMatcher.Found[] found = RowMatcher.Match(targets, items, sameVersion);
            for (int i = 0; i < rows.Count; i++)
            {
                if (found[i] != null) Add(result, module.Questions[found[i].Target], rows[i], sameVersion && found[i].ByPosition, found[i].Similar);
                else if (AnswerOf(null, rows[i]).Length > 0) result.Unmatched.Add(rows[i]);
            }
            // In the document's order.
            result.Matches.Sort((a, b) => a.Row.TableIndex != b.Row.TableIndex ? a.Row.TableIndex - b.Row.TableIndex : a.Row.RowIndex - b.Row.RowIndex);
            return result;
        }

        private static void Add(ImportResult result, Question q, DocRow row, bool sameVersion, bool similar)
        {
            var m = new ImportMatch { Question = q, Row = row, Answer = AnswerOf(q, row), Similar = similar };
            // Only in the same version can a different topic text be the team's own wording.
            if (sameVersion)
            {
                List<string> cells = row.TopicCells;
                string cell = cells.Count > 0 ? cells[cells.Count - 1] : "";
                if (cells.Count == q.TopicCells.Count && cell.Trim().Length > 0 && cell != q.TopicCellText) m.Topic = cell;
            }
            if (m.Answer.Length > 0 || m.Topic != null) result.Matches.Add(m);
        }

        /// <summary>
        /// The answer cell's text without the lines the form itself has there ("Yes or No: ____",
        /// "No answer needed."). A prompt label the team filled in ("Decimal point: ,") stays.
        /// </summary>
        public static string AnswerOf(Question q, DocRow row)
        {
            var prompts = new HashSet<string>(StringComparer.Ordinal);
            if (q != null)
                foreach (string line in q.Prompt.Split('\n'))
                    if (line.Trim().Length > 0) prompts.Add(line.Trim());
            var lines = row.Answer.Split('\n').Where(l => !prompts.Contains(l.Trim())).ToList();
            while (lines.Count > 0 && lines[0].Trim().Length == 0) lines.RemoveAt(0);
            while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0) lines.RemoveAt(lines.Count - 1);
            string text = string.Join("\n", lines.ToArray()).TrimEnd();
            // A cell holding only the header's word ("Our Project") is not an answer.
            return text.Trim().Equals("Our Project", StringComparison.OrdinalIgnoreCase) ? "" : text;
        }

        /// <summary>
        /// The matches whose answer differs from a reviewed answer already there. A survey
        /// suggestion nobody has reviewed is simply replaced by the team's document.
        /// </summary>
        public static int Conflicts(ImportResult result, AnswerSet answers)
        {
            int n = 0;
            foreach (ImportMatch m in result.Matches)
            {
                if (m.Answer.Length == 0) continue;
                Answer a = answers.Get(m.Question.Id);
                if (a != null && a.State == AnswerState.Reviewed && a.Text.Trim().Length > 0 && a.Text.TrimEnd() != m.Answer) n++;
            }
            return n;
        }

        /// <summary>
        /// Puts the matches into the answers. Imported answers count as reviewed (the team wrote
        /// them). A survey suggestion is replaced; a different reviewed answer only when overwrite is true.
        /// </summary>
        public static ImportCounts Apply(ImportResult result, AnswerSet answers, bool overwrite)
        {
            var counts = new ImportCounts();
            foreach (ImportMatch m in result.Matches)
            {
                if (m.Answer.Length > 0)
                {
                    Answer a = answers.Get(m.Question.Id);
                    if (a == null || a.Text.Trim().Length == 0)
                    {
                        answers.Answers[m.Question.Id] = new Answer { Text = m.Answer, State = AnswerState.Reviewed };
                        counts.Added++;
                    }
                    else if (a.Text.TrimEnd() == m.Answer)
                    {
                        a.State = AnswerState.Reviewed;   // the document confirms it
                        counts.Same++;
                    }
                    else if (overwrite || a.State == AnswerState.Suggested)
                    {
                        answers.Answers[m.Question.Id] = new Answer { Text = m.Answer, State = AnswerState.Reviewed };
                        counts.Replaced++;
                    }
                    else
                    {
                        counts.Kept++;
                    }
                }
                if (m.Topic != null && answers.TopicFor(m.Question.Id) != m.Topic)
                {
                    answers.Topics[m.Question.Id] = m.Topic;
                    counts.Topics++;
                }
            }
            return counts;
        }

        public static bool Same(string a, string b)
        {
            return Norm(a) == Norm(b);
        }

        /// <summary>Letters and digits only, lower case: spacing, punctuation and case are ignored.</summary>
        public static string Norm(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s.Normalize(NormalizationForm.FormC))
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }
}
