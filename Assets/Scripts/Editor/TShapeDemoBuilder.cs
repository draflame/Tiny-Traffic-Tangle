using System.IO;
using TTT.Data;
using TTT.Level;
using TTT.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TTT.Editor
{
    public static class TShapeDemoBuilder
    {
        private const string Root = "Assets/Demo/TShape";

        [MenuItem("TTT/Create T Shape Demo")]
        public static void Create()
        {
            var scenePath = Root + "/TShapeDemo.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null) return;
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory("Assets/Materials/Board");
            Directory.CreateDirectory("Assets/Materials/Car");
            Directory.CreateDirectory("Assets/Prefabs/Board");
            Directory.CreateDirectory("Assets/Prefabs/Car");
            Directory.CreateDirectory("Assets/ScriptableObjects/Car/Colors");
            Directory.CreateDirectory("Assets/ScriptableObjects/Levels");
            Directory.CreateDirectory("Assets/ScriptableObjects/Board");
            AssetDatabase.Refresh();

            var floorMaterial = MaterialAsset("Floor", new Color(0.075f, 0.09f, 0.16f));
            var wallMaterial = MaterialAsset("Wall", new Color(0.40f, 0.32f, 0.53f));
            var borderMaterial = MaterialAsset("Border", new Color(0.94f, 0.72f, 0.46f));
            var bodyMaterial = MaterialAsset("Body", Color.white);
            var windowMaterial = MaterialAsset("Window", new Color(0.12f, 0.29f, 0.38f));
            var wheelMaterial = MaterialAsset("Wheel", new Color(0.025f, 0.03f, 0.045f));
            var floor = TilePrefab("Floor", floorMaterial);
            var wall = TilePrefab("Wall", wallMaterial);
            var border = BorderPrefab(borderMaterial);
            var car = CarPrefab(bodyMaterial, windowMaterial, wheelMaterial);
            var red = ColorAsset("Red", new Color(0.94f, 0.14f, 0.18f));
            var green = ColorAsset("Green", new Color(0.28f, 0.78f, 0.25f));
            var blue = ColorAsset("Blue", new Color(0.1f, 0.6f, 1f));

            var levelPath = "Assets/ScriptableObjects/Levels/Level_TShape.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(levelPath);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(level, levelPath);
            }
            var terrain = new CellType[49];
            for (var y = 3; y <= 5; y++)
                for (var x = 1; x <= 5; x++) terrain[x + y * 7] = CellType.Floor;
            for (var y = 0; y < 3; y++) terrain[3 + y * 7] = CellType.Floor;
            var spawns = new CarSpawnData[9];
            for (var i = 0; i < 3; i++)
            {
                spawns[i] = new CarSpawnData(new Vector2Int(1, 3 + i), green);
                spawns[3 + i] = new CarSpawnData(new Vector2Int(5, 3 + i), red);
                spawns[6 + i] = new CarSpawnData(new Vector2Int(3, i), blue);
            }
            level.SetLayout(7, 7, terrain, spawns, new[] { new Vector2Int(3, 0) });
            Set(level, "levelId", "t-shape-demo");
            EditorUtility.SetDirty(level);

            var configPath = "Assets/ScriptableObjects/Board/BoardVisualConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<BoardVisualConfig>(configPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BoardVisualConfig>();
                AssetDatabase.CreateAsset(config, configPath);
            }
            Set(config, "floorPrefab", floor);
            Set(config, "wallPrefab", wall);
            Set(config, "borderPrefab", border);
            Set(config, "carPrefab", car);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            var previousScene = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = new GameObject("TShapeBoard");
                var setup = root.AddComponent<LevelSetup>();
                var boardRoot = new GameObject("BoardRoot").transform;
                boardRoot.SetParent(root.transform, false);
                Set(setup, "level", level);
                Set(setup, "visualConfig", config);
                Set(setup, "boardRoot", boardRoot);
                var generator = root.AddComponent<BoardGenerator>();
                generator.Generate();

                var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camera.tag = "MainCamera";
                camera.transform.position = new Vector3(0f, 16f, -10f);
                camera.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
                var cameraComponent = camera.GetComponent<Camera>();
                cameraComponent.orthographic = true;
                cameraComponent.orthographicSize = 7.8f;
                cameraComponent.clearFlags = CameraClearFlags.SolidColor;
                cameraComponent.backgroundColor = new Color(0.075f, 0.065f, 0.105f);
                var light = new GameObject("Directional Light", typeof(Light));
                light.transform.rotation = Quaternion.Euler(60f, -25f, 0f);
                light.GetComponent<Light>().type = LightType.Directional;
                light.GetComponent<Light>().intensity = 1.2f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.65f, 0.65f, 0.7f);
                EditorSceneManager.SaveScene(scene, scenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
            }
        }

        private static Material MaterialAsset(string name, Color color)
        {
            var group = name == "Floor" || name == "Wall" || name == "Border" ? "Board" : "Car";
            var path = "Assets/Materials/" + group + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit shader is required.");
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject TilePrefab(string name, Material material)
        {
            var root = new GameObject(name);
            Cube("Surface", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(1f, 0.2f, 1f), material);
            return SavePrefab(root, name);
        }

        private static GameObject BorderPrefab(Material material)
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "Border";
            root.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(root.GetComponent<Collider>());
            return SavePrefab(root, "Border");
        }

        private static GameObject CarPrefab(Material body, Material window, Material wheel)
        {
            var root = new GameObject("Car");
            var bodyRenderer = Cube("Body", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.36f, 1.1f), body);
            Cube("Cabin", root.transform, new Vector3(0f, 0.57f, 0.12f), new Vector3(0.55f, 0.25f, 0.5f), window);
            Cube("Front", root.transform, new Vector3(0f, 0.48f, -0.37f), new Vector3(0.55f, 0.05f, 0.24f), body);
            foreach (var x in new[] { -0.36f, 0.36f })
                foreach (var z in new[] { -0.35f, 0.35f })
                    Cube("Wheel", root.transform, new Vector3(x, 0.17f, z), new Vector3(0.12f, 0.28f, 0.25f), wheel);
            var view = root.AddComponent<CarView>();
            root.AddComponent<CarSelectionFeedback>();
            var serialized = new SerializedObject(view);
            var renderers = serialized.FindProperty("bodyRenderers");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = bodyRenderer;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = root.transform.Find("Front").GetComponent<Renderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.35f, 0f);
            collider.size = new Vector3(0.82f, 0.7f, 1.15f);
            return SavePrefab(root, "Car");
        }

        private static Renderer Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            var renderer = cube.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            var group = name == "Car" ? "Car" : "Board";
            try { return PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/" + group + "/" + name + ".prefab"); }
            finally { Object.DestroyImmediate(root); }
        }

        private static CarColorDefinition ColorAsset(string name, Color color)
        {
            var path = "Assets/ScriptableObjects/Car/Colors/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<CarColorDefinition>(path);
            if (existing != null) return existing;
            var definition = ScriptableObject.CreateInstance<CarColorDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("displayColor").colorValue = color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
