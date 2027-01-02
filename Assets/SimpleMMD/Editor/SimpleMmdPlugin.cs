using System;
using System.Linq;
using System.Collections.Immutable;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDKBase;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using nadena.dev.ndmf.fluent;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

[assembly: ExportsPlugin(typeof(OriTree.SimpleMMD.SimpleMmdPlugin))]

namespace OriTree.SimpleMMD
{
    public sealed class SimpleMmdPlugin : Plugin<SimpleMmdPlugin>
    {
        public override string QualifiedName => "ori-tree.simple-mmd";
        public override string DisplayName => "Simple MMD";

        protected override void Configure()
        {
            InPhase(BuildPhase.Transforming).AfterPlugin("nadena.dev.modular-avatar")
                .WithRequiredExtension(typeof(AnimatorServicesContext),
                    seq => seq.Run("Prepare MMD face", Apply));
        }

        static Exception Error(string reason) => new InvalidOperationException("Simple MMD — " + reason);

        internal static AvatarMMDSetup FindSetup(Transform root)
        {
            // Apply-on-play may run before OnEnable. Respect the authored child
            // hierarchy, independent of the temporary activation of the build root.
            bool Included(AvatarMMDSetup setup)
            {
                if (!setup.enabled) return false;
                for (var node = setup.transform; node != root; node = node.parent)
                    if (!node.gameObject.activeSelf) return false;
                return true;
            }
            var active = root.GetComponentsInChildren<AvatarMMDSetup>(true).Where(Included).ToArray();
            if (active.Length == 0) return null;
            if (active.Length != 1 || (active[0].transform != root && active[0].transform.parent != root))
                throw Error("Add one active setup on the avatar root or a direct child.");
            return active[0];
        }

        // MA omits its relay when the affected set already equals the native first three.
        // Keep an implicit base layer in place and move explicitly driven layers behind the sensor.
        static VirtualStateMachine CreateFallback(VirtualAnimatorController fx, AvatarMMDSetup setup)
        {
            var layers = fx.Layers.ToArray();
            var native = layers.Take(3).ToArray();
            var mute = setup.settings.muteInMmd;
            const string signal = "__SimpleMMD/WorldInactive";
            if (fx.Parameters.ContainsKey("__MA/Internal/MMDNotActive") || fx.Parameters.ContainsKey(signal) ||
                mute.Any(n => native.Count(l => l.Name == n) != 1) ||
                native.Any(l => (setup.settings.keepInMmd ?? Array.Empty<string>()).Contains(l.Name)))
                throw Error("Expected an MA relay for this FX layout. Check Modular Avatar compatibility.");

            bool retainBase = !mute.Contains(native[0].Name);
            var prefix = layers.Take(retainBase ? 1 : 0).ToList();
            while (prefix.Count < 2)
            {
                var pad = fx.AddLayer(LayerPriority.Default, "Simple MMD: Buffer " + prefix.Count);
                var idle = pad.StateMachine.AddState("Idle");
                pad.StateMachine.DefaultState = idle;
                idle.Motion = VirtualClip.Create("Empty");
                prefix.Add(pad);
            }
            fx.Parameters = fx.Parameters.Add(signal, new AnimatorControllerParameter
                { name = signal, type = AnimatorControllerParameterType.Float });
            var relay = fx.AddLayer(LayerPriority.Default, "Simple MMD: Control");
            var sm = relay.StateMachine;
            var clip = VirtualClip.Create("Simple MMD Sensor");
            clip.SetFloatCurve(EditorCurveBinding.FloatCurve("", typeof(Animator), signal), AnimationCurve.Constant(0, 1, 1));
            var initial = sm.AddState("Initial");
            var normal = sm.AddState("NotMMD");
            var mmd = sm.AddState("MMD");
            sm.DefaultState = initial;
            initial.Motion = normal.Motion = mmd.Motion = clip;
            void Connect(VirtualState from, VirtualState to, AnimatorConditionMode mode)
            {
                var edge = VirtualStateTransition.Create();
                edge.SetDestination(to);
                edge.Conditions = ImmutableList.Create(new AnimatorCondition { parameter = signal, mode = mode, threshold = .5f });
                from.Transitions = from.Transitions.Add(edge);
            }
            Connect(initial, mmd, AnimatorConditionMode.Less);
            Connect(normal, mmd, AnimatorConditionMode.Less);
            Connect(mmd, normal, AnimatorConditionMode.Greater);
            foreach (var layer in native.Skip(retainBase ? 1 : 0))
            foreach (var state in new[] { mmd, normal })
            {
                var control = ScriptableObject.CreateInstance<VRCAnimatorLayerControl>();
                control.playable = VRC_AnimatorLayerControl.BlendableLayer.FX;
                control.layer = layer.VirtualLayerIndex;
                control.goalWeight = state == mmd ? 0 : 1;
                control.blendDuration = 0;
                state.Behaviours = state.Behaviours.Add(control);
            }
            prefix.Add(relay);
            fx.Layers = prefix.Concat(layers.Skip(retainBase ? 1 : 0)).ToArray();
            return sm;
        }

        // Extend the build copy of MA's relay. Keep one owner for all layer weights.
        static void AddStationDetection(AnimatorServicesContext service, AvatarMMDSetup setup)
        {
            if (!service.ControllerContext.Controllers.TryGetValue(VRCAvatarDescriptor.AnimLayerType.FX, out var fx))
                throw Error("FX controller missing");
            var relays = fx.Layers.Where(l => l.Name == "Modular Avatar: MMD Control").ToArray();
            if (relays.Length > 1) throw Error("Multiple MA MMD control layers.");
            var machine = relays.Length == 0 ? CreateFallback(fx, setup) : relays[0].StateMachine;
            var states = machine?.AllStates().ToArray() ?? Array.Empty<VirtualState>();
            var initial = states.SingleOrDefault(s => s.Name == "Initial");
            var normal = states.SingleOrDefault(s => s.Name == "NotMMD");
            var mmd = states.SingleOrDefault(s => s.Name == "MMD");
            bool Matches(VirtualState from, VirtualState to, AnimatorConditionMode mode)
            {
                var t = from.Transitions.SingleOrDefault();
                return t != null && t.DestinationState == to && t.Conditions.Count == 1
                    && t.Conditions[0].parameter == (relays.Length == 0 ? "__SimpleMMD/WorldInactive" : "__MA/Internal/MMDNotActive") && t.Conditions[0].mode == mode;
            }
            if (states.Length != 3 || initial == null || normal == null || mmd == null ||
                !Matches(initial,mmd,AnimatorConditionMode.Less) || !Matches(normal,mmd,AnimatorConditionMode.Less)
                || !Matches(mmd,normal,AnimatorConditionMode.Greater))
                throw Error("Unsupported MA MMD relay structure. Check Modular Avatar version.");

            const string disable = SimpleMmdLayers.Disable;
            var flags = setup.includeDisableToggle
                ? new[] { "InStation", "Seated", disable }
                : new[] { "InStation", "Seated" };
            foreach (var name in flags)
            {
                if (!fx.Parameters.TryGetValue(name, out var param))
                    fx.Parameters = fx.Parameters.Add(name, new AnimatorControllerParameter
                        { name = name, type = AnimatorControllerParameterType.Bool });
                else if (param.type != AnimatorControllerParameterType.Bool)
                    throw Error(name + " must be Bool");
            }
            AnimatorCondition Flag(string name, bool value) => new AnimatorCondition
                { parameter = name, mode = value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot };
            foreach (var source in new[] { initial, normal })
            {
                var enter = VirtualStateTransition.Create();
                enter.SetDestination(mmd);
                enter.Conditions = ImmutableList.Create(Flag("InStation",true), Flag("Seated",false));
                source.Transitions = source.Transitions.Add(enter);
                if (setup.includeDisableToggle)
                    foreach (var transition in source.Transitions)
                        transition.Conditions = transition.Conditions.Add(Flag(disable, false));
            }
            // Exit only when MA is inactive AND (!InStation OR Seated).
            var exit = mmd.Transitions[0];
            var seated = VirtualStateTransition.Create();
            seated.SetDestination(normal);
            seated.Conditions = exit.Conditions.Add(Flag("Seated",true));
            exit.Conditions = exit.Conditions.Add(Flag("InStation",false));
            mmd.Transitions = mmd.Transitions.Add(seated);
            if (setup.includeDisableToggle)
            {
                var restore = VirtualStateTransition.Create();
                restore.SetDestination(normal);
                restore.Conditions = ImmutableList.Create(Flag(disable, true));
                mmd.Transitions = mmd.Transitions.Add(restore);
                // A toggle may change at any point in the sensor clip.
                foreach (var state in new[] { initial, normal, mmd })
                foreach (var edge in state.Transitions)
                {
                    edge.ExitTime = null;
                    edge.Duration = 0;
                }
            }
            if (setup.muteWdOffInMmd)
                MuteWdOffLayers(service.ControllerContext, fx, setup, normal, mmd);
            ConnectFaceEmo(fx, initial, normal, mmd);
        }

        static void MuteWdOffLayers(VirtualControllerContext context, VirtualAnimatorController fx,
            AvatarMMDSetup setup, VirtualState normal, VirtualState mmd)
        {
            var keep = setup.settings.keepInMmd ?? Array.Empty<string>();
            var layers = fx.Layers.ToArray();
            var controlled = mmd.Behaviours.OfType<VRCAnimatorLayerControl>()
                .Where(c => c.playable == VRC_AnimatorLayerControl.BlendableLayer.FX)
                .Select(c => c.layer).ToHashSet();
            // Other playable layers can also change FX weights. We cannot snapshot them at runtime.
            var driven = context.GetAllControllers().SelectMany(c => c.AllReachableNodes())
                .OfType<VirtualState>().SelectMany(s => s.Behaviours).OfType<VRCAnimatorLayerControl>()
                .Where(c => c.playable == VRC_AnimatorLayerControl.BlendableLayer.FX)
                .Select(c => c.layer).ToHashSet();
            foreach (var layer in layers)
            {
                var index = layer.VirtualLayerIndex;
                if (controlled.Contains(index) || keep.Contains(layer.Name) || layer.StateMachine?.AllStates().Contains(mmd) == true) continue;
                var source = layer.SyncedLayerIndex < 0 ? layer :
                    layers.FirstOrDefault(l => l.VirtualLayerIndex == layer.SyncedLayerIndex);
                if (source?.StateMachine == null || !source.StateMachine.AllStates().Any(s => !s.WriteDefaultValues))
                    continue;
                if (layer == layers[0] || driven.Contains(index))
                {
                    Debug.LogWarning($"Simple MMD: cannot safely restore the base or externally controlled FX layer '{layer.Name}'. Skipping WD Off mute.", setup);
                    continue;
                }
                if (layer.DefaultWeight == 0) continue;
                foreach (var state in new[] { mmd, normal })
                {
                    var control = ScriptableObject.CreateInstance<VRCAnimatorLayerControl>();
                    control.playable = VRC_AnimatorLayerControl.BlendableLayer.FX;
                    control.layer = index;
                    control.goalWeight = state == mmd ? 0 : layer.DefaultWeight;
                    control.blendDuration = 0;
                    state.Behaviours = state.Behaviours.Add(control);
                }
            }
        }

        // Extend the generated FaceEmo graph without taking ownership of its force or dance switches.
        static void ConnectFaceEmo(VirtualAnimatorController fx, VirtualState initial, VirtualState normal, VirtualState mmd)
        {
            const string signal = "__SimpleMMD/FaceEmoActive";
            var candidates = fx.Layers.Where(l => l.Name.EndsWith("BYPASS", StringComparison.Ordinal)).ToArray();
            if (candidates.Length != 1 || fx.Parameters.ContainsKey(signal) ||
                fx.Layers.Any(l => l.Name.EndsWith("DANCE GIMICK CONTROL", StringComparison.Ordinal))) return;

            var states = candidates[0].StateMachine?.AllStates().ToArray();
            if (states == null || !states.Any(s => s.Name == "in DANCE")) return;
            VirtualState Find(string name) => states.Count(s => s.Name == name) == 1
                ? states.First(s => s.Name == name) : null;
            var off = Find("DISABLE");
            var on = Find("ENABLE");
            if (off == null || on == null) return;

            bool Drives(VirtualState state, float value) => state.Behaviours.OfType<VRCAvatarParameterDriver>()
                .SelectMany(d => d.parameters).Any(p => p.name != null && p.name.EndsWith("CN_BYPASS", StringComparison.Ordinal)
                    && p.type == VRC_AvatarParameterDriver.ChangeType.Set && p.value == value);
            var exits = on.Transitions.Where(t => t.DestinationState == off).ToArray();
            if (!Drives(off, 0) || !Drives(on, 1) || exits.Length != 1 ||
                !off.Transitions.Any(t => t.DestinationState == on)) return;

            fx.Parameters = fx.Parameters.Add(signal, new AnimatorControllerParameter
                { name = signal, type = AnimatorControllerParameterType.Bool });
            foreach (var state in new[] { initial, normal, mmd })
            {
                var driver = ScriptableObject.CreateInstance<VRCAvatarParameterDriver>();
                driver.parameters.Add(new VRC_AvatarParameterDriver.Parameter
                    { name = signal, type = VRC_AvatarParameterDriver.ChangeType.Set, value = state == mmd ? 1 : 0 });
                state.Behaviours = state.Behaviours.Add(driver);
            }

            var enter = VirtualStateTransition.Create();
            enter.SetDestination(on);
            enter.ExitTime = null;
            enter.Duration = 0;
            enter.Conditions = ImmutableList.Create(new AnimatorCondition { parameter = signal, mode = AnimatorConditionMode.If });
            off.Transitions = off.Transitions.Add(enter);
            exits[0].Conditions = exits[0].Conditions.Add(new AnimatorCondition
                { parameter = signal, mode = AnimatorConditionMode.IfNot });
        }

        internal static void Apply(BuildContext ctx)
        {
            var root = ctx.AvatarRootTransform;
            var setup = FindSetup(root);
            if (!setup) return;
            Debug.Log($"Simple MMD: preparing {root.name}, enabled={setup.enabled}, activeAndEnabled={setup.isActiveAndEnabled}", setup);
            var renderer = setup.face;
            if (!renderer)
            {
                renderer = setup.DetectFace(out var reason);
                if (!renderer) throw Error(reason);
            }
            var face = renderer.transform;
            if (!renderer.sharedMesh || face == root || !face.IsChildOf(root))
                throw Error("Check the face renderer and mesh under the avatar root.");
            var service = ctx.Extension<AnimatorServicesContext>();
            if (setup.settings.muteInMmd?.Length > 0) AddStationDetection(service, setup);
            var paths = service.ObjectPathRemapper;
            for (var node=face; node!=root; node=node.parent)
            {
                if (node.name.Contains("/") || node.name.Length == 0 ||
                    node.parent.Cast<Transform>().Count(t => t.name == node.name) != 1)
                    throw Error("Duplicate or invalid face path: " + node.name);
                if (node != face && (!node.gameObject.activeSelf || node.GetComponent<Animator>()))
                    throw Error("Check the face hierarchy for inactive parents or nested Animators.");
                if (face.parent == root) continue;
                foreach (var path in paths.GetAllPathsForObject(node.gameObject))
                foreach (var clip in service.AnimationIndex.GetClipsForObjectPath(path))
                {
                    if (clip.GetFloatCurveBindings().Any(b => b.path==path &&
                        (b.type==typeof(Transform) || (node!=face && b.propertyName=="m_IsActive"))))
                        throw Error("Moving the face would change parent or local animation at " + path);
                }
            }
            var bodies = root.Cast<Transform>().Where(t => t.name=="Body").ToArray();
            if (bodies.Length>1) throw Error("Multiple objects named Body exist at the avatar root.");
            var conflict = bodies.SingleOrDefault();
            string alternate="Body_Original";
            for(int i=1; root.Find(alternate); i++) alternate="Body_Original_"+i;

            if (setup.settings.generate)
            {
                var original=renderer.sharedMesh;
                var weights=Enumerable.Range(0,original.blendShapeCount).Select(renderer.GetBlendShapeWeight).ToArray();
                var copy=MmdMeshBuilder.Build(original,setup.settings);
                ((IObjectRegistry)ctx.ObjectRegistry).RegisterReplacedObject(original,copy);
                renderer.sharedMesh=copy;
                for(int i=0;i<weights.Length;i++) renderer.SetBlendShapeWeight(i,weights[i]);
            }

            // NDMF tracks identities and rewrites object and numeric curves on context close.
            if (conflict && conflict != face) conflict.name=alternate;
            if (face.parent != root) face.SetParent(root,true);
            face.name="Body";
            paths.ClearCache();
            Object.DestroyImmediate(setup);
        }
    }
}
