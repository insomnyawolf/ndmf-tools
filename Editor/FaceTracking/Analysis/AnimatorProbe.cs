using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Simulates the blend trees of an animator, to find out what each tracking input moves.
    /// </summary>
    internal sealed class AnimatorProbe
    {
        // Parameters can depend on each other, so a pose is calculated again until it stops
        // changing, at most this often
        private const int MaxRounds = 6;

        // A calculated parameter that changes less than this has settled
        private const float SmallestChange = 0.0005f;

        private sealed class StateMotion
        {
            public SimulatedMotion Motion;
            /// <summary>Parameter that sets the time of the motion, or null.</summary>
            public string TimeParameter;
        }

        /// <summary>
        /// A parameter that carries a tracking input, whole or as one of its bits.
        /// </summary>
        private sealed class InputParameter
        {
            public string Name;
            public TrackingSource Source;
        }

        private readonly MotionReader Reader = new();
        private readonly List<StateMotion> States = new();

        private readonly Dictionary<string, float> StartValues = new();

        private readonly List<InputParameter> Inputs = new();
        private readonly List<InputParameter> Bits = new();
        private readonly List<InputParameter> Signs = new();

        // Parameters that the animator calculates itself, with the output that writes them
        private readonly Dictionary<string, int> Calculated = new();

        public AnimatorProbe(Object animator)
        {
            if (animator is AnimatorOverrideController overrides)
            {
                animator = overrides.runtimeAnimatorController;
            }

            var controller = animator as AnimatorController;

            if (controller != null)
            {
                ReadParameterList(controller);
                ReadStates(controller);
            }
            else if (animator is Motion motion)
            {
                States.Add(new StateMotion { Motion = Reader.Read(motion) });
            }

            foreach (var state in States)
            {
                CollectSources(state);
            }

            // They never react to tracking, so there is no need to simulate them
            States.RemoveAll(IsFixed);

            ReadParameters.UnionWith(UsedParameters);

            if (controller != null)
            {
                ReadParameters.UnionWith(ParameterReads.OutsideMotions(controller));
            }

            foreach (var parameter in UsedParameters)
            {
                SetStartValue(parameter);
                AddInput(parameter);
            }

            FindCalculatedParameters();
        }

        public List<AnimatorOutput> Outputs => Reader.Outputs;

        /// <summary>
        /// Outputs that some clip sets to anything but 0.
        /// Templates also animate shapes that they never move.
        /// </summary>
        public HashSet<int> Moving => Reader.Moving;

        /// <summary>Every parameter it declares or uses in a motion.</summary>
        public IEnumerable<string> Parameters => StartValues.Keys;

        /// <summary>
        /// Menu toggles that happen to share a name with a tracking input,
        /// such as an on/off "TongueOut".
        /// </summary>
        public readonly HashSet<string> Toggles = new();

        public readonly HashSet<string> UsedParameters = new();

        /// <summary>Parameters that its motions, transitions or state settings read.</summary>
        public readonly HashSet<string> ReadParameters = new();

        /// <summary>Tracking inputs that its motions use.</summary>
        public readonly HashSet<string> UsedSources = new();

        /// <summary>Tracking inputs met on the way to each output, outermost first.</summary>
        public readonly Dictionary<int, List<string>> OutputSources = new();

        public IEnumerable<AnimatorOutput> TrackedOutputs => OutputSources.Keys.Where(IsTracked).Select(output => Outputs[output]);

        public bool IsTracked(int output) => OutputSources.TryGetValue(output, out var sources) && sources.Count > 0;

        private void ReadParameterList(AnimatorController controller)
        {
            foreach (var parameter in controller.parameters)
            {
                var isFloat = parameter.type == AnimatorControllerParameterType.Float;
                var sharesName = !parameter.name.Contains("/") && VrcftSources.Match(parameter.name) != null;

                if (!isFloat && sharesName)
                {
                    Toggles.Add(parameter.name);
                }

                StartValues[parameter.name] = DefaultValue(parameter);
            }
        }

        private static float DefaultValue(AnimatorControllerParameter parameter)
        {
            return parameter.type switch
            {
                AnimatorControllerParameterType.Float => parameter.defaultFloat,
                AnimatorControllerParameterType.Int => parameter.defaultInt,
                _ => parameter.defaultBool ? 1 : 0,
            };
        }

        private void ReadStates(AnimatorController controller)
        {
            foreach (var layer in controller.layers)
            {
                foreach (var state in StateMachines.States(layer.stateMachine))
                {
                    if (state.motion == null) continue;

                    States.Add(new StateMotion
                    {
                        Motion = Reader.Read(state.motion),
                        TimeParameter = state.timeParameterActive ? state.timeParameter : null
                    });
                }
            }
        }

        /// <summary>
        /// Whether a state always writes the same.
        /// Clips that set parameters don't count, because others can read those.
        /// </summary>
        private bool IsFixed(StateMotion state)
        {
            if (state.TimeParameter != null) return false;

            return state.Motion switch
            {
                null => true,
                SimulatedClip clip => !clip.Curves.Any(curve => Outputs[curve.Output].IsParameter),
                _ => false,
            };
        }

        private void CollectSources(StateMotion state)
        {
            var sources = new List<string>();

            if (state.TimeParameter != null)
            {
                MarkParameterUsed(state.TimeParameter, sources);
            }

            CollectSources(state.Motion, sources);
        }

        /// <summary>
        /// Notes which tracking inputs lead to each output. "sources" are the ones met so far.
        /// </summary>
        private void CollectSources(SimulatedMotion motion, List<string> sources)
        {
            switch (motion)
            {
                case SimulatedClip clip:
                    CollectClipSources(clip, sources);
                    break;

                case SimulatedBlendTree tree when tree.Type == BlendTreeType.Direct:
                    CollectDirectSources(tree, sources);
                    break;

                case SimulatedBlendTree tree:
                    CollectBlendSources(tree, sources);
                    break;
            }
        }

        private void CollectClipSources(SimulatedClip clip, List<string> sources)
        {
            foreach (var curve in clip.Curves)
            {
                AddSources(curve.Output, sources);
            }
        }

        /// <summary>In a direct blend tree, every child has its own parameter.</summary>
        private void CollectDirectSources(SimulatedBlendTree tree, List<string> sources)
        {
            for (var i = 0; i < tree.Children.Length; i++)
            {
                var childSources = new List<string>(sources);

                MarkParameterUsed(tree.Children[i].directBlendParameter, childSources);
                CollectSources(tree.Motions[i], childSources);
            }
        }

        /// <summary>In the other blend trees, all children share one or two parameters.</summary>
        private void CollectBlendSources(SimulatedBlendTree tree, List<string> sources)
        {
            var treeSources = new List<string>(sources);

            MarkParameterUsed(tree.ParameterX, treeSources);

            if (tree.Type != BlendTreeType.Simple1D)
            {
                MarkParameterUsed(tree.ParameterY, treeSources);
            }

            foreach (var child in tree.Motions)
            {
                CollectSources(child, treeSources);
            }
        }

        /// <summary>
        /// Also adds its tracking input to the list when it has one.
        /// </summary>
        private void MarkParameterUsed(string parameter, List<string> sources)
        {
            if (string.IsNullOrEmpty(parameter)) return;

            UsedParameters.Add(parameter);

            var source = VrcftSources.Match(parameter);

            if (source == null)
            {
                VrcftSources.MatchBinary(parameter, out source, out _);
            }

            if (source != null && !sources.Contains(source.Name))
            {
                sources.Add(source.Name);
            }
        }

        private void AddSources(int output, List<string> sources)
        {
            if (!OutputSources.TryGetValue(output, out var known))
            {
                known = new List<string>();
                OutputSources[output] = known;
            }

            foreach (var source in sources)
            {
                if (!known.Contains(source))
                {
                    known.Add(source);
                }
            }
        }

        private void SetStartValue(string parameter)
        {
            // Tracking is taken to be on
            if (VrcftSources.IsTrackingSwitch(parameter))
            {
                StartValues[parameter] = 1;
                return;
            }

            var isDeclared = StartValues.ContainsKey(parameter);

            // Without smoothing, a smoothed copy equals its input
            if (!isDeclared || VrcftSources.IsSmoothing(parameter))
            {
                StartValues[parameter] = 0;
            }
        }

        private void AddInput(string parameter)
        {
            if (VrcftSources.Match(parameter) is { } source)
            {
                UsedSources.Add(source.Name);
                Inputs.Add(new InputParameter { Name = parameter, Source = source });
                return;
            }

            if (!VrcftSources.MatchBinary(parameter, out var binarySource, out var bit)) return;

            UsedSources.Add(binarySource.Name);

            var list = bit == VrcftSources.SignBit ? Signs : Bits;

            list.Add(new InputParameter { Name = parameter, Source = binarySource });
        }

        /// <summary>
        /// Animated parameters that are neither tracking inputs nor smoothing carry a
        /// value indirectly.
        /// </summary>
        private void FindCalculatedParameters()
        {
            for (var i = 0; i < Outputs.Count; i++)
            {
                var name = Outputs[i].Property;

                if (!Outputs[i].IsParameter || !UsedParameters.Contains(name)) continue;
                if (VrcftSources.Match(name) != null || VrcftSources.IsSmoothing(name)) continue;

                Calculated[name] = i;
            }
        }

        /// <summary>
        /// What every state that can change writes while the tracking inputs have the given values.
        /// Inputs that are not given are at rest, and outputs that a state does not write are 0.
        /// </summary>
        public List<float[]> Evaluate(IReadOnlyDictionary<string, float> sourceValues)
        {
            var parameters = ParameterValues(sourceValues);
            List<float[]> states = null;

            for (var round = 0; round < MaxRounds; round++)
            {
                states = PlayStates(parameters);

                if (!UpdateCalculated(states, parameters)) break;
            }

            return states;
        }

        private Dictionary<string, float> ParameterValues(IReadOnlyDictionary<string, float> sourceValues)
        {
            var parameters = new Dictionary<string, float>(StartValues);

            float ValueOf(TrackingSource source) => sourceValues.TryGetValue(source.Name, out var value) ? value : source.Neutral;

            foreach (var input in Inputs)
            {
                parameters[input.Name] = ValueOf(input.Source);
            }

            foreach (var bit in Bits)
            {
                // Native tracking is smooth, so every bit gets the value itself instead of the
                // steps that bits can send
                parameters[bit.Name] = Mathf.Clamp01(Mathf.Abs(ValueOf(bit.Source)));
            }

            foreach (var sign in Signs)
            {
                parameters[sign.Name] = ValueOf(sign.Source) < 0 ? 1 : 0;
            }

            return parameters;
        }

        private List<float[]> PlayStates(Dictionary<string, float> parameters)
        {
            var states = new List<float[]>(States.Count);

            foreach (var state in States)
            {
                var outputs = new float[Outputs.Count];
                var time = 0f;

                if (state.TimeParameter != null && parameters.TryGetValue(state.TimeParameter, out var value))
                {
                    time = Mathf.Clamp01(value);
                }

                state.Motion?.Play(1, time, parameters, outputs);
                states.Add(outputs);
            }

            return states;
        }

        /// <summary>
        /// Copies what the states wrote into the calculated parameters.
        /// Returns whether any of them changed.
        /// </summary>
        private bool UpdateCalculated(List<float[]> states, Dictionary<string, float> parameters)
        {
            var hasChanged = false;

            foreach (var calculated in Calculated)
            {
                var strongest = StrongestValue(states, calculated.Value);

                if (Mathf.Abs(parameters[calculated.Key] - strongest) < SmallestChange) continue;

                parameters[calculated.Key] = strongest;
                hasChanged = true;
            }

            return hasChanged;
        }

        /// <summary>The value furthest from 0 that any state writes to an output.</summary>
        private static float StrongestValue(List<float[]> states, int output)
        {
            var strongest = 0f;

            foreach (var outputs in states)
            {
                var value = outputs[output];

                if (Mathf.Abs(value) > Mathf.Abs(strongest))
                {
                    strongest = value;
                }
            }

            return strongest;
        }
    }
}
