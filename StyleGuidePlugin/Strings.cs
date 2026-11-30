using System;

namespace StyleGuide
{
    /// <summary>
    /// The window's text. English only for now; Spanish and French will be added like the other
    /// plugins (For(locale) picks the language).
    /// </summary>
    public sealed class Strings
    {
        /// <summary>The plugin's version, used everywhere (title, plugin Version, AssemblyInfo). Bump on every change.</summary>
        public const string ToolVersion = "1.20";

        public string Title = "Style Guide";
        public string MenuText = "Style Guide...";
        public string Description = "Fills in the Biblica style-guide modules (twelve modules so far, three of them drafts) from what the project's text already shows, and exports the filled-in Word document.";
        public string OpenProjectFirst = "Open a project's text window first, then choose Tools > Style Guide...";
        public string Error = "Style Guide could not continue:\n{0}";
        public string NoProjectFolder = "The project's folder could not be found, so the answers cannot be saved.";

        public string Module = "Module:";
        public string Rescan = "Rescan";
        public string Save = "Save";
        public string Export = "Export to Word...";
        public string Close = "Close";
        public string Reading = "Reading {0}...";
        public string Surveying = "Surveying the text...";
        public string SurveyingModule = "Surveying the text for {0}...";
        public string SurveyDone = "{0} books read, {1:N0} verses. {2} of {3} questions answered ({4} suggested by the survey, not reviewed yet).";
        public string OutOfDate = "The text has changed since the survey: click Rescan to update the suggestions.";
        public string Saved = "Saved {0}";
        public string SurveyDoneSome = "{0} of {1} books read (your choice), {2:N0} verses. {3} of {4} questions answered ({5} suggested by the survey, not reviewed yet).";

        public string BooksButton = "Books: {0} of {1}...";
        public string BooksTitle = "Books to survey";
        public string BooksIntro = "Tick the books the style guide should describe. The choice is the same for every module. Unticked books are not read.";
        public string BooksAll = "All";
        public string BooksNone = "None";
        public string BooksBible = "Bible books";
        public string BooksOT = "Old Testament";
        public string BooksNT = "New Testament";
        public string BooksDC = "Deuterocanon";
        public string BooksOther = "Other books";
        public string BooksNoneChosen = "Tick at least one book.";
        public string Ok = "OK";
        public string Cancel = "Cancel";

        public string ModelSection = "Model texts";
        public string BlankRow = "(blank row for more comments)";
        public string Topic = "Topic";
        public string Niv = "NIV";
        public string InTheForm = "Already in the answer cell of the form";
        public string Found = "Found in this project";
        public string NoFinding = "The survey cannot answer this one: please fill it in.";
        public string ColPattern = "What";
        public string ColCount = "Count";
        public string ColRef = "Reference";
        public string ColBefore = "Before";
        public string ColMatch = "Found";
        public string ColAfter = "After";
        public string OurProject = "Our project";
        public string Reviewed = "Reviewed";
        public string UseSurvey = "Use survey text";
        public string SuggestedNote = "Suggested by the survey: edit it or tick Reviewed to accept it.";
        public string DoubleClickHint = "Double-click a line to go to it in Paratext.";

        public string ExportFilter = "Word document (*.docx)|*.docx";
        public string ExportFileName = "{0} {1} Module ({2}).docx";
        public string ExportUnreviewed = "{0} answers are survey suggestions that nobody has reviewed yet. Export them too?\n\nYes: export them. No: leave those cells empty.";
        public string ExportDone = "Saved {0}.\n\nOpen it now?";

        public string Import = "Import from Word...";
        public string ImportFilter = "Word document (*.docx)|*.docx";
        public string ImportNotDocx = "This file could not be read as a Word document (.docx). A document in the old .doc format must first be saved as .docx in Word.\n\n{0}";
        public string ImportOtherModule = "This document is the {0} module, not {1}.\n\nSwitch to {0} and import it there?";
        public string ImportUnknownModule = "The title of this document (\"{0}\") is not the title of the {1} module.\n\nImport it into {1} anyway?";
        public string ImportNothing = "No answers in this document match the questions of {0}.";
        public string ImportOverwrite = "{0} answers in the document differ from the answers already here.\n\nYes: replace them with the document's.\nNo: keep the answers already here.";
        public string ImportSummary = "Imported from {0}:\n\n{1} new answers\n{2} the same as here (now marked Reviewed)\n{3} replaced\n{4} kept as they were\n{5} topics reworded";
        public string ImportUnmatched = "\n\n{0} rows of the document match no question of this module:";
        public string ImportSimilar = "\n\n{0} rows were matched by similar wording (the topic is worded differently in the document's version). Please check their answers:";
        public string ImportVersions = "\n\nThe document is version {0}; the tool uses version {1} of this module.";
        public string ImportNewerDoc = " The document is newer. If you have Biblica's blank form of that version, load it first with \"Module version...\", so that every row of the document has its question.";
        public string ImportColumnTitle = "Which answers?";
        public string ImportColumnIntro = "This document has more than one column of answers. Which one holds your project's answers?";
        public string ImportColumnYellow = "The yellow column: {0} ({1} answers)";
        public string ImportColumnAdded = "A column added after the yellow one: {0} ({1} answers)";
        public string ImportColumnNoHeader = "no heading";

        public string ModuleVersionButton = "Module version...";
        public string ModuleVersionLine = "Biblica's {0} module, version {1}";
        public string ModuleVersionBuiltIn = " (built into the tool)";
        public string ModuleVersionUpdated = " (newer version loaded for this project)";
        public string ModuleVersionProblem = " (built in: this project's newer copy could not be read: {0})";
        public string ModuleVersionUnknown = "(not given)";
        public string ModuleVersionTitle = "Module version";
        public string ModuleVersionIntro = "The {0} module comes from Biblica's Word document. This project uses version {1}{2}.\n\nWhen Biblica publishes a newer version, load its blank form here. It is used for this project only: questions that match keep their answers, new questions are added, and Export to Word uses the new form.";
        public string UseNewer = "Use a newer document...";
        public string UseBuiltIn = "Go back to the built-in version {0}";
        public string UpdateNotThisModule = "This document is not Biblica's {0} module ({1}).";
        public string UpdateNotNewer = "This document is version {0}, which is not newer than the version used now ({1}).\n\nUse it anyway?";
        public string UpdateFilledIn = "This document already has answers in its yellow cells. Load Biblica's blank form here; to bring in a team's answers, use Import from Word.";
        public string UpdateSummary = "Use version {0} of {1} for this project?\n\n{2} questions keep their answers ({3} of them matched by similar wording)\n{4} questions are new\n{5} questions are no longer in this version (their answers stay saved, but are not shown or exported)";
        public string UpdateDone = "{0} now uses version {1} for this project.";
        public string RevertConfirm = "Go back to the built-in version {0} of {1}?\n\nAnswers stay saved; questions that only the newer version has are no longer shown.";
        public string WaitForSurvey = "Please wait until the survey has finished.";

        public string EditTopic = "Edit topic...";
        public string EditTopicTitle = "Topic wording for this project";
        public string EditTopicIntro = "Reword the topic for your project. The new wording is saved with the answers and goes into the topic cell when you export to Word.";
        public string EditTopicFixed = "The first column stays as it is: {0}";
        public string BiblicaWording = "Biblica's wording";
        public string RestoreTopic = "Restore Biblica's wording";
        public string TopicEdited = "Topic (reworded for this project)";

        public string LockModule = "Lock module";
        public string UnlockModule = "Unlock module...";
        public string LockedSuffix = " (locked)";
        public string LockedNote = "Locked on {0}: unlock the module to change answers.";
        public string LockedNoteNoDate = "Locked: unlock the module to change answers.";
        public string UnlockConfirm = "Unlock {0}?\n\nAnswers and topics can then be changed again, and Rescan updates the suggestions that nobody has reviewed.";

        public string UserGuide = "User guide";
        public string UserGuideTitle = "Style Guide - User guide";
        public string OpenElsewhere = "Open in another program";
        public string CannotOpenElsewhere = "Windows could not open the file in another program: {0}";

        public static Strings English()
        {
            return new Strings();
        }

        /// <summary>The strings for Paratext's interface language (English for now).</summary>
        public static Strings For(string locale)
        {
            return English();
        }
    }
}
