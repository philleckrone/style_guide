<#
.SYNOPSIS
  UI Automation smoke test of the Style Guide window, run through the test host on a copy of a
  project folder. It waits for the survey and takes a screenshot. It selects the "question" row
  and types an answer, ticks Reviewed and saves. Then it checks the answers file. Since 1.17 it
  also rewords the topic and restores it, imports a Word document (the conflict question
  answered No), opens the user guide, locks the module (read-only, Rescan leaves the file
  alone), and after reopening the window checks the lock is kept and unlocks it.

  The mouse is never moved and nothing is typed: tree selection goes through UI Automation,
  button presses and text are posted as window messages to the test window only.

.EXAMPLE
  .\ui_smoke.ps1 -Project ..\..\TestProject\PDT15 -Out C:\temp\sg
#>
param(
    [Parameter(Mandatory = $true)][string]$Project,
    [Parameter(Mandatory = $true)][string]$Out,
    [string]$ExePath = ''
)
$ErrorActionPreference = 'Stop'
if (-not $ExePath) { $ExePath = Join-Path $PSScriptRoot 'TestHost\bin\Release\StyleGuideTestHost.exe' }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class SgWin {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, int flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    /// <summary>TVM_GETNEXTITEM: 0 root, 1 next sibling, 4 first child.</summary>
    public static IntPtr TreeNext(IntPtr tree, int code, IntPtr item) { return SendMessage(tree, 0x110A, (IntPtr)code, item); }
    /// <summary>TVM_SELECTITEM with TVGN_CARET: WinForms raises BeforeSelect and AfterSelect.</summary>
    public static void TreeSelect(IntPtr tree, IntPtr item) { SendMessage(tree, 0x110B, (IntPtr)9, item); }
    public static void PressButton(IntPtr h) { PostMessage(h, 0xF5, IntPtr.Zero, IntPtr.Zero); }
    public static void SetText(IntPtr h, string text) { SendMessage(h, 0x000C, IntPtr.Zero, text); }
    /// <summary>WM_COMMAND with a button id (IDOK 1, IDCANCEL 2, IDYES 6, IDNO 7) to a dialog.</summary>
    public static void Command(IntPtr h, int id) { PostMessage(h, 0x0111, (IntPtr)id, IntPtr.Zero); }
    public static void CloseWindow(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
    /// <summary>ES_READONLY in the edit control's style (WinForms boxes have no UIA value pattern).</summary>
    public static bool IsReadOnly(IntPtr h) { return (GetWindowLong(h, -16) & 0x0800) != 0; }
    [DllImport("user32.dll")] public static extern IntPtr GetDlgItem(IntPtr h, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
    /// <summary>A message box's text: its static control 0xFFFF (UI Automation does not show it).</summary>
    public static string MessageText(IntPtr box) {
        IntPtr st = GetDlgItem(box, 0xFFFF);
        var sb = new System.Text.StringBuilder(4096);
        if (st != IntPtr.Zero) GetWindowText(st, sb, sb.Capacity);
        return sb.ToString();
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, System.Text.StringBuilder l);
    /// <summary>An edit box's text (WM_GETTEXT; CRLF made LF).</summary>
    public static string GetText(IntPtr h) {
        var sb = new System.Text.StringBuilder(65536);
        SendMessage(h, 0x000D, (IntPtr)sb.Capacity, sb);
        return sb.ToString().Replace("\r\n", "\n");
    }
    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetDlgCtrlID(IntPtr h);
    /// <summary>CB_SETCURSEL, then CBN_SELCHANGE to the parent, as a user's choice would send.</summary>
    public static void SelectIndex(IntPtr combo, int i) {
        SendMessage(combo, 0x014E, (IntPtr)i, IntPtr.Zero);
        int id = GetDlgCtrlID(combo);
        SendMessage(GetParent(combo), 0x0111, (IntPtr)((1 << 16) | (id & 0xFFFF)), combo);
    }
}
'@
[SgWin]::SetProcessDPIAware() | Out-Null

New-Item -ItemType Directory -Force $Out | Out-Null
$copy = Join-Path $Out 'project'
if (Test-Path $copy) { Remove-Item -Recurse -Force $copy }
New-Item -ItemType Directory -Force $copy | Out-Null
Get-ChildItem -LiteralPath $Project -File | Where-Object { $_.Extension -notin '.bak', '.html' } | Copy-Item -Destination $copy

# A filled-in Punctuation module to import: one answer that will differ from the one the test
# types (sent-question), and one new (sent-general).
$importXml = Join-Path $Out 'import_answers.xml'
$importDoc = Join-Path $Out 'import.docx'
@'
<?xml version="1.0" encoding="utf-8"?>
<Answers module="Punctuation" docVersion="">
  <Answer id="sent-question" state="reviewed">Imported question answer (UI test).</Answer>
  <Answer id="sent-general" state="reviewed">Imported general answer (UI test).</Answer>
</Answers>
'@ | Set-Content -LiteralPath $importXml -Encoding UTF8
if (Test-Path $importDoc) { Remove-Item -Force $importDoc }
& $ExePath export $copy $importDoc $importXml | Out-Null
if (-not (Test-Path $importDoc)) { throw 'could not make the document to import' }

$psi = New-Object Diagnostics.ProcessStartInfo $ExePath
$psi.Arguments = "form `"$copy`""
$psi.UseShellExecute = $false
$psi.RedirectStandardOutput = $true
$proc = [Diagnostics.Process]::Start($psi)

try {
$AE = [Windows.Automation.AutomationElement]
$Scope = [Windows.Automation.TreeScope]
$CT = [Windows.Automation.ControlType]
$root = $AE::RootElement
$byProcess = New-Object Windows.Automation.PropertyCondition ($AE::ProcessIdProperty, $proc.Id)
$win = $null
for ($i = 0; $i -lt 100 -and -not $win; $i++) {
    Start-Sleep -Milliseconds 200
    $win = $root.FindFirst($Scope::Children, $byProcess)
}
if (-not $win) { throw 'window did not appear' }

function Shot($name, $element = $null) {
    if (-not $element) { $element = $win }
    $h = [IntPtr]$element.Current.NativeWindowHandle
    $r = New-Object SgWin+Rect
    [SgWin]::GetWindowRect($h, [ref]$r) | Out-Null
    $bmp = New-Object Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [SgWin]::PrintWindow($h, $hdc, 2) | Out-Null
    $g.ReleaseHdc($hdc)
    $bmp.Save((Join-Path $Out $name), [Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    "SHOT $name"
}

function Status {
    @($win.FindAll($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::ControlTypeProperty, $CT::Text)))) |
        ForEach-Object { $_.Current.Name } | Where-Object { $_ -match 'books read' } | Select-Object -First 1
}

function Control($name, $in = $null) {
    if (-not $in) { $in = $win }
    $el = $in.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::NameProperty, $name)))
    if (-not $el -or -not $el.Current.NativeWindowHandle) { throw "control '$name' not found" }
    $el
}

function Press($name, $in = $null) {
    [SgWin]::PressButton([IntPtr](Control $name $in).Current.NativeWindowHandle)
}

# A window of the test process with that title: top-level, or listed under the main window.
function WaitWindow($name, [int]$seconds = 10) {
    $cond = New-Object Windows.Automation.PropertyCondition ($AE::NameProperty, $name)
    for ($i = 0; $i -lt $seconds * 5; $i++) {
        $w = @($root.FindAll($Scope::Children, $byProcess)) | Where-Object { $_.Current.Name -eq $name } | Select-Object -First 1
        if (-not $w) { $w = $win.FindFirst($Scope::Children, $cond) }
        if ($w) { return $w }
        Start-Sleep -Milliseconds 200
    }
    throw "window '$name' did not appear"
}

function WaitGone($element) {
    for ($i = 0; $i -lt 50; $i++) {
        try { if (-not $element.Current.NativeWindowHandle) { return } } catch { return }
        $h = [IntPtr]$element.Current.NativeWindowHandle
        $r = New-Object SgWin+Rect
        if (-not [SgWin]::GetWindowRect($h, [ref]$r)) { return }
        Start-Sleep -Milliseconds 200
    }
    throw 'window did not close'
}

# A message box's text (its static controls).
function BoxText($box) {
    ([SgWin]::MessageText([IntPtr]$box.Current.NativeWindowHandle)) -replace '\s+', ' '
}

function AnswersXml {
    [xml](Get-Content (Join-Path $copy 'local\StyleGuide\Punctuation.xml') -Encoding UTF8)
}

Start-Sleep -Milliseconds 1500
Shot 'surveying.png'   # the progress line, top right of Rescan, while the survey runs
$status = $null
for ($i = 0; $i -lt 300 -and -not $status; $i++) { Start-Sleep -Milliseconds 200; $status = Status }
if (-not $status) { throw 'the survey did not finish' }
"STATUS $status"
Shot 'first.png'

# Select the question row: the second row of the second section. WinForms tree views reach UI
# Automation as a plain pane, so the row is chosen with tree-view messages.
$all = @($win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition))
$treeEl = $all | Where-Object { $_.Current.ClassName -match 'SysTreeView32' } | Select-Object -First 1
if (-not $treeEl) { throw 'tree not found' }
$tree = [IntPtr]$treeEl.Current.NativeWindowHandle
$section = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero))
$row = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 4, $section))
if ($row -eq [IntPtr]::Zero) { throw 'question row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'question.png'

# The answer box is the only EDIT control (the guide is a rich edit box).
$edits = @($win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ClassName -match '\.EDIT\.' })
if ($edits.Count -ne 1) { throw "expected one answer box, found $($edits.Count)" }
$answer = 'Questions open with an inverted question mark and end with a question mark (UI test).'
[SgWin]::SetText([IntPtr]$edits[0].Current.NativeWindowHandle, $answer)
Press 'Reviewed'
Start-Sleep -Milliseconds 300
Press 'Save'
Start-Sleep -Milliseconds 800
Shot 'answered.png'

$file = Join-Path $copy 'local\StyleGuide\Punctuation.xml'
if (-not (Test-Path $file)) { throw 'answers were not saved' }
[xml]$x = Get-Content $file -Encoding UTF8
$a = $x.Answers.Answer | Where-Object { $_.id -eq 'sent-question' }
if (-not $a -or $a.'#text' -ne $answer -or $a.state -ne 'reviewed') { throw "saved answer is wrong: $($a.OuterXml)" }
"SAVED $($a.OuterXml)"
$suggested = @($x.Answers.Answer | Where-Object { $_.state -eq 'suggested' }).Count
"SUGGESTED $suggested"

# --- Edit topic: reword the question row's topic, then restore Biblica's wording.
$wording = 'Questions in our project (UI test wording)'
Press 'Edit topic...'
$dlg = WaitWindow 'Topic wording for this project'
$boxes = @($dlg.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ClassName -match '\.EDIT\.' })
$editable = $boxes | Where-Object { -not [SgWin]::IsReadOnly([IntPtr]$_.Current.NativeWindowHandle) } | Select-Object -First 1
if ($boxes.Count -ne 2 -or -not $editable) { throw "topic dialog: expected 2 boxes, one editable ($($boxes.Count))" }
[SgWin]::SetText([IntPtr]$editable.Current.NativeWindowHandle, $wording)
Shot 'topic_dialog.png' $dlg
Press 'OK' $dlg
WaitGone $dlg
Start-Sleep -Milliseconds 500
Shot 'topic_edited.png'
$t = (AnswersXml).Answers.Topic | Where-Object { $_.id -eq 'sent-question' }
if (-not $t -or $t.'#text' -ne $wording) { throw "topic not saved: $($t.OuterXml)" }
"TOPIC $($t.OuterXml)"
Press 'Edit topic...'
$dlg = WaitWindow 'Topic wording for this project'
Press "Restore Biblica's wording" $dlg
Press 'OK' $dlg
WaitGone $dlg
Start-Sleep -Milliseconds 500
$t = (AnswersXml).Answers.Topic | Where-Object { $_.id -eq 'sent-question' }
if ($t) { throw "topic not restored: $($t.OuterXml)" }
'TOPIC RESTORED'

# --- Import from Word: the document's sent-question differs from the reviewed answer typed
# above (keep ours: No); its sent-general replaces the survey's suggestion without asking.
Press 'Import from Word...'
$open = WaitWindow 'Open'
$nameBox = $open.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::AutomationIdProperty, '1148')))
if (-not $nameBox) { throw 'file name box not found' }
$nameEdit = $nameBox.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::ControlTypeProperty, $CT::Edit)))
if (-not $nameEdit) { $nameEdit = $nameBox }
[SgWin]::SetText([IntPtr]$nameEdit.Current.NativeWindowHandle, $importDoc)
$openButton = $open.FindFirst($Scope::Children, (New-Object Windows.Automation.PropertyCondition ($AE::AutomationIdProperty, '1')))
[SgWin]::PressButton([IntPtr]$openButton.Current.NativeWindowHandle)
$box = WaitWindow 'Style Guide'
$text = BoxText $box
if ($text -notmatch '1 answers in the document differ') { throw "expected the overwrite question, got: $text" }
"IMPORT QUESTION $text"
Shot 'import_question.png' $box
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 7)   # No: keep ours
WaitGone $box
$box = WaitWindow 'Style Guide'
$text = BoxText $box
if ($text -notmatch 'Imported from import\.docx') { throw "expected the import summary, got: $text" }
"IMPORT SUMMARY $text"
Shot 'import_summary.png' $box
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 2)
WaitGone $box
$x = AnswersXml
$a = $x.Answers.Answer | Where-Object { $_.id -eq 'sent-question' }
$g = $x.Answers.Answer | Where-Object { $_.id -eq 'sent-general' }
if ($a.'#text' -ne $answer) { throw "our answer was not kept: $($a.OuterXml)" }
if ($g.'#text' -ne 'Imported general answer (UI test).' -or $g.state -ne 'reviewed') { throw "sent-general not imported: $($g.OuterXml)" }
"IMPORTED $($g.OuterXml)"

# --- The same import again, now replacing ours (Yes). sent-question is the question on screen:
# its imported answer must reach the file and the answer box (1.17 saved the box's old text
# over it).
Press 'Import from Word...'
$open = WaitWindow 'Open'
$nameBox = $open.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::AutomationIdProperty, '1148')))
$nameEdit = $nameBox.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::ControlTypeProperty, $CT::Edit)))
if (-not $nameEdit) { $nameEdit = $nameBox }
[SgWin]::SetText([IntPtr]$nameEdit.Current.NativeWindowHandle, $importDoc)
$openButton = $open.FindFirst($Scope::Children, (New-Object Windows.Automation.PropertyCondition ($AE::AutomationIdProperty, '1')))
[SgWin]::PressButton([IntPtr]$openButton.Current.NativeWindowHandle)
$box = WaitWindow 'Style Guide'
if ((BoxText $box) -notmatch '1 answers in the document differ') { throw "expected the overwrite question, got: $(BoxText $box)" }
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 6)   # Yes: replace ours
WaitGone $box
$box = WaitWindow 'Style Guide'
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 2)
WaitGone $box
$imported = 'Imported question answer (UI test).'
$a = (AnswersXml).Answers.Answer | Where-Object { $_.id -eq 'sent-question' }
if ($a.'#text' -ne $imported -or $a.state -ne 'reviewed') { throw "shown question not imported: $($a.OuterXml)" }
$shown = [SgWin]::GetText([IntPtr]$edits[0].Current.NativeWindowHandle)
if ($shown -ne $imported) { throw "answer box shows '$shown', not the imported answer" }
"IMPORTED SHOWN $($a.OuterXml)"

# --- 1.19: the module's version line, and a newer (made-up 2.4) Punctuation for this project.
function LabelLike($pattern) {
    $win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition) |
        ForEach-Object { $_.Current.Name } | Where-Object { $_ -match $pattern } | Select-Object -First 1
}
function OpenFile($path) {
    $open = WaitWindow 'Open'
    $nameBox = $open.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::AutomationIdProperty, '1148')))
    $nameEdit = $nameBox.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::ControlTypeProperty, $CT::Edit)))
    if (-not $nameEdit) { $nameEdit = $nameBox }
    [SgWin]::SetText([IntPtr]$nameEdit.Current.NativeWindowHandle, $path)
    $openButton = $open.FindFirst($Scope::Children, (New-Object Windows.Automation.PropertyCondition ($AE::AutomationIdProperty, '1')))
    [SgWin]::PressButton([IntPtr]$openButton.Current.NativeWindowHandle)
}
function WaitSurvey {
    $s = $null
    for ($i = 0; $i -lt 300 -and -not $s; $i++) { Start-Sleep -Milliseconds 200; $s = Status }
    if (-not $s) { throw 'the survey did not finish' }
    $s
}
$line = LabelLike "^Biblica's Punctuation module, version "
if ($line -notmatch '2\.3, Rev 17-Dec-25 \(built into the tool\)') { throw "version line: $line" }
"VERSION $line"
$p24 = Join-Path $Out 'Punctuation 2.4.docx'
& python (Join-Path $PSScriptRoot 'make_update_fixture.py') $p24 | Out-Null
Press 'Module version...'
$vd = WaitWindow 'Module version'
Shot 'module_version.png' $vd
Press 'Use a newer document...' $vd
OpenFile $p24
$box = WaitWindow 'Style Guide'
$text = BoxText $box
if ($text -notmatch 'Use version 2\.4.*50 questions keep their answers.*1 questions are new.*1 questions are no longer') { throw "update summary: $text" }
"UPDATE QUESTION $text"
Shot 'update_question.png' $box
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 6)   # Yes
WaitGone $box
[void](WaitSurvey)
$line = LabelLike "^Biblica's Punctuation module, version "
if ($line -notmatch '2\.4, Rev 2-Nov-26 \(newer version loaded for this project\)') { throw "version line after the update: $line" }
if (-not (Test-Path (Join-Path $copy 'local\StyleGuide\modules\Punctuation.docx'))) { throw 'the newer form was not kept in the project' }
"UPDATED $line"
Shot 'updated.png'
Press 'Module version...'
$vd = WaitWindow 'Module version'
Press 'Go back to the built-in version 2.3, Rev 17-Dec-25' $vd
$box = WaitWindow 'Style Guide'
if ((BoxText $box) -notmatch 'Go back to the built-in version') { throw "revert question: $(BoxText $box)" }
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 6)   # Yes
WaitGone $box
[void](WaitSurvey)
$line = LabelLike "^Biblica's Punctuation module, version "
if ($line -notmatch '2\.3, Rev 17-Dec-25 \(built into the tool\)' -or (Test-Path (Join-Path $copy 'local\StyleGuide\modules\Punctuation.docx'))) { throw "after going back: $line" }
"REVERTED $line"

# --- 1.19: the Kangean module (version 2.0, its own answer column after the yellow one).
Press 'Import from Word...'
OpenFile (Join-Path $PSScriptRoot 'fixtures\Kangean Punctuation Module.docx')
$cd = WaitWindow 'Which answers?'
Shot 'import_column.png' $cd
Press 'OK' $cd
WaitGone $cd
$box = WaitWindow 'Style Guide'
if ((BoxText $box) -match 'differ from the answers already here') {
    [SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 7)   # No: keep ours
    WaitGone $box
    $box = WaitWindow 'Style Guide'
}
$text = BoxText $box
if ($text -notmatch 'Imported from Kangean' -or $text -notmatch 'version 2\.0, Rev 8-Jul-22; the tool uses version 2\.3' -or $text -notmatch '8 rows were matched by similar wording') { throw "Kangean summary: $text" }
"KANGEAN $text"
Shot 'import_kangean.png' $box
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 2)
WaitGone $box
$k = (AnswersXml).Answers.Answer | Where-Object { $_.id -eq 'semicolon' }
if ($k.'#text' -notmatch '^Sometimes, we will use semicolon') { throw "Kangean answer not imported: $($k.OuterXml)" }

# --- User guide: its own window, owned by the Style Guide window.
Press 'User guide'
$guide = WaitWindow 'Style Guide - User guide'
Start-Sleep -Milliseconds 800
Shot 'user_guide.png' $guide
[SgWin]::CloseWindow([IntPtr]$guide.Current.NativeWindowHandle)
WaitGone $guide
'USER GUIDE shown'

# --- Lock: the module becomes read-only and Rescan leaves its answers alone.
Press 'Lock module'
Start-Sleep -Milliseconds 800
$x = AnswersXml
if ($x.Answers.locked -ne 'yes') { throw "not locked: $($x.Answers.OuterXml.Substring(0, 120))" }
$edit = @($win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ClassName -match '\.EDIT\.' })[0]
if (-not [SgWin]::IsReadOnly([IntPtr]$edit.Current.NativeWindowHandle)) { throw 'answer box is not read-only' }
foreach ($b in 'Edit topic...', 'Import from Word...') { if ((Control $b).Current.IsEnabled) { throw "$b is still enabled" } }
[void](Control 'Unlock module...')
Shot 'locked.png'
"LOCKED on $($x.Answers.lockedOn)"
$lockedBytes = [IO.File]::ReadAllBytes((Join-Path $copy 'local\StyleGuide\Punctuation.xml'))
Press 'Rescan'
for ($i = 0; $i -lt 50 -and (Status); $i++) { Start-Sleep -Milliseconds 200 }
$after = $null
for ($i = 0; $i -lt 300 -and -not $after; $i++) { Start-Sleep -Milliseconds 200; $after = Status }
if (-not $after) { throw 'the rescan did not finish' }
Start-Sleep -Milliseconds 500
$nowBytes = [IO.File]::ReadAllBytes((Join-Path $copy 'local\StyleGuide\Punctuation.xml'))
if ([Convert]::ToBase64String($nowBytes) -ne [Convert]::ToBase64String($lockedBytes)) { throw 'Rescan changed the locked answers' }
'RESCAN left the locked file unchanged'

# Footnotes module: the answers of its own file, then the doubtful-verses row (second row of the
# third section, "Types of footnotes").
$combo = @($win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ClassName -match '\.COMBOBOX\.' }) | Select-Object -First 1
if (-not $combo) { throw 'module box not found' }
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 1)
$fnStatus = $null
for ($i = 0; $i -lt 150 -and (-not $fnStatus -or $fnStatus -eq $status); $i++) { Start-Sleep -Milliseconds 200; $fnStatus = Status }
if ($fnStatus -eq $status) { throw 'the module did not change' }
"STATUS FOOTNOTES $fnStatus"
$section = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero)))
$row = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 4, $section))
if ($row -eq [IntPtr]::Zero) { throw 'doubtful-verses row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'footnotes.png'
$fnFile = Join-Path $copy 'local\StyleGuide\Footnotes.xml'
if (-not (Test-Path $fnFile)) { throw 'footnote suggestions were not saved' }
[xml]$y = Get-Content $fnFile -Encoding UTF8
$d = $y.Answers.Answer | Where-Object { $_.id -eq 'type-doubtful' }
if (-not $d) { throw 'no suggestion for the doubtful verses' }
"DOUBTFUL $($d.'#text')"

# Headings module: the first row of the fourth section ("Section headings"), whose NIV examples
# show the project's headings at those verses.
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 2)
$hdStatus = $null
for ($i = 0; $i -lt 150 -and (-not $hdStatus -or $hdStatus -eq $fnStatus); $i++) { Start-Sleep -Milliseconds 200; $hdStatus = Status }
if ($hdStatus -eq $fnStatus) { throw 'the module did not change to Headings' }
"STATUS HEADINGS $hdStatus"
$section = [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero)
for ($i = 0; $i -lt 3; $i++) { $section = [SgWin]::TreeNext($tree, 1, $section) }
$row = [SgWin]::TreeNext($tree, 4, $section)
if ($row -eq [IntPtr]::Zero) { throw 'section-headings row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'headings.png'
$hdFile = Join-Path $copy 'local\StyleGuide\Headings.xml'
if (-not (Test-Path $hdFile)) { throw 'heading suggestions were not saved' }
[xml]$z = Get-Content $hdFile -Encoding UTF8
$g = $z.Answers.Answer | Where-Object { $_.id -eq 's-general' }
if (-not $g) { throw 'no suggestion for the section-heading length' }
"HEADINGS $($g.'#text')"

# Hyphenation module: the first row (does the language hyphenate?), answered from the word list.
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 3)
$hyStatus = $null
for ($i = 0; $i -lt 150 -and (-not $hyStatus -or $hyStatus -eq $hdStatus); $i++) { Start-Sleep -Milliseconds 200; $hyStatus = Status }
if ($hyStatus -eq $hdStatus) { throw 'the module did not change to Hyphenation' }
"STATUS HYPHENATION $hyStatus"
$row = [SgWin]::TreeNext($tree, 4, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero))
if ($row -eq [IntPtr]::Zero) { throw 'hyphenation row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'hyphenation.png'
$hyFile = Join-Path $copy 'local\StyleGuide\Hyphenation.xml'
if (-not (Test-Path $hyFile)) { throw 'hyphenation suggestions were not saved' }
[xml]$h = Get-Content $hyFile -Encoding UTF8
$l = $h.Answers.Answer | Where-Object { $_.id -eq 'hy-allowed' }
if (-not $l) { throw 'no suggestion for the word list' }
"HYPHENATION $($l.'#text')"

# Lists module: the second row of the second section ("\li1 for every line"), whose NIV examples
# show the project's paragraphs with their markers.
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 4)
$lsStatus = $null
for ($i = 0; $i -lt 150 -and (-not $lsStatus -or $lsStatus -eq $hyStatus); $i++) { Start-Sleep -Milliseconds 200; $lsStatus = Status }
if ($lsStatus -eq $hyStatus) { throw 'the module did not change to Lists' }
"STATUS LISTS $lsStatus"
$section = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero))
$row = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 4, $section))
if ($row -eq [IntPtr]::Zero) { throw 'lists row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'lists.png'
$lsFile = Join-Path $copy 'local\StyleGuide\Lists.xml'
if (-not (Test-Path $lsFile)) { throw 'list suggestions were not saved' }
[xml]$k = Get-Content $lsFile -Encoding UTF8
$q = $k.Answers.Answer | Where-Object { $_.id -eq 'ls-li1' }
if (-not $q) { throw 'no suggestion for the simple lists' }
"LISTS $($q.'#text')"

# Numbers module: the first row (Paratext's Number settings), filled in label by label.
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 5)
$nmStatus = $null
for ($i = 0; $i -lt 150 -and (-not $nmStatus -or $nmStatus -eq $lsStatus); $i++) { Start-Sleep -Milliseconds 200; $nmStatus = Status }
if ($nmStatus -eq $lsStatus) { throw 'the module did not change to Numbers' }
"STATUS NUMBERS $nmStatus"
$row = [SgWin]::TreeNext($tree, 4, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero))
if ($row -eq [IntPtr]::Zero) { throw 'numbers row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'numbers.png'
$nmFile = Join-Path $copy 'local\StyleGuide\Numbers.xml'
if (-not (Test-Path $nmFile)) { throw 'number suggestions were not saved' }
[xml]$n = Get-Content $nmFile -Encoding UTF8
$s = $n.Answers.Answer | Where-Object { $_.id -eq 'nm-number-settings' }
if (-not $s -or $s.'#text' -notmatch 'Decimal point:') { throw 'no suggestion for the number settings' }
"NUMBERS $(($s.'#text' -split "`n")[0])"

# Poetry module: the second row of the third section ("\q1 \q2"), a four-column table.
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 6)
$poStatus = $null
for ($i = 0; $i -lt 150 -and (-not $poStatus -or $poStatus -eq $nmStatus); $i++) { Start-Sleep -Milliseconds 200; $poStatus = Status }
if ($poStatus -eq $nmStatus) { throw 'the module did not change to Poetry' }
"STATUS POETRY $poStatus"
$section = [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero)
for ($i = 0; $i -lt 2; $i++) { $section = [SgWin]::TreeNext($tree, 1, $section) }
$row = [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 4, $section))
if ($row -eq [IntPtr]::Zero) { throw 'poetry row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'poetry.png'
$poFile = Join-Path $copy 'local\StyleGuide\Poetry.xml'
if (-not (Test-Path $poFile)) { throw 'poetry suggestions were not saved' }
[xml]$o = Get-Content $poFile -Encoding UTF8
$q12 = $o.Answers.Answer | Where-Object { $_.id -eq 'po-q1-q2' }
if (-not $q12) { throw 'no suggestion for the poetry levels' }
"POETRY $(($q12.'#text' -split "`n")[0])"

# Quotations module: the first row of the second section (the quotation mark system).
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 7)
$quStatus = $null
for ($i = 0; $i -lt 150 -and (-not $quStatus -or $quStatus -eq $poStatus); $i++) { Start-Sleep -Milliseconds 200; $quStatus = Status }
if ($quStatus -eq $poStatus) { throw 'the module did not change to Quotations' }
"STATUS QUOTATIONS $quStatus"
$section = [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero)
for ($i = 0; $i -lt 1; $i++) { $section = [SgWin]::TreeNext($tree, 1, $section) }
$row = [SgWin]::TreeNext($tree, 4, $section)
if ($row -eq [IntPtr]::Zero) { throw 'quotations row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'quotations.png'
$quFile = Join-Path $copy 'local\StyleGuide\Quotations.xml'
if (-not (Test-Path $quFile)) { throw 'quotation suggestions were not saved' }
[xml]$u = Get-Content $quFile -Encoding UTF8
$q1 = $u.Answers.Answer | Where-Object { $_.id -eq 'qu-level1' }
if (-not $q1) { throw 'no suggestion for the quotation system' }
"QUOTATIONS $(($q1.'#text' -split "`n")[0])"

# Syntax module: the first row of the second section (the alphabet).
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 8)
$syStatus = $null
for ($i = 0; $i -lt 150 -and (-not $syStatus -or $syStatus -eq $quStatus); $i++) { Start-Sleep -Milliseconds 200; $syStatus = Status }
if ($syStatus -eq $quStatus) { throw 'the module did not change to Syntax' }
"STATUS SYNTAX $syStatus"
$row = [SgWin]::TreeNext($tree, 4, [SgWin]::TreeNext($tree, 1, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero)))
if ($row -eq [IntPtr]::Zero) { throw 'syntax row not found' }
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'syntax.png'
$syFile = Join-Path $copy 'local\StyleGuide\Syntax.xml'
if (-not (Test-Path $syFile)) { throw 'syntax suggestions were not saved' }
[xml]$y2 = Get-Content $syFile -Encoding UTF8
$al = $y2.Answers.Answer | Where-Object { $_.id -eq 'sy-alphabet' }
if (-not $al) { throw 'no suggestion for the alphabet' }
"SYNTAX $(($al.'#text' -split "`n")[0])"

# Translation Considerations (draft): the names come from the project's Biblical Terms renderings.
[SgWin]::SelectIndex([IntPtr]$combo.Current.NativeWindowHandle, 11)
$trStatus = $null
for ($i = 0; $i -lt 150 -and (-not $trStatus -or $trStatus -eq $syStatus); $i++) { Start-Sleep -Milliseconds 200; $trStatus = Status }
if ($trStatus -eq $syStatus) { throw 'the module did not change to Translation Considerations' }
"STATUS TRANSLATION $trStatus"
$row = [SgWin]::TreeNext($tree, 4, [SgWin]::TreeNext($tree, 0, [IntPtr]::Zero))
[SgWin]::TreeSelect($tree, $row)
Start-Sleep -Milliseconds 800
Shot 'translation.png'
$trFile = Join-Path $copy 'local\StyleGuide\Translation.xml'
if (-not (Test-Path $trFile)) { throw 'translation suggestions were not saved' }
[xml]$tx = Get-Content $trFile -Encoding UTF8
$aaron = $tx.Answers.Answer | Where-Object { $_.id -eq 'tr-name-aaron' }
if (-not $aaron) { throw 'no suggestion for the name Aaron' }
"TRANSLATION Aaron: $(($aaron.'#text' -split "`n")[0])"

# Books: choose the New Testament only. The chooser is modal, a top-level window of the process.
function BooksButton {
    @($win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition)) |
        Where-Object { $_.Current.Name -match '^Books: \d+ of \d+' } | Select-Object -First 1
}
$bb = BooksButton
if (-not $bb) { throw 'books button not found' }
"BOOKS BEFORE $($bb.Current.Name)"
[SgWin]::PressButton([IntPtr]$bb.Current.NativeWindowHandle)
$dlg = $null
for ($i = 0; $i -lt 50 -and -not $dlg; $i++) {
    Start-Sleep -Milliseconds 200
    $dlg = @($root.FindAll($Scope::Children, $byProcess)) | Where-Object { $_.Current.Name -eq 'Books to survey' } | Select-Object -First 1
    if (-not $dlg) { $dlg = $win.FindFirst($Scope::Children, (New-Object Windows.Automation.PropertyCondition ($AE::NameProperty, 'Books to survey'))) }
}
if (-not $dlg) { throw 'book chooser did not open' }
$nt = $dlg.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::NameProperty, 'New Testament')))
[SgWin]::PressButton([IntPtr]$nt.Current.NativeWindowHandle)
Start-Sleep -Milliseconds 500
Shot 'books.png'
$ok = $dlg.FindFirst($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition ($AE::NameProperty, 'OK')))
[SgWin]::PressButton([IntPtr]$ok.Current.NativeWindowHandle)
$ntStatus = $null
for ($i = 0; $i -lt 300 -and -not ($ntStatus -match '^27 of \d+ books read'); $i++) { Start-Sleep -Milliseconds 200; $ntStatus = Status }
if (-not ($ntStatus -match '^27 of \d+ books read')) { throw "the NT survey did not finish: $ntStatus" }
"STATUS NT $ntStatus"
$bb = BooksButton
if ($bb.Current.Name -notmatch '^Books: 27 of ') { throw "books button says $($bb.Current.Name)" }
"BOOKS AFTER $($bb.Current.Name)"
Shot 'nt.png'
[xml]$st = Get-Content (Join-Path $copy 'local\StyleGuide\settings.xml') -Encoding UTF8
$excluded = @($st.StyleGuideSettings.ExcludedBooks -split ' ' | Where-Object { $_ })
if ($excluded -notcontains 'GEN' -or $excluded -contains 'MAT') { throw "settings.xml is wrong: $($st.OuterXml)" }
"EXCLUDED $($excluded.Count) books"

Press 'Close'
if (-not $proc.WaitForExit(10000)) { $proc.Kill(); throw 'window did not close' }
$proc.StandardOutput.ReadToEnd()

# Opened again, the window keeps the choice.
$proc = [Diagnostics.Process]::Start($psi)
$byProcess = New-Object Windows.Automation.PropertyCondition ($AE::ProcessIdProperty, $proc.Id)
$win = $null
for ($i = 0; $i -lt 100 -and -not $win; $i++) { Start-Sleep -Milliseconds 200; $win = $root.FindFirst($Scope::Children, $byProcess) }
$again = $null
for ($i = 0; $i -lt 300 -and -not ($again -match '^27 of \d+ books read'); $i++) { Start-Sleep -Milliseconds 200; $again = Status }
if (-not ($again -match '^27 of \d+ books read')) { throw "the choice was not kept: $again" }
"REOPENED $again"

# The lock is kept; unlocking asks first.
[void](Control 'Unlock module...')
$combo = @($win.FindAll($Scope::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ClassName -match '\.COMBOBOX\.' }) | Select-Object -First 1
$shown = $combo.Current.Name
try { $shown = $combo.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value } catch { }
if ($shown -notmatch '\(locked\)') { throw "module box does not say locked: $shown" }
"STILL LOCKED $shown"
Press 'Unlock module...'
$box = WaitWindow 'Style Guide'
"UNLOCK QUESTION $(BoxText $box)"
[SgWin]::Command([IntPtr]$box.Current.NativeWindowHandle, 6)   # Yes
WaitGone $box
Start-Sleep -Milliseconds 800
if ((AnswersXml).Answers.locked) { throw 'still locked after Unlock' }
[void](Control 'Lock module')
'UNLOCKED' 
Press 'Close'
if (-not $proc.WaitForExit(10000)) { $proc.Kill(); throw 'window did not close' }
'OK'
}
finally {
    # Never leave the test window open (a failed step would otherwise keep the run waiting).
    if (-not $proc.HasExited) { $proc.Kill() }
}
