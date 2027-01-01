using VRC.SDK3.Avatars.Components;
using System;
using System.Linq;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEngine;

[assembly: ExportsPlugin(typeof(OriTree.SimpleMMD.SimpleMmdLayers))]

namespace OriTree.SimpleMMD
{
    public sealed class SimpleMmdLayers : Plugin<SimpleMmdLayers>
    {
        public override string QualifiedName => "ori-tree.simple-mmd.layers";
        public override string DisplayName => "Simple MMD FX";

        protected override void Configure()
        {
            InPhase(BuildPhase.Transforming).BeforePlugin("nadena.dev.modular-avatar")
                .WithRequiredExtension(typeof(AnimatorServicesContext),
                    seq => seq.Run("Configure MA MMD layers", Apply));
        }

        static void Apply(BuildContext ctx)
        {
            var root = ctx.AvatarRootObject;
            var setup = SimpleMmdPlugin.FindSetup(root.transform);
            if (!setup || !setup.enabled) return;
            if (setup.matchAvatarWdOnBuild)
                MergeWdReport.MatchBuildCopy(root.GetComponent<VRCAvatarDescriptor>(),
                    ctx.Extension<AnimatorServicesContext>().ControllerContext);
            var mute = setup.settings.muteInMmd ?? Array.Empty<string>();
            var keep = setup.settings.keepInMmd ?? Array.Empty<string>();
            var names = mute.Concat(keep).ToArray();
            if (names.Length == 0) return;
            if (names.Any(string.IsNullOrWhiteSpace) || names.Distinct().Count() != names.Length)
                throw new InvalidOperationException("Simple MMD: Remove empty or duplicate FX layer names.");
            if (root.GetComponentsInChildren<ModularAvatarVRChatSettings>(true).Any(s => !s.MMDWorldSupport))
                throw new InvalidOperationException("Simple MMD: Enable MMD World Support in Modular Avatar.");
            var controllers = ctx.Extension<AnimatorServicesContext>().ControllerContext.Controllers;
            if (!controllers.TryGetValue(VRCAvatarDescriptor.AnimLayerType.FX, out var fx))
                throw new InvalidOperationException("Simple MMD: No FX controller found.");
            foreach (var name in names)
            {
                var matches = fx.Layers.Where(l => l.Name == name).ToArray();
                if (matches.Length != 1 || matches[0].StateMachine == null)
                    throw new InvalidOperationException("Simple MMD: Expected one source FX layer named " + name);
                var machine = matches[0].StateMachine;
                var existing = machine.Behaviours.OfType<ModularAvatarMMDLayerControl>().ToArray();
                bool disable = mute.Contains(name);
                if (existing.Length > 1 || existing.Any(b => b.DisableInMMDMode != disable))
                    throw new InvalidOperationException("Simple MMD: Conflicting Modular Avatar settings for " + name);
                if (existing.Length != 0) continue;
                var control = ScriptableObject.CreateInstance<ModularAvatarMMDLayerControl>();
                control.DisableInMMDMode = disable;
                machine.Behaviours = machine.Behaviours.Add(control);
            }
        }
    }
}
