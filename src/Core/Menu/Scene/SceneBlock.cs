namespace Core.Menu.Scene;

public record SceneBlock(uint Color, int X, int Y, int Width, int Height) : SceneDraw(X, Y, Width, Height);
