// PROTOTYPE - throwaway. Answers issue #9 (planet gameplay feel). Do not build on this code.
// Builds everything at runtime: planet, player, bubbles, rope, camera, HUD and the variant switcher.
using System.Collections.Generic;
using UnityEngine;

namespace PlanetFeelPrototype
{
    public enum AimScheme { DragRelease, SliderButton, HoldSweep, SwipeJump }
    public enum CamMode { Chase, Side, TopDown, LegacyLeash }
    public enum ArrowMode { Off, Nearest, All }

    public class PlanetFeel : MonoBehaviour
    {
        // ---------- variants (switched from the top bar) ----------
        AimScheme aim = AimScheme.DragRelease;
        CamMode camMode = CamMode.Chase;
        ArrowMode arrows = ArrowMode.Nearest;
        bool shadows = true, tethers = false, glow = false, hideHills = true, aimGuide = true;
        readonly float[] radii = { 12f, 20f, 30f }; int radiusIdx = 1;
        readonly float[] speeds = { 0.6f, 1f, 1.4f }; int speedIdx = 1;
        readonly string[] levelNames = { "1 big", "2 big", "4 big" }; int levelIdx = 1;
        float R => radii[radiusIdx];

        // ---------- tuning ----------
        const float PlayerMaxSpeed = 7f, PlayerAccel = 30f, PlayerDecel = 40f, JumpSpeed = 9f, PlayerGravity = 25f;
        const float RopeSpeed = 30f, RopeMaxLength = 14f, InvulnTime = 1.5f;
        static readonly float[] BubbleRadius = { 0.45f, 0.75f, 1.15f, 1.6f };
        static readonly float[] BubbleApex = { 3.5f, 5f, 6.5f, 8f };
        static readonly Color[] BubbleColor = {
            new Color(1f, 0.85f, 0.1f), new Color(0.2f, 0.6f, 1f), new Color(0.75f, 0.3f, 1f), new Color(1f, 0.25f, 0.3f) };
        const float BubbleGravity = 14f, BubbleSpeed = 3.2f;

        // ---------- world ----------
        GameObject root;
        Camera cam; Light sun;
        readonly List<(Vector3 c, float r, Renderer rend)> hills = new List<(Vector3, float, Renderer)>();

        // ---------- player ----------
        Vector3 pN, pF, pV, camF; // up, facing, tangent velocity, camera tangent reference
        float pAlt, pVAlt;
        GameObject player; Renderer[] playerRends;
        int lives; float invulnUntil, levelTime;
        float aimAngle = 25f; // degrees from local up; 0 = straight up, 90 = horizon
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
        Vector3 legacyCamDir = Vector3.up;

        // ---------- input ----------
        enum Role { Ignore, Joy, Aim, Slider, Fire, Jump }
        class Ptr { public Role role; public Vector2 start, pos; public float t0, startAngle, sweepT; public bool cancelled; }
        readonly Dictionary<int, Ptr> ptrs = new Dictionary<int, Ptr>();
        Vector2 joy; Vector2? forcedJoy;
        string lastEvent = "-";

        // ---------- GUI ----------
        Texture2D texDisc, texRing, texTri, texWhite;
        float W => Screen.width; float H => Screen.height;
        float BarH => H * 0.13f;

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
            baseMat = baseMaterial ? baseMaterial : new Material(Shader.Find("Standard"));
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            texDisc = MakeCircleTex(false); texRing = MakeCircleTex(true); texTri = MakeTriTex(); texWhite = Texture2D.whiteTexture;
            BuildWorld();
            // Smoke check: "-pfshot <dir>" walks forward, fires, screenshots each camera mode and quits.
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-pfshot");
            if (i >= 0 && i + 1 < args.Length) StartCoroutine(SmokeShots(args[i + 1]));
        }

        System.Collections.IEnumerator SmokeShots(string dir)
        {
            foreach (CamMode m in System.Enum.GetValues(typeof(CamMode)))
            {
                camMode = m; tethers = m == CamMode.Side; aimAngle = 30f;
                float t = Time.time;
                while (Time.time - t < 2.5f) { forcedJoy = new Vector2(0.3f, 1f); yield return null; }
                Fire();
                yield return new WaitForSeconds(0.25f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"pf_{m}.png"));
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
            g.GetComponent<Renderer>().sharedMaterial = Mat(c);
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
            hills.Clear(); bubbles.Clear();
            root = new GameObject("PROTOTYPE_World");

            var planet = Prim(PrimitiveType.Sphere, new Color(0.35f, 0.78f, 0.3f), root.transform);
            planet.name = "Planet"; planet.transform.localScale = Vector3.one * R * 2f;

            // Decorative hills (no collision) to test occlusion
            var rng = new System.Random(9);
            for (int i = 0; i < 12; i++)
            {
                var n = new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1).normalized;
                if (Vector3.Angle(n, Vector3.up) < 12f) continue; // keep the spawn clear
                float hr = R * 0.18f;
                var h = Prim(PrimitiveType.Sphere, new Color(0.25f, 0.6f, 0.25f), root.transform);
                h.name = "Hill(decorative)";
                var c = n * (R - hr * 0.4f);
                h.transform.position = c; h.transform.localScale = Vector3.one * hr * 2f;
                hills.Add((c, hr, h.GetComponent<Renderer>()));
            }

            player = new GameObject("Player");
            player.transform.SetParent(root.transform, false);
            var body = Prim(PrimitiveType.Capsule, new Color(1f, 0.6f, 0.2f), player.transform);
            body.transform.localPosition = new Vector3(0, 1f, 0); body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            var nose = Prim(PrimitiveType.Cube, new Color(0.15f, 0.15f, 0.2f), player.transform);
            nose.transform.localPosition = new Vector3(0, 1.5f, 0.4f); nose.transform.localScale = new Vector3(0.5f, 0.25f, 0.3f);
            playerRends = player.GetComponentsInChildren<Renderer>();

            ropeLine = Line(new Color(1f, 1f, 0.85f), 0.14f, root.transform);
            guideLine = Line(new Color(1f, 1f, 1f, 0.45f), 0.05f, root.transform);
            legacyCamDir = Vector3.up;
            StartLevel();
            SnapCamera();
        }

        void StartLevel()
        {
            foreach (var b in bubbles) { Destroy(b.go); Destroy(b.shadow); Destroy(b.tether.gameObject); }
            bubbles.Clear();
            pN = Vector3.up; pF = Vector3.forward; camF = pF; pV = Vector3.zero; pAlt = 0; pVAlt = 0;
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

        Vector3 PlayerPos => pN * (R + pAlt);
        Vector3 AimDir => (Mathf.Cos(aimAngle * Mathf.Deg2Rad) * pN + Mathf.Sin(aimAngle * Mathf.Deg2Rad) * pF).normalized;

        // =====================================================================
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            HandleInput(dt);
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

            // Momentum: the faster you go (the further you drag) the slower you can turn
            float curS = pV.magnitude, tgtS = target.magnitude;
            Vector3 curDir = curS > 0.01f ? pV / curS : (tgtS > 0.01f ? target / tgtS : pF);
            if (tgtS > 0.01f)
            {
                float turnDeg = Mathf.Lerp(900f, 200f, curS / PlayerMaxSpeed) * dt;
                curDir = Vector3.RotateTowards(curDir, target / tgtS, turnDeg * Mathf.Deg2Rad, 0f);
            }
            curS = Mathf.MoveTowards(curS, tgtS, (tgtS > curS ? PlayerAccel : PlayerDecel) * dt);
            pV = curDir * curS;
            if (curS > 0.3f) pF = curDir;

            var q = SurfaceStep(ref pN, pV * dt);
            pV = Tangent(q * pV, pN); pF = Tangent(q * pF, pN).normalized; camF = Tangent(q * camF, pN).normalized;

            // Jump / radial gravity
            pVAlt -= PlayerGravity * dt; pAlt += pVAlt * dt;
            if (pAlt <= 0) { pAlt = 0; pVAlt = 0; }

            // Chase camera slowly realigns behind the facing; other modes keep their own heading
            if (camMode == CamMode.Chase && curS > 0.5f)
                camF = Vector3.Slerp(camF, pF, 1f - Mathf.Exp(-2.5f * dt)).normalized;
        }

        void Jump()
        {
            if (state != GameState.Playing) return;
            if (pAlt <= 0.01f) { pVAlt = JumpSpeed; lastEvent = "jump"; }
        }

        void Fire()
        {
            if (state != GameState.Playing || ropeActive) return;
            ropeActive = true; ropeOrigin = PlayerPos + pN * 1.2f; ropeDir = AimDir; ropeLen = 0;
            lastEvent = $"fire @ {aimAngle:0}°";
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

                b.shadow.SetActive(shadows);
                if (shadows)
                {
                    float k = Mathf.Clamp01(b.alt / maxApex);
                    float s = BubbleRadius[b.size] * 2f * Mathf.Lerp(1.1f, 0.7f, k);
                    b.shadow.transform.SetPositionAndRotation(b.n * (R + 0.03f), Quaternion.FromToRotation(Vector3.up, b.n));
                    b.shadow.transform.localScale = new Vector3(s, 0.005f, s);
                    b.shadowMat.color = new Color(0, 0, 0, Mathf.Lerp(0.5f, 0.2f, k));
                }
                b.tether.enabled = tethers;
                if (tethers) { b.tether.SetPosition(0, b.n * R); b.tether.SetPosition(1, c - b.n * BubbleRadius[b.size]); }
            }
        }

        void LateUpdate()
        {
            Vector3 p = PlayerPos, n = pN;
            Vector3 camRight = Vector3.Cross(n, camF);
            Vector3 pos, look, up;
            switch (camMode)
            {
                case CamMode.Chase:
                    pos = p - camF * 9f * Mathf.Cos(25f * Mathf.Deg2Rad) + n * (9f * Mathf.Sin(25f * Mathf.Deg2Rad) + 1.5f);
                    look = p + n * 3f; up = n; break;
                case CamMode.Side:
                    pos = p + camRight * 15f + n * 4f; look = p + n * 4.5f; up = n; break;
                case CamMode.TopDown:
                    pos = p + n * 24f - camF * 7f; look = p; up = camF; break;
                default: // LegacyLeash: camera on a high sphere looking at the planet centre, follows only past a leash
                    float leash = 18f;
                    float ang = Vector3.Angle(legacyCamDir, n);
                    if (ang > leash) legacyCamDir = Vector3.RotateTowards(legacyCamDir, n, (ang - leash) * Mathf.Deg2Rad, 0f).normalized;
                    pos = legacyCamDir * (R * 2.5f + 10f); look = Vector3.zero;
                    up = Vector3.ProjectOnPlane(cam.transform.up, legacyCamDir).normalized; break;
            }
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, k);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(look - cam.transform.position, up), k);

            if (sun) sun.transform.rotation = Quaternion.LookRotation(-(n + camF * 0.4f - camRight * 0.5f).normalized, camF);

            // Hide hills that occlude the player or a bubble
            foreach (var h in hills)
            {
                bool occl = false;
                if (hideHills)
                {
                    Vector3 cp = cam.transform.position;
                    occl = DistPointSegment(h.c, cp, p + n) < h.r;
                    foreach (var b in bubbles) if (!occl && DistPointSegment(h.c, cp, b.Center(R)) < h.r) occl = true;
                }
                h.rend.enabled = !occl;
            }
        }

        void SnapCamera()
        {
            for (int i = 0; i < 60; i++) LateUpdate(); // converge the smoothed camera on (re)start
        }

        // =====================================================================
        // Input: touches (or the mouse as one finger) + keyboard fallback
        Vector2 FireCenter => new Vector2(W - H * 0.16f, H * 0.2f);
        float FireR => H * 0.11f;
        Vector2 JumpCenter => aim == AimScheme.DragRelease ? new Vector2(W - H * 0.12f, H * 0.14f) : new Vector2(W - H * 0.4f, H * 0.12f);
        float JumpR => H * 0.075f;
        Rect SliderRect => new Rect(W - H * 0.1f, H * 0.38f, H * 0.07f, H * 0.4f); // screen coords, origin bottom-left

        Role Classify(Vector2 pos)
        {
            if (pos.y > H - BarH || state != GameState.Playing) return Role.Ignore;
            if (pos.x < W * 0.5f) return Role.Joy;
            bool inJump = Vector2.Distance(pos, JumpCenter) < JumpR * 1.2f;
            bool inFire = Vector2.Distance(pos, FireCenter) < FireR * 1.2f;
            switch (aim)
            {
                case AimScheme.DragRelease: return inJump ? Role.Jump : Role.Aim;
                case AimScheme.SwipeJump: return Role.Aim;
                case AimScheme.SliderButton:
                    if (inJump) return Role.Jump; if (inFire) return Role.Fire;
                    var sr = SliderRect; sr.xMin -= H * 0.05f; sr.xMax += H * 0.05f;
                    return sr.Contains(pos) ? Role.Slider : Role.Ignore;
                default: // HoldSweep
                    if (inJump) return Role.Jump; return inFire ? Role.Fire : Role.Ignore;
            }
        }

        void HandleInput(float dt)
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
                    var p = new Ptr { role = Classify(e.pos), start = e.pos, pos = e.pos, t0 = Time.time, startAngle = aimAngle };
                    ptrs[e.id] = p;
                    if (p.role == Role.Jump) Jump();
                    if (p.role == Role.Fire && aim == AimScheme.SliderButton) Fire();
                    if (p.role == Role.Slider) SetAimFromSlider(e.pos);
                    continue;
                }
                if (!ptrs.TryGetValue(e.id, out var ptr)) continue;
                ptr.pos = e.pos;
                bool ended = e.ph == TouchPhase.Ended || e.ph == TouchPhase.Canceled;
                float dy = e.pos.y - ptr.start.y;
                switch (ptr.role)
                {
                    case Role.Aim:
                        if (ptr.cancelled) break;
                        if (aim == AimScheme.SwipeJump && Time.time - ptr.t0 < 0.18f && dy > H * 0.07f)
                        { ptr.cancelled = true; aimAngle = ptr.startAngle; Jump(); break; }
                        aimAngle = Mathf.Clamp(ptr.startAngle - dy / (H * 0.35f) * 90f, 0f, 90f);
                        if (ended) Fire();
                        break;
                    case Role.Slider: SetAimFromSlider(e.pos); break;
                    case Role.Fire:
                        if (aim == AimScheme.HoldSweep)
                        {
                            ptr.sweepT += dt;
                            aimAngle = 90f - Mathf.PingPong(ptr.sweepT * 110f, 90f);
                            if (ended) Fire();
                        }
                        break;
                }
                if (ended) ptrs.Remove(e.id);
            }

            joy = Vector2.zero;
            foreach (var p in ptrs.Values)
                if (p.role == Role.Joy) joy = Vector2.ClampMagnitude((p.pos - p.start) / (H * 0.12f), 1f);
            var kb = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (kb.sqrMagnitude > 0) joy = Vector2.ClampMagnitude(kb, 1f);
            if (forcedJoy.HasValue) joy = forcedJoy.Value;

            if (Input.GetKeyDown(KeyCode.Space)) Jump();
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)) Fire();
            if (Input.GetKey(KeyCode.Q)) aimAngle = Mathf.Clamp(aimAngle + 70f * dt, 0, 90);
            if (Input.GetKey(KeyCode.E)) aimAngle = Mathf.Clamp(aimAngle - 70f * dt, 0, 90);
            if (Input.GetKeyDown(KeyCode.R)) { StartLevel(); SnapCamera(); }
        }

        void SetAimFromSlider(Vector2 pos)
        {
            var r = SliderRect;
            aimAngle = Mathf.Lerp(90f, 0f, Mathf.Clamp01((pos.y - r.yMin) / r.height)); // top = straight up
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

            // HUD
            Shadowed(new Rect(H * 0.03f, BarH + 8, W * 0.5f, H * 0.06f), $"Lives {new string('♥', Mathf.Max(lives, 0))}   Bubbles {bubbles.Count}   {levelTime:0.0}s", label);
            Shadowed(new Rect(W * 0.5f - H * 0.2f, BarH + 8, H * 0.4f, H * 0.06f), $"Aim {aimAngle:0}°", label);

            // State readout (surface the state)
            string st = $"aim={aim} cam={camMode} arrows={arrows}\n" +
                        $"speed={pV.magnitude:0.0} alt={pAlt:0.0} joy=({joy.x:0.00},{joy.y:0.00}) rope={(ropeActive ? ropeLen.ToString("0.0") : "-")}\n" +
                        $"R={R} bubbleSpeed={speeds[speedIdx]}x  last={lastEvent}  fingers={ptrs.Count}";
            Shadowed(new Rect(H * 0.03f, H - H * 0.17f, W * 0.45f, H * 0.16f), st, small);
            Shadowed(new Rect(W * 0.3f, H - H * 0.07f, W * 0.4f, H * 0.07f), SchemeHelp(), small);

            if (state != GameState.Playing)
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(0, 0, W, H), texWhite); GUI.color = Color.white;
                GUI.Label(new Rect(0, H * 0.3f, W, H * 0.2f), state == GameState.Won ? $"Cleared! {levelTime:0.0}s  lives {lives}" : "Out of lives", big);
                if (GUI.Button(new Rect(W * 0.5f - H * 0.25f, H * 0.55f, H * 0.5f, H * 0.12f), "Try again", btn)) { StartLevel(); SnapCamera(); }
            }
        }

        string SchemeHelp()
        {
            switch (aim)
            {
                case AimScheme.DragRelease: return "Right half: drag up/down = aim, release = fire. Small button = jump.";
                case AimScheme.SliderButton: return "Right edge slider = aim (top = straight up). Big button = fire, small = jump.";
                case AimScheme.HoldSweep: return "Hold big button: aim sweeps; release = fire. Small button = jump.";
                default: return "Right half: slow drag = aim, release = fire. Quick flick up = jump.";
            }
        }

        void DrawBar()
        {
            GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(new Rect(0, 0, W, BarH), texWhite); GUI.color = Color.white;
            float rowH = BarH / 2f - 4;
            GUILayout.BeginArea(new Rect(4, 2, W - 8, BarH));
            GUILayout.BeginHorizontal(GUILayout.Height(rowH));
            if (B($"Aim: {aim}")) { aim = Next(aim); ptrs.Clear(); }
            if (B($"Cam: {camMode}")) { camMode = Next(camMode); if (camMode == CamMode.LegacyLeash) legacyCamDir = pN; }
            if (B($"Arrows: {arrows}")) arrows = Next(arrows);
            if (B(Tog("Shadow", shadows))) shadows = !shadows;
            if (B(Tog("Tether", tethers))) tethers = !tethers;
            if (B(Tog("Glow", glow))) glow = !glow;
            if (B(Tog("Hide hills", hideHills))) hideHills = !hideHills;
            if (B(Tog("Guide", aimGuide))) aimGuide = !aimGuide;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(GUILayout.Height(rowH));
            if (B($"Planet R={R}")) { radiusIdx = (radiusIdx + 1) % radii.Length; BuildWorld(); }
            if (B($"Bubble speed {speeds[speedIdx]}x")) speedIdx = (speedIdx + 1) % speeds.Length;
            if (B($"Level: {levelNames[levelIdx]}")) { levelIdx = (levelIdx + 1) % levelNames.Length; StartLevel(); SnapCamera(); }
            if (B("Restart")) { StartLevel(); SnapCamera(); }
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
            // Move stick
            Ptr joyP = null; foreach (var p in ptrs.Values) if (p.role == Role.Joy) joyP = p;
            float jr = H * 0.12f;
            if (joyP != null)
            {
                Disc(joyP.start, jr, new Color(1, 1, 1, 0.25f), texRing);
                Disc(joyP.start + Vector2.ClampMagnitude(joyP.pos - joyP.start, jr), jr * 0.45f, new Color(1, 1, 1, 0.5f), texDisc);
            }
            else Disc(new Vector2(H * 0.25f, H * 0.3f), jr, new Color(1, 1, 1, 0.12f), texRing);

            if (aim != AimScheme.SwipeJump) Disc(JumpCenter, JumpR, new Color(0.3f, 0.9f, 1f, 0.5f), texDisc);
            if (aim == AimScheme.SliderButton || aim == AimScheme.HoldSweep) Disc(FireCenter, FireR, new Color(1f, 0.4f, 0.3f, 0.55f), texDisc);
            if (aim == AimScheme.SliderButton)
            {
                var r = SliderRect;
                GUI.color = new Color(1, 1, 1, 0.3f); GUI.DrawTexture(new Rect(r.x, H - r.yMax, r.width, r.height), texWhite);
                float y = Mathf.Lerp(r.yMin, r.yMax, 1f - aimAngle / 90f);
                Disc(new Vector2(r.center.x, y), r.width * 0.8f, new Color(1, 1, 0.6f, 0.9f), texDisc);
            }
            foreach (var p in ptrs.Values)
                if (p.role == Role.Aim && !p.cancelled) Disc(p.start, H * 0.05f, new Color(1, 1, 0.6f, 0.5f), texRing);
            GUI.color = Color.white;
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
