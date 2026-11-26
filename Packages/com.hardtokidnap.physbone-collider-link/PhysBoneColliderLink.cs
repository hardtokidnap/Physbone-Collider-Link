using System;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;

namespace AvatarTools.ColliderLinks
{
#if PHYSBONE_COLLIDER_LINK_PACKAGE
    [Icon("Packages/com.hardtokidnap.physbone-collider-link/Editor/ColliderLink.png")]
#else
    [Icon("Assets/PhysBone Collider Link/Editor/ColliderLink.png")]
#endif
    [AddComponentMenu("Avatar Tools/PhysBone Collider Link")]
    public sealed class PhysBoneColliderLink : MonoBehaviour, IEditorOnly
    {
        [Serializable]
        public sealed class LinkGroup
        {
            [Tooltip("PhysBones inside the distributable prefab.")]
            public VRCPhysBone[] prefabPhysBones = Array.Empty<VRCPhysBone>();
            [Tooltip("Paths from the avatar root to existing PhysBones. Use a dot for the root itself.")]
            public string[] avatarPhysBonePaths = Array.Empty<string>();
            [Tooltip("Colliders inside the distributable prefab.")]
            public VRCPhysBoneCollider[] prefabColliders = Array.Empty<VRCPhysBoneCollider>();
            [Tooltip("Paths from the avatar root to existing colliders. Use a dot for the root itself.")]
            public string[] avatarColliderPaths = Array.Empty<string>();
        }

        [Tooltip("Each PhysBone in a group receives every collider in that group when NDMF builds the avatar.")]
        public LinkGroup[] groups = { new LinkGroup() };
    }
}
