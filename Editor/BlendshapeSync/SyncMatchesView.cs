using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.runtime;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// Lists what will be synced, and keeps it up to date while the inspector is open.
    /// </summary>
    internal sealed class SyncMatchesView : VisualElement
    {
        private const long RefreshMilliseconds = 1000;

        // Unity remembers with it whether the foldout was open
        private const string DebugViewKey = "sync-matches-debug-view";

        private readonly AutomaticBlendshapeSync AutomaticSync;
        private readonly MessageList Messages = new();
        private readonly VisualElement DebugContainer = new();

        private List<SkinnedMeshRenderer> ShownSources = new();
        private List<BlendshapeMatch> ShownMatches = new();

        public SyncMatchesView(AutomaticBlendshapeSync automaticSync)
        {
            AutomaticSync = automaticSync;
            Add(Messages);
            Add(DebugContainer);

            Refresh();
            schedule.Execute(Refresh).Every(RefreshMilliseconds);
        }

        private void Refresh()
        {
            // The component was deleted while its inspector is still open
            if (AutomaticSync == null) return;

            var avatar = RuntimeUtil.FindAvatarInParents(AutomaticSync.transform);
            var sources = AutomaticSync.FindSourceMeshes();
            var matches = avatar == null ? new List<BlendshapeMatch>() : FindOwnMatches(avatar.gameObject, sources);

            Messages.Show(CreateMessages(avatar, sources, matches));

            var isUpToDate = sources.SequenceEqual(ShownSources) && matches.SequenceEqual(ShownMatches);

            // Drawing it again would close the foldouts
            if (isUpToDate) return;

            ShownSources = sources;
            ShownMatches = matches;
            DrawDebugView();
        }

        private static List<BlendshapeMatch> FindOwnMatches(GameObject avatar, List<SkinnedMeshRenderer> sources)
        {
            return BlendshapeMatcher.FindAll(avatar)
                .Where(match => sources.Contains(match.Source))
                .ToList();
        }

        private List<InspectorMessage> CreateMessages(
            Transform avatar, List<SkinnedMeshRenderer> sources, List<BlendshapeMatch> matches)
        {
            var messages = new List<InspectorMessage> { new(CreateSummary(avatar, sources, matches)) };

            // Without an avatar no path can be found, and the summary already says it
            if (avatar == null) return messages;

            foreach (var path in AutomaticSync.FindMissingPaths())
            {
                messages.Add(new InspectorMessage($"There is no mesh at '{path}' on this avatar, so it is skipped.", MessageLevel.Warning));
            }

            return messages;
        }

        private static string CreateSummary(
            Transform avatar, List<SkinnedMeshRenderer> sources, List<BlendshapeMatch> matches)
        {
            if (avatar == null) return "Put this on an object inside an avatar.";

            if (sources.Count == 0) return "Add the mesh to copy from, usually the body.";
            if (matches.Count == 0) return "No other mesh has a free blendshape with the same name.";

            var meshCount = matches.Select(match => match.Target).Distinct().Count();

            return $"Synced blendshapes: {matches.Count}, on {meshCount} meshes. The ones you synced by hand are left alone.";
        }

        private void DrawDebugView()
        {
            DebugContainer.Clear();

            if (ShownSources.Count == 0) return;

            var debugView = new Foldout { text = "Debug: mappings found", value = false, viewDataKey = DebugViewKey };

            foreach (var source in ShownSources)
            {
                var matchesOfSource = ShownMatches.Where(match => match.Source == source).ToList();

                debugView.Add(CreateSourceView(source, matchesOfSource));
            }

            DebugContainer.Add(debugView);
        }

        private static VisualElement CreateSourceView(SkinnedMeshRenderer source, List<BlendshapeMatch> matches)
        {
            var foldout = CreateMeshFoldout(source, matches.Count);

            if (matches.Count == 0)
            {
                foldout.Add(new Label("Nothing follows this mesh."));
            }

            foreach (var matchesOfTarget in matches.GroupBy(match => match.Target))
            {
                foldout.Add(CreateTargetView(matchesOfTarget.Key, matchesOfTarget.ToList()));
            }

            return foldout;
        }

        private static VisualElement CreateTargetView(SkinnedMeshRenderer target, List<BlendshapeMatch> matches)
        {
            var foldout = CreateMeshFoldout(target, matches.Count);

            foreach (var match in matches)
            {
                foldout.Add(new Label(match.ShapeName));
            }

            return foldout;
        }

        private static Foldout CreateMeshFoldout(SkinnedMeshRenderer mesh, int matchCount)
        {
            var foldout = new Foldout { text = $"{mesh.name} ({matchCount})", value = false };
            var meshField = new ObjectField { objectType = typeof(SkinnedMeshRenderer), value = mesh };

            // Only there to find the mesh by clicking on it, which also works while it is disabled
            meshField.SetEnabled(false);
            foldout.Add(meshField);

            return foldout;
        }
    }
}
