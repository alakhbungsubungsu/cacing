using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour {
    const float Size = 60f;
    enum State { Menu, Play, Pause, Over, Skins, Settings }
    class Food { public Transform t; public int value; public bool temp; }

    static readonly string[] Skins = { "Fire", "Ice", "Galaxy", "Neon", "Rainbow", "Gold", "Shadow", "Toxic",
        "Diamond", "Lava", "Candy", "Ocean", "Forest", "Sunset", "Royal" };
    static readonly string[] Hex = { "FF4D1A FFC21A", "7FE9FF FFFFFF", "3B1E8F E64CC8", "39FF14 00E5FF", "FF2D55 34C759",
        "FFD700 B8860B", "222222 6A5ACD", "8FD400 6B21A8", "B9F2FF 66CCFF", "B31200 FF7A00", "FF7EB6 FFFFFF",
        "005F99 00C2A8", "1E7A34 A3D65C", "FF6B35 7B2CBF", "4B0082 FFD700" };
    static readonly string[] FoodNames = { "Apel", "Jeruk", "Permen", "Bola Energi", "Permata", "Langka" };
    static readonly int[] FoodValue = { 1, 2, 3, 4, 6, 15 };
    static readonly Color[] FoodColor = { Color.red, new Color(1, 0.55f, 0), new Color(1, 0.4f, 0.8f), Color.cyan, new Color(0.5f, 0.3f, 1), Color.yellow };

    State state = State.Menu;
    readonly List<Worm> worms = new List<Worm>();
    readonly List<Food> foods = new List<Food>();
    readonly List<Transform> sparks = new List<Transform>();
    readonly List<Vector3> sparkVel = new List<Vector3>();
    readonly List<float> sparkLife = new List<float>();
    Worm player;
    Camera cam;
    Sfx sfx;
    int score, eaten, level, sparkNext;
    float time, joyX, joyY;
    bool touchBoost;

    // Otomatis berjalan di scene apa pun saat Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { new GameObject("Game").AddComponent<Game>(); }

    void Start() {
        Application.targetFrameRate = 60;
        cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); }
        if (FindAnyObjectByType<Light>() == null) {
            var l = new GameObject("Sun").AddComponent<Light>(); l.type = LightType.Directional;
            l.transform.rotation = Quaternion.Euler(50, -30, 0); l.shadows = LightShadows.Soft;
        }
        sfx = new Sfx(gameObject);
        BuildArena();
        for (int i = 0; i < 220; i++) { var f = NewFood(false); Place(f); }
        for (int i = 0; i < 120; i++) {
            var s = Art.Make(PrimitiveType.Cube, Color.white, Vector3.zero, Vector3.one * 0.25f).transform;
            s.gameObject.SetActive(false); sparks.Add(s); sparkVel.Add(Vector3.zero); sparkLife.Add(0);
        }
        NewRound();
    }

    void BuildArena() {
        Art.Make(PrimitiveType.Cube, new Color(0.25f, 0.55f, 0.2f), new Vector3(0, -0.5f, 0), new Vector3(Size * 2 + 20, 1, Size * 2 + 20));
        for (int i = 0; i < 4; i++) {
            var r = Quaternion.Euler(0, i * 90, 0);
            var w = Art.Make(PrimitiveType.Cube, new Color(0.45f, 0.3f, 0.15f), r * new Vector3(0, 0.5f, Size + 1), new Vector3(Size * 2 + 3, 2, 1));
            w.transform.rotation = r;
        }
        for (int i = 0; i < 200; i++) {
            var p = new Vector3(Random.Range(-Size, Size), 0, Random.Range(-Size, Size));
            Art.Make(PrimitiveType.Cube, new Color(0.35f, 0.7f, 0.25f), p + Vector3.up * 0.2f, new Vector3(0.12f, 0.5f, 0.12f)); // rumput
        }
        for (int i = 0; i < 80; i++) { // pohon dan batu di luar pagar
            var p = Quaternion.Euler(0, i * 4.5f, 0) * Vector3.forward;
            p *= (Size + 5) / Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
            if (i % 3 == 0) { Art.Make(PrimitiveType.Sphere, Color.gray, p, new Vector3(3, 2, 3)); continue; }
            Art.Make(PrimitiveType.Cylinder, new Color(0.4f, 0.25f, 0.1f), p + Vector3.up * 1.5f, new Vector3(0.8f, 1.5f, 0.8f));
            Art.Make(PrimitiveType.Sphere, new Color(0.1f, 0.4f, 0.15f), p + Vector3.up * 4, Vector3.one * 3.5f);
        }
    }

    static Color Col(int skin, int part) { Color c; ColorUtility.TryParseHtmlString("#" + Hex[skin].Split(' ')[part], out c); return c; }
    static Vector3 RandomPoint() { return new Vector3(Random.Range(-Size + 3, Size - 3), 0, Random.Range(-Size + 3, Size - 3)); }

    void NewRound() {
        foreach (var w in worms) Destroy(w.root.gameObject);
        worms.Clear();
        for (int i = foods.Count - 1; i >= 0; i--) if (foods[i].temp) { Destroy(foods[i].t.gameObject); foods.RemoveAt(i); }
        score = eaten = 0; time = 0; level = Save.Get("xp") / 200 + 1;
        int s = Save.Get("skin");
        player = new Worm(Col(s, 0), Col(s, 1), Vector3.zero, 10, true);
        worms.Add(player);
        for (int i = 0; i < 10; i++) worms.Add(SpawnEnemy());
        Follow(1);
    }

    Worm SpawnEnemy() {
        Vector3 p = RandomPoint();
        for (int i = 0; i < 20 && player != null && Vector3.Distance(p, player.pos) < 25; i++) p = RandomPoint();
        int s = Random.Range(0, Skins.Length);
        return new Worm(Col(s, 0), Col(s, 1), p, Random.Range(8, 40), false);
    }

    Food NewFood(bool temp) {
        var f = new Food { temp = temp, t = Art.Make(PrimitiveType.Sphere, Color.red, Vector3.zero, Vector3.one).transform };
        foods.Add(f); return f;
    }

    // Jenis acak; makanan mahal lebih jarang
    void Place(Food f) {
        float r = Random.value;
        int k = r < .35f ? 0 : r < .6f ? 1 : r < .75f ? 2 : r < .88f ? 3 : r < .97f ? 4 : 5;
        f.value = FoodValue[k];
        var temp = Art.Make(k == 4 ? PrimitiveType.Cube : k == 2 ? PrimitiveType.Capsule : PrimitiveType.Sphere, FoodColor[k], Vector3.zero, Vector3.one * (k == 5 ? 1.1f : 0.7f)).transform;
        temp.position = RandomPoint() + Vector3.up * 0.7f; temp.name = FoodNames[k];
        Destroy(f.t.gameObject); f.t = temp;
    }

    void Update() {
        if (InputHub.Pause()) { if (state == State.Play) state = State.Pause; else if (state == State.Pause) state = State.Play; }
        if (state != State.Play) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        time += dt;
        bool wasBoost = player.boosting;
        Vector3 want = ReadControl();
        if (player.boosting && !wasBoost) sfx.Boost();

        for (int i = 0; i < worms.Count; i++) {
            var w = worms[i];
            if (!w.alive) {
                w.respawn -= dt;
                if (w.respawn <= 0) { Destroy(w.root.gameObject); worms[i] = SpawnEnemy(); }
                continue;
            }
            Vector3 d = w.isPlayer ? want : Think(w);
            w.Move(d, w.isPlayer ? 4.5f : 2f + Mathf.Min(time / 120f, 2f), dt);
            Eat(w);
        }
        Collide();
        foreach (var f in foods) if (f.t.gameObject.activeSelf) f.t.Rotate(20 * dt, 90 * dt, 0);
        for (int i = 0; i < sparks.Count; i++) {
            if (sparkLife[i] <= 0) continue;
            sparkLife[i] -= dt; sparks[i].position += sparkVel[i] * dt; sparkVel[i] += Vector3.down * 15 * dt;
            if (sparkLife[i] <= 0) sparks[i].gameObject.SetActive(false);
        }
    }

    void LateUpdate() { if (cam != null && player != null) Follow(1 - Mathf.Exp(-5 * Time.deltaTime)); }

    void Follow(float t) {
        float h = 18 + Mathf.Min(player.mass * 0.12f, 18);
        cam.transform.position = Vector3.Lerp(cam.transform.position, player.pos + new Vector3(0, h, -h * 0.7f), t);
        cam.transform.rotation = Quaternion.Euler(55, 0, 0);
    }

    // Mouse di PC; joystick kiri + tombol boost kanan di Android
    Vector3 ReadControl() {
        if (Application.isMobilePlatform) {
            touchBoost = false; joyX = joyY = 0;
            foreach (var p in InputHub.Touches()) {
                if (p.x > Screen.width * 0.7f && p.y < Screen.height * 0.4f) touchBoost = true;
                else if (p.x < Screen.width * 0.5f) {
                    Vector2 v = p - Vector2.one * Screen.height * 0.22f;
                    joyX = v.x; joyY = v.y;
                }
            }
            player.boosting = touchBoost;
            return new Vector3(joyX, 0, joyY).normalized;
        }
        player.boosting = InputHub.Boost();
        Ray ray = cam.ScreenPointToRay(InputHub.Mouse());
        float dist;
        if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out dist)) {
            Vector3 d = ray.GetPoint(dist) - player.pos;
            if (d.magnitude > 1) return d;
        }
        return Vector3.zero;
    }

    // AI: hindari bahaya > kabur/serang > cari makan
    Vector3 Think(Worm w) {
        Vector3 goal = -w.pos;
        float best = float.MaxValue;
        foreach (var f in foods) {
            if (!f.t.gameObject.activeSelf) continue;
            float d = (f.t.position - w.pos).sqrMagnitude / f.value;
            if (d < best) { best = d; goal = f.t.position - w.pos; }
        }
        w.boosting = false;
        if (player.alive && Vector3.Distance(player.pos, w.pos) < 14) {
            if (player.mass > w.mass * 1.4f) goal = w.pos - player.pos;
            else if (time > 20 && w.mass > player.mass) { goal = player.pos + player.dir * 7 - w.pos; w.boosting = w.mass > 25; }
        }
        goal.y = 0; goal.Normalize();
        foreach (float angle in new float[] { 0, 35, -35, 70, -70, 120, -120, 180 }) {
            Vector3 d = Quaternion.Euler(0, angle, 0) * goal;
            if (Safe(w, w.pos + d * 3) && Safe(w, w.pos + d * 6)) return d;
        }
        return -w.dir;
    }

    bool Safe(Worm w, Vector3 p) {
        if (Mathf.Abs(p.x) > Size - 2 || Mathf.Abs(p.z) > Size - 2) return false;
        foreach (var o in worms) if (o != w && o.alive && o.Hits(p, w.radius + 0.5f)) return false;
        return true;
    }

    void Eat(Worm w) {
        for (int i = foods.Count - 1; i >= 0; i--) {
            var f = foods[i];
            if (!f.t.gameObject.activeSelf) continue;
            Vector3 d = f.t.position - w.pos; d.y = 0;
            if (d.magnitude > w.radius + 0.7f) continue;
            w.mass += f.value * 0.5f;
            if (w.isPlayer) {
                score += f.value * 10; eaten++; sfx.Eat(); Burst(f.t.position, 5);
                int xp = Save.Get("xp") + f.value; Save.Set("xp", xp);
                if (xp / 200 + 1 > level) { level = xp / 200 + 1; Save.Set("coins", Save.Get("coins") + 50); sfx.Level(); Burst(w.pos + Vector3.up, 40); }
            }
            if (f.temp) { Destroy(f.t.gameObject); foods.RemoveAt(i); } else Place(f);
        }
    }

    void Collide() {
        var dead = new List<Worm>();
        foreach (var w in worms) {
            if (!w.alive || w.shield > 0) continue;
            if (Mathf.Abs(w.pos.x) > Size || Mathf.Abs(w.pos.z) > Size) { dead.Add(w); continue; }
            foreach (var o in worms) {
                if (o == w || !o.alive) continue;
                bool headOn = Vector3.Distance(w.pos, o.pos) < (w.radius + o.radius) * 0.9f;
                if ((headOn && w.mass <= o.mass) || (!headOn && o.Hits(w.pos, w.radius))) { dead.Add(w); break; }
            }
        }
        foreach (var w in dead) Kill(w);
    }

    void Kill(Worm w) {
        w.alive = false; w.respawn = 3;
        for (int i = 0; i < w.Count; i += 3) {
            if (foods.Count > 420) break;
            var f = NewFood(true); f.value = 3;
            Destroy(f.t.gameObject);
            f.t = Art.Make(PrimitiveType.Sphere, w.a, w.body[i].position, Vector3.one * 0.8f).transform;
        }
        Burst(w.pos + Vector3.up, 30);
        w.root.gameObject.SetActive(false);
        if (!w.isPlayer) return;
        sfx.Dead(); state = State.Over;
        Save.Set("coins", Save.Get("coins") + score / 50);
        Save.Set("games", Save.Get("games") + 1);
        // leaderboard lokal 5 besar
        var top = new List<int> { score };
        for (int i = 0; i < 5; i++) top.Add(Save.Get("top" + i));
        top.Sort(); top.Reverse();
        for (int i = 0; i < 5; i++) Save.Set("top" + i, top[i]);
    }

    void Burst(Vector3 p, int n) {
        for (int i = 0; i < n; i++) {
            int k = sparkNext = (sparkNext + 1) % sparks.Count;
            sparks[k].position = p; sparks[k].gameObject.SetActive(true);
            sparkVel[k] = Random.onUnitSphere * 6 + Vector3.up * 4; sparkLife[k] = 0.6f;
        }
    }

    // ---------- UI ----------
    bool Btn(float x, float y, float w, string label) {
        if (!GUI.Button(new Rect(x - w / 2, y, w, 50), label)) return false;
        sfx.Click(); return true;
    }
    void Title(float x, float y, string text) {
        GUI.Label(new Rect(x - 400, y, 800, 50), text, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 32, fontStyle = FontStyle.Bold });
    }

    void OnGUI() {
        float s = Screen.height / 720f, W = Screen.width / s, c = W / 2;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        GUI.skin.button.fontSize = GUI.skin.label.fontSize = GUI.skin.box.fontSize = 22;
        if (state == State.Play) {
            GUI.Box(new Rect(10, 10, 260, 150), "Skor: " + score + "\nTertinggi: " + Save.Get("top0") + "\nMakanan: " + eaten + "\nPanjang: " + player.Count + "\nLevel: " + level);
            GUI.Box(new Rect(10, 168, 260, 36), player.mass > 8 ? "BOOST SIAP" : "BOOST HABIS");
            if (Btn(W - 70, 10, 110, "Pause")) state = State.Pause;
            if (Application.isMobilePlatform) { GUI.Box(new Rect(80, 480, 160, 160), "JOYSTICK"); GUI.Box(new Rect(W - 200, 540, 140, 100), "BOOST"); }
            return;
        }
        GUI.Box(new Rect(c - 280, 60, 560, 600), "");
        if (state == State.Menu) {
            Title(c, 90, "3D WORM ARENA");
            Title(c, 140, "Koin: " + Save.Get("coins"));
            if (Btn(c, 220, 300, "Play")) { NewRound(); state = State.Play; }
            if (Btn(c, 280, 300, "Pilih Skin")) state = State.Skins;
            if (Btn(c, 340, 300, "Pengaturan")) state = State.Settings;
            string board = "LEADERBOARD";
            for (int i = 0; i < 5; i++) board += "\n" + (i + 1) + ". " + Save.Get("top" + i);
            GUI.Box(new Rect(c - 150, 420, 300, 180), board);
            GUI.Label(new Rect(c - 150, 610, 300, 30), "Total main: " + Save.Get("games"));
        } else if (state == State.Pause) {
            Title(c, 120, "PAUSE");
            if (Btn(c, 250, 300, "Resume")) state = State.Play;
            if (Btn(c, 310, 300, "Restart")) { NewRound(); state = State.Play; }
            if (Btn(c, 370, 300, "Menu Utama")) state = State.Menu;
        } else if (state == State.Over) {
            Title(c, 120, "GAME OVER");
            Title(c, 180, "Skor: " + score + "  |  Terbaik: " + Save.Get("top0"));
            if (Btn(c, 280, 300, "Restart")) { NewRound(); state = State.Play; }
            if (Btn(c, 340, 300, "Menu Utama")) state = State.Menu;
        } else if (state == State.Skins) {
            Title(c, 75, "SKIN  (Koin: " + Save.Get("coins") + ")");
            for (int i = 0; i < Skins.Length; i++) {
                int price = i * 40;
                bool own = i == 0 || Save.Get("own" + i) == 1;
                string label = Skins[i] + (Save.Get("skin") == i ? " ✓" : own ? "" : " (" + price + ")");
                if (!Btn(c - 170 + (i % 3) * 170, 140 + (i / 3) * 70, 160, label)) continue;
                if (!own && Save.Get("coins") >= price) { Save.Set("coins", Save.Get("coins") - price); Save.Set("own" + i, 1); own = true; }
                if (own) { Save.Set("skin", i); NewRound(); }
            }
            if (Btn(c, 580, 200, "Kembali")) state = State.Menu;
        } else {
            Title(c, 100, "PENGATURAN");
            int m = Save.Get("music", 30), f = Save.Get("fx", 70);
            GUI.Label(new Rect(c - 150, 200, 300, 30), "Musik: " + m);
            int m2 = (int)GUI.HorizontalSlider(new Rect(c - 150, 240, 300, 30), m, 0, 100);
            GUI.Label(new Rect(c - 150, 290, 300, 30), "Efek suara: " + f);
            int f2 = (int)GUI.HorizontalSlider(new Rect(c - 150, 330, 300, 30), f, 0, 100);
            if (m != m2 || f != f2) { Save.Set("music", m2); Save.Set("fx", f2); sfx.Volume(m2 / 100f, f2 / 100f); }
            if (Btn(c, 390, 300, "Kualitas: " + QualitySettings.names[QualitySettings.GetQualityLevel()]))
                QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length);
            if (Btn(c, 500, 200, "Kembali")) state = State.Menu;
        }
    }
}
