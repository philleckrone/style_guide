using System;
using System.Drawing;
using System.Windows.Forms;

namespace StyleGuide
{
    /// <summary>
    /// Rewords a question's topic for this project. Biblica's wording is shown below the box, and
    /// "Restore Biblica's wording" puts it back. Result is the new wording, or null for Biblica's.
    /// </summary>
    public sealed class TopicEditForm : Form
    {
        private readonly string original;
        private readonly TextBox box;

        /// <summary>The team's wording, or null when it is Biblica's.</summary>
        public string Result { get; private set; }

        public TopicEditForm(string original, string current, string fixedPart, Strings strings, Font font)
        {
            this.original = original;
            Text = strings.EditTopicTitle;
            Font = font;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(640, 480);
            MinimumSize = new Size(420, 340);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            string intro = strings.EditTopicIntro;
            if (!string.IsNullOrEmpty(fixedPart)) intro += "\n" + string.Format(strings.EditTopicFixed, fixedPart.Trim());
            layout.Controls.Add(new Label { Text = intro, AutoSize = true, MaximumSize = new Size(600, 0), Margin = new Padding(0, 0, 0, 6) });
            box = new TextBox { Dock = DockStyle.Fill, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical };
            box.Text = (current ?? original).Replace("\n", "\r\n");
            layout.Controls.Add(box);
            layout.Controls.Add(new Label { Text = strings.BiblicaWording, AutoSize = true, Font = new Font(font, FontStyle.Bold), Margin = new Padding(0, 10, 0, 4) });
            var originalBox = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Text = original.Replace("\n", "\r\n"), BackColor = SystemColors.Control,
            };
            layout.Controls.Add(originalBox);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 8, 0, 0) };
            var cancel = new Button { Text = strings.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
            var ok = new Button { Text = strings.Ok, AutoSize = true };
            ok.Click += delegate { Accept(); };
            var restore = new Button { Text = strings.RestoreTopic, AutoSize = true };
            restore.Click += delegate { box.Text = original.Replace("\n", "\r\n"); box.Focus(); };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            buttons.Controls.Add(restore);
            layout.Controls.Add(buttons);

            Controls.Add(layout);
            AcceptButton = null;   // Enter makes a new line in the box
            CancelButton = cancel;
            Shown += delegate { box.Focus(); box.SelectionStart = box.TextLength; };
        }

        private void Accept()
        {
            string text = box.Text.Replace("\r\n", "\n").Trim();
            // Empty, or Biblica's wording again: no wording of the team's.
            Result = text.Length == 0 || text == original.Trim() ? null : text;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
