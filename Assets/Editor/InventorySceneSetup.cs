using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using InventorySystem.Core;
using InventorySystem.Player;
using InventorySystem.UI;

namespace InventorySystem.EditorTools
{
    /// <summary>
    /// Menu "Tools > Inventory > Crea interfaccia": aggiunge a SampleScene Canvas, griglia,
    /// livello di trascinamento ed EventSystem, e collega la camera a MouseLook.
    /// </summary>
    public static class InventorySceneSetup
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tools/Inventory/Crea interfaccia")]
        private static void CreateUI()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);

            if (Object.FindAnyObjectByType<InventoryUI>() != null)
            {
                Debug.LogWarning("[InventorySceneSetup] L'interfaccia esiste gia', non faccio nulla.");
                return;
            }

            var inventory = Object.FindAnyObjectByType<Inventory>();
            var slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SlotUI.prefab");
            var dragIcon = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DragIcon.prefab").GetComponent<Image>();

            var canvas = CreateCanvas("InventoryCanvas", 0);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var dragLayer = CreateCanvas("DragLayerCanvas", 10); // sopra agli slot, senza raycaster

            // Pannello in basso al centro: 2 righe da 10 slot.
            var panel = new GameObject("InventoryPanel", typeof(Image), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            panel.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 32f);

            var background = panel.GetComponent<Image>();
            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            background.type = Image.Type.Sliced;
            background.color = new Color(0.06f, 0.07f, 0.1f, 0.85f);

            var grid = panel.GetComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(16, 16, 16, 16);
            grid.cellSize = new Vector2(80f, 80f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 10;

            var fitter = panel.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Assign(canvas.gameObject.AddComponent<InventoryUI>(),
                ("inventory", inventory),
                ("slotPrefab", slotPrefab),
                ("slotContainer", panel.transform),
                ("itemUser", inventory.gameObject),
                ("dragLayerCanvas", dragLayer),
                ("dragIconPrefab", dragIcon));

            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            Assign(Object.FindAnyObjectByType<MouseLook>(), ("cameraTransform", Camera.main.transform));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[InventorySceneSetup] Interfaccia creata e scena salvata.");
        }

        private static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.gameObject.layer = LayerMask.NameToLayer("UI");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void Assign(Component component, params (string field, Object value)[] references)
        {
            var serialized = new SerializedObject(component);
            foreach (var (field, value) in references)
                serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
