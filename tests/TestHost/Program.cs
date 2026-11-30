using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using StyleGuide;

namespace StyleGuideTests
{
    /// <summary>
    /// Test host for the Style Guide plugin's Paratext-free code.
    ///   questions                       the module's questions and their ids (checks the map)
    ///   survey FOLDER [KEY]             runs the survey on a folder project and prints the findings
    ///   export FOLDER OUT.docx [ANSWERS.xml]   fills the module with the suggestions (or the answers file, with its topics)
    ///   import DOC.docx [ANSWERS.xml] [overwrite]  matches a filled-in document to the module and
    ///                                   prints what it would import; with ANSWERS.xml, applies it there
    ///   form FOLDER                     opens the window on a folder project
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length == 0)
            {
                Console.Error.WriteLine("usage: questions [FOLDER] | survey FOLDER [KEY] | export FOLDER OUT.docx [ANSWERS.xml] | import DOC.docx [ANSWERS.xml] [overwrite] [--column N] [--project FOLDER] | update FOLDER DOC.docx [--dry] | revert FOLDER | form FOLDER");
                return 2;
            }
            try
            {
                switch (args[0])
                {
                    case "questions": return Questions(args.Length > 1 ? args[1] : null);
                    case "survey": return Survey(args[1], args.Length > 2 ? args[2] : null);
                    case "export": return Export(args[1], args[2], args.Length > 3 ? args[3] : null);
                    case "import":
                    {
                        // import DOC [ANSWERS] [overwrite] [--column N] (N = offset from the yellow column; default: the last column with answers)
                        var rest = args.Skip(2).ToList();
                        int column = -1;
                        int ci = rest.IndexOf("--column");
                        if (ci >= 0) { column = int.Parse(rest[ci + 1]); rest.RemoveRange(ci, 2); }
                        string project = null;
                        int pi = rest.IndexOf("--project");
                        if (pi >= 0) { project = rest[pi + 1]; rest.RemoveRange(pi, 2); }
                        return Import(args[1], rest.Count > 0 && rest[0] != "overwrite" ? rest[0] : null, rest.Contains("overwrite"), column, project);
                    }
                    case "update": return Update(args[1], args[2], args.Contains("--dry"));
                    case "revert":
                        new StyleGuideSession(new FolderBookSource(args[1])).UseBuiltIn(CurrentModule());
                        Console.WriteLine("built-in version");
                        return 0;
                    case "form": return Form(args[1]);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
            Console.Error.WriteLine("unknown mode " + args[0]);
            return 2;
        }

        /// <summary>The module's document: the project folder's own version when it has one, else the built-in one.</summary>
        private static ModuleDoc DocFor(Module m, string folder)
        {
            return folder == null ? m.Doc : new StyleGuideSession(new FolderBookSource(folder)).DocOf(m);
        }

        private static int Questions(string folder)
        {
            Module m = CurrentModule();
            ModuleDoc doc = DocFor(m, folder);
            Console.WriteLine(doc.Title + " | " + doc.Version + " | " + doc.Questions.Count + " questions");
            int errors = 0;
            var ids = new HashSet<string>();
            foreach (Question q in doc.Questions)
            {
                string topic = q.Topic.Replace("\n", " / ").Trim();
                if (topic.Length > 60) topic = topic.Substring(0, 60);
                Console.WriteLine("{0,-20} {1}/{2,-3} {3,-16} {4} {5}", q.Id, q.TableIndex, q.RowIndex, q.SurveyKey, q.Prefill ? "y" : "n", topic);
                if (System.Text.RegularExpressions.Regex.IsMatch(q.Id, @"^t\d+r\d+$")) { Console.WriteLine("  ERROR: not in the map"); errors++; }
                if (!ids.Add(q.Id)) { Console.WriteLine("  ERROR: duplicate id"); errors++; }
            }
            Console.WriteLine(errors == 0 ? "OK" : errors + " ERRORS");
            return errors == 0 ? 0 : 1;
        }

        private static StyleGuideSession Surveyed(string folder)
        {
            var session = new StyleGuideSession(new FolderBookSource(folder));
            // SG_BOOKS="MAT MRK ...": survey only those books (as the Books button would).
            string only = Environment.GetEnvironmentVariable("SG_BOOKS");
            if (!string.IsNullOrEmpty(only))
            {
                var wanted = new HashSet<string>(only.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
                session.Choice = new BookChoice { ExcludedBooks = string.Join(" ", session.Source.Books.Where(b => !wanted.Contains(b.Code)).Select(b => b.Code).ToArray()) };
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            session.Survey(null);
            long read = watch.ElapsedMilliseconds;
            session.SurveyModule(CurrentModule());
            Console.Error.WriteLine("survey: {0} books, {1} verses, {2} segments, read {3} ms, {4} survey {5} ms",
                session.Text.BookCount, session.Text.VerseCount, session.Text.Segments.Count, read, CurrentModule().FileName, watch.ElapsedMilliseconds - read);
            return session;
        }

        private static int Survey(string folder, string key)
        {
            StyleGuideSession session = Surveyed(folder);
            Module m = CurrentModule();
            var keys = m.Questions.Select(q => q.SurveyKey).Where(k => k.Length > 0).Distinct().ToList();
            foreach (string k in keys)
            {
                if (key != null && k != key) continue;
                Finding f;
                if (!session.Findings.TryGetValue(k, out f))
                {
                    Console.WriteLine("== " + k + "  ERROR: no finding");
                    continue;
                }
                Console.WriteLine("== " + k);
                Console.WriteLine("   " + (f.Summary.Length > 0 ? f.AnswerText.Replace("\n", "\n   ") : "(no suggestion)"));
                foreach (Pattern p in f.Patterns)
                {
                    Console.WriteLine("   - " + p.Label + (p.NoCount ? "" : ": " + p.Count));
                    foreach (Example e in p.Examples.Take(key != null ? 25 : 2))
                        Console.WriteLine("       {0,-16} {1}[{2}]{3}", e.Reference, Last(e.Before, 30), e.Match, First(e.After, 30));
                }
            }
            if (key == null)
                foreach (Question q in m.Questions.Where(q => q.Refs.Count > 0))
                {
                    Pattern v = session.VersesFor(q, m);
                    foreach (Example e in v.Examples)
                        Console.WriteLine("   verse {0,-10} {1}", e.Reference, First(e.Match, 110));
                }
            return 0;
        }

        private static int Export(string folder, string outPath, string answersPath)
        {
            Module m = CurrentModule();
            AnswerSet answers;
            StyleGuideSession session;
            if (answersPath != null)
            {
                answers = AnswerSet.Load(answersPath);
                session = new StyleGuideSession(new FolderBookSource(folder));
            }
            else
            {
                session = Surveyed(folder);
                answers = new AnswerSet();
                session.Prefill(m, answers);
            }
            ModuleDoc doc = session.DocOf(m);
            var map = new Dictionary<Question, string>();
            foreach (Question q in doc.Questions)
            {
                Answer a = answers.Get(q.Id);
                if (a != null && a.Text.Length > 0) map[q] = a.Text;
            }
            var topics = new Dictionary<Question, string>();
            foreach (Question q in doc.Questions)
            {
                string t = answers.TopicFor(q.Id);
                if (t != null) topics[q] = t;
            }
            using (Stream template = session.OpenTemplate(m)) doc.Export(template, map, topics, outPath);
            Console.WriteLine("exported {0} answers and {1} topics to {2}", map.Count, topics.Count, outPath);
            return 0;
        }

        private static int Import(string docPath, string answersPath, bool overwrite, int column, string project)
        {
            Module m = CurrentModule();
            ModuleDoc mdoc = DocFor(m, project);
            FilledDoc doc;
            using (var file = new FileStream(docPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) doc = ModuleDoc.ReadFilled(file);
            string title;
            Module of = Importer.ModuleOf(doc, out title);
            Console.WriteLine("document: {0} | {1} | module {2}", title, doc.Version, of != null ? of.FileName : "?");
            foreach (AnswerColumn col in doc.Columns) Console.WriteLine("column {0} | {1} | {2} answers", col.Offset, col.Headers, col.Count);
            if (column < 0) column = doc.Columns[doc.Columns.Count - 1].Offset;
            ImportResult result = Importer.Match(mdoc, doc, column);
            foreach (ImportMatch x in result.Matches)
            {
                Console.WriteLine("match {0,-20} {1}/{2} <- {3}/{4}{7}  {5}{6}", x.Question.Id, x.Question.TableIndex, x.Question.RowIndex,
                    x.Row.TableIndex, x.Row.RowIndex, First(x.Answer.Replace("\n", " / "), 60), x.Topic != null ? "  [topic: " + First(x.Topic.Replace("\n", " / "), 40) + "]" : "", x.Similar ? " similar" : "");
            }
            foreach (DocRow row in result.Unmatched)
                Console.WriteLine("unmatched {0}/{1}  {2}", row.TableIndex, row.RowIndex, First(ModuleDoc.ComposeTopic(row.TopicCells, row.Niv, true).Replace("\n", " / "), 60));
            Console.WriteLine("matched {0}, answers {1}, topics {2}, unmatched {3}", result.Matches.Count,
                result.Matches.Count(x => x.Answer.Length > 0), result.Matches.Count(x => x.Topic != null), result.Unmatched.Count);
            if (answersPath == null) return 0;
            AnswerSet answers = AnswerSet.Load(answersPath);
            if (answers.Locked)
            {
                Console.WriteLine("LOCKED: nothing imported");
                return 3;
            }
            Console.WriteLine("conflicts {0}", Importer.Conflicts(result, answers));
            ImportCounts c = Importer.Apply(result, answers, overwrite);
            answers.Module = m.Name;
            answers.DocVersion = mdoc.Version;
            answers.Save(answersPath);
            Console.WriteLine("added {0}, same {1}, replaced {2}, kept {3}, topics {4}", c.Added, c.Same, c.Replaced, c.Kept, c.Topics);
            return 0;
        }

        /// <summary>update FOLDER DOC: makes DOC the project's version of the module (exit 4 = refused).</summary>
        private static int Update(string folder, string docPath, bool dry)
        {
            Module m = CurrentModule();
            var session = new StyleGuideSession(new FolderBookSource(folder));
            UpdateReport r;
            ModuleDoc doc;
            try
            {
                doc = StyleGuideSession.ReadUpdate(m, docPath, out r);
            }
            catch (InvalidDataException ex)
            {
                Console.WriteLine("REFUSED: " + ex.Message);
                return 4;
            }
            Console.WriteLine("version {0} (now {1}, compare {2})", doc.Version, session.DocOf(m).Version, ModuleDoc.CompareVersions(doc.Version, session.DocOf(m).Version));
            Console.WriteLine("kept {0}, reworded {1}, new {2}, gone {3}, filled-in {4}", r.Kept.Count, r.Reworded.Count, r.New.Count, r.Gone.Count, r.FilledIn);
            foreach (Question q in r.Reworded) Console.WriteLine("reworded {0} {1}/{2}", q.Id, q.TableIndex, q.RowIndex);
            foreach (Question q in r.New) Console.WriteLine("new {0}", q.Id);
            foreach (Question q in r.Gone) Console.WriteLine("gone {0}", q.Id);
            if (r.LooksFilledIn)
            {
                Console.WriteLine("REFUSED: filled in");
                return 4;
            }
            if (!dry) session.UseUpdate(m, docPath);
            return 0;
        }

        private static int Form(string folder)
        {
            Application.EnableVisualStyles();
            var session = new StyleGuideSession(new FolderBookSource(folder));
            Application.Run(new StyleGuideForm(session, Strings.For(Environment.GetEnvironmentVariable("SG_LANG"))));
            return 0;
        }

        /// <summary>SG_MODULE (Punctuation by default).</summary>
        private static Module CurrentModule()
        {
            return Module.Named(Environment.GetEnvironmentVariable("SG_MODULE") ?? "") ?? Module.All[0];
        }

        private static string Last(string s, int n)
        {
            return s.Length <= n ? s : s.Substring(s.Length - n);
        }

        private static string First(string s, int n)
        {
            return s.Length <= n ? s : s.Substring(0, n);
        }
    }
}
