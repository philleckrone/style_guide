using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;

namespace StyleGuide
{
    public enum AnswerState
    {
        /// <summary>Filled in by the survey; nobody has looked at it yet.</summary>
        Suggested,
        /// <summary>Typed or accepted by the team.</summary>
        Reviewed
    }

    public sealed class Answer
    {
        public string Text = "";
        public AnswerState State;
    }

    /// <summary>
    /// The team's answers for one module, in &lt;project&gt;\local\StyleGuide\&lt;Module&gt;.xml
    /// (not shared by Send/Receive). Answers whose id the module no longer has are kept. The same
    /// file holds the team's wording of topics (Topic elements) and whether the module is locked.
    /// </summary>
    public sealed class AnswerSet
    {
        public readonly Dictionary<string, Answer> Answers = new Dictionary<string, Answer>(StringComparer.Ordinal);
        /// <summary>The team's wording of a topic cell, by question id (Biblica's wording when missing).</summary>
        public readonly Dictionary<string, string> Topics = new Dictionary<string, string>(StringComparer.Ordinal);
        public string Module = "";
        public string DocVersion = "";
        /// <summary>A locked module's answers and topics are read-only in the window, and the survey leaves them alone.</summary>
        public bool Locked;
        /// <summary>When it was locked (yyyy-MM-dd HH:mm), or "".</summary>
        public string LockedOn = "";

        /// <summary>The team's wording of the question's topic cell, or null.</summary>
        public string TopicFor(string id)
        {
            string t;
            return Topics.TryGetValue(id, out t) && t.Length > 0 ? t : null;
        }

        public static string PathFor(string projectDir, string module)
        {
            return Path.Combine(Path.Combine(Path.Combine(projectDir, "local"), "StyleGuide"), module + ".xml");
        }

        public Answer Get(string id)
        {
            Answer a;
            return Answers.TryGetValue(id, out a) ? a : null;
        }

        public static AnswerSet Load(string path)
        {
            var set = new AnswerSet();
            if (path == null || !File.Exists(path)) return set;
            var doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.PreserveWhitespace = true;
            doc.Load(path);
            XmlElement root = doc.DocumentElement;
            set.Module = root.GetAttribute("module");
            set.DocVersion = root.GetAttribute("docVersion");
            set.Locked = root.GetAttribute("locked") == "yes";
            set.LockedOn = root.GetAttribute("lockedOn");
            foreach (XmlElement e in root.SelectNodes("Topic"))
            {
                string id = e.GetAttribute("id");
                string text = e.InnerText.Replace("\r\n", "\n");
                if (id.Length > 0 && text.Length > 0) set.Topics[id] = text;
            }
            foreach (XmlElement e in root.SelectNodes("Answer"))
            {
                string id = e.GetAttribute("id");
                if (id.Length == 0) continue;
                set.Answers[id] = new Answer
                {
                    Text = e.InnerText.Replace("\r\n", "\n"),
                    State = e.GetAttribute("state") == "suggested" ? AnswerState.Suggested : AnswerState.Reviewed,
                };
            }
            return set;
        }

        /// <summary>Writes the file (through a temporary file, so a failed save keeps the old one).</summary>
        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var settings = new XmlWriterSettings();
            settings.Indent = true;
            settings.Encoding = new UTF8Encoding(false);
            settings.NewLineChars = "\r\n";
            string temp = path + ".tmp";
            using (XmlWriter w = XmlWriter.Create(temp, settings))
            {
                w.WriteStartElement("Answers");
                w.WriteAttributeString("module", Module);
                w.WriteAttributeString("docVersion", DocVersion);
                if (Locked)
                {
                    w.WriteAttributeString("locked", "yes");
                    if (LockedOn.Length > 0) w.WriteAttributeString("lockedOn", LockedOn);
                }
                foreach (KeyValuePair<string, Answer> pair in Answers)
                {
                    if (pair.Value.Text.Length == 0) continue;
                    w.WriteStartElement("Answer");
                    w.WriteAttributeString("id", pair.Key);
                    w.WriteAttributeString("state", pair.Value.State == AnswerState.Suggested ? "suggested" : "reviewed");
                    w.WriteString(pair.Value.Text);
                    w.WriteEndElement();
                }
                foreach (KeyValuePair<string, string> pair in Topics)
                {
                    if (pair.Value.Length == 0) continue;
                    w.WriteStartElement("Topic");
                    w.WriteAttributeString("id", pair.Key);
                    w.WriteString(pair.Value);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            // A virus scanner may still hold a file just written: try again a few times.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (File.Exists(path)) File.Replace(temp, path, null);
                    else File.Move(temp, path);
                    return;
                }
                catch (IOException)
                {
                    if (attempt >= 5) throw;
                    System.Threading.Thread.Sleep(150 * attempt);
                }
            }
        }
    }
}
