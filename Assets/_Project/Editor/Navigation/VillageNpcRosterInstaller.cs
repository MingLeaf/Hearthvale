using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace Hearthvale.Editor.Navigation
{
    /// <summary>
    /// Installs the four lightweight static residents, their definitions/prefabs/materials/Idle controllers,
    /// the Chinese NPC roster panel (with Noto Sans SC TMP font) and keeps the legacy debug panel hidden.
    /// </summary>
    public static class VillageNpcRosterInstaller
    {
        public const string FontPath = "Assets/_Project/Fonts/NotoSansSC-Regular.otf";
        public const string FontAssetPath = "Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset";
        public const string PortraitsRoot = "Assets/_Project/UI/Portraits";

        public sealed class StaticResidentSpec
        {
            public string ObjectName;
            public string NpcId;
            public string DisplayName;
            public NpcOccupation Occupation;
            public string AnchorId;
            public string AnchorPath;
            public string ModelFile;
            public string MaterialPrefix;
            public string[] SlotNames;
            public Color[] SlotColors;
            public float InitialFatigue;
            public float InitialSocial;
        }

        public static readonly StaticResidentSpec[] Specs =
        {
            new StaticResidentSpec
            {
                ObjectName = "BlacksmithBran", NpcId = "npc.blacksmith.bran", DisplayName = "布兰",
                Occupation = NpcOccupation.Blacksmith, AnchorId = "anchor.smithy.anvil_work",
                AnchorPath = "Village/Landmarks/Smithy/Anchors/SmithyAnvilWork",
                ModelFile = "Viking_Male", MaterialPrefix = "Blacksmith",
                SlotNames = new[] { "Skin", "Pants", "Main", "Light", "Face", "Hair" },
                SlotColors = new[]
                {
                    new Color(0.62f, 0.47f, 0.36f, 1f),
                    new Color(0.14f, 0.12f, 0.10f, 1f),
                    new Color(0.24f, 0.20f, 0.16f, 1f),
                    new Color(0.42f, 0.32f, 0.20f, 1f),
                    new Color(0.82f, 0.76f, 0.62f, 1f),
                    new Color(0.16f, 0.10f, 0.06f, 1f)
                },
                InitialFatigue = 10f, InitialSocial = 60f
            },
            new StaticResidentSpec
            {
                ObjectName = "MerchantSela", NpcId = "npc.merchant.sela", DisplayName = "塞拉",
                Occupation = NpcOccupation.Merchant, AnchorId = "anchor.market.stall_02",
                AnchorPath = "Village/Landmarks/Market/Anchors/MarketStall02",
                ModelFile = "OldClassy_Female", MaterialPrefix = "Merchant",
                SlotNames = new[] { "Shirt", "Detail", "Pants", "Skin", "Belt", "Face", "Hat", "Hair" },
                SlotColors = new[]
                {
                    new Color(0.34f, 0.26f, 0.46f, 1f),
                    new Color(0.66f, 0.56f, 0.32f, 1f),
                    new Color(0.16f, 0.14f, 0.12f, 1f),
                    new Color(0.72f, 0.55f, 0.42f, 1f),
                    new Color(0.30f, 0.22f, 0.16f, 1f),
                    new Color(0.86f, 0.80f, 0.66f, 1f),
                    new Color(0.42f, 0.30f, 0.20f, 1f),
                    new Color(0.22f, 0.13f, 0.08f, 1f)
                },
                InitialFatigue = 10f, InitialSocial = 60f
            },
            new StaticResidentSpec
            {
                ObjectName = "TavernKeeperOwen", NpcId = "npc.tavernkeeper.owen", DisplayName = "欧文",
                Occupation = NpcOccupation.TavernKeeper, AnchorId = "anchor.tavern.keeper_post",
                AnchorPath = "Village/Landmarks/Tavern/Anchors/TavernKeeperPost",
                ModelFile = "Chef_Male", MaterialPrefix = "TavernKeeper",
                SlotNames = new[] { "Clothes", "DarkClothes", "Band", "Skin", "Face", "Hair" },
                SlotColors = new[]
                {
                    new Color(0.78f, 0.72f, 0.62f, 1f),
                    new Color(0.22f, 0.18f, 0.15f, 1f),
                    new Color(0.58f, 0.24f, 0.18f, 1f),
                    new Color(0.74f, 0.56f, 0.42f, 1f),
                    new Color(0.88f, 0.82f, 0.68f, 1f),
                    new Color(0.30f, 0.22f, 0.16f, 1f)
                },
                InitialFatigue = 10f, InitialSocial = 60f
            },
            new StaticResidentSpec
            {
                ObjectName = "WoodcutterTomas", NpcId = "npc.woodcutter.tomas", DisplayName = "托马斯",
                Occupation = NpcOccupation.Woodcutter, AnchorId = "anchor.woodland.edge_work",
                AnchorPath = "Village/Environment/Woodland/Anchors/WoodlandEdgeWork",
                ModelFile = "Casual2_Male", MaterialPrefix = "Woodcutter",
                SlotNames = new[] { "Shirt", "Skin", "Pants", "Belt", "Face", "Hair" },
                SlotColors = new[]
                {
                    new Color(0.34f, 0.30f, 0.18f, 1f),
                    new Color(0.68f, 0.52f, 0.38f, 1f),
                    new Color(0.18f, 0.15f, 0.11f, 1f),
                    new Color(0.30f, 0.24f, 0.14f, 1f),
                    new Color(0.84f, 0.78f, 0.64f, 1f),
                    new Color(0.20f, 0.13f, 0.08f, 1f)
                },
                InitialFatigue = 10f, InitialSocial = 60f
            }
        };

        [MenuItem("Tools/Hearthvale/Phase 2/Install NPC Roster (Static Residents + Panel)")]
        public static void InstallFromMenu()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(VillageNpcInstaller.VillageScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var root = scene.GetRootGameObjects()[0].transform;
            var npcs = root.Find("Npcs");
            var coordinator = npcs.GetComponent<NpcSimulationCoordinator>();
            var worldRuntime = root.Find("WorldRuntime").GetComponent<WorldBootstrap>();
            InstallFromInstaller(root, coordinator, worldRuntime);
        }

        public static void InstallFromInstaller(Transform root, NpcSimulationCoordinator coordinator, WorldBootstrap worldRuntime)
        {
            var fontAsset = EnsureFontAsset();
            var referenceText = FindReferenceText(root);

            for (var i = 0; i < Specs.Length; i++)
            {
                var spec = Specs[i];
                ConfigureModelImporter(spec);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            var definitions = new NpcDefinitionAsset[Specs.Length];
            var prefabs = new GameObject[Specs.Length];
            for (var i = 0; i < Specs.Length; i++)
            {
                var spec = Specs[i];
                var controller = CreateOrUpdateIdleController(spec);
                var materials = CreateOrUpdateMaterials(spec);
                definitions[i] = CreateOrUpdateDefinition(spec);
                prefabs[i] = CreateOrUpdateStaticPrefab(spec, definitions[i], materials, controller);
            }

            var npcsRoot = root.Find("Npcs");
            if (npcsRoot == null)
            {
                throw new InvalidOperationException("Village/Npcs is missing.");
            }

            var residents = new NpcStaticResident[Specs.Length];
            for (var i = 0; i < Specs.Length; i++)
            {
                var spec = Specs[i];
                var anchor = FindTransform(root, spec.AnchorPath);
                if (anchor == null)
                {
                    throw new InvalidOperationException("Anchor missing for static resident: " + spec.AnchorPath);
                }

                var existing = npcsRoot.Find(spec.ObjectName);
                var instance = existing != null
                    ? existing.gameObject
                    : (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]);
                instance.name = spec.ObjectName;
                instance.transform.SetParent(npcsRoot, false);
                instance.transform.SetPositionAndRotation(anchor.position, anchor.rotation);

                var resident = instance.GetComponent<NpcStaticResident>();
                if (resident == null)
                {
                    resident = instance.AddComponent<NpcStaticResident>();
                }

                var animator = instance.GetComponentInChildren<Animator>(true);
                resident.Configure(definitions[i], animator, worldRuntime);
                EditorUtility.SetDirty(resident);
                residents[i] = resident;
            }

            EnsureRosterPanel(root, coordinator, residents, fontAsset, referenceText);
            AssetDatabase.SaveAssets();
            EditorUtility.SetDirty(coordinator);
            Debug.Log("[VillageNpcRosterInstaller] Installed 4 static residents and NPC roster panel.");
        }

        private static TMP_FontAsset EnsureFontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null)
            {
                if (existing.atlasTextures != null && existing.atlasTextures.Length > 0 && existing.atlasTextures[0] != null)
                {
                    return existing;
                }

                AssetDatabase.DeleteAsset(FontAssetPath);
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                throw new InvalidOperationException("Noto Sans SC font asset is missing: " + FontPath);
            }

            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            if (asset == null)
            {
                throw new InvalidOperationException("Failed to create dynamic TMP SDF font asset for Noto Sans SC.");
            }

            asset.name = "NotoSansSC-Regular SDF";
            AssetDatabase.CreateAsset(asset, FontAssetPath);
            if (asset.atlasTextures != null)
            {
                for (var i = 0; i < asset.atlasTextures.Length; i++)
                {
                    if (asset.atlasTextures[i] != null)
                    {
                        asset.atlasTextures[i].name = "NotoSansSC-Regular SDF Atlas " + i;
                        AssetDatabase.AddObjectToAsset(asset.atlasTextures[i], FontAssetPath);
                    }
                }
            }

            if (asset.material != null)
            {
                asset.material.name = "NotoSansSC-Regular SDF Material";
                AssetDatabase.AddObjectToAsset(asset.material, FontAssetPath);
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static TMP_Text FindReferenceText(Transform root)
        {
            var t = FindTransform(root, "Village/DebugCanvas/RuntimePanel/AuthoritativeStatus")?.GetComponent<TMP_Text>();
            if (t == null)
            {
                throw new InvalidOperationException("RuntimePanel/AuthoritativeStatus TMP reference is missing.");
            }

            return t;
        }

        private static void ConfigureModelImporter(StaticResidentSpec spec)
        {
            var path = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/" + spec.ModelFile + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("ModelImporter unavailable: " + path);
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                var name = string.IsNullOrEmpty(clip.name) ? clip.takeName : clip.name;
                clip.loopTime = name.EndsWith("|Idle", StringComparison.Ordinal);
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static Material[] CreateOrUpdateMaterials(StaticResidentSpec spec)
        {
            const string root = "Assets/_Project/Materials/Npc";
            EnsureFolder(root);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader was not found.");
            }

            var materials = new Material[spec.SlotNames.Length];
            for (var i = 0; i < spec.SlotNames.Length; i++)
            {
                var path = root + "/" + spec.MaterialPrefix + "_" + spec.SlotNames[i] + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = shader;
                material.SetColor("_BaseColor", spec.SlotColors[i]);
                material.SetFloat("_Smoothness", 0.08f);
                material.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(material);
                materials[i] = material;
            }

            return materials;
        }

        private static AnimatorController CreateOrUpdateIdleController(StaticResidentSpec spec)
        {
            EnsureFolder("Assets/_Project/Animations/Npc");
            var modelPath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/" + spec.ModelFile + ".fbx";
            var sourceIdle = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal) && c.name.EndsWith("|Idle", StringComparison.Ordinal));
            if (sourceIdle == null)
            {
                throw new InvalidOperationException(spec.ModelFile + " has no |Idle clip.");
            }

            var clipPath = "Assets/_Project/Animations/Npc/" + spec.MaterialPrefix + "_Idle.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = UnityEngine.Object.Instantiate(sourceIdle);
                clip.name = spec.MaterialPrefix + "_Idle";
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            var controllerPath = "Assets/_Project/Animations/Npc/" + spec.MaterialPrefix + "Idle.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                var stateMachine = controller.layers[0].stateMachine;
                var state = stateMachine.AddState("Idle");
                state.motion = clip;
                stateMachine.defaultState = state;
                EditorUtility.SetDirty(controller);
            }

            return controller;
        }

        private static NpcDefinitionAsset CreateOrUpdateDefinition(StaticResidentSpec spec)
        {
            EnsureFolder("Assets/_Project/Configs/Npcs");
            var path = "Assets/_Project/Configs/Npcs/Npc_" + spec.MaterialPrefix + "_" + spec.ObjectName + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<NpcDefinitionAsset>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<NpcDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, path);
            }

            var serialized = new SerializedObject(definition);
            SetString(serialized, "npcId", spec.NpcId);
            SetString(serialized, "displayName", spec.DisplayName);
            SetInt(serialized, "occupation", (int)spec.Occupation);
            SetString(serialized, "initialAnchorId", spec.AnchorId);
            SetFloat(serialized, "initialFatigue", spec.InitialFatigue);
            SetFloat(serialized, "initialSocial", spec.InitialSocial);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static GameObject CreateOrUpdateStaticPrefab(StaticResidentSpec spec, NpcDefinitionAsset definition,
            IReadOnlyList<Material> materials, RuntimeAnimatorController controller)
        {
            EnsureFolder("Assets/_Project/Prefabs/Npcs");
            var modelPath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/" + spec.ModelFile + ".fbx";
            var modelSource = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelSource == null)
            {
                throw new InvalidOperationException(spec.ModelFile + " model failed to load.");
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelSource);
            model.name = spec.ModelFile;
            model.transform.SetParent(null, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var animator = model.GetComponentInChildren<Animator>(true);
            if (renderer == null || animator == null)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException(spec.ModelFile + " SkinnedMeshRenderer/Animator is missing.");
            }

            if (animator.avatar == null || !animator.avatar.isValid)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException(spec.ModelFile + " must have a valid Avatar.");
            }

            var slotCount = renderer.sharedMaterials.Length;
            if (slotCount != spec.SlotNames.Length)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException($"{spec.ModelFile} expected {spec.SlotNames.Length} material slots, actual={slotCount}.");
            }

            var materialsToAssign = new Material[slotCount];
            for (var i = 0; i < slotCount; i++)
            {
                materialsToAssign[i] = materials[i];
            }

            var rawBounds = renderer.bounds;
            var visualScale = 1.8f / Mathf.Max(0.01f, rawBounds.size.y);
            var visualFootOffset = 0.04f - rawBounds.min.y * visualScale;

            var root = new GameObject(spec.ObjectName);
            root.transform.localScale = Vector3.one;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * visualScale;
            visual.transform.localPosition = Vector3.up * visualFootOffset;
            model.transform.SetParent(visual.transform, false);
            renderer.sharedMaterials = materialsToAssign;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var resident = root.AddComponent<NpcStaticResident>();
            SetReference(resident, "definitionAsset", definition);
            SetReference(resident, "animator", animator);

            var prefabPath = "Assets/_Project/Prefabs/Npcs/Npc_" + spec.MaterialPrefix + "_" + spec.ObjectName + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out var success);
            UnityEngine.Object.DestroyImmediate(root);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("Failed to save static resident prefab: " + prefabPath);
            }

            return prefab;
        }

        private static void EnsureRosterPanel(Transform root, NpcSimulationCoordinator coordinator,
            NpcStaticResident[] residents, TMP_FontAsset fontAsset, TMP_Text referenceText)
        {
            var debugCanvas = FindTransform(root, "Village/DebugCanvas") as RectTransform;
            if (debugCanvas == null)
            {
                throw new InvalidOperationException("Village/DebugCanvas missing.");
            }

            var existingPanel = debugCanvas.Find("NpcRosterPanel");
            if (existingPanel != null)
            {
                // The roster panel is fully generated by this installer; rebuild it to drop stale hierarchy.
                UnityEngine.Object.DestroyImmediate(existingPanel.gameObject);
            }

            var panel = EnsureUiObject(debugCanvas, "NpcRosterPanel", typeof(CanvasRenderer), typeof(NpcRosterView));
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(24f, -24f);
            panel.sizeDelta = new Vector2(760f, 520f);

            var body = EnsureUiObject(panel, "Body", typeof(CanvasRenderer), typeof(Image));
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            body.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.10f, 0.92f);
            body.GetComponent<Image>().raycastTarget = true;

            // The toggle button is a later sibling of Body so it stays visible and on top when Body is hidden.
            var toggle = EnsureButton(panel, "ToggleButton", "村民", new Vector2(630f, -8f), new Vector2(116f, 30f), referenceText);
            toggle.GetComponentInChildren<TMP_Text>().font = fontAsset;

            var title = EnsureText(body, "Title", new Vector2(18f, -12f), new Vector2(420f, 26f), 20f, referenceText);
            title.text = "村民";
            title.font = fontAsset;

            var entries = new NpcRosterView.Entry[5];
            for (var i = 0; i < 5; i++)
            {
                var row = EnsureUiObject(body, "Entry" + i, typeof(CanvasRenderer), typeof(Image), typeof(Button));
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = new Vector2(0f, 1f);
                row.pivot = new Vector2(0f, 1f);
                row.anchoredPosition = new Vector2(18f, -50f - i * 56f);
                row.sizeDelta = new Vector2(340f, 50f);
                var rowImage = row.GetComponent<Image>();
                rowImage.color = new Color(0.18f, 0.16f, 0.12f, 0.95f);
                var rowButton = row.GetComponent<Button>();
                rowButton.targetGraphic = rowImage;

                var portraitRect = EnsureUiObject(row, "Portrait", typeof(CanvasRenderer), typeof(Image));
                portraitRect.anchorMin = new Vector2(0f, 1f);
                portraitRect.anchorMax = new Vector2(0f, 1f);
                portraitRect.pivot = new Vector2(0f, 1f);
                portraitRect.anchoredPosition = new Vector2(4f, -4f);
                portraitRect.sizeDelta = new Vector2(42f, 42f);
                var portrait = portraitRect.GetComponent<Image>();
                portrait.sprite = LoadPortraitSprite(i);
                portrait.color = Color.white;
                portrait.raycastTarget = false;
                portrait.preserveAspect = true;

                var nameLabel = EnsureText(row, "Name", new Vector2(52f, -4f), new Vector2(150f, 22f), 16f, referenceText);
                nameLabel.font = fontAsset;
                var jobLabel = EnsureText(row, "Job", new Vector2(52f, -26f), new Vector2(150f, 20f), 13f, referenceText);
                jobLabel.font = fontAsset;

                entries[i] = new NpcRosterView.Entry
                {
                    rowButton = rowButton, portrait = portrait, nameLabel = nameLabel, jobLabel = jobLabel
                };
            }

            var detail = EnsureText(body, "DetailTitle", new Vector2(380f, -50f), new Vector2(360f, 26f), 18f, referenceText);
            detail.font = fontAsset;
            var identity = EnsureText(body, "Identity", new Vector2(380f, -84f), new Vector2(360f, 44f), 13f, referenceText);
            identity.font = fontAsset;
            var position = EnsureText(body, "Position", new Vector2(380f, -136f), new Vector2(360f, 44f), 13f, referenceText);
            position.font = fontAsset;
            var needs = EnsureText(body, "Needs", new Vector2(380f, -188f), new Vector2(360f, 26f), 14f, referenceText);
            needs.font = fontAsset;
            var activity = EnsureText(body, "Activity", new Vector2(380f, -220f), new Vector2(360f, 44f), 13f, referenceText);
            activity.font = fontAsset;

            var dialogueButtons = new Button[4];
            var labels = new[] { "打招呼", "闲聊", "询问", "告别" };
            for (var i = 0; i < 4; i++)
            {
                var b = EnsureButton(body, "Dialogue" + i, labels[i], new Vector2(380f + i * 88f, -276f), new Vector2(80f, 30f), referenceText);
                b.GetComponentInChildren<TMP_Text>().font = fontAsset;
                b.interactable = false;
                dialogueButtons[i] = b;
            }

            var history = EnsureText(body, "History", new Vector2(380f, -320f), new Vector2(360f, 120f), 13f, referenceText);
            history.font = fontAsset;
            history.text = "暂无对话记录";

            var focusNote = EnsureText(body, "FocusNote", new Vector2(380f, -456f), new Vector2(360f, 20f), 12f, referenceText);
            focusNote.font = fontAsset;
            focusNote.text = string.Empty;

            EnsureTmpFallback(fontAsset);

            var view = panel.GetComponent<NpcRosterView>();
            SetReference(view, "coordinator", coordinator);
            var serialized = new SerializedObject(view);
            var residentsProp = serialized.FindProperty("staticResidents");
            residentsProp.arraySize = residents.Length;
            for (var i = 0; i < residents.Length; i++)
            {
                residentsProp.GetArrayElementAtIndex(i).objectReferenceValue = residents[i];
            }

            var entriesProp = serialized.FindProperty("entries");
            entriesProp.arraySize = entries.Length;
            for (var i = 0; i < entries.Length; i++)
            {
                var e = entriesProp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("rowButton").objectReferenceValue = entries[i].rowButton;
                e.FindPropertyRelative("portrait").objectReferenceValue = entries[i].portrait;
                e.FindPropertyRelative("nameLabel").objectReferenceValue = entries[i].nameLabel;
                e.FindPropertyRelative("jobLabel").objectReferenceValue = entries[i].jobLabel;
            }

            serialized.FindProperty("panelRoot").objectReferenceValue = body;
            serialized.FindProperty("toggleButton").objectReferenceValue = toggle;
            serialized.FindProperty("detailTitle").objectReferenceValue = detail;
            serialized.FindProperty("identityText").objectReferenceValue = identity;
            serialized.FindProperty("positionText").objectReferenceValue = position;
            serialized.FindProperty("needsText").objectReferenceValue = needs;
            serialized.FindProperty("activityText").objectReferenceValue = activity;
            serialized.FindProperty("historyText").objectReferenceValue = history;
            serialized.FindProperty("focusStatusText").objectReferenceValue = focusNote;
            var cameraSystem = root.Find("Camera") != null ? root.Find("Camera").GetComponent<CameraSystemController>() : null;
            if (cameraSystem != null)
            {
                serialized.FindProperty("cameraSystem").objectReferenceValue = cameraSystem;
            }
            var dialogueProp = serialized.FindProperty("dialogueButtons");
            dialogueProp.arraySize = dialogueButtons.Length;
            for (var i = 0; i < dialogueButtons.Length; i++)
            {
                dialogueProp.GetArrayElementAtIndex(i).objectReferenceValue = dialogueButtons[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
        }


        private static Sprite LoadPortraitSprite(int entryIndex)
        {
            var npcId = entryIndex == 0
                ? "npc.farmer.mira"
                : Specs[entryIndex - 1].NpcId;
            var path = PortraitsRoot + "/portrait_" + npcId.Replace('.', '_') + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Portrait texture is missing: " + path);
            }

            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("Portrait sprite failed to load: " + path);
            }

            return sprite;
        }

        private static void EnsureTmpFallback(TMP_FontAsset fontAsset)
        {
            const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(settingsPath);
            if (settings == null)
            {
                throw new InvalidOperationException("TMP Settings asset is missing: " + settingsPath);
            }

            var serialized = new SerializedObject(settings);
            var fallbacks = serialized.FindProperty("m_fallbackFontAssets");
            if (fallbacks == null)
            {
                throw new InvalidOperationException("TMP Settings.m_fallbackFontAssets is missing.");
            }

            for (var i = 0; i < fallbacks.arraySize; i++)
            {
                if (ReferenceEquals(fallbacks.GetArrayElementAtIndex(i).objectReferenceValue, fontAsset))
                {
                    return;
                }
            }

            fallbacks.arraySize++;
            fallbacks.GetArrayElementAtIndex(fallbacks.arraySize - 1).objectReferenceValue = fontAsset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private static RectTransform EnsureUiObject(RectTransform parent, string name, params Type[] componentTypes)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                var existingGo = existing.gameObject;
                foreach (var type in componentTypes)
                {
                    if (existingGo.GetComponent(type) == null)
                    {
                        existingGo.AddComponent(type);
                    }
                }

                return existingGo.GetComponent<RectTransform>();
            }

            var allTypes = componentTypes.Concat(new[] { typeof(RectTransform) }).Distinct().ToArray();
            var go = new GameObject(name, allTypes);
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static TMP_Text EnsureText(RectTransform parent, string name, Vector2 position, Vector2 size,
            float fontSize, TMP_Text referenceText)
        {
            var rect = EnsureUiObject(parent, name, typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = rect.GetComponent<TextMeshProUGUI>();
            text.font = referenceText.font;
            text.fontSize = fontSize;
            text.color = new Color(0.88f, 0.82f, 0.68f, 1f);
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.Left;
            text.enableWordWrapping = true;
            return text;
        }

        private static Button EnsureButton(RectTransform parent, string name, string label, Vector2 position, Vector2 size,
            TMP_Text referenceText)
        {
            var rect = EnsureUiObject(parent, name, typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rect.GetComponent<Image>();
            image.color = new Color(0.28f, 0.22f, 0.12f, 0.95f);
            var button = rect.GetComponent<Button>();
            button.targetGraphic = image;
            var labelText = EnsureText(rect, "Label", Vector2.zero, size, 13f, referenceText);
            labelText.text = label;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.enableWordWrapping = false;
            labelText.rectTransform.anchorMin = Vector2.zero;
            labelText.rectTransform.anchorMax = Vector2.one;
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(target.GetType().Name + "." + propertyName + " is not serialized.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(SerializedObject serialized, string propertyName, float value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(propertyName + " is not serialized.");
            }

            property.floatValue = value;
        }

        private static void SetInt(SerializedObject serialized, string propertyName, int value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(propertyName + " is not serialized.");
            }

            property.intValue = value;
        }

        private static void SetString(SerializedObject serialized, string propertyName, string value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(propertyName + " is not serialized.");
            }

            property.stringValue = value;
        }

        private static Transform FindTransform(Transform root, string path)
        {
            if (root == null)
            {
                return null;
            }

            var parts = path.Split('/');
            if (parts.Length == 0 || !string.Equals(root.name, parts[0], StringComparison.Ordinal))
            {
                return null;
            }

            var current = root;
            for (var index = 1; index < parts.Length && current != null; index++)
            {
                current = current.Find(parts[index]);
            }

            return current;
        }

        private static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }
    }
}
