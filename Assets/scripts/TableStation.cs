using UnityEngine;

namespace HrustVectorDemo
{
    public sealed class TableStation : MonoBehaviour
    {
        public GameObject vegetableObject, knifeObject;
        Transform vegetable => vegetableObject.transform;
        Transform knife => knifeObject.transform;
        public Transform jar, lid, mouth, liquid;
        public Camera view;
        public AudioClip sliceSound, waterSound, lidSound;
        Vector3 lidHome, knifeHome, fullLiquid;
        Quaternion lidRotation;
        readonly GameObject[] slices = new GameObject[3];
        readonly Vector3[] board = new Vector3[3];
        int held = -1;
        Vector3 dragOffset;
        float dragDepth;
        float chopUntil;
        bool inverted;
        Vector3 coolingPivot, coolingAxis;
        void FlipJar()
        {
            foreach (Transform item in new[]{jar, liquid, lid})
                item.RotateAround(coolingPivot, coolingAxis, 180f);
            foreach (var slice in slices)
                if (slice)
                    slice.transform.RotateAround(coolingPivot, coolingAxis, 180f);
        }

        public void StandUp()
        {
            if (!inverted)
                return;
            FlipJar();
            inverted = false;
        }

        Material flesh;
        AudioSource source;
        Vector3 Top => mouth.position;
        float Radius => Mathf.Clamp(jar.GetComponent<Renderer>().bounds.extents.x, .22f, 1.1f);
        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            lidRotation = lid.rotation;
            // крышка рядом с банкой
            lidHome = mouth.position - view.transform.right * 1.2f - Vector3.up * .33f;
            knifeHome = knife.position;
            fullLiquid = liquid.localScale;
            var mesh = vegetable.GetComponentInChildren<MeshRenderer>();
            if (mesh)
                flesh = mesh.sharedMaterial;
            foreach (var item in new[]{vegetable, knife, lid, jar, liquid})
                foreach (var body in item.GetComponentsInChildren<Rigidbody>(true))
                {
                    body.useGravity = false;
                    body.isKinematic = true;
                }

            ResetTable();
        }

        public void ResetTable()
        {
            StandUp();
            held = -1;
            chopUntil = 0;
            foreach (var slice in slices)
                if (slice)
                    Destroy(slice);
            vegetable.gameObject.SetActive(true);
            knife.position = knifeHome;
            lid.SetPositionAndRotation(lidHome, lidRotation);
            liquid.gameObject.SetActive(false);
        }

        public void Sound(AudioClip clip)
        {
            if (clip)
                source.PlayOneShot(clip);
        }

        public void Chop()
        {
            var center = vegetable.position;
            chopUntil = Time.time + .22f;
            knife.position = center + Vector3.up * .19f;
            vegetable.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                piece.name = "Ломтик " + (i + 1);
                piece.transform.localScale = new Vector3(.31f, .055f, .31f);
                board[i] = center + view.transform.right * ((i - 1) * .43f) + Vector3.up * .06f;
                piece.transform.position = board[i];
                if (flesh)
                    piece.GetComponent<Renderer>().sharedMaterial = flesh;
                slices[i] = piece;
            }

            Sound(sliceSound);
        }

        void Update()
        {
            if (chopUntil > 0 && Time.time >= chopUntil)
            {
                knife.position = knifeHome;
                chopUntil = 0;
            }
        }

        public Vector2 ScreenPoint(Vector3 world)
        {
            var p = view.WorldToScreenPoint(world);
            return new Vector2(p.x, Screen.height - p.y);
        }

        public Vector2 CutPoint => ScreenPoint(vegetable.position);
        public Vector2 JarPoint => ScreenPoint(Top);
        public Vector2 PiecePoint(int index) => ScreenPoint(slices[index].transform.position);
        public bool DragPiece(Event e, int count, float scale)
        {
            if (count >= 3 || !slices[count])
                return false;
            var target = slices[count].transform;
            var screen = new Vector3(e.mousePosition.x, Screen.height - e.mousePosition.y, 0);
            if (e.type == EventType.MouseDown && e.button == 0 && Vector2.Distance(e.mousePosition, PiecePoint(count)) < 38 * scale)
            {
                held = count;
                dragDepth = view.WorldToScreenPoint(target.position).z;
                screen.z = dragDepth;
                dragOffset = target.position - view.ScreenToWorldPoint(screen);
                e.Use();
            }
            else if (held == count && e.type == EventType.MouseDrag)
            {
                screen.z = dragDepth;
                target.position = view.ScreenToWorldPoint(screen) + dragOffset;
                e.Use();
            }
            else if (held == count && e.type == EventType.MouseUp)
            {
                held = -1;
                var ok = Vector2.Distance(e.mousePosition, JarPoint) < 54 * scale;
                // промах — обратно на доску
                target.position = ok ? Top - Vector3.up * (Radius * (1.10f - .23f * count)) : board[count];
                if (ok)
                    Sound(waterSound);
                e.Use();
                return ok;
            }

            return false;
        }

        public void Pour()
        {
            liquid.gameObject.SetActive(true);
            liquid.localScale = fullLiquid;
            Sound(waterSound);
        }

        public void Turn(float progress)
        {
            lid.position = Top + Vector3.up * ((1 - progress) * .23f);
            lid.rotation = Quaternion.AngleAxis(progress * 720, Vector3.up) * lidRotation;
        }

        public void FinishSeal()
        {
            Turn(1);
            Sound(lidSound);
            coolingPivot = jar.GetComponent<Renderer>().bounds.center;
            coolingAxis = view.transform.right;
            FlipJar();
            inverted = true;
        }
    }
}
