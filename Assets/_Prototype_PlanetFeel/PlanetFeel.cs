// PROTOTYPE - throwaway. Answers issue #9 (planet gameplay feel). Do not build on this code.
// Builds everything at runtime: planet, player, bubbles, rope, camera, HUD and the option bar.
// Round 2 (Client feedback): fixed near-vertical aim, legacy leash camera only, no jump,
// instant turning that costs momentum on sharp direction changes, blob shadow under bubbles, no hills.
using System.Collections.Generic;
using UnityEngine;

namespace PlanetFeelPrototype
{
    public enum ArrowMode { Off, Nearest, All }

    public class PlanetFeel : MonoBehaviour
    {
        // ---------- options (top bar) ----------
        ArrowMode arrows = ArrowMode.Nearest;
        bool tethers = false, glow = false, aimGuide = true;
        readonly float[] radii = { 12f, 20f, 30f }; int radiusIdx = 1;
        readonly float[] speeds = { 0.6f, 1f, 1.4f }; int speedIdx = 1;
        readonly string[] levelNames = { "1 big", "2 big", "4 big" }; int levelIdx = 1;
        float R => radii[radiusIdx];

        // ---------- tuning ----------
        const float AimAngle = 10f; // fixed: degrees from local up toward the facing (= 80° above the horizon)
        const float PlayerMaxSpeed = 7f, PlayerAccel = 30f, PlayerDecel = 40f;
        const float SharpTurnDeg = 20f; // a direction change above this in one step costs momentum (speed *= cos(angle))
        const float RopeSpeed = 30f, RopeMaxLength = 14f, InvulnTime = 1.5f;
        const float LeashDeg = 18f; // legacy camera follows only once the player is this far off its axis
        static readonly float[] BubbleRadius = { 0.45f, 0.75f, 1.15f, 1.6f };
        static readonly float[] BubbleApex = { 3.5f, 5f, 6.5f, 8f };
        static readonly Color[] BubbleColor = {
            new Color(1f, 0.85f, 0.1f), new Color(0.2f, 0.6f, 1f), new Color(0.75f, 0.3f, 1f), new Color(1f, 0.25f, 0.3f) };
        const float BubbleGravity = 14f, BubbleSpeed = 3.2f;

        // ---------- world ----------
        GameObject root;
        Camera cam; Light sun;

        // ---------- player ----------
        Vector3 pN, pF, pV; // up, facing, tangent velocity
        GameObject player; Renderer[] playerRends;
        int lives; float invulnUntil, levelTime;
        enum GameState { Playing, Won, Lost }
        GameState state;

        // ---------- rope ----------
        bool ropeActive; Vector3 ropeOrigin, ropeDir; float ropeLen;
        LineRenderer ropeLine, guideLine;

        // ---------- bubbles ----------
        class Bubble
        {
            public int size; public Vector3 n, dir; public float alt, vAlt;
            public GameObject go; public Material mat;
            public GameObject shadow; public Material shadowMat; public LineRenderer tether;
            public Vector3 Center(float R) => n * (R + alt + BubbleRadius[size]);
        }
        readonly List<Bubble> bubbles = new List<Bubble>();

        // ---------- camera ----------
        Vector3 camDir = Vector3.up;

        // ---------- input ----------
        enum Role { Ignore, Joy, Fire }
        class Ptr { public Role role; public Vector2 start, pos; }
        readonly Dictionary<int, Ptr> ptrs = new Dictionary<int, Ptr>();
        Vector2 joy; Vector2? forcedJoy;
        string lastEvent = "-";

        // ---------- GUI ----------
        Texture2D texDisc, texRing, texTri, texWhite;
        float W => Screen.width; float H => Screen.height;
        float BarH => H * 0.07f;

        // =====================================================================
        void Start()
        {
            Input.simulateMouseWithTouches = false;
            Application.targetFrameRate = 60;
            cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.8f, 1f);
            cam.nearClipPlane = 0.2f; cam.farClipPlane = 500f; cam.fieldOfView = 60f;
            sun = FindFirstObjectByType<Light>();
            if (sun) sun.shadows = LightShadows.None; // real-time shadows from the sun confused alignment; only blob shadows remain
            baseMat = baseMaterial ? baseMaterial : new Material(Shader.Find("Standard"));
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            texDisc = MakeCircleTex(false); texRing = MakeCircleTex(true); texTri = MakeTriTex(); texWhite = Texture2D.whiteTexture;
            BuildWorld();
            // Smoke check: "-pfshot <dir>" walks, turns sharply, fires, takes screenshots and quits.
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-pfshot");
            if (i >= 0 && i + 1 < args.Length) StartCoroutine(SmokeShots(args[i + 1]));
        }

        System.Collections.IEnumerator SmokeShots(string dir)
        {
            Vector2[] moves = { new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(0f, -1f) };
            for (int k = 0; k < moves.Length; k++)
            {
                float t = Time.time;
                while (Time.time - t < 2f) { forcedJoy = moves[k]; yield return null; }
                Fire();
                yield return new WaitForSeconds(0.25f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"pf_round2_{k}.png"));
                yield return null;
            }
            Debug.Log($"SMOKE done: bubbles={bubbles.Count} lives={lives} state={state}");
            Application.Quit();
        }

        // ---------- construction ----------
        public Material baseMaterial; // a Standard material asset, referenced so builds keep the shader
        static Material baseMat;
        static Material Mat(Color c)
        {
            var m = new Material(baseMat); m.color = c; m.SetFloat("_Glossiness", 0.55f); return m;
        }
        static Material Unlit(Color c) { var m = new Material(Shader.Find("Sprites/Default")); m.color = c; return m; }
        GameObject Prim(PrimitiveType t, Color c, Transform parent)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mat(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            g.transform.SetParent(parent, false);
            return g;
        }
        LineRenderer Line(Color c, float width, Transform parent)
        {
            var g = new GameObject("line"); g.transform.SetParent(parent, false);
            var l = g.AddComponent<LineRenderer>();
            l.sharedMaterial = Unlit(c); l.startWidth = l.endWidth = width; l.positionCount = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }

        void BuildWorld()
        {
            if (root) Destroy(root);
            bubbles.Clear();
            root = new GameObject("PROTOTYPE_World");

            var planet = Prim(PrimitiveType.Sphere, new Color(0.35f, 0.78f, 0.3f), root.transform);
            planet.name = "Planet"; planet.transform.localScale = Vector3.one * R * 2f;

            player = new GameObject("Player");
            player.transform.SetParent(root.transform, false);
            var body = Prim(PrimitiveType.Capsule, new Color(1f, 0.6f, 0.2f), player.transform);
            body.transform.localPosition = new Vector3(0, 1f, 0); body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            var nose = Prim(PrimitiveType.Cube, new Color(0.15f, 0.15f, 0.2f), player.transform);
            nose.transform.localPosition = new Vector3(0, 1.5f, 0.4f); nose.transform.localScale = new Vector3(0.5f, 0.25f, 0.3f);
            playerRends = player.GetComponentsInChildren<Renderer>();

            ropeLine = Line(new Color(1f, 1f, 0.85f), 0.14f, root.transform);
            guideLine = Line(new Color(1f, 1f, 1f, 0.45f), 0.05f, root.transform);
            StartLevel();
        }

        void StartLevel()
        {
            foreach (var b in bubbles) { Destroy(b.go); Destroy(b.shadow); Destroy(b.tether.gameObject); }
            bubbles.Clear();
            pN = Vector3.up; pF = Vector3.forward; pV = Vector3.zero;
            lives = 3; invulnUntil = 0; levelTime = 0; ropeActive = false; state = GameState.Playing;
            Vector3 At(float deg, Vector3 axis) => Quaternion.AngleAxis(deg, axis) * Vector3.up;
            switch (levelIdx)
            {
                case 0: SpawnBubble(3, At(35, Vector3.right)); break;
                case 1: SpawnBubble(3, At(35, Vector3.right)); SpawnBubble(2, At(-60, Vector3.forward)); break;
                default:
                    SpawnBubble(3, At(40, Vector3.right)); SpawnBubble(3, At(-40, Vector3.right));
                    SpawnBubble(3, At(40, Vector3.forward)); SpawnBubble(3, At(-40, Vector3.forward)); break;
            }
            SnapCamera();
        }

        void SpawnBubble(int size, Vector3 n, Vector3? dir = null, float alt = -1, float vAlt = 0)
        {
            var b = new Bubble { size = size, n = n.normalized };
            b.dir = (dir ?? Vector3.ProjectOnPlane(Random.onUnitSphere, b.n)).normalized;
            b.alt = alt < 0 ? BubbleApex[size] * 0.6f : alt; b.vAlt = vAlt;
            b.go = Prim(PrimitiveType.Sphere, BubbleColor[size], root.transform); b.go.name = "Bubble" + size;
            b.go.transform.localScale = Vector3.one * BubbleRadius[size] * 2f;
            b.mat = b.go.GetComponent<Renderer>().sharedMaterial; b.mat.SetFloat("_Glossiness", 0.9f);
            b.shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(b.shadow.GetComponent<Collider>());
            b.shadow.transform.SetParent(root.transform, false);
            b.shadowMat = Unlit(new Color(0, 0, 0, 0.4f)); b.shadow.GetComponent<Renderer>().sharedMaterial = b.shadowMat;
            b.tether = Line(new Color(1, 1, 1, 0.5f), 0.04f, root.transform);
            bubbles.Add(b);
        }

        // ---------- sphere helpers ----------
        // Moves a surface point n by a tangent displacement d; returns the rotation so carried tangent vectors can follow.
        Quaternion SurfaceStep(ref Vector3 n, Vector3 d)
        {
            float dist = d.magnitude;
            if (dist < 1e-6f) return Quaternion.identity;
            var q = Quaternion.AngleAxis(dist / R * Mathf.Rad2Deg, Vector3.Cross(n, d / dist));
            n = (q * n).normalized;
            return q;
        }
        static Vector3 Tangent(Vector3 v, Vector3 n) => Vector3.ProjectOnPlane(v, n);

        Vector3 PlayerPos => pN * R;
        Vector3 AimDir => (Mathf.Cos(AimAngle * Mathf.Deg2Rad) * pN + Mathf.Sin(AimAngle * Mathf.Deg2Rad) * pF).normalized;

        // =====================================================================
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            HandleInput();
            if (state == GameState.Playing)
            {
                levelTime += dt;
                UpdatePlayer(dt);
                UpdateRope(dt);
                UpdateBubbles(dt * speeds[speedIdx]);
                CheckHits();
                if (bubbles.Count == 0) state = GameState.Won;
            }
            UpdateVisuals();
        }

        void UpdatePlayer(float dt)
        {
            // Camera-relative stick -> desired tangent velocity
            Vector3 cr = Tangent(cam.transform.right, pN).normalized;
            Vector3 cf = Tangent(cam.transform.forward + cam.transform.up, pN).normalized;
            Vector3 target = (cr * joy.x + cf * joy.y) * PlayerMaxSpeed;

            // Instant turning, but a sharp direction change costs momentum
            float curS = pV.magnitude, tgtS = target.magnitude;
            Vector3 dir = curS > 0.01f ? pV / curS : pF;
            if (tgtS > 0.01f)
            {
                Vector3 newDir = target / tgtS;
                float turn = Vector3.Angle(dir, newDir);
                if (turn > SharpTurnDeg) { curS *= Mathf.Max(0f, Mathf.Cos(turn * Mathf.Deg2Rad)); lastEvent = $"sharp turn {turn:0}°"; }
                dir = newDir; pF = newDir;
            }
            curS = Mathf.MoveTowards(curS, tgtS, (tgtS > curS ? PlayerAccel : PlayerDecel) * dt);
            pV = dir * curS;

            var q = SurfaceStep(ref pN, pV * dt);
            pV = Tangent(q * pV, pN); pF = Tangent(q * pF, pN).normalized;
        }

        void Fire()
        {
            if (state != GameState.Playing || ropeActive) return;
            ropeActive = true; ropeOrigin = PlayerPos + pN * 1.2f; ropeDir = AimDir; ropeLen = 0;
            lastEvent = "fire";
        }

        void UpdateRope(float dt)
        {
            if (!ropeActive) return;
            ropeLen += RopeSpeed * dt;
            if (ropeLen >= RopeMaxLength) { ropeActive = false; return; }
            Vector3 tip = ropeOrigin + ropeDir * ropeLen;
            for (int i = 0; i < bubbles.Count; i++)
            {
                var b = bubbles[i];
                if (DistPointSegment(b.Center(R), ropeOrigin, tip) < BubbleRadius[b.size]) { Pop(b); ropeActive = false; return; }
            }
        }

        void Pop(Bubble b)
        {
            bubbles.Remove(b);
            Destroy(b.go); Destroy(b.shadow); Destroy(b.tether.gameObject);
            lastEvent = $"pop size {b.size}";
            if (b.size == 0) return;
            int s = b.size - 1;
            float kick = Mathf.Sqrt(2f * BubbleGravity * BubbleApex[s] * 0.4f);
            SpawnBubble(s, b.n, b.dir, b.alt + BubbleRadius[b.size] - BubbleRadius[s], kick);
            SpawnBubble(s, b.n, -b.dir, b.alt + BubbleRadius[b.size] - BubbleRadius[s], kick);
        }

        void UpdateBubbles(float dt)
        {
            foreach (var b in bubbles)
            {
                var q = SurfaceStep(ref b.n, b.dir * BubbleSpeed * dt);
                b.dir = Tangent(q * b.dir, b.n).normalized;
                b.vAlt -= BubbleGravity * dt; b.alt += b.vAlt * dt;
                if (b.alt <= 0) { b.alt = -b.alt; b.vAlt = Mathf.Sqrt(2f * BubbleGravity * BubbleApex[b.size]); } // fixed-apex bounce
            }
        }

        void CheckHits()
        {
            if (Time.time < invulnUntil) return;
            Vector3 feet = PlayerPos + pN * 0.4f, head = PlayerPos + pN * 1.6f;
            foreach (var b in bubbles)
            {
                if (DistPointSegment(b.Center(R), feet, head) < BubbleRadius[b.size] + 0.4f)
                {
                    lives--; invulnUntil = Time.time + InvulnTime; lastEvent = "HIT";
                    if (lives <= 0) state = GameState.Lost;
                    return;
                }
            }
        }

        static float DistPointSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector3.Distance(p, a + ab * t);
        }

        // =====================================================================
        void UpdateVisuals()
        {
            player.transform.SetPositionAndRotation(PlayerPos, Quaternion.LookRotation(pF, pN));
            bool flash = Time.time < invulnUntil && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f;
            foreach (var r in playerRends) r.enabled = !flash;

            ropeLine.enabled = ropeActive;
            if (ropeActive) { ropeLine.SetPosition(0, ropeOrigin); ropeLine.SetPosition(1, ropeOrigin + ropeDir * ropeLen); }
            guideLine.enabled = aimGuide && !ropeActive && state == GameState.Playing;
            if (guideLine.enabled) { var o = PlayerPos + pN * 1.2f; guideLine.SetPosition(0, o); guideLine.SetPosition(1, o + AimDir * RopeMaxLength); }

            float maxApex = BubbleApex[3];
            foreach (var b in bubbles)
            {
                Vector3 c = b.Center(R);
                b.go.transform.position = c;
                float glowK = 0f;
                if (glow)
                {
                    float d = Vector3.Distance(c, PlayerPos + pN) - BubbleRadius[b.size];
                    if (d < 3.5f) glowK = (1f - d / 3.5f) * (0.5f + 0.5f * Mathf.Sin(Time.time * 18f));
                }
                b.mat.color = Color.Lerp(BubbleColor[b.size], Color.white, glowK);

                // Blob shadow straight under the bubble (always on): helps the player line up under it
                float k = Mathf.Clamp01(b.alt / maxApex);
                float s = BubbleRadius[b.size] * 2f * Mathf.Lerp(1.1f, 0.7f, k);
                b.shadow.transform.SetPositionAndRotation(b.n * (R + 0.03f), Quaternion.FromToRotation(Vector3.up, b.n));
                b.shadow.transform.localScale = new Vector3(s, 0.005f, s);
                b.shadowMat.color = new Color(0, 0, 0, Mathf.Lerp(0.5f, 0.2f, k));

                b.tether.enabled = tethers;
                if (tethers) { b.tether.SetPosition(0, b.n * R); b.tether.SetPosition(1, c - b.n * BubbleRadius[b.size]); }
            }
        }

        // Legacy leash camera: on a high sphere, looking at the planet centre, follows only past the leash angle
        void LateUpdate()
        {
            Vector3 n = pN;
            float ang = Vector3.Angle(camDir, n);
            if (ang > LeashDeg) camDir = Vector3.RotateTowards(camDir, n, (ang - LeashDeg) * Mathf.Deg2Rad, 0f).normalized;
            Vector3 pos = camDir * (R * 2.5f + 10f);
            Vector3 up = Vector3.ProjectOnPlane(cam.transform.up, camDir);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.forward, camDir);
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, k);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(-cam.transform.position, up.normalized), k);

            if (sun) sun.transform.rotation = Quaternion.LookRotation(-camDir, up.normalized);
        }

        void SnapCamera()
        {
            if (!cam) return;
            camDir = pN;
            cam.transform.position = camDir * (R * 2.5f + 10f);
            cam.transform.rotation = Quaternion.LookRotation(-camDir, Vector3.forward);
        }

        // =====================================================================
        // Input: left half = floating move stick, right half = fire (touches, or the mouse as one finger) + keyboard
        Vector2 FireCenter => new Vector2(W - H * 0.18f, H * 0.22f);
        float FireR => H * 0.12f;

        Role Classify(Vector2 pos)
        {
            if (pos.y > H - BarH || state != GameState.Playing) return Role.Ignore;
            return pos.x < W * 0.5f ? Role.Joy : Role.Fire;
        }

        void HandleInput()
        {
            var events = new List<(int id, Vector2 pos, TouchPhase ph)>();
            for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); events.Add((t.fingerId, t.position, t.phase)); }
            if (Input.touchCount == 0)
            {
                Vector2 m = Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) events.Add((-1, m, TouchPhase.Began));
                else if (Input.GetMouseButton(0)) events.Add((-1, m, TouchPhase.Moved));
                else if (Input.GetMouseButtonUp(0)) events.Add((-1, m, TouchPhase.Ended));
            }

            foreach (var e in events)
            {
                if (e.ph == TouchPhase.Began)
                {
                    var p = new Ptr { role = Classify(e.pos), start = e.pos, pos = e.pos };
                    ptrs[e.id] = p;
                    if (p.role == Role.Fire) Fire();
                    continue;
                }
                if (!ptrs.TryGetValue(e.id, out var ptr)) continue;
                ptr.pos = e.pos;
                if (e.ph == TouchPhase.Ended || e.ph == TouchPhase.Canceled) ptrs.Remove(e.id);
            }

            joy = Vector2.zero;
            foreach (var p in ptrs.Values)
                if (p.role == Role.Joy) joy = Vector2.ClampMagnitude((p.pos - p.start) / (H * 0.12f), 1f);
            var kb = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (kb.sqrMagnitude > 0) joy = Vector2.ClampMagnitude(kb, 1f);
            if (forcedJoy.HasValue) joy = forcedJoy.Value;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)) Fire();
            if (Input.GetKeyDown(KeyCode.R)) StartLevel();
        }

        // =====================================================================
        // GUI (IMGUI: throwaway)
        GUIStyle label, small, btn, big;

        void OnGUI()
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H / 28f), fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H / 44f), wordWrap = true };
                btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(H / 42f) };
                big = new GUIStyle(label) { fontSize = Mathf.RoundToInt(H / 12f), alignment = TextAnchor.MiddleCenter };
            }
            DrawBar();
            DrawControls();
            DrawArrows();

            Shadowed(new Rect(H * 0.03f, BarH + 8, W * 0.6f, H * 0.06f), $"Lives {new string('♥', Mathf.Max(lives, 0))}   Bubbles {bubbles.Count}   {levelTime:0.0}s", label);

            // State readout (surface the state)
            string st = $"aim fixed {90 - AimAngle:0}° above horizon   arrows={arrows}\n" +
                        $"speed={pV.magnitude:0.0} joy=({joy.x:0.00},{joy.y:0.00}) rope={(ropeActive ? ropeLen.ToString("0.0") : "-")}\n" +
                        $"R={R} bubbleSpeed={speeds[speedIdx]}x  last={lastEvent}  fingers={ptrs.Count}";
            Shadowed(new Rect(H * 0.03f, H - H * 0.17f, W * 0.45f, H * 0.16f), st, small);
            Shadowed(new Rect(W * 0.3f, H - H * 0.07f, W * 0.4f, H * 0.07f), "Left half: drag to move. Right half: tap to fire.", small);

            if (state != GameState.Playing)
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(0, 0, W, H), texWhite); GUI.color = Color.white;
                GUI.Label(new Rect(0, H * 0.3f, W, H * 0.2f), state == GameState.Won ? $"Cleared! {levelTime:0.0}s  lives {lives}" : "Out of lives", big);
                if (GUI.Button(new Rect(W * 0.5f - H * 0.25f, H * 0.55f, H * 0.5f, H * 0.12f), "Try again", btn)) StartLevel();
            }
        }

        void DrawBar()
        {
            GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(new Rect(0, 0, W, BarH), texWhite); GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(4, 2, W - 8, BarH - 4));
            GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            if (B($"Arrows: {arrows}")) arrows = Next(arrows);
            if (B(Tog("Tether", tethers))) tethers = !tethers;
            if (B(Tog("Glow", glow))) glow = !glow;
            if (B(Tog("Guide", aimGuide))) aimGuide = !aimGuide;
            if (B($"Planet R={R}")) { radiusIdx = (radiusIdx + 1) % radii.Length; BuildWorld(); }
            if (B($"Bubble speed {speeds[speedIdx]}x")) speedIdx = (speedIdx + 1) % speeds.Length;
            if (B($"Level: {levelNames[levelIdx]}")) { levelIdx = (levelIdx + 1) % levelNames.Length; StartLevel(); }
            if (B("Restart")) StartLevel();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
        bool B(string s) => GUILayout.Button(s, btn, GUILayout.ExpandHeight(true));
        static string Tog(string s, bool on) => (on ? "[x] " : "[ ] ") + s;
        static T Next<T>(T v) where T : System.Enum
        {
            var vals = (T[])System.Enum.GetValues(typeof(T));
            return vals[(System.Array.IndexOf(vals, v) + 1) % vals.Length];
        }

        void DrawControls()
        {
            if (state != GameState.Playing) return;
            Ptr joyP = null; foreach (var p in ptrs.Values) if (p.role == Role.Joy) joyP = p;
            float jr = H * 0.12f;
            if (joyP != null)
            {
                Disc(joyP.start, jr, new Color(1, 1, 1, 0.25f), texRing);
                Disc(joyP.start + Vector2.ClampMagnitude(joyP.pos - joyP.start, jr), jr * 0.45f, new Color(1, 1, 1, 0.5f), texDisc);
            }
            else Disc(new Vector2(H * 0.25f, H * 0.3f), jr, new Color(1, 1, 1, 0.12f), texRing);
            Disc(FireCenter, FireR, new Color(1f, 0.4f, 0.3f, ropeActive ? 0.25f : 0.55f), texDisc);
        }

        void Disc(Vector2 screenPos, float r, Color c, Texture2D tex)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(screenPos.x - r, H - screenPos.y - r, r * 2, r * 2), tex);
            GUI.color = Color.white;
        }

        void DrawArrows()
        {
            if (arrows == ArrowMode.Off || state != GameState.Playing) return;
            var off = new List<(Bubble b, Vector3 vp)>();
            bool anyOn = false;
            foreach (var b in bubbles)
            {
                var vp = cam.WorldToViewportPoint(b.Center(R));
                bool on = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
                if (on) anyOn = true; else off.Add((b, vp));
            }
            if (arrows == ArrowMode.Nearest)
            {
                if (anyOn || off.Count == 0) return;
                off.Sort((a, c) => Vector3.Distance(a.b.Center(R), PlayerPos).CompareTo(Vector3.Distance(c.b.Center(R), PlayerPos)));
                off.RemoveRange(1, off.Count - 1);
            }
            foreach (var (b, vp0) in off)
            {
                Vector2 d = new Vector2(vp0.x - 0.5f, vp0.y - 0.5f);
                if (vp0.z < 0) d = -d;
                if (d.sqrMagnitude < 1e-6f) d = Vector2.down;
                d = new Vector2(d.x * W, d.y * H).normalized;
                float sx = (W * 0.5f - H * 0.08f) / Mathf.Max(Mathf.Abs(d.x), 1e-4f);
                float sy = ((H - BarH) * 0.5f - H * 0.08f) / Mathf.Max(Mathf.Abs(d.y), 1e-4f);
                Vector2 sp = new Vector2(W * 0.5f, H * 0.5f - BarH * 0.5f) + d * Mathf.Min(sx, sy);
                float size = H * 0.06f;
                var gp = new Vector2(sp.x, H - sp.y);
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(-Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, gp);
                GUI.color = BubbleColor[b.size];
                GUI.DrawTexture(new Rect(gp.x - size, gp.y - size, size * 2, size * 2), texTri);
                GUI.matrix = m; GUI.color = Color.white;
            }
        }

        void Shadowed(Rect r, string s, GUIStyle st)
        {
            var c = st.normal.textColor;
            st.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            st.normal.textColor = Color.white; GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        static Texture2D MakeCircleTex(bool ring)
        {
            const int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                    float a = Mathf.Clamp01((1f - d) * 40f);
                    if (ring) a *= Mathf.Clamp01((d - 0.85f) * 40f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply(); return t;
        }
        static Texture2D MakeTriTex()
        {
            const int S = 64; var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Abs(y - S / 2f) <= (S - 1 - x) * 0.5f ? 1f : 0f));
            t.Apply(); return t;
        }
    }
}
