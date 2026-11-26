using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;

[assembly: ExportsPlugin(typeof(AvatarTools.ColliderLinks.Editor.ColliderLinkPlugin))]

namespace AvatarTools.ColliderLinks.Editor
{
    public sealed class ColliderLinkPlugin : Plugin<ColliderLinkPlugin>
    {
        public override string QualifiedName => "avatar-tools.physbone-collider-link";
        public override string DisplayName => "PhysBone Collider Link";

        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving).Run("Link existing PhysBones and colliders", context =>
            {
                var avatar = context.AvatarRootObject.transform;
                foreach (var link in avatar.GetComponentsInChildren<PhysBoneColliderLink>(true))
                {
                    if (link.enabled) Apply(link, avatar);
                    UnityEngine.Object.DestroyImmediate(link);
                }
            });
        }

        private static void Apply(PhysBoneColliderLink link, Transform avatar)
        {
            for (int i = 0; i < link.groups.Length; i++)
            {
                var group = link.groups[i];
                string location = $"{link.name}, link group {i + 1}";
                var bones = Resolve(avatar, group.prefabPhysBones, group.avatarPhysBonePaths, location);
                var additions = Resolve(avatar, group.prefabColliders, group.avatarColliderPaths, location);
                if (bones.Count == 0 && additions.Count == 0) continue;
                if (bones.Count == 0 || additions.Count == 0)
                    throw new InvalidOperationException($"{location}: assign at least one PhysBone and one collider.");

                foreach (var bone in bones)
                {
                    var colliders = new List<VRCPhysBoneColliderBase>();
                    if (bone.colliders != null) colliders.AddRange(bone.colliders.Where(c => c != null));
                    foreach (var collider in additions)
                        if (!colliders.Contains(collider)) colliders.Add(collider);
                    bone.colliders = colliders;
                }
            }
        }

        private static List<T> Resolve<T>(Transform avatar, T[] references, string[] paths, string location)
            where T : Component
        {
            var found = new List<T>();
            foreach (var component in references)
            {
                if (component == null || !component.transform.IsChildOf(avatar))
                    throw new InvalidOperationException($"{location}: a prefab {typeof(T).Name} reference is empty or outside the avatar.");
                found.Add(component);
            }
            foreach (string path in paths)
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                string error = FindTarget<T>(avatar, path, out var component);
                if (error != null) throw new InvalidOperationException($"{location}: {error}");
                found.Add(component);
            }
            return found;
        }

        internal static string FindTarget<T>(Transform avatar, string path, out T component) where T : Component
        {
            component = null;
            var target = avatar;
            if (path != ".")
            {
                foreach (string name in path.Split('/'))
                {
                    Transform match = null;
                    foreach (Transform child in target)
                    {
                        if (name.Length == 0 || child.name != name) continue;
                        if (match != null)
                            return $"duplicate child '{name}' in avatar path '{path}'.";
                        match = child;
                    }
                    if (match == null)
                        return $"missing {typeof(T).Name} path '{path}' under '{avatar.name}'.";
                    target = match;
                }
            }
            var components = target.GetComponents<T>();
            if (components.Length != 1)
                return $"expected one {typeof(T).Name} at '{path}', found {components.Length}.";
            component = components[0];
            return null;
        }
    }
}
