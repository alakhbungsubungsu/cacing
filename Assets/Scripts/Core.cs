using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Pembuat objek 3D (jalan di Built-in maupun URP)
public static class Art {
    static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
    public static GameObject Make(PrimitiveType type, Color c, Vector3 pos, Vector3 scale, Transform parent = null) {
        var g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>()); // tabrakan dihitung dengan jarak
        var r = g.GetComponent<Renderer>();
        Material m;
        if (!cache.TryGetValue(c, out m)) {
            var baseMat = Resources.Load<Material>("ShaderLit");
            m = new Material(baseMat != null ? baseMat : r.sharedMaterial);
            m.color = c;
            cache[c] = m;
        }
        r.sharedMaterial = m;
        if (parent != null) g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        return g;
    }
}

// Penyimpanan lokal
public static class Save {
    public static int Get(string k, int d = 0) { return PlayerPrefs.GetInt(k, d); }
    public static void Set(string k, int v) { PlayerPrefs.SetInt(k, v); PlayerPrefs.Save(); }
}

// Suara dibuat dari gelombang sinus, tanpa file audio
public class Sfx {
    readonly AudioSource fx, music;
    readonly AudioClip eat, boost, level, dead, click;
    public Sfx(GameObject host) {
        fx = host.AddComponent<AudioSource>();
        music = host.AddComponent<AudioSource>();
        eat = Tone("eat", 0.08f, 660); boost = Tone("boost", 0.15f, 220);
        level = Tone("level", 0.5f, 523, 659, 784); dead = Tone("dead", 0.6f, 300, 200, 120);
        click = Tone("click", 0.05f, 440);
        music.clip = Tone("music", 4f, 262, 330, 392, 330, 294, 370, 440, 370);
        music.loop = true; music.Play();
        Volume(Save.Get("music", 30) / 100f, Save.Get("fx", 70) / 100f);
    }
    static AudioClip Tone(string name, float len, params float[] notes) {
        int rate = 22050, n = (int)(len * rate), per = n / notes.Length;
        var d = new float[n];
        for (int i = 0; i < n; i++) {
            int k = Mathf.Min(i / per, notes.Length - 1);
            float env = Mathf.Clamp01(1f - (float)(i % per) / per);
            d[i] = Mathf.Sin(2 * Mathf.PI * notes[k] * i / rate) * env * 0.4f;
        }
        var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c;
    }
    public void Volume(float m, float f) { music.volume = m; fx.volume = f; }
    public void Eat() { fx.PlayOneShot(eat); }
    public void Boost() { fx.PlayOneShot(boost); }
    public void Level() { fx.PlayOneShot(level); }
    public void Dead() { fx.PlayOneShot(dead); }
    public void Click() { fx.PlayOneShot(click); }
}

// Input: Input System baru, dengan cadangan Input Manager lama
public static class InputHub {
    public static Vector2 Mouse() {
#if ENABLE_INPUT_SYSTEM
        var m = UnityEngine.InputSystem.Mouse.current;
        return m != null ? m.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }
    public static bool Boost() {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
        return Input.GetKey(KeyCode.Space);
#endif
    }
    public static bool Pause() {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
    public static List<Vector2> Touches() {
        var list = new List<Vector2>();
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null)
            foreach (var t in Touchscreen.current.touches)
                if (t.press.isPressed) list.Add(t.position.ReadValue());
#else
        foreach (var t in Input.touches) list.Add(t.position);
#endif
        return list;
    }
}