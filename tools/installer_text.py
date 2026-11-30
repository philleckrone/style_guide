# -*- coding: utf-8 -*-
"""Install_Style_Guides.exe: the texts that Style_Guide\\tools\\make_installer.py puts into it and
into its change log (Install_Style_Guides_ChangeLog.txt, _sp, _fr).

Style Guide was taken out of Install_Phils_tools.exe on 2026-11-30 (installer 3.1) and has its own
installer since. Every version bump of Style Guide (Strings.ToolVersion) or of the installer
(Installer\\PhilsToolsInstaller\\Strings.cs, StyleGuideToolVersion) needs an entry here, newest
first: make_installer.py stops otherwise.

When Style Guide goes back into Install_Phils_tools.exe: PLUGIN goes into
tools\\plugin_installer\\plugin_list_text.py, PLUGIN_ENTRIES into changelog_text.py (key
"StyleGuide"), TOOL into make_installers.TOOLS, and make_plugin_list.VERSION_SOURCES gets
"StyleGuide": ("Style_Guide\\\\StyleGuidePlugin\\\\Strings.cs", TOOL_VERSION)."""


def E(version, date, en, es, fr):
    """One version: its number, its date (YYYY-MM-DD, or None when not recorded) and the
    changes in each language (lists of the same length)."""
    assert len(en) == len(es) == len(fr), version
    return (version, date, {"en": en, "es": es, "fr": fr})


# The plugin as the installer shows it: make_installers.TOOLS form (folder, name, plugin folder,
# plugin file, exe) and the name, Tools-menu item and description in each language.
TOOL = ("Style_Guide\\plugin", "Style Guide", "StyleGuide", "StyleGuidePlugin.ptxplg", "")
KEY = "StyleGuide"
PLUGIN = \
    ("StyleGuide", {
        "en": (u"Style Guide", u"Style Guide...",
               u"Fills in Biblica's style-guide modules (Punctuation, Footnotes, Headings, Poetry, "
               u"Quotations and more) with suggested answers drawn from the project's text, which the "
               u"team reviews and exports to Word, or imports from a module already filled in. Modules can be "
               u"locked, and a newer Biblica version of a module can be loaded. Answers are saved only on your computer. English only for now."),
        "es": (u"Style Guide (Guía de estilo)", u"Style Guide...",
               u"Rellena los módulos de la guía de estilo de Biblica (puntuación, notas al pie, "
               u"títulos, poesía, citas y otros) con respuestas sugeridas a partir del texto del "
               u"proyecto, que el equipo revisa y exporta a Word, o importa de un módulo ya llenado. Los "
               u"módulos se pueden bloquear y se puede cargar una versión más nueva de un módulo de Biblica. Las respuestas se guardan solo en su computadora. Por ahora solo está en inglés."),
        "fr": (u"Style Guide (Guide de style)", u"Style Guide...",
               u"Remplit les modules du guide de style de Biblica (ponctuation, notes de bas de page, "
               u"titres, poésie, citations et autres) avec des réponses suggérées à partir du texte du "
               u"projet, que l'équipe vérifie et exporte vers Word, ou importe d'un module déjà rempli. Les "
               u"modules peuvent être verrouillés, et une version plus récente d'un module de Biblica peut être chargée. Les réponses sont enregistrées "
               u"uniquement sur votre ordinateur. Pour l'instant en anglais seulement."),
    })

LABELS = {
    "en": {
        "title": u"Install Style Guide - Change log",
        "generated": u"Generated",
        "intro": u"What changed in Install_Style_Guides.exe and in the Style Guide plugin it installs, "
                 u"newest first. Versions with no recorded changes are left out.",
        "installer": u"INSTALLER (Install_Style_Guides.exe)",
        "plugins": u"PLUGIN (the version the installer carries is in brackets)",
        "nodate": u"date not recorded",
    },
    "es": {
        "title": u"Instalar Style Guide - Registro de cambios",
        "generated": u"Generado el",
        "intro": u"Lo que cambió en Install_Style_Guides.exe y en el complemento Style Guide que instala, "
                 u"de lo más reciente a lo más antiguo. Se omiten las versiones sin cambios anotados.",
        "installer": u"INSTALADOR (Install_Style_Guides.exe)",
        "plugins": u"COMPLEMENTO (entre corchetes, la versión que trae el instalador)",
        "nodate": u"fecha no anotada",
    },
    "fr": {
        "title": u"Installer Style Guide - Journal des modifications",
        "generated": u"Généré le",
        "intro": u"Ce qui a changé dans Install_Style_Guides.exe et dans le module Style Guide qu'il installe, "
                 u"du plus récent au plus ancien. Les versions sans modifications notées sont omises.",
        "installer": u"PROGRAMME D'INSTALLATION (Install_Style_Guides.exe)",
        "plugins": u"MODULE (entre crochets, la version fournie par le programme d'installation)",
        "nodate": u"date non notée",
    },
}

INSTALLER = [
    E("1.0", "2026-11-30",
      [u"First version: installs Style Guide by itself (it is no longer in Install_Phils_tools.exe)."],
      [u"Primera versión: instala Style Guide por sí solo (ya no está en Install_Phils_tools.exe)."],
      [u"Première version : installe Style Guide seul (il n'est plus dans Install_Phils_tools.exe)."]),
]

PLUGIN_ENTRIES = [
    E("1.20", "2026-11-30",
      [u"The user guide explains how to install Style Guide with Install_Style_Guides.exe."],
      [u"La guía del usuario explica cómo instalar Style Guide con Install_Style_Guides.exe."],
      [u"Le guide de l'utilisateur explique comment installer Style Guide avec Install_Style_Guides.exe."]),
        E("1.19", "2026-11-30",
          [u"Import from Word: a document whose team added its own answer column after the yellow one asks which column to import; "
           u"a title without the Heading 1 style is recognised; rows reworded in another version are matched by similar wording and listed to check.",
           u"The window shows which version of Biblica's module the project uses; \"Module version...\" loads a newer Biblica form for this project only, "
           u"keeping the answers of the questions that match, or goes back to the built-in version."],
          [u"Import from Word: si el equipo agregó su propia columna de respuestas después de la amarilla, pregunta cuál columna importar; "
           u"reconoce un título sin el estilo Título 1; las filas redactadas de otra manera en otra versión se emparejan por palabras parecidas y se listan para revisarlas.",
           u"La ventana muestra qué versión del módulo de Biblica usa el proyecto; \"Module version...\" carga un formulario más nuevo de Biblica solo para este proyecto, "
           u"conservando las respuestas de las preguntas que coinciden, o vuelve a la versión incluida."],
          [u"Import from Word : si l'équipe a ajouté sa propre colonne de réponses après la jaune, demande quelle colonne importer ; "
           u"un titre sans le style Titre 1 est reconnu ; les lignes reformulées dans une autre version sont associées par des mots semblables et listées pour vérification.",
           u"La fenêtre indique quelle version du module de Biblica le projet utilise ; « Module version... » charge un formulaire plus récent de Biblica pour ce projet seulement, "
           u"en gardant les réponses des questions qui correspondent, ou revient à la version intégrée."]),
        E("1.18", "2026-11-25",
          [u"Import from Word: the answer of the question on screen is now imported too "
           u"(1.17 kept the old text of that one question)."],
          [u"Import from Word: ahora también se importa la respuesta de la pregunta que se ve "
           u"(la 1.17 conservaba el texto anterior de esa pregunta)."],
          [u"Import from Word : la réponse de la question affichée est maintenant importée aussi "
           u"(la 1.17 gardait l'ancien texte de cette question)."]),
        E("1.17", "2026-11-25",
          [u"\"Import from Word...\": brings in the answers of a module the team already filled in "
           u"(this version or an older one); it asks before replacing reviewed answers.",
           u"\"Edit topic...\": reword a topic for the project; the wording goes into the exported document.",
           u"\"Lock module\": makes a module's answers read-only until it is unlocked.",
           u"\"User guide\" button (or F1) shows the guide inside the tool."],
          [u"\"Import from Word...\": trae las respuestas de un módulo que el equipo ya llenó "
           u"(de esta versión o de una anterior); pregunta antes de reemplazar respuestas revisadas.",
           u"\"Edit topic...\": cambiar la redacción de un tema para el proyecto; va al documento exportado.",
           u"\"Lock module\": deja las respuestas de un módulo en solo lectura hasta desbloquearlo.",
           u"Botón \"User guide\" (o F1): muestra la guía dentro de la herramienta."],
          [u"« Import from Word... » : reprend les réponses d'un module déjà rempli par l'équipe "
           u"(de cette version ou d'une plus ancienne) ; demande avant de remplacer des réponses vérifiées.",
           u"« Edit topic... » : reformuler un sujet pour le projet ; la formulation va dans le document exporté.",
           u"« Lock module » : met les réponses d'un module en lecture seule jusqu'à son déverrouillage.",
           u"Bouton « User guide » (ou F1) : affiche le guide dans l'outil."]),
        E("1.16", None,
          [u"\"Books: n of m...\" button: choose which books are surveyed (for example only the NT)."],
          [u"Botón \"Libros: n de m...\": elegir qué libros se examinan (por ejemplo solo el NT)."],
          [u"Bouton « Livres : n sur m... » : choisir les livres étudiés (par exemple le NT seulement)."]),
        E("1.15", None,
          [u"Greek key terms are matched correctly with their renderings."],
          [u"Los términos clave griegos se emparejan bien con sus traducciones."],
          [u"Les termes clés grecs sont bien associés à leurs rendus."]),
        E("1.14", None,
          [u"Names given only by gender are shown with their NIV name, e.g. \"Absalom (M)\"."],
          [u"Los nombres dados solo por género se muestran con su nombre en la NIV, p. ej. \"Absalom (M)\"."],
          [u"Les noms donnés seulement par le genre sont affichés avec leur nom NIV, par ex. « Absalom (M) »."]),
        E("1.13", None,
          [u"Three draft modules: Letters-Proclamations, Markup and Layout, Translation "
           u"Considerations (using the project's Biblical Terms renderings)."],
          [u"Tres módulos en borrador: Cartas-Proclamaciones, Marcado y diagramación, "
           u"Consideraciones de traducción (con las traducciones de Términos bíblicos del proyecto)."],
          [u"Trois modules provisoires : Lettres-Proclamations, Balisage et mise en page, "
           u"Considérations de traduction (avec les rendus des Termes bibliques du projet)."]),
        E("1.12", None,
          [u"Each module's survey runs only when the module is first shown; the window font is larger."],
          [u"El estudio de cada módulo se hace solo cuando se muestra el módulo; la letra de la "
           u"ventana es más grande."],
          [u"L'étude de chaque module ne se fait qu'à son premier affichage ; la police de la "
           u"fenêtre est plus grande."]),
        E("1.11", None,
          [u"New module: Syntax, Grammar, Spelling."],
          [u"Nuevo módulo: Sintaxis, gramática, ortografía."],
          [u"Nouveau module : Syntaxe, grammaire, orthographe."]),
        E("1.10", None,
          [u"New module: Quotations."],
          [u"Nuevo módulo: Citas."],
          [u"Nouveau module : Citations."]),
        E("1.9", "2026-11-03",
          [u"New module: Poetry."],
          [u"Nuevo módulo: Poesía."],
          [u"Nouveau module : Poésie."]),
        E("1.8", "2026-11-02",
          [u"New module: Numbers, Weights, Measures, Time."],
          [u"Nuevo módulo: Números, pesos, medidas, tiempo."],
          [u"Nouveau module : Nombres, poids, mesures, temps."]),
        E("1.7", "2026-11-02",
          [u"New module: Lists."],
          [u"Nuevo módulo: Listas."],
          [u"Nouveau module : Listes."]),
        E("1.6", "2026-11-02",
          [u"The status line moved to the top bar."],
          [u"La línea de estado pasó a la barra superior."],
          [u"La ligne d'état est passée dans la barre du haut."]),
        E("1.5", "2026-11-02",
          [u"New module: Hyphenation (from hyphenatedWords.txt)."],
          [u"Nuevo módulo: División de palabras (de hyphenatedWords.txt)."],
          [u"Nouveau module : Césure (d'après hyphenatedWords.txt)."]),
        E("1.4", "2026-11-02",
          [u"New module: Headings."],
          [u"Nuevo módulo: Encabezados."],
          [u"Nouveau module : Intertitres."]),
        E("1.3", "2026-11-02",
          [u"Suggested answers have one sentence per line."],
          [u"Las respuestas sugeridas tienen una oración por línea."],
          [u"Les réponses suggérées ont une phrase par ligne."]),
        E("1.2", "2026-11-02",
          [u"New module: Footnotes."],
          [u"Nuevo módulo: Notas al pie."],
          [u"Nouveau module : Notes de bas de page."]),
        E("1.1", "2026-11-02",
          [u"\"Our project\" answer box moved above the findings."],
          [u"El cuadro de respuesta \"Nuestro proyecto\" pasó encima de los hallazgos."],
          [u"La zone de réponse « Notre projet » est passée au-dessus des constats."]),
        E("1.0", "2026-11-02",
          [u"First version: fills in Biblica's Punctuation style-guide module from the project's "
           u"text, and exports it as a Word file."],
          [u"Primera versión: llena el módulo de Puntuación de la guía de estilo de Biblica a "
           u"partir del texto del proyecto, y lo exporta como archivo de Word."],
          [u"Première version : remplit le module Ponctuation du guide de style de Biblica à partir "
           u"du texte du projet, et l'exporte en fichier Word."]),
]
