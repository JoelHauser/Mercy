using System.Collections.Generic;
using EFT;
using UnityEngine;
using UnityEngine.AI;

namespace Mercy
{
    // 1.1.0: Move there. Menu 8 closes the menu into this aim mode: you look where he should go,
    // a dot marks the spot (pale: he can get there; red: he can't, with why), and the interact key
    // (or the menu key) sends him (Orders, OrderKind.MoveThere). Cancel: 0, Esc, 12 s, or you more
    // than Orders.MoveThereGiveRange from him; also anything that would close the menu on him.
    //
    // The spot: a ray from your eyes along your look (static geometry and terrain, the mask
    // Perception.LineClear uses), then the nearest NavMesh point, then a path from him
    // (Perception.Reachable), 4x a second. While aiming the hotbar keys and the interact key are
    // ours (InputGuard), as while the menu is open.
    internal static class MoveAim
    {
        private const float Limit = 12f;
        private const float Refresh = 0.25f;

        private static SurrenderState _s;
        private static float _since, _next;
        private static int _beginFrame = -1;
        private static bool _valid;
        private static bool _hit;
        private static Vector3 _point;
        private static string _why;

        private static Texture2D _dot;
        private static GUIStyle _label, _help;
        private static readonly GUIContent _labelC = new GUIContent(), _helpC = new GUIContent();

        // Allies (2026-12-10): Go here for a group of allies, measured from you (they may be far off).
        private static List<AllyState> _allies;
        private const float AllyRange = 100f;

        internal static bool Active => _s != null || _allies != null;

        private static string Who => _s != null ? _s.Name : _allies != null && _allies.Count == 1 ? _allies[0].Name : "your allies";

        internal static void BeginAllies(List<AllyState> group, Player me)
        {
            _s = null;
            _allies = group;
            _since = Time.time;
            _next = 0f;
            _beginFrame = Time.frameCount;
            _valid = _hit = false;
            _why = null;
            InputGuard.ReadBindings();
            InputGuard.Claim();
        }

        internal static void Begin(SurrenderState s, Player me)
        {
            _s = s;
            _since = Time.time;
            _next = 0f;
            _beginFrame = Time.frameCount;
            _valid = _hit = false;
            _why = null;
            InputGuard.ReadBindings();
            InputGuard.Claim();
            if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"{s.Name}: Move there: choosing a spot");
        }

        internal static void Reset()
        {
            _s = null;
            _allies = null;
            _valid = _hit = false;
        }

        // Hot-reload teardown: the dot texture is ours.
        internal static void Dispose()
        {
            Reset();
            if (_dot != null) Object.Destroy(_dot);
            _dot = null;
            _label = _help = null;
        }

        private static void Cancel(string why)
        {
            if (_s == null && _allies == null) return;
            if (Settings.VerboseLogs.Value || Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"{Who}: {(_allies != null ? "Go here" : "Move there")} cancelled ({why ?? "you"})");
            if (why != null) OrderMenu.Notify($"{(_allies != null ? "Go here" : "Move there")}: {why}", NoteKind.Error);
            _s = null;
            _allies = null;
            InputGuard.Release();
        }

        // OrderMenu.Update, every frame while active (the menu itself stays closed meanwhile).
        internal static void Update(Player me)
        {
            if (_allies != null) { UpdateAllies(me); return; }
            SurrenderState s = _s;
            if (s == null) return;
            InputGuard.Claim();
            InputGuard.ClaimInteract();
            if (Cursor.visible || Input.GetKeyDown(KeyCode.Escape)) { Cancel(null); return; }
            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) { Cancel(null); return; }
            if (s.Dead || s.Bot == null || !Perception.Alive(s.Bot) || !SurrenderRegistry.TryGet(s.Bot, out SurrenderState now) || now != s ||
                s.Phase != Phase.HandsUp || s.Custody != null) { Cancel($"{s.Name} isn't holding his hands up"); return; }
            if (s.Treating) { Cancel($"{s.Name} is treating his wounds"); return; }
            if (Time.time - _since > Limit) { Cancel("took too long"); return; }
            if (UMath.Distance(me.Position, s.Bot.Position) > Orders.MoveThereGiveRange) { Cancel($"too far from {s.Name}"); return; }

            if (Time.time >= _next) { _next = Time.time + Refresh; Aim(me, s); }

            bool confirm = InputGuard.InteractDown() || OrderMenu.Pressed(Settings.MenuKey.Value);
            if (!confirm || Time.frameCount == _beginFrame) return;
            Aim(me, s);   // the spot under your look right now, not up to 0.25 s ago
            if (!_valid)
            {
                OrderMenu.Notify($"Move there: {_why ?? "pick a spot"}", NoteKind.Error);
                return;
            }
            s.MoveTarget = _point;
            _s = null;
            InputGuard.Release();
            Orders.Give(s, OrderKind.MoveThere, me, human: true, out _);
        }

        private static void UpdateAllies(Player me)
        {
            InputGuard.Claim();
            InputGuard.ClaimInteract();
            if (Cursor.visible || Input.GetKeyDown(KeyCode.Escape)) { Cancel(null); return; }
            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) { Cancel(null); return; }
            _allies.RemoveAll(a => a == null || !Allies.Is(a.Bot));
            if (_allies.Count == 0) { Cancel("no ally left to send"); return; }
            if (Time.time - _since > Limit) { Cancel("took too long"); return; }
            if (Time.time >= _next) { _next = Time.time + Refresh; Aim(me, null); }
            bool confirm = InputGuard.InteractDown() || OrderMenu.Pressed(Settings.MenuKey.Value);
            if (!confirm || Time.frameCount == _beginFrame) return;
            Aim(me, null);
            if (!_valid) { OrderMenu.Notify($"Go here: {_why ?? "pick a spot"}", NoteKind.Error); return; }
            List<AllyState> g = _allies;
            _allies = null;
            InputGuard.Release();
            Allies.Give(g, OrderKind.AllyGoHere, me, _point);
        }

        private static void Aim(Player me, SurrenderState s)
        {
            _valid = false;
            if (s == null)
            {
                Vector3 eye0 = Perception.Eye(me);
                _hit = Physics.Raycast(eye0, me.LookDirection, out RaycastHit h0, AllyRange + 20f, LayersMaskController.HighPolyWithTerrainMask, QueryTriggerInteraction.Ignore);
                if (!_hit) { _why = "aim at the ground"; return; }
                _point = h0.point;
                if (!NavMesh.SamplePosition(h0.point, out NavMeshHit n0, 1.2f, NavMesh.AllAreas)) { _why = "they can't stand there"; return; }
                _point = n0.position;
                float d0 = Perception.Flat(me.Position, _point);
                if (d0 > AllyRange) { _why = $"too far ({d0:0} m)"; return; }
                if (_allies != null && _allies.Count > 0 && !Perception.Reachable(_allies[0].Bot.Position, _point)) { _why = "no way there"; return; }
                _valid = true; _why = null;
                return;
            }
            float range = Settings.MoveThereRange.Value;
            Vector3 eye = Perception.Eye(me);
            _hit = Physics.Raycast(eye, me.LookDirection, out RaycastHit hit, range + 20f, LayersMaskController.HighPolyWithTerrainMask, QueryTriggerInteraction.Ignore);
            if (!_hit) { _why = "aim at the ground"; return; }
            _point = hit.point;
            if (!NavMesh.SamplePosition(hit.point, out NavMeshHit nh, 1.2f, NavMesh.AllAreas)) { _why = "he can't stand there"; return; }
            _point = nh.position;
            float d = Perception.Flat(s.Bot.Position, _point);
            if (d > range) { _why = $"too far from him ({d:0} m)"; return; }
            if (d < 0.75f) { _why = "he's already there"; return; }
            if (!Perception.Reachable(s.Bot.Position, _point)) { _why = "no way there"; return; }
            _valid = true;
            _why = null;
        }

        // ---- drawing (RuntimeGui -> OrderMenu.OnGUI, repaint only) ---------------------------

        private static readonly Color Pale = new Color(0.86f, 0.85f, 0.80f, 0.95f);
        private static readonly Color Bad = new Color(0.78f, 0.34f, 0.29f, 0.95f);
        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.6f);

        internal static void Draw()
        {
            if ((_s == null && _allies == null) || Event.current.type != EventType.Repaint) return;
            Ensure();
            float k = UMath.Max(0.5f, Settings.MenuScale.Value) * Screen.height / 1080f;
            string key = InputGuard.InteractLabel;

            _helpC.text = _allies != null ? $"Go here: aim where {Who} should go   {key} send   0 cancel"
                                          : $"Move there: aim where {Who} should go   {key} send   0 cancel";
            _help.fontSize = UMath.RoundToInt(15f * k);
            Vector2 hs = _help.CalcSize(_helpC);
            Rect hr = new Rect((Screen.width - hs.x) * 0.5f, Screen.height * 0.72f, hs.x, hs.y);
            Shadowed(hr, _helpC, _help, Pale);

            if (!_hit) return;
            Camera cam = EFT.CameraControl.CameraManager.Instance?.Camera;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(UMath.Add(_point, UMath.Mul(UMath.Vector3Up, 0.05f)));
            if (sp.z <= 0f) return;
            // The camera may render at a lower resolution than the screen (upscalers).
            float x = sp.x * Screen.width / UMath.Max(1f, cam.pixelWidth);
            float y = Screen.height - sp.y * Screen.height / UMath.Max(1f, cam.pixelHeight);
            float r = 7f * k;
            Color c = _valid ? Pale : Bad;
            Color old = GUI.color;
            GUI.color = Shadow;
            GUI.DrawTexture(new Rect(x - r - 1.5f, y - r - 1.5f, 2f * r + 3f, 2f * r + 3f), _dot);
            GUI.color = c;
            GUI.DrawTexture(new Rect(x - r, y - r, 2f * r, 2f * r), _dot);
            GUI.color = old;

            _labelC.text = _valid ? $"{key}  {(_allies != null ? "Go here" : "Move here")}" : _why ?? "";
            _label.fontSize = UMath.RoundToInt(14f * k);
            Vector2 ls = _label.CalcSize(_labelC);
            Shadowed(new Rect(x + r + 6f * k, y - ls.y * 0.5f, ls.x, ls.y), _labelC, _label, c);
        }

        private static void Shadowed(Rect r, GUIContent c, GUIStyle st, Color col)
        {
            st.normal.textColor = Shadow;
            GUI.Label(new Rect(UMath.X(r) + 1f, UMath.Y(r) + 1f, UMath.Width(r), UMath.Height(r)), c, st);
            st.normal.textColor = col;
            GUI.Label(r, c, st);
        }

        private static void Ensure()
        {
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, fontStyle = FontStyle.Bold };
                _help = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            }
            if (_dot != null) return;
            const int n = 32;
            _dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f, rad = n * 0.5f - 1f;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = UMath.Sqrt((i - c) * (i - c) + (j - c) * (j - c));
                    byte a = (byte)(255f * UMath.Clamp01(rad - d + 0.5f));
                    px[j * n + i] = new Color32(255, 255, 255, a);
                }
            _dot.SetPixels32(px);
            _dot.Apply(false, true);
        }
    }
}
