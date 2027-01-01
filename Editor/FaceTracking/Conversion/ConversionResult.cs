using System.Collections.Generic;
using System.Linq;
using System.Text;
using Inso.AvatarCommon;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>What the analysis found, before anything is built.</summary>
    internal sealed class ConversionResult
    {
        public const string NotOnAvatarTitle = "Not on this avatar (normal for template animators)";
        public const string LeftOutTitle = "Left out of the build";

        public readonly List<ShapeMapping> Mappings = new();
        public readonly List<SkinnedMeshRenderer> Meshes = new();
        public readonly List<string> Warnings = new();

        /// <summary>
        /// Shapes the old animator moves that the avatar doesn't have.
        /// Normal for animators made from a template.
        /// </summary>
        public readonly List<string> NotOnAvatar = new();

        /// <summary>
        /// What native expressions can't do, e.g. shapes with a menu toggle.
        /// Those branches of the old animator stay.
        /// </summary>
        public readonly Dictionary<Object, HashSet<AnimatorOutput>> Unconverted = new();

        /// <summary>Shapes that an old animator keeps at 0 on purpose, e.g. because it uses another one.</summary>
        public readonly HashSet<string> KeptStill = new();

        /// <summary>How many different tracking inputs the old animators use.</summary>
        public int SourceCount;

        /// <summary>Whether an old animator turned the eye bones.</summary>
        public bool HasEyeRotation;

        public ModPlan Mods;
        public readonly RemovalSteps Removal = new();

        /// <summary>Everything as text, for the console and the Copy report button.</summary>
        public string Report()
        {
            var text = new StringBuilder();

            WriteMappings(text);
            WriteMods(text);

            if (Removal.Notes.Count > 0)
            {
                text.AppendLine($"\n{LeftOutTitle}:\n\t{string.Join("\n\t", Removal.Notes)}");
            }

            WriteList(text, "Needs a look", Warnings);
            WriteList(text, NotOnAvatarTitle, NotOnAvatar);

            return text.ToString();
        }

        private void WriteMappings(StringBuilder text)
        {
            var meshNames = string.Join(", ", Meshes.Select(mesh => mesh.name));

            text.AppendLine($"{Mappings.Count} mappings from {SourceCount} tracking inputs on {Meshes.Count} mesh(es): {meshNames}");

            foreach (var mapping in Mappings)
            {
                text.AppendLine($"{mapping.StateText}{mapping.Key} -> {mapping.Shape} x{mapping.Multiplier:0.##}  [{mapping.Source}] {mapping.Note}");
            }
        }

        private void WriteMods(StringBuilder text)
        {
            if (Mods.Mods.Count == 0) return;

            text.AppendLine("\nMods kept working:");

            foreach (var mod in Mods.Mods)
            {
                text.AppendLine("\t" + mod);
            }

            if (Mods.TriggerNotes.Count > 0)
            {
                text.AppendLine("\tEasier triggers:\n\t\t" + string.Join("\n\t\t", Mods.TriggerNotes));
            }

            foreach (var parameter in Mods.Switches.Concat(Mods.Forwards))
            {
                text.AppendLine($"\t\t{parameter.Key} = {parameter.Value}");
            }
        }

        private static void WriteList(StringBuilder text, string title, List<string> lines)
        {
            if (lines.Count == 0) return;

            text.AppendLine($"\n{title}:");

            foreach (var line in lines)
            {
                text.AppendLine(line);
            }
        }
    }
}
