using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡外的城市背景：依鏡頭位置改變每一層的位置與角度。
    /// 側牆改變寬窄、道路改變斜度、正面只平移，合起來等於鏡頭真的在樓群裡移動。
    /// 圖片與 layers.json 在 Resources/CityN，由 MapBuilder 放進關卡場景。
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ParallaxCity : MonoBehaviour
    {
        [Serializable]
        private sealed class Layer
        {
            public string file;
            public string kind;
            public float par;
            public float x;
            public float y;
            public float w;
            public float h;
        }

        [Serializable]
        private sealed class LayerList
        {
            public Layer[] items;
        }

        // 產圖時的鏡頭：消失點、焦距與畫面高度（像素）
        private const float CenterX = 1290f;
        private const float CenterY = 400f;
        private const float Focal = 1100f;
        private const float ViewHeight = 1408f;
        private const float ViewWidth = 2700f;
        private const int FirstOrder = -500;

        [SerializeField] private string folder = "City1";
        [Tooltip("關卡範圍（世界座標），鏡頭在這個範圍內移動時背景走完整個行程")]
        [SerializeField] private Rect levelBounds = new Rect(0f, -40f, 92f, 40f);
        [Tooltip("背景鏡頭左右與上下的最大行程；圖片只準備到 4.2 與 1.15")]
        [SerializeField, Range(0f, 4.2f)] private float travelX = 4.2f;
        [SerializeField, Range(0f, 1.15f)] private float travelY = 1.15f;

        private readonly Vector3[] _corners = new Vector3[4];
        private Layer[] _layers = new Layer[0];
        private Mesh[] _meshes = new Mesh[0];
        private Material[] _materials = new Material[0];
        private Camera _camera;
        private CityTraffic _traffic;

        /// <summary>已經載入圖片的層數。</summary>
        public int LoadedLayers { get; private set; }

        public int LayerCount
        {
            get { return _layers.Length; }
        }

        public void Configure(string cityFolder, Rect bounds)
        {
            folder = cityFolder;
            levelBounds = bounds;
        }

        private void Awake()
        {
            TextAsset json = Resources.Load<TextAsset>(folder + "/layers");
            Shader shader = Shader.Find("Sprites/Default");
            if (json == null || shader == null)
            {
                Debug.LogWarning("[City] 找不到背景 " + folder);
                enabled = false;
                return;
            }

            _layers = JsonUtility.FromJson<LayerList>("{\"items\":" + json.text + "}").items;
            _meshes = new Mesh[_layers.Length];
            _materials = new Material[_layers.Length];
            for (int i = 0; i < _layers.Length; i++)
            {
                Create(i, shader);
                if (_traffic == null && _layers[i].file.EndsWith("_main.png"))
                {
                    _traffic = CityTraffic.Create(transform, folder[folder.Length - 1] - '0', FirstOrder + i * 2 + 1);
                }
            }
        }

        private void Create(int index, Shader shader)
        {
            string file = _layers[index].file;
            Texture2D texture = Resources.Load<Texture2D>(folder + "/Layers/" + file.Substring(0, file.LastIndexOf('.')));
            if (texture == null)
            {
                Debug.LogWarning("[City] 缺少圖片 " + folder + "/" + file);
                return;
            }

            var child = new GameObject(file);
            child.transform.SetParent(transform, false);
            var mesh = new Mesh { name = file };
            mesh.MarkDynamic();
            mesh.vertices = _corners;
            mesh.uv = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = child.AddComponent<MeshRenderer>();
            _materials[index] = new Material(shader) { mainTexture = texture };
            view.sharedMaterial = _materials[index];
            view.sortingOrder = FirstOrder + index * 2; // 中間留給飛行車
            _meshes[index] = mesh;
            LoadedLayers++;
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    return;
                }
            }

            Vector3 position = _camera.transform.position;
            transform.SetPositionAndRotation(new Vector3(position.x, position.y, 0f), Quaternion.identity);
            float height = _camera.orthographicSize * 2f;
            // 畫面比 16:9 更寬時放大，避免兩側露出空白
            float unit = Mathf.Max(height / ViewHeight, height * _camera.aspect / ViewWidth);
            float dx = Mathf.Clamp((position.x - levelBounds.center.x) / Mathf.Max(1f, levelBounds.width * 0.5f), -1f, 1f) * travelX;
            float dy = Mathf.Clamp((position.y - levelBounds.center.y) / Mathf.Max(1f, levelBounds.height * 0.5f), -1f, 1f) * travelY;
            for (int i = 0; i < _layers.Length; i++)
            {
                if (_meshes[i] == null)
                {
                    continue;
                }

                Layer layer = _layers[i];
                _corners[0] = Place(layer, layer.x, layer.y, dx, dy, unit, height);
                _corners[1] = Place(layer, layer.x + layer.w, layer.y, dx, dy, unit, height);
                _corners[2] = Place(layer, layer.x + layer.w, layer.y + layer.h, dx, dy, unit, height);
                _corners[3] = Place(layer, layer.x, layer.y + layer.h, dx, dy, unit, height);
                _meshes[i].SetVertices(_corners);
            }

            if (_traffic != null)
            {
                _traffic.Draw(Time.time, new Vector2(dx, dy), unit, height, Focal, CenterY);
            }
        }

        private static Vector3 Place(Layer layer, float x, float y, float dx, float dy, float unit, float height)
        {
            float near = 0f; // 焦距 ÷ 深度
            switch (layer.kind)
            {
                case "T": // 正面：深度固定
                    near = Focal / layer.par;
                    break;
                case "W": // 側牆：越靠畫面外側越近
                    near = (x - CenterX) / layer.par;
                    break;
                case "G": // 道路：越靠下越近
                    near = (CenterY - y) / layer.par;
                    break;
            }

            return new Vector3((x - near * dx - CenterX) * unit, height * 0.5f - (y + near * dy) * unit, 0f);
        }

        private void OnDestroy()
        {
            if (_traffic != null)
            {
                _traffic.Destroy();
            }

            foreach (Mesh mesh in _meshes)
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }

            foreach (Material material in _materials)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }
        }
    }
}
