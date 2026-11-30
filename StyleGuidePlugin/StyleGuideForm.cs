using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PhilsShared;

namespace StyleGuide
{
    /// <summary>
    /// The Style Guide window (modeless): the module's questions on the left; on the right the
    /// topic with NIV's practice, what the survey found in the project, and the team's answer.
    /// Answers are saved in &lt;project&gt;\local\StyleGuide\ when the user moves to another
    /// question, saves or closes the window. A module can be locked (read-only), its topics
    /// reworded, and answers imported from a filled-in Word document; F1 shows the user guide.
    /// </summary>
    public sealed class StyleGuideForm : Form
    {
        private static readonly Color AnswerColor = Color.FromArgb(0xFF, 0xF2, 0xCC);   // the module's yellow column
        private static readonly Color SuggestedColor = Color.FromArgb(0xB3, 0x5C, 0x00);
        private static readonly Color ReviewedColor = Color.FromArgb(0x1E, 0x7B, 0x34);
        private static readonly Color LockedAnswerColor = Color.FromArgb(0xF2, 0xEE, 0xE2);   // the yellow, greyed
        private static readonly Color LockedColor = Color.FromArgb(0x33, 0x55, 0x99);
        private const string GuideResource = "StyleGuide.UserGuide.rtf";

        private readonly StyleGuideSession session;
        private readonly Strings strings;
        private Module module;
        private AnswerSet answers = new AnswerSet();
        private Question current;
        private bool loadingAnswer;
        private bool dirty;

        private ComboBox moduleBox;
        private Button rescanButton;
        private Button booksButton;
        private TreeView tree;
        private RichTextBox guideBox;
        private Label summaryLabel;
        private ListView patternList;
        private ListView exampleList;
        private TextBox answerBox;
        private CheckBox reviewedBox;
        private Button useSurveyButton;
        private Label answerNote;
        private Button saveButton;
        private Button exportButton;
        private Label statusLabel;
        private BackgroundWorker worker;
        private Button lockButton;
        private Button importButton;
        private Button editTopicButton;
        private Button guideButton;
        private RtfViewer guideViewer;
        private Label versionLabel;
        private Button versionButton;
        /// <summary>Whether each module (Module.All order) is locked, for the Module box.</summary>
        private readonly bool[] moduleLocked = new bool[Module.All.Length];

        public StyleGuideForm(StyleGuideSession session, Strings strings)
        {
            this.session = session;
            this.strings = strings;
            module = Module.All[0];
            Text = strings.Title + " " + Strings.ToolVersion + " - " + session.Source.ProjectName;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 880);
            MinimumSize = new Size(860, 560);
            // Two points larger than Windows' dialog font (the user's request).
            Font = new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.SizeInPoints + 2);
            session.Choice = BookChoice.Load(session.ProjectDirectory);
            BuildLayout();
            ReadModuleLocks();
            LoadAnswers();
            FillTree();
            ApplyLock();
            UpdateVersionLine();
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.F1) { e.Handled = true; ShowUserGuide(); }
            };
            Shown += delegate { StartSurvey(); };
            Activated += delegate
            {
                if (session.OutOfDate && worker == null) statusLabel.Text = strings.OutOfDate;
            };
            FormClosing += delegate { SaveAnswers(false); };
        }

        // ------------------------------------------------------------ layout

        private void BuildLayout()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6, 6, 6, 2), WrapContents = false };
            top.Controls.Add(new Label { Text = strings.Module, AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            moduleBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
            foreach (Module m in Module.All) moduleBox.Items.Add(m.Name);
            moduleBox.SelectedIndex = 0;
            moduleBox.SelectedIndexChanged += delegate { SwitchModule(Module.All[moduleBox.SelectedIndex]); };
            top.Controls.Add(moduleBox);
            lockButton = new Button { Text = strings.LockModule, AutoSize = true, Margin = new Padding(6, 2, 0, 0) };
            lockButton.Click += delegate { ToggleLock(); };
            top.Controls.Add(lockButton);
            booksButton = new Button { AutoSize = true, Margin = new Padding(12, 2, 0, 0) };
            booksButton.Click += delegate { ChooseBooks(); };
            top.Controls.Add(booksButton);
            UpdateBooksButton();
            rescanButton = new Button { Text = strings.Rescan, AutoSize = true, Margin = new Padding(12, 2, 0, 0) };
            rescanButton.Click += delegate { StartSurvey(); };
            top.Controls.Add(rescanButton);
            statusLabel = new Label { AutoSize = true, Margin = new Padding(12, 7, 0, 0) };
            top.Controls.Add(statusLabel);

            // Which version of Biblica's module the project uses, and the button to change it.
            var versionRow = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6, 0, 6, 4), WrapContents = false };
            versionLabel = new Label { AutoSize = true, ForeColor = LockedColor, Margin = new Padding(0, 7, 8, 0) };
            versionRow.Controls.Add(versionLabel);
            versionButton = new Button { Text = strings.ModuleVersionButton, AutoSize = true, Margin = new Padding(0, 2, 0, 0) };
            versionButton.Click += delegate { ModuleVersion(); };
            versionRow.Controls.Add(versionButton);

            var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 6, Padding = new Padding(6, 2, 6, 6) };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            guideButton = new Button { Text = strings.UserGuide, AutoSize = true };
            guideButton.Click += delegate { ShowUserGuide(); };
            importButton = new Button { Text = strings.Import, AutoSize = true };
            importButton.Click += delegate { ImportWord(); };
            saveButton = new Button { Text = strings.Save, AutoSize = true };
            saveButton.Click += delegate { SaveAnswers(true); };
            exportButton = new Button { Text = strings.Export, AutoSize = true };
            exportButton.Click += delegate { ExportWord(); };
            var closeButton = new Button { Text = strings.Close, AutoSize = true };
            closeButton.Click += delegate { Close(); };
            bottom.Controls.Add(guideButton, 0, 0);
            bottom.Controls.Add(new Label { AutoSize = true }, 1, 0);
            bottom.Controls.Add(importButton, 2, 0);
            bottom.Controls.Add(saveButton, 3, 0);
            bottom.Controls.Add(exportButton, 4, 0);
            bottom.Controls.Add(closeButton, 5, 0);

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 360 };
            tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, FullRowSelect = true, ShowLines = false };
            tree.AfterSelect += delegate { ShowQuestion(tree.SelectedNode != null ? tree.SelectedNode.Tag as Question : null); };
            tree.BeforeSelect += delegate { StoreAnswer(); };
            split.Panel1.Controls.Add(tree);
            split.Panel1.Padding = new Padding(6, 0, 0, 0);

            // Right: guide (topic + NIV), answer, found.
            var right1 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            var right2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            guideBox = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = SystemColors.Window, BorderStyle = BorderStyle.FixedSingle, DetectUrls = false };
            var topicBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            editTopicButton = new Button { Text = strings.EditTopic, AutoSize = true, Margin = new Padding(0) };
            editTopicButton.Click += delegate { EditTopic(); };
            topicBar.Controls.Add(editTopicButton);
            right1.Panel1.Controls.Add(guideBox);
            right1.Panel1.Controls.Add(topicBar);

            var found = new GroupBox { Text = strings.Found, Dock = DockStyle.Fill, Padding = new Padding(6) };
            summaryLabel = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 66, Padding = new Padding(0, 2, 0, 4) };
            var foundSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
            patternList = MakeList();
            patternList.Columns.Add(strings.ColPattern, 340);
            patternList.Columns.Add(strings.ColCount, 72, HorizontalAlignment.Right);
            patternList.SelectedIndexChanged += delegate { ShowExamples(); };
            exampleList = MakeList();
            exampleList.Columns.Add(strings.ColRef, 130);
            exampleList.Columns.Add(strings.ColBefore, 230, HorizontalAlignment.Right);
            exampleList.Columns.Add(strings.ColMatch, 84, HorizontalAlignment.Center);
            exampleList.Columns.Add(strings.ColAfter, 250);
            exampleList.DoubleClick += delegate { GoToExample(); };
            exampleList.Resize += delegate { FitAfterColumn(); };
            exampleList.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) GoToExample(); };
            foundSplit.Panel1.Controls.Add(patternList);
            foundSplit.Panel2.Controls.Add(exampleList);
            found.Controls.Add(foundSplit);
            found.Controls.Add(summaryLabel);
            right2.Panel2.Controls.Add(found);

            // The team's answer comes first; what the survey found is there for reference below it.
            var answerPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 4) };
            var answerTop = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
            answerTop.Controls.Add(new Label { Text = strings.OurProject, AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 6, 12, 0) });
            reviewedBox = new CheckBox { Text = strings.Reviewed, AutoSize = true, Margin = new Padding(0, 4, 12, 0) };
            reviewedBox.CheckedChanged += delegate { if (!loadingAnswer) { StoreAnswer(); UpdateNode(current); } };
            answerTop.Controls.Add(reviewedBox);
            useSurveyButton = new Button { Text = strings.UseSurvey, AutoSize = true };
            useSurveyButton.Click += delegate { UseSurvey(); };
            answerTop.Controls.Add(useSurveyButton);
            answerNote = new Label { AutoSize = true, ForeColor = SuggestedColor, Margin = new Padding(12, 6, 0, 0) };
            answerTop.Controls.Add(answerNote);
            answerBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = AnswerColor, AcceptsReturn = true };
            answerBox.TextChanged += delegate { AnswerEdited(); };
            answerPanel.Controls.Add(answerBox);
            answerPanel.Controls.Add(answerTop);
            right2.Panel1.Controls.Add(answerPanel);

            right1.Panel2.Controls.Add(right2);
            split.Panel2.Controls.Add(right1);
            split.Panel2.Padding = new Padding(0, 0, 6, 0);

            Controls.Add(split);
            Controls.Add(versionRow);
            Controls.Add(top);
            Controls.Add(bottom);

            Load += delegate
            {
                // Splitter positions need the final size.
                split.SplitterDistance = 380;
                right1.SplitterDistance = Math.Max(80, right1.Height / 4);
                right2.SplitterDistance = Math.Max(120, right2.Height * 2 / 5);
                foundSplit.SplitterDistance = 430;
            };
        }

        private static ListView MakeList()
        {
            return new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
            };
        }

        // ------------------------------------------------------------ questions

        private void FillTree()
        {
            tree.BeginUpdate();
            tree.Nodes.Clear();
            TreeNode sectionNode = null;
            string section = null;
            foreach (Question q in session.QuestionsOf(module))
            {
                string name = q.Section.Length > 0 ? q.Section : strings.ModelSection;
                if (name != section)
                {
                    section = name;
                    sectionNode = tree.Nodes.Add(Capitalize(name));
                    sectionNode.NodeFont = new Font(tree.Font, FontStyle.Bold);
                }
                var node = new TreeNode { Tag = q };
                sectionNode.Nodes.Add(node);
                UpdateNode(q, node);
            }
            tree.ExpandAll();
            tree.EndUpdate();
            if (tree.Nodes.Count > 0 && tree.Nodes[0].Nodes.Count > 0)
            {
                tree.SelectedNode = tree.Nodes[0].Nodes[0];
                tree.Nodes[0].EnsureVisible();
            }
        }

        private static string Capitalize(string s)
        {
            // "BASIC PUNCTUATION" -> "Basic punctuation"; mixed case is kept.
            if (s.ToUpperInvariant() != s) return s;
            string lower = s.Substring(0, 1) + s.Substring(1).ToLowerInvariant();
            // Names and abbreviations keep their capitals ("Book names USFM", "non-Bible text").
            return System.Text.RegularExpressions.Regex.Replace(lower, @"\b(usfm|niv|bible)\b",
                m => m.Value == "bible" ? "Bible" : m.Value.ToUpperInvariant());
        }

        private string ShortTopic(Question q)
        {
            // A row with no topic but NIV text (Lists: "English readers are used to...") is named by that text.
            string topic = q.TopicWith(answers.TopicFor(q.Id));
            if (topic.Trim().Length == 0) topic = q.Niv;
            string[] lines = topic.Trim().Split('\n');
            string first = lines[0].Trim();
            // Lines that are only markers ("\q1", "\q2") are joined and named by the line after them.
            int k = 0;
            var markers = new List<string>();
            while (k < lines.Length && System.Text.RegularExpressions.Regex.IsMatch(lines[k].Trim(), @"^(\\[a-z]+\d?\*?[\s,/]*)+$")) markers.Add(lines[k++].Trim());
            if (markers.Count > 0 && k < lines.Length) first = string.Join(" ", markers.ToArray()) + ": " + lines[k].Trim();
            // "USFM:" alone says little: add the next line ("USFM: \toc1 (Long Name)").
            if (first.EndsWith(":", StringComparison.Ordinal) && first.ToUpperInvariant() == first && lines.Length > 1) first += " " + lines[1].Trim();
            first = first.TrimEnd(':').Trim();
            if (first.Length == 0) return strings.BlankRow;
            return first.Length > 70 ? first.Substring(0, 67) + "..." : first;
        }

        private void UpdateNode(Question q)
        {
            if (q == null) return;
            foreach (TreeNode section in tree.Nodes)
                foreach (TreeNode node in section.Nodes)
                    if (node.Tag == q) UpdateNode(q, node);
        }

        private void UpdateNode(Question q, TreeNode node)
        {
            Answer a = answers.Get(q.Id);
            string mark;
            Color color;
            if (a == null || a.Text.Trim().Length == 0) { mark = "\u25CB "; color = SystemColors.WindowText; }
            else if (a.State == AnswerState.Suggested) { mark = "\u25C6 "; color = SuggestedColor; }
            else { mark = "\u25CF "; color = ReviewedColor; }
            string text = mark + ShortTopic(q);
            if (node.Text != text) node.Text = text;
            node.ForeColor = color;
        }

        private void ShowQuestion(Question q)
        {
            current = q;
            guideBox.Clear();
            patternList.Items.Clear();
            exampleList.Items.Clear();
            summaryLabel.Text = "";
            loadingAnswer = true;
            answerBox.Text = "";
            reviewedBox.Checked = false;
            answerNote.Text = "";
            loadingAnswer = false;
            bool enabled = q != null;
            answerBox.Enabled = reviewedBox.Enabled = enabled;
            useSurveyButton.Enabled = false;
            if (q == null)
            {
                ApplyLock();
                return;
            }

            string edited = answers.TopicFor(q.Id);
            if (edited != null)
            {
                AppendGuide(strings.TopicEdited, q.TopicWith(edited));
                AppendGuide(strings.BiblicaWording, q.Topic);
            }
            else
            {
                AppendGuide(strings.Topic, q.Topic);
            }
            if (q.Niv.Length > 0) AppendGuide(strings.Niv, q.Niv);
            if (q.Prompt.Length > 0) AppendGuide(strings.InTheForm, q.Prompt);
            guideBox.SelectionStart = 0;
            guideBox.ScrollToCaret();

            ShowFinding(q);

            loadingAnswer = true;
            Answer a = answers.Get(q.Id);
            if (a != null)
            {
                answerBox.Text = a.Text.Replace("\n", "\r\n");
                reviewedBox.Checked = a.State == AnswerState.Reviewed && a.Text.Length > 0;
                answerNote.Text = a.State == AnswerState.Suggested && a.Text.Length > 0 ? strings.SuggestedNote : "";
            }
            loadingAnswer = false;
            ApplyLock();
        }

        private void AppendGuide(string heading, string body)
        {
            guideBox.SelectionFont = new Font(Font, FontStyle.Bold);
            guideBox.AppendText(heading + "\n");
            guideBox.SelectionFont = Font;
            guideBox.AppendText(body.Trim() + "\n\n");
        }

        private void ShowFinding(Question q)
        {
            patternList.BeginUpdate();
            patternList.Items.Clear();
            Finding f = session.FindingFor(q);
            Pattern verses = session.VersesFor(q, module);
            if (!session.IsSurveyed(module))
            {
                summaryLabel.Text = "";
            }
            else if (f == null && verses == null)
            {
                summaryLabel.Text = strings.NoFinding;
            }
            else
            {
                summaryLabel.Text = (f != null && f.Summary.Length > 0 ? f.Summary : strings.NoFinding) + "  " + strings.DoubleClickHint;
                if (verses != null && verses.Examples.Count > 0) AddPattern(verses);
                if (f != null) foreach (Pattern p in f.Patterns) AddPattern(p);
            }
            useSurveyButton.Enabled = f != null && f.Summary.Length > 0 && !answers.Locked;
            patternList.EndUpdate();
            if (patternList.Items.Count > 0) patternList.Items[0].Selected = true;
        }

        private void AddPattern(Pattern p)
        {
            var item = new ListViewItem(p.Label) { Tag = p, ToolTipText = p.Label };
            item.SubItems.Add(p.NoCount ? "" : p.Count.ToString("N0"));
            if (!p.NoCount && p.Count == 0) item.ForeColor = SystemColors.GrayText;
            patternList.Items.Add(item);
        }

        private void ShowExamples()
        {
            exampleList.BeginUpdate();
            exampleList.Items.Clear();
            if (patternList.SelectedItems.Count > 0)
            {
                var p = (Pattern)patternList.SelectedItems[0].Tag;
                foreach (Example e in p.Examples)
                {
                    var item = new ListViewItem(e.Reference) { Tag = e };
                    item.SubItems.Add(e.Before);
                    item.SubItems.Add(e.Match);
                    item.SubItems.Add(e.After);
                    exampleList.Items.Add(item);
                }
                // The project's text at NIV's examples is long: give it the room of three columns.
                bool verses = p.Examples.Count > 0 && p.Examples.All(e => e.Before.Length == 0 && e.After.Length == 0);
                exampleList.Columns[1].Width = verses ? 0 : 200;
                exampleList.Columns[2].Width = verses ? Math.Max(300, exampleList.ClientSize.Width - exampleList.Columns[0].Width - 30) : 70;
                exampleList.Columns[2].TextAlign = verses ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                exampleList.Columns[3].Width = verses ? 0 : 220;
                if (!verses) FitAfterColumn();
            }
            exampleList.EndUpdate();
        }

        /// <summary>The After column takes the rest of the list's width.</summary>
        private void FitAfterColumn()
        {
            if (exampleList.Columns.Count < 4 || exampleList.Columns[3].Width == 0) return;
            int used = exampleList.Columns[0].Width + exampleList.Columns[1].Width + exampleList.Columns[2].Width;
            exampleList.Columns[3].Width = Math.Max(150, exampleList.ClientSize.Width - used - 4);
        }

        private void GoToExample()
        {
            if (exampleList.SelectedItems.Count == 0) return;
            var e = (Example)exampleList.SelectedItems[0].Tag;
            if (e.Book == 0) return;   // a line of information, with no place to go to
            try
            {
                session.Source.GoTo(e.Book, e.Chapter, e.Verse);
            }
            catch (Exception ex)
            {
                statusLabel.Text = ex.Message;
            }
        }

        // ------------------------------------------------------------ answers

        private void AnswerEdited()
        {
            if (loadingAnswer || current == null || answers.Locked) return;
            // Typing makes it the team's answer.
            loadingAnswer = true;
            reviewedBox.Checked = answerBox.Text.Trim().Length > 0;
            loadingAnswer = false;
            answerNote.Text = "";
            StoreAnswer();
            UpdateNode(current);
        }

        /// <summary>Copies the answer box into the answers (not yet to disk).</summary>
        private void StoreAnswer()
        {
            if (current == null || loadingAnswer || answers.Locked) return;
            string text = answerBox.Text.Replace("\r\n", "\n").TrimEnd();
            Answer old = answers.Get(current.Id);
            AnswerState state = reviewedBox.Checked ? AnswerState.Reviewed : AnswerState.Suggested;
            if (old != null && old.Text == text && old.State == state) return;
            if (text.Length == 0 && old == null) return;
            answers.Answers[current.Id] = new Answer { Text = text, State = state };
            if (state == AnswerState.Reviewed) answerNote.Text = "";
            dirty = true;
        }

        private void UseSurvey()
        {
            if (answers.Locked) return;
            Finding f = current != null ? session.FindingFor(current) : null;
            if (f == null || f.Summary.Length == 0) return;
            loadingAnswer = true;
            answerBox.Text = f.AnswerText.Replace("\n", "\r\n");
            reviewedBox.Checked = false;
            loadingAnswer = false;
            answerNote.Text = strings.SuggestedNote;
            StoreAnswer();
            UpdateNode(current);
        }

        /// <summary>Saves the current module's answers and shows another module.</summary>
        private void SwitchModule(Module next)
        {
            if (next == module) return;
            SaveAnswers(false);
            module = next;
            current = null;
            LoadAnswers();
            moduleLocked[Array.IndexOf(Module.All, module)] = answers.Locked;
            if (session.IsSurveyed(module) && session.Prefill(module, answers) > 0)
            {
                dirty = true;
                SaveAnswers(false);
            }
            FillTree();
            ApplyLock();
            UpdateVersionLine();
            if (session.IsSurveyed(module)) ShowStatus();
            else if (session.Surveyed) RunSurvey(false);
        }

        private void LoadAnswers()
        {
            string path = session.AnswersPath(module);
            try
            {
                answers = AnswerSet.Load(path);
            }
            catch (Exception ex)
            {
                answers = new AnswerSet();
                MessageBox.Show(this, string.Format(strings.Error, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveAnswers(bool userAsked)
        {
            StoreAnswer();
            if (!dirty && !userAsked) return;
            string path = session.AnswersPath(module);
            if (path == null)
            {
                if (userAsked) MessageBox.Show(this, strings.NoProjectFolder, strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                answers.Module = module.Name;
                answers.DocVersion = session.DocOf(module).Version;
                answers.Save(path);
                dirty = false;
                statusLabel.Text = string.Format(strings.Saved, path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(strings.Error, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ExportWord()
        {
            StoreAnswer();
            var map = new Dictionary<Question, string>();
            int unreviewed = 0;
            foreach (Question q in session.QuestionsOf(module))
            {
                Answer a = answers.Get(q.Id);
                if (a == null || a.Text.Trim().Length == 0) continue;
                if (a.State == AnswerState.Suggested) unreviewed++;
            }
            bool includeSuggested = true;
            if (unreviewed > 0)
            {
                DialogResult r = MessageBox.Show(this, string.Format(strings.ExportUnreviewed, unreviewed), strings.Title,
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                includeSuggested = r == DialogResult.Yes;
            }
            foreach (Question q in session.QuestionsOf(module))
            {
                Answer a = answers.Get(q.Id);
                if (a == null || a.Text.Trim().Length == 0) continue;
                if (a.State == AnswerState.Suggested && !includeSuggested) continue;
                map[q] = a.Text;
            }
            var topics = new Dictionary<Question, string>();
            foreach (Question q in session.QuestionsOf(module))
            {
                string t = answers.TopicFor(q.Id);
                if (t != null) topics[q] = t;
            }

            string language = session.Setting("Language");
            if (language.Length == 0) language = session.Source.ProjectName;
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = strings.ExportFilter;
                dialog.FileName = SafeFileName(string.Format(strings.ExportFileName, language, module.Name, session.Source.ProjectName));
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                dialog.OverwritePrompt = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (Stream template = session.OpenTemplate(module)) session.DocOf(module).Export(template, map, topics, dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, string.Format(strings.Error, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SaveAnswers(false);
                if (MessageBox.Show(this, string.Format(strings.ExportDone, dialog.FileName), strings.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        statusLabel.Text = ex.Message;
                    }
                }
            }
        }

        private static string SafeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }

        // ------------------------------------------------------------ topics

        /// <summary>Rewords the shown question's topic for this project (or restores Biblica's).</summary>
        private void EditTopic()
        {
            if (current == null || answers.Locked) return;
            StoreAnswer();
            Question q = current;
            string fixedPart = q.TopicCells.Count > 1
                ? string.Join("\n", q.TopicCells.Take(q.TopicCells.Count - 1).Where(t => t.Trim().Length > 0).ToArray())
                : null;
            using (var dialog = new TopicEditForm(q.TopicCellText, answers.TopicFor(q.Id), fixedPart, strings, Font))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (dialog.Result == answers.TopicFor(q.Id)) return;
                if (dialog.Result == null) answers.Topics.Remove(q.Id);
                else answers.Topics[q.Id] = dialog.Result;
            }
            dirty = true;
            SaveAnswers(false);
            UpdateNode(q);
            ShowQuestion(q);
        }

        // ------------------------------------------------------------ lock

        /// <summary>Reads whether each module is locked, for the Module box.</summary>
        private void ReadModuleLocks()
        {
            for (int i = 0; i < Module.All.Length; i++)
            {
                try
                {
                    string path = session.AnswersPath(Module.All[i]);
                    moduleLocked[i] = path != null && AnswerSet.Load(path).Locked;
                }
                catch (Exception)
                {
                    moduleLocked[i] = false;   // LoadAnswers reports a broken file when the module is shown
                }
                UpdateModuleItem(i);
            }
        }

        private void UpdateModuleItem(int i)
        {
            string text = Module.All[i].Name + (moduleLocked[i] ? strings.LockedSuffix : "");
            if ((string)moduleBox.Items[i] != text) moduleBox.Items[i] = text;
        }

        /// <summary>Makes the window read-only or editable for the shown module.</summary>
        private void ApplyLock()
        {
            bool locked = answers.Locked;
            int index = Array.IndexOf(Module.All, module);
            if (index >= 0 && moduleLocked[index] != locked)
            {
                moduleLocked[index] = locked;
                UpdateModuleItem(index);
            }
            lockButton.Text = locked ? strings.UnlockModule : strings.LockModule;
            importButton.Enabled = !locked;
            versionButton.Enabled = !locked;
            editTopicButton.Enabled = current != null && !locked;
            answerBox.ReadOnly = locked;
            answerBox.BackColor = locked ? LockedAnswerColor : AnswerColor;
            reviewedBox.Enabled = current != null && !locked;
            if (locked)
            {
                useSurveyButton.Enabled = false;
                answerNote.ForeColor = LockedColor;
                answerNote.Text = (answers.LockedOn.Length > 0 ? string.Format(strings.LockedNote, answers.LockedOn) : strings.LockedNoteNoDate);
            }
            else if (answerNote.ForeColor == LockedColor)
            {
                answerNote.ForeColor = SuggestedColor;
                answerNote.Text = "";
            }
        }

        private void ToggleLock()
        {
            if (!answers.Locked)
            {
                StoreAnswer();
                answers.Locked = true;
                answers.LockedOn = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                if (MessageBox.Show(this, string.Format(strings.UnlockConfirm, module.Name), strings.Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                answers.Locked = false;
                answers.LockedOn = "";
                // Suggestions held back while locked are filled in now.
                if (session.IsSurveyed(module)) session.Prefill(module, answers);
            }
            dirty = true;
            // Show the new state first: saving stores the answer box (see ImportWord).
            foreach (TreeNode section in tree.Nodes)
                foreach (TreeNode node in section.Nodes)
                    UpdateNode((Question)node.Tag, node);
            ShowQuestion(current);
            SaveAnswers(false);
        }

        // ------------------------------------------------------------ import

        /// <summary>Brings the answers (and reworded topics) in from a filled-in module document.</summary>
        private void ImportWord()
        {
            if (answers.Locked) return;
            StoreAnswer();
            string path;
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = strings.ImportFilter;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }
            FilledDoc doc;
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    doc = ModuleDoc.ReadFilled(file);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(strings.ImportNotDocx, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string title;
            Module of = Importer.ModuleOf(doc, out title);
            if (of != null && of != module)
            {
                if (MessageBox.Show(this, string.Format(strings.ImportOtherModule, of.Name, module.Name), strings.Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                moduleBox.SelectedIndex = Array.IndexOf(Module.All, of);   // switches the module
                if (module != of) return;
                if (answers.Locked)
                {
                    MessageBox.Show(this, strings.LockedNoteNoDate, strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            else if (of == null)
            {
                if (MessageBox.Show(this, string.Format(strings.ImportUnknownModule, title, module.Name), strings.Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            }

            // A team may have added its own answer column after the yellow one: ask which to read.
            int column = doc.Columns[doc.Columns.Count - 1].Offset;
            if (doc.Columns.Count > 1)
            {
                using (var choose = new ColumnChoiceForm(doc.Columns, strings, Font))
                {
                    if (choose.ShowDialog(this) != DialogResult.OK) return;
                    column = choose.Offset;
                }
            }
            ModuleDoc moduleDoc = session.DocOf(module);
            ImportResult result = Importer.Match(moduleDoc, doc, column);
            if (result.Matches.Count == 0)
            {
                MessageBox.Show(this, string.Format(strings.ImportNothing, module.Name) + VersionsText(doc.Version, moduleDoc.Version) + UnmatchedText(result), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool overwrite = false;
            int conflicts = Importer.Conflicts(result, answers);
            if (conflicts > 0)
            {
                DialogResult r = MessageBox.Show(this, string.Format(strings.ImportOverwrite, conflicts), strings.Title,
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (r == DialogResult.Cancel) return;
                overwrite = r == DialogResult.Yes;
            }
            ImportCounts counts = Importer.Apply(result, answers, overwrite);
            dirty = true;
            // Show the shown question's imported answer BEFORE saving: saving stores the
            // answer box, which still holds the old text, over the imported answer.
            foreach (TreeNode section in tree.Nodes)
                foreach (TreeNode node in section.Nodes)
                    UpdateNode((Question)node.Tag, node);
            ShowQuestion(current);
            SaveAnswers(false);
            if (session.IsSurveyed(module) && worker == null) ShowStatus();
            MessageBox.Show(this, string.Format(strings.ImportSummary, Path.GetFileName(path), counts.Added, counts.Same, counts.Replaced, counts.Kept, counts.Topics)
                + VersionsText(doc.Version, moduleDoc.Version) + SimilarText(result) + UnmatchedText(result), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>The document's version beside the module's, when they differ (for the import's message).</summary>
        private string VersionsText(string docVersion, string moduleVersion)
        {
            if (docVersion.Length == 0 || moduleVersion.Length == 0 || Importer.Same(docVersion, moduleVersion)) return "";
            string text = string.Format(strings.ImportVersions, docVersion, moduleVersion);
            if (ModuleDoc.CompareVersions(docVersion, moduleVersion) > 0) text += strings.ImportNewerDoc;
            return text;
        }

        /// <summary>The questions matched only by similar wording (the first 20), for the import's message.</summary>
        private string SimilarText(ImportResult result)
        {
            List<ImportMatch> similar = result.Matches.Where(m => m.Similar && m.Answer.Length > 0).ToList();
            if (similar.Count == 0) return "";
            var sb = new System.Text.StringBuilder(string.Format(strings.ImportSimilar, similar.Count));
            foreach (ImportMatch m in similar.Take(20)) sb.Append("\n- ").Append(Shorten(m.Question.Topic));
            if (similar.Count > 20) sb.Append("\n...");
            return sb.ToString();
        }

        private static string Shorten(string topic)
        {
            topic = topic.Trim().Split('\n')[0].Trim();
            return topic.Length > 70 ? topic.Substring(0, 67) + "..." : topic;
        }

        /// <summary>The rows that matched no question (the first 20), for the import's message.</summary>
        private string UnmatchedText(ImportResult result)
        {
            if (result.Unmatched.Count == 0) return "";
            var sb = new System.Text.StringBuilder(string.Format(strings.ImportUnmatched, result.Unmatched.Count));
            foreach (DocRow row in result.Unmatched.Take(20))
            {
                string topic = ModuleDoc.ComposeTopic(row.TopicCells, row.Niv, true).Trim();
                if (topic.Length == 0) topic = row.Answer.Trim();
                topic = topic.Split('\n')[0].Trim();
                if (topic.Length > 70) topic = topic.Substring(0, 67) + "...";
                sb.Append("\n- ").Append(topic);
            }
            if (result.Unmatched.Count > 20) sb.Append("\n...");
            return sb.ToString();
        }

        // ------------------------------------------------------------ module version

        /// <summary>The line under the top bar: Biblica's module and its version, built in or this project's.</summary>
        private void UpdateVersionLine()
        {
            ModuleDoc d = session.DocOf(module);
            string where;
            string problem = session.UpdateProblem(module);
            if (session.IsUpdated(module)) where = strings.ModuleVersionUpdated;
            else if (problem != null) where = string.Format(strings.ModuleVersionProblem, problem);
            else where = strings.ModuleVersionBuiltIn;
            versionLabel.Text = string.Format(strings.ModuleVersionLine, module.Name, d.Version.Length > 0 ? d.Version : strings.ModuleVersionUnknown) + where;
        }

        /// <summary>Shows the module's version; loads a newer Biblica form for this project, or goes back to the built-in one.</summary>
        private void ModuleVersion()
        {
            if (answers.Locked) return;
            if (worker != null)
            {
                MessageBox.Show(this, strings.WaitForSurvey, strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ModuleDoc now = session.DocOf(module);
            bool updated = session.IsUpdated(module);
            string version = now.Version.Length > 0 ? now.Version : strings.ModuleVersionUnknown;
            string intro = string.Format(strings.ModuleVersionIntro, module.Name, version, updated ? strings.ModuleVersionUpdated : strings.ModuleVersionBuiltIn);
            ModuleVersionForm.Action choice;
            using (var form = new ModuleVersionForm(intro, string.Format(strings.UseBuiltIn, module.Doc.Version), updated, strings, Font))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                choice = form.Choice;
            }
            if (choice == ModuleVersionForm.Action.UseBuiltIn)
            {
                if (MessageBox.Show(this, string.Format(strings.RevertConfirm, module.Doc.Version, module.Name), strings.Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                SaveAnswers(false);
                try
                {
                    session.UseBuiltIn(module);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, string.Format(strings.Error, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                ReloadModule();
                return;
            }

            string path;
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = strings.ImportFilter;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }
            ModuleDoc newer;
            UpdateReport report;
            try
            {
                newer = StyleGuideSession.ReadUpdate(module, path, out report);
            }
            catch (InvalidDataException ex)
            {
                MessageBox.Show(this, string.Format(strings.UpdateNotThisModule, module.Name, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(strings.ImportNotDocx, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (report.LooksFilledIn)
            {
                MessageBox.Show(this, strings.UpdateFilledIn, strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string newVersion = newer.Version.Length > 0 ? newer.Version : strings.ModuleVersionUnknown;
            if (ModuleDoc.CompareVersions(newer.Version, now.Version) <= 0
                && MessageBox.Show(this, string.Format(strings.UpdateNotNewer, newVersion, version), strings.Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            if (MessageBox.Show(this, string.Format(strings.UpdateSummary, newVersion, module.Name, report.Kept.Count, report.Reworded.Count, report.New.Count, report.Gone.Count),
                strings.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            SaveAnswers(false);
            try
            {
                session.UseUpdate(module, path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(strings.Error, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ReloadModule();
            statusLabel.Text = string.Format(strings.UpdateDone, module.Name, newVersion);
        }

        /// <summary>After the module's document changed: its questions again, and its survey (new questions may get suggestions).</summary>
        private void ReloadModule()
        {
            current = null;
            FillTree();
            ApplyLock();
            UpdateVersionLine();
            if (session.Surveyed) RunSurvey(false);
        }

        // ------------------------------------------------------------ user guide

        /// <summary>Shows the user guide (embedded in the plugin) in a window of its own.</summary>
        private void ShowUserGuide()
        {
            if (guideViewer != null && !guideViewer.IsDisposed)
            {
                guideViewer.Activate();
                return;
            }
            try
            {
                byte[] data;
                using (Stream s = typeof(StyleGuideForm).Assembly.GetManifestResourceStream(GuideResource))
                {
                    if (s == null) throw new FileNotFoundException(GuideResource);
                    using (var m = new MemoryStream())
                    {
                        s.CopyTo(m);
                        data = m.ToArray();
                    }
                }
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StyleGuide");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "StyleGuide_UserGuide.rtf");
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(data)) File.WriteAllBytes(path, data);
                guideViewer = RtfViewer.Open(this, path, strings.UserGuideTitle,
                    new RtfViewer.Texts { OpenElsewhere = strings.OpenElsewhere, Close = strings.Close, CannotOpenElsewhere = strings.CannotOpenElsewhere });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(strings.Error, ex.Message), strings.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ------------------------------------------------------------ survey

        /// <summary>The status line stands out (bold, orange) while the survey runs.</summary>
        private void Busy(bool busy)
        {
            statusLabel.Font = new Font(Font, busy ? FontStyle.Bold : FontStyle.Regular);
            statusLabel.ForeColor = busy ? Color.FromArgb(0xC0, 0x50, 0x00) : SystemColors.ControlText;
        }

        private void StartSurvey()
        {
            RunSurvey(true);
        }

        /// <summary>
        /// Reads the books (when readBooks, or when nothing was read yet) and runs the shown
        /// module's survey in the background. When the user moves to another module meanwhile,
        /// that module's survey runs next.
        /// </summary>
        private void RunSurvey(bool readBooks)
        {
            if (worker != null) return;
            StoreAnswer();
            rescanButton.Enabled = false;
            booksButton.Enabled = false;
            Busy(true);
            Module target = module;
            bool read = readBooks || !session.Surveyed;
            statusLabel.Text = string.Format(strings.SurveyingModule, target.Name);
            worker = new BackgroundWorker { WorkerReportsProgress = true };
            worker.DoWork += delegate
            {
                if (read) session.Survey(delegate(string book) { worker.ReportProgress(0, book); });
                worker.ReportProgress(0, null);
                session.SurveyModule(target);
            };
            worker.ProgressChanged += delegate(object s, ProgressChangedEventArgs e)
            {
                var book = e.UserState as string;
                statusLabel.Text = book != null ? string.Format(strings.Reading, book) : string.Format(strings.SurveyingModule, target.Name);
            };
            worker.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                worker = null;
                rescanButton.Enabled = true;
                booksButton.Enabled = true;
                if (IsDisposed) return;
                Busy(false);
                if (e.Error != null)
                {
                    statusLabel.Text = string.Format(strings.Error, e.Error.Message).Replace("\n", " ");
                    return;
                }
                if (!session.IsSurveyed(module))
                {
                    RunSurvey(false);   // the user moved to another module meanwhile
                    return;
                }
                // Keep what the user typed meanwhile, prefill, and show the shown question's new
                // answer BEFORE saving: saving stores the answer box, which still holds the old text.
                StoreAnswer();
                bool changed = session.Prefill(module, answers) > 0;
                foreach (TreeNode section in tree.Nodes)
                    foreach (TreeNode node in section.Nodes)
                        UpdateNode((Question)node.Tag, node);
                ShowQuestion(current);
                if (changed)
                {
                    dirty = true;
                    SaveAnswers(false);
                }
                ShowStatus();
            };
            worker.RunWorkerAsync();
        }

        private void ShowStatus()
        {
            int answered = 0, suggested = 0;
            foreach (Question q in session.QuestionsOf(module))
            {
                Answer a = answers.Get(q.Id);
                if (a == null || a.Text.Trim().Length == 0) continue;
                answered++;
                if (a.State == AnswerState.Suggested) suggested++;
            }
            // Bible books only, as "books read" counts them.
            int left = session.Text.NotChosen.Count(b => Books.IsScripture(Books.Code(b)));
            statusLabel.Text = left > 0
                ? string.Format(strings.SurveyDoneSome, session.Text.BookCount, session.Text.BookCount + left, session.Text.VerseCount, answered, session.QuestionsOf(module).Count, suggested)
                : string.Format(strings.SurveyDone, session.Text.BookCount, session.Text.VerseCount, answered, session.QuestionsOf(module).Count, suggested);
        }

        // ------------------------------------------------------------ books

        private void UpdateBooksButton()
        {
            IList<BookId> books = session.Source.Books;
            booksButton.Text = string.Format(strings.BooksButton, session.Choice.CountIncluded(books), books.Count);
        }

        /// <summary>
        /// The books to survey (one choice for all modules). A new choice is saved and the books
        /// are read again, as with Rescan; reviewed answers stay, suggestions are updated.
        /// </summary>
        private void ChooseBooks()
        {
            if (worker != null) return;
            using (var dialog = new BookChooserForm(session.Source.Books, session.Choice.IsExcluded, strings, Font))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var choice = new BookChoice { ExcludedBooks = dialog.ExcludedBooks };
                if (choice.ExcludedBooks == session.Choice.ExcludedBooks) return;
                try
                {
                    choice.Save(session.ProjectDirectory);
                }
                catch (Exception ex)
                {
                    statusLabel.Text = ex.Message;
                }
                session.Choice = choice;
            }
            UpdateBooksButton();
            StartSurvey();
        }
    }
}
