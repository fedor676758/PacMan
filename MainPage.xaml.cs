using Microsoft.Maui.Dispatching;

namespace PacMan;

public partial class MainPage : ContentPage
{
    readonly GameEngine game = new();

    public MainPage()
    {
        InitializeComponent();

        Board.Drawable = game;

        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(40);
        timer.Tick += (s, e) =>
        {
            game.Tick();
            ScoreLabel.Text = "ОЧКИ: " + game.Score;
            if (game.Over) MessageLabel.Text = "ПОЙМАЛИ! Тапни, чтобы заново";
            else if (game.Win) MessageLabel.Text = "ПОБЕДА! Тапни, чтобы заново";
            Board.Invalidate();
        };
        timer.Start();
    }

    void OnTap(object sender, TappedEventArgs e)
    {
        if (game.Over || game.Win) { game.Reset(); MessageLabel.Text = ""; return; }

        // тап в сторону, куда повернуть
        float cx = (float)(Board.Width / 2);
        float cy = (float)(Board.Height / 2);
        float dx = (float)e.Position.X - cx;
        float dy = (float)e.Position.Y - cy;
        if (Math.Abs(dx) > Math.Abs(dy)) game.Turn(dx > 0 ? 0 : 2);
        else game.Turn(dy > 0 ? 1 : 3);
    }

    void OnLeft(object sender, EventArgs e)  => CheckAndTurn(2);
    void OnUp(object sender, EventArgs e)    => CheckAndTurn(3);
    void OnDown(object sender, EventArgs e)  => CheckAndTurn(1);
    void OnRight(object sender, EventArgs e) => CheckAndTurn(0);

    void CheckAndTurn(int dir)
    {
        if (game.Over || game.Win) { game.Reset(); MessageLabel.Text = ""; return; }
        game.Turn(dir);
    }
}
