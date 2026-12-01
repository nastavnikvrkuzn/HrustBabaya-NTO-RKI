using UnityEngine;
using UnityEngine.Rendering;

public class SaltShaker : MonoBehaviour
{
    public Camera gameCamera;
    public Transform jarMouth;
    public Transform lid;
    public Transform spout;
    [Min(0.01f)] public float mouthRadius = 0.3f;
    [Min(1)] public int portionsNeeded = 3;
    public int Portions { get; private set; }
    public bool Salted => Portions >= portionsNeeded;

    ParticleSystem grains;
    bool held;
    Vector3 home;
    Quaternion rest;
    Plane dragPlane;
    Vector3 localGrab, localOutlet;
    float nextSprinkle;
    Rigidbody body;
    bool wasKinematic, hadGravity;
    Vector3 Outlet => transform.TransformPoint(localOutlet);

    void Start()
    {
        if (!gameCamera) gameCamera = Camera.main;
        var mesh = GetComponentInChildren<MeshRenderer>();
        if (!gameCamera || !jarMouth || !mesh || !GetComponentInChildren<Collider>())
        {
            UnityEngine.Debug.LogWarning("SaltShaker: проверь Camera, Jar Mouth, Spout и коллайдер пачки.", this);
            enabled = false;
            return;
        }
        Bounds bounds = mesh.bounds;
        Vector3 corner = bounds.center + Vector3.up * bounds.extents.y + gameCamera.transform.right * (bounds.extents.magnitude * .7f);
        Bounds nearMesh = bounds;
        nearMesh.Expand(bounds.size.magnitude * .15f);
        bool usableSpout = spout && spout != transform && spout.IsChildOf(transform) && nearMesh.Contains(spout.position);
        localOutlet = transform.InverseTransformPoint(usableSpout ? spout.position : bounds.ClosestPoint(corner));
        body = GetComponent<Rigidbody>();
        var dust = new GameObject("Крупинки");
        dust.transform.SetParent(transform, false);
        dust.transform.localPosition = localOutlet;
        grains = dust.AddComponent<ParticleSystem>();
        grains.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = grains.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startColor = Color.white;
        main.startSize = mouthRadius * 0.065f;
        main.startLifetime = 0.7f;
        main.startSpeed = 0;
        main.gravityModifier = 0.45f;
        main.maxParticles = 180;
        var emission = grains.emission;
        emission.enabled = false;
        var shape = grains.shape;
        shape.enabled = false;
        var renderer = dust.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if (GraphicsSettings.currentRenderPipeline)
            renderer.sharedMaterial = GraphicsSettings.currentRenderPipeline.defaultMaterial;
        grains.Play();
    }

    bool Closed()
    {
        if (!lid) return false;
        return lid.IsChildOf(jarMouth) || Vector3.Distance(lid.position, jarMouth.position) < mouthRadius * 0.55f;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray pick = gameCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(pick, out var hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && (hit.transform == transform || hit.collider.transform.IsChildOf(transform)))
            {
                held = true;
                home = transform.position;
                rest = transform.rotation;
                localGrab = transform.InverseTransformPoint(hit.point);
                dragPlane = new Plane(gameCamera.transform.forward, hit.point);
                if (body)
                {
                    wasKinematic = body.isKinematic;
                    hadGravity = body.useGravity;
                    body.isKinematic = true;
                    body.useGravity = false;
                }
                nextSprinkle = Time.time;
            }
        }
        if (!held) return;
        if (!Input.GetMouseButton(0)) { PutBack(); return; }

        Ray ray = gameCamera.ScreenPointToRay(Input.mousePosition);
        if (!dragPlane.Raycast(ray, out float distance)) return;
        transform.rotation = Quaternion.AngleAxis(-40, gameCamera.transform.forward) * rest;
        // Anchor the clicked point on the mesh even for FBX models with a distant origin.
        transform.position += ray.GetPoint(distance) - transform.TransformPoint(localGrab);

        // Directly over the opening, guide the outlet to a real 3D pouring position.
        Plane openingPlane = new Plane(Vector3.up, jarMouth.position);
        if (!Closed() && openingPlane.Raycast(ray, out float atMouth))
        {
            Vector3 point = ray.GetPoint(atMouth);
            if ((point - jarMouth.position).sqrMagnitude <= mouthRadius * mouthRadius)
                transform.position += point + Vector3.up * mouthRadius - Outlet;
        }
        if (Time.time >= nextSprinkle)
        {
            nextSprinkle = Time.time + .12f;
            Sprinkle();
        }
    }

    bool HasCucumber()
    {
        foreach (var piece in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (!piece.name.StartsWith("CucumberSlice_", System.StringComparison.Ordinal)) continue;
            Vector3 local = piece.worldCenterOfMass - jarMouth.position;
            if (local.y <= mouthRadius * 0.3f && local.y >= -mouthRadius * 5f
                && local.x * local.x + local.z * local.z <= mouthRadius * mouthRadius)
                return true;
        }
        return false;
    }

    void Sprinkle()
    {
        Vector3 p = Outlet;
        for (int i = 0; i < 18; i++)
        {
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * (mouthRadius * 0.13f);
            var grain = new ParticleSystem.EmitParams();
            grain.position = p + new Vector3(jitter.x, 0, jitter.y);
            grain.velocity = Vector3.down * (mouthRadius * 2f);
            grains.Emit(grain, 1);
        }
        Vector3 delta = p - jarMouth.position;
        float safeRadius = mouthRadius * 0.87f;
        if (!Closed() && delta.y > 0 && delta.y <= mouthRadius * 3.5f
            && delta.x * delta.x + delta.z * delta.z <= safeRadius * safeRadius && !Salted)
        {
            if (HasCucumber()) Portions++;
        }
    }

    void PutBack()
    {
        if (!held) return;
        held = false;
        transform.SetPositionAndRotation(home, rest);
        if (body)
        {
            body.position = home;
            body.rotation = rest;
            body.useGravity = hadGravity;
            body.isKinematic = wasKinematic;
            if (!wasKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }
    void OnDisable() { PutBack(); }
    void OnApplicationFocus(bool focus) { if (!focus) PutBack(); }
}
