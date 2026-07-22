// ChineseBuildingsSpawner.cs
//
// Loads the AI-generated oriental Chinese building meshes (GLB files produced
// with Higgsfield and stored under Assets/StreamingAssets/ChineseBuildings) at
// run time using the glTFast package, then places, scales and grounds them in
// front of the scene camera.
//
// A runtime loader is used instead of pre-imported prefabs so the .glb assets
// stay engine-agnostic and the scene has no hard binary dependencies. Press
// Play and the buildings appear in the OutdoorsScene.

using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

[AddComponentMenu("Bear Rule/Chinese Buildings Spawner")]
public class ChineseBuildingsSpawner : MonoBehaviour
{
    [System.Serializable]
    public struct Building
    {
        [Tooltip("File name inside Assets/StreamingAssets/ChineseBuildings")]
        public string fileName;
        public Vector3 position;
        public Vector3 eulerAngles;
        [Tooltip("Target height in metres the model is normalised to.")]
        public float targetHeight;
    }

    [Header("Buildings (relative to StreamingAssets/ChineseBuildings)")]
    public Building[] buildings = new Building[]
    {
        new Building { fileName = "pagoda.glb", position = new Vector3(0f, 0f, 8f),   eulerAngles = new Vector3(0f, 200f, 0f), targetHeight = 6.5f },
        new Building { fileName = "house.glb",  position = new Vector3(-7.5f, 0f, 9f), eulerAngles = new Vector3(0f, 150f, 0f), targetHeight = 3.8f },
        new Building { fileName = "gate.glb",   position = new Vector3(7f, 0f, 10f),   eulerAngles = new Vector3(0f, 215f, 0f), targetHeight = 5f },
    };

    [Header("Ground")]
    public bool createGround = true;
    public Color groundColor = new Color(0.42f, 0.40f, 0.35f, 1f);
    public Vector3 groundCenter = new Vector3(0f, 0f, 8f);
    public float groundSize = 80f;

    const string SubFolder = "ChineseBuildings";

    async void Start()
    {
        EnsureDefaults();

        if (createGround)
            CreateGround();

        foreach (var b in buildings)
            await LoadBuilding(b);
    }

    // Guarantees sensible placement even if the serialized array is empty.
    void EnsureDefaults()
    {
        if (buildings != null && buildings.Length > 0)
            return;

        buildings = new Building[]
        {
            new Building { fileName = "pagoda.glb", position = new Vector3(0f, 0f, 8f),   eulerAngles = new Vector3(0f, 200f, 0f), targetHeight = 6.5f },
            new Building { fileName = "house.glb",  position = new Vector3(-7.5f, 0f, 9f), eulerAngles = new Vector3(0f, 150f, 0f), targetHeight = 3.8f },
            new Building { fileName = "gate.glb",   position = new Vector3(7f, 0f, 10f),   eulerAngles = new Vector3(0f, 215f, 0f), targetHeight = 5f },
        };
    }

    async Task LoadBuilding(Building b)
    {
        string path = Path.Combine(Application.streamingAssetsPath, SubFolder, b.fileName);

        byte[] data = await ReadAllBytes(path);
        if (data == null || data.Length == 0)
        {
            Debug.LogError($"[ChineseBuildings] Could not read '{path}'.");
            return;
        }

        var gltf = new GltfImport();
        bool loaded = await gltf.LoadGltfBinary(data);
        if (!loaded)
        {
            Debug.LogError($"[ChineseBuildings] glTFast failed to parse '{b.fileName}'.");
            return;
        }

        var root = new GameObject(Path.GetFileNameWithoutExtension(b.fileName));
        root.transform.SetParent(transform, false);
        root.transform.position = b.position;
        root.transform.eulerAngles = b.eulerAngles;

        bool instantiated = await gltf.InstantiateMainSceneAsync(root.transform);
        if (!instantiated)
        {
            Debug.LogError($"[ChineseBuildings] Failed to instantiate '{b.fileName}'.");
            return;
        }

        NormalizeAndGround(root, b.targetHeight, b.position);
    }

    // Scale the model to targetHeight metres and drop it so its base rests on y = 0.
    static void NormalizeAndGround(GameObject go, float targetHeight, Vector3 anchor)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        if (targetHeight > 0f && bounds.size.y > 0.0001f)
        {
            float factor = targetHeight / bounds.size.y;
            go.transform.localScale *= factor;
        }

        // Recompute world bounds after scaling and rest the base on the ground.
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float groundOffset = bounds.min.y;
        go.transform.position += new Vector3(anchor.x - bounds.center.x, -groundOffset, anchor.z - bounds.center.z);
    }

    void CreateGround()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(transform, false);
        ground.transform.position = groundCenter;
        // A Unity plane is 10x10 units at scale 1.
        ground.transform.localScale = new Vector3(groundSize / 10f, 1f, groundSize / 10f);

        var shader = Shader.Find("HDRP/Lit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader != null)
        {
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", groundColor);
            else if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", groundColor);
            ground.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }

    static async Task<byte[]> ReadAllBytes(string path)
    {
        // On desktop/editor the streaming assets path is a direct file path.
        // On platforms where it is a URL (Android), fall back to a web request.
        if (!path.Contains("://"))
            return File.Exists(path) ? File.ReadAllBytes(path) : null;

        using var req = UnityEngine.Networking.UnityWebRequest.Get(path);
        var op = req.SendWebRequest();
        while (!op.isDone)
            await Task.Yield();
        return req.result == UnityEngine.Networking.UnityWebRequest.Result.Success
            ? req.downloadHandler.data
            : null;
    }
}
