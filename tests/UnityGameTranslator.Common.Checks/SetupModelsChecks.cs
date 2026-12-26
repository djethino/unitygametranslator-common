using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace UnityGameTranslator.Common.Checks
{
    /// <summary>« Compare models »: the models of a chosen setup, looked for on the person's own AI server and in the libraries.</summary>
    internal static class SetupModelsChecks
    {
        public static void Run(Action<bool, string, string> check)
        {
            var asked = 0;
            FoundModel Look(string name, string? weights, Dictionary<string, string?>? installed)
            {
                asked = 0;
                return SetupModels.AmongAsync(new[] { new KeyValuePair<string, string?>(name, weights) }, installed?.Keys.ToList(), here =>
                {
                    asked++;
                    return Task.FromResult(installed![here]);
                }).GetAwaiter().GetResult()[0];
            }
            void Is(FoundModel got, ModelPresence presence, string name, string what) =>
                check(got.Presence == presence && got.Name == name, what, $"{got.Presence} {got.Name}");

            Is(Look("m:9b", "aa", new() { ["x"] = "cc", ["m:9b"] = "aa" }), ModelPresence.Here, "m:9b", "the same name and the same files");
            Is(Look("m", "aa", new() { ["m:latest"] = "aa" }), ModelPresence.Here, "m:latest", "« latest » is no other name");
            Is(Look("m:9b", null, new() { ["M:9b"] = "bb" }), ModelPresence.Here, "M:9b", "without a fingerprint the name is all there is");
            Is(Look("m.gguf", null, new() { ["/home/someone/m.gguf"] = null }), ModelPresence.Here, "/home/someone/m.gguf", "a model named by its file is found by the file");
            Is(Look("m:9b", "aa", new() { ["m:9b"] = "bb", ["mine"] = "aa" }), ModelPresence.Here, "mine", "the tested files win over the name");
            Is(Look("m:9b", "aa", new() { ["m:9b"] = "bb" }), ModelPresence.OtherFiles, "m:9b", "the same name with other files is said");
            Is(Look("m:9b", "aa", new() { ["x"] = "", ["y"] = "aa" }), ModelPresence.Here, "y", "a model with no fingerprint of its own does not stop the search");
            Is(Look("m:9b", "aa", new() { ["n"] = "bb" }), ModelPresence.Missing, "m:9b", "a model that is not there is said, under the name that was tested");
            Is(Look("m:9b", "aa", null), ModelPresence.NotChecked, "m:9b", "a server that did not answer is not a missing model");
            Is(Look("m:9b", "aa", Enumerable.Range(0, 300).ToDictionary(n => $"n{n}", _ => (string?)null)), ModelPresence.Missing, "m:9b", "a server that says nothing of its models");
            check(asked == 1, "is asked once, not once per model", $"{asked} requests");

            check(SetupModels.PublishedName(@"C:\Users\someone\m.gguf") == "m.gguf" && SetupModels.PublishedName("publisher/model:9b") == "publisher/model:9b",
                "a path loses its folders, a publisher stays", "a folder may hold an account name");

            var hash = new string('a', 64);
            check(SetupModels.WeightsIn($"# FROM the header\nFROM /home/someone/blobs/sha256-{hash}\nFROM /blobs/sha256-{new string('b', 64)}\n") == hash
                  && SetupModels.WeightsIn("FROM name") == null && SetupModels.WeightsIn(null) == null,
                "the first FROM of a Modelfile is the weights", "the second one reads images");

            // one name of each library, then what a name must never do: choose another host, or climb out of the path
            check(SetupModels.PlaceOf("gemma4")?.Manifest == "https://registry.ollama.ai/v2/library/gemma4/manifests/latest"
                  && SetupModels.PlaceOf("me/model:9b")?.Manifest == "https://registry.ollama.ai/v2/me/model/manifests/9b"
                  && SetupModels.PlaceOf("hf.co/me/model:Q4_K_M")?.Manifest == "https://hf.co/v2/me/model/manifests/Q4_K_M",
                "each library is asked at its own address", "");
            foreach (var name in new[] { "", "evil.example/me/model", "../x", "a/../b", "a b", "a;b", "a:b:c", "https://x/y", "a/b/c/d", "$(x)", "a\n" })
                check(SetupModels.PlaceOf(name) == null && SetupModels.PullCommand(name) == null, $"« {name.Trim()} » is no library name", "a published name must never choose where a program connects, nor what a terminal runs");
            check(SetupModels.PullCommand("me/model:9b") == "ollama pull me/model:9b", "the command names the model", "");

            var some = new[] { new FoundModel("m", null, "m", ModelPresence.Here), new FoundModel("n", null, "n", ModelPresence.Missing) };
            check(SetupModels.Filled(some) == "Settings filled in from the result. Press Apply to keep them. Not on this AI server: n."
                  && SetupModels.Filled(some.Take(1).ToList(), needsApply: false) == "Settings filled in from the result.",
                "what is missing is named, what is there is not", SetupModels.Filled(some));
        }
    }
}
