// "trip?": the visual alone, faded in over the Claude window until the toggle (or Esc) fades it out.
// It opens as the calm tiles, then blooms into patterns made up live: every scene is a fresh roll of the dice.
// Windows only. Plain .NET Framework and OpenGL, so there is nothing to install. The GLSL mirrors tiles.ts.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public class Trip : Form {
  const float FadeIn = 1.8f, FadeOut = 1.3f; // seconds
  const int Fps = 60;

  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] struct PFD {
    public short size, version; public int flags; public byte type, colorBits;
    public byte r, rs, g, gs, b, bs, a, @as, acc, ar, ag, ab, aa, depth, stencil, aux, layer, reserved;
    public int m1, m2, m3;
  }
  [DllImport("user32")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32")] static extern bool IsWindow(IntPtr h);
  [DllImport("user32")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32")] static extern bool IsZoomed(IntPtr h);
  [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
  [DllImport("user32")] static extern int GetDpiForWindow(IntPtr h);
  [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32")] static extern bool AttachThreadInput(uint a, uint b, bool on);
  [DllImport("kernel32")] static extern uint GetCurrentThreadId();
  [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, int flags);
  [DllImport("user32")] static extern IntPtr GetDC(IntPtr h);
  [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
  [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int size);
  [DllImport("winmm")] static extern int timeBeginPeriod(int ms);
  [DllImport("gdi32")] static extern int ChoosePixelFormat(IntPtr dc, ref PFD p);
  [DllImport("gdi32")] static extern bool SetPixelFormat(IntPtr dc, int f, ref PFD p);
  [DllImport("gdi32")] static extern bool SwapBuffers(IntPtr dc);
  [DllImport("opengl32")] static extern IntPtr wglCreateContext(IntPtr dc);
  [DllImport("opengl32")] static extern bool wglMakeCurrent(IntPtr dc, IntPtr rc);
  [DllImport("opengl32")] static extern IntPtr wglGetProcAddress(string n);
  [DllImport("opengl32")] static extern void glViewport(int x, int y, int w, int h);
  [DllImport("opengl32")] static extern void glDrawArrays(int mode, int first, int n);
  [DllImport("opengl32")] static extern void glGenTextures(int n, out int t);
  [DllImport("opengl32")] static extern void glBindTexture(int k, int t);
  [DllImport("opengl32")] static extern void glTexParameteri(int k, int p, int v);
  [DllImport("opengl32")] static extern void glTexImage2D(int k, int l, int i, int w, int h, int b, int f, int t, IntPtr d);

  delegate int CreateShaderFn(int kind);
  delegate void ShaderSourceFn(int s, int n, string[] src, IntPtr len);
  delegate void IntFn(int a);
  delegate int CreateProgramFn();
  delegate void TwoFn(int a, int b);
  delegate void GetFn(int s, int what, out int v);
  delegate void LogFn(int s, int max, out int len, System.Text.StringBuilder log);
  delegate int LocationFn(int p, string n);
  delegate void Uniform1iFn(int l, int v);
  delegate void Uniform1fFn(int l, float v);
  delegate void Uniform4fvFn(int l, int n, float[] v);
  delegate void Uniform4fFn(int l, float a, float b, float c, float d);
  delegate void GenFn(int n, out int f);
  delegate void AttachFn(int k, int a, int t, int tex, int l);
  static T Gl<T>(string n) where T : class {
    var p = wglGetProcAddress(n);
    if (p == IntPtr.Zero) throw new Exception("This graphics driver has no " + n);
    return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
  }
  IntFn useProgram, activeTexture, generateMipmap;
  TwoFn bindFramebuffer;
  LocationFn location;
  Uniform1iFn uniform1i;
  Uniform1fFn uniform1f;
  Uniform4fFn uniform4f;
  Uniform4fvFn uniform4fv;

  const int TEX = 0x0DE1, FBO = 0x8D40;
  class Target { public int Fbo, Tex, W, H; }

  readonly IntPtr claude;
  IntPtr dc;
  int lightsP, fieldP, dreamP, leansP, tilesP, knobTex;
  Target lights, field, leans, dream, before;
  float scale = 1, knob = -1;
  bool on = true; // once off it stays off, so a second click can't undo the first

  // The switch, a bubble adrift. Points from the middle of the window, y up.
  const int PillW = 100, PillH = 44;
  float x, y, tilt, swell = 1;
  float glide = 1, tour, roam; // how freely it moves, how far along its path, how far from where it started
  Point first = Cursor.Position;
  readonly float start;

  // The trip: how far it has bloomed, its clock, and the scene now playing with the one it melts into.
  const float Bloom = 7, Melt = 6; // seconds
  readonly Random dice = new Random();
  float wild, clock, step, melt, hold;
  float[] now, next;

  public Trip(IntPtr over) {
    claude = over;
    Text = "trip?";
    FormBorderStyle = FormBorderStyle.None;
    ShowInTaskbar = false;
    StartPosition = FormStartPosition.Manual;
    BackColor = Color.Black;
    Opacity = 0;
    SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
    KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) on = false; };
    MouseDown += (s, e) => { if (Near(e.Location) < 14) on = false; };
    FormClosing += (s, e) => { if (Opacity > 0 && on) { e.Cancel = true; on = false; } };
    start = Roll(0, 500);
    Cover();
  }
  protected override CreateParams CreateParams {
    get { var p = base.CreateParams; p.ClassStyle |= 0x20; p.ExStyle |= 0x80; return p; } // own DC, no taskbar button
  }

  // Sits exactly over the Claude window, so its grid of tiles lands on the app's.
  void Cover() {
    RECT r;
    if (DwmGetWindowAttribute(claude, 9, out r, 16) != 0) return;
    scale = Math.Max(GetDpiForWindow(claude), 96) / 96f;
    var b = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
    if (Bounds != b) Bounds = b;
  }

  // Points from a spot in the window to the edge of the switch, negative inside it.
  float Near(Point p) {
    double dx = p.X / scale - Width / scale / 2 - x, dy = Height / scale / 2 - p.Y / scale - y;
    dx = Math.Max(Math.Abs(dx) - 37 * swell, 0);
    return (float)Math.Sqrt(dx * dx + dy * dy) - 25 * swell;
  }
  // It wanders the window, and stops and swells as the pointer comes close, so it is easy to catch.
  void Float(float dt) {
    if (first != Cursor.Position) first = new Point(int.MinValue, 0); // the pointer that opened the trip doesn't hold it
    float near = first.X == int.MinValue ? Near(PointToClient(Cursor.Position)) : 1000, soon = Math.Min(1, dt * 8);
    Cursor = near < 14 ? Cursors.Hand : Cursors.Default;
    glide += ((near < 150 || !on ? 0 : 1) - glide) * soon;
    swell += ((near < 14 ? 1.15f : 1) - swell) * soon;
    tour += dt * glide;
    if (wild > 0) roam = Math.Min(1, roam + dt * glide / 10);
    float w = Width / scale / 2, h = Height / scale / 2, far = Ease(roam);
    double a = tour + start;
    x = far * Math.Min(w * 0.72f, Math.Max(0, w - 90)) * (float)Math.Sin(a * 0.11);
    y = (1 - far) * (100 - h) + far * Math.Min(h * 0.6f, Math.Max(0, h - 100)) * (float)Math.Sin(a * 0.17 + 1);
    y += 5 * (float)Math.Sin(tour * 1.4);
    tilt = 0.13f * (float)Math.Sin(tour * 0.8);
  }

  int Program(string body) {
    var create = Gl<CreateShaderFn>("glCreateShader");
    var source = Gl<ShaderSourceFn>("glShaderSource");
    var compile = Gl<IntFn>("glCompileShader");
    var get = Gl<GetFn>("glGetShaderiv");
    var log = Gl<LogFn>("glGetShaderInfoLog");
    var attach = Gl<TwoFn>("glAttachShader");
    int p = Gl<CreateProgramFn>("glCreateProgram")();
    string[] src = { "#version 330\nvoid main(){gl_Position=vec4(vec2((gl_VertexID<<1)&2,gl_VertexID&2)*2.-1.,0,1);}", Head + body };
    for (int i = 0; i < 2; i++) {
      int s = create(i == 0 ? 0x8B31 : 0x8B30), ok, len;
      source(s, 1, new[] { src[i] }, IntPtr.Zero);
      compile(s);
      get(s, 0x8B81, out ok);
      if (ok == 0) {
        var text = new System.Text.StringBuilder(2000);
        log(s, 2000, out len, text);
        throw new Exception("Shader: " + text);
      }
      attach(p, s);
    }
    Gl<IntFn>("glLinkProgram")(p);
    return p;
  }
  static int Texture(int min, int mag) {
    int t;
    glGenTextures(1, out t);
    glBindTexture(TEX, t);
    glTexParameteri(TEX, 0x2801, min);
    glTexParameteri(TEX, 0x2800, mag);
    glTexParameteri(TEX, 0x2802, 0x812F); // clamp to edge
    glTexParameteri(TEX, 0x2803, 0x812F);
    return t;
  }
  Target Make(int w, int h, int format, int min, int mag) {
    var t = new Target { W = w, H = h, Tex = Texture(min, mag) };
    glTexImage2D(TEX, 0, format, w, h, 0, 0x1908, 0x1406, IntPtr.Zero);
    Gl<GenFn>("glGenFramebuffers")(1, out t.Fbo);
    bindFramebuffer(FBO, t.Fbo);
    Gl<AttachFn>("glFramebufferTexture2D")(FBO, 0x8CE0, TEX, t.Tex, 0);
    return t;
  }
  void Start() {
    dc = GetDC(Handle);
    var p = new PFD { size = 40, version = 1, flags = 0x25, colorBits = 32 }; // window, OpenGL, double buffered
    SetPixelFormat(dc, ChoosePixelFormat(dc, ref p), ref p);
    if (!wglMakeCurrent(dc, wglCreateContext(dc))) throw new Exception("OpenGL did not start");
    useProgram = Gl<IntFn>("glUseProgram");
    activeTexture = Gl<IntFn>("glActiveTexture");
    generateMipmap = Gl<IntFn>("glGenerateMipmap");
    bindFramebuffer = Gl<TwoFn>("glBindFramebuffer");
    location = Gl<LocationFn>("glGetUniformLocation");
    uniform1i = Gl<Uniform1iFn>("glUniform1i");
    uniform1f = Gl<Uniform1fFn>("glUniform1f");
    uniform4f = Gl<Uniform4fFn>("glUniform4f");
    uniform4fv = Gl<Uniform4fvFn>("glUniform4fv");
    int vao;
    Gl<GenFn>("glGenVertexArrays")(1, out vao);
    Gl<IntFn>("glBindVertexArray")(vao);
    lightsP = Program(Lights); fieldP = Program(Field); dreamP = Program(Dream); leansP = Program(Leans); tilesP = Program(Tiles);
    lights = Make(64, 1, 0x8814, 0x2600, 0x2600);    // 32-bit float, nearest
    field = Make(256, 160, 0x881A, 0x2703, 0x2601);  // 16-bit float, mipmaps
    dream = Make(1280, 800, 0x881A, 0x2703, 0x2601);
    before = Make(1280, 800, 0x881A, 0x2703, 0x2601);
    leans = Make(128, 80, 0x881A, 0x2601, 0x2601);
    knobTex = Texture(0x2601, 0x2601);
  }

  // The words and the switch, drawn once per change of the knob.
  void DrawKnob(float k) {
    if (k == knob) return;
    knob = k;
    using (var bmp = new Bitmap((int)(PillW * scale), (int)(PillH * scale), PixelFormat.Format32bppArgb)) {
      using (var g = Graphics.FromImage(bmp))
      using (var font = new Font("Segoe UI", 14 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
      using (var ink = new SolidBrush(Color.FromArgb(225, 243, 243, 250)))
      using (var track = new SolidBrush(Color.FromArgb((int)(90 + 140 * k), (int)(120 + 18 * k), (int)(124 + 10 * k), (int)(160 + 95 * k))))
      using (var line = new GraphicsPath()) {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        var middle = new StringFormat { LineAlignment = StringAlignment.Center };
        g.DrawString("trip?", font, ink, new RectangleF(6 * scale, 0, 60 * scale, bmp.Height), middle);
        float w = 36 * scale, h = 20 * scale, x = 58 * scale, y = (bmp.Height - h) / 2, d = 14 * scale, pad = 3 * scale;
        line.AddArc(x, y, h, h, 90, 180);
        line.AddArc(x + w - h, y, h, h, 270, 180);
        line.CloseFigure();
        g.FillPath(track, line);
        g.FillEllipse(Brushes.White, x + pad + (w - d - 2 * pad) * k, y + pad, d, d);
      }
      var bits = bmp.LockBits(new Rectangle(Point.Empty, bmp.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
      activeTexture(0x84C2);
      glBindTexture(TEX, knobTex);
      glTexImage2D(TEX, 0, 0x8058, bmp.Width, bmp.Height, 0, 0x80E1, 0x1401, bits.Scan0);
      bmp.UnlockBits(bits);
    }
  }

  void Pass(int program, int fbo, int w, int h, float t, int a, int b) {
    bindFramebuffer(FBO, fbo);
    glViewport(0, 0, w, h);
    useProgram(program);
    activeTexture(0x84C0); glBindTexture(TEX, a);
    activeTexture(0x84C1); glBindTexture(TEX, b);
    activeTexture(0x84C2); glBindTexture(TEX, knobTex);
    uniform1i(location(program, "A"), 0);
    uniform1i(location(program, "B"), 1);
    uniform1i(location(program, "K"), 2);
    uniform1f(location(program, "time"), t);
    uniform4f(location(program, "win"), Width / scale, Height / scale, w, h);
    uniform4f(location(program, "trip"), wild, melt, clock, step);
    uniform4fv(location(program, "now"), 5, now);
    uniform4fv(location(program, "next"), 5, next);
    uniform4f(location(program, "box"), x, y, tilt, swell);
    glDrawArrays(4, 0, 3);
  }
  float Roll(double low, double high) { return (float)(low + dice.NextDouble() * (high - low)); }
  float Either() { return dice.Next(2) * 2 - 1; }
  // Five rows of four, read by pattern() below.
  float[] Scene(float[] last) {
    int a, b;
    do a = dice.Next(6); while (last != null && a == (int)last[1]);
    do b = dice.Next(6); while (b == a);
    return new[] {
      new[] { 3, 4, 5, 6, 6, 8, 8, 10, 12 }[dice.Next(9)], a, b, Roll(0.1, 0.3),          // folds, two styles, how fast they trade
      Either() * Roll(0.03, 0.12), Roll(0.25, 0.6), Roll(1.6, 3.6), Roll(0.15, 0.55),     // spin, flow, scale, warp
      Roll(0, 1), Roll(0, 1), 0, Roll(0.35, 0.9),                                         // color, core color, color spread
      Roll(0, 1), Roll(0, 1), Roll(0, 1), Roll(0, 1),                                     // seeds
      Roll(1.2, 3), Roll(-1.5, 1.5), Either() * Roll(0.5, 1.6), Either() * Roll(0.3, 1.2), // warp size, twist, echo zoom, echo spin
    };
  }
  void Dreaming(float dt) {
    if (now == null) { now = Scene(null); next = Scene(now); hold = Roll(12, 20); clock = Roll(0, 500); }
    clock += dt;
    step = dt * 60;
    hold -= dt;
    if (hold > 0) return;
    melt = Math.Min(1, -hold / Melt);
    if (melt < 1) return;
    now = next;
    next = Scene(now);
    melt = 0;
    hold = Roll(9, 17);
  }

  void Mips(Target t) {
    activeTexture(0x84C0);
    glBindTexture(TEX, t.Tex);
    generateMipmap(TEX);
  }
  void Draw(float t, float dt, float k, int fbo) {
    Dreaming(dt);
    DrawKnob(k);
    Pass(lightsP, lights.Fbo, 64, 1, t, 0, 0);
    Pass(fieldP, field.Fbo, field.W, field.H, t, lights.Tex, 0);
    Mips(field);
    var old = dream; dream = before; before = old;
    Pass(dreamP, dream.Fbo, dream.W, dream.H, t, field.Tex, before.Tex);
    Mips(dream);
    Pass(leansP, leans.Fbo, leans.W, leans.H, t, dream.Tex, 0);
    Pass(tilesP, fbo, Width, Height, t, dream.Tex, leans.Tex);
  }

  static float Ease(float x) { return x * x * x * (x * (x * 6 - 15) + 10); }

  void Play() {
    Start();
    Draw(0, 0, 0, 0);
    SwapBuffers(dc);
    Show();
    int round = IsZoomed(claude) ? 1 : 2;
    DwmSetWindowAttribute(Handle, 33, ref round, 4);
    Raise();
    var watch = Stopwatch.StartNew();
    float shown = 0, left = 1, k = 0;
    double last = 0;
    timeBeginPeriod(1);
    while (!IsDisposed) {
      double at = watch.Elapsed.TotalSeconds;
      float seconds = (float)at, dt = (float)Math.Min(at - last, 0.1);
      last = at;
      if (!IsWindow(claude) || IsIconic(claude)) break; // the app went away, so the visual does too
      Cover();
      if (GetForegroundWindow() == claude) Raise(); // back from another app
      if (on) shown = Math.Min(1, shown + dt / FadeIn);
      else left -= dt / FadeOut;
      if (left <= 0) break;
      k = on ? Math.Min(1, k + dt / 0.22f) : Math.Max(0, k - dt / 0.22f);
      Opacity = Ease(shown) * Math.Pow(left, 1.5); // the way out answers the click at once
      if (seconds > FadeIn * 0.6f) wild = Math.Min(1, wild + dt / Bloom);
      Float(dt);
      Draw(seconds, dt, Ease(k), 0);
      SwapBuffers(dc);
      Application.DoEvents();
      int rest = (int)(1000.0 / Fps - (watch.Elapsed.TotalSeconds - at) * 1000);
      if (rest > 0) Thread.Sleep(rest);
    }
    on = false;
    Close();
    if (IsWindow(claude)) SetForegroundWindow(claude);
  }
  // On top of Claude, never pinned over other apps.
  void Raise() {
    SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
    SetWindowPos(Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x13);
    // Windows guards the focus of the app just clicked, so borrow its input for a moment. Esc needs the focus.
    int pid;
    uint me = GetCurrentThreadId(), front = (uint)GetWindowThreadProcessId(GetForegroundWindow(), out pid);
    bool joined = front != 0 && front != me && AttachThreadInput(me, front, true);
    SetForegroundWindow(Handle);
    if (joined) AttachThreadInput(me, front, false);
  }

  static bool IsClaude(IntPtr h) {
    int pid;
    GetWindowThreadProcessId(h, out pid);
    try { return Process.GetProcessById(pid).ProcessName.ToLowerInvariant() == "claude"; } catch (ArgumentException) { return false; }
  }
  static IntPtr Find() {
    var front = GetForegroundWindow();
    if (IsClaude(front)) return front;
    foreach (var p in Process.GetProcessesByName("claude")) if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
    throw new Exception("No Claude window found");
  }
  public static void Run(IntPtr over) {
    SetProcessDpiAwarenessContext((IntPtr)(-4)); // the whole process: for one thread alone, Windows stretches the picture away from the clicks
    using (var t = new Trip(over == IntPtr.Zero ? Find() : over)) t.Play();
  }

  [STAThread] static int Main(string[] a) { // a window handle to cover, for tests; none finds Claude's
    try { Run(a.Length > 0 ? (IntPtr)long.Parse(a[0]) : IntPtr.Zero); return 0; }
    catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
  }

  const string Head = @"#version 330
uniform float time; uniform vec4 win, box, trip, now[5], next[5]; uniform sampler2D A, B, K;
out vec4 o;
#define PI 3.14159265
#define TAU 6.2831853
#define TILE 22.
#define LOOP 48.
#define DIM .34
#define SQUEEZE 2.6
#define sat(x) clamp(x,0.,1.)
float phase(){return fract(time/LOOP);}
float soft_(float lod){return lod+2.32*(1.-trip.x);} // this buffer is 5 times finer than the app's
mat2 rot(float a){float c=cos(a),s=sin(a);return mat2(c,s,-s,c);}
";
  const string Lights = @"
float rise(float x){float f=sat((x-.3)/.7);return f*f*f*(f*(6.*f-15.)+10.);}
float act(float t,float k){float d=mod(fract(t)*5.-k+1.,5.);return d<1.?rise(d):d<2.?1.-rise(d-1.):0.;}
void main(){
  float t=phase(),i=floor(gl_FragCoord.x),s=i/64.,a=TAU*s,r0=fract(i*.61803+.21),r1=fract(i*.75488+.47);
  float late=t-.022*cos(a)-.022,b0=a+TAU*t,b=a-TAU*t;
  vec2 orb=vec2(cos(b0),sin(b0))*(1.8+.2*sin(TAU*5.*t))*sqrt(r0);
  vec2 ring=vec2(cos(b)*1.04,sin(b))*(3.05+.16*sin(3.*b+TAU*2.*t));
  vec2 inf=vec2(6.3*cos(b),3.*sin(2.*b));
  float x=9.4*cos(b);
  vec2 helix=vec2(x,2.75*sin(.62*x-TAU*3.*t)*tanh(2.6*sin(b)));
  float k=floor(s*6.),c=TAU*(k/6.+t)+.5,rr=.62*sqrt(r1);
  vec2 drops=vec2((5.4+.9*sin(k*2.1))*cos(c)+rr*cos(TAU*r0),(2.75+.5*cos(k*1.7))*sin(c)+rr*sin(TAU*r0));
  float w0=act(late,0.),w1=act(late,1.),w2=act(late,2.),w3=act(late,3.),w4=act(late,4.);
  vec2 at=orb*w0+ring*w1+inf*w2+helix*w3+drops*w4;
  float run=.5+.5*cos(TAU*(s-2.*t)),comet=1.9*run*run;
  float energy=.099*w0+.383*w1*mix(1.,comet,.72)+.495*w2*mix(1.,comet,.62)+.585*w3*mix(1.,comet,.45)+.338*w4;
  float width=1.02*w0+.62*w1+.6*w2+.6*w3+.66*w4;
  float hue=.5+(.5-.3*w0)*cos(TAU*(s+t)+.6);
  o=vec4(at,energy,floor(width*100.)+min(sat(hue),.93));
}";
  const string Field = @"
vec3 ramp(float x,vec3 a,vec3 b,vec3 c,vec3 d,vec3 e){
  vec3 r=a*smoothstep(0.,.22,x);
  r=mix(r,b,smoothstep(.12,.4,x));r=mix(r,c,smoothstep(.36,.6,x));r=mix(r,d,smoothstep(.56,.8,x));
  return mix(r,e,smoothstep(.78,.98,x));
}
void main(){
  vec2 size=win.xy,at=(gl_FragCoord.xy/win.zw-.5)*size/sqrt(size.x/16.*size.y/9.);
  float f=0.,h=0.;
  for(int i=0;i<64;i++){
    vec4 l=texelFetch(A,ivec2(i,0),0);
    vec2 d=at-l.xy;float w=floor(l.w)/100.,g=l.z*exp(-dot(d,d)/max(2.*w*w,.01));
    f+=g;h+=g*fract(l.w);
  }
  h/=max(f,.00001);
  float x=1.-exp(-f*1.15);
  vec3 warm=ramp(x,vec3(.016,.014,.34),vec3(.17,.03,.95),vec3(.8,.04,.72),vec3(1.5,.08,.5),vec3(2.2,.26,.62));
  vec3 cool=ramp(x,vec3(.01,.018,.34),vec3(.05,.07,1.1),vec3(.05,.2,1.45),vec3(.05,.4,1.7),vec3(.12,.68,2.));
  float u=fract(phase()+.035)/.3,swell=u<1.?pow(sin(PI*sat(u)),1.5)*.9:0.,rd=length(at)-u*11.;
  o=vec4(mix(warm,cool,smoothstep(.22,.92,h))+vec3(.02,.022,.3)*swell*exp(-rd*rd*.9)*(1.-x),x);
}";
  // A = the calm field, B = this pass one frame ago, which echoes outward as trails.
  const string Dream = @"
#define T trip.z
vec2 hash(vec2 p){return fract(sin(vec2(dot(p,vec2(127.1,311.7)),dot(p,vec2(269.5,183.3))))*43758.5453);}
// Each style gives brightness, then hue.
vec2 style(float kind,vec2 q,vec4 flow,vec4 seed){
  float r=length(q),l=log(r+.05),f=T*flow.y;
  if(kind<.5){ // tunnel
    float a=TAU*(l*1.6-f*.8)+3.*sin(q.x*2.+seed.x*TAU)+2.*sin(q.y*3.-f);
    return vec2(pow(.5+.5*sin(a),2.),l*.45+.1*sin(a*.5));
  }
  if(kind<1.5){ // folding fractal
    vec2 z=q*.75,c=vec2(.62+.2*seed.x+.05*sin(T*.17),.5+.25*seed.y+.05*cos(T*.13));
    float glow=0.,trap=9.;
    for(int i=0;i<8;i++){z=abs(z)/clamp(dot(z,z),.08,8.)-c;z*=rot(.12*sin(T*.09+seed.z*TAU));float d=abs(z.x*z.y);glow+=exp(-7.*d);trap=min(trap,length(z));}
    return vec2(.5+.5*sin(glow*2.6-f*1.5)*sat(1.3-trap),trap*.9+l*.35);
  }
  if(kind<2.5){ // waves crossing
    float s=0.;
    for(int i=0;i<4;i++){float k=float(i);s+=sin(length(q-1.6*vec2(sin(k*2.4+seed.x*TAU+T*.11),cos(k*1.7+seed.y*TAU+T*.09)))*(5.+2.*seed.z)-f*1.8);}
    return vec2(pow(.5+.5*sin(s*1.7),1.6),s*.16+r*.1);
  }
  if(kind<3.5){ // liquid marble
    for(int i=1;i<6;i++){float k=float(i);q+=.8/k*sin(k*q.yx*1.25+f*1.4+seed.xy*TAU+k);}
    float a=sin(q.x*1.7+q.y*1.3);
    return vec2(pow(1.-abs(a),1.7),q.x*.13+q.y*.09);
  }
  if(kind<4.5){ // living cells
    vec2 g=floor(q*1.5),u=fract(q*1.5);float d1=9.,d2=9.;
    for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){vec2 o=vec2(x,y),h=.5+.42*sin(T*.5+TAU*hash(g+o));float d=length(o+h-u);if(d<d1){d2=d1;d1=d;}else if(d<d2)d2=d;}
    float ring=.5+.5*sin(d1*13.-f*2.6);
    return vec2(sat(1.-smoothstep(.02,.22,d2-d1)+ring*ring*.55*exp(-d1)),d1*.5+l*.25);
  }
  // mandala
  float m=sin(r*7.-f*2.6+2.*sin(q.x*3.+f*.7)),n=cos(q.x*5.)*cos(q.y*5.+f*1.3);
  return vec2(pow(1.-abs(m*.6+n*.4),2.4),r*.22+n*.08);
}
// Jewel colors in a ring, so any slide along it stays rich: indigo, violet, magenta, rose, amber, rose, azure, teal.
vec3 jewel(float h){
  vec3 k[8]=vec3[8](vec3(.05,.05,.8),vec3(.3,.03,1.25),vec3(.95,.04,.85),vec3(1.5,.08,.42),vec3(1.7,.5,.1),vec3(1.4,.1,.6),vec3(.06,.3,1.6),vec3(.03,.85,1.05));
  float x=fract(h)*8.;int i=int(x);
  return mix(k[i],k[(i+1)&7],smoothstep(0.,1.,fract(x)));
}
vec3 pattern(vec2 p,vec4 a,vec4 flow,vec4 ink,vec4 seed,vec4 warp){
  p+=.12*vec2(sin(T*.11+seed.x*TAU),cos(T*.13+seed.y*TAU));
  float r=length(p),an=atan(p.y,p.x)+T*flow.x+warp.y*r*sin(T*.07+seed.w*TAU),seg=TAU/a.x;
  an=abs(mod(an,seg)-seg*.5);
  vec2 q=r*vec2(cos(an),sin(an))*flow.z*(1.+.25*sin(T*.1+seed.z*TAU));
  q+=flow.w*sin(q.yx*warp.x+vec2(T*.31,T*.23)+seed.zw*TAU);
  vec2 v=mix(style(a.y,q,flow,seed),style(a.z,q*1.15,flow,seed.wzyx),smoothstep(.25,.75,.5+.5*sin(T*a.w)));
  float b=pow(sat(v.x),2.2),h=v.y*ink.w+ink.x+T*.012;
  // a glow in one color, a hot core in the next, and black between the shapes
  return jewel(h)*b*1.15+jewel(h+ink.y*.3+.12)*pow(b,4.)*.6+jewel(h+.5)*.012;
}
void main(){
  vec2 uv=gl_FragCoord.xy/win.zw,asp=vec2(win.x/win.y,1),p=(uv-.5)*asp;
  vec3 col=textureLod(A,uv,0.).rgb;
  if(trip.x>0.){
    vec3 c=pattern(p,now[0],now[1],now[2],now[3],now[4]);
    float m=smoothstep(0.,1.,trip.y);
    if(m>0.)c=mix(c,pattern(p,next[0],next[1],next[2],next[3],next[4]),m);
    vec4 e=mix(now[4],next[4],m);
    vec2 u=p*(1.-.011*e.z*trip.w)*rot(.006*e.w*trip.w*sin(T*.15))+.0012*trip.w*sin(p.yx*7.+T*.4);
    vec3 was=min(textureLod(B,u/asp+.5,0.).rgb,4.);
    // light may only rise and fall slowly, which draws trails and rules out strobing
    c=mix(was,c,1.-exp(-trip.w*vec3(lessThan(was,c))*.13-trip.w*.09));
    col=mix(col,max(c,0.),smoothstep(0.,.4,trip.x*1.5-length(p)*.9));
  }
  o=vec4(col,1.-exp(-dot(col,vec3(.3,.45,.25))*1.6));
}";
  const string Leans = @"
void main(){
  vec2 uv=gl_FragCoord.xy/win.zw,e=72./win.xy;
  o=vec4(textureLod(A,uv+vec2(e.x,0),soft_(2.)).a-textureLod(A,uv-vec2(e.x,0),soft_(2.)).a,
         textureLod(A,uv+vec2(0,e.y),soft_(2.)).a-textureLod(A,uv-vec2(0,e.y),soft_(2.)).a,0,1);
}";
  const string Tiles = @"
#define T trip.z
vec2 here,q;mat2 back2;
// Where a point (from the center) falls on the grid: straight when calm, swirling, rippling and breathing in a trip.
vec2 grid(vec2 p){
  float w=trip.x*trip.x,h=win.y,r=length(p)/h;
  p*=rot(w*(.9*sin(T*.09)*exp(-r*r*3.)+.25*sin(T*.05)));
  p*=1.+w*(.1*sin(r*9.-T*.9)*exp(-r)+.38*sin(T*.12));
  p+=w*h*.02*sin(p.yx/h*7.+vec2(T*.5,T*.4));
  return p/TILE;
}
vec2 place(vec2 at){return .5+(here+back2*(at-q))/win.xy;} // a grid spot, back on the screen
// How far a point is from the edge of the floating switch, whose skin ripples like a soap bubble's.
float skin(vec2 s){return length(vec2(max(abs(s.x)-37.,0.),s.y))-25.+trip.x*(1.3*sin(s.x*.1+T*1.3)+.9*sin(s.y*.16-T*1.1));}
vec4 look(vec2 at,float lod){return textureLod(A,place(at),soft_(lod));}
void main(){
  vec2 size=win.xy,uv=gl_FragCoord.xy/win.zw;
  here=uv*size-size/2.;
  vec2 s=rot(box.z)*(here-box.xy)/box.w;
  float d=skin(s),inside=smoothstep(.6,-.6,d);
  here=box.xy+(here-box.xy)*(1.-trip.x*.55*smoothstep(0.,-16.,d)*inside); // the bubble is a lens
  q=grid(here);
  back2=inverse(mat2(grid(here+vec2(1,0))-q,grid(here+vec2(0,1))-q));
  float w=trip.x;
  vec2 c=floor(q)+.5,l=q-c;
  vec4 mid=look(c,1.5);
  vec2 lean=textureLod(B,place(c),0.).xy;
  float open_=w*.16*pow(.5+.5*sin(length(c)*.35-T*1.1),3.),half_=.945-open_,rnd=.34; // seams open in waves
  vec2 m=l*2.,b=abs(m)-(half_-rnd);
  float sd=length(max(b,0.))+min(max(b.x,b.y),0.)-rnd,edge=sat(1.+sd/.5);
  vec2 outw=normalize(m*m*m+.00001);
  float slope=edge*edge*edge*(.35+.65*edge);
  vec2 base=c+l*.92,bend=outw*slope*2.6+lean*.5;
  vec4 near=look(base-bend*.76,.6),far=look(base-bend*1.24,.6);
  vec3 glass=mix(vec3(near.r,(near.g+far.g)/2.,far.b),mid.rgb,.18*(1.-edge*edge));
  float diag=dot(l,vec2(-.55,.83));
  vec3 col=vec3(.0042,.0046,.0085)*(1.+1.6*diag)+vec3(.01,.011,.018)*edge*edge*edge+glass*(.8+.24*diag);
  float n1=(sd+.08)/.06,n2=(sd+.16)/.14,line=exp(-n1*n1),soft=exp(-n2*n2);
  float key=pow(max(dot(outw,vec2(-.6,.8)),0.),2.5),back=pow(max(dot(outw,vec2(.6,-.8)),0.),4.);
  vec3 cold=vec3(.62,.72,1.);
  col+=cold*(line*(key*.2+back*.06+.006)+soft*key*.02);
  col+=look(q+outw*1.1,1.).rgb*(line*.42+soft*.13);
  float sheen=smoothstep(.1,.55,diag+dot(lean,vec2(-.5,.6)))*(1.-edge*edge);
  col+=cold*sheen*(.006+.03*mid.a);
  vec4 raw=look(q,0.);
  float lum=dot(raw.rgb,vec3(.25,.6,.15)),soften=2.*(size.x/win.z)*length(vec2(inverse(back2)[0]));
  col=mix(col,max(mix(vec3(lum),raw.rgb,1.35),0.)*1.35,smoothstep(-soften,soften,sd));
  col+=look(q,4.).rgb*.05;
  vec2 v=(uv-.5)*vec2(1,.8);
  col*=1.-.75*dot(v,v);
  col=max(mix(vec3(dot(col,vec3(.3,.5,.2))),col,1.+.28*w)-.012*w,0.); // deeper color and black
  col=sat(col*mix(DIM,.72,w)/(1.+mix(SQUEEZE,.9,w)*dot(col,vec3(.2126,.7152,.0722))));
  vec3 srgb=mix(col*12.92,1.055*pow(max(col,.000001),vec3(1./2.4))-.055,step(.0031308,col));
  float grain=fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))))-.5;
  srgb=sat(srgb+grain*.008);
  float hover=sat((box.w-1.)/.15);
  vec3 film=.5+.5*cos(TAU*(atan(s.y,s.x*.5)/TAU+T*.07+d*.012-vec3(0,.33,.67))); // soap colors, sliding round the rim
  srgb*=1.-inside*w*.62;
  srgb+=w*film*(exp(-d*d/2.5)*(.75+.25*hover)+exp(-abs(d)/(d<0.?7.:12.))*(.22+.2*hover));
  srgb+=w*.5*inside*exp(-dot((s-vec2(-34,13))*vec2(.09,.24),(s-vec2(-34,13))*vec2(.09,.24))); // a glint
  vec2 t=s/vec2(100,44)+.5;
  if(t==sat(t)){vec4 k=texture(K,vec2(t.x,1.-t.y));srgb=mix(srgb,k.rgb,k.a);}
  srgb=sat(srgb);
  o=vec4(srgb,1);
}";
}
