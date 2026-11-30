# Style Guide

*This page is the English user guide, [StyleGuide_UserGuide.rtf](plugin/StyleGuide_UserGuide.rtf).*

## Purpose

Style Guide is a Paratext plugin that helps a translation team fill in Biblica's style-guide modules. Each module is a Word document that lists topics (punctuation, footnotes, headings and so on), says what the NIV does, and leaves a yellow "Our Project" column for the team to describe its own practice.

The plugin reads the project's text and settings, works out what the project already does, and suggests an answer for every question it can. The team checks each suggestion, corrects or completes it, answers the remaining questions, and exports the filled-in Word document. The plugin never changes the project's text.

## The modules

- Punctuation
- Footnotes
- Headings
- Hyphenation
- Lists
- Numbers, Weights, Measures, Time
- Poetry
- Quotations
- Syntax, Grammar, Spelling
- Letters, Proclamations (draft)
- Markup and Layout (draft)
- Translation Considerations (draft)

The last three are drafts from Biblica; their questions may change in later versions of the documents. Some questions, such as those about grammar, the audience or the type of translation, cannot be answered from the text: the plugin says so, and the team answers them.

## Installing

Style Guide has its own installer, Install_Style_Guides.exe (it is not in Install_Phils_tools.exe, which installs the other plugins).

1. Download Install_Style_Guides.exe from the StyleGuide folder of the Paratext_Plugins folder, where you also find this guide and the change log. If your browser warns about the file, choose to keep it.

2. Close Paratext.

3. Double-click Install_Style_Guides.exe. If Windows says it protected your PC, click "More info", then "Run anyway" (the installer is not signed yet).

4. Tick Style Guide and click "Install / update ticked". It installs into every Paratext 9 on the computer. If Windows asks for permission, click Yes. The same window updates the plugin later (its status then says "Update available") or removes it ("Remove ticked"), and its "User guide" button opens this guide.

## Opening the window

Open the project in a Scripture window and choose Tools > Style Guide... The window opens and starts surveying the first module, Punctuation. While the survey runs, the line to the right of Rescan is orange and bold. Each module is surveyed the first time you choose it, which takes a few seconds (up to about 15 seconds for a large project).

![The window](tools/window_en.png)

## The window

- Module (top left): chooses the module. Each module has its own answers. A locked module shows "(locked)" after its name.
- The line under it says which version of Biblica's module the project uses; Module version... changes it (see "Which version of a module" below).
- Lock module / Unlock module... makes the module read-only, or editable again (see "Locking a module" below).
- Books: n of m... chooses the books to survey (see "Choosing the books" below).
- Rescan reads the books again and surveys again. Use it after changing the text. When the text changes in Paratext while the window is open, the status line reminds you to rescan.
- On the left, the module's questions, grouped by the sections of the Word document. The mark before each question shows its state: an empty circle = no answer yet; an orange diamond = suggested by the survey, not reviewed yet; a green dot = reviewed by the team.
- Topic and NIV (top right): the question and what the NIV does, as in the Word document. Edit topic... below it rewords the topic for your project (see "Rewording a topic" below).
- Our project (yellow): your answer. A suggestion from the survey has one sentence per line.
- Found in this project: what the survey found. The list on the left gives the patterns found and how many times; click one to see its examples on the right. "Your text at the NIV examples" shows the project's text at the verses the module gives as examples. Double-click an example to go to that verse in Paratext.
- At the bottom: User guide (this guide; F1 also opens it), Import from Word..., Save, Export to Word... and Close.

## Answering

1. Click a question on the left.

2. Read the suggestion in the yellow box and the findings below it. The survey counts what the text does; it cannot know what the team intends. Where the text is not consistent, the suggestion gives the numbers so the team can decide.

3. Correct or complete the answer, or type your own. Typing in the box, or ticking Reviewed, marks the answer as reviewed (green).

4. Use survey text puts the survey's suggestion back in the box.

Answers are saved when you move to another question, when you click Save and when you close the window. When the survey runs again (Rescan, a different choice of books), answers that are still only suggestions are replaced by the new suggestions; reviewed answers are never changed.

## Choosing the books

A project may have all 66 books while the style guide should describe only the New Testament, or the books drafted so far. Click Books: n of m... and tick the books to survey. The buttons on the right tick a group at once: All, None, Bible books, Old Testament, New Testament, Deuterocanon, Other books. Click OK.

The choice is the same for every module and is kept for the next time. The books are read again and the module is surveyed again. Books that are not ticked are not read at all, so the survey is also faster. The status line then says, for example, "27 of 66 books read (your choice)".

Some questions look at particular places, such as the lists in Genesis or the end of each Book of Psalms. When such a place is in a book that was not chosen, the findings say "book not surveyed" instead of "not drafted".

## Exporting to Word

Click Export to Word... to save a copy of the module's Word document with the team's answers in the yellow "Our Project" column, one paragraph per line. If some answers are still unreviewed suggestions, the plugin asks whether to include them: Yes includes them, No leaves those cells empty. The file name offered is "&lt;language> &lt;module> Module (&lt;project>).docx", in your Documents folder. After saving, the plugin offers to open the file.

The rest of the document (introduction, NIV column, formatting) is Biblica's original. Text that the form already had in a yellow cell (for example "Yes or No: \_\_\_\_") is kept, with the answer after it.

A topic the team has reworded (see "Rewording a topic") is written into the topic column, in place of Biblica's wording.

## Importing from Word

If the team has already filled in a module in Word, by hand or by exporting it from this tool on another computer, Import from Word... brings those answers into the tool. Choose the .docx file (a document in the old .doc format must first be saved as .docx in Word).

- The plugin recognizes the module by the document's title, also when the title has lost its Heading 1 style. If it is another module, it offers to switch to that module first. If the title is not a module's title, it asks before going on.
- Each row of the document is matched to a question: first by its place in the tables, then by the wording of its topic, then by the NIV column, and last by similar wording in the same table. So a module filled in with an older version of Biblica's document can be imported too. Rows matched only by similar wording are listed at the end, so that you can check their answers.
- Some teams keep another project's answers in the yellow column and add a column of their own after it. When a document has more than one column of answers, the plugin asks which one holds your project's answers, showing each column's heading and how many answers it has.
- Only the team's answers are imported: text the form itself has in a yellow cell (for example "Yes or No: \_\_\_\_") is left out. Imported answers count as reviewed (green).
- An answer the survey only suggested is replaced by the document's answer. If the document has a different answer for a question the team has already reviewed, the plugin asks once for all of them: Yes replaces them with the document's answers, No keeps the answers already in the tool.
- When the document is the same version as the plugin's, topics the team reworded in it are imported too.

At the end, a message gives the counts (new, the same, replaced, kept, topics reworded), gives the document's version when it differs from the module's, and lists the rows of the document that match no question of the module. A locked module cannot be imported into: unlock it first.

## Rewording a topic

Biblica's wording of a topic may not suit your project. Select the question and click Edit topic... Type the new wording in the top box; Biblica's wording is shown below it, and "Restore Biblica's wording" puts it back. Click OK.

The new wording is shown in the list of questions and at the top right (as "Topic (reworded for this project)", with Biblica's wording under it), and Export to Word writes it into the topic cell. In Poetry, where the topic has two columns (the marker and what it is), only the second column is reworded. Only the wording of existing topics can be changed; new topics cannot be added.

## Locking a module

When the team has agreed on a module's answers, click Lock module so that nobody changes them by mistake. In a locked module the answers and topics are read-only (the yellow box turns grey), Reviewed, Use survey text, Edit topic... and Import from Word... are turned off, and the survey (Rescan, a new choice of books) no longer changes the suggestions. The line above the answer says when the module was locked. You can still read everything, go to the examples and export to Word.

Click Unlock module... to change the answers again; the plugin asks first. The lock is only a safeguard against changes made by mistake: anyone can unlock the module. Each module is locked on its own.

## Which version of a module

Biblica revises its modules from time to time; the version and date are near the top of each Word document. The line under the Module box says which version the project uses, for example "Biblica's Punctuation module, version 2.3, Rev 17-Dec-25 (built into the tool)".

When Biblica publishes a newer version, click Module version..., then Use a newer document..., and choose Biblica's blank form of that version (.docx). The plugin checks that it is the same module and newer, then says how many questions keep their answers, how many are new and how many are no longer in that version. Click Yes to use it.

- The newer form is used for this project only. It is kept in the project folder, in local\StyleGuide\modules\\.
- Questions that match keep their answers, their survey and their examples. New questions have no survey: answer them yourself.
- The answers of questions the newer version no longer has stay saved, but are not shown or exported.
- Export to Word then uses the newer form.
- A document that already has answers in its yellow cells is refused: to bring in a team's answers, use Import from Word.

Go back to the built-in version, in the same window, uses the version that comes with the plugin again. A locked module cannot change version: unlock it first.

## The user guide

Click User guide at the bottom left, or press F1, to read this guide in a window of its own while you work. "Open in another program" opens it in Word or another program that reads .rtf files.

## Where the answers are kept

The answers are saved in the project folder, in local\StyleGuide\\&lt;module>.xml (for example local\StyleGuide\Punctuation.xml), together with the topics the team reworded and whether the module is locked. The choice of books is in local\StyleGuide\settings.xml. Send/Receive does not share the local folder, so each computer has its own answers. To share the team's answers, export the Word document and send it; on the other computer, Import from Word... brings them in.

## What the survey looks at

- Punctuation: sentence-final marks, opening ¿ ¡, commas (including the serial comma), semicolons, colons, dashes, parentheses, brackets, ellipses, slashes, abbreviations and spacing before punctuation.
- Footnotes: kinds of footnotes (variants, literal meaning, wordplay...), the doubtful verses, the parts of each note (\fr \ft \fq \fqa) and where the callers are placed.
- Headings: book names (\toc1-3, \h, \mt, BookNames.xml), section headings (length, capitalization, punctuation), introductions and outlines.
- Hyphenation: the project's list of hyphenated words (hyphenatedWords.txt) and the patterns of the words the team has approved.
- Lists: list paragraphs (\li, \lh, \lf...), the places where the NIV uses a list, item punctuation, tables and ancient measures.
- Numbers: the number settings, numbers in digits or in words in each context, ordinals, times and measures.
- Poetry: poetic lines (\q1 \q2...), stanzas and \b, lead-in lines, Psalms (titles, Books of Psalms, acrostics) and Proverbs.
- Quotations: the quotation marks of each level, continuers in later paragraphs, and quotation dashes.
- Syntax: letters and diacritics, words written in two ways, capitalization, apostrophes and questions.
- The draft modules: renderings of names and key terms from the project's Biblical Terms, and counts of markers and verse bridges.

For Spanish, French and Portuguese projects (by the language code in the project settings), the survey also recognizes number words, conjunctions and the wording of footnotes. For other languages it relies on the marks and markers.
