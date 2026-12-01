using System.Collections;
using UnityEngine;

// Один заказ в сцене hrust babaya. Первую нарезку делает KnifeTool.
public class OneJarOrder : MonoBehaviour
{
    public Transform jarRoot, rim, lid, pepper, tableSpot;
    public Camera gameCamera;
    public GameObject pepperModel;
    enum Step { Cut, Halves, Pepper, Lid, Closing, Send, Done }
    Step step;
    readonly Transform[] halves = new Transform[2];
    readonly bool[] packed = new bool[2];
    Transform held;
    Vector3 home, grabOffset;
    float depth;
    Renderer glass;
    bool ready;
    float nextLook;

    void Reset()
    {
        var scene = gameObject.scene;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
            {
                switch (part.name)
                {
                    case "Banka2": jarRoot = part; break;
                    case "LidPoint": rim = part; break;
                    case "Krishka.001": lid = part; break;
                    case "OrderSpot": tableSpot = part; break;
                }
            }
        gameCamera = Camera.main;
#if UNITY_EDITOR
        pepperModel = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/models/perets/perez.fbx");
#endif
    }

    void Start()
    {
        if (!gameCamera) gameCamera = Camera.main;
        ready = jarRoot && rim && lid && gameCamera && tableSpot && (pepper || pepperModel);
        if (!ready) { UnityEngine.Debug.LogWarning("OneJarOrder: заполни поля на объекте Order."); return; }
        if (tableSpot.IsChildOf(jarRoot)) { ready = false; UnityEngine.Debug.LogWarning("OrderSpot должен находиться вне банки."); return; }
        foreach (var other in FindObjectsByType<OneJarOrder>(FindObjectsSortMode.None))
        {
            if (other != this && other.ready && other.jarRoot == jarRoot)
            {
                ready = false;
                enabled = false;
                return;
            }
        }
        Transform body = jarRoot.Find("banka.001");
        if (body) glass = body.GetComponent<Renderer>();
        if (!pepper)
        {
            pepper = Instantiate(pepperModel).transform;
            Renderer[] parts = pepper.GetComponentsInChildren<Renderer>();
            if (parts.Length > 0)
            {
                Bounds bounds = parts[0].bounds;
                foreach (var part in parts) bounds.Encapsulate(part.bounds);
                float side = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (side > .0001f) pepper.localScale *= JarWidth() * .65f / side;
            }
            pepper.position = rim.position + gameCamera.transform.right * (JarWidth() * 1.25f) - Vector3.up * (JarWidth() * .4f);
        }
        Freeze(pepper);
        Freeze(lid);
        foreach (var script in jarRoot.GetComponentsInChildren<MonoBehaviour>(true))
            if (script && script.GetType().Name == "JarLid") script.enabled = false;
        lid.position = rim.position - gameCamera.transform.right * JarWidth() * 1.15f - Vector3.up * JarWidth() * .4f;
    }

    float JarWidth() { return glass ? Mathf.Max(.15f, glass.bounds.size.x) : .75f; }

    static void Freeze(Transform item)
    {
        foreach (var rb in item.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.interpolation = RigidbodyInterpolation.None;
            rb.useGravity = false;
            rb.isKinematic = true;
        }
        foreach (var col in item.GetComponentsInChildren<Collider>(true)) col.enabled = false;
    }

    void Update()
    {
        if (!ready || step != Step.Cut || Time.time < nextLook) return;
        nextLook = Time.time + .12f;
        var first = GameObject.Find("CucumberSlice_1");
        var second = GameObject.Find("CucumberSlice_2");
        if (!first || !second) return;
        halves[0] = first.transform;
        halves[1] = second.transform;
        // Раздвинем половинки, чтобы было удобно взять мышью.
        Vector3 center = (halves[0].position + halves[1].position) * .5f;
        float spread = Mathf.Max(JarWidth() * .55f, .15f);
        for (int i = 0; i < 2; i++)
        {
            Freeze(halves[i]);
            halves[i].position = center + gameCamera.transform.right * (i == 0 ? -spread : spread);
        }
        step = Step.Halves;
    }

    Vector2 OnScreen(Transform target)
    {
        Vector3 point = gameCamera.WorldToScreenPoint(target.position);
        return new Vector2(point.x, Screen.height - point.y);
    }

    void TryGrab(Transform item, Event e, float scale)
    {
        if (held || !item || e.type != EventType.MouseDown || e.button != 0) return;
        if (Vector2.Distance(e.mousePosition, OnScreen(item)) > 38 * scale) return;
        held = item;
        home = item.position;
        depth = gameCamera.WorldToScreenPoint(home).z;
        grabOffset = home - UnderMouse(e.mousePosition);
        e.Use();
    }

    Vector3 UnderMouse(Vector2 mouse)
    {
        return gameCamera.ScreenToWorldPoint(new Vector3(mouse.x, Screen.height - mouse.y, depth));
    }

    void Drag(Event e, float scale)
    {
        if (step == Step.Halves)
        {
            for (int i = 0; i < 2; i++)
                if (!packed[i]) TryGrab(halves[i], e, scale);
        }
        else if (step == Step.Pepper) TryGrab(pepper, e, scale);

        if (!held) return;
        if (e.type == EventType.MouseDrag)
        {
            held.position = UnderMouse(e.mousePosition) + grabOffset;
            e.Use();
        }
        else if (e.type == EventType.MouseUp && e.button == 0)
        {
            if (Vector2.Distance(e.mousePosition, OnScreen(rim)) < 48 * scale)
            {
                float width = JarWidth();
                held.SetParent(jarRoot, true);
                if (step == Step.Halves)
                {
                    int i = held == halves[0] ? 0 : 1;
                    packed[i] = true;
                    held.position = rim.position - Vector3.up * width * (.63f - .23f * i);
                    if (packed[0] && packed[1]) step = Step.Pepper;
                }
                else
                {
                    held.position = rim.position - Vector3.up * width * .22f;
                    step = Step.Lid;
                }
            }
            else held.position = home;
            held = null;
            e.Use();
        }
    }

    IEnumerator CloseJar()
    {
        step = Step.Closing;
        Vector3 from = lid.position;
        Quaternion rotation = lid.rotation;
        for (float t = 0; t < 1; t += Time.deltaTime / .7f)
        {
            lid.position = Vector3.Lerp(from, rim.position, t);
            lid.rotation = Quaternion.AngleAxis(t * 360, Vector3.up) * rotation;
            yield return null;
        }
        lid.SetPositionAndRotation(rim.position, rotation);
        lid.SetParent(jarRoot, true);
        step = Step.Send;
    }

    void SendJar()
    {
        Vector3 bottom = rim.position - Vector3.up * JarWidth();
        if (glass)
        {
            Bounds b = glass.bounds;
            bottom = new Vector3(b.center.x, b.min.y, b.center.z);
        }
        Vector3 move = tableSpot.position - bottom;
        var contents = new System.Collections.Generic.HashSet<Transform> { halves[0], halves[1], pepper, lid };
        // Previous physics-based dragging can leave another cut piece inside the glass.
        if (glass)
        {
            Bounds bounds = glass.bounds;
            float rx = Mathf.Max(.001f, bounds.extents.x);
            float rz = Mathf.Max(.001f, bounds.extents.z);
            foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (!body.name.StartsWith("CucumberSlice_", System.StringComparison.Ordinal)) continue;
                Vector3 p = body.worldCenterOfMass;
                float x = (p.x - rim.position.x) / rx;
                float z = (p.z - rim.position.z) / rz;
                if (p.y >= bounds.min.y && p.y <= rim.position.y && x * x + z * z < 1f)
                    contents.Add(body.transform);
            }
        }
        var bodies = new System.Collections.Generic.Dictionary<Rigidbody, Vector3>();
        foreach (var item in contents)
        {
            if (!item) continue;
            Freeze(item);
            item.SetParent(jarRoot, true);
            foreach (var body in item.GetComponentsInChildren<Rigidbody>(true))
                bodies[body] = body.transform.position + move;
        }
        jarRoot.position += move;
        foreach (var body in bodies)
            body.Key.position = body.Value;
        Physics.SyncTransforms();
        step = Step.Done;
    }

    void OnGUI()
    {
        if (!ready) return;
        float scale = Mathf.Clamp(Screen.height / 720f, .8f, 1.5f);
        if (step == Step.Halves || step == Step.Pepper)
            Drag(Event.current, scale);
        var button = new Rect(Screen.width - 240 * scale, 10 * scale, 230 * scale, 46 * scale);
        if (step == Step.Lid && GUI.Button(button, "Закрутить крышку")) StartCoroutine(CloseJar());
        else if (step == Step.Send && GUI.Button(button, "Отправить на стол")) SendJar();
    }
}

