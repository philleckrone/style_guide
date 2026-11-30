using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace StyleGuide
{
    /// <summary>
    /// Import: asks which answer column of a document holds the project's answers, when a team
    /// added a column after the yellow one (Kangean's answers beside the Indonesian project's).
    /// Offset is the chosen column (AnswerColumn.Offset); the last one is chosen at first.
    /// </summary>
    public sealed class ColumnChoiceForm : Form
    {
        private readonly List<RadioButton> buttons = new List<RadioButton>();
        private readonly IList<AnswerColumn> columns;

        public int Offset
        {
            get
            {
                for (int i = 0; i < buttons.Count; i++)
                    if (buttons[i].Checked) return columns[i].Offset;
                return columns[columns.Count - 1].Offset;
            }
        }

        public ColumnChoiceForm(IList<AnswerColumn> columns, Strings strings, Font font)
        {
            this.columns = columns;
            Text = strings.ImportColumnTitle;
            Font = font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Padding = new Padding(12) };
            layout.Controls.Add(new Label { Text = strings.ImportColumnIntro, AutoSize = true, MaximumSize = new Size(560, 0), Margin = new Padding(0, 0, 0, 10) });
            foreach (AnswerColumn c in columns)
            {
                string name = c.Headers.Length > 0 ? c.Headers : strings.ImportColumnNoHeader;
                string text = string.Format(c.Offset == 0 ? strings.ImportColumnYellow : strings.ImportColumnAdded, name, c.Count);
                var b = new RadioButton { Text = text, AutoSize = true, MaximumSize = new Size(560, 0), Margin = new Padding(6, 2, 0, 4) };
                buttons.Add(b);
                layout.Controls.Add(b);
            }
            buttons[buttons.Count - 1].Checked = true;

            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 10, 0, 0) };
            var ok = new Button { Text = strings.Ok, AutoSize = true, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = strings.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
            row.Controls.Add(ok);
            row.Controls.Add(cancel);
            layout.Controls.Add(row);
            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    /// <summary>
    /// Shows which version of a module the project uses, and lets the user load a newer one
    /// (Biblica's blank form) or go back to the built-in one. Choice says which button was used.
    /// </summary>
    public sealed class ModuleVersionForm : Form
    {
        public enum Action { None, UseNewer, UseBuiltIn }

        public Action Choice { get; private set; }

        public ModuleVersionForm(string intro, string builtInText, bool updated, Strings strings, Font font)
        {
            Text = strings.ModuleVersionTitle;
            Font = font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Padding = new Padding(12) };
            layout.Controls.Add(new Label { Text = intro, AutoSize = true, MaximumSize = new Size(600, 0), Margin = new Padding(0, 0, 0, 12) });
            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
            var newer = new Button { Text = strings.UseNewer, AutoSize = true };
            newer.Click += delegate { Choice = Action.UseNewer; DialogResult = DialogResult.OK; Close(); };
            var builtIn = new Button { Text = builtInText, AutoSize = true, Enabled = updated };
            builtIn.Click += delegate { Choice = Action.UseBuiltIn; DialogResult = DialogResult.OK; Close(); };
            var close = new Button { Text = strings.Close, AutoSize = true, DialogResult = DialogResult.Cancel };
            row.Controls.Add(newer);
            row.Controls.Add(builtIn);
            row.Controls.Add(close);
            layout.Controls.Add(row);
            Controls.Add(layout);
            CancelButton = close;
        }
    }
}
