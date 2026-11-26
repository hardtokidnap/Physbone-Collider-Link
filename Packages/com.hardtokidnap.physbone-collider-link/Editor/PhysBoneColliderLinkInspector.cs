using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using System;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace AvatarTools.ColliderLinks.Editor
{
    [CustomEditor(typeof(PhysBoneColliderLink))]
    public sealed class PhysBoneColliderLinkInspector : UnityEditor.Editor
    {
        private VisualElement panel;
        private readonly HashSet<string> openHelp = new HashSet<string>();
        private readonly HashSet<string> collapsed = new HashSet<string>();
        private string editingPath;
        private uint displayedGroups;

        [InitializeOnLoadMethod]
        private static void InitializeSceneIcon()
        {
            EditorApplication.delayCall += () =>
            {
                string key = "AvatarTools.ColliderLinks.SceneIconInitialized." + Application.dataPath;
                if (EditorPrefs.GetBool(key, false)) return;
                var type = typeof(PhysBoneColliderLink);
                GizmoUtility.SetIconEnabled(type, false);
                if (GizmoUtility.TryGetGizmoInfo(type, out var info) && !info.iconEnabled)
                    EditorPrefs.SetBool(key, true);
            };
        }

        public override VisualElement CreateInspectorGUI()
        {
            panel = new VisualElement();
            var directory = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this)));
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>($"{directory}/ColliderLinkInspector.uss".Replace('\\', '/'));
            if (style) panel.styleSheets.Add(style);
            Render();
            panel.schedule.Execute(UpdateWarnings).Every(750);
            panel.TrackSerializedObjectValue(serializedObject, so =>
            {
                if (so.FindProperty("groups").contentHash != displayedGroups) Render();
            });
            return panel;
        }

        private void Render()
        {
            if (!target) return;
            serializedObject.Update();
            panel.Clear();
            var groups = serializedObject.FindProperty("groups");
            displayedGroups = groups.contentHash;
            Heading(panel, "Links", "links", "Place the prefab under the avatar. Click Add link, assign its PhysBones and colliders, then apply the changes to the prefab.");
            panel.Add(new HelpBox { name = "link-validation" });
            UpdateWarnings();
            var list = new ListView
            {
                itemsSource = Enumerable.Range(0, groups.arraySize).ToList(),
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                reorderable = true,
                reorderMode = ListViewReorderMode.Animated,
                showBorder = true,
                selectionType = SelectionType.None,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly,
                makeItem = () => new VisualElement()
            };
            list.AddToClassList("collider-links");
            list.bindItem = (row, i) =>
            {
                row.Clear();
                var group = groups.GetArrayElementAtIndex(i);
                string key = group.propertyPath;
                var fold = new Foldout { text = Summary(group), value = !collapsed.Contains(key) };
                fold.RegisterValueChangedCallback(e =>
                {
                    if (e.target != fold) return;
                    if (e.newValue) collapsed.Remove(key); else collapsed.Add(key);
                });
                row.Add(fold);
                Menu(fold.Q<UnityEngine.UIElements.Toggle>(), () => Delete(groups, i));
                var sides = new VisualElement();
                sides.style.flexDirection = FlexDirection.Row;
                sides.style.flexWrap = Wrap.Wrap;
                fold.Add(sides);
                Side<VRCPhysBone>(sides, group, 0, "PhysBones");
                Side<VRCPhysBoneCollider>(sides, group, 2, "Colliders");
            };
            list.itemIndexChanged += (from, to) =>
            {
                groups.MoveArrayElement(from, to);
                ResetIndices();
                Save();
            };
            panel.Add(list);
            var addLink = new Button(() =>
            {
                var group = groups.GetArrayElementAtIndex(groups.arraySize++);
                foreach (string key in Keys) group.FindPropertyRelative(key).ClearArray();
                Commit();
                list.viewController.AddItems(1);
            }) { text = "Add link", tooltip = "Create a group of PhysBones and colliders." };
            addLink.style.alignSelf = Align.Center;
            addLink.style.marginTop = 6;
            addLink.style.marginBottom = 4;
            panel.Add(addLink);
        }

        private void UpdateWarnings()
        {
            if (!(target is PhysBoneColliderLink link) || !link) return;
            var box = panel.Q<HelpBox>("link-validation");
            if (box == null) return;
            var descriptor = link.GetComponentInParent<VRCAvatarDescriptor>(true);
            var avatar = descriptor ? descriptor.transform : null;
            var issues = new List<string>();
            bool needsAvatar = false;
            for (int i = 0; i < link.groups.Length; i++)
            {
                var group = link.groups[i];
                int bones = CheckEntries(group.prefabPhysBones, group.avatarPhysBonePaths, avatar, i, issues, ref needsAvatar);
                int colliders = CheckEntries(group.prefabColliders, group.avatarColliderPaths, avatar, i, issues, ref needsAvatar);
                if (bones + colliders > 0 && (bones == 0 || colliders == 0))
                    issues.Add($"Link {i + 1}: assign at least one {(bones == 0 ? "PhysBone" : "collider")}.");
            }
            var severity = issues.Count > 0 ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
            if (needsAvatar) issues.Add("Place this prefab under an avatar to check its avatar-relative paths.");
            string message = string.Join("\n", issues);
            if (box.text != message) box.text = message;
            if (box.messageType != severity) box.messageType = severity;
            box.style.display = issues.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static int CheckEntries<T>(T[] references, string[] paths, Transform avatar, int groupIndex,
            List<string> issues, ref bool needsAvatar) where T : Component
        {
            string label = typeof(T) == typeof(VRCPhysBone) ? "PhysBone" : "collider";
            for (int i = 0; i < references.Length; i++)
            {
                var item = references[i];
                if (!item)
                    issues.Add($"Link {groupIndex + 1}: prefab {label} {i + 1} is missing. Reassign or remove the row.");
                else if (avatar && !item.transform.IsChildOf(avatar))
                    issues.Add($"Link {groupIndex + 1}: {label} '{item.name}' is outside this avatar.");
            }
            int count = references.Length;
            foreach (string path in paths)
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                count++;
                if (!avatar) { needsAvatar = true; continue; }
                string error = ColliderLinkPlugin.FindTarget<T>(avatar, path, out _);
                if (error != null) issues.Add($"Link {groupIndex + 1}: {error} Right-click the row to edit its path.");
            }
            return count;
        }

        private void Side<T>(VisualElement parent, SerializedProperty group, int offset, string title) where T : Component
        {
            var refs = group.FindPropertyRelative(Keys[offset]);
            var paths = group.FindPropertyRelative(Keys[offset + 1]);
            string key = refs.propertyPath;
            var side = new VisualElement();
            side.style.flexGrow = 1;
            side.style.flexBasis = 286;
            side.style.minWidth = 0;
            side.style.marginRight = 4;
            parent.Add(side);
            Heading(side, title + " *", key, offset == 0
                ? "Required. Each PhysBone you add receives every collider in this link."
                : "Required. Add the colliders these PhysBones should use. Existing avatar colliders are saved by path.");
            var avatar = ((PhysBoneColliderLink)target).GetComponentInParent<VRCAvatarDescriptor>(true);
            int count = refs.arraySize + paths.arraySize;
            var rows = new VisualElement();
            side.Add(rows);
            var actions = new VisualElement();
            actions.AddToClassList(BaseListView.footerUssClassName);
            actions.style.alignSelf = Align.FlexEnd;
            actions.style.marginRight = 0;
            actions.style.flexDirection = FlexDirection.Row;
            side.Add(actions);
            const string removeHint = "Right-click the item you want to remove, then choose Remove Item.";
            var minus = ListButton("−", removeHint,
                () => EditorUtility.DisplayDialog("PhysBone Collider Link", removeHint, "OK"));
            minus.SetEnabled(count > 0);
            actions.Add(minus);
            actions.Add(ListButton("+", offset == 0 ? "Add a PhysBone" : "Add a collider", () =>
            {
                paths.GetArrayElementAtIndex(paths.arraySize++).stringValue = "";
                Commit();
                AddRow(refs.arraySize + paths.arraySize - 1);
                minus.SetEnabled(true);
                side.GetFirstAncestorOfType<Foldout>().text = Summary(group);
            }));
            for (int i = 0; i < count; i++) AddRow(i);

            void AddRow(int i)
            {
                bool external = i >= refs.arraySize;
                var array = external ? paths : refs;
                int index = external ? i - refs.arraySize : i;
                var entry = array.GetArrayElementAtIndex(index);
                string path = external ? entry.stringValue : null;
                Transform node = null;
                if (external && avatar && !string.IsNullOrEmpty(path))
                    node = path == "." ? avatar.transform : avatar.transform.Find(path);
                var obj = external ? node?.GetComponent<T>() : entry.objectReferenceValue as T;
                VisualElement field;
                if (external && (editingPath == entry.propertyPath || (!string.IsNullOrEmpty(path) && !obj)))
                {
                    var input = new TextField { value = path, isDelayed = true, tooltip = "Enter the path from the avatar root. Press Enter to save." };
                    input.RegisterValueChangedCallback(e =>
                    {
                        entry.stringValue = e.newValue;
                        editingPath = null;
                        Save();
                    });
                    field = input;
                }
                else
                {
                    var picker = new ObjectField { objectType = typeof(T), allowSceneObjects = true, value = obj, tooltip = external && string.IsNullOrEmpty(path) ? "Drag a component here, or right-click to enter an avatar path." : path ?? "Prefab component" };
                    picker.RegisterValueChangedCallback(e =>
                    {
                        if (e.newValue is T picked)
                        {
                            string warning = AddTarget(picked, refs, paths, avatar);
                            if (warning != null)
                            {
                                EditorUtility.DisplayDialog("PhysBone Collider Link", warning, "OK");
                                picker.SetValueWithoutNotify(obj);
                                return;
                            }
                        }
                        Delete(array, index);
                    });
                    field = picker;
                }
                field.style.marginRight = 0;
                rows.Add(field);
                Menu(field, () => Delete(array, index), external ? (Action)(() =>
                {
                    editingPath = entry.propertyPath;
                    Render();
                }) : null);
            }
        }

        private static Button ListButton(string symbol, string hint, Action onClick)
        {
            var button = new Button(onClick) { text = symbol, tooltip = hint };
            button.name = symbol == "+" ? BaseListView.footerAddButtonName : BaseListView.footerRemoveButtonName;
            button.style.marginLeft = button.style.marginRight = 0;
            button.style.fontSize = 16;
            button.style.width = 24;
            button.style.height = 20;
            button.style.paddingTop = button.style.paddingBottom = 0;
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            return button;
        }

        private static void Menu(VisualElement field, Action remove, Action edit = null)
        {
            field.AddManipulator(new ContextualMenuManipulator(e =>
            {
                if (edit != null) e.menu.AppendAction("Edit path", _ => edit());
                e.menu.AppendAction("Remove Item", _ => remove());
                e.StopPropagation();
            }));
        }

        private VisualElement Heading(VisualElement parent, string title, string key, string tip)
        {
            var line = new VisualElement { tooltip = tip };
            line.style.flexDirection = FlexDirection.Row;
            line.style.alignSelf = Align.FlexStart;
            line.style.alignItems = Align.Center;
            line.Add(new Label(title));
            var icon = new Image { image = EditorGUIUtility.FindTexture("_Help"), scaleMode = ScaleMode.ScaleToFit };
            line.Add(icon);
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.Add(line);
            parent.Add(header);
            var help = new HelpBox(tip, HelpBoxMessageType.Info);
            help.style.display = openHelp.Contains(key) ? DisplayStyle.Flex : DisplayStyle.None;
            parent.Add(help);
            line.AddManipulator(new Clickable(() =>
            {
                if (!openHelp.Remove(key)) openHelp.Add(key);
                help.style.display = openHelp.Contains(key) ? DisplayStyle.Flex : DisplayStyle.None;
            }));
            return header;
        }

        private void ResetIndices()
        {
            collapsed.Clear();
            openHelp.Clear();
            editingPath = null;
        }

        private void Delete(SerializedProperty array, int index)
        {
            var entry = array.GetArrayElementAtIndex(index);
            if (entry.propertyType == SerializedPropertyType.ObjectReference) entry.objectReferenceValue = null;
            if (array.propertyPath == "groups") ResetIndices();
            array.DeleteArrayElementAtIndex(index);
            editingPath = null;
            Save();
        }

        private void Save()
        {
            Commit();
            panel.schedule.Execute(Render);
        }

        private void Commit()
        {
            serializedObject.ApplyModifiedProperties();
            displayedGroups = serializedObject.FindProperty("groups").contentHash;
        }

        private static readonly string[] Keys =
            { "prefabPhysBones", "avatarPhysBonePaths", "prefabColliders", "avatarColliderPaths" };

        private static string Summary(SerializedProperty group)
        {
            int bones = group.FindPropertyRelative(Keys[0]).arraySize + group.FindPropertyRelative(Keys[1]).arraySize;
            int colliders = group.FindPropertyRelative(Keys[2]).arraySize + group.FindPropertyRelative(Keys[3]).arraySize;
            if (bones == 0 && colliders == 0) return "New link";
            string subject = bones == 1 ? "1 PhysBone uses" : $"{bones} PhysBones share";
            return $"{subject} {colliders} collider{(colliders == 1 ? "" : "s")}";
        }

        private string AddTarget<T>(T picked, SerializedProperty refs, SerializedProperty paths, VRCAvatarDescriptor avatar)
            where T : Component
        {
            var link = (PhysBoneColliderLink)target;
            var stage = PrefabStageUtility.GetPrefabStage(link.gameObject);
            var owner = stage != null ? stage.prefabContentsRoot : PrefabUtility.GetNearestPrefabInstanceRoot(link.gameObject);
            if (owner == null || (avatar != null && owner == avatar.gameObject)) owner = link.gameObject;
            if (picked.transform.IsChildOf(owner.transform))
            {
                for (int i = 0; i < refs.arraySize; i++)
                    if (refs.GetArrayElementAtIndex(i).objectReferenceValue == picked) return null;
                refs.GetArrayElementAtIndex(refs.arraySize++).objectReferenceValue = picked;
                return null;
            }
            if (avatar == null || !picked.transform.IsChildOf(avatar.transform))
            {
                return "Drag from the avatar hierarchy, or right-click an empty row and choose Edit path.";
            }
            string path = AnimationUtility.CalculateTransformPath(picked.transform, avatar.transform);
            if (picked.GetComponents<T>().Length != 1 || !UniquePath(picked.transform, avatar.transform))
            {
                return "Use a unique avatar path with one component of this type.";
            }
            if (path.Length == 0) path = ".";
            for (int i = 0; i < paths.arraySize; i++)
                if (paths.GetArrayElementAtIndex(i).stringValue == path) return null;
            paths.GetArrayElementAtIndex(paths.arraySize++).stringValue = path;
            return null;
        }

        private static bool UniquePath(Transform node, Transform root)
        {
            while (node != root)
            {
                if (node.name.Length == 0 || node.name.Contains("/") || node.name == ".") return false;
                foreach (Transform sibling in node.parent)
                    if (sibling != node && sibling.name == node.name) return false;
                node = node.parent;
            }
            return true;
        }
    }
}
