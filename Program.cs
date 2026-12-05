using System.Drawing.Drawing2D;
namespace MetaballDemo;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class Ball(Point3 center, double radius, Point3 velocity)
{
    public Point3 Center = center;
    public readonly double Radius = radius;
    public Point3 Velocity = velocity;

    public void Step(double dt)
    {
        Center += Velocity * dt;
        const double bound = .78;
        if (Center.X < -bound || Center.X > bound) { Center = Center with { X = Math.Clamp(Center.X, -bound, bound) }; Velocity = Velocity with { X = -Velocity.X }; }
        if (Center.Y < -bound || Center.Y > bound) { Center = Center with { Y = Math.Clamp(Center.Y, -bound, bound) }; Velocity = Velocity with { Y = -Velocity.Y }; }
        if (Center.Z < -bound || Center.Z > bound) { Center = Center with { Z = Math.Clamp(Center.Z, -bound, bound) }; Velocity = Velocity with { Z = -Velocity.Z }; }
    }
}

internal readonly record struct Point3(double X, double Y, double Z)
{
    public static Point3 operator +(Point3 a, Point3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Point3 operator -(Point3 a, Point3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Point3 operator *(Point3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public Point3 Normalized => this * (1.0 / Math.Max(Length, 1e-9));
    public static double Dot(Point3 a, Point3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Point3 Cross(Point3 a, Point3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
}

internal sealed class MainForm : Form
{
    private readonly Viewport viewport = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };
    private readonly List<Ball> balls = [];
    private readonly Random random = new(7);
    private readonly TrackBar isoSlider = new() { Minimum = 15, Maximum = 100, Value = 42, TickFrequency = 10, Dock = DockStyle.Fill };
    private readonly Label isoValue = new() { AutoSize = true, ForeColor = Color.FromArgb(154, 171, 194) };
    private readonly Label countValue = new() { AutoSize = true, ForeColor = Color.FromArgb(154, 171, 194) };
    private float yaw = -.55f, pitch = .28f;
    private bool dragging;
    private Point lastMouse;
    private double phase;

    public MainForm()
    {
        Text = "元球系统 · Metaball Lab";
        MinimumSize = new Size(940, 620);
        Size = new Size(1180, 760);
        BackColor = Color.FromArgb(9, 13, 22);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9f);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = BackColor };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
        viewport.Dock = DockStyle.Fill; viewport.BackColor = Color.FromArgb(10, 16, 28);
        viewport.Paint += DrawScene;
        viewport.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { dragging = true; lastMouse = e.Location; viewport.Capture = true; } };
        viewport.MouseUp += (_, _) => { dragging = false; viewport.Capture = false; };
        viewport.MouseMove += (_, e) => { if (!dragging) return; yaw += (e.X - lastMouse.X) * .009f; pitch = Math.Clamp(pitch + (e.Y - lastMouse.Y) * .009f, -1.25f, 1.25f); lastMouse = e.Location; viewport.Invalidate(); };
        layout.Controls.Add(viewport, 0, 0); layout.Controls.Add(BuildSidebar(), 1, 0); Controls.Add(layout);
        isoSlider.ValueChanged += (_, _) => { UpdateLabels(); viewport.Invalidate(); };
        AddBall(); AddBall(); UpdateLabels();
        timer.Tick += (_, _) => { phase += .033; foreach (var ball in balls) ball.Step(.033); viewport.Invalidate(); };
        timer.Start();
    }

    private Control BuildSidebar()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(15, 21, 33), Padding = new Padding(22, 28, 20, 20) };
        var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = panel.BackColor };
        panel.Controls.Add(stack);
        var title = new Label { Text = "元球系统", Font = new Font("Segoe UI Semibold", 22), ForeColor = Color.White, AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
        stack.Controls.Add(title); stack.Controls.Add(new Label { Text = "METABALL  /  MARCHING TETRAHEDRA", Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(91, 177, 255), AutoSize = true, Margin = new Padding(0, 0, 0, 28) });
        stack.Controls.Add(Section("ISOSURFACE THRESHOLD"));
        var sliderBox = new Panel { Width = 220, Height = 62, Margin = new Padding(0, 2, 0, 16) };
        sliderBox.Controls.Add(isoSlider); isoSlider.Width = 220; isoSlider.Location = new Point(0, 0); isoValue.Location = new Point(0, 39); sliderBox.Controls.Add(isoValue); stack.Controls.Add(sliderBox);
        stack.Controls.Add(Section("PARTICLES"));
        var countPanel = new Panel { Width = 220, Height = 42, Margin = new Padding(0, 4, 0, 15) };
        countPanel.Controls.Add(countValue); countValue.Location = new Point(0, 8); stack.Controls.Add(countPanel);
        stack.Controls.Add(Button("＋   添加元球", (_, _) => { AddBall(); UpdateLabels(); viewport.Invalidate(); }));
        stack.Controls.Add(Button("－   移除元球", (_, _) => { if (balls.Count > 1) balls.RemoveAt(balls.Count - 1); UpdateLabels(); viewport.Invalidate(); }));
        stack.Controls.Add(Button("⟳   重置视角", (_, _) => { yaw = -.55f; pitch = .28f; viewport.Invalidate(); }));
        var note = new Label { Text = "拖拽视图以旋转\n\n等值面由多个随时间运动的场源融合而成。调节阈值，观察表面如何分裂与合并。\n\nFIELD  ·  Σ r / d\nSURFACE  ·  Marching Tetrahedra\nSIMULATION  ·  Reflective boundaries", Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(139, 153, 174), AutoSize = true, MaximumSize = new Size(220, 0), Margin = new Padding(0, 27, 0, 0) };
        stack.Controls.Add(note);
        return panel;
    }

    private static Label Section(string text) => new() { Text = text, Font = new Font("Segoe UI Semibold", 8), ForeColor = Color.FromArgb(115, 133, 158), AutoSize = true, Margin = new Padding(0, 0, 0, 5) };
    private static Button Button(string text, EventHandler action)
    {
        var b = new Button { Text = text, Width = 220, Height = 42, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(25, 37, 55), ForeColor = Color.FromArgb(225, 235, 248), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 0, 0, 9), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = Color.FromArgb(42, 60, 83); b.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 56, 80); b.Click += action; return b;
    }
    private void AddBall()
    {
        var angle = random.NextDouble() * Math.PI * 2;
        balls.Add(new Ball(new Point3(random.NextDouble() * .68 - .34, random.NextDouble() * .5 - .25, random.NextDouble() * .54 - .27), .25 + random.NextDouble() * .07,
            new Point3(Math.Cos(angle) * .23, Math.Sin(angle) * .19, (random.NextDouble() - .5) * .23)));
    }
    private void UpdateLabels() { isoValue.Text = $"Threshold    {isoSlider.Value / 100.0:F2}"; countValue.Text = $"{balls.Count:00}    active field sources"; }

    private void DrawScene(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(viewport.BackColor);
        using var glow = new Pen(Color.FromArgb(15, 87, 133, 199), 1);
        for (int i = 1; i < 12; i++) { float x = viewport.Width * i / 12f; g.DrawLine(glow, x, 0, x, viewport.Height); float y = viewport.Height * i / 12f; g.DrawLine(glow, 0, y, viewport.Width, y); }
        if (viewport.Width < 10 || viewport.Height < 10) return;
        var tris = BuildSurface();
        var projected = new List<(PointF[] P, double Depth, Color C)>(tris.Count);
        foreach (var (a0,b0,c0) in tris)
        {
            var a = Project(a0); var b = Project(b0); var c = Project(c0);
            var normal = Point3.Cross(b0-a0, c0-a0).Normalized;
            var light = Math.Clamp(.30 + Math.Abs(Point3.Dot(normal, new Point3(-.35,.7,.62).Normalized)) * .75, .28, 1);
            var center = (a.Z+b.Z+c.Z)/3;
            int r=(int)(46+41*light), gr=(int)(152+76*light), bl=(int)(180+75*light);
            projected.Add(([new PointF((float)a.X,(float)a.Y),new PointF((float)b.X,(float)b.Y),new PointF((float)c.X,(float)c.Y)],center,Color.FromArgb(r,gr,bl)));
        }
        foreach (var t in projected.OrderByDescending(t => t.Depth))
        {
            using var brush = new SolidBrush(t.C); g.FillPolygon(brush,t.P);
            using var pen = new Pen(Color.FromArgb(38,t.C),.65f); g.DrawPolygon(pen,t.P);
        }
        using var infoBrush = new SolidBrush(Color.FromArgb(190, 184, 198, 218));
        g.DrawString($"LIVE SURFACE   /   {tris.Count:N0} TRIANGLES", new Font("Consolas",9), infoBrush, 22, 20);
        g.DrawString("DRAG TO ORBIT", new Font("Consolas",8), infoBrush, 22, viewport.Height-30);
    }

    private (double X,double Y,double Z) Project(Point3 p)
    {
        double cy=Math.Cos(yaw), sy=Math.Sin(yaw), cp=Math.Cos(pitch), sp=Math.Sin(pitch);
        double x=p.X*cy-p.Z*sy, z=p.X*sy+p.Z*cy, y=p.Y*cp-z*sp; z=p.Y*sp+z*cp;
        double camera=3.15/(3.15-z), scale=Math.Min(viewport.Width,viewport.Height)*.40;
        return (viewport.Width/2.0+x*scale*camera,viewport.Height/2.0-y*scale*camera,z);
    }

    private List<(Point3 A,Point3 B,Point3 C)> BuildSurface()
    {
        const int n=23; const double min=-1.0, step=2.0/n;
        var values=new double[n+1,n+1,n+1];
        for(int x=0;x<=n;x++) for(int y=0;y<=n;y++) for(int z=0;z<=n;z++)
        {
            var p=new Point3(min+x*step,min+y*step,min+z*step); double f=0;
            foreach(var ball in balls) f+=ball.Radius/Math.Max((p-ball.Center).Length,.035);
            values[x,y,z]=f;
        }
        Point3 P(int x,int y,int z)=>new(min+x*step,min+y*step,min+z*step);
        int[][] tetra=[[0,5,1,6],[0,1,2,6],[0,2,3,6],[0,3,7,6],[0,7,4,6],[0,4,5,6]];
        (int x,int y,int z)[] off=[(0,0,0),(1,0,0),(1,0,1),(0,0,1),(0,1,0),(1,1,0),(1,1,1),(0,1,1)];
        var result=new List<(Point3,Point3,Point3)>(4000); double threshold=isoSlider.Value/100.0;
        var corners = new Point3[8]; var v = new double[8]; var inside = new int[4]; var outside = new int[4];
        Point3 Edge(int a,int b)=>corners[a]+(corners[b]-corners[a])*((threshold-v[a])/(v[b]-v[a]));
        for(int x=0;x<n;x++) for(int y=0;y<n;y++) for(int z=0;z<n;z++)
        {
            for(int c=0;c<8;c++){var o=off[c];corners[c]=P(x+o.x,y+o.y,z+o.z);v[c]=values[x+o.x,y+o.y,z+o.z];}
            foreach(var t in tetra)
            {
                int ni=0,no=0; foreach(int c in t) { if(v[c]>=threshold) inside[ni++]=c; else outside[no++]=c; }
                if(ni==0||ni==4) continue;
                if(ni==1) result.Add((Edge(inside[0],outside[0]),Edge(inside[0],outside[1]),Edge(inside[0],outside[2])));
                else if(ni==3) result.Add((Edge(outside[0],inside[0]),Edge(outside[0],inside[2]),Edge(outside[0],inside[1])));
                else { var ac=Edge(inside[0],outside[0]); var ad=Edge(inside[0],outside[1]); var bc=Edge(inside[1],outside[0]); var bd=Edge(inside[1],outside[1]); result.Add((ac,ad,bc)); result.Add((ad,bd,bc)); }
            }
        }
        return result;
    }
}

internal sealed class Viewport : Panel
{
    public Viewport() => DoubleBuffered = true;
}


