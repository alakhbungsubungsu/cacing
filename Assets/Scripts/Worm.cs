using System.Collections.Generic;
using UnityEngine;

// Cacing: kepala + segmen yang mengikuti jejak kepala
public class Worm {
    public const float Step = 0.2f;
    public Transform root;
    public Vector3 pos, dir = Vector3.forward;
    public float mass = 10, radius = 0.6f, shield = 2f, respawn;
    public bool alive = true, boosting, isPlayer;
    public Color a, b;
    readonly List<Vector3> trail = new List<Vector3>();
    public readonly List<Transform> body = new List<Transform>();
    Transform head;
    public int Count;

    public Worm(Color a, Color b, Vector3 start, float mass, bool player) {
        this.a = a; this.b = b; this.mass = mass; isPlayer = player; pos = start;
        root = new GameObject(player ? "Player" : "Enemy").transform;
        head = Art.Make(PrimitiveType.Sphere, a, start, Vector3.one, root).transform;
        for (int s = -1; s <= 1; s += 2) { // mata
            var eye = Art.Make(PrimitiveType.Sphere, Color.white, new Vector3(s * 0.25f, 0.3f, 0.35f), Vector3.one * 0.32f, head);
            Art.Make(PrimitiveType.Sphere, Color.black, new Vector3(0, 0, 0.4f), Vector3.one * 0.5f, eye.transform);
        }
        Art.Make(PrimitiveType.Cube, Color.black, new Vector3(0, -0.12f, 0.47f), new Vector3(0.4f, 0.08f, 0.08f), head); // mulut
        dir = start.sqrMagnitude > 1 ? -start.normalized : Vector3.forward;
        for (int i = 0; i < 400; i++) trail.Add(start - dir * Step * i);
        Sync();
    }

    public void Move(Vector3 want, float turn, float dt) {
        if (want.sqrMagnitude > 0.01f)
            dir = Vector3.RotateTowards(dir, want.normalized, turn * dt, 0f);
        float speed = Mathf.Max(5f, 8f - mass * 0.02f);
        if (boosting && mass > 8) { speed *= 1.8f; mass -= 3f * dt; }
        shield -= dt;
        pos += dir * speed * dt;
        while (Vector3.Distance(pos, trail[0]) >= Step) {
            trail.Insert(0, Vector3.MoveTowards(trail[0], pos, Step));
            if (trail.Count > 500) trail.RemoveAt(trail.Count - 1);
        }
        Sync();
    }

    void Sync() {
        radius = Mathf.Min(1.4f, 0.5f + mass * 0.006f);
        Count = Mathf.Clamp((int)mass, 5, 150);
        head.position = pos + Vector3.up * radius;
        head.rotation = Quaternion.LookRotation(dir);
        head.localScale = Vector3.one * radius * 2.2f;
        float f = Vector3.Distance(pos, trail[0]) / Step;
        while (body.Count < Count)
            body.Add(Art.Make(PrimitiveType.Sphere, body.Count / 3 % 2 == 0 ? a : b, pos, Vector3.one, root).transform);
        for (int i = 0; i < body.Count; i++) {
            bool on = i < Count;
            body[i].gameObject.SetActive(on);
            if (!on) continue;
            int k = Mathf.Min((i + 1) * 3, trail.Count - 1);
            Vector3 p = Vector3.Lerp(trail[k], trail[k - 1], f);
            body[i].position = p + Vector3.up * radius;
            body[i].localScale = Vector3.one * radius * 2f * (i > Count - 5 ? 0.8f : 1f);
        }
    }

    // Apakah titik p mengenai tubuh cacing ini
    public bool Hits(Vector3 p, float r) {
        float lim = (r + radius) * 0.8f; lim *= lim;
        for (int i = 0; i < Count; i++) {
            Vector3 q = body[i].position; float x = q.x - p.x, z = q.z - p.z;
            if (x * x + z * z < lim) return true;
        }
        return false;
    }
}
