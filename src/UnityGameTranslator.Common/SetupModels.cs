using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace UnityGameTranslator.Common
{
    public enum ModelPresence
    {
        Here,
        /// <summary>A model of that name is there, made of other files than the tested one.</summary>
        OtherFiles,
        Missing,
        /// <summary>The server did not list its models.</summary>
        NotChecked,
    }

    /// <summary>One model of a published result, and what the person's own server has of it.</summary>
    public sealed class FoundModel
    {
        public FoundModel(string tested, string? weights, string name, ModelPresence presence)
        {
            Tested = tested;
            Weights = weights;
            Name = name;
            Presence = presence;
        }

        /// <summary>Its name on the server it was tested on.</summary>
        public string Tested { get; }

        /// <summary>The fingerprint of the tested weights, when the result carries one.</summary>
        public string? Weights { get; }

        /// <summary>What to ask the server for: its own name for the model, or the tested one when it is not there.</summary>
        public string Name { get; }

        public ModelPresence Presence { get; }

        public FoundModel With(ModelPresence presence) => new FoundModel(Tested, Weights, Name, presence);
    }

    /// <summary>Where a library says what a name holds, and the page a person reads about it.</summary>
    public sealed class LibraryPlace
    {
        public LibraryPlace(string manifest, string page)
        {
            Manifest = manifest;
            Page = page;
        }

        public string Manifest { get; }
        public string Page { get; }
    }

    /// <summary>
    /// « Compare models »: a setup chosen on UGT Website, put on the AI server of the person who chose it. UGT Mod and UGT
    /// Manager both do it, so which model it is, whether it is there and what is said of it are decided here.
    ///
    /// 🔴 A name is a label: the same weights go by several names, and one name may hold other weights tomorrow. The
    /// fingerprint decides whenever both sides say one.
    ///
    /// ⚠ No JSON and no request here, like the rest of the socle: the caller asks and reads.
    /// </summary>
    public static class SetupModels
    {
        public const string Compare = "Compare models";
        public const string Opening = "Opening UGT Website...";
        public const string Waiting = "Press Use on a result in your browser.";
        public const string Looking = "Looking for these models on the AI server...";
        public const string Expired = "No result was chosen within an hour.";
        public const string CouldNotWait = "UGT Website could not wait for a choice.";
        public const string Gone = "This result is no longer on UGT Website.";

        /// <summary>Why nothing is asked. <paramref name="product"/> is UGT Mod or UGT Manager.</summary>
        public static string Offline(string product) => product + " is offline. Turn on online mode to compare models.";

        /// <summary>What a program that cannot apply a setup whole says: a part of a setup is not what was tested.</summary>
        public static string NeedsNewer(string product) => "This result was made with a newer UGT Manager. Update " + product + " to use it.";

        /// <summary>Longest name a published result carries.</summary>
        private const int LongestName = 160;

        /// <summary>
        /// The name of a model as a result carries it. Some servers name a model by the file it was loaded from, account
        /// name included: the file is kept, its folders are not. « publisher/model » is a name, not a path.
        /// </summary>
        public static string PublishedName(string model)
        {
            var name = model.TrimSpaces();
            bool path = name.IndexOf('\\') >= 0 || name.StartsWith("/", StringComparison.Ordinal) || name.StartsWith("~", StringComparison.Ordinal)
                        || (name.Length > 2 && name[1] == ':' && name[2] == '/');
            if (path) name = name.Substring(name.LastIndexOfAny(new[] { '/', '\\' }) + 1);
            return name.Length <= LongestName ? name : name.Substring(0, LongestName);
        }

        /// <summary>Finds the models of a setup among those a server holds: by name, then by the fingerprint of the weights.</summary>
        /// <param name="setup">Name and fingerprint of each model, in the order of the result.</param>
        /// <param name="installed">Null when the server did not answer.</param>
        /// <param name="weightsOf">The fingerprint the server gives one of its models: empty when it knows none for that one, null when it is a server that says nothing of its models.</param>
        public static async Task<IReadOnlyList<FoundModel>> AmongAsync(IReadOnlyList<KeyValuePair<string, string?>> setup, IReadOnlyList<string>? installed,
                                                                       Func<string, Task<string?>> weightsOf)
        {
            if (installed == null) return setup.Select(m => new FoundModel(m.Key, m.Value, m.Key, ModelPresence.NotChecked)).ToList();

            var read = new Dictionary<string, string?>(StringComparer.Ordinal);
            async Task<string?> WeightsOf(string name)
            {
                if (!read.TryGetValue(name, out var known)) read[name] = known = await weightsOf(name).ConfigureAwait(false);
                return known;
            }

            var found = new List<FoundModel>();
            foreach (var model in setup)
            {
                string tested = model.Key;
                string? weights = string.IsNullOrEmpty(model.Value) ? null : model.Value;
                string? named = installed.FirstOrDefault(name => SameName(name, tested));
                if (named != null)
                {
                    string? here = weights == null ? null : await WeightsOf(named).ConfigureAwait(false);
                    if (string.IsNullOrEmpty(here) || here == weights)
                    {
                        found.Add(new FoundModel(tested, weights, named, ModelPresence.Here));
                        continue;
                    }
                }

                string? same = null;
                if (weights != null)
                    foreach (var name in installed)
                    {
                        // a server that says nothing of one of its models says nothing of the others
                        var here = await WeightsOf(name).ConfigureAwait(false);
                        if (here == null) break;
                        if (here == weights) { same = name; break; }
                    }
                found.Add(same != null ? new FoundModel(tested, weights, same, ModelPresence.Here)
                          : named != null ? new FoundModel(tested, weights, named, ModelPresence.OtherFiles)
                          : new FoundModel(tested, weights, tested, ModelPresence.Missing));
            }
            return found;
        }

        /// <summary>One name for both, « latest » being no other name.</summary>
        public static bool SameName(string installed, string tested) =>
            Ascii.EqualsIgnoreCase(Full(PublishedName(installed)), Full(tested));

        private static string Full(string name) =>
            Ascii.EndsWithIgnoreCase(name, ":latest") ? name.Substring(0, name.Length - ":latest".Length) : name;

        /// <summary>
        /// The fingerprint of a model in the Modelfile Ollama gives of it (<c>/api/show</c>), or null. The FIRST « FROM » is
        /// the weights; a second one is the part that reads images. The path itself holds the person's account name: only the
        /// fingerprint is kept.
        /// </summary>
        public static string? WeightsIn(string? modelfile)
        {
            var from = FirstFrom.Match(modelfile ?? "");
            return from.Success ? from.Groups[1].Value : null;
        }

        private static readonly Regex FirstFrom = new Regex(@"\A(?:(?!FROM )[^\n]*\n)*FROM [^\n]*sha256[-:]([0-9a-f]{64})", RegexOptions.CultureInvariant);

        /// <summary>The layer of a library's manifest that is the weights: its digest is their fingerprint, after <see cref="DigestPrefix"/>.</summary>
        public const string WeightsLayer = "application/vnd.ollama.image.model";
        public const string DigestPrefix = "sha256:";

        /// <summary>
        /// Where the library says what a name holds: Ollama's own, or Hugging Face for the names that say so. Null for any other
        /// place: a name comes from a published result, and must never choose where a program connects.
        /// </summary>
        public static LibraryPlace? PlaceOf(string name)
        {
            var m = Named.Match(name ?? "");
            if (!m.Success) return null;
            var parts = m.Groups["path"].Value.Split('/');
            var tag = m.Groups["tag"].Success ? m.Groups["tag"].Value : "latest";
            switch (parts.Length)
            {
                case 1:
                    return new LibraryPlace($"https://registry.ollama.ai/v2/library/{parts[0]}/manifests/{tag}", $"https://ollama.com/library/{parts[0]}:{tag}");
                case 2:
                    return new LibraryPlace($"https://registry.ollama.ai/v2/{parts[0]}/{parts[1]}/manifests/{tag}", $"https://ollama.com/{parts[0]}/{parts[1]}:{tag}");
                default:
                    return parts[0] == "hf.co" || parts[0] == "huggingface.co"
                        ? new LibraryPlace($"https://hf.co/v2/{parts[1]}/{parts[2]}/manifests/{tag}", $"https://huggingface.co/{parts[1]}/{parts[2]}")
                        : null;
            }
        }

        private static readonly Regex Named = new Regex(
            @"\A(?<path>[A-Za-z0-9][A-Za-z0-9._-]*(?:/[A-Za-z0-9][A-Za-z0-9._-]*){0,2})(?::(?<tag>[A-Za-z0-9_][A-Za-z0-9._-]*))?\z", RegexOptions.CultureInvariant);

        /// <summary>The command that downloads a model into Ollama. Only for a name <see cref="PlaceOf"/> knows: nothing in it a terminal would read as more than a name.</summary>
        public static string? PullCommand(string name) => PlaceOf(name) != null ? "ollama pull " + name : null;

        /// <summary>What is said once the screen is filled in.</summary>
        /// <param name="needsApply">The screen keeps nothing until its Apply is pressed.</param>
        public static string Filled(IReadOnlyList<FoundModel> found, bool needsApply = true)
        {
            string Names(ModelPresence presence) => string.Join(", ", found.Where(f => f.Presence == presence).Select(f => f.Tested));
            bool Any(ModelPresence presence) => found.Any(f => f.Presence == presence);

            var said = "Settings filled in from the result." + (needsApply ? " Press Apply to keep them." : "");
            if (Any(ModelPresence.NotChecked)) said += $" The AI server did not answer: check that it has {Names(ModelPresence.NotChecked)}.";
            if (Any(ModelPresence.Missing)) said += $" Not on this AI server: {Names(ModelPresence.Missing)}.";
            if (Any(ModelPresence.OtherFiles)) said += $" Same name, but not the version that was tested: {Names(ModelPresence.OtherFiles)}.";
            return said;
        }

        /// <summary>Every model is there, as it was tested.</summary>
        public static bool AllHere(IReadOnlyList<FoundModel> found) => found.All(f => f.Presence == ModelPresence.Here);
    }
}
