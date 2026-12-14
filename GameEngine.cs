using Microsoft.Maui.Graphics;

namespace PacMan;

public class GameEngine : IDrawable
{
    // Легенда: # — стена, . — зерно, P — старт пакмана, G — старт призрака
    static readonly string[] MazeRaw =
    {
        "###############",
        "#P...........G#",
        "#.###.###.###.#",
        "#.#.........#.#",
        "#.#.##.#.##.#.#",
        "#......#......#",
        "#.###.#.#.###.#",
        "#.....#.......#",
        "#.###.#####.#.#",
        "#.#.......#...#",
        "#.#.#####.#.#.#",
        "#.....#.......#",
        "###############",
    };

    public int Score { get; private set; }
    public bool Over { get; private set; }
    public bool Win { get; private set; }

    readonly int rows, cols;
    readonly bool[,] wall;
    readonly bool[,] pellet;
    int pelletCount;

    // направления: 0 → вправо, 1 ↓, 2 ←, 3 ↑
    static readonly int[] dx = { 1, 0, -1, 0 };
    static readonly int[] dy = { 0, 1, 0, -1 };

    int pacX, pacY, pacPrevX, pacPrevY, pacDir, pacNext, pacCounter;
    const int PacSpeed = 4;   // тиков на одну клетку
    const int GhostSpeed = 5; // призрак чуть медленнее

    class Ghost { public int X, Y, PX, PY, Dir, Counter; public Color Color; }
    readonly List<Ghost> ghosts = new();

    float cell = 20;

    public GameEngine()
    {
        rows = MazeRaw.Length;
        cols = MazeRaw[0].Length;
        wall = new bool[rows, cols];
        pellet = new bool[rows, cols];
        Reset();
    }

    public void Reset()
    {
        Score = 0; Over = false; Win = false;
        pelletCount = 0;
        ghosts.Clear();

        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                char c = MazeRaw[y][x];
                wall[y, x] = c == '#';
                pellet[y, x] = c == '.';
                if (pellet[y, x]) pelletCount++;
                if (c == 'P') { pacX = pacPrevX = x; pacY = pacPrevY = y; }
                if (c == 'G')
                    ghosts.Add(new Ghost
                    {
                        X = x, Y = y, PX = x, PY = y,
                        Dir = 2,
                        Color = ghosts.Count == 0 ? Colors.Red : Colors.DeepPink
                    });
            }
    }

    // ===== ЛОГИКА =====

    public void Tick()
    {
        if (Over || Win) return;

        // пакман: раз в PacSpeed тиков делает шаг в клетку
        pacCounter++;
        if (pacCounter >= PacSpeed)
        {
            pacCounter = 0;
            pacPrevX = pacX; pacPrevY = pacY;
            // если запомненный поворот возможен — повернись
            if (CanGo(pacX + dx[pacNext], pacY + dy[pacNext])) pacDir = pacNext;
            if (CanGo(pacX + dx[pacDir], pacY + dy[pacDir]))
            {
                pacX += dx[pacDir];
                pacY += dy[pacDir];
                Eat(pacX, pacY);
            }
        }

        // призраки: двигаются и догоняют
        foreach (var g in ghosts)
        {
            g.Counter++;
            if (g.Counter >= GhostSpeed)
            {
                g.Counter = 0;
                g.PX = g.X; g.PY = g.Y;
                g.Dir = ChooseDir(g);
                if (CanGo(g.X + dx[g.Dir], g.Y + dy[g.Dir]))
                {
                    g.X += dx[g.Dir];
                    g.Y += dy[g.Dir];
                }
            }
        }

        // столкновения
        foreach (var g in ghosts)
        {
            bool sameCell = g.X == pacX && g.Y == pacY;
            bool crossed = g.X == pacPrevX && g.Y == pacPrevY &&
                           g.PX == pacX && g.PY == pacY;
            if (sameCell || crossed) Over = true;
        }

        if (pelletCount == 0) Win = true;
    }

    int ChooseDir(Ghost g)
    {
        int best = -1, bestDist = int.MaxValue;
        for (int d = 0; d < 4; d++)
        {
            if (d == (g.Dir + 2) % 4) continue; // не разворачиваться на месте
            int nx = g.X + dx[d], ny = g.Y + dy[d];
            if (!CanGo(nx, ny)) continue;
            int dist = Math.Abs(nx - pacX) + Math.Abs(ny - pacY);
            if (dist < bestDist) { bestDist = dist; best = d; }
        }
        if (best < 0) return (g.Dir + 2) % 4; // тупик — развернуться
        return best;
    }

    void Eat(int x, int y)
    {
        if (pellet[y, x])
        {
            pellet[y, x] = false;
            pelletCount--;
            Score += 10;
        }
    }

    bool CanGo(int x, int y) =>
        x >= 0 && y >= 0 && x < cols && y < rows && !wall[y, x];

    public void Turn(int dir) => pacNext = dir;

    // ===== РИСОВАНИЕ =====

    public void Draw(ICanvas canvas, RectF dirty)
    {
        cell = Math.Min(dirty.Width / cols, dirty.Height / rows);
        float ox = (dirty.Width - cell * cols) / 2;
        float oy = (dirty.Height - cell * rows) / 2;

        canvas.FillColor = Colors.Black;
        canvas.FillRectangle(dirty);

        // стены
        canvas.FillColor = Color.FromArgb("#1c3faf");
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                if (wall[y, x])
                    canvas.FillRoundedRectangle(ox + x * cell + 1, oy + y * cell + 1, cell - 2, cell - 2, 3);

        // зёрна
        canvas.FillColor = Colors.White;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                if (pellet[y, x])
                    canvas.FillEllipse(ox + (x + 0.4f) * cell, oy + (y + 0.4f) * cell, cell * 0.2f, cell * 0.2f);

        // призраки
        foreach (var g in ghosts)
        {
            float gx = ox + (Lerp(g.PX, g.X, g.Counter, GhostSpeed) + 0.15f) * cell;
            float gy = oy + (Lerp(g.PY, g.Y, g.Counter, GhostSpeed) + 0.15f) * cell;
            float gs = cell * 0.7f;

            canvas.FillColor = g.Color;
            canvas.FillEllipse(gx, gy, gs, gs);

            canvas.FillColor = Colors.White;
            canvas.FillEllipse(gx + gs * 0.18f, gy + gs * 0.25f, gs * 0.28f, gs * 0.28f);
            canvas.FillEllipse(gx + gs * 0.55f, gy + gs * 0.25f, gs * 0.28f, gs * 0.28f);

            canvas.FillColor = Colors.Blue;
            canvas.FillEllipse(gx + gs * 0.25f, gy + gs * 0.33f, gs * 0.14f, gs * 0.14f);
            canvas.FillEllipse(gx + gs * 0.62f, gy + gs * 0.33f, gs * 0.14f, gs * 0.14f);
        }

        // пакман: жёлтый круг с открывающимся ртом
        float px = ox + (Lerp(pacPrevX, pacX, pacCounter, PacSpeed) + 0.5f) * cell;
        float py = oy + (Lerp(pacPrevY, pacY, pacCounter, PacSpeed) + 0.5f) * cell;
        float r = cell * 0.42f;

        float open = (pacCounter % (PacSpeed * 2)) < PacSpeed ? 35f : 5f; // рот открывается и закрывается
        float mouthDir = pacDir * 90f;

        canvas.FillColor = Colors.Yellow;
        canvas.FillArc(px - r, py - r, r * 2, r * 2, mouthDir + open, 360 - open * 2, WindingMode.NonZero);
    }

    // плавное движение между клетками
    static float Lerp(int a, int b, int t, int speed) => a + (b - a) * ((float)t / speed);
}
