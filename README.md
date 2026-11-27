# PhysBone Collider Link

![Unity Inspector showing ear and strap PhysBones linked to helmet and body colliders](docs/images/physbone-collider-link-inspector.png)

Connect an outfit’s PhysBones to colliders already on a VRChat avatar, or use a collider on the outfit with the avatar’s own PhysBones. Set up the links once and save them on the prefab. Perfect for creators who sell DLCs for their avatars and want a seamless setup for their customers.

## Install

Add the repository to ALCOM or VRChat Creator Companion (VCC) and install **PhysBone Collider Link** in your avatar project. Your package manager installs NDMF automatically. If it cannot find NDMF, [add the NDMF repository to VCC or ALCOM](https://vpmm.dev/add?url=https%3A%2F%2Fvpm.nadena.dev%2Fvpm.json) and retry. For manual setup, paste `https://vpm.nadena.dev/vpm.json` into **Add Repository**.

<a href="https://vpmm.dev/add?url=https%3A%2F%2Fgithub.com%2Fhardtokidnap%2FPhysbone-Collider-Link%2Freleases%2Flatest%2Fdownload%2Findex.json"><img src="https://flat.badgen.net/badge/Add%20repository/VCC%20%26%20ALCOM/176B78" width="313" alt="Add repository to VCC or ALCOM"></a>

For manual setup, copy this listing URL.

```text
https://github.com/hardtokidnap/Physbone-Collider-Link/releases/latest/download/index.json
```

### Bundling the tool with an outfit

Download [PhysBoneColliderLink.unitypackage](https://github.com/hardtokidnap/Physbone-Collider-Link/releases/latest/download/PhysBoneColliderLink.unitypackage) to distribute it with your outfit. Buyers using this version need NDMF installed in their VRChat Avatars project before importing it. If they already installed PhysBone Collider Link through VCC or ALCOM, they can skip the `.unitypackage`.

## Set up your prefab

1. Drag the outfit prefab onto the target avatar in the Hierarchy.
2. On the outfit prefab root, choose **Add Component > Avatar Tools > PhysBone Collider Link**.
3. Click **Add link**. Under **PhysBones**, click **+** and drag in a PhysBone. Under **Colliders**, add the colliders you want all PhysBones in this group to use.

A clothing item with straps and a helmet might use these two groups.

| Group | PhysBones | Colliders |
| --- | --- | --- |
| Straps | Left and right strap PhysBones on the suit | Hip, chest and leg colliders already on the avatar |
| Helmet | Left and right ear PhysBones on the avatar | Helmet collider on the suit |

The component stores objects inside the prefab as direct references. When you drag in an object from elsewhere on the avatar, it records the path from the avatar root. When NDMF builds the avatar, it looks up those paths and adds each collider to the linked PhysBones on the build copy. It keeps existing assignments and skips duplicates.

**If a path warning appears**, select the outfit under the target avatar and check the link group named in the Inspector. If a bone or collider moved, drag the correct component into its row. Renaming the avatar root keeps the links intact because the paths are relative to it.
