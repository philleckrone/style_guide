using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProjectSettings;

namespace StyleGuide
{
    /// <summary>
    /// One project's survey: its Bible text, Settings.xml and the findings. The books are read
    /// once (again after Rescan or a change in Paratext); each module's survey runs the first
    /// time that module is shown (SurveyModule) and its findings are kept until the next read.
    /// </summary>
    public sealed class StyleGuideSession
    {
        public readonly IBookSource Source;
        public ProjectText Text;
        public List<SettingItem> Settings = new List<SettingItem>();
        public Dictionary<string, Finding> Findings = new Dictionary<string, Finding>();
        /// <summary>The footnotes of the Bible books (for the Footnotes module).</summary>
        public List<Footnote> Notes = new List<Footnote>();
        /// <summary>The headings of the Bible books (for the Headings module).</summary>
        public List<Para> Headings = new List<Para>();
        /// <summary>The USFM of the books that are not Bible text (FRT, BAK, XXA...).</summary>
        public Dictionary<int, string> OtherUsfm = new Dictionary<int, string>();
        /// <summary>Set when Paratext reports a change to the text after the survey.</summary>
        public volatile bool OutOfDate;
        /// <summary>The modules (by file name) whose survey has run on the current text.</summary>
        private readonly HashSet<string> surveyed = new HashSet<string>(StringComparer.Ordinal);
        private readonly object gate = new object();
        /// <summary>The books to survey (one choice for all modules).</summary>
        public BookChoice Choice = new BookChoice();

        public StyleGuideSession(IBookSource source)
        {
            Source = source;
        }

        public bool Surveyed
        {
            get { return Text != null; }
        }

        public string ProjectDirectory
        {
            get { return Source.ProjectDirectory; }
        }

        public string Setting(string name)
        {
            return SettingsFile.ValueOf(Settings, name) ?? "";
        }

        /// <summary>Whether the module's survey has run on the current text.</summary>
        public bool IsSurveyed(Module module)
        {
            lock (gate) return Text != null && surveyed.Contains(module.FileName);
        }

        /// <summary>
        /// Runs the module's own survey (once per reading of the text). The findings are merged
        /// into a new dictionary, so the window can keep reading the old one meanwhile.
        /// </summary>
        public void SurveyModule(Module module)
        {
            ProjectText text;
            List<SettingItem> settings;
            Dictionary<int, string> other;
            lock (gate)
            {
                if (Text == null || surveyed.Contains(module.FileName)) return;
                text = Text;
                settings = Settings;
                other = OtherUsfm;
            }
            string dir = Source.ProjectDirectory;
            var found = new Dictionary<string, Finding>();
            List<Footnote> notes = null;
            List<Para> headings = null;
            switch (module.FileName)
            {
                case "Punctuation": found = PunctuationSurvey.Run(text, settings, dir); break;
                case "Footnotes": notes = FootnoteSurvey.Run(text, settings, dir, found); break;
                case "Headings": headings = HeadingsSurvey.Run(text, other, settings, dir, found); break;
                case "Hyphenation": HyphenationSurvey.Run(text, settings, dir, found); break;
                case "Lists": ListsSurvey.Run(text, other, settings, found); break;
                case "Numbers": NumbersSurvey.Run(text, other, settings, found); break;
                case "Poetry": PoetrySurvey.Run(text, settings, dir, found); break;
                case "Quotations": QuotationsSurvey.Run(text, settings, found); break;
                case "Syntax": SyntaxSurvey.Run(text, settings, found); break;
                default:
                    // The draft modules: each question's key says what to look up (GeneralSurvey).
                    GeneralSurvey.Run(text, settings, dir, QuestionsOf(module).Select(q => q.SurveyKey).Where(k => k.Length > 0), found);
                    break;
            }
            lock (gate)
            {
                if (!ReferenceEquals(text, Text)) return;   // the text was read again meanwhile
                var merged = new Dictionary<string, Finding>(Findings);
                foreach (KeyValuePair<string, Finding> kv in found) merged[kv.Key] = kv.Value;
                Findings = merged;
                if (notes != null) Notes = notes;
                if (headings != null) Headings = headings;
                surveyed.Add(module.FileName);
            }
        }

        /// <summary>Reads Settings.xml and every book; the modules' surveys run later (SurveyModule).</summary>
        public void Survey(Action<string> progress)
        {
            string dir = Source.ProjectDirectory;
            var settings = new List<SettingItem>();
            string settingsPath = dir != null ? Path.Combine(dir, "Settings.xml") : null;
            if (settingsPath != null && File.Exists(settingsPath)) settings = SettingsFile.Read(settingsPath);
            StyleSheets styles = StyleSheets.Load(dir, SettingsFile.ValueOf(settings, "StyleSheet"));

            var text = new ProjectText();
            OutOfDate = false;
            var other = new Dictionary<int, string>();
            BookChoice choice = Choice;
            foreach (BookId book in Source.Books)
            {
                if (choice.IsExcluded(book))
                {
                    text.NotChosen.Add(book.Number);   // never read
                    continue;
                }
                if (progress != null) progress(book.Code);
                string usfm;
                try
                {
                    usfm = Source.GetBook(book.Number);
                }
                catch (Exception)
                {
                    continue;   // a book Paratext cannot give is left out
                }
                if (Books.IsScripture(book.Code)) text.AddBook(book.Number, usfm, styles);
                else if (!string.IsNullOrEmpty(usfm)) other[book.Number] = usfm;
            }
            lock (gate)
            {
                surveyed.Clear();
                Findings = new Dictionary<string, Finding>();
                Notes = new List<Footnote>();
                Headings = new List<Para>();
                OtherUsfm = other;
                Settings = settings;
                Text = text;
            }
        }

        public Finding FindingFor(Question q)
        {
            Finding f;
            return q.SurveyKey.Length > 0 && Findings.TryGetValue(q.SurveyKey, out f) ? f : null;
        }

        /// <summary>The project's text at the question's example references (Refs).</summary>
        public Pattern VersesFor(Question q, Module module)
        {
            if (q.Refs.Count == 0 || Text == null) return null;
            var p = new Pattern("Your text at the NIV examples") { NoCount = true };
            foreach (string r in q.Refs)
            {
                string[] parts = r.Split(' ', ':');
                if (parts.Length < 3) continue;
                int book = Books.Number(parts[0]), chapter, verse;
                if (book == 0 || !int.TryParse(parts[1], out chapter) || !int.TryParse(parts[2], out verse)) continue;
                string usfm;
                // The verse's own text from the USFM (no headings); the tokenized text as a fallback.
                string t = Text.Usfm.TryGetValue(book, out usfm) ? FootnoteScanner.VerseText(usfm, chapter, verse) : null;
                if (t == null) t = Text.VerseText(ProjectText.Ref(book, chapter, verse));
                if (module != null && (module.Name == "Lists" || module.Name == "Poetry") && Text.Usfm.ContainsKey(book))
                {
                    var lines = HeadingsSurvey.Parse(book, Text.Usfm[book]).Where(x => !x.BeforeChapter1 && x.Text.Length > 0 && x.Marker != "c")
                        .Where(x => { int[] at = ListsSurvey.Position(x); return at[0] == chapter && at[1] == verse; }).ToList();
                    foreach (Para x in lines)
                        p.Examples.Add(new Example { Book = book, Chapter = chapter, Verse = verse, Match = "[\\" + x.Marker + "] " + x.Text });
                    if (lines.Count > 0) continue;
                }
                p.Examples.Add(new Example { Book = book, Chapter = chapter, Verse = verse, Match = t == null ? (Text.NotSurveyed(book) ? NotSurveyedText : "(not in the project)") : t.Length == 0 ? "(no text in this verse)" : t });
                if (module != null && module.Name == "Footnotes")
                    foreach (Footnote n in Notes.Where(n => n.Book == book && n.Chapter == chapter && n.Verse == verse))
                        p.Examples.Add(new Example { Book = book, Chapter = chapter, Verse = verse, InNote = true, Match = "[f] " + n.Text });
                if (module != null && module.Name == "Headings")
                    foreach (Para h in Headings.Where(h => h.Book == book && ((h.NextChapter == chapter && h.NextVerse == verse) || (h.Chapter == chapter && h.Verse == verse && h.Verse > 0))))
                        p.Examples.Add(new Example { Book = book, Chapter = chapter, Verse = verse, Match = "[\\" + h.Marker + "] " + h.Text });
            }
            return p;
        }

        public const string NotSurveyedText = "(book not surveyed)";

        public string AnswersPath(Module module)
        {
            return Source.ProjectDirectory == null ? null : AnswerSet.PathFor(Source.ProjectDirectory, module.FileName);
        }

        // ------------------------------------------------------------ the project's module documents

        private readonly Dictionary<string, ModuleDoc> docs = new Dictionary<string, ModuleDoc>();
        private readonly Dictionary<string, string> docProblems = new Dictionary<string, string>();

        /// <summary>
        /// Where a newer version of the module, loaded for this project, is kept:
        /// &lt;project&gt;\local\StyleGuide\modules\&lt;FileName&gt;.docx (null without a project folder).
        /// </summary>
        public string UpdatedPath(Module module)
        {
            string answers = AnswersPath(module);
            return answers == null ? null : Path.Combine(Path.Combine(Path.GetDirectoryName(answers), "modules"), module.FileName + ".docx");
        }

        /// <summary>Whether this project uses its own (newer) copy of the module's document.</summary>
        public bool IsUpdated(Module module)
        {
            return DocOf(module) != module.Doc;
        }

        /// <summary>Why the project's copy could not be used (it was then ignored), or null.</summary>
        public string UpdateProblem(Module module)
        {
            string p;
            lock (docs) return docProblems.TryGetValue(module.FileName, out p) ? p : null;
        }

        /// <summary>
        /// The module's document for this project: the newer copy the project loaded (its questions
        /// mapped onto the built-in ids, ModuleDoc.MapFrom), or the built-in one.
        /// </summary>
        public ModuleDoc DocOf(Module module)
        {
            lock (docs)
            {
                ModuleDoc d;
                if (docs.TryGetValue(module.FileName, out d)) return d;
                d = module.Doc;
                docProblems.Remove(module.FileName);
                string path = UpdatedPath(module);
                if (path != null && File.Exists(path))
                {
                    try
                    {
                        using (Stream s = File.OpenRead(path)) d = ModuleDoc.Load(s);
                        if (d.Questions.Count == 0) throw new InvalidDataException("no questions found");
                        d.MapFrom(module.Doc);
                    }
                    catch (Exception ex)
                    {
                        docProblems[module.FileName] = ex.Message;
                        d = module.Doc;
                    }
                }
                docs[module.FileName] = d;
                return d;
            }
        }

        public List<Question> QuestionsOf(Module module)
        {
            return DocOf(module).Questions;
        }

        /// <summary>The module's form for Export: the project's copy, or the built-in one.</summary>
        public Stream OpenTemplate(Module module)
        {
            return IsUpdated(module) ? File.OpenRead(UpdatedPath(module)) : module.OpenTemplate();
        }

        /// <summary>
        /// Reads a newer version of the module (Biblica's blank form) and maps its questions, without
        /// using it yet. Throws InvalidDataException when it is not this module's form.
        /// </summary>
        public static ModuleDoc ReadUpdate(Module module, string path, out UpdateReport report)
        {
            byte[] data = File.ReadAllBytes(path);
            FilledDoc filled;
            using (var s = new MemoryStream(data)) filled = ModuleDoc.ReadFilled(s);
            string title;
            Module of = Importer.ModuleOf(filled, out title);
            if (of != module) throw new InvalidDataException(of == null ? "not a module" : "module " + of.Name);
            ModuleDoc d;
            using (var s = new MemoryStream(data)) d = ModuleDoc.Load(s);
            if (d.Questions.Count == 0) throw new InvalidDataException("no questions found");
            report = d.MapFrom(module.Doc);
            return d;
        }

        /// <summary>Uses the file as the project's version of the module (copied into the project's local folder).</summary>
        public void UseUpdate(Module module, string path)
        {
            string target = UpdatedPath(module);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(path, target, true);
            Forget(module);
        }

        /// <summary>Goes back to the built-in version of the module (the project's copy is deleted).</summary>
        public void UseBuiltIn(Module module)
        {
            string target = UpdatedPath(module);
            if (target != null && File.Exists(target)) File.Delete(target);
            Forget(module);
        }

        private void Forget(Module module)
        {
            lock (docs) docs.Remove(module.FileName);
            lock (gate) surveyed.Remove(module.FileName);   // its questions (survey keys) may differ now
        }

        /// <summary>
        /// Gives each empty answer the survey's suggestion (marked Suggested). Suggestions not yet
        /// reviewed are replaced by the new survey's. Returns how many changed.
        /// </summary>
        public int Prefill(Module module, AnswerSet answers)
        {
            int changed = 0;
            if (answers.Locked) return 0;   // the team locked the module: the survey no longer changes it
            foreach (Question q in QuestionsOf(module))
            {
                if (!q.Prefill) continue;
                Finding f = FindingFor(q);
                if (f == null || f.Summary.Length == 0) continue;
                Answer a = answers.Get(q.Id);
                if (a != null && (a.State == AnswerState.Reviewed && a.Text.Length > 0)) continue;
                string text = f.AnswerText;
                if (a != null && a.Text == text) continue;
                answers.Answers[q.Id] = new Answer { Text = text, State = AnswerState.Suggested };
                changed++;
            }
            return changed;
        }
    }
}
