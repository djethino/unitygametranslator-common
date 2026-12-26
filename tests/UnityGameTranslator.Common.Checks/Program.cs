using System;
using System.Collections.Generic;
using UnityGameTranslator.Checks.Shared;
using UnityGameTranslator.Common;

namespace UnityGameTranslator.Common.Checks
{
    /// <summary>
    /// Runs the shared rules against the answers they are supposed to give.
    ///
    /// This library exists so that two programs cannot disagree. That guarantee is worth exactly
    /// as much as the rules being right in the first place — and the version comparison shipped
    /// wrong for a long time in both copies, in a way nobody could see: a "-beta" suffix sorted
    /// correctly while a "-beta.1" sorted backwards, and the release process happens to use the
    /// second form. Whoever installed a beta was told, forever, that they were up to date.
    ///
    /// So each rule that moves in here brings its cases with it. Run with `dotnet run` from this
    /// folder; the exit code is what a script should read.
    ///
    /// ⚠ The cases are moving OUT of C# and into corpus/rules/*.json (2026-09-08), so that a
    /// second implementation in another language can be held to the same answers. This program
    /// is the C# executor of that corpus (see Corpus/) for the rules already transcribed, and
    /// still carries the others' cases in *Checks.cs until they move.
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main(string[] args)
        {
            // `dotnet run -- unicode-list`: the runtime-Unicode calls still in the library, in the baseline's own format.
            if (args.Length >= 1 && args[0] == "unicode-list")
            {
                string? root = CommonRoot();
                if (root == null) return 2;
                // Written to a file when one is named: a build's warnings share the console's output.
                string listing = UnityGameTranslator.Checks.Shared.RuntimeUnicode.Format(UnityGameTranslator.Checks.Shared.RuntimeUnicode.Inventory(System.IO.Path.Combine(root, "src", "UnityGameTranslator.Common")),
                    "common/src", NoRuntimeUnicode.Regenerate, NoRuntimeUnicode.Exceptions);
                if (args.Length >= 2) System.IO.File.WriteAllText(args[1], listing, new System.Text.UTF8Encoding(false));
                else Console.Out.Write(listing);
                return 0;
            }

            // The child of AnswersCultureChecks: the culture is set before the library is touched.
            if (args.Length == 2 && args[0] == AnswersCultureChecks.Verb)
                return AnswersCultureChecks.RunUnder(args[1]);

            // `dotnet run -- silent-list [file]`: where the silent catches of this library are.
            if (args.Length >= 1 && args[0] == "silent-list")
                return SilentCatches.List(LibrarySources(), CommonRoot()!, args.Length >= 2 ? args[1] : null);

            // ⚠ The corpus prints its own headings, so it is guarded here rather than by
            // Section() below — same reason, same wording: a throw must not end the run silently.
            try
            {
                Corpus.CorpusRunner.Run(Check);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine($"  FAIL  {"the corpus stopped here",-52}  "
                                  + $"{ex.GetType().Name}: {ex.Message} — every case below it went UNRUN");
            }
            StoredSecrets();
            WhatSitsBesideATranslation();
            EditingSides();
            HasItBeenPublished();
            WhatOneButtonDoes();
            WhoMayRate();
            WhereSomebodyStands();
            HowMuchStripFits();
            BrowserSessions();
            LanguageLookup();
            HotkeySpelling();
            QualityMeasures();
            PromptWording();
            EndpointAddresses();
            WhyItNeverArrived();
            ProviderNegotiation();
            ProductColours();
            NothingSwallowed();
            Section("Texts declared ASCII", AsciiChecks.Run);
            Section("White space, by the table", SpacesChecks.Run);
            Section("Names, by their capitals", NamesChecks.Run);
            Section("Names, the table a port reads", check => NamesChecks.Data(check, CommonRoot()));
            Section("What changing a term announces", TermChangesChecks.Run);
            Section("No runtime Unicode (a ratchet to zero)", check => NoRuntimeUnicode.Run(check, CommonRoot()));

            Console.WriteLine();
            if (_failures == 0)
            {
                Console.WriteLine("All checks passed.");
                return 0;
            }

            Console.WriteLine($"{_failures} check(s) FAILED.");
            return 1;
        }

        /// <summary>The files a translation keeps beside itself, and the section two products read by name.</summary>
        private static void WhatSitsBesideATranslation()
        {
            Section("Translation files", TranslationFilesChecks.Run);
            Section("The settings sections a translation carries", SettingsSectionsChecks.Run);
            Section("Which keys of a translation file are metadata", check => TranslationFileKeysChecks.Run(check, CommonRoot()));
            Section("The format 2 of a translation file, against its spec", check => TranslationFileFormat2Checks.Run(check, CommonRoot()));
            Section("Template identifiers", TemplateIdsChecks.Run);
            Section("First-letter case tables", check => CasingChecks.Run(check, CommonRoot()));
            Section("Finding links in a text", LinkFindingChecks.Run);
            Section("Where one term is written in a text", WrittenInChecks.Run);
            Section("What a port needs to know where a source cites a term", check => CitesBenchChecks.Run(check, CommonRoot()));
            Section("Sources with decorations and tags (invented, of the form of a real game)", check => CitesBenchChecks.Decorations(check, CommonRoot()));
            Section("The shape of a key", check => KeyShapeChecks.Run(check, CommonRoot()));
            Section("One Unicode version", check => UnicodeVersionChecks.Run(check, CommonRoot()));
            Section("Editing a text with links", LinkEditingChecks.Run);
        }

        /// <summary>Which copy an editor is about to change, and what is reachable from where.</summary>
        private static void EditingSides()
        {
            Section("Edit scope", EditScopeChecks.Run);
        }

        /// <summary>Whether a translation has ever left this machine.</summary>
        private static void HasItBeenPublished()
        {
            Section("Publication", PublicationChecks.Run);
        }

        /// <summary>What sending a file becomes, the word for it, and where the act is taken.</summary>
        private static void WhatOneButtonDoes()
        {
            // ⚠ The upload rules moved to corpus/rules/uploads.json on 2026-09-16, with the button
            // that composes them — one case set, held by every port.

            Section("The language of a translation", TranslationLanguagesChecks.Run);

            Section("Which game a publication names", GameCandidatesChecks.Run);

            Section("What a box of one line keeps of a paste", PastedTextChecks.Run);

            Section("The game confirmed here against the site's", GameChoicesChecks.Run);
        }

        /// <summary>Who may rate a translation, and why the arrows are sometimes absent.</summary>
        private static void WhoMayRate()
        {
            Section("Voting", VotingChecks.Run);
        }

        /// <summary>The durations and the words of a browser edit session.</summary>
        private static void BrowserSessions()
        {
            Section("Edit sessions", EditSessionsChecks.Run);
        }

        /// <summary>Which form of the scope strip fits beside a title.</summary>
        private static void HowMuchStripFits()
        {
            Section("Scope strip", ScopeStripChecks.Run);
        }

        /// <summary>The four independent questions a screen answers, and who may write.</summary>
        private static void WhereSomebodyStands()
        {
            Section("Standing", StandingChecks.Run);
        }

        /// <summary>The palette, against what the website actually renders.</summary>
        private static void ProductColours()
        {
            Section("Theme", ThemeChecks.Run);
        }

        /// <summary>What a provider will accept, learned by being refused.</summary>
        private static void ProviderNegotiation()
        {
            Section("Negotiation", NegotiationChecks.Run);
            Section("Translating one line", LineTranslationChecks.Run);
            Section("Retranslating a line, and the page's requests", LineTranslationChecks.RunRetranslation);
        }

        /// <summary>Why a request never arrived, in words that point at the right culprit.</summary>
        private static void WhyItNeverArrived()
        {
            Section("Connectivity", ConnectivityChecks.Run);
            Section("Adult marks", AdultMarksChecks.Run);
        }

        /// <summary>Where a request really goes, from whatever address somebody pasted.</summary>
        private static void EndpointAddresses()
        {
            Section("Endpoints", EndpointsChecks.Run);
        }

        /// <summary>What a model is actually told, and how a text is sorted before being asked for.</summary>
        private static void PromptWording()
        {
            Section("Prompts", PromptsChecks.Run);
            Section("Cleaning an answer, under any culture", AnswersCultureChecks.Run);
        }

        /// <summary>What a player is told about a file, checked against the website's rules.</summary>
        private static void QualityMeasures()
        {
            Section("Quality measures", QualityChecks.Run);
        }

        /// <summary>How a keyboard shortcut is spelled — silent when wrong, hence the cases.</summary>
        private static void HotkeySpelling()
        {
            Section("Hotkeys", HotkeysChecks.Run);
        }

        /// <summary>Codes, names, and the two inventories that must not be collapsed.</summary>
        private static void LanguageLookup()
        {
            Section("Languages", LanguagesChecks.Run);

            Section("Strict source, by script", WritingChecks.Run);

            Section("Flags", FlagChecks.Run);

            Section("Origins", OriginsChecks.Run);

            Section("Composition", CompositionChecks.Run);

            Section("Contributions", ContributionsChecks.Run);

            Section("People", PeopleChecks.Run);

            Section("Backups", BackupsChecks.Run);

            Section("Asset packs", AssetPacksChecks.Run);

            Section("System font names", SystemFontNamesChecks.Run);

            Section("Which font a reference means", FontReferencesChecks.Run);

            Section("Reading a pack", AssetPackReaderChecks.Run);

            Section("Reading a game's fonts from its data files", UnityFilesChecks.Run);

            Section("Writing a pack", AssetPackWriterChecks.Run);

            Section("Planning what a pack does", AssetPlannerChecks.Run);

            Section("Mod interface", ModUiChecks.Run);

            Section("Game names", GameNamesChecks.Run);

            Section("The give at the end of a scroll", EdgeGiveChecks.Run);

            Section("How a dropdown fits", DropdownFitChecks.Run);

            Section("What a list asks of its surface", ListRoomChecks.Run);

            Section("Text systems a game shows", TextSystemsChecks.Run);

            Section("Freeing or keeping a model on a local server", ModelMemoryChecks.Run);
            Section("The models of a chosen setup", SetupModelsChecks.Run);
        }

        /// <summary>
        /// No catch of this library swallows a failure without a word. The counter is
        /// tests/Shared/SilentCatches.cs, linked by the mod's and the Manager's checks as well.
        /// </summary>
        private static void NothingSwallowed()
        {
            Section("Silent catches", check =>
            {
                SilentCatches.SelfCheck(check);
                string? root = CommonRoot();
                check(root != null, "the library's sources are found", "this check reads them; without them it proves nothing");
                if (root == null) return;
                SilentCatches.NoneUnder(check, "no silent catch in the library", LibrarySources(), root);
            });
        }

        private static string? CommonRoot() => SilentCatches.FolderHolding("src/UnityGameTranslator.Common");

        private static string[] LibrarySources()
        {
            string? root = CommonRoot();
            return root == null ? Array.Empty<string>() : new[] { System.IO.Path.Combine(root, "src") };
        }

        /// <summary>The stored-secret format, checked against its own specification.</summary>
        private static void StoredSecrets()
        {
            Section("Stored secrets", SecretsChecks.Run);
        }

        private static void Check(bool passed, string what, string why)
        {
            if (!passed) _failures++;
            Console.WriteLine($"  {(passed ? "ok  " : "FAIL")}  {what,-52}  {why}");
        }

        /// <summary>
        /// Print a section heading and run its cases.
        ///
        /// 🔴 **The catch is not defensive, it is the alarm working.** A case that throws ends the
        /// method it is in, so every case after it goes UNRUN — and the output looks merely
        /// shorter, which is indistinguishable from a section that was always that long. That cost
        /// a wrong conclusion twice on 2026-09-08, in the mod's suite: deliberately broken rules
        /// showed one red, which reads exactly like cases that prove nothing. They had never run.
        ///
        /// ⚠ So the throw is reported as a FAILED case, named, with what is lost said out loud.
        /// Nothing is swallowed and the exit code still turns non-zero — see
        /// analyse/pieges-projet.md §9. Same guard as tests/UnityGameTranslator.Core.Checks.
        /// </summary>
        private static void Section(string title, Action<Action<bool, string, string>> run)
        {
            Console.WriteLine();
            Console.WriteLine(title);
            Console.WriteLine(new string('-', title.Length));

            try
            {
                run(Check);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine($"  FAIL  {"the section stopped here",-52}  "
                                  + $"{ex.GetType().Name}: {ex.Message} — every case below it went UNRUN");
            }
        }
    }
}
